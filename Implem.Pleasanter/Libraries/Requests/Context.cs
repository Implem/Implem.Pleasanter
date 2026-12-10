using System;
using System.Collections.Generic;
using System.Data;
using System.Dynamic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using AspNetCoreCurrentRequestContext;
using Implem.DefinitionAccessor;
using Implem.Factory;
using Implem.IRds;
using Implem.Libraries.Classes;
using Implem.Libraries.DataSources.SqlServer;
using Implem.Libraries.Utilities;
using Implem.Pleasanter.Libraries.DataSources;
using Implem.Pleasanter.Libraries.DataTypes;
using Implem.Pleasanter.Libraries.General;
using Implem.Pleasanter.Libraries.Responses;
using Implem.Pleasanter.Libraries.Security;
using Implem.Pleasanter.Libraries.Server;
using Implem.Pleasanter.Libraries.Settings;
using Implem.Pleasanter.MCP.Infrastructure;
using Implem.Pleasanter.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
namespace Implem.Pleasanter.Libraries.Requests
{
    public class Context : ISqlObjectFactory
    {
        private const string AspNetCoreSessionCookieName = ".AspNetCore.Session";
        private const string SessionGuidCookiePurpose = "Pleasanter.SessionGuidCookie";
        private const string SessionGuidCookieName = "Pleasanter_SessionGuid";

