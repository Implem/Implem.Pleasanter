using Azure.Identity;
using Azure.Storage.Blobs;
using Implem.DefinitionAccessor;
using Implem.Libraries.Utilities;
using Implem.Pleasanter.Libraries.BackgroundServices;
using Implem.Pleasanter.Libraries.DataSources;
using Implem.Pleasanter.Libraries.Initializers;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Scim;
using Implem.Pleasanter.Libraries.Security;
using Implem.Pleasanter.Libraries.Server;
using Implem.Pleasanter.Libraries.Settings;
using Implem.Pleasanter.Libraries.TrialLicenses;
using Implem.Pleasanter.Libraries.Redis;
using Implem.Pleasanter.Models;
using Implem.PleasanterFilters;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Primitives;
using ModelContextProtocol;
using NLog;
using NLog.Web;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.RateLimiting;
using Implem.Pleasanter.Libraries.Security.Captcha;
using Implem.Pleasanter.Libraries.Extensions;
using Implem.Pleasanter.Libraries.RateLimit;
using Implem.Pleasanter.MCP.Infrastructure;
using Implem.Pleasanter.MCP.Utilities;
using Implem.Pleasanter.Middlewares;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Implem.Pleasanter.NetCore
{
    public class Startup
    {
        IConfiguration configuration;

        public Startup(IConfiguration configuration, IWebHostEnvironment env)
        {
            this.configuration = configuration;
            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
            Applications.StartTime = DateTime.Now;
            Applications.LastAccessTime = Applications.StartTime;
            Context.Init();
            var exceptions = Initializer.Initialize(
                path: env.ContentRootPath,
                assemblyVersion: Assembly.GetExecutingAssembly().GetName().Version.ToString());
            var context = InitializeContext();
            if (exceptions.Any())
            {
                exceptions.ForEach(e =>
                    new SysLogModel(
                        context: context,
                        e: e));
            }
            if (Parameters.RateLimit?.ValidationWarnings?.Count > 0)
            {
                foreach (var warning in Parameters.RateLimit.ValidationWarnings)
                {
                    new SysLogModel(
                        context: context,
                        method: nameof(Startup),
                        message: $"[RateLimit] {warning}",
                        sysLogType: SysLogModel.SysLogTypes.Warning);
                }
            }
            if (Parameters.Authentication.TrustedProxyParameters?.Enabled == true)
            {
                var forwardedHeaders = Parameters.Security.ForwardedHeaders;
                if ((forwardedHeaders?.KnownNetworks?.Count ?? 0) == 0
                    && (forwardedHeaders?.KnownProxies?.Count ?? 0) == 0)
                {
                    new SysLogModel(
                        context: context,
                        method: nameof(Startup),
                        message: "[TrustedProxy] KnownNetworks/KnownProxies are empty.",
                        sysLogType: SysLogModel.SysLogTypes.Warning);
                }
            }
            TrialLicenseUtilities.Initialize();
            LogManager.Setup()
                .LoadConfigurationFromAppSettings(environment: env.EnvironmentName)
                .SetupSerialization(ss => ss.RegisterObjectTransformation<SysLogModel>(s => SysLogModel.ToLogModel(context: context, sysLogModel: s)));
        }

        public void ConfigureServices(IServiceCollection services)
        {
            var context = new Context(
                request: false,
                sessionStatus: false,
                sessionData: false,
                user: false,
                item: false);
            if (Parameters.Security.AccessControlAllowOrigin?.Any() == true)
            {
                services.AddCors(options =>
                {
                    options.AddDefaultPolicy(
                        builder => builder
                            .AllowAnyMethod()
                            .AllowAnyHeader()
                            .WithOrigins(Parameters.Security.AccessControlAllowOrigin.ToArray()));
                });
            }
            services.AddControllersWithViews();
            services.AddDistributedMemoryCache();
            services.AddMvc().AddSessionStateTempDataProvider();
            services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(Parameters.Session.RetentionPeriod);
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = Parameters.Security.SecureCookies
                    ? CookieSecurePolicy.Always
                    : CookieSecurePolicy.SameAsRequest;
            });
            var mvcBuilder = services.AddMvc(
                options =>
                {
                    options.Filters.Add(new HandleErrorExAttribute());
                    options.Filters.Add(new AuthorizeFilter(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build()));
                    options.Filters.Add(new CheckContextAttributes());
                    if (Parameters.Service.RequireHttps)
                    {
                        options.Filters.Add(new Microsoft.AspNetCore.Mvc.RequireHttpsAttribute());
                    }
                });
            if (Authentications.SAML())
            {
                services
                    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                    .AddCookie(o =>
                    {
                        o.LoginPath = new PathString("/users/login");
                        o.ExpireTimeSpan = TimeSpan.FromMinutes(Parameters.Session.RetentionPeriod);
                    })
                    .AddSaml2(options =>
                    {
                        Saml.SetSPOptions(options: options);
                        Saml.RegisterSamlConfiguration(
                            context: context,
                            options: options);
                    });
            }
            else
            {
                services
                    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                    .AddCookie(o =>
                    {
                        o.LoginPath = new PathString("/users/login");
                        o.ExpireTimeSpan = TimeSpan.FromMinutes(Parameters.Session.RetentionPeriod);

                        if (!Parameters.Security.ShowLoginPageOnAuthError)
                        {
                            o.Events = new CookieAuthenticationEvents
                            {
                                OnRedirectToLogin = context =>
                                {
                                    context.Response.StatusCode = StatusCodes.Status404NotFound;

                                    return Task.CompletedTask;
                                }
                            };
                        }

                    });
            }
            services.AddSingleton<ITicketStore, AuthenticationTicketStore>();
            services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
                .Configure<ITicketStore>((options, store) => options.SessionStore = store);
            if (Parameters.Security.SecureCookies)
            {
                services.Configure<CookiePolicyOptions>(options =>
                {
                    options.Secure = CookieSecurePolicy.Always;
                });
            }
            foreach (var path in GetExtendedLibraryPaths())
            {
                if (Directory.Exists(path))
                {
                    foreach (var assembly in Directory.GetFiles(path, "*.dll").Select(dll => Assembly.LoadFrom(dll)).ToArray())
                    {
                        mvcBuilder.AddApplicationPart(assembly);
                        assembly.GetType("Implem.Pleasanter.NetCore.ExtendedLibrary.ExtendedLibrary")?
                            .GetMethod("Initialize")?
                            .Invoke(null, null);
                    }
                }
            }
            services.Configure<FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = int.MaxValue;
            });
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                ConfigureIISIntegration(services);
            }
            ConfigureMcpServer(services);
            ConfigureRateLimiters(services);
            ConfigureTelemetry(services);
            services.Configure<KestrelServerOptions>(options =>
            {
                options.AllowSynchronousIO = true;
                options.Limits.MaxRequestBodySize = Parameters.Service.MaxRequestBodySize;
            })
            .Configure<KestrelServerOptions>(configuration.GetSection("Kestrel"));
            if (Parameters.Security.HealthCheck.Enabled)
            {
                services
                    .AddHealthChecks()
                    .AddWarmupHealthCheck()
                    .AddDatabaseHealthCheck(
                        enableDatabaseCheck: Parameters.Security.HealthCheck.EnableDatabaseCheck,
                        dbms: Parameters.Rds.Dbms,
                        conStr: Parameters.Rds.UserConnectionString,
                        healthQuery: Parameters.Security.HealthCheck.HealthQuery ?? "select 1;");
            }
            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders =
                    ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                if (Parameters.Security.ForwardedHeaders?.KnownNetworks is { } knownNetworks)
                {
                    foreach (var networkStr in knownNetworks)
                    {
                        if (System.Net.IPNetwork.TryParse(networkStr?.Trim(), out var network))
                        {
                            options.KnownIPNetworks.Add(network);
                        }
                    }
                }

                if (Parameters.Security.ForwardedHeaders?.KnownProxies is { } knownProxies)
                {
                    foreach (var proxyStr in knownProxies)
                    {
                        if (System.Net.IPAddress.TryParse(proxyStr?.Trim(), out var proxy))
                        {
                            options.KnownProxies.Add(proxy);
                        }
                    }
                }
            });
            services.Configure<HostOptions>(options =>
            {
                options.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore;
            });
            services.AddHostedService<ApplicationWarmupHostedService>();
            services.AddHostedService<CustomQuartzHostedService>();
            var blobContainerUri = Parameters.Security.AspNetCoreDataProtection?.BlobContainerUri;
            var keyIdentifier = Parameters.Security.AspNetCoreDataProtection?.KeyIdentifier;
            var keyValueStoreConnectionString = Parameters.Security.AspNetCoreDataProtection?.KeyValueStoreConnectionString;
            if (!blobContainerUri.IsNullOrEmpty()
                && !keyIdentifier.IsNullOrEmpty())
            {
                var blobContainer = new BlobContainerClient(new Uri(blobContainerUri), new DefaultAzureCredential());
                blobContainer.CreateIfNotExists();
                var blobClient = blobContainer.GetBlobClient(Parameters.Security.AspNetCoreDataProtection?.KeyFileName ?? "keys.xml");
                services
                    .AddDataProtection()
                    .SetApplicationName(Implem.Libraries.Utilities.Environments.ServiceName)
                    .PersistKeysToAzureBlobStorage(blobClient)
                    .ProtectKeysWithAzureKeyVault(new Uri(keyIdentifier), new DefaultAzureCredential());
            }
            else if (!keyValueStoreConnectionString.IsNullOrEmpty())
            {
                ValidateAspNetCoreDataProtectionKeyValueStoreParameters(keyValueStoreConnectionString);
                services
                    .AddDataProtection()
                    .SetApplicationName(Implem.Libraries.Utilities.Environments.ServiceName)
                    .PersistKeysToStackExchangeRedis(
                        DataProtectionForRedisConnection.Connection,
                        GetAspNetCoreDataProtectionKeyValueStoreKeyName());
                AddAspNetCoreDataProtectionXmlEncryptor(services);
            }
            else
            {
                SetDefaultAspNetCoreDataProtectionXmlAesKey();
                services
                    .AddDataProtection()
                    .SetApplicationName(Implem.Libraries.Utilities.Environments.ServiceName);
                services
                    .AddOptions<KeyManagementOptions>()
                    .Configure<IServiceScopeFactory>((options, factory) =>
                    {
                        options.XmlRepository = new AspNetCoreKeyManagementXmlRepository();
                        options.XmlEncryptor = new AspNetCoreKeyManagementXmlEncryptor();
                    });
            }
            if (Parameters.Security.HttpStrictTransportSecurity?.Enabled == true)
            {
                services.AddHsts(options =>
                {
                    options.Preload = Parameters.Security.HttpStrictTransportSecurity.Preload;
                    options.IncludeSubDomains = Parameters.Security.HttpStrictTransportSecurity.IncludeSubDomains;
                    options.MaxAge = Parameters.Security.HttpStrictTransportSecurity.MaxAge;
                    if (Parameters.Security.HttpStrictTransportSecurity.ExcludeHosts != null)
                    {
                        foreach (var host in Parameters.Security.HttpStrictTransportSecurity.ExcludeHosts)
                        {
                            options.ExcludedHosts.Add(host);
                        }
                    }
                });
            }
            services.AddOutputCache(options =>
            {
                options.AddBasePolicy(builder => builder.NoCache());
                options.AddPolicy("imageCache", builder => builder.Expire(System.TimeSpan.FromSeconds(Parameters.OutputCache.OutputCacheControl.OutputCacheDuration)));
            });
            services.AddAntiforgery(options =>
            {
                options.HeaderName = "X-CSRF-TOKEN";
            });
            services.AddHttpClient();
            services.AddHttpContextAccessor();
            services.AddSingleton<ICaptchaServiceFactory, CaptchaServiceFactory>();
            services.AddScoped<ICaptchaVerificationService, CaptchaVerificationService>();
            services.AddFido2(options =>
            {
                options.Origins = Parameters.Authentication.PasskeyParameters.Origins;
                options.ServerDomain = Parameters.Authentication.PasskeyParameters.ServerDomain;
                options.ServerName = Parameters.Authentication.PasskeyParameters.ServerName;
            });
        }

        private void ConfigureIISIntegration(IServiceCollection services)
        {
            try
            {
                services.Configure<IISServerOptions>(options =>
                {
                    options.AllowSynchronousIO = true;
                    options.MaxRequestBodySize = Parameters.Service.MaxRequestBodySize;
                });
            }
            catch (TypeLoadException ex)
            {
                LogManager.GetCurrentClassLogger().Debug(ex,
                    "IISServerOptions not available - skipping IIS configuration");
            }
            services.AddHttpClient();
        }

        private static void ConfigureMcpServer(IServiceCollection services)
        {
            if (Parameters.McpServer?.Enabled == true)
            {
                var options = new JsonSerializerOptions(McpJsonUtilities.DefaultOptions);
                options.Converters.Add(new ColumnFilterHashJsonConverter());
                services.AddMcpServer()
                    .WithHttpTransport()
                    .WithToolsFromAssembly(serializerOptions: options)
                    .WithPromptsFromAssembly()
                    .WithResourcesFromAssembly()
                    .WithRequestFilters(requestFilters =>
                    {
                        requestFilters.AddListToolsFilter(next => async (context, cancellationToken) =>
                        {
                            var result = await next(context, cancellationToken);
                            if (result?.Tools != null)
                            {
                                ColumnFilterHashInputSchemaUtilities.Correct(result.Tools);
                                result.Tools = result.Tools
                                    .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
                                    .ToList();
                            }
                            return result;
                        });
                    });
            }
        }

        private static void ConfigureRateLimiters(IServiceCollection services)
        {
            var bodyRateLimit = Parameters.RateLimit;

            var hasRateLimitLicense = Parameters.AllowRateLimit();
            var anyActive = hasRateLimitLicense && bodyRateLimit?.AnyActive == true;

            if (anyActive)
            {
                services.AddRateLimiter(options =>
                {
                    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                    if (bodyRateLimit.GlobalLimiter != null
                        && bodyRateLimit.GlobalLimiter.EffectiveMode(bodyRateLimit.Mode) == "On")
                    {
                        options.GlobalLimiter = Libraries.RateLimit.BodyRateLimitHelper.BuildGlobalLimiter(bodyRateLimit);
                    }

                    foreach (var name in Libraries.RateLimit.BodyRateLimitHelper.PolicyNames)
                    {
                        var policyName = name;
                        options.AddPolicy(policyName, ctx =>
                            Libraries.RateLimit.BodyRateLimitHelper.BuildPolicy(ctx, policyName));
                    }

                    options.OnRejected = Libraries.RateLimit.BodyRateLimitHelper.OnRejectedAsync;
                });
            }

            if (hasRateLimitLicense
                && (bodyRateLimit?.AnyActive == true || bodyRateLimit?.AnyLogOnly == true))
            {
                services.AddHostedService<Libraries.RateLimit.BodyRateLimitMetricsSnapshotService>();
            }
        }

        private static void ConfigureTelemetry(IServiceCollection services)
        {
            void SetEndpoint(OtlpExporterOptions exporter, string path) {
                if (Parameters.Telemetry.UseGrpc)
                {
                    exporter.Protocol = OtlpExportProtocol.Grpc;
                    exporter.Endpoint = new Uri(Parameters.Telemetry.Endpoint, UriKind.Absolute);
                }
                else
                {
                    if (!path.StartsWith('/'))
                    {
                        throw new InvalidOperationException("Parameters.Telemetry.*Path: Please start with a slash.");
                    }

                    exporter.Protocol = OtlpExportProtocol.HttpProtobuf;
                    exporter.Endpoint = new Uri(string.Concat(Parameters.Telemetry.Endpoint, path), UriKind.Absolute);
                }
            }

            if (Parameters.Telemetry.Enabled)
            {
                if (!Parameters.Telemetry.Endpoint.StartsWith("http:", StringComparison.OrdinalIgnoreCase) && !Parameters.Telemetry.Endpoint.StartsWith("https:", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Parameters.Telemetry.Endpoint: Only HTTP and HTTPS are supported.");
                }
                else if (Parameters.Telemetry.Endpoint.Contains('?') || Parameters.Telemetry.Endpoint.Contains('#'))
                {
                    throw new InvalidOperationException("Parameters.Telemetry.Endpoint: Please not include queries or fragments.");
                }
                else if (Parameters.Telemetry.Endpoint.EndsWith('/'))
                {
                    throw new InvalidOperationException("Parameters.Telemetry.Endpoint: Please not include a slash at the end.");
                }

                var telemetry = services.AddOpenTelemetry();

                telemetry.ConfigureResource((resource) => {
                    if (Parameters.Telemetry.ServiceName != null)
                    {
                        resource.AddService(Parameters.Telemetry.ServiceName);
                    }

                    if (Parameters.Telemetry.ResourceAttributes != null)
                    {
                        var attributes = new Dictionary<string, object>();

                        foreach (var item in Parameters.Telemetry.ResourceAttributes.Split(',', StringSplitOptions.RemoveEmptyEntries))
                        {
                            var parts = item.Split('=', 2);

                            if (parts.Length != 2 || parts[0].Length == 0)
                            {
                                throw new InvalidOperationException("Parameters.Telemetry.ResourceAttributes: The key has a length of 0 or input contains item other than key and value.");
                            }

                            attributes[parts[0]] = parts[1];
                        }

                        resource.AddAttributes(attributes);
                    }
                });

                if (Parameters.Telemetry.MetricsEnabled)
                {
                    telemetry.WithMetrics((metrics) => {
                        metrics.AddMeter("*");
                        metrics.AddOtlpExporter((exporter) => {
                            SetEndpoint(exporter, Parameters.Telemetry.MetricsPath ?? "/v1/metrics");
                        });
                    });
                }

                if (Parameters.Telemetry.LogsEnabled)
                {
                    telemetry.WithLogging((logging) => {
                        logging.AddOtlpExporter((exporter) => {
                            SetEndpoint(exporter, Parameters.Telemetry.LogsPath ?? "/v1/logs");
                        });
                    }, (options) => {
                        options.IncludeFormattedMessage = true;
                        options.IncludeScopes = true;
                        options.ParseStateValues = true;
                    });
                }

                if (Parameters.Telemetry.TracesEnabled)
                {
                    telemetry.WithTracing((tracing) => {
                        tracing.SetSampler(new AlwaysOnSampler());
                        tracing.AddSource("*");
                        tracing.AddOtlpExporter((exporter) => {
                            SetEndpoint(exporter, Parameters.Telemetry.TracesPath ?? "/v1/traces");
                        });
                    });
                }
            }
        }

        private static void SetDefaultAspNetCoreDataProtectionXmlAesKey()
        {
            var aspNetCoreDataProtection = Parameters.Security.AspNetCoreDataProtection;
            if (aspNetCoreDataProtection != null
                && aspNetCoreDataProtection.XmlAesKey.IsNullOrEmpty())
            {
                aspNetCoreDataProtection.XmlAesKey = Parameters.Service.Name;
            }
        }

        private static void ValidateAspNetCoreDataProtectionKeyValueStoreParameters(string keyValueStoreConnectionString)
        {
            var xmlAesKey = Parameters.Security.AspNetCoreDataProtection?.XmlAesKey;
            if (!keyValueStoreConnectionString.IsNullOrEmpty()
                && xmlAesKey.IsNullOrEmpty())
            {
                throw new InvalidOperationException(
                    "Security.AspNetCoreDataProtection.XmlAesKey is required when Security.AspNetCoreDataProtection.KeyValueStoreConnectionString is set.");
            }
        }

        private static string GetAspNetCoreDataProtectionKeyValueStoreKeyName()
        {
            return Strings.CoalesceEmpty(
                Parameters.Security.AspNetCoreDataProtection?.KeyValueStoreKeyName,
                $"{Implem.Libraries.Utilities.Environments.ServiceName}:DataProtection-Keys");
        }

        private static void AddAspNetCoreDataProtectionXmlEncryptor(IServiceCollection services)
        {
            services
                .AddOptions<KeyManagementOptions>()
                .Configure<IServiceScopeFactory>((options, factory) =>
                {
                    options.XmlEncryptor = new AspNetCoreKeyManagementXmlEncryptor();
                });
        }

        private IEnumerable<string> GetExtendedLibraryPaths()
        {
            var list = new List<string>();
            var basePath = Path.Combine(Path.GetDirectoryName(Assembly.GetEntryAssembly().Location), "ExtendedLibraries");
            if (Directory.Exists(basePath))
            {
                list.Add(basePath);
                list.AddRange(Directory.GetDirectories(basePath));
            }
            return list;
        }

        public void Configure(
            IApplicationBuilder app,
            IWebHostEnvironment env,
            IHostApplicationLifetime lifetime)
        {
            SiteInfo.ApplicationLifetime = lifetime;
            app.UseTrustedProxySourceIpCapture();
            app.UseForwardedHeaders();
            if (Parameters.Service.DisableHtmlCache == true)
            {
                app.UseNoCacheHtml();
            }
            app.UseCurrentRequestContext();
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/errors/internalservererror");
            }
            app.UseHsts();
            app.UseSecurityHeadersMiddleware();
            var cspSettings = Parameters.Security.ContentSecurityPolicy;
            var cspEnabled = cspSettings.Enabled
                || cspSettings.ReportOnlyEnabled;
            if (cspSettings.IsSettings() && cspEnabled)
            {
                app.Use(async (context, next) =>
                {
                    var nonce = CreateNonceValue();
                    var cspHeaderValues = cspSettings.GetHeaderValues(
                        nonce: nonce,
                        isDevelopment: env.IsDevelopment());
                    context.Items["Nonce"] = nonce;
                    if (cspSettings.Enabled)
                    {
                        context.Response.Headers.ContentSecurityPolicy = cspHeaderValues;
                    }
                    if (cspSettings.ReportOnlyEnabled)
                    {
                        context.Response.Headers.ContentSecurityPolicyReportOnly = cspHeaderValues;
                    }
                    await next();
                });
            }
            app.Use(Invoke);
            app.UseStatusCodePages(context =>
            {
                var statusCode = context.HttpContext.Response.StatusCode;
                if (IsScimStatusCodePage(context.HttpContext.Request, statusCode))
                {
                    var error = ScimResponse.Error(
                        statusCode: statusCode,
                        detail: statusCode == StatusCodes.Status404NotFound
                            ? "Resource not found"
                            : "Method not allowed");
                    context.HttpContext.Response.ContentType = error.ContentType;
                    return context.HttpContext.Response.WriteAsync(error.Content);
                }
                var isAjax401 = statusCode == 401
                    && !context.HttpContext.User.Identity.IsAuthenticated
                    && context.HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest";
                if (isAjax401)
                {
                    context.HttpContext.Response.StatusCode = 403;
                    context.HttpContext.Response.ContentType = "application/json";
                    context.HttpContext.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(new
                    {
                        Message = Libraries.Responses.Displays.Unauthorized(context: new Context())
                    }));
                }
                else
                {
                    var redirectPath = statusCode switch
                    {
                        429 => null,
                        400 or 405 => "/errors/badrequest",
                        401 => "/users/login",
                        403 => "/errors/forbidden",
                        404 => "/errors/notfound",
                        500 => "/errors/internalservererror",
                        >= 400 and < 500 => "/errors/badrequest",
                        _ => "/errors/internalservererror"
                    };
                    if (redirectPath != null)
                    {
                        context.HttpContext.Response.Redirect(redirectPath);
                    }
                }
                return Task.CompletedTask;
            });
            app.UsePathBase(configuration["pathBase"]);
            app.UseStaticFiles();
            app.UseCookiePolicy();
            if (ScimSwaggerEnabled())
            {
                const string scimSwaggerJsonPath = "/scim/swagger/v1/swagger.json";
                app.Map(scimSwaggerJsonPath, appBuilder =>
                {
                    appBuilder.Run(async context =>
                    {
                        var pathBase = context.Request.PathBase.Value;
                        if (pathBase?.EndsWith(scimSwaggerJsonPath, StringComparison.OrdinalIgnoreCase) == true)
                        {
                            pathBase = pathBase[..^scimSwaggerJsonPath.Length];
                        }
                        context.Response.ContentType = "application/json; charset=utf-8";
                        await context.Response.WriteAsync(
                            ScimOpenApiDocument
                                .Create($"{context.Request.Scheme}://{context.Request.Host}{pathBase}")
                                .ToString(Newtonsoft.Json.Formatting.None));
                    });
                });
                app.UseSwaggerUI(options =>
                {
                    options.RoutePrefix = "scim/swagger";
                    options.SwaggerEndpoint("v1/swagger.json", "Pleasanter SCIM API v1");
                    options.DocumentTitle = "Pleasanter SCIM API";
                    options.DisplayRequestDuration();
                });
            }
            app.UseRouting();

            if (env.IsDevelopment())
            {
                app.Use(async (context, next) =>
                {
                    await next.Invoke();

                    var loggerFactory = context.RequestServices.GetRequiredService<ILoggerFactory>();
                    var logger = loggerFactory.CreateLogger("RoutingDebugMiddleware");

                    var endpoint = context.GetEndpoint();
                    if (endpoint != null)
                    {
                        var routeName = endpoint.Metadata.GetMetadata<IRouteNameMetadata>()?.RouteName;
                        var routePattern = (endpoint as RouteEndpoint)?.RoutePattern.RawText;

                        logger.LogInformation(
                            "Path: {Path}, Matched Route Name: '{RouteName}', Pattern: '{RoutePattern}'",
                            context.Request.Path,
                            routeName ?? "N/A",
                            routePattern ?? "N/A"
                        );
                    }
                    else
                    {
                        logger.LogWarning("Path: {Path} -> No endpoint matched.", context.Request.Path);
                    }
                });
            }

            app.UseCors();
            app.UseWarmupGateMiddleware();
            if (Parameters.McpServer?.Enabled == true)
            {
                var mcpRateLimit = Parameters.McpServer.RateLimit;
                if (mcpRateLimit?.AnyEnabled == true)
                {
                    app.UseWhen(
                        context => context.Request.Path.StartsWithSegments(McpConstants.BasePath),
                        appBuilder => appBuilder.UseMcpRateLimitMiddleware(mcpRateLimit));
                }
                app.UseMcpContextMiddleware();
            }

            if (Parameters.OutputCache.OutputCacheControl != null && !Parameters.OutputCache.OutputCacheControl.NoOutputCache)
            {
                app.UseOutputCache();
            }
            app.UseSession();
            app.UseAuthentication();
            app.UseTrustedProxyAuthentication();
            app.UseAuthorization();
            var hasRateLimitLicense = Parameters.AllowRateLimit();
            var bodyAnyActive = hasRateLimitLicense && Parameters.RateLimit?.AnyActive == true;
            var bodyAnyLogOnly = hasRateLimitLicense && Parameters.RateLimit?.AnyLogOnly == true;
            if (bodyAnyActive)
            {
                app.UseWhen(
                    context => !context.Request.Path.StartsWithSegments(McpConstants.BasePath),
                    appBuilder => appBuilder.UseRateLimiter());
            }
            if (bodyAnyLogOnly)
            {
                app.UseBodyRateLimitObserver();
            }
            app.UseSessionMiddleware();
            app.UseEndpoints(endpoints =>
            {

                if (env.IsDevelopment())
                {
                    endpoints.MapGet("/debug/routes", async context =>
                    {
                        var provider = context.RequestServices.GetRequiredService<IActionDescriptorCollectionProvider>();

                        var routes = provider.ActionDescriptors.Items.Select(d =>
                        {
                            d.RouteValues.TryGetValue("controller", out var controllerName);
                            d.RouteValues.TryGetValue("action", out var actionName);
                            d.RouteValues.TryGetValue("page", out var pageName);

                            return new
                            {
                                DisplayName = d.DisplayName,
                                Template = d.AttributeRouteInfo?.Template,
                                Controller = controllerName,
                                Action = actionName,
                                Page = pageName,
                                HttpMethods = d.ActionConstraints?.OfType<HttpMethodActionConstraint>().FirstOrDefault()?.HttpMethods.FirstOrDefault(),
                            };
                        })
                        .Where(r => r.DisplayName != null)
                        .OrderBy(r => r.Controller)
                        .ThenBy(r => r.Action)
                        .ToList();

                        await context.Response.WriteAsJsonAsync(routes, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                    });
                }
                endpoints.MapRazorPages();
                if (Parameters.Security.HealthCheck.Enabled)
                {
                    endpoints.MapDefaultHealthChecks(
                        enableDetailedResponse: Parameters.Security.HealthCheck.EnableDetailedResponse,
                        requireHosts: Parameters.Security.HealthCheck.RequireHosts);
                }
                endpoints.MapControllerRoute(
                    name: "FormBinaries",
                    pattern: "{reference}/{guid}/{controller}/{action}",
                    defaults: new
                    {
                        Reference = "Forms"
                    },
                    constraints: new
                    {
                        Reference = "[A-Za-z][A-Za-z0-9_]*",
                        Guid = "[A-Fa-f0-9]{32}", // ハイフン無しGUID
                        Controller = "FormBinaries",
                        Action = "[A-Za-z][A-Za-z]*"
                    }
                );
                endpoints.MapControllerRoute(
                    name: "Default",
                    pattern: "{controller}/{action}",
                    defaults: new
                    {
                        Controller = "Items",
                        Action = "Index"
                    },
                    constraints: new
                    {
                        Controller = "[A-Za-z][A-Za-z0-9_]*",
                        Action = "[A-Za-z][A-Za-z0-9_]*"
                    }
                );
                endpoints.MapControllerRoute(
                    name: "Others",
                    pattern: "{reference}/{id}/{controller}/{action}",
                    defaults: new
                    {
                        Action = "Index"
                    },
                    constraints: new
                    {
                        Reference = "[A-Za-z][A-Za-z0-9_]*",
                        Id = "[0-9]+",
                        Controller = "Binaries|PublishBinaries|OutgoingMails",
                        Action = "[A-Za-z][A-Za-z0-9_]*"
                    }
                );
                endpoints.MapControllerRoute(
                    name: "Item",
                    pattern: "{controller}/{id}/{action}",
                    defaults: new
                    {
                        Controller = "Items",
                        Action = "Edit"
                    },
                    constraints: new
                    {
                        Id = "[0-9]+",
                        Action = "[A-Za-z][A-Za-z0-9_]*"
                    }
                );
                endpoints.MapControllerRoute(
                    name: "Binaries",
                    pattern: "{controller}/{guid}/{action}",
                    defaults: new
                    {
                        Controller = "Binaries"
                    },
                    constraints: new
                    {
                        Guid = "[A-Za-z0-9]+",
                        Action = "[A-Za-z][A-Za-z0-9_]*"
                    }
                );
                endpoints.MapControllerRoute(
                    name: "BinariesUpload",
                    pattern: "binaries/upload",
                    defaults: new
                    {
                        Controller = "Binaries",
                        Action = "Upload"
                    },
                    constraints: new
                    {
                        Guid = "[A-Za-z0-9]+",
                        Action = "[A-Za-z][A-Za-z0-9_]*"
                    }
                );
                if (Parameters.McpServer?.Enabled == true)
                {
                    endpoints.MapMcp(McpConstants.BasePath);
                }
            });
        }

        private static bool ScimSwaggerEnabled()
        {
            return ScimFeatureUtilities.SwaggerEnabled();
        }

        private static Context InitializeContext()
        {
            return new Context(
                tenantId: 0,
                request: false)
            {
                Controller = "Startup.cs",
                Action = "Initialize",
                Id = 0
            };
        }

        public async Task Invoke(HttpContext httpContext, Func<Task> next)
        {
            try
            {
                await next.Invoke();
            }
            catch (Exception error)
            {
                try
                {
                    Context context;
                    try
                    {
                        context = new Context();
                    }
                    catch
                    {
                        context = new Context(
                            request: true,
                            sessionStatus: false,
                            sessionData: false,
                            user: false,
                            item: false,
                            setPermissions: false);
                    }
                    var log = new SysLogModel(context: context);
                    log.SysLogType = SysLogModel.SysLogTypes.Exception;
                    log.ErrMessage = error.Message;
                    log.ErrStackTrace = Parameters.SysLog.OutputErrorDetails
                        ? error.ToString()
                        : error.StackTrace;
                    log.Finish(context: context);
                }
                catch (Exception ex)
                {
                    var logger = LogManager.GetLogger("syslogs");
                    logger.Error(error, "Global exception occurred.");
                    logger.Error(ex, "Exception logging failed.");
                }
                throw;
            }
        }

        private void OnShutdown()
        {
            var context = new Context();
            var log = new SysLogModel(context: context);
            log.Finish(context: context);
        }

        private bool IsScimStatusCodePage(HttpRequest request, int statusCode)
        {
            if (statusCode != StatusCodes.Status404NotFound
                && statusCode != StatusCodes.Status405MethodNotAllowed)
            {
                return false;
            }
            if (request.Path.StartsWithSegments("/scim"))
            {
                return true;
            }
            var pathBase = configuration["pathBase"];
            return !string.IsNullOrWhiteSpace(pathBase)
                && request.Path.StartsWithSegments(pathBase, out var remainingPath)
                && remainingPath.StartsWithSegments("/scim");
        }

        private string CreateNonceValue()
        {
            var nonceBytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(nonceBytes);
            }
            return Convert.ToBase64String(nonceBytes);
        }
    }

    public class SessionMiddleware(RequestDelegate next)
    {
        public async Task Invoke(HttpContext httpContext)
        {
            if (string.IsNullOrWhiteSpace(Context.GetSessionGuidFromCookie()))
            {
                SetClientId();
                Context context;
                try
                {
                    context = SessionStartContext();
                }
                catch (InvalidDataException ex)
                {
                    httpContext.Response.StatusCode = 400;
                    await httpContext.Response.WriteAsJsonAsync(new { ex.Message });
                    return;
                }
                SessionUtilities.SetStartTime(context: context);
                if (WindowsAuthenticated(context))
                {
                    context.RotateSessionGuid();
                    Ldap.UpdateOrInsert(
                        context: context,
                        loginId: context.LoginId);
                    context.Set();
                }
                if (context.Authenticated)
                {
                    StatusesInitializer.Initialize(context: context);
                }
                switch (httpContext.Request.Path.Value.ToLower())
                {
                    case "~/backgroundtasks/do":
                    case "~/reminderschedules/remind":
                        break;
                    default:
                        break;
                }
            }
            await next.Invoke(httpContext);
        }

        private static Context SessionStartContext()
        {
            return new Context()
            {
                Controller = "Startup.cs",
                Action = "Session_Start",
                Id = 0
            };
        }

        private static void SetClientId()
        {
            if (Parameters.SysLog.ClientId &&
                AspNetCoreCurrentRequestContext.AspNetCoreHttpContext.Current?.Request.Cookies["Pleasanter_ClientId"] == null)
            {
                AspNetCoreCurrentRequestContext.AspNetCoreHttpContext.Current?.Response.Cookies.Append(
                    "Pleasanter_ClientId",
                    Strings.NewGuid(),
                    new CookieOptions()
                    {
                        Expires = DateTime.UtcNow.AddDays(400),
                        Secure = true
                    });
            }
        }

        private static bool WindowsAuthenticated(Context context)
        {
            return Authentications.Windows(context: context)
                && !context.LoginId.IsNullOrEmpty()
                && (!Parameters.Authentication.RejectUnregisteredUser
                || context.Authenticated);
        }
    }

    public static class SessionMiddlewareExtensions
    {
        public static IApplicationBuilder UseSessionMiddleware(this IApplicationBuilder app)
        {
            return app.UseMiddleware<SessionMiddleware>();
        }
    }

    public class SecurityHeadersMiddleware
    {
        private readonly RequestDelegate _next;

        public SecurityHeadersMiddleware(RequestDelegate next)
        {
            _next = next;
        }
        public Task Invoke(HttpContext context)
        {
            context.Response.Headers.Append("X-Frame-Options", new StringValues("SAMEORIGIN"));
            context.Response.Headers.Append("X-Xss-Protection", new StringValues("1; mode=block"));
            context.Response.Headers.Append("X-Content-Type-Options", new StringValues("nosniff"));
            if (Parameters.Security.SecureCacheControl != null)
            {
                if (Parameters.Security.SecureCacheControl.NoCache
                    || Parameters.Security.SecureCacheControl.NoStore
                    || Parameters.Security.SecureCacheControl.Private
                    || Parameters.Security.SecureCacheControl.MustRevalidate)
                {
                    context.Response.GetTypedHeaders().CacheControl =
                        new Microsoft.Net.Http.Headers.CacheControlHeaderValue()
                        {
                            NoCache = Parameters.Security.SecureCacheControl.NoCache,
                            NoStore = Parameters.Security.SecureCacheControl.NoStore,
                            Private = Parameters.Security.SecureCacheControl.Private,
                            MustRevalidate = Parameters.Security.SecureCacheControl.MustRevalidate
                        };
                }
                if (Parameters.Security.SecureCacheControl.PragmaNoCache)
                {
                    context.Response.Headers.Append("Pragma", new StringValues("no-cache"));
                }
            }
            return _next(context);
        }
    }

    public static class SecurityHeadersMiddlewareExtensions
    {
        public static IApplicationBuilder UseSecurityHeadersMiddleware(this IApplicationBuilder app)
        {
            return app.UseMiddleware<SecurityHeadersMiddleware>();
        }
    }
}
