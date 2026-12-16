using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Implem.DisplayAccessor;
using Implem.Factory;
using Implem.Libraries.Classes;
using Implem.Libraries.DataSources.SqlServer;
using Implem.Libraries.Exceptions;
using Implem.Libraries.Utilities;
using Implem.ParameterAccessor.Parts;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
namespace Implem.DefinitionAccessor
{
    public class Initializer
    {
        private static string ParametersPath { get; set; }

        public static List<Exception> Initialize(
            string path,
            string assemblyVersion,
            string setLanguage = null,
            string setTimeZone = null,
            bool codeDefiner = false,
            bool pleasanterTest = false,
            bool setSaPassword = false,
            bool setRandomPassword = false)
        {
            var exceptions = new List<Exception>();
            Environments.CodeDefiner = codeDefiner;
            Environments.PleasanterTest = pleasanterTest;
            Environments.CurrentDirectoryPath = path != null
                ? path
                : GetSourcePath();
            ParametersPath = Path.Combine(
                Environments.CurrentDirectoryPath,
                "App_Data",
                "Parameters");
            SetRdsPassword(setSaPassword, setRandomPassword);
            SetParameters();
            Environments.ServiceName = Parameters.Service.Name;
            SetRdsParameters();
            SetMigrationParameters();
            Environments.MachineName = $"{Environment.MachineName}:{Environment.OSVersion}";
            Environments.Application =
                Assembly.GetExecutingAssembly().ManifestModule.Name.FileNameOnly();
            Environments.AssemblyVersion = assemblyVersion;
            SetDefinitions();
            SetSqls();
            PatchParameters();
            ApplyPatchedEnvironmentDefaults();
            WriteToServiceJson(setTimeZone, setLanguage);
            SetTimeZone();
            SetLanguage();
            DateTimes.FirstDayOfWeek = Parameters.General.FirstDayOfWeek;
            DateTimes.FirstMonth = Parameters.General.FirstMonth;
            DateTimes.MinTime = Parameters.General.MinTime;
            DateTimes.MaxTime = Parameters.General.MaxTime;
            SetBundleVersions();
            DeleteTemporaryFiles(exceptions: exceptions);
            return exceptions;
        }

        private static void SetRdsPassword(bool setRdsPassword, bool setRandomPassword)
        {
            if (setRdsPassword)
            {
                Console.WriteLine("Please enter the SA password.");
                var rdsParameters = Files.Read(JsonFilePath("Rds"));
                rdsParameters = Regex.Replace(
                    rdsParameters,
                    "(?<=UID\\=sa;PWD\\=).*?(?=;)",
                    Console.ReadLine());
                if (setRandomPassword)
                {
                    rdsParameters = Regex.Replace(
                        rdsParameters,
                        "(?<=UID\\=#ServiceName#_Owner;PWD\\=).*?(?=;)",
                        Strings.NewGuid());
                    rdsParameters = Regex.Replace(
                        rdsParameters,
                        "(?<=UID\\=#ServiceName#_User;PWD\\=).*?(?=;)",
                        Strings.NewGuid());
                }
                rdsParameters.Write(JsonFilePath("Rds"));
            }
        }

