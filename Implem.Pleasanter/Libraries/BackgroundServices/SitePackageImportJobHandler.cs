using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Implem.DefinitionAccessor;
using Implem.Libraries.Utilities;
using Implem.Pleasanter.Libraries.DataSources;
using Implem.Pleasanter.Libraries.General;
using Implem.Pleasanter.Libraries.Models;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Responses;
using Implem.Pleasanter.Libraries.Server;
using Implem.Pleasanter.Models;
using IoFile = System.IO.File;

namespace Implem.Pleasanter.Libraries.BackgroundServices
{
    public class SitePackageImportJobHandler : IBackgroundJobHandler
    {
        public Task ExecuteAsync(
            Context context,
            BackgroundJobModel backgroundJobModel)
        {
            try
            {
                var jobParameters = backgroundJobModel.JobParameters
                    .Deserialize<SitePackageImportJobParameters>();
                if (jobParameters == null)
                {
                    throw new InvalidDataException(Displays.Get(
                        context: context,
                        id: "BackgroundJobInvalidParameters"));
                }
                var importContext = CreateContext(
                    backgroundJobModel: backgroundJobModel,
                    jobParameters: jobParameters);
                var resultData = ImportCore(
                    context: importContext,
                    backgroundJobModel: backgroundJobModel);
                if (resultData.HasError())
                {
                    throw new InvalidDataException(ErrorMessage(
                        context: importContext,
                        resultData: resultData,
                        jobType: backgroundJobModel.JobType));
                }
                backgroundJobModel.ResultMessage = Displays.BackgroundJobResultSitePackageImportCompleted(
                    context: importContext,
                    data: new string[]
                    {
                        BackgroundJobQueue.GetJobTypeLabel(
                            context: importContext,
                            jobType: backgroundJobModel.JobType),
                        resultData.SiteCount.ToString(),
                        resultData.DataCount.ToString()
                    });
                return Task.CompletedTask;
            }
            finally
            {
                DeleteInputFile(
                    context: context,
                    backgroundJobModel: backgroundJobModel);
            }
        }

        private static Context CreateContext(
            BackgroundJobModel backgroundJobModel,
            SitePackageImportJobParameters jobParameters)
        {
            var lookupContext = new Context(
                tenantId: backgroundJobModel.TenantId,
                request: false);
            var user = SiteInfo.User(
                context: lookupContext,
                userId: backgroundJobModel.UserId);
            var context = new Context(
                tenantId: backgroundJobModel.TenantId,
                deptId: user.DeptId,
                userId: backgroundJobModel.UserId,
                language: jobParameters.Language,
                request: false,
                setAuthenticated: true)
            {
                TimeZoneInfo = BackgroundJobQueue.ResolveTimeZoneInfo(
                    timeZoneId: jobParameters.TimeZoneId,
                    fallback: Environments.TimeZoneInfoDefault),
                ContentType = jobParameters.ContentType,
                Forms = new Forms(),
                SessionData = jobParameters.SessionData ?? new Dictionary<string, string>(),
                UserSessionData = jobParameters.UserSessionData
                    ?? new Dictionary<string, string>(),
                AbsoluteUri = Parameters.Service.AbsoluteUri ?? jobParameters.AbsoluteUri,
                AbsolutePath = jobParameters.AbsolutePath,
                ApplicationPath = jobParameters.ApplicationPath,
                SiteId = backgroundJobModel.SiteId,
                Controller = jobParameters.Controller,
                Action = jobParameters.Action,
                Page = jobParameters.Page.IsNullOrEmpty()
                    ? $"items/{backgroundJobModel.SiteId}"
                    : jobParameters.Page,
                Id = backgroundJobModel.SiteId,
                LoginId = user.LoginId,
                IsBackgroundJob = true,
                BackgroundServerScript = true
            };
            foreach (var item in jobParameters.Forms ?? new Dictionary<string, string>())
            {
                context.Forms[item.Key] = item.Value;
            }
            context.ExtendedFields = ExtensionUtilities.ExtensionWhere<ParameterAccessor.Parts.ExtendedField>(
                extensions: Parameters.ExtendedFields,
                name: null,
                deptId: 0,
                groups: null,
                userId: 0,
                siteId: context.SiteId,
                id: context.Id,
                controller: context.Controller,
                action: context.Action)
                    .ToList();
            context.SetTenantProperties(force: true);
            context.UserSettings = new UserModel().Get(
                context: context,
                ss: null,
                where: Rds.UsersWhere()
                    .TenantId(backgroundJobModel.TenantId)
                    .UserId(backgroundJobModel.UserId))
                        .UserSettings;
            return context;
        }

