using Implem.Libraries.Utilities;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Responses;
using System.Collections.Generic;
using System.Linq;
namespace Implem.Pleasanter.Libraries.General
{
    public static class Error
    {
        public enum Types
        {
            None,
            AiConnectDeleteJobRetryExceeded,
            AiConnectIndexCheckIncomplete,
            AiConnectJobRetryExceeded,
            AiConnectOutputFilePathNotSet,
            AiConnectResyncAlreadyEnqueued,
            AlreadyAdded,
            AlreadyLinked,
            ApiKeyNotAllowedIpAddress,
            ApplicationError,
            ApprovalMessageInvited,
            ApprovalMessageInviting,
            Authentication,
            BackgroundJobBulkDeleteFailed,
            BackgroundJobDownloadingCanNotDelete,
            BackgroundJobExecutionFailed,
            BackgroundJobInputFilePathNotConfigured,
            BackgroundJobInvalidParameters,
            BackgroundJobNextJobRequestFailed,
            BackgroundJobNoHandler,
            BackgroundJobOutputFilePathNotConfigured,
            BackgroundJobRecoverOrphanPreparingFailed,
            BackgroundJobRecoverOrphanSitePackageFailed,
            BackgroundJobRecoverStuckFailed,
            BackgroundJobRunningTimedOutCanNotDelete,
            BackgroundJobsCancelFailed,
            BackgroundJobSiteNotFound,
            BadFormat,
            BadMailAddress,
            BadPasswordWhenImporting,
            BadRequest,
            CanNotChangeInheritance,
            CanNotDelete,
            CannotDeletePermissionInherited,
            CanNotDisabled,
            CanNotGridSort,
            CanNotInherit,
            CanNotLink,
            CannotMoveMultipleSitesData,
            CanNotPerformed,
            CantSetAtTopOfSite,
            CaptchaVerificationFailed,
            CircularGroupChild,
            CsvFormatInvalidColumnCount,
            CsvFormatInvalidFirstColumn,
            CsvFormatInvalidSecondColumn,
            CustomAppsLimit,
            CustomError,
            DefinitionNotFound,
            DeleteConflicts,
            Duplicated,
            EmptyUserName,
            Expired,
            ExportNotSetEmail,
            ExportNotSetSupportFrom,
            ExtendedColumnsNotAllowed,
            ExternalMailAddress,
            FailedBulkUpsert,
            FailedReadFile,
            FailedSyncAiProviders,
            FailedWriteFile,
            FileNotFound,
            FormulaExecutionFailed,
            GridDataTimeout,
            GridDataUnexpectedError,
            GroupDepthMax,
            HasNotChangeColumnPermission,
            HasNotPermission,
            ImportColumnNotFound,
            ImportInvalidUserIdAndLoginId,
            ImportLock,
            ImportMax,
            InCircleInvalidToken,
            IncorrectCurrentPassword,
            IncorrectFileFormat,
            IncorrectServerScript,
            IncorrectSiteDeleting,
            IncorrectUser,
            InputMailAddress,
            InternalServerError,
            InvalidAiProviderSetting,
            InvalidApiAllowIpAddressRange,
            InvalidCsvData,
            InvalidDateHhMmFormat,
            InvalidFormula,
            InvalidIpAddress,
            InvalidJsonData,
            InvalidMemberKey,
            InvalidMemberType,
            InvalidPath,
            InvalidRequest,
            InvalidSsoCode,
            InvalidUpsertKey,
            InvalidValidateRequiredCsvData,
            ItemsLimit,
            JoeAccountCheck,
            JsonParseError,
            LockedRecord,
            LockedTable,
            LoginExpired,
            LoginIdAlreadyUse,
            MailAddressHasNotSet,
            NewVersionMustBeNewer,
            NoLinks,
            NotContainKeyColumn,
            NotFound,
            NotIncludedRequiredColumn,
            NotLockedRecord,
            NotMatchRegex,
            Overlap,
            OverlapCsvImport,
            OverLimitApi,
            OverLimitForm,
            OverLimitQuantity,
            OverLimitSize,
            OverLocalFolderLimitSize,
            OverLocalFolderTotalLimitSize,
            OverTenantQuota,
            OverTenantStorageSize,
            OverTotalLimitSize,
            ParameterSyntaxError,
            PasskeyNotAvailable,
            PasskeyOperationAborted,
            PasskeyOperationTimeout,
            PasskeyOperationTimeoutOrAbort,
            PasskeyResponseInvalid,
            PasskeyServerUnavailable,
            PasswordHasBeenUsed,
            PasswordNotChanged,
            PasswordPolicyViolation,
            PermissionNotSelfChange,
            PleaseInputData,
            PleaseUncheck,
            ProcessNotFound,
            RateLimitExceeded,
            RejectNullImport,
            ReminderErrorContent,
            ReminderErrorTitle,
            RequireMailAddresses,
            RequireManagePermission,
            RequireSecondAuthenticationByMail,
            RequireTo,
            Restricted,
            SamlLoginFailed,
            SecondaryAuthentication,
            SelectFile,
            SelectOne,
            SelectTargets,
            ServerConnectionError,
            ServerScriptErrorDetail,
            ServerScriptErrorPosition,
            ServerScriptExecutionFailed,
            ServiceUnavailable,
            SitesLimit,
            SuspendRequired,
            TooLargeFile,
            TooLongText,
            TooManyCases,
            TooManyColumnCases,
            TooManyRowCases,
            Unauthorized,
            UpdateConflicts,
            UserDisabled,
            UserLockout,
            UserNotSelfDelete,
            UsersLimit,
            ValidationError
        }