        public static void SetParameters()
        {
            Parameters.Env = Read<Env>(
                required: false,
                patch: false);
            Parameters.ParameterSetting = Read<ParameterSetting>(patch: false);
            if (Parameters.Env?.ParametersPath.IsNullOrEmpty() == false)
            {
                ParametersPath = Parameters.Env?.ParametersPath;
            }
            Parameters.Rds = Read<Rds>(patch: false);
            Parameters.AiConnect = Read<AiConnect>();
            Parameters.Api = Read<Api>();
            Parameters.Authentication = Read<Authentication>();
            Parameters.BackgroundJobs = Read<BackgroundJobs>(required: false);
            Parameters.BackgroundService = Read<BackgroundService>();
            Parameters.Quartz = Read<Quartz>(required: false);
            Parameters.BackgroundTask = Read<BackgroundTask>();
            Parameters.BinaryStorage = Read<BinaryStorage>();
            Parameters.CustomDefinitions = CustomDefinitionsHash();
            Parameters.Deleted = Read<Deleted>();
            Parameters.ExtendedAutoTestSettings = Read<AutoTestSettings>(
                required: false,
                patch: false);
            Parameters.ExtendedAutoTestScenarios = ExtendedAutoTestScenarios();
            Parameters.ExtendedAutoTestOperations = ExtendedAutoTestOperations();
            Parameters.ExtendedColumnDefinitions = ExtendedColumnDefinitions();
            Parameters.ExtendedColumnsSet = ExtendedColumnsSet();
            Parameters.ExtendedFields = ExtendedFields();
            Parameters.ExtendedHtmls = ExtendedHtmls();
            Parameters.ExtendedNavigationMenus = ExtendedNavigationMenus();
            Parameters.ExtendedScripts = ExtendedScripts();
            Parameters.ExtendedServerScripts = ExtendedServerScripts();
            Parameters.ExtendedSqls = ExtendedSqls();
            Parameters.ExtendedStyles = ExtendedStyles();
            Parameters.ExtendedPlugins = ExtendedPlugins();
            Parameters.ExtendedTags = ExtendedTags();
            Parameters.ExtendedStartGuides = ExtendedStartGuides();
            Parameters.Form = Read<Form>();
            Parameters.General = Read<General>();
            Parameters.GroupMembers = Read<GroupMembers>();
            Parameters.History = Read<History>();
            Parameters.Version = Read<ParameterAccessor.Parts.Version>();
            Parameters.Mail = Read<Mail>();
            Parameters.McpServer = Read<McpServer>();
            Parameters.RateLimit = Read<RateLimit>();
            Parameters.RateLimit?.Normalize();
            Parameters.Mobile = Read<Mobile>();
            Parameters.NavigationMenus = NavigationMenus();
            Parameters.Migration = Read<Migration>(patch: false);
            Parameters.MultiTenant = Read<MultiTenant>(required: false) ?? new MultiTenant();
            Parameters.Notification = Read<Notification>();
            Parameters.Permissions = Read<Permissions>();
            Parameters.Kvs = Read<Kvs>();
            Parameters.Registration = Read<Registration>();
            Parameters.Reminder = Read<Reminder>();
            Parameters.Script = Read<Script>();
            Parameters.Search = Read<Search>();
            Parameters.Scim = Read<Scim>(required: false) ?? new Scim();
            Parameters.Security = Read<Security>();
            Parameters.Service = Read<Service>();
            Parameters.Session = Read<Session>();
            Parameters.Site = Read<Site>();
            Parameters.SitePackage = Read<SitePackage>();
            Parameters.SummarySync = Read<SummarySync>();
            Parameters.SysLog = Read<SysLog>();
            Parameters.Telemetry = Read<Telemetry>();
            Parameters.TextEditorUI = Read<TextEditorUI>();
            Parameters.User = Read<User>();
            Parameters.UserTemplate = Read<CustomApps>();
            Parameters.Parameter = Read<Parameter>();
            Parameters.Locations = Read<Locations>();
            Parameters.Validation = Read<Validation>();
            Parameters.Dashboard = Read<Dashboard>();
            Parameters.GroupChildren = Read<GroupChildren>();
            Parameters.OutputCache = Read<OutputCache>();
            Parameters.PleasanterExtensions = Read<PleasanterExtensions>(required: false) ?? new();
            Parameters.Rds.SaConnectionString = Strings.CoalesceEmpty(
                Parameters.Rds.SaConnectionString,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Rds_SaConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Rds_ConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Rds_{Parameters.Rds.Dbms}_SaConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Rds_{Parameters.Rds.Dbms}_ConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Rds_SaConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Rds_ConnectionString"));
            Parameters.Rds.OwnerConnectionString = Strings.CoalesceEmpty(
                Parameters.Rds.OwnerConnectionString,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_OwnerConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Rds_ConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Rds_{Parameters.Rds.Dbms}_OwnerConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Rds_{Parameters.Rds.Dbms}_ConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Rds_OwnerConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Rds_ConnectionString"));
            Parameters.Rds.UserConnectionString = Strings.CoalesceEmpty(
                Parameters.Rds.UserConnectionString,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_UserConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Rds_ConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Rds_{Parameters.Rds.Dbms}_UserConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Rds_{Parameters.Rds.Dbms}_ConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Rds_UserConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Rds_ConnectionString"));
            Parameters.Rds.MySqlConnectingHost = Strings.CoalesceEmpty(
                Parameters.Rds.MySqlConnectingHost,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Rds_MySqlConnectingHost"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Rds_MySqlConnectingHost"));
            ApplyPatchedEnvironmentDefaults();
        }


        public static void ApplyPatchedEnvironmentDefaults()
        {
            if (!Environment.GetEnvironmentVariable("TRUSTED_PROXY_AUTH_ENABLED").IsNullOrWhiteSpace())
            {
                Parameters.Authentication.TrustedProxyParameters ??= new TrustedProxy();
                Parameters.Authentication.TrustedProxyParameters.Enabled = true;
            }
            var trustedProxyAuthHeader = Strings.CoalesceEmpty(
                Environment.GetEnvironmentVariable("TRUSTED_PROXY_AUTH_HEADER"),
                Parameters.Authentication.TrustedProxyParameters?.Header ?? string.Empty);
            if (!trustedProxyAuthHeader.IsNullOrEmpty())
            {
                Parameters.Authentication.TrustedProxyParameters ??= new TrustedProxy();
                Parameters.Authentication.TrustedProxyParameters.Header = trustedProxyAuthHeader;
            }
            Parameters.Mail.SmtpUserName = Strings.CoalesceEmpty(
                Parameters.Mail.SmtpUserName,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Mail_SmtpUserName"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Mail_SmtpUserName"));
            Parameters.Mail.SmtpPassword = Strings.CoalesceEmpty(
                Parameters.Mail.SmtpPassword,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Mail_SmtpPassword"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Mail_SmtpPassword"));
            Parameters.Mail.OAuthClientId = Strings.CoalesceEmpty(
                Parameters.Mail.OAuthClientId,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Mail_OAuthClientId"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Mail_OAuthClientId"));
            Parameters.Mail.OAuthClientSecret = Strings.CoalesceEmpty(
                Parameters.Mail.OAuthClientSecret,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Mail_OAuthClientSecret"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Mail_OAuthClientSecret"));
            Parameters.Mail.SendGrid.ApiKey = Strings.CoalesceEmpty(
                Parameters.Mail.SendGrid.ApiKey,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Mail_SendGrid_ApiKey"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Mail_SendGrid_ApiKey"));
            Parameters.Mail.AwsSes.AccessKeyId = Strings.CoalesceEmpty(
                Parameters.Mail.AwsSes.AccessKeyId,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Mail_AwsSes_AccessKeyId"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Mail_AwsSes_AccessKeyId"));
            Parameters.Mail.AwsSes.SecretAccessKey = Strings.CoalesceEmpty(
                Parameters.Mail.AwsSes.SecretAccessKey,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Mail_AwsSes_SecretAccessKey"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Mail_AwsSes_SecretAccessKey"));
            Parameters.Mail.AwsSes.SessionToken = Strings.CoalesceEmpty(
                Parameters.Mail.AwsSes.SessionToken,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Mail_AwsSes_SessionToken"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Mail_AwsSes_SessionToken"));
            if (Parameters.Mail.SmtpHost == "smtp.sendgrid.net"
                && Parameters.Mail.Provider == MailProvider.Smtp)
            {
                Parameters.Mail.Provider = MailProvider.SendGrid;
                Parameters.Mail.SendGrid.ApiKey = Strings.CoalesceEmpty(
                    Parameters.Mail.SendGrid.ApiKey,
                    Parameters.Mail.SmtpPassword);
            }
            Parameters.General.HtmlUrlPrefix = Strings.CoalesceEmpty(
                Parameters.General.HtmlUrlPrefix,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_HtmlUrlPrefix"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_HtmlUrlPrefix"),
                Parameters.CommercialLicense()
                    ? "ee"
                    : "com");
            Parameters.General.RecommendUrl1 = Strings.CoalesceEmpty(
                Parameters.General.RecommendUrl1,
                "https://pleasanter.org/enterprise?utm_source={0}&utm_medium=app&utm_campaign={1}&utm_content={2}");
            Parameters.General.RecommendUrl2 = Strings.CoalesceEmpty(
                Parameters.General.RecommendUrl2,
                "https://pleasanter.org/ja/manual/pleasanter-code-assist-overview?utm_source={0}&utm_medium=app&utm_campaign={1}&utm_content={2}");
            Parameters.General.PleasanterSource = Strings.CoalesceEmpty(
                Parameters.General.PleasanterSource,
                Parameters.General.HtmlUrlPrefix switch
                {
                    "ee" => "pleasanter-ee",
                    "com" => "pleasanter-ce",
                    "demo" => "pleasanter-demo",
                    _ => "pleasanter-cloud"
                });
            if (Parameters.Security.AspNetCoreDataProtection == null)
            {
                Parameters.Security.AspNetCoreDataProtection = new AspNetCoreDataProtection();
            }
            Parameters.Security.AspNetCoreDataProtection.BlobContainerUri = Strings.CoalesceEmpty(
                Parameters.Security.AspNetCoreDataProtection.BlobContainerUri,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Security_AspNetCoreDataProtection_BlobContainerUri"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Security_AspNetCoreDataProtection_BlobContainerUri"));
            Parameters.Security.AspNetCoreDataProtection.KeyIdentifier = Strings.CoalesceEmpty(
                Parameters.Security.AspNetCoreDataProtection.KeyIdentifier,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Security_AspNetCoreDataProtection_KeyIdentifier"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Security_AspNetCoreDataProtection_KeyIdentifier"));
            Parameters.Security.AspNetCoreDataProtection.XmlAesKey = Strings.CoalesceEmpty(
                Parameters.Security.AspNetCoreDataProtection.XmlAesKey,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Security_AspNetCoreDataProtection_XmlAesKey"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Security_AspNetCoreDataProtection_XmlAesKey"),
                Parameters.Service.Name);
            Parameters.BinaryStorage.AzureBlobStorageAccountUri = Strings.CoalesceEmpty(
                Parameters.BinaryStorage.AzureBlobStorageAccountUri,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_BinaryStorage_AzureBlobStorageAccountUri"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_BinaryStorage_AzureBlobStorageAccountUri"));
            Parameters.BinaryStorage.AzureBlobContainerName = Strings.CoalesceEmpty(
                Parameters.BinaryStorage.AzureBlobContainerName,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_BinaryStorage_AzureBlobContainerName"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_BinaryStorage_AzureBlobContainerName"),
                "pleasanter-binaries");
            Parameters.Security.AspNetCoreDataProtection.KeyValueStoreConnectionString = Strings.CoalesceEmpty(
                Parameters.Security.AspNetCoreDataProtection.KeyValueStoreConnectionString,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Security_AspNetCoreDataProtection_KeyValueStoreConnectionString"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Security_AspNetCoreDataProtection_KeyValueStoreConnectionString"));
            Parameters.Security.AspNetCoreDataProtection.KeyValueStoreKeyName = Strings.CoalesceEmpty(
                Parameters.Security.AspNetCoreDataProtection.KeyValueStoreKeyName,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Security_AspNetCoreDataProtection_KeyValueStoreKeyName"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Security_AspNetCoreDataProtection_KeyValueStoreKeyName"));
            Parameters.Service.DeploymentEnvironment = Strings.CoalesceEmpty(
                Parameters.Service.DeploymentEnvironment,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Service_DeploymentEnvironment"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Service_DeploymentEnvironment"));
            var disableHtmlCacheEnvName = bool.TryParse(Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Service_DisableHtmlCache"), out var envName)
                ? envName
                : (bool?)null;
            var disableHtmlCacheServiceName = bool.TryParse(Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Service_DisableHtmlCache"), out var serviceName)
                ? serviceName
                : (bool?)null;
            Parameters.Service.DisableHtmlCache ??= disableHtmlCacheEnvName
                ?? disableHtmlCacheServiceName
                ?? false;
            Parameters.Kvs.ConnectionStringForSession = Strings.CoalesceEmpty(
                Parameters.Kvs.ConnectionStringForSession,
                Environment.GetEnvironmentVariable($"{Parameters.Service.EnvironmentName}_Kvs_ConnectionStringForSession"),
                Environment.GetEnvironmentVariable($"{Parameters.Service.Name}_Kvs_ConnectionStringForSession"));
        }

        public static void ReloadParameters()
        {
            SetParameters();
            SetRdsParameters();
            PatchParameters();
            ApplyPatchedEnvironmentDefaults();
        }

        private static T Read<T>(bool required = true, bool patch = true)
        {
            var name = typeof(T).Name;
            var json = Files.Read(JsonFilePath(name));
            var data = json.Deserialize<T>();
            if (required)
            {
                if (json.IsNullOrEmpty())
                {
                    throw new ParametersNotFoundException(name + ".json");
                }
                if (!json.IsNullOrEmpty() && data == null)
                {
                    throw new ParametersIllegalSyntaxException(name + ".json");
                }
            }
            if (patch)
            {
                Parameters.ParameterHash[name] = data.ToJson(
                    formatting: Formatting.Indented,
                    nullValueHandling: NullValueHandling.Include);
            }
            return data;
        }

        public static void PatchParameters()
        {
            Parameters.ParameterHash.ForEach(o =>
            {
                var value = o.Value;
                var patch = GetPatch(o.Key);
                if (!patch.IsNullOrEmpty())
                {
                    value = Jsons.ApplyPatch(
                        original: value,
                        patch: patch,
                        typeName: o.Key);
                    if (o.Key == "Security")
                    {
                        value = Jsons.MergeArrayUnion(
                            original: o.Value,
                            target: value,
                            propertyName: "PrivilegedUsers");
                    }
                    switch (o.Key)
                    {
                        case "AiConnect":
                            Parameters.AiConnect = value.Deserialize<AiConnect>();
                            break;
                        case "Api": Parameters.Api = value.Deserialize<Api>(); break;
                        case "Authentication": Parameters.Authentication = value.Deserialize<Authentication>(); break;
                        case "BackgroundJobs": Parameters.BackgroundJobs = value.Deserialize<BackgroundJobs>(); break;
                        case "BackgroundService": Parameters.BackgroundService = value.Deserialize<BackgroundService>(); break;
                        case "BackgroundTask": Parameters.BackgroundTask = value.Deserialize<BackgroundTask>(); break;
                        case "BinaryStorage": Parameters.BinaryStorage = value.Deserialize<BinaryStorage>(); break;
                        case "CustomDefinitions": Parameters.CustomDefinitions = value.Deserialize<Dictionary<string, Dictionary<string, Dictionary<string, string>>>>(); break;
                        case "Deleted": Parameters.Deleted = value.Deserialize<Deleted>(); break;
                        case "ExtendedColumnDefinitions": Parameters.ExtendedColumnDefinitions = value.Deserialize<Dictionary<string, string>>(); break;
                        case "ExtendedAutoTestSettings": Parameters.ExtendedAutoTestSettings = value.Deserialize<AutoTestSettings>(); break;
                        case "ExtendedAutoTestScenarios": Parameters.ExtendedAutoTestScenarios = value.Deserialize<List<AutoTestScenario>>(); break;
                        case "ExtendedAutoTestOperations": Parameters.ExtendedAutoTestOperations = value.Deserialize<List<AutoTestOperation>>(); break;
                        case "ExtendedColumnsSet": Parameters.ExtendedColumnsSet = value.Deserialize<List<ExtendedColumns>>(); break;
                        case "ExtendedFields": Parameters.ExtendedFields = value.Deserialize<List<ExtendedField>>(); break;
                        case "ExtendedHtmls": Parameters.ExtendedHtmls = value.Deserialize<List<ExtendedHtml>>(); break;
                        case "ExtendedNavigationMenus": Parameters.ExtendedNavigationMenus = value.Deserialize<List<ExtendedNavigationMenu>>(); break;
                        case "ExtendedScripts": Parameters.ExtendedScripts = value.Deserialize<List<ExtendedScript>>(); break;
                        case "ExtendedServerScripts": Parameters.ExtendedServerScripts = value.Deserialize<List<ExtendedServerScript>>(); break;
                        case "ExtendedSqls": Parameters.ExtendedSqls = value.Deserialize<List<ExtendedSql>>(); break;
                        case "ExtendedStyles": Parameters.ExtendedStyles = value.Deserialize<List<ExtendedStyle>>(); break;
                        case "ExtendedPlugins": Parameters.ExtendedPlugins = value.Deserialize<List<ExtendedPlugin>>(); break;
                        case "ExtendedStartGuides": Parameters.ExtendedStartGuides = value.Deserialize<List<ExtendedStartGuide>>(); break;
                        case "ExtendedTags": Parameters.ExtendedTags = value.Deserialize<Dictionary<string, string>>(); break;
                        case "PleasanterExtensions": Parameters.PleasanterExtensions = value.Deserialize<PleasanterExtensions>(); break;
                        case "Form": Parameters.Form = value.Deserialize<Form>(); break;
                        case "General": Parameters.General = value.Deserialize<General>(); break;
                        case "GroupMembers": Parameters.GroupMembers = value.Deserialize<GroupMembers>(); break;
                        case "History": Parameters.History = value.Deserialize<History>(); break;
                        case "Locations": Parameters.Locations = value.Deserialize<Locations>(); break;
                        case "Mail": Parameters.Mail = value.Deserialize<Mail>(); break;
                        case "Mobile": Parameters.Mobile = value.Deserialize<Mobile>(); break;
                        case "NavigationMenus": Parameters.NavigationMenus = value.Deserialize<List<NavigationMenu>>(); break;
                        case "McpServer": Parameters.McpServer = value.Deserialize<McpServer>(); break;
                        case "Notification": Parameters.Notification = value.Deserialize<Notification>(); break;
                        case "Parameter": Parameters.Parameter = value.Deserialize<Parameter>(); break;
                        case "Permissions": Parameters.Permissions = value.Deserialize<Permissions>(); break;
                        case "Rds": Parameters.Rds = value.Deserialize<Rds>(); break;
                        case "Kvs": Parameters.Kvs = value.Deserialize<Kvs>(); break;
                        case "Registration": Parameters.Registration = value.Deserialize<Registration>(); break;
                        case "Reminder": Parameters.Reminder = value.Deserialize<Reminder>(); break;
                        case "Script": Parameters.Script = value.Deserialize<Script>(); break;
                        case "Search": Parameters.Search = value.Deserialize<Search>(); break;
                        case "Security": Parameters.Security = value.Deserialize<Security>(); break;
                        case "Service": Parameters.Service = value.Deserialize<Service>(); break;
                        case "Session": Parameters.Session = value.Deserialize<Session>(); break;
                        case "Site": Parameters.Site = value.Deserialize<Site>(); break;
                        case "SitePackage": Parameters.SitePackage = value.Deserialize<SitePackage>(); break;
                        case "SysLog": Parameters.SysLog = value.Deserialize<SysLog>(); break;
                        case "Telemetry": Parameters.Telemetry = value.Deserialize<Telemetry>(); break;
                        case "User": Parameters.User = value.Deserialize<User>(); break;
                        case "TextEditorUI": Parameters.TextEditorUI = value.Deserialize<TextEditorUI>(); break;
                        case "UserTemplate": Parameters.UserTemplate = value.Deserialize<CustomApps>(); break;
                        case "Version": Parameters.Version = value.Deserialize<ParameterAccessor.Parts.Version>(); break;
                        case "Validation": Parameters.Validation = value.Deserialize<Validation>(); break;
                        case "Dashboard": Parameters.Dashboard = value.Deserialize<Dashboard>(); break;
                        case "GroupChildren": Parameters.GroupChildren = value.Deserialize<GroupChildren>(); break;
                        case "OutputCache": Parameters.OutputCache = value.Deserialize<OutputCache>(); break;
                        case "Quartz": Parameters.Quartz = value.Deserialize<Quartz>(); break;
                    }
                }
            });
        }

        private static string GetPatch(string title)
        {
            try
            {
                var factory = RdsFactory.Create(Parameters.Rds.Dbms);
                using var sqlIo = Def.SqlIoByUser(
                    factory: factory,
                    statements: new SqlStatement(
                        commandText: "select \"Body\" from \"Parameters\" where \"Title\" = @Title#CommandCount#;",
                        param: new SqlParamCollection { { "Title", title } }));
                var table = sqlIo.ExecuteTable(factory: factory);
                return table.Rows.Count == 1
                    ? table.Rows[0]["Body"].ToString()
                    : string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private static Dictionary<string, Dictionary<string, Dictionary<string, string>>> CustomDefinitionsHash(
            string path = null,
            Dictionary<string, Dictionary<string, Dictionary<string, string>>> hash = null)
        {
            hash = hash ?? new Dictionary<string, Dictionary<string, Dictionary<string, string>>>();
            path = path ?? Path.Combine(
                ParametersPath,
                "CustomDefinitions");
            var dir = new DirectoryInfo(path);
            if (dir.Exists)
            {
                foreach (var file in dir.GetFiles("*.json"))
                {
                    var customDefinitions = Files.Read(file.FullName)
                        .Deserialize<Dictionary<string, Dictionary<string, string>>>();
                    if (customDefinitions != null)
                    {
                        hash.Add(Path.ChangeExtension(file.Name, null), customDefinitions);
                    }
                    else
                    {
                        throw new ParametersIllegalSyntaxException(file.FullName);
                    }
                }
                foreach (var sub in dir.GetDirectories())
                {
                    hash = CustomDefinitionsHash(sub.FullName, hash);
                }
            }
            return hash;
        }

        private static List<AutoTestScenario> ExtendedAutoTestScenarios()
        {
            var hash = new List<AutoTestScenario>();
            var path = Path.Combine(
                ParametersPath,
                "ExtendedAutoTest",
                "TestCases");
            var dir = new DirectoryInfo(path);
            if (dir.Exists)
            {
                foreach (var subDir in dir
                    .GetFiles("*.json", SearchOption.AllDirectories)
                    .Select((item, index) => new { item, index }))
                {
                    hash.Add(Files.Read(subDir.item.FullName).Deserialize<AutoTestScenario>());
                    hash[subDir.index].CaseName
                        = $"{Path.GetFileName(Path.GetDirectoryName(subDir.item.FullName))}/" +
                        $"{Path.GetFileName(subDir.item.FullName.Replace(".json", ""))}";
                    var testCasesPath = Path.GetDirectoryName(subDir.item.FullName)
                        .Substring(Path.GetDirectoryName(subDir.item.FullName)
                            .IndexOf("TestCases"))
                            .Replace("TestCases\\", "");
                    if (testCasesPath.Equals("TestCases"))
                    {
                        hash[subDir.index].CaseName
                            = $"\\{Path.GetFileName(subDir.item.FullName.Replace(".json", ""))}";
                    }
                    else
                    {
                        hash[subDir.index].CaseName
                            = $"\\{testCasesPath}" +
                            $"\\{Path.GetFileName(subDir.item.FullName.Replace(".json", ""))}";
                    }
                }
            }
            return hash;
        }

        private static List<AutoTestOperation> ExtendedAutoTestOperations()
        {
            var hash = new List<AutoTestOperation>();
            var path = Path.Combine(
                ParametersPath,
                "ExtendedAutoTest",
                "TestParts");
            var dir = new DirectoryInfo(path);
            if (dir.Exists)
            {
                foreach (var subDir in dir
                    .GetFiles("*.json", SearchOption.AllDirectories)
                    .Select((item, index) => new { item, index }))
                {
                    hash.Add(Files.Read(subDir.item.FullName).Deserialize<AutoTestOperation>());
                    var testPartsPath = Path.GetDirectoryName(subDir.item.FullName)
                        .Substring(Path.GetDirectoryName(subDir.item.FullName)
                            .IndexOf("TestParts"))
                            .Replace("TestParts\\", "");
                    if (testPartsPath.Equals("TestParts"))
                    {
                        hash[subDir.index].TestPartsPath
                            = $"{Path.DirectorySeparatorChar}{Path.GetFileName(subDir.item.FullName)}";
                    }
                    else
                    {
                        hash[subDir.index].TestPartsPath
                            = $"{Path.DirectorySeparatorChar}{testPartsPath}" +
                            $"{Path.DirectorySeparatorChar}{Path.GetFileName(subDir.item.FullName)}";
                    }
                }
            }
            return hash;
        }

        private static Dictionary<string, string> ExtendedColumnDefinitions()
        {
            var hash = new Dictionary<string, string>();
            var path = Path.Combine(
                ParametersPath,
                "ExtendedColumnDefinitions");
            var dir = new DirectoryInfo(path);
            if (dir.Exists)
            {
                foreach (var file in dir.GetFiles("*.json"))
                {
                    hash.Add(Files.FileNameOnly(file.Name), Files.Read(file.FullName));
                }
            }
            return hash;
        }

        private static List<ExtendedColumns> ExtendedColumnsSet(
            string path = null, List<ExtendedColumns> list = null)
        {
            list = list ?? new List<ExtendedColumns>();
            path = path ?? Path.Combine(
                ParametersPath,
                "ExtendedColumns");
            var dir = new DirectoryInfo(path);
            if (dir.Exists)
            {
                foreach (var file in dir.GetFiles("*.json"))
                {
                    var extendedColumns = Files.Read(file.FullName)
                        .Deserialize<ExtendedColumns>();
                    if (extendedColumns != null)
                    {
                        list.Add(extendedColumns);
                    }
                    else
                    {
                        throw new ParametersIllegalSyntaxException(file.FullName);
                    }
                }
                foreach (var sub in dir.GetDirectories())
                {
                    list = ExtendedColumnsSet(sub.FullName, list);
                }
            }
            return list;
        }

        private static List<ExtendedField> ExtendedFields(
            string path = null, List<ExtendedField> list = null)
        {
            list = list ?? new List<ExtendedField>();
            path = path ?? Path.Combine(
                ParametersPath,
                "ExtendedFields");
            foreach (var file in new DirectoryInfo(path).GetFiles("*.json"))
            {
                var extendedField = Files.Read(file.FullName)
                    .Deserialize<ExtendedField>();
                if (extendedField != null)
                {
                    extendedField.Path = file.FullName;
                    list.Add(extendedField);
                }
                else
                {
                    throw new ParametersIllegalSyntaxException(file.FullName);
                }
            }
            foreach (var dir in new DirectoryInfo(path).GetDirectories())
            {
                list = ExtendedFields(dir.FullName, list);
            }
            return list;
        }

        private static List<ExtendedHtml> ExtendedHtmls(
            string path = null,
            List<ExtendedHtml> list = null)
        {
            list = list ?? new List<ExtendedHtml>();
            path = path ?? Path.Combine(
                ParametersPath,
                "ExtendedHtmls");
            foreach (var file in new DirectoryInfo(path).GetFiles("*.html"))
            {
                var extendedHtml = Files.Read(file.FullName);
                if (!extendedHtml.IsNullOrEmpty())
                {
                    var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(file.Name);
                    var displayElement = new DisplayElement
                    {
                        Language = fileNameWithoutExtension?.Split('_').Skip(1).LastOrDefault(),
                        Body = extendedHtml
                    };
                    var name = displayElement.Language.IsNullOrEmpty()
                        ? fileNameWithoutExtension
                        : fileNameWithoutExtension?.Substring(
                            0,
                            fileNameWithoutExtension.Length - displayElement.Language.Length - 1);
                    var listDisplay = new Dictionary<string, List<DisplayElement>>();
                    listDisplay
                        .AddIfNotConainsKey(
                            key: name,
                            value: new List<DisplayElement>())
                        .Get(name)
                        .Add(displayElement);
                    list.Add(new ExtendedHtml()
                    {
                        Html = listDisplay
                    });
                }
            }
            foreach (var dir in new DirectoryInfo(path).GetDirectories())
            {
                list = ExtendedHtmls(dir.FullName, list);
            }
            return list;
        }

        private static List<ExtendedNavigationMenu> ExtendedNavigationMenus(
            string path = null,
            List<ExtendedNavigationMenu> list = null)
        {
            list = list ?? new List<ExtendedNavigationMenu>();
            path = path ?? Path.Combine(
                ParametersPath,
                "ExtendedNavigationMenus");
            foreach (var file in new DirectoryInfo(path).GetFiles("*.json"))
            {
                var extendedNavigationMenu = Files.Read(file.FullName)
                    .Deserialize<ExtendedNavigationMenu>();
                if (extendedNavigationMenu != null)
                {
                    extendedNavigationMenu.Path = file.FullName;
                    list.Add(extendedNavigationMenu);
                }
                else
                {
                    throw new ParametersIllegalSyntaxException(file.FullName);
                }
            }
            foreach (var dir in new DirectoryInfo(path).GetDirectories())
            {
                list = ExtendedNavigationMenus(dir.FullName, list);
            }
            return list;
        }

        private static List<ExtendedScript> ExtendedScripts(
            string path = null, List<ExtendedScript> list = null)
        {
            list = list ?? new List<ExtendedScript>();
            path = path ?? Path.Combine(
                ParametersPath,
                "ExtendedScripts");
            var files = new DirectoryInfo(path)
                .GetFiles("*.js")
                .OrderBy(file => file.Name);
            foreach (var file in files)
            {
                var script = Files.Read(file.FullName);
                if (script != null)
                {
                    list.Add(new ExtendedScript()
                    {
                        Name = file.Name,
                        Path = file.FullName,
                        Script = script
                    });
                }
            }
            var dirs = new DirectoryInfo(path)
                .GetDirectories()
                .OrderBy(dir => dir.Name);
            foreach (var dir in dirs)
            {
                list = ExtendedScripts(dir.FullName, list);
            }
            return list;
        }

        private static List<ExtendedServerScript> ExtendedServerScripts(
            string path = null, List<ExtendedServerScript> list = null)
        {
            list = list ?? new List<ExtendedServerScript>();
            path = path ?? Path.Combine(
                ParametersPath,
                "ExtendedServerScripts");
            foreach (var file in new DirectoryInfo(path).GetFiles("*.json"))
            {
                var extendedServerScript = Files.Read(file.FullName)
                    .Deserialize<ExtendedServerScript>();
                if (extendedServerScript != null)
                {
                    extendedServerScript.Path = file.FullName;
                    var sqlPath = file.FullName + ".js";
                    if (Files.Exists(sqlPath))
                    {
                        extendedServerScript.Body = Files.Read(sqlPath);
                    }
                    list.Add(extendedServerScript);
                }
                else
                {
                    throw new ParametersIllegalSyntaxException(file.FullName);
                }
            }
            foreach (var dir in new DirectoryInfo(path).GetDirectories())
            {
                list = ExtendedServerScripts(dir.FullName, list);
            }
            return list;
        }

        private static List<ExtendedSql> ExtendedSqls(
            string path = null, List<ExtendedSql> list = null)
        {
            list = list ?? new List<ExtendedSql>();
            path = path ?? Path.Combine(
                ParametersPath,
                "ExtendedSqls");
            foreach (var file in new DirectoryInfo(path).GetFiles("*.json"))
            {
                var extendedSql = Files.Read(file.FullName)
                    .Deserialize<ExtendedSql>();
                if (extendedSql != null)
                {
                    extendedSql.Path = file.FullName;
                    var sqlPath = file.FullName + ".sql";
                    if (Files.Exists(sqlPath))
                    {
                        extendedSql.CommandText = Files.Read(sqlPath);
                    }
                    list.Add(extendedSql);
                }
                else
                {
                    throw new ParametersIllegalSyntaxException(file.FullName);
                }
            }
            foreach (var dir in new DirectoryInfo(path).GetDirectories())
            {
                list = ExtendedSqls(dir.FullName, list);
            }
            return list;
        }

        private static List<ExtendedPlugin> ExtendedPlugins(
            string path = null, List<ExtendedPlugin> list = null)
        {
            list = list ?? new List<ExtendedPlugin>();
            path = path ?? Path.Combine(
                ParametersPath,
                "ExtendedPlugins");
            foreach (var file in new DirectoryInfo(path).GetFiles("*.json"))
            {
                var extendedLib = Files.Read(file.FullName)
                    .Deserialize<ExtendedPlugin>();
                if (extendedLib != null)
                {
                    extendedLib.Path = file.FullName;
                    list.Add(extendedLib);
                }
                else
                {
                    throw new ParametersIllegalSyntaxException(file.FullName);
                }
            }
            foreach (var dir in new DirectoryInfo(path).GetDirectories())
            {
                list = ExtendedPlugins(dir.FullName, list);
            }
            return list;
        }

        private static List<ExtendedStyle> ExtendedStyles(
            string path = null, List<ExtendedStyle> list = null)
        {
            list = list ?? new List<ExtendedStyle>();
            path = path ?? Path.Combine(
                ParametersPath,
                "ExtendedStyles");
            var files = new DirectoryInfo(path)
                .GetFiles("*.css")
                .OrderBy(file => file.Name);
            foreach (var file in files)
            {
                var style = Files.Read(file.FullName);
                if (style != null)
                {
                    list.Add(new ExtendedStyle()
                    {
                        Name = file.Name,
                        Path = file.FullName,
                        Style = style
                    });
                }
            }
            var dirs = new DirectoryInfo(path)
                .GetDirectories()
                .OrderBy(dir => dir.Name);
            foreach (var dir in dirs)
            {
                list = ExtendedStyles(dir.FullName, list);
            }
            return list;
        }

        private static List<ExtendedStartGuide> ExtendedStartGuides(
            string path = null,
            List<ExtendedStartGuide> list = null)
        {
            list = list ?? new List<ExtendedStartGuide>();
            path = path ?? Path.Combine(
                ParametersPath,
                "ExtendedStartGuides");
            foreach (var file in new DirectoryInfo(path).GetFiles("*.json"))
            {
                var extendedStartGuides = Files.Read(file.FullName)
                    .Deserialize<ExtendedStartGuide>();
                if (extendedStartGuides != null)
                {
                    extendedStartGuides.Path = file.FullName;
                    list.Add(extendedStartGuides);
                }
                else
                {
                    throw new ParametersIllegalSyntaxException(file.FullName);
                }
            }
            foreach (var dir in new DirectoryInfo(path).GetDirectories())
            {
                list = ExtendedStartGuides(dir.FullName, list);
            }
            return list;
        }

        private static Dictionary<string, string> ExtendedTags()
        {
            var hash = new Dictionary<string, string>();
            var path = Path.Combine(
                ParametersPath,
                "ExtendedTags");
            var dir = new DirectoryInfo(path);
            if (dir.Exists)
            {
                foreach (var file in dir.GetFiles("*.html"))
                {
                    hash.Add(Files.FileNameOnly(file.Name), Files.Read(file.FullName));
                }
            }
            return hash;
        }

        private static List<NavigationMenu> NavigationMenus()
        {
            var name = "NavigationMenus";
            var filePath = JsonFilePath(name);
            var json = Files.Read(filePath);
            var data = json.Deserialize<List<NavigationMenu>>();
            if (json == null)
            {
                throw new ParametersNotFoundException(name + ".json");
            }
            if (data == null)
            {
                throw new ParametersIllegalSyntaxException(name + ".json");
            }
            Parameters.ParameterHash[name] = data.ToJson(formatting: Formatting.Indented);
            return data;
        }

        private static string JsonFilePath(string name)
        {
            return Path.Combine(
                ParametersPath,
                name + ".json");
        }

        private static string GetSourcePath()
        {
            var parts = new DirectoryInfo(
                Assembly.GetEntryAssembly().Location).FullName.Split(Path.DirectorySeparatorChar);
            return new DirectoryInfo(Path.Combine(
                parts
                    .TakeWhile(part =>
                        !part.StartsWith("Implem.CodeDefiner")
                        && !part.StartsWith("Implem.PleasanterTest"))
                    .Join(Path.DirectorySeparatorChar.ToString()),
                "Implem.Pleasanter"))
                    .FullName;
        }

        public static void SetDefinitions()
        {
            Displays.DisplayHash = DisplayHash();
            Def.SetCodeDefinition();
            Def.SetColumnDefinition();
            Def.ClearExtendedColumnDefinitionsCache();
            Def.SetTemplateDefinition();
            Def.SetViewModeDefinition();
            Def.SetDemoDefinition();
            Def.SetSqlDefinition();
            SetDisplayAccessor();
            SetColumnDefinitionAccessControl();
        }

        public static void SetDefinitionsTrial()
        {
            Def.SetColumnDefinition();
            Def.ClearExtendedColumnDefinitionsCache();
            SetColumnDefinitionAccessControl();
            SetTimeZone();
            SetLanguage();
        }

        public static XlsIo DefinitionFile(string name)
        {
            var path = name == "Demo" && Environments.PleasanterTest
                ? Path.Combine(Directories.PleasanterTest(), "Data")
                : Path.Combine(Directories.Definitions(), $"Definition_{name}");
            var xlsIo = new XlsIo(
                path: path,
                name: name);
            if (name == "Column")
            {
                SetColumnDefinitionAdditional(xlsIo);
            }
            return xlsIo;
        }

        public static ISqlDefinitionFiles DefinitionSqls(string dbms)
        {
            var def = new SqlDefinitionFiles() { FullPath = Directories.Sqls(dbms) };
            def.Read();
            return def;
        }

        public static void SetRdsParameters()
        {
            Parameters.Rds.SaConnectionString =
                Parameters.Rds.SaConnectionString.Replace(
                    "#ServiceName#", Environments.ServiceName);
            Parameters.Rds.OwnerConnectionString =
                Parameters.Rds.OwnerConnectionString.Replace(
                    "#ServiceName#", Environments.ServiceName);
            Parameters.Rds.UserConnectionString =
                Parameters.Rds.UserConnectionString.Replace(
                    "#ServiceName#", Environments.ServiceName);
            switch (Parameters.Rds.Provider)
            {
                case "Azure":
                    Environments.RdsProvider = "Azure";
                    break;
                default:
                    Environments.RdsProvider = "Local";
                    break;
            }
            Environments.DeadlockRetryCount = Parameters.Rds.DeadlockRetryCount;
            Environments.DeadlockRetryInterval = Parameters.Rds.DeadlockRetryInterval;
        }

        public static void SetMigrationParameters()
        {
            if (Parameters.Migration.SourceConnectionString != null &&
                Parameters.Migration.ServiceName != null)
            {
                Parameters.Migration.SourceConnectionString =
                    Parameters.Migration.SourceConnectionString.Replace(
                        "#OldServiceName#", Parameters.Migration.ServiceName);
            }
        }

        private static void SetColumnDefinitionAdditional(XlsIo definitionFile)
        {
            var tableCopy = definitionFile.XlsSheet.ToList();
            var sheet = definitionFile.XlsSheet;
            definitionFile.XlsSheet.Select(o => new
            {
                ModelName = o["ModelName"].ToStr(),
                TableName = o["TableName"].ToStr(),
                Label = o["Label"].ToStr(),
                Base = o["Base"].ToBool()
            })
                .Where(o => !o.Base && o.TableName != "string")
                .Distinct()
                .ForEach(column =>
                    sheet.Where(o => o["Base"].ToBool()).ForEach(commonColumnDefinition =>
                    {
                        if (IsTargetColumn(sheet, commonColumnDefinition, column.TableName) &&
                            IsNotExists(tableCopy, commonColumnDefinition, column.TableName))
                        {
                            var copyColumnDefinition = new XlsRow();
                            definitionFile.XlsSheet.Columns.ForEach(xcolumn =>
                                copyColumnDefinition[xcolumn] = commonColumnDefinition[xcolumn]);
                            copyColumnDefinition["Id"] =
                                column.TableName + "_" + copyColumnDefinition["ColumnName"];
                            copyColumnDefinition["ModelName"] = column.ModelName;
                            copyColumnDefinition["TableName"] = column.TableName;
                            copyColumnDefinition["Label"] = column.Label;
                            copyColumnDefinition["Base"] = "0";
                            copyColumnDefinition["ItemId"] = "0";
                            tableCopy.Add(copyColumnDefinition);
                        }
                    }));
            definitionFile.XlsSheet = new XlsSheet(tableCopy, definitionFile.XlsSheet.Columns);
        }

        private static bool IsTargetColumn(
            XlsSheet sheet, XlsRow commonColumnDefinition, string tableName)
        {
            return commonColumnDefinition["ItemId"].ToInt() == 0 ||
                sheet.Any(o => o["TableName"].ToString() == tableName &&
                    o["ItemId"].ToInt() > 0);
        }

        private static bool IsNotExists(
            List<XlsRow> tableCopy, XlsRow commonColumnDefinition, string tableName)
        {
            return !tableCopy.Any(o => o["TableName"].ToString() == tableName &&
                o["ColumnName"].ToString() == commonColumnDefinition["ColumnName"].ToString());
        }

        private static void SetDisplayAccessor()
        {
            Def.ColumnDefinitionCollection
                .Where(o => !o.Base)
                .Select(o => new
                {
                    o.Id,
                    En = o.LabelText_en,
                    Zh = o.LabelText_zh,
                    ZhTw = o.LabelText_zh_tw,
                    Ja = o.LabelText,
                    De = o.LabelText_de,
                    Ko = o.LabelText_ko,
                    Es = o.LabelText_es,
                    Vn = o.LabelText_vn
                })
                .Union(Def.ColumnDefinitionCollection
                    .Where(o => !o.Base)
                    .Select(o => new
                    {
                        Id = o.TableName,
                        En = o.TableName,
                        Zh = o.TableName,
                        ZhTw = o.TableName,
                        Ja = o.Label,
                        De = o.TableName,
                        Ko = o.TableName,
                        Es = o.TableName,
                        Vn = o.TableName
                    })
                    .Distinct())
                .Where(o => !Displays.DisplayHash.ContainsKey(o.Id))
                .ForEach(o => Displays.DisplayHash.UpdateOrAdd(
                    o.Id, new Display
                    {
                        Id = o.Id,
                        Languages = new List<DisplayElement>
                        {
                            new DisplayElement
                            {
                                Body = o.En
                            },
                            new DisplayElement
                            {
                                Language = "zh",
                                Body = o.Zh
                            },
                            new DisplayElement
                            {
                                Language = "zh_tw",
                                Body = o.ZhTw
                            },
                            new DisplayElement
                            {
                                Language = "ja",
                                Body = o.Ja
                            },
                            new DisplayElement
                            {
                                Language = "de",
                                Body = o.De
                            },
                            new DisplayElement
                            {
                                Language = "ko",
                                Body = o.Ko
                            },
                            new DisplayElement
                            {
                                Language = "es",
                                Body = o.Es
                            },
                            new DisplayElement
                            {
                                Language = "vn",
                                Body = o.Vn
                            }
                        }
                    }));
        }

        private static Dictionary<string, Display> DisplayHash()
        {
            var hash = new Dictionary<string, Display>();
            new DirectoryInfo(Directories.Displays()).GetFiles("*.json").ForEach(file =>
            {
                var data = Files.Read(file.FullName).Deserialize<Display>();
                hash.Add(data.Id, data);
            });
            return hash;
        }

        private static void SetColumnDefinitionAccessControl()
        {
            if (!Parameters.User.DisableTopSiteCreation)
            {
                Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                    o.Id == "Users_AllowCreationAtTopSite").CreateAccessControl = "ManageService";
                Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                    o.Id == "Users_AllowCreationAtTopSite").ReadAccessControl = "ManageService";
                Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                    o.Id == "Users_AllowCreationAtTopSite").UpdateAccessControl = "ManageService";
            }
            if (!Parameters.User.DisableGroupAdmin)
            {
                Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                    o.Id == "Users_AllowGroupAdministration").CreateAccessControl = "ManageService";
                Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                    o.Id == "Users_AllowGroupAdministration").ReadAccessControl = "ManageService";
                Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                    o.Id == "Users_AllowGroupAdministration").UpdateAccessControl = "ManageService";
            }
            if (!Parameters.User.DisableGroupCreation)
            {
                Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                    o.Id == "Users_AllowGroupCreation").CreateAccessControl = "ManageService";
                Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                    o.Id == "Users_AllowGroupCreation").ReadAccessControl = "ManageService";
                Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                    o.Id == "Users_AllowGroupCreation").UpdateAccessControl = "ManageService";
            }
            if (!Parameters.User.DisableMovingFromTopSite)
            {
                Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                    o.Id == "Users_AllowMovingFromTopSite").CreateAccessControl = "ManageService";
                Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                    o.Id == "Users_AllowMovingFromTopSite").ReadAccessControl = "ManageService";
                Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                    o.Id == "Users_AllowMovingFromTopSite").UpdateAccessControl = "ManageService";
            }
            switch (Parameters.Security.SecondaryAuthentication?.Mode)
            {
                case SecondaryAuthentication.SecondaryAuthenticationMode.None:
                    SetManageServiceToEnableSecondaryAuthentication();
                    SetManageServiceToDisableSecondaryAuthentication();
                    break;
                case SecondaryAuthentication.SecondaryAuthenticationMode.DefaultEnable:
                    SetManageServiceToEnableSecondaryAuthentication();
                    break;
                case SecondaryAuthentication.SecondaryAuthenticationMode.DefaultDisable:
                    SetManageServiceToDisableSecondaryAuthentication();
                    break;
                default:
                    SetManageServiceToEnableSecondaryAuthentication();
                    SetManageServiceToDisableSecondaryAuthentication();
                    break;
            }
            if ((Parameters.Security.SecondaryAuthentication?.PerTenant != true
                && Parameters.Security.SecondaryAuthentication?.Mode
                    is null
                    or SecondaryAuthentication.SecondaryAuthenticationMode.None)
                    || Parameters.Security.SecondaryAuthentication?.NotificationType
                        != SecondaryAuthentication.SecondaryAuthenticationModeNotificationTypes.Totp)
            {
                SetManageServiceToEnableSecretKey();
            }
            if (Parameters.Security.SecondaryAuthentication?.PerTenant != true)
            {
                SetManageServiceToTenantEnableSecondaryAuthentication();
            }
        }

        private static void SetManageServiceToTenantEnableSecondaryAuthentication()
        {
            Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                o.Id == "Tenants_EnableSecondaryAuthentication").CreateAccessControl = "ManageService";
            Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                o.Id == "Tenants_EnableSecondaryAuthentication").ReadAccessControl = "ManageService";
            Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                o.Id == "Tenants_EnableSecondaryAuthentication").UpdateAccessControl = "ManageService";
        }

        private static void SetManageServiceToDisableSecondaryAuthentication()
        {
            Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                o.Id == "Users_DisableSecondaryAuthentication").CreateAccessControl = "ManageService";
            Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                o.Id == "Users_DisableSecondaryAuthentication").ReadAccessControl = "ManageService";
            Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                o.Id == "Users_DisableSecondaryAuthentication").UpdateAccessControl = "ManageService";
        }

        private static void SetManageServiceToEnableSecondaryAuthentication()
        {
            Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                o.Id == "Users_EnableSecondaryAuthentication").CreateAccessControl = "ManageService";
            Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                o.Id == "Users_EnableSecondaryAuthentication").ReadAccessControl = "ManageService";
            Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                o.Id == "Users_EnableSecondaryAuthentication").UpdateAccessControl = "ManageService";
        }

        private static void SetManageServiceToEnableSecretKey()
        {
            Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                o.Id == "Users_EnableSecretKey").CreateAccessControl = "ManageService";
            Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                o.Id == "Users_EnableSecretKey").ReadAccessControl = "ManageService";
            Def.ColumnDefinitionCollection.FirstOrDefault(o =>
                o.Id == "Users_EnableSecretKey").UpdateAccessControl = "ManageService";
        }

        private static bool TimeZoneIsValid(string setTimeZone)
        {
            if (setTimeZone.IsNullOrEmpty())
            {
                return false;
            }
            if (!TimeZoneInfo.GetSystemTimeZones().Any(o => o.Id == setTimeZone))
            {
                throw new InvalidTimeZoneException("/z " + setTimeZone);
            }
            return true;
        }

        private static bool LanguageIsValid(string setLanguage)
        {
            if (setLanguage.IsNullOrEmpty())
            {
                return false;
            }
            if (!Def.ColumnTable.Users_Language.ChoicesText
                .SplitReturn()
                .Select(o => o.Split_1st())
                .Any(o => o == setLanguage))
            {
                throw new InvalidLanguageException("/l " + setLanguage);
            }
            return true;
        }

        private static void WriteToServiceJson(string setTimeZone, string setLanguage)
        {
            var isValidTimeZone = TimeZoneIsValid(setTimeZone);
            var isValidLanguage = LanguageIsValid(setLanguage);
            if (isValidLanguage || isValidTimeZone)
            {
                var json = Files.Read(JsonFilePath("Service"));
                var jObject = JObject.Parse(json);
                if (isValidTimeZone)
                {
                    jObject["TimeZoneDefault"] = setTimeZone;
                    Parameters.Service.TimeZoneDefault = setTimeZone;
                }
                if (isValidLanguage)
                {
                    jObject["DefaultLanguage"] = setLanguage;
                    Parameters.Service.DefaultLanguage = setLanguage;
                }
                File.WriteAllText(
                    JsonFilePath("Service"),
                    JsonConvert.SerializeObject(jObject, Formatting.Indented));
            }
        }

        private static void SetTimeZone()
        {
            Environments.TimeZoneInfoDefault = TimeZoneInfo.GetSystemTimeZones()
                .FirstOrDefault(o => o.Id == Parameters.Service.TimeZoneDefault)
                    ?? TimeZoneInfo.Utc;
            Def.ColumnDefinitionCollection
                .FirstOrDefault(o => o.Id == "Users_TimeZone").Default = Environments.TimeZoneInfoDefault.Id;
        }

        private static void SetLanguage()
        {
            var language = Def.ColumnTable.Users_Language.ChoicesText
                .SplitReturn()
                .Select(o => o.Split_1st())
                .FirstOrDefault(o => o == Parameters.Service.DefaultLanguage) ?? "en";
            Def.ColumnDefinitionCollection
                .FirstOrDefault(o => o.Id == "Users_Language").Default = language;
        }

        private static void SetSqls()
        {
            Sqls.LogsPath = Directories.Logs();
            Sqls.SelectIdentity = Def.Sql.SelectIdentity;
        }

        private static void SetBundleVersions()
        {
            var generalsPath = Path.Combine(
                Directories.Wwwroot(),
                "bundles",
                "generals.js");
            if (Files.Exists(generalsPath))
            {
                Environments.BundlesVersions.Add("generals.js", Files.Read(generalsPath).Sha512Cng());
            }
            var responsivePath = Path.Combine(
                Directories.Wwwroot(),
                "content",
                "responsive.css");
            if (Files.Exists(responsivePath))
            {
                Environments.BundlesVersions.Add("responsive.css", Files.Read(responsivePath).Sha512Cng());
            }
            var stylesPath = Path.Combine(
                Directories.Wwwroot(),
                "content",
                "styles.css");
            if (Files.Exists(stylesPath))
            {
                Environments.BundlesVersions.Add("styles.css", Files.Read(stylesPath).Sha512Cng());
            }
        }

        public static void DeleteTemporaryFiles(List<Exception> exceptions = null)
        {
            if (exceptions == null) exceptions = new List<Exception>();
            exceptions.AddRange(Files.DeleteTemporaryFiles(
                Directories.Temp(), Parameters.General.DeleteTempOldThan));
            exceptions.AddRange(Files.DeleteTemporaryFiles(
                Directories.Histories(), Parameters.General.DeleteHistoriesOldThan));
        }
    }
}