        private static SitePackageImportResultData ImportCore(
            Context context,
            BackgroundJobModel backgroundJobModel)
        {
            var siteId = backgroundJobModel.SiteId;
            var itemModel = new ItemModel(
                context: context,
                referenceId: siteId);
            itemModel.SetSite(
                context: context,
                initSiteSettings: true,
                setSiteIntegration: true);
            var siteModel = itemModel.Site;
            if (siteId > 0
                && siteModel.AccessStatus != Databases.AccessStatuses.Selected)
            {
                throw new InvalidDataException(Displays.BackgroundJobSiteNotFound(
                    context: context,
                    data: siteId.ToString()));
            }
            if (siteModel.ReferenceType != "Sites")
            {
                throw new InvalidDataException(Displays.Get(
                    context: context,
                    id: "BackgroundJobInvalidParameters"));
            }
            var ss = siteModel.SiteSettings;
            var options = Libraries.SitePackages.SitePackageImportOptions.Get(context: context);
            var invalid = Libraries.SitePackages.Utilities.ValidateImportAcceptance(
                context: context,
                ss: ss,
                includeData: options.IncludeData);
            if (invalid.Type != Error.Types.None)
            {
                return new SitePackageImportResultData
                {
                    ErrorData = invalid
                };
            }
            if (IoFile.Exists(backgroundJobModel.File) == false)
            {
                throw new InvalidDataException(Displays.Get(
                    context: context,
                    id: "BackgroundJobInvalidParameters"));
            }
            var sitePackage = Libraries.SitePackages.Utilities.GetSitePackageFromBytes(
                buffer: IoFile.ReadAllBytes(backgroundJobModel.File));
            if (sitePackage == null
                || Libraries.SitePackages.Utilities.HasImportableStructure(
                    sitePackage: sitePackage,
                    includeData: options.IncludeData) == false)
            {
                return new SitePackageImportResultData
                {
                    ErrorData = new ErrorData(type: Error.Types.FailedReadFile)
                };
            }
            return Libraries.SitePackages.Utilities.ImportSitePackageCore(
                context: context,
                ss: ss,
                sitePackage: sitePackage,
                includeData: options.IncludeData,
                includeSitePermission: options.IncludeSitePermission,
                includeRecordPermission: options.IncludeRecordPermission,
                includeColumnPermission: options.IncludeColumnPermission,
                includeNotifications: options.IncludeNotifications,
                includeReminders: options.IncludeReminders);
        }

        private static string ErrorMessage(
            Context context,
            SitePackageImportResultData resultData,
            string jobType)
        {
            return resultData.ErrorData?.Message(context: context)?.Text
                ?? Displays.Get(
                    context: context,
                    id: "BackgroundJobExecutionFailed",
                    data: BackgroundJobQueue.GetJobTypeLabel(
                        context: context,
                        jobType: jobType));
        }

        private static void DeleteInputFile(
            Context context,
            BackgroundJobModel backgroundJobModel)
        {
            var path = backgroundJobModel.File;
            if (path.IsNullOrEmpty()
                || IoFile.Exists(path) == false)
            {
                return;
            }
            try
            {
                IoFile.Delete(path);
            }
            catch (Exception e)
            {
                new SysLogModel(
                    context: context,
                    e: e);
            }
        }
    }

    public class SitePackageImportJobParameters
    {
        public string ContentType { get; set; }
        public string Language { get; set; }
        public string TimeZoneId { get; set; }
        public Dictionary<string, string> Forms { get; set; }
        public Dictionary<string, string> SessionData { get; set; }
        public Dictionary<string, string> UserSessionData { get; set; }
        public string ApplicationPath { get; set; }
        public string AbsoluteUri { get; set; }
        public string AbsolutePath { get; set; }
        public string Controller { get; set; }
        public string Action { get; set; }
        public string Page { get; set; }

        public static SitePackageImportJobParameters FromContext(Context context)
        {
            return new SitePackageImportJobParameters
            {
                ContentType = context.ContentType,
                Language = context.Language,
                TimeZoneId = context.TimeZoneInfo?.Id,
                Forms = new Dictionary<string, string>(context.Forms),
                SessionData = new Dictionary<string, string>(context.SessionData),
                UserSessionData = new Dictionary<string, string>(context.UserSessionData),
                ApplicationPath = context.ApplicationPath,
                AbsoluteUri = context.AbsoluteUri,
                AbsolutePath = context.AbsolutePath,
                Controller = context.Controller,
                Action = context.Action,
                Page = context.Page
            };
        }
    }
}