        public Stopwatch Stopwatch { get; set; } = new Stopwatch();
        public StringBuilder LogBuilder { get; set; } = new StringBuilder();
        public int SysLogsStatus { get; set; } = 200;
        public string SysLogsDescription { get; set; }
        public ExpandoObject UserData { get; set; } = new ExpandoObject();
        public ResponseCollection ResponseCollection { get; set; } = new ResponseCollection();
        public List<Message> Messages { get; set; } = new List<Message>();
        public ErrorData ErrorData { get; set; } = new ErrorData(type: Error.Types.None);
        public RedirectData RedirectData { get; set; } = new RedirectData();
        public bool InvalidJsonData { get; set; }
        public bool Authenticated { get; set; }
        public bool SwitchUser { get; set; }
        public bool SwitchTenant { get; set; }
        public string SessionGuid { get; set; } = Strings.NewGuid();
        public Dictionary<string, string> SessionData { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, string> UserSessionData { get; set; } = new Dictionary<string, string>();
        public bool Publish { get; set; }
        public bool IsForm { get; private set; } // formsコントロールである場合のみに制御される。（trueであれば、formsコントロールにより制御されていることも含まれる）

        public bool IsMcp
        {
            get
            {
                return RequestPath.StartsWithSegments(McpConstants.BasePath);
            }
        }

        public List<string> ControlledOrder { get; set; }
        public QueryStrings QueryStrings { get; set; } = new QueryStrings();
        public Forms Forms { get; set; } = new Forms();
        public string FormStringRaw { get; set; }
        public string FormString { get; set; }
        public List<PostedFile> PostedFiles { get; set; } = new List<PostedFile>();
        public bool HasRoute { get; set; }
        public string HttpMethod { get; set; }
        public bool Ajax { get; set; }
        public bool Mobile { get; set; }
        public bool Responsive { get; set; }
        public Dictionary<string, string> RouteData { get; set; } = new Dictionary<string, string>();
        public string ApplicationPath { get; set; }
        public string AbsoluteUri { get; set; }
        public string AbsolutePath { get; set; }
        public PathString RequestPath { get; set; }
        public string Url { get; set; }
        public string UrlReferrer { get; set; }
        public string Query { get; set; }
        public string Controller { get; set; }
        public string Action { get; set; }
        public string Page { get; set; }
        public string Server { get; set; }
        public int TenantId { get; set; }
        public int TargetTenantId { get; set; }
        public long SiteId { get; set; }
        public long Id { get; set; }
        public Dictionary<long, Permissions.Types> PermissionHash { get; set; }
        public Dictionary<string, ContextPermission> ContextPermissions { get; set; } = [];
        public Dictionary<long, List<string>> ReservedJobTypeLabelHash { get; set; } = [];
        public Dictionary<string, HashSet<string>> PublishReferencedValuesHash { get; set; } = [];
        public List<int> Groups { get; set; }
        public string Guid { get; set; }
        public TenantModel.LogoTypes LogoType { get; set; }
        public string TenantTitle { get; set; }
        public long TenantTotalRecordCount { get; set; }
        public string SiteTitle { get; set; }
        public string RecordTitle { get; set; }
        public bool DisableAllUsersPermission { get; set; }
        public bool DisableApi { get; set; }
        public bool AllowExtensionsApi { get; set; }
        public bool DisableStartGuide { get; set; }
        public string HtmlTitleTop { get; set; }
        public string HtmlTitleSite { get; set; }
        public string HtmlTitleRecord { get; set; }
        public string TopStyle { get; set; }
        public string TopScript { get; set; }
        public string TenantTheme { get; set; }
        public int TenantFirstDayOfWeek { get; set; } = FirstDayOfWeeks.Inherit;
        public int DeptId { get; set; }
        public int UserId { get; set; }
        public string LoginId { get; set; }
        public Dept Dept { get; set; }
        public User User { get; set; }
        public string UserHostName { get; set; }
        public string UserHostAddress { get; set; }
        public string UserAgent { get; set; }
        public string Language { get; set; } = Parameters.Service.DefaultLanguage;
        public string UserTheme { get; set; } = Parameters.User.Theme;
        public bool Developer { get; set; }
        public TimeZoneInfo TimeZoneInfo { get; set; } = Environments.TimeZoneInfoDefault;
        public UserSettings UserSettings { get; set; }
        public bool HasPrivilege { get; set; }
        public ContractSettings ContractSettings { get; set; } = new ContractSettings();
        public bool Api { get; set; }
        public decimal ApiVersion { get; set; } = Parameters.Api.Version;
        public string ApiRequestBody { get; set; }
        public string ApiKey { get; set; }
        public string ApiAllowIpAddressRange { get; set; }
        public bool ApiSsCache { get; set; }
        public string RequestDataString { get => !string.IsNullOrEmpty(ApiRequestBody) ? ApiRequestBody : FormString; }
        public string ContentType { get; set; }
        public long ServerScriptDepth { get; set; } = 0;
        public bool ServerScriptDisabled { get; set; }
        public bool IsNew { get; set; }
        public List<ParameterAccessor.Parts.ExtendedField> ExtendedFields { get; set; }
        public string AuthenticationType { get; set; }
        public bool? IsAuthenticated { get; set; }
        public IEnumerable<Claim> UserClaims { get; set; }
        public string IdentityType { get; set; }
        public bool Request { get; set; }
        public bool BackgroundServerScript { get; set; }
        public bool IsBackgroundJob { get; set; }
        public System.Net.CookieContainer ServerScriptCookieContainer { get; set; }
        public string Nonce { get; set; }
        public AntiforgeryTokenSet Tokens { get; set; } = null; // CSRF対策用の処理をHtmlPartsで行うための情報を保持

        public Context(
            bool request = true,
            bool sessionStatus = true,
            bool sessionData = true,
            bool user = true,
            bool item = true,
            bool setPermissions = true,
            string apiRequestBody = null,
            string contentType = null,
            bool api = false)
        {
            Request = request;
            Set(
                request: request,
                sessionStatus: sessionStatus,
                setData: sessionData,
                user: user,
                item: item,
                setPermissions: setPermissions,
                apiRequestBody: apiRequestBody,
                contentType: contentType);
            if (ApiRequestBody != null)
            {
                SiteInfo.Refresh(context: this);
            }
            Api = api;
        }

        public Context(
            int tenantId,
            int deptId = 0,
            int userId = 0,
            string language = null,
            bool request = true,
            bool setAuthenticated = false,
            Context context = null)
        {
            if (context?.Request != false)
            {
                if (request)
                {
                    Request = request;
                    SetRequests();
                }
            }
            else
            {
                CopyRequests(context: context);
            }
            TenantId = tenantId;
            DeptId = deptId;
            UserId = userId;
            Dept = SiteInfo.Dept(
                tenantId: TenantId,
                deptId: DeptId);
            User = SiteInfo.User(
                context: this,
                userId: UserId);
            if (setAuthenticated)
            {
                Authenticated = !User.Anonymous() && UserId > 0;
            }
            Language = language ?? Language;
            UserHostAddress = HasRoute
                ? GetUserHostAddress()
                : null;
            HasPrivilege = Permissions.PrivilegedUsers(User.LoginId);
            SetTenantProperties();
            if (context?.Request != false) SetPublish();
            SetPermissions();
            SetTenantCaches();
        }

        public Context(ICollection<IFormFile> files, string apiRequestBody = null, string contentType = null, bool api = false)
        {
            Set(apiRequestBody: apiRequestBody, contentType: contentType);
            SetPostedFiles(context: this, files: files);
            Api = api;
        }

        public void Set(
            bool request = true,
            bool sessionStatus = true,
            bool setData = true,
            bool user = true,
            bool item = true,
            bool setPermissions = true,
            string apiRequestBody = null,
            string contentType = null)
        {
            ApiRequestBody = apiRequestBody;
            ContentType = contentType;
            if (request) SetRequests();
            if (sessionStatus) SetSessionGuid();
            if (item) SetItemProperties();
            if (user) SetUserProperties(sessionStatus, setData);
            if (item) SetSwitchTenant(sessionStatus, setData);
            SetTenantProperties();
            if (Authenticated && !Parameters.MultiTenant.IsProtectedTenant(TenantId) && ContractSettings.OverDeadline(context: this))
            {
                Authenticated = false;
            }
            if (request) SetPublish();
            if (User == null)
            {
                if (IsForm) { User = User.CreateFormUser(TenantId); }
                else if (Publish) { User = User.CreatePublishUser(TenantId); }
            }
            if (request && setPermissions) SetPermissions();
            SetTenantCaches();
        }

        private void SetRequests()
        {
            HasRoute = AspNetCoreHttpContext.Current != null;
            if (HasRoute)
            {
                var user = AspNetCoreHttpContext.Current.User;
                if (user != null)
                {
                    LoginId = user.Identity?.Name;
                    AuthenticationType = user.Identity?.AuthenticationType;
                    IsAuthenticated = user.Identity?.IsAuthenticated;
                    UserClaims = user.Claims;
                    IdentityType = user.Identity?.GetType().Name;
                }
                var request = AspNetCoreHttpContext.Current.Request;
                FormStringRaw = CreateFormStringRaw(AspNetCoreHttpContext.Current.Request);
                FormString = HttpUtility.UrlDecode(FormStringRaw, Encoding.UTF8);
                HttpMethod = request?.Method;
                Ajax = IsAjax();
                Mobile = IsMobile(AspNetCoreHttpContext.Current.Request);
                RouteData = GetRouteData();
                Server = CreateServer();
                ApplicationPath = CreateApplicationPath();
                AbsoluteUri = CreateAbsoluteUri();
                AbsolutePath = CreateAbsolutePath();
                RequestPath = request.Path;
                Url = CreateUrl(AspNetCoreHttpContext.Current.Request);
                UrlReferrer = CreateUrlReferrer(AspNetCoreHttpContext.Current.Request);
                Query = AspNetCoreHttpContext.Current.Request.QueryString.ToString();
                Controller = RouteData.Get("controller")?.ToLower() ?? string.Empty;
                Action = RouteData.Get("action")?.ToLower() ?? string.Empty;
                Id = RouteData.Get("id")?.ToLong() ?? 0;
                Guid = RouteData.Get("guid")?.ToUpper();
                UserHostName = AspNetCoreHttpContext.Current?.Connection?.RemoteIpAddress?.ToString();
                UserHostAddress = GetUserHostAddress();
                UserAgent = CreateUserAgent(AspNetCoreHttpContext.Current.Request);
                Nonce = AspNetCoreHttpContext.Current.Items["Nonce"]?.ToString() ?? string.Empty;
            }
        }

        private void CopyRequests(Context context)
        {
            if (context != null)
            {
                LoginId = context.LoginId;
                AuthenticationType = context.AuthenticationType;
                IsAuthenticated = context.IsAuthenticated;
                UserClaims = context.UserClaims;
                FormStringRaw = context.FormStringRaw;
                FormString = context.FormString;
                HttpMethod = context.HttpMethod;
                Ajax = context.Ajax;
                Mobile = context.Mobile;
                RouteData = context.RouteData;
                Server = context.Server;
                ApplicationPath = context.ApplicationPath;
                AbsoluteUri = context.AbsoluteUri;
                AbsolutePath = context.AbsolutePath;
                RequestPath = context.RequestPath;
                Url = context.Url;
                UrlReferrer = context.UrlReferrer;
                Query = context.Query;
                Controller = context.Controller;
                Action = context.Action;
                Id = context.Id;
                Guid = context.Guid;
                UserHostName = context.UserHostName;
                UserHostAddress = context.UserHostAddress;
                UserAgent = context.UserAgent;
            }
        }

        private void SetSessionGuid()
        {
            var cookieSessionGuid = GetSessionGuidFromCookie();
            if (!string.IsNullOrWhiteSpace(cookieSessionGuid))
            {
                SessionGuid = cookieSessionGuid;
                return;
            }
            SetSessionGuidCookie(SessionGuid);
        }

        public static string GetSessionGuidFromCookie()
        {
            var protectedSessionGuid = AspNetCoreHttpContext.Current?.Request?.Cookies?[SessionGuidCookieName];
            if (string.IsNullOrWhiteSpace(protectedSessionGuid)) return null;
            var protector = GetSessionGuidProtector();
            if (protector == null)
            {
                DeleteSessionGuidCookie();
                return null;
            }
            try
            {
                return protector.Unprotect(protectedSessionGuid);
            }
            catch (CryptographicException)
            {
                DeleteSessionGuidCookie();
                return null;
            }
        }

        public static void SetSessionGuidCookie(string sessionGuid)
        {
            if (string.IsNullOrWhiteSpace(sessionGuid)) return;
            var httpContext = AspNetCoreHttpContext.Current;
            if (httpContext?.Response == null) return;
            if (httpContext.Response.HasStarted) return;
            var protectedSessionGuid = ProtectSessionGuid(sessionGuid);
            if (string.IsNullOrWhiteSpace(protectedSessionGuid)) return;
            httpContext.Response.Cookies.Append(
                SessionGuidCookieName,
                protectedSessionGuid,
                CreateSessionGuidCookieOptions(httpContext));
        }

        public static void DeleteSessionGuidCookie()
        {
            var httpContext = AspNetCoreHttpContext.Current;
            if (httpContext?.Response == null) return;
            if (httpContext.Response.HasStarted) return;
            httpContext.Response.Cookies.Delete(
                SessionGuidCookieName,
                CreateSessionGuidCookieOptions(httpContext));
        }

        private static CookieOptions CreateSessionGuidCookieOptions(HttpContext httpContext)
        {
            return new CookieOptions
            {
                HttpOnly = true,
                Secure = Parameters.Security.SecureCookies
                    || (httpContext?.Request?.IsHttps ?? false),
                SameSite = SameSiteMode.Lax,
                Path = httpContext?.Request.PathBase.HasValue == true
                    ? httpContext.Request.PathBase.Value
                    : "/"
            };
        }

        private static IDataProtector GetSessionGuidProtector()
        {
            return AspNetCoreHttpContext.Current?.RequestServices
                ?.GetService<IDataProtectionProvider>()
                ?.CreateProtector(SessionGuidCookiePurpose);
        }

        private static string ProtectSessionGuid(string sessionGuid)
        {
            if (string.IsNullOrWhiteSpace(sessionGuid)) return null;
            return GetSessionGuidProtector()?.Protect(sessionGuid);
        }

        public void SetItemProperties()
        {
            if (HasRoute)
            {
                switch (Controller)
                {
                    case "binaries":
                    case "items":
                    case "publishes":
                    case "forms":
                        if (Id > 0)
                        {
                            Repository.ExecuteTable(
                                context: this,
                                statements: Rds.SelectItems(
                                    column: Rds.ItemsColumn()
                                        .SiteId()
                                        .ReferenceId()
                                        .Title(),
                                    where: Rds.ItemsWhere()
                                        .Add(or: Rds.ItemsWhere()
                                            .ReferenceId(Id)
                                            .ReferenceId(sub: Rds.SelectItems(
                                                column: Rds.ItemsColumn().SiteId(),
                                                where: Rds.ItemsWhere().ReferenceId(Id)))),
                                    distinct: true))
                                        .AsEnumerable()
                                        .ForEach(dataRow =>
                                        {
                                            if (dataRow.Long("SiteId") == dataRow.Long("ReferenceId"))
                                            {
                                                SiteId = dataRow.Long("ReferenceId");
                                                SiteTitle = dataRow.String("Title");
                                            }
                                            else
                                            {
                                                RecordTitle = dataRow.String("Title");
                                            }
                                            TargetTenantId = dataRow.Int("TenantId");
                                        });
                        }
                        Page = Controller + "/"
                            + SiteId
                            + (TrashboxActions()
                                ? "/trashbox"
                                : string.Empty);
                        ExtendedFields = Parameters.ExtendedFields
                            .ExtensionWhere<ParameterAccessor.Parts.ExtendedField>(context: this)
                            .ToList();
                        break;
                    case "groups":
                        Page = Controller;
                        ExtendedFields = GroupUtilities.GetExtendedFields(context: this);
                        break;
                    case "users":
                        Page = Id > 0
                            ? $"{Controller}/{Id}"
                            : Controller;
                        break;
                    default:
                        Page = Controller;
                        break;
                }
            }
        }

        private void SetSwitchTenant(bool sessionStatus, bool setData)
        {
            Extension.SwichTenant(context: this);
            if (this.SwitchTenant) SetUserProperties(sessionStatus: false, setData: false);
        }

        private void SetUserProperties(bool sessionStatus, bool setData)
        {
            if (HasRoute)
            {
                if (setData) SetData();
                var jsonDeserializedRequestApi = RequestDataString.Deserialize<Api>();
                InvalidJsonData = AspNetCoreHttpContext.Current.Request.HasJsonContentType() && !RequestDataString.IsNullOrEmpty() && jsonDeserializedRequestApi is null;
                SetApiOptions(api: jsonDeserializedRequestApi);
                if (jsonDeserializedRequestApi?.ApiKey.IsNullOrEmpty() == false)
                {
                    ApiKey = jsonDeserializedRequestApi.ApiKey;
                    SetUser(userModel: GetUser(where: Rds.UsersWhere()
                        .ApiKey(ApiKey)));
                }
                else if (LoginId.IsNullOrEmpty() == false && IsMcp == false)
                {
                    var loginId = Strings.CoalesceEmpty(
                        Permissions.PrivilegedUsers(
                            loginId: AspNetCoreHttpContext.Current?.User?.Identity.Name)
                                ? SessionData.Get("SwitchLoginId")
                                : null,
                            SessionData.Get("SwitchTenantId") != null
                                ? SessionData.Get("SwitchLoginId")
                                : null,
                        LoginId);
                    SetUser(userModel: GetUser(where: Rds.UsersWhere().LoginId(
                        value: Sqls.EscapeValue(loginId),
                        _operator: Sqls.LikeWithEscape)));
                }
                else
                {
                    if (sessionStatus) Language = SessionLanguage();
                }
                UserSessionData = SessionUtilities.Get(
                    context: this,
                    includeUserArea: Controller == "sessions",
                    sessionGuid: "@" + UserId);
            }
        }

        private void SetApiOptions(Api api)
        {

            if (Parameters.Api.Compatibility_1_3_12)
            {
                if (api?.ApiKey.IsNullOrEmpty() == false)
                {
                    ApiVersion = api.ApiVersion;
                }
            }
            else
            {
                ApiVersion = api?.ApiVersion ?? ApiVersion;
            }
            ApiSsCache = api?.SsCache ?? false;
        }

        private UserModel GetUser(Rds.UsersWhereCollection where)
        {
            return new UserModel().Get(
                context: this,
                ss: null,
                where: where
                    .Disabled(false)
                    .Lockout(false));
        }

        public void SetUserProperties(UserModel userModel, bool noHttpContext = false)
        {
            SetUser(
                userModel: userModel,
                noHttpContext: noHttpContext);
            SetPermissions();
        }

        private void SetUser(UserModel userModel, bool noHttpContext = false)
        {
            if (userModel.AccessStatus == Databases.AccessStatuses.Selected)
            {
                SwitchUser = SessionData.Get("SwitchLoginId") != null;
                Authenticated = true;
                TenantId = userModel.TenantId;
                DeptId = userModel.DeptId;
                UserId = userModel.UserId;
                Dept = SiteInfo.Dept(tenantId: TenantId, deptId: DeptId);
                User = SiteInfo.User(context: this, userId: UserId);
                Language = userModel.Language;
                UserTheme = userModel.Theme;
                UserHostAddress = noHttpContext
                    ? string.Empty
                    : GetUserHostAddress();
                Developer = userModel.Developer;
                TimeZoneInfo = userModel.TimeZoneInfo;
                UserSettings = userModel.UserSettings;
                ApiAllowIpAddressRange = userModel.ApiAllowIpAddressRange;
                HasPrivilege = Permissions.PrivilegedUsers(userModel.LoginId);
                if (!Parameters.MultiTenant.IsProtectedTenant(TenantId) && !Parameters.AllowMultiTenants())
                {
                    Authenticated = false;
                }
            }
        }

        public void SetTenantProperties(bool force = false)
        {
            if (HasRoute || force)
            {
                var dataRow = Repository.ExecuteTable(
                    context: this,
                    statements: Rds.SelectTenants(
                        column: Rds.TenantsColumn()
                            .Title()
                            .ContractSettings()
                            .ContractDeadline()
                            .LogoType()
                            .DisableAllUsersPermission()
                            .DisableApi()
                            .AllowExtensionsApi()
                            .DisableStartGuide()
                            .HtmlTitleTop()
                            .HtmlTitleSite()
                            .HtmlTitleRecord()
                            .TopStyle()
                            .TopScript()
                            .Theme()
                            .FirstDayOfWeek()
                            .TotalRecordCount(),
                        where: Rds.TenantsWhere().TenantId(TenantId)))
                            .AsEnumerable()
                            .FirstOrDefault();
                if (dataRow != null)
                {
                    TenantTitle = dataRow.String("Title");
                    ContractSettings = dataRow.String("ContractSettings")
                        .Deserialize<ContractSettings>() ?? ContractSettings;
                    ContractSettings.Deadline = dataRow?.DateTime("ContractDeadline");
                    LogoType = (TenantModel.LogoTypes)dataRow.Int("LogoType");
                    DisableAllUsersPermission = dataRow.Bool("DisableAllUsersPermission");
                    DisableApi = dataRow.Bool("DisableApi");
                    AllowExtensionsApi = dataRow.Bool("AllowExtensionsApi");
                    DisableStartGuide = dataRow.Bool("DisableStartGuide");
                    HtmlTitleTop = dataRow.String("HtmlTitleTop");
                    HtmlTitleSite = dataRow.String("HtmlTitleSite");
                    HtmlTitleRecord = dataRow.String("HtmlTitleRecord");
                    TopStyle = dataRow.String("TopStyle");
                    TopScript = dataRow.String("TopScript");
                    TenantTheme = dataRow.String("Theme");
                    TenantFirstDayOfWeek = dataRow.Int("FirstDayOfWeek");
                    TenantTotalRecordCount = dataRow.Long(name: "TotalRecordCount");
                }
            }
        }

        private void SetData()
        {
            SessionData = SessionUtilities.Get(
                context: this,
                includeUserArea: Controller == "sessions");
            var responsive = SessionData.Get("Responsive");
            Responsive = Mobile
                && (responsive.IsNullOrEmpty()
                    || responsive.ToBool())
                        ? true
                        : false;
            SessionUtilities.DeleteOldSessions(context: this);
            var request = AspNetCoreHttpContext.Current.Request;
            foreach (var o in request.QueryString.Value?.PadLeft(1, '?').Substring(1).Split('&'))
            {
                var keyAndValue = o.Split('=');
                var key = HttpUtility.UrlDecode(keyAndValue.FirstOrDefault());
                var value = HttpUtility.UrlDecode(keyAndValue.Skip(1).FirstOrDefault());
                QueryStrings[key] = value;
            }
            if (request.HasFormContentType)
                request.Form.Keys
                    .Where(o => o != null)
                    .ForEach(key =>
                        Forms.AddIfNotConainsKey(key, request.Form[key]));
            IsNew = Forms.Bool("IsNew") || Action == "new";
            var controlId = Forms.ControlId();
            ControlledOrder = Forms.List("ControlledOrder");
            if (!controlId.IsNullOrEmpty())
            {
                ControlledOrder.RemoveAll(o => o == controlId);
                ControlledOrder.Insert(0, controlId);
            }
        }

        private void SetPostedFiles(Context context, ICollection<IFormFile> files)
        {
            files?.ForEach(file =>
            {
                var fileName = Files.NormalizeFileName(fileName: file.FileName);
                PostedFiles.Add(new PostedFile()
                {
                    Guid = new HttpPostedFile(file).WriteToTemp(
                        context: context,
                        fileName: fileName),
                    FileName = fileName.Split(System.IO.Path.DirectorySeparatorChar).Last(),
                    Extension = System.IO.Path.GetExtension(fileName),
                    Size = file.Length,
                    ContentType = file.ContentType,
                    ContentRange = file.Length > 0
                        ? new System.Net.Http.Headers.ContentRangeHeaderValue(
                            0,
                            file.Length - 1,
                            file.Length)
                        : new System.Net.Http.Headers.ContentRangeHeaderValue(0, 0, 0),
                    InputStream = file.OpenReadStream()
                });
            });
        }

        public RdsUser RdsUser()
        {
            return new RdsUser()
            {
                TenantId = TenantId,
                DeptId = DeptId,
                UserId = UserId
            };
        }

        public CultureInfo CultureInfo()
        {
            return new CultureInfo(LanguageTag());
        }

        public string LanguageTag()
        {
            return LanguageUtilities.LanguageTag(language: Language);
        }

        public Message Message()
        {
            return SessionData.Get("Message")?.Deserialize<Message>();
        }

        public double SessionAge()
        {
            return (DateTime.Now - (SessionData.Get("StartTime")?.ToDateTime()
                ?? DateTime.Now)).TotalMilliseconds;
        }

        public double SessionRequestInterval()
        {
            SessionUtilities.SetLastAccessTime(context: this);
            return (DateTime.Now - (SessionData.Get("LastAccessTime")?.ToDateTime()
                ?? DateTime.Now)).TotalMilliseconds;
        }

        public void SetPublish()
        {
            if (!HasRoute) return;


            switch (Controller)
            {
                case "publishes":
                case "publishbinaries":
                    TrySetupController(
                        extensionKey: "Publish",
                        validator: dr => dr.Bool("Publish"),
                        specificAction: dr => Publish = true
                    );
                    break;

                case "forms":
                case "formbinaries":
                    TrySetupController(
                        extensionKey: "Form",
                        validator: dr => !dr.String("Form").IsNullOrEmpty(),
                        specificAction: dr =>
                        {
                            Id = dr.Int("SiteId");
                            IsForm = true;
                        }
                    );
                    break;
            }

            bool TrySetupController(string extensionKey, Func<DataRow, bool> validator, Action<DataRow> specificAction)
            {
                var dataRow = GetDataRow();
                if (dataRow == null || !validator(dataRow)) return false;

                var cs = dataRow.String("ContractSettings").Deserialize<ContractSettings>() ?? ContractSettings;

                if (!IsExtensionAllowed(extensionKey, cs)) return false;

                SetCommonProperties(dataRow, cs);

                specificAction(dataRow);
                return true;
            }

            bool IsExtensionAllowed(string extensionKey, ContractSettings cs)
            {
                if (extensionKey == "Form")
                {
                    return Parameters.Form.Enabled == true || cs.Extensions.Get(extensionKey);
                }
                return cs.Extensions.Get(extensionKey);
            }

            void SetCommonProperties(DataRow dataRow, ContractSettings contractSettings)
            {
                TenantId = dataRow.Int("TenantId");
                ContractSettings = contractSettings;
                HtmlTitleTop = dataRow.String("HtmlTitleTop");
                HtmlTitleSite = dataRow.String("HtmlTitleSite");
                HtmlTitleRecord = dataRow.String("HtmlTitleRecord");
            }

            DataRow GetDataRow()
            {
                var statement = Rds.SelectSites(
                    column: Rds.SitesColumn()
                        .TenantId()
                        .Publish()
                        .Form()
                        .SiteId()
                        .Tenants_ContractSettings()
                        .Tenants_HtmlTitleTop()
                        .Tenants_HtmlTitleSite()
                        .Tenants_HtmlTitleRecord(),
                    join: Rds.SitesJoin().Add(new SqlJoin(
                        tableBracket: "\"Tenants\"",
                        joinType: SqlJoin.JoinTypes.Inner,
                        joinExpression: "\"Sites\".\"TenantId\"=\"Tenants\".\"TenantId\"")),
                    where: GetSiteIdQuery());

                var dataTable = Repository.ExecuteTable(
                    context: this,
                    statements: statement);

                return dataTable.AsEnumerable().FirstOrDefault();
            }

            SqlWhereCollection GetSiteIdQuery()
            {
                var col = Rds.ItemsColumn().SiteId();
                var where = new SqlWhereCollection();
                var selectSub = new SqlSelect();
                var returnWhere = new SqlWhereCollection();

                switch (Controller)
                {
                    case "publishes":
                        where = Rds.ItemsWhere().ReferenceId(value: Id);
                        selectSub = Rds.SelectItems(column: col, where: where);
                        returnWhere = Rds.SitesWhere().SiteId(sub: selectSub);
                        break;

                    case "publishbinaries":
                        where = Guid.IsNullOrEmpty() ? Rds.ItemsWhere().ReferenceId(value: Id)
                            : Rds.ItemsWhere().ReferenceId(sub: Rds.SelectBinaries(
                                                        column: Rds.BinariesColumn().ReferenceId(),
                                                        where: Rds.BinariesWhere().Guid(Guid)));
                        selectSub = Rds.SelectItems(column: col, where: where);
                        returnWhere = Rds.SitesWhere().SiteId(sub: selectSub);
                        break;

                    case "forms":
                    case "formbinaries":
                        where = Rds.ItemsWhere().ReferenceId(sub: Rds.SelectBinaries(
                                                        column: Rds.BinariesColumn().ReferenceId(),
                                                        where: Rds.BinariesWhere().Guid(Guid)));
                        selectSub = Rds.SelectItems(column: col, where: where);
                        returnWhere = Rds.SitesWhere()
                            .Or(or: Rds.SitesWhere().Form(Guid).SiteId(sub: selectSub));
                        break;
                }
                return returnWhere;
            }

        }

        public Dictionary<string, string> GetRouteData()
        {
            return AspNetCoreHttpContext.Current.GetRouteData()?.Values?
                .ToDictionary(
                    o => o.Key.ToLower(),
                    o => o.Value.ToString())
                        ?? new Dictionary<string, string>();
        }

        private string SessionLanguage()
        {
            var types = Def.ColumnTable.Users_Language.ChoicesText
                .SplitReturn()
                .Select(o => o.Split_1st())
                .ToList();
            var language = string.Empty;
            if (HasRoute)
            {
                language = QueryStrings.Data("Language");
                if (!language.IsNullOrEmpty())
                {
                    SessionUtilities.Set(
                        context: this,
                        key: "Language",
                        value: language);
                }
                else
                {
                    language = LanguageUtilities.AcceptLanguageToLanguage(HttpAcceptLanguage())
                        ?? Parameters.Service?.DefaultLanguage;
                }
                language = SessionData.Get("Language") ?? language;
            }
            return types.Contains(language)
                ? language
                : Parameters.Service?.DefaultLanguage;
        }

        private static string HttpAcceptLanguage()
        {
            return AspNetCoreHttpContext.Current?.Request?.GetTypedHeaders()?.AcceptLanguage?.FirstOrDefault()?.Value.ToString();
        }

        public void SetPermissions()
        {
            PermissionHash = Permissions.Get(context: this);
            Groups = PermissionUtilities.Groups(context: this);
        }

        public void SetPermissionType(SiteSettings ss, Permissions.Types? type)
        {
            var cp = GetContextPermission(ss: ss);
            cp.PermissionType = type;
        }

        public void SetPermissions(SiteSettings ss, long referenceId = 0)
        {
            var cp = new ContextPermission();
            if (Publish)
            {
                cp.PermissionType = Permissions.Types.Read;
                cp.ItemPermissionType = Permissions.Types.Read;
            }
            else if (IsForm)
            {
                cp.PermissionType = ss.Linked && ss.Publish
                    ? Permissions.Types.Read
                    : Permissions.Types.Create;
                cp.ItemPermissionType = ss.Linked && ss.Publish
                    ? Permissions.Types.Read
                    : Permissions.Types.Create;
            }
            else if (Controller != "publishes")
            {
                if (PermissionHash?.ContainsKey(ss.InheritPermission) == true)
                {
                    cp.PermissionType = PermissionHash[ss.InheritPermission];
                }
                if (referenceId != 0 && PermissionHash?.ContainsKey(referenceId) == true)
                {
                    cp.ItemPermissionType = PermissionHash[referenceId];
                }
                if (ss.LockedTable())
                {
                    var lockedPermissionType = Permissions.Types.Read
                        | Permissions.Types.Export
                        | Permissions.Types.SendMail;
                    cp.PermissionType &= lockedPermissionType;
                    cp.ItemPermissionType &= lockedPermissionType;
                }
            }
            ContextPermissions[$"{ss.SiteId}_{ss.ReferenceType}"] = cp;
        }

        public Permissions.Types GetPermissionType(SiteSettings ss, bool site = false)
        {
            var cp = GetContextPermission(ss: ss);
            var permission = Permissions.Types.NotSet;
            if (cp.PermissionType != null)
            {
                permission |= (Permissions.Types)cp.PermissionType;
            }
            if (cp.ItemPermissionType != null && !site)
            {
                permission |= (Permissions.Types)cp.ItemPermissionType;
            }
            return permission;
        }

        public ContextPermission GetContextPermission(SiteSettings ss)
        {
            var cp = ContextPermissions.Get($"{ss.SiteId}_{ss.ReferenceType}");
            if (cp == null)
            {
                SetPermissions(
                    ss: ss,
                    referenceId: Id);
                cp = ContextPermissions.Get($"{ss.SiteId}_{ss.ReferenceType}");
            }
            return cp;
        }

        public void SetTenantCaches()
        {
            if (TenantId != 0 && !SiteInfo.TenantCaches.ContainsKey(TenantId))
            {
                try
                {
                    SiteInfo.TenantCaches.TryAdd(
                        key: TenantId,
                        value: new TenantCache(context: this));
                    SiteInfo.Refresh(context: this);
                }
                catch (Exception)
                {
                }
            }
        }

        private string GetUserHostAddress()
        {
            var xFoForwardedFor = new Microsoft.Extensions.Primitives.StringValues();
            var address = AspNetCoreHttpContext.Current?.Request?.Headers?.TryGetValue("X-Forwarded-For", out xFoForwardedFor) == true
                ? xFoForwardedFor.FirstOrDefault()
                : null;
            return ParseUserHostAddress(
                xForwardedFor: address,
                remoteIpAddress: AspNetCoreHttpContext.Current?.Connection?.RemoteIpAddress?.ToString());
        }

        internal static string ParseUserHostAddress(string xForwardedFor, string remoteIpAddress)
        {
            if (xForwardedFor == null)
            {
                return remoteIpAddress;
            }
            var address = xForwardedFor
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .FirstOrDefault();
            if (address == null)
            {
                return remoteIpAddress;
            }
            var sn = address.IndexOf("[");
            var en = address.IndexOf("]");
            if (sn == 0 && en > sn + 1)
            {
                return address.Substring(sn + 1, en - sn - 1);
            }
            if (address.Count(c => c == ':') > 1)
            {
                return address;
            }
            var n = address.IndexOf(":");
            if (n <= 0)
            {
                return address;
            }
            var host = address.Substring(0, n);
            return IPAddress.TryParse(host, out _) ? host : address;
        }

        public string RequestData(string name, bool either = false)
        {
            return either
                ? Strings.CoalesceEmpty(
                    QueryStrings.Data(name),
                    Forms.Data(name))
                : HttpMethod == "GET"
                    ? QueryStrings.Data(name)
                    : Forms.Data(name);
        }

        public bool TrashboxActions()
        {
            switch (Action)
            {
                case "trashbox":
                case "trashboxgridrows":
                case "restore":
                case "physicaldelete":
                    return true;
                default:
                    return false;
            }
        }

        public bool SiteTop()
        {
            return SiteId == 0 && Id == 0 && Controller == "items" && Action == "index";
        }

        public string GetLog()
        {
            return LogBuilder?.ToString();
        }

        public Column ExtendedFieldColumn(
            SiteSettings ss,
            string columnName,
            string extendedFieldType)
        {
            var viewFilter = ExtendedFields?.FirstOrDefault(o =>
                o.Name == columnName
                && o.FieldType == extendedFieldType);
            if (viewFilter != null)
            {
                return ExtendedFieldColumn(
                    ss: ss,
                    viewFilter: viewFilter);
            }
            return null;
        }

        public List<Column> ExtendedFieldColumns(
            SiteSettings ss,
            string extendedFieldType)
        {
            var extendedFieldColumns = ExtendedFields
                ?.Where(viewFilter => viewFilter.FieldType == extendedFieldType)
                .Select(viewFilter => ExtendedFieldColumn(
                    ss: ss,
                    viewFilter: viewFilter))
                .ToList()
                    ?? new List<Column>();
            return extendedFieldColumns;
        }

        private Column ExtendedFieldColumn(
            SiteSettings ss,
            ParameterAccessor.Parts.ExtendedField viewFilter)
        {
            var column = new Column()
            {
                SiteSettings = ss,
                ColumnName = viewFilter.Name,
                TypeName = viewFilter.TypeName,
                LabelText = viewFilter.LabelText,
                GridLabelText = viewFilter.LabelText,
                ChoicesText = viewFilter.ChoicesText,
                DefaultInput = viewFilter.DefaultInput,
                EditorFormat = viewFilter.EditorFormat,
                ControlType = viewFilter.ControlType,
                ValidateRequired = viewFilter.ValidateRequired,
                ValidateNumber = viewFilter.ValidateNumber,
                ValidateDate = viewFilter.ValidateDate,
                ValidateEmail = viewFilter.ValidateEmail,
                MaxLength = viewFilter.MaxLength,
                ValidateEqualTo = viewFilter.ValidateEqualTo,
                ValidateMaxLength = viewFilter.ValidateMaxLength,
                DecimalPlaces = viewFilter.DecimalPlaces,
                Nullable = viewFilter.Nullable,
                Unit = viewFilter.Unit,
                Min = viewFilter.Min,
                Max = viewFilter.Max,
                Step = viewFilter.Step,
                AutoPostBack = viewFilter.AutoPostBack,
                FieldCss = viewFilter.FieldCss ?? (viewFilter.FieldType == "ViewExtensions" ? "field-auto-thin" : null),
                CheckFilterControlType = (ColumnUtilities.CheckFilterControlTypes)viewFilter.CheckFilterControlType,
                DateTimeStep = viewFilter.DateTimeStep,
                Size = ss.ColumnDefinitionHash.Get("NumA")?.Size ?? string.Empty,
                ControlCss = viewFilter.ControlCss,
                After = viewFilter.After,
                SqlParam = viewFilter.SqlParam
            };
            if (column.HasChoices())
            {
                column.SetChoiceHash(
                    context: this,
                    siteId: SiteId);
            }
            return column;
        }

        public ISqlCommand CreateSqlCommand()
        {
            return GetSqlObjectFactory().CreateSqlCommand();
        }

        public ISqlParameter CreateSqlParameter()
        {
            return GetSqlObjectFactory().CreateSqlParameter();
        }

        public ISqlDataAdapter CreateSqlDataAdapter(ISqlCommand sqlCommand)
        {
            return GetSqlObjectFactory().CreateSqlDataAdapter(sqlCommand);
        }

        public ISqlParameter CreateSqlParameter(string name, object value)
        {
            return GetSqlObjectFactory().CreateSqlParameter(name, value);
        }

        public ISqlConnection CreateSqlConnection(string connectionString)
        {
            return GetSqlObjectFactory().CreateSqlConnection(connectionString);
        }

        public ISqlConnectionStringBuilder CreateSqlConnectionStringBuilder(string connectionString)
        {
            return GetSqlObjectFactory().CreateSqlConnectionStringBuilder(connectionString);
        }

        public ISqls Sqls
        {
            get
            {
                return GetSqlObjectFactory().Sqls;
            }
        }

        public ISqlCommandText SqlCommandText
        {
            get
            {
                return GetSqlObjectFactory().SqlCommandText;
            }
        }

        public ISqlResult SqlResult
        {
            get
            {
                return GetSqlObjectFactory().SqlResult;
            }
        }

        public ISqlErrors SqlErrors
        {
            get
            {
                return GetSqlObjectFactory().SqlErrors;
            }
        }

        public ISqlDataType SqlDataType
        {
            get
            {
                return GetSqlObjectFactory().SqlDataType;
            }
        }

        public ISqlDefinitionSetting SqlDefinitionSetting
        {
            get
            {
                return GetSqlObjectFactory().SqlDefinitionSetting;
            }
        }

        static bool IsAjax()
        {
            return IsAjaxRequest(AspNetCoreHttpContext.Current.Request);
        }

        static bool IsAjaxRequest(HttpRequest request)
        {
            if (request == null)
                throw new ArgumentNullException("request");

            if (request.Headers != null)
                return request.Headers["X-Requested-With"] == "XMLHttpRequest";
            return false;
        }

        bool IsMobile(HttpRequest request)
        {
            Microsoft.Extensions.Primitives.StringValues value = new Microsoft.Extensions.Primitives.StringValues();
            return request?.Headers.TryGetValue("User-Agent", out value) == true ? value.Any(v => v.Contains("Mobile")) : false;
        }

        string CreateUrl(HttpRequest request)
        {
            var basePath = request.PathBase.HasValue
                ? $"/{request.PathBase.Value.Trim('/')}"
                : string.Empty;
            var url = request != null
                ? $"{request.Scheme}://{request.Host.Value}{basePath}{request.Path.Value}{request.QueryString.Value}"
                : null;
            return url;
        }

        public string CreateUrlReferrer(HttpRequest request)
        {
            return request.Headers.TryGetValue("Referer", out var value)
                ? value.FirstOrDefault().ToString()
                : null;
        }

        string CreateUserAgent(HttpRequest request)
        {
            return request.Headers.TryGetValue("User-Agent", out var value)
                ? value.FirstOrDefault()
                : null;
        }

        private string CreateFormStringRaw(HttpRequest request)
        {
            if (!AspNetCoreHttpContext.Current.Request.HasFormContentType) return string.Empty;
            if (request.Form.Count == 1 && string.IsNullOrEmpty(request.Form.First().Value)) return request.Form.First().Key;
            return string.Join('&', request.Form?.Select(data => $"{HttpUtility.UrlEncode(data.Key)}={HttpUtility.UrlEncode(data.Value)}"));
        }


        public static string CreateApplicationPath()
        {
            var path = AspNetCoreHttpContext.Current.Request.PathBase.Value;
            return path.EndsWith("/")
                ? path
                : path + "/";
        }

        public static string CreateAbsoluteUri()
        {
            var request = AspNetCoreHttpContext.Current.Request;
            if (string.IsNullOrEmpty(request.Host.Host)) return string.Empty;
            var uriBuilder = new UriBuilder();
            uriBuilder.Scheme = request.Scheme;
            uriBuilder.Host = request.Host.Host;
            if (request.Host.Port.HasValue) uriBuilder.Port = request.Host.Port.Value;
            uriBuilder.Path = request.PathBase.Value + request.Path.Value;
            uriBuilder.Query = request.QueryString.ToString();
            var uri = uriBuilder.Uri.AbsoluteUri;
            return uri;
        }

        public static string CreateAbsolutePath()
        {
            return AspNetCoreHttpContext.Current.Request.PathBase.Value
                + AspNetCoreHttpContext.Current.Request.Path.Value;
        }

        public static string CreateServer()
        {
            return
                AspNetCoreHttpContext.Current.Request.Scheme + "://" +
                AspNetCoreHttpContext.Current.Request.Host;
        }

        public static void SetSessionData(string name, object data)
        {
            AspNetCoreHttpContext.Current.Session.Set(name, Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(data)));
        }