        public static bool Has(this Types type)
        {
            return type != Types.None;
        }

        public static Message Message(this Types type, Context context, params string[] data)
        {
            switch (type)
            {
                case Types.AiConnectDeleteJobRetryExceeded:
                    return Messages.AiConnectDeleteJobRetryExceeded(
                        context: context,
                        data: data);
                case Types.AiConnectIndexCheckIncomplete:
                    return Messages.AiConnectIndexCheckIncomplete(
                        context: context,
                        data: data);
                case Types.AiConnectJobRetryExceeded:
                    return Messages.AiConnectJobRetryExceeded(
                        context: context,
                        data: data);
                case Types.AiConnectOutputFilePathNotSet:
                    return Messages.AiConnectOutputFilePathNotSet(
                        context: context,
                        data: data);
                case Types.AiConnectResyncAlreadyEnqueued:
                    return Messages.AiConnectResyncAlreadyEnqueued(
                        context: context,
                        data: data);
                case Types.AlreadyAdded:
                    return Messages.AlreadyAdded(
                        context: context,
                        data: data);
                case Types.AlreadyLinked:
                    return Messages.AlreadyLinked(
                        context: context,
                        data: data);
                case Types.ApiKeyNotAllowedIpAddress:
                    return Messages.ApiKeyNotAllowedIpAddress(
                        context: context,
                        data: data);
                case Types.ApplicationError:
                    return Messages.ApplicationError(
                        context: context,
                        data: data);
                case Types.ApprovalMessageInvited:
                    return Messages.ApprovalMessageInvited(
                        context: context,
                        data: data);
                case Types.ApprovalMessageInviting:
                    return Messages.ApprovalMessageInviting(
                        context: context,
                        data: data);
                case Types.Authentication:
                    return Messages.Authentication(
                        context: context,
                        data: data);
                case Types.BackgroundJobBulkDeleteFailed:
                    return Messages.BackgroundJobBulkDeleteFailed(
                        context: context,
                        data: data);
                case Types.BackgroundJobDownloadingCanNotDelete:
                    return Messages.BackgroundJobDownloadingCanNotDelete(
                        context: context,
                        data: data);
                case Types.BackgroundJobExecutionFailed:
                    return Messages.BackgroundJobExecutionFailed(
                        context: context,
                        data: data);
                case Types.BackgroundJobInputFilePathNotConfigured:
                    return Messages.BackgroundJobInputFilePathNotConfigured(
                        context: context,
                        data: data);
                case Types.BackgroundJobInvalidParameters:
                    return Messages.BackgroundJobInvalidParameters(
                        context: context,
                        data: data);
                case Types.BackgroundJobNextJobRequestFailed:
                    return Messages.BackgroundJobNextJobRequestFailed(
                        context: context,
                        data: data);
                case Types.BackgroundJobNoHandler:
                    return Messages.BackgroundJobNoHandler(
                        context: context,
                        data: data);
                case Types.BackgroundJobOutputFilePathNotConfigured:
                    return Messages.BackgroundJobOutputFilePathNotConfigured(
                        context: context,
                        data: data);
                case Types.BackgroundJobRecoverOrphanPreparingFailed:
                    return Messages.BackgroundJobRecoverOrphanPreparingFailed(
                        context: context,
                        data: data);
                case Types.BackgroundJobRecoverOrphanSitePackageFailed:
                    return Messages.BackgroundJobRecoverOrphanSitePackageFailed(
                        context: context,
                        data: data);
                case Types.BackgroundJobRecoverStuckFailed:
                    return Messages.BackgroundJobRecoverStuckFailed(
                        context: context,
                        data: data);
                case Types.BackgroundJobRunningTimedOutCanNotDelete:
                    return Messages.BackgroundJobRunningTimedOutCanNotDelete(
                        context: context,
                        data: data);
                case Types.BackgroundJobsCancelFailed:
                    return Messages.BackgroundJobsCancelFailed(
                        context: context,
                        data: data);
                case Types.BackgroundJobSiteNotFound:
                    return Messages.BackgroundJobSiteNotFound(
                        context: context,
                        data: data);
                case Types.BadFormat:
                    return Messages.BadFormat(
                        context: context,
                        data: data);
                case Types.BadMailAddress:
                    return Messages.BadMailAddress(
                        context: context,
                        data: data);
                case Types.BadPasswordWhenImporting:
                    return Messages.BadPasswordWhenImporting(
                        context: context,
                        data: data);
                case Types.BadRequest:
                    return Messages.BadRequest(
                        context: context,
                        data: data);
                case Types.CanNotChangeInheritance:
                    return Messages.CanNotChangeInheritance(
                        context: context,
                        data: data);
                case Types.CanNotDelete:
                    return Messages.CanNotDelete(
                        context: context,
                        data: data);
                case Types.CannotDeletePermissionInherited:
                    return Messages.CannotDeletePermissionInherited(
                        context: context,
                        data: data);
                case Types.CanNotDisabled:
                    return Messages.CanNotDisabled(
                        context: context,
                        data: data);
                case Types.CanNotGridSort:
                    return Messages.CanNotGridSort(
                        context: context,
                        data: data);
                case Types.CanNotInherit:
                    return Messages.CanNotInherit(
                        context: context,
                        data: data);
                case Types.CanNotLink:
                    return Messages.CanNotLink(
                        context: context,
                        data: data);
                case Types.CannotMoveMultipleSitesData:
                    return Messages.CannotMoveMultipleSitesData(
                        context: context,
                        data: data);
                case Types.CanNotPerformed:
                    return Messages.CanNotPerformed(
                        context: context,
                        data: data);
                case Types.CantSetAtTopOfSite:
                    return Messages.CantSetAtTopOfSite(
                        context: context,
                        data: data);
                case Types.CaptchaVerificationFailed:
                    return Messages.CaptchaVerificationFailed(
                        context: context,
                        data: data);
                case Types.CircularGroupChild:
                    return Messages.CircularGroupChild(
                        context: context,
                        data: data);
                case Types.CsvFormatInvalidColumnCount:
                    return Messages.CsvFormatInvalidColumnCount(
                        context: context,
                        data: data);
                case Types.CsvFormatInvalidFirstColumn:
                    return Messages.CsvFormatInvalidFirstColumn(
                        context: context,
                        data: data);
                case Types.CsvFormatInvalidSecondColumn:
                    return Messages.CsvFormatInvalidSecondColumn(
                        context: context,
                        data: data);
                case Types.CustomAppsLimit:
                    return Messages.CustomAppsLimit(
                        context: context,
                        data: data);
                case Types.CustomError:
                    return Messages.CustomError(
                        context: context,
                        data: data);
                case Types.DefinitionNotFound:
                    return Messages.DefinitionNotFound(
                        context: context,
                        data: data);
                case Types.DeleteConflicts:
                    return Messages.DeleteConflicts(
                        context: context,
                        data: data);
                case Types.Duplicated:
                    return Messages.Duplicated(
                        context: context,
                        data: data);
                case Types.EmptyUserName:
                    return Messages.EmptyUserName(
                        context: context,
                        data: data);
                case Types.Expired:
                    return Messages.Expired(
                        context: context,
                        data: data);
                case Types.ExportNotSetEmail:
                    return Messages.ExportNotSetEmail(
                        context: context,
                        data: data);
                case Types.ExportNotSetSupportFrom:
                    return Messages.ExportNotSetSupportFrom(
                        context: context,
                        data: data);
                case Types.ExtendedColumnsNotAllowed:
                    return Messages.ExtendedColumnsNotAllowed(
                        context: context,
                        data: data);
                case Types.ExternalMailAddress:
                    return Messages.ExternalMailAddress(
                        context: context,
                        data: data);
                case Types.FailedBulkUpsert:
                    return Messages.FailedBulkUpsert(
                        context: context,
                        data: data);
                case Types.FailedReadFile:
                    return Messages.FailedReadFile(
                        context: context,
                        data: data);
                case Types.FailedSyncAiProviders:
                    return Messages.FailedSyncAiProviders(
                        context: context,
                        data: data);
                case Types.FailedWriteFile:
                    return Messages.FailedWriteFile(
                        context: context,
                        data: data);
                case Types.FileNotFound:
                    return Messages.FileNotFound(
                        context: context,
                        data: data);
                case Types.FormulaExecutionFailed:
                    return Messages.FormulaExecutionFailed(
                        context: context,
                        data: data);
                case Types.GridDataTimeout:
                    return Messages.GridDataTimeout(
                        context: context,
                        data: data);
                case Types.GridDataUnexpectedError:
                    return Messages.GridDataUnexpectedError(
                        context: context,
                        data: data);
                case Types.GroupDepthMax:
                    return Messages.GroupDepthMax(
                        context: context,
                        data: data);
                case Types.HasNotChangeColumnPermission:
                    return Messages.HasNotChangeColumnPermission(
                        context: context,
                        data: data);
                case Types.HasNotPermission:
                    return Messages.HasNotPermission(
                        context: context,
                        data: data);
                case Types.ImportColumnNotFound:
                    return Messages.ImportColumnNotFound(
                        context: context,
                        data: data);
                case Types.ImportInvalidUserIdAndLoginId:
                    return Messages.ImportInvalidUserIdAndLoginId(
                        context: context,
                        data: data);
                case Types.ImportLock:
                    return Messages.ImportLock(
                        context: context,
                        data: data);
                case Types.ImportMax:
                    return Messages.ImportMax(
                        context: context,
                        data: data);
                case Types.InCircleInvalidToken:
                    return Messages.InCircleInvalidToken(
                        context: context,
                        data: data);
                case Types.IncorrectCurrentPassword:
                    return Messages.IncorrectCurrentPassword(
                        context: context,
                        data: data);
                case Types.IncorrectFileFormat:
                    return Messages.IncorrectFileFormat(
                        context: context,
                        data: data);
                case Types.IncorrectServerScript:
                    return Messages.IncorrectServerScript(
                        context: context,
                        data: data);
                case Types.IncorrectSiteDeleting:
                    return Messages.IncorrectSiteDeleting(
                        context: context,
                        data: data);
                case Types.IncorrectUser:
                    return Messages.IncorrectUser(
                        context: context,
                        data: data);
                case Types.InputMailAddress:
                    return Messages.InputMailAddress(
                        context: context,
                        data: data);
                case Types.InternalServerError:
                    return Messages.InternalServerError(
                        context: context,
                        data: data);
                case Types.InvalidAiProviderSetting:
                    return Messages.InvalidAiProviderSetting(
                        context: context,
                        data: data);
                case Types.InvalidApiAllowIpAddressRange:
                    return Messages.InvalidApiAllowIpAddressRange(
                        context: context,
                        data: data);
                case Types.InvalidCsvData:
                    return Messages.InvalidCsvData(
                        context: context,
                        data: data);
                case Types.InvalidDateHhMmFormat:
                    return Messages.InvalidDateHhMmFormat(
                        context: context,
                        data: data);
                case Types.InvalidFormula:
                    return Messages.InvalidFormula(
                        context: context,
                        data: data);
                case Types.InvalidIpAddress:
                    return Messages.InvalidIpAddress(
                        context: context,
                        data: data);
                case Types.InvalidJsonData:
                    return Messages.InvalidJsonData(
                        context: context,
                        data: data);
                case Types.InvalidMemberKey:
                    return Messages.InvalidMemberKey(
                        context: context,
                        data: data);
                case Types.InvalidMemberType:
                    return Messages.InvalidMemberType(
                        context: context,
                        data: data);
                case Types.InvalidPath:
                    return Messages.InvalidPath(
                        context: context,
                        data: data);
                case Types.InvalidRequest:
                    return Messages.InvalidRequest(
                        context: context,
                        data: data);
                case Types.InvalidSsoCode:
                    return Messages.InvalidSsoCode(
                        context: context,
                        data: data);
                case Types.InvalidUpsertKey:
                    return Messages.InvalidUpsertKey(
                        context: context,
                        data: data);
                case Types.InvalidValidateRequiredCsvData:
                    return Messages.InvalidValidateRequiredCsvData(
                        context: context,
                        data: data);
                case Types.ItemsLimit:
                    return Messages.ItemsLimit(
                        context: context,
                        data: data);
                case Types.JoeAccountCheck:
                    return Messages.JoeAccountCheck(
                        context: context,
                        data: data);
                case Types.JsonParseError:
                    return Messages.JsonParseError(
                        context: context,
                        data: data);
                case Types.LockedRecord:
                    return Messages.LockedRecord(
                        context: context,
                        data: data);
                case Types.LockedTable:
                    return Messages.LockedTable(
                        context: context,
                        data: data);
                case Types.LoginExpired:
                    return Messages.LoginExpired(
                        context: context,
                        data: data);
                case Types.LoginIdAlreadyUse:
                    return Messages.LoginIdAlreadyUse(
                        context: context,
                        data: data);
                case Types.MailAddressHasNotSet:
                    return Messages.MailAddressHasNotSet(
                        context: context,
                        data: data);
                case Types.NewVersionMustBeNewer:
                    return Messages.NewVersionMustBeNewer(
                        context: context,
                        data: data);
                case Types.NoLinks:
                    return Messages.NoLinks(
                        context: context,
                        data: data);
                case Types.NotContainKeyColumn:
                    return Messages.NotContainKeyColumn(
                        context: context,
                        data: data);
                case Types.NotFound:
                    return Messages.NotFound(
                        context: context,
                        data: data);
                case Types.NotIncludedRequiredColumn:
                    return Messages.NotIncludedRequiredColumn(
                        context: context,
                        data: data);
                case Types.NotLockedRecord:
                    return Messages.NotLockedRecord(
                        context: context,
                        data: data);
                case Types.NotMatchRegex:
                    return Messages.NotMatchRegex(
                        context: context,
                        data: data);
                case Types.Overlap:
                    return Messages.Overlap(
                        context: context,
                        data: data);
                case Types.OverlapCsvImport:
                    return Messages.OverlapCsvImport(
                        context: context,
                        data: data);
                case Types.OverLimitApi:
                    return Messages.OverLimitApi(
                        context: context,
                        data: data);
                case Types.OverLimitForm:
                    return Messages.OverLimitForm(
                        context: context,
                        data: data);
                case Types.OverLimitQuantity:
                    return Messages.OverLimitQuantity(
                        context: context,
                        data: data);
                case Types.OverLimitSize:
                    return Messages.OverLimitSize(
                        context: context,
                        data: data);
                case Types.OverLocalFolderLimitSize:
                    return Messages.OverLocalFolderLimitSize(
                        context: context,
                        data: data);
                case Types.OverLocalFolderTotalLimitSize:
                    return Messages.OverLocalFolderTotalLimitSize(
                        context: context,
                        data: data);
                case Types.OverTenantQuota:
                    return Messages.OverTenantQuota(
                        context: context,
                        data: data);
                case Types.OverTenantStorageSize:
                    return Messages.OverTenantStorageSize(
                        context: context,
                        data: data);
                case Types.OverTotalLimitSize:
                    return Messages.OverTotalLimitSize(
                        context: context,
                        data: data);
                case Types.ParameterSyntaxError:
                    return Messages.ParameterSyntaxError(
                        context: context,
                        data: data);
                case Types.PasskeyNotAvailable:
                    return Messages.PasskeyNotAvailable(
                        context: context,
                        data: data);
                case Types.PasskeyOperationAborted:
                    return Messages.PasskeyOperationAborted(
                        context: context,
                        data: data);
                case Types.PasskeyOperationTimeout:
                    return Messages.PasskeyOperationTimeout(
                        context: context,
                        data: data);
                case Types.PasskeyOperationTimeoutOrAbort:
                    return Messages.PasskeyOperationTimeoutOrAbort(
                        context: context,
                        data: data);
                case Types.PasskeyResponseInvalid:
                    return Messages.PasskeyResponseInvalid(
                        context: context,
                        data: data);
                case Types.PasskeyServerUnavailable:
                    return Messages.PasskeyServerUnavailable(
                        context: context,
                        data: data);
                case Types.PasswordHasBeenUsed:
                    return Messages.PasswordHasBeenUsed(
                        context: context,
                        data: data);
                case Types.PasswordNotChanged:
                    return Messages.PasswordNotChanged(
                        context: context,
                        data: data);
                case Types.PasswordPolicyViolation:
                    return Messages.PasswordPolicyViolation(
                        context: context,
                        data: data);
                case Types.PermissionNotSelfChange:
                    return Messages.PermissionNotSelfChange(
                        context: context,
                        data: data);
                case Types.PleaseInputData:
                    return Messages.PleaseInputData(
                        context: context,
                        data: data);
                case Types.PleaseUncheck:
                    return Messages.PleaseUncheck(
                        context: context,
                        data: data);
                case Types.ProcessNotFound:
                    return Messages.ProcessNotFound(
                        context: context,
                        data: data);
                case Types.RateLimitExceeded:
                    return Messages.RateLimitExceeded(
                        context: context,
                        data: data);
                case Types.RejectNullImport:
                    return Messages.RejectNullImport(
                        context: context,
                        data: data);
                case Types.ReminderErrorContent:
                    return Messages.ReminderErrorContent(
                        context: context,
                        data: data);
                case Types.ReminderErrorTitle:
                    return Messages.ReminderErrorTitle(
                        context: context,
                        data: data);
                case Types.RequireMailAddresses:
                    return Messages.RequireMailAddresses(
                        context: context,
                        data: data);
                case Types.RequireManagePermission:
                    return Messages.RequireManagePermission(
                        context: context,
                        data: data);
                case Types.RequireSecondAuthenticationByMail:
                    return Messages.RequireSecondAuthenticationByMail(
                        context: context,
                        data: data);
                case Types.RequireTo:
                    return Messages.RequireTo(
                        context: context,
                        data: data);
                case Types.Restricted:
                    return Messages.Restricted(
                        context: context,
                        data: data);
                case Types.SamlLoginFailed:
                    return Messages.SamlLoginFailed(
                        context: context,
                        data: data);
                case Types.SecondaryAuthentication:
                    return Messages.SecondaryAuthentication(
                        context: context,
                        data: data);
                case Types.SelectFile:
                    return Messages.SelectFile(
                        context: context,
                        data: data);
                case Types.SelectOne:
                    return Messages.SelectOne(
                        context: context,
                        data: data);
                case Types.SelectTargets:
                    return Messages.SelectTargets(
                        context: context,
                        data: data);
                case Types.ServerConnectionError:
                    return Messages.ServerConnectionError(
                        context: context,
                        data: data);
                case Types.ServerScriptErrorDetail:
                    return Messages.ServerScriptErrorDetail(
                        context: context,
                        data: data);
                case Types.ServerScriptErrorPosition:
                    return Messages.ServerScriptErrorPosition(
                        context: context,
                        data: data);
                case Types.ServerScriptExecutionFailed:
                    return Messages.ServerScriptExecutionFailed(
                        context: context,
                        data: data);
                case Types.ServiceUnavailable:
                    return Messages.ServiceUnavailable(
                        context: context,
                        data: data);
                case Types.SitesLimit:
                    return Messages.SitesLimit(
                        context: context,
                        data: data);
                case Types.SuspendRequired:
                    return Messages.SuspendRequired(
                        context: context,
                        data: data);
                case Types.TooLargeFile:
                    return Messages.TooLargeFile(
                        context: context,
                        data: data);
                case Types.TooLongText:
                    return Messages.TooLongText(
                        context: context,
                        data: data);
                case Types.TooManyCases:
                    return Messages.TooManyCases(
                        context: context,
                        data: data);
                case Types.TooManyColumnCases:
                    return Messages.TooManyColumnCases(
                        context: context,
                        data: data);
                case Types.TooManyRowCases:
                    return Messages.TooManyRowCases(
                        context: context,
                        data: data);
                case Types.Unauthorized:
                    return Messages.Unauthorized(
                        context: context,
                        data: data);
                case Types.UpdateConflicts:
                    return Messages.UpdateConflicts(
                        context: context,
                        data: data);
                case Types.UserDisabled:
                    return Messages.UserDisabled(
                        context: context,
                        data: data);
                case Types.UserLockout:
                    return Messages.UserLockout(
                        context: context,
                        data: data);
                case Types.UserNotSelfDelete:
                    return Messages.UserNotSelfDelete(
                        context: context,
                        data: data);
                case Types.UsersLimit:
                    return Messages.UsersLimit(
                        context: context,
                        data: data);
                case Types.ValidationError:
                    return Messages.ValidationError(
                        context: context,
                        data: data);
                default: return null;
            }
        }

        public static string MessageJson(this Types type, Context context, params string[] data)
        {
            return new ResponseCollection(context: context).Message(type.Message(
                context: context,
                data: data)).ToJson();
        }

        public static string SdMessageJson(this Types type, Context context, params string[] data)
        {
            var response = type.Message(
                context: context,
                data: data);
            var value = new Dictionary<string, string>
                   {
                       { "Id", response.Id.ToString() },
                       { "Text", response.Text }
                   };
            return new SdResponse(
                method: value["Id"],
                value: value["Text"]).ToJson();
        }
    }
}
