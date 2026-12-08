using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Implem.DefinitionAccessor;
using Implem.Libraries.Utilities;
using Implem.Pleasanter.Libraries.DataSources;
using Implem.Pleasanter.Libraries.Models;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Responses;
using Implem.Pleasanter.Libraries.Server;
using Implem.Pleasanter.Models;
using IoFile = System.IO.File;

namespace Implem.Pleasanter.Libraries.BackgroundServices
{
    public class SitePackageExportJobHandler : IBackgroundJobHandler
    {
        public Task ExecuteAsync(
            Context context,
            BackgroundJobModel backgroundJobModel)
        {
            var jobParameters = backgroundJobModel.JobParameters
                .Deserialize<SitePackageExportJobParameters>();
            if (jobParameters == null)
            {
                throw new InvalidDataException(Displays.Get(
                    context: context,
                    id: "BackgroundJobInvalidParameters"));
            }
            var exportContext = CreateContext(
                backgroundJobModel: backgroundJobModel,
                jobParameters: jobParameters);
            var output = Export(
                context: exportContext,
                backgroundJobModel: backgroundJobModel);
            var outputDirectory = Path.Combine(
                Directories.BackgroundJobSitePackageExport(),
                backgroundJobModel.BackgroundJobId.ToString());
            Directory.CreateDirectory(outputDirectory);
            var filePath = Path.Combine(
                outputDirectory,
                output.FileName);
            var completed = false;
            try
            {
                IoFile.WriteAllText(
                    path: filePath,
                    contents: output.FileContents,
                    encoding: Encoding.UTF8);
                backgroundJobModel.ResultMessage = output.ResultMessage;
                backgroundJobModel.File = filePath;
                completed = true;
            }
            finally
            {
                if (completed == false)
                {
                    DeleteOutputFile(
                        context: exportContext,
                        path: filePath);
                }
            }
            return Task.CompletedTask;
        }

        private static Context CreateContext(
            BackgroundJobModel backgroundJobModel,
            SitePackageExportJobParameters jobParameters)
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
            return context;
        }

        private static SitePackageExportOutput Export(
            Context context,
            BackgroundJobModel backgroundJobModel)
        {
            var resultData = ExportCore(
                context: context,
                siteId: backgroundJobModel.SiteId);
            if (resultData.HasError())
            {
                throw new InvalidDataException(ErrorMessage(
                    context: context,
                    resultData: resultData,
                    jobType: backgroundJobModel.JobType));
            }
            return new SitePackageExportOutput
            {
                FileName = Path.GetFileName(resultData.ResponseFile.FileDownloadName),
                FileContents = resultData.ResponseFile.FileContents,
                ResultMessage = ResultMessage(
                    context: context,
                    jobType: backgroundJobModel.JobType,
                    resultData: resultData)
            };
        }

        private static SitePackageExportResultData ExportCore(
            Context context,
            long siteId)
        {
            var itemModel = new ItemModel(
                context: context,
                referenceId: siteId);
            itemModel.SetSite(
                context: context,
                initSiteSettings: true,
                setSiteIntegration: true);
            var siteModel = itemModel.Site;
            if (siteModel.AccessStatus != Databases.AccessStatuses.Selected)
            {
                throw new InvalidDataException(SiteNotFoundMessage(
                    context: context,
                    siteIds: new[] { siteId }));
            }
            switch (siteModel.ReferenceType)
            {
                case "Sites":
                case "Issues":
                case "Results":
                case "Wikis":
                case "Dashboards":
                    break;
                default:
                    throw new InvalidDataException(Displays.Get(
                        context: context,
                        id: "BackgroundJobInvalidParameters"));
            }
            var notFoundSiteIds = NotFoundSiteIds(
                context: context,
                siteIds: Libraries.SitePackages.Utilities.SelectedSites(context: context)
                    .Select(static o => o.SiteId));
            if (notFoundSiteIds.Any())
            {
                throw new InvalidDataException(SiteNotFoundMessage(
                    context: context,
                    siteIds: notFoundSiteIds));
            }
            return Libraries.SitePackages.Utilities.ExportSitePackageCore(
                context: context,
                ss: siteModel.SiteSettings);
        }

        private static List<long> NotFoundSiteIds(
            Context context,
            IEnumerable<long> siteIds)
        {
            var targetSiteIds = siteIds
                .Where(static o => o > 0)
                .Distinct()
                .ToList();
            if (targetSiteIds.Any() == false)
            {
                return new List<long>();
            }
            var existingSiteIds = Repository.ExecuteTable(
                context: context,
                statements: Rds.SelectSites(
                    column: Rds.SitesColumn().SiteId(),
                    where: Rds.SitesWhere()
                        .TenantId(context.TenantId)
                        .SiteId_In(targetSiteIds)))
                            .AsEnumerable()
                            .Select(static dataRow => dataRow.Long("SiteId"))
                            .ToList();
            return targetSiteIds
                .Except(existingSiteIds)
                .ToList();
        }

        private static string SiteNotFoundMessage(
            Context context,
            IEnumerable<long> siteIds)
        {
            return Displays.BackgroundJobSiteNotFound(
                context: context,
                data: string.Join(", ", siteIds));
        }

        private static string ResultMessage(
            Context context,
            string jobType,
            SitePackageExportResultData resultData)
        {
            var message = Displays.BackgroundJobResultSitePackageExportCompleted(
                context: context,
                data: new string[]
                {
                    BackgroundJobQueue.GetJobTypeLabel(
                        context: context,
                        jobType: jobType),
                    resultData.SitePackage.Sites.Count().ToString(),
                    resultData.IncludeDataSiteCount.ToString()
                });
            return resultData.DowngradedSiteCount > 0
                ? message + " " + Displays.BackgroundJobResultSitePackageExportDowngraded(
                    context: context,
                    data: resultData.DowngradedSiteCount.ToString())
                : message;
        }

        private static string ErrorMessage(
            Context context,
            SitePackageExportResultData resultData,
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

        private static void DeleteOutputFile(
            Context context,
            string path)
        {
            if (path.IsNullOrEmpty()
                || IoFile.Exists(path) == false)
            {
                return;
            }
            try
            {
                IoFile.Delete(path);
            }
            catch (IOException e)
            {
                new SysLogModel(
                    context: context,
                    e: e);
            }
            catch (UnauthorizedAccessException e)
            {
                new SysLogModel(
                    context: context,
                    e: e);
            }
        }

        private sealed class SitePackageExportOutput
        {
            public string FileName { get; set; }

            public string FileContents { get; set; }

            public string ResultMessage { get; set; }
        }
    }

    public class SitePackageExportJobParameters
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

        public static SitePackageExportJobParameters FromContext(Context context)
        {
            return new SitePackageExportJobParameters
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