        public static T GetSessionData<T>(string name)
        {
            if (!AspNetCoreHttpContext.Current.Session.TryGetValue(name, out var bytes)) return default(T);
            return JsonConvert.DeserializeObject<T>(Encoding.UTF8.GetString(bytes));
        }

        public static void Init()
        {
            SetFactory(item => new Context(item: item));
        }

        static Func<bool, Context> _factory;

        protected static void SetFactory(Func<bool, Context> factory)
        {
            _factory = factory;
        }

        public string VirtualPathToAbsolute(string virtualPath)
        {
            if (string.IsNullOrEmpty(virtualPath)) return virtualPath;
            if (!virtualPath.StartsWith('~')) return virtualPath;
            return virtualPath.Replace("~", (Request
                ? AspNetCoreHttpContext.Current.Request.PathBase.ToString()
                : string.Empty));
        }

        public void FormsAuthenticationSignIn(string userName, bool createPersistentCookie)
        {
            RotateSessionGuid();
            var userClaims = new List<Claim> { new Claim(ClaimTypes.Name, userName) };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(userClaims, "Forms"));
            var properties = new AuthenticationProperties() { IsPersistent = createPersistentCookie };
            AspNetCoreHttpContext.Current.SignInAsync(
                scheme: CookieAuthenticationDefaults.AuthenticationScheme,
                principal: principal,
                properties: properties);
        }

        public void FormsAuthenticationSignOut()
        {
            AspNetCoreHttpContext.Current.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme).Wait();
            if (Parameters.Session.UseKeyValueStore)
            {
                Implem.Pleasanter.Libraries.Redis.CacheForRedisConnection.Clear(SessionGuid);
            }
            else
            {
                AspNetCoreHttpContext.Current.Session.Clear();
            }
            DeleteSessionGuidCookie();
        }

        public void SessionAbandon()
        {
            if (Parameters.Session.UseKeyValueStore)
            {
                Implem.Pleasanter.Libraries.Redis.CacheForRedisConnection.Clear(SessionGuid);
            }
            else
            {
                AspNetCoreHttpContext.Current.Session.Clear();
            }
            DeleteSessionGuidCookie();
        }

        public void FederatedAuthenticationSessionAuthenticationModuleDeleteSessionTokenCookie()
        {
            var setCookieNames = AspNetCoreHttpContext.Current.Response.Headers.SetCookie
                .Select(o => o.Split_1st(';').Split_1st('=').Trim());
            var responceCookies = AspNetCoreHttpContext.Current.Response.Cookies;
            var requestCookies = AspNetCoreHttpContext.Current.Request.Cookies;
            var configuredPrefixes = Parameters.Security?.ExcludeCookiePrefixes?.Where(prefix => !prefix.IsNullOrWhiteSpace()) ?? [];
            var excludePrefixes = configuredPrefixes.Union(["Pleasanter_"]);
            var cookieKeys = requestCookies
                .Where(o => !setCookieNames.Contains(o.Key)
                            && !excludePrefixes.Any(prefix => o.Key.StartsWith(prefix)))
                .Select(o => o.Key);
            foreach (var key in cookieKeys)
            {
                responceCookies.Delete(key);
            }
        }

        public bool AuthenticationsWindows()
        {
            if (Parameters.Authentication.Provider == "Windows")
            {
                return true;
            }
            return IdentityType?.Contains("Windows") ?? false;
        }

        private static readonly Lazy<ISqlObjectFactory> _sqlObjectFactory = new Lazy<ISqlObjectFactory>(() =>
        {
            return RdsFactory.Create(Parameters.Rds.Dbms);
        });

        protected ISqlObjectFactory GetSqlObjectFactory()
        {
            return _sqlObjectFactory.Value;
        }

        public CultureInfo CultureInfoCurrency(string language)
        {
            switch (language)
            {
                case "en":
                    return new CultureInfo("en-US");
                case "zh":
                    return new CultureInfo("zh-CN");
                case "zh_tw":
                    return new CultureInfo("zh-TW");
                case "ja":
                    return new CultureInfo("ja-JP");
                case "de":
                    return new CultureInfo("de-DE");
                case "ko":
                    return new CultureInfo("ko-KR");
                case "es":
                    return new CultureInfo("es-ES");
                case "vn":
                    return new CultureInfo("vi-VN");
                default:
                    return new CultureInfo(language);
            }
        }

        public string TimeZoneInfoOffset()
        {
            return TimeZoneInfo != null
                ? (TimeZoneInfo.BaseUtcOffset >= TimeSpan.Zero ? "+" : "-") + TimeZoneInfo.BaseUtcOffset.ToString(@"hh\:mm")
                : "00:00";
        }

        public string Token()
        {
            if (!Request)
            {
                return string.Empty;
            }
            var tokenSource =
                GetSessionGuidFromCookie()
                ?? AspNetCoreHttpContext.Current?.Request?.Cookies?[AspNetCoreSessionCookieName];
            return tokenSource?.Sha512Cng();
        }

        public void RotateSessionGuid()
        {
            if (!Request)
            {
                return;
            }
            var oldSessionGuid = SessionGuid;
            if (string.IsNullOrWhiteSpace(oldSessionGuid))
            {
                return;
            }
            var newSessionGuid = Strings.NewGuid();
            MoveSharedSessionData(
                oldSessionGuid: oldSessionGuid,
                newSessionGuid: newSessionGuid);
            SessionGuid = newSessionGuid;
            SetSessionGuidCookie(sessionGuid: SessionGuid);
        }

        private void MoveSharedSessionData(string oldSessionGuid, string newSessionGuid)
        {
            if (Parameters.Session.UseKeyValueStore)
            {
                RenameSessionGuidOnKeyValueStore(
                    oldSessionGuid: oldSessionGuid,
                    newSessionGuid: newSessionGuid);
            }
            RenameSessionGuidOnRds(
                oldSessionGuid: oldSessionGuid,
                newSessionGuid: newSessionGuid);
        }

        private static void RenameSessionGuidOnKeyValueStore(string oldSessionGuid, string newSessionGuid)
        {
            var connection = Implem.Pleasanter.Libraries.Redis.CacheForRedisConnection.Connection;
            if (connection == null) return;
            var iDatabase = connection.GetDatabase();
            try
            {
                RenameRedisSessionKey(
                    iDatabase: iDatabase,
                    oldKey: oldSessionGuid,
                    newKey: newSessionGuid);
                RenameRedisSessionKey(
                    iDatabase: iDatabase,
                    oldKey: oldSessionGuid + "_readOnce",
                    newKey: newSessionGuid + "_readOnce");
            }
            catch
            {
            }
        }

        private static void RenameRedisSessionKey(
            StackExchange.Redis.IDatabase iDatabase,
            string oldKey,
            string newKey)
        {
            if (!iDatabase.KeyExists(oldKey))
            {
                return;
            }
            iDatabase.KeyRename(oldKey, newKey);
            iDatabase.KeyExpire(newKey, TimeSpan.FromMinutes(Parameters.Session.RetentionPeriod));
        }

        private void RenameSessionGuidOnRds(string oldSessionGuid, string newSessionGuid)
        {
            Repository.ExecuteNonQuery(
                context: this,
                statements: Rds.UpdateSessions(
                    where: Rds.SessionsWhere()
                        .SessionGuid(oldSessionGuid),
                    param: Rds.SessionsParam()
                        .SessionGuid(newSessionGuid),
                    addUpdatorParam: false));
        }

        private static readonly Lazy<HashSet<string>> ThemeChoices =
            new Lazy<HashSet<string>>(() => Def.ColumnTable.Users_Theme.ChoicesText
                .SplitReturn()
                .Select(o => o.Split_1st())
                .ToHashSet());

        public string Theme()
        {
            return InterpretableTheme(UserTheme)
                ?? InterpretableTheme(TenantTheme)
                ?? InterpretableTheme(Parameters.User.Theme)
                ?? "cerulean";
        }

        private static string InterpretableTheme(string theme)
        {
            return !theme.IsNullOrEmpty() && ThemeChoices.Value.Contains(theme)
                ? theme
                : null;
        }

        public decimal ThemeVersion()
        {
            switch (Theme())
            {
                case "skystar":
                    return 3.0M;
                case "cerulean":
                case "green-tea":
                case "mandarin":
                case "midnight":
                    return 2.0M;
                default:
                    return 1.0M;
            }
        }

        public decimal ThemeVersionForCss()
        {
            switch (Theme())
            {
                case "skystar":
                    return 3.0M;
                case "cerulean":
                case "green-tea":
                case "mandarin":
                case "midnight":
                    return 2.0M;
                default:
                    return 1.0M;
            }
        }

        public bool ThemeVersion1_0()
        {
            return ThemeVersion() == 1.0M;
        }

        public bool ThemeVersion2_0()
        {
            return ThemeVersion() == 2.0M;
        }

        public bool ThemeVersion3_0()
        {
            return ThemeVersion() == 3.0M;
        }

        public bool ThemeVersionOver2_0()
        {
            return ThemeVersion() >= 2.0M;
        }

        public bool ThemeVersionOver3_0()
        {
            return ThemeVersion() >= 3.0M;
        }

        public const string SkystarColorSchemeCookieName = "Pleasanter_SkystarColorScheme";

        public string SkystarColorScheme()
        {
            if (Theme() != "skystar")
            {
                return null;
            }
            var value = AspNetCoreHttpContext.Current?.Request?.Cookies?[SkystarColorSchemeCookieName];
            return value == "light" || value == "dark"
                ? value
                : null;
        }
    }
}
