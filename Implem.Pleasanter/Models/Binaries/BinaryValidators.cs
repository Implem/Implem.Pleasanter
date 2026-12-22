using Implem.DefinitionAccessor;
using Implem.Libraries.Utilities;
using Implem.Pleasanter.Libraries.DataTypes;
using Implem.Pleasanter.Libraries.General;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Security;
using Implem.Pleasanter.Libraries.Settings;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
namespace Implem.Pleasanter.Models
{
    public static class BinaryValidators
    {
        public static ErrorData OnGetting(Context context, SiteSettings ss)
        {
            if (!context.HasPermission(ss: ss))
            {
                return new ErrorData(type: Error.Types.HasNotPermission);
            }
            return new ErrorData(type: Error.Types.None);
        }

        public static ErrorData OnUpdating(Context context, SiteSettings ss)
        {
            if (!context.CanManageSite(ss: ss))
            {
                return new ErrorData(type: Error.Types.HasNotPermission);
            }
            return new ErrorData(
                context: context,
                type: Error.Types.None,
                sysLogsStatus: 200,
                sysLogsDescription: Debugs.GetSysLogsDescription());
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static Error.Types OnUploadingSiteImage(
            Context context, SiteSettings ss, byte[] bin)
        {
            if (!context.CanManageSite(ss: ss))
            {
                return Error.Types.HasNotPermission;
            }
            if (bin == null)
            {
                return Error.Types.SelectFile;
            }
            if (!CanDecodeImage(bin: bin))
            {
                return Error.Types.IncorrectFileFormat;
            }
            return Error.Types.None;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static Error.Types OnUploadingTenantImage(
            Context context, SiteSettings ss, byte[] bin)
        {
            if (!Permissions.CanManageTenant(context)
                && context.UserSettings?.EnableManageTenant != true)
            {
                return Error.Types.HasNotPermission;
            }
            if (bin == null)
            {
                return Error.Types.SelectFile;
            }
            if (!CanDecodeImage(bin: bin))
            {
                return Error.Types.IncorrectFileFormat;
            }
            return Error.Types.None;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static bool CanDecodeImage(byte[] bin)
        {
            try
            {
                using var codec = Libraries.Images.ImageData.CreateCodec(bin);
                if (codec == null)
                {
                    return false;
                }
                using var bitmap = SkiaSharp.SKBitmap.Decode(codec);
                return bitmap != null;
            }
            catch (System.Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static Error.Types OnDeletingSiteImage(Context context, SiteSettings ss)
        {
            if (!context.CanManageSite(ss: ss))
            {
                return Error.Types.HasNotPermission;
            }
            return Error.Types.None;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static Error.Types OnDeletingTenantImage(Context context, SiteSettings ss)
        {
            if (!Permissions.CanManageTenant(context)
                && context.UserSettings?.EnableManageTenant != true)
            {
                return Error.Types.HasNotPermission;
            }
            return Error.Types.None;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static Error.Types OnUploadingImage(
            Context context,
            SiteSettings ss = null,
            string columnName = null,
            byte[] bin = null,
            string contentType = null)
        {
            if (!context.ContractSettings.Attachments())
            {
                return Error.Types.BadRequest;
            }
            if (bin == null || bin.Length == 0)
            {
                return Error.Types.InvalidRequest;
            }
            var uploadSizeLimit = Parameters.BinaryStorage.ImageUploadFileSizeLimit;
            if (uploadSizeLimit > 0
                && (long)bin.Length > (long)(uploadSizeLimit.Value * 1024M * 1024M))
            {
                return Error.Types.TooLargeFile;
            }
            if (contentType?.StartsWith("image/") != true)
            {
                return Error.Types.InvalidRequest;
            }
            using (var codec = Libraries.Images.ImageData.CreateCodec(bin))
            {
                if (codec == null)
                {
                    return Error.Types.IncorrectFileFormat;
                }
                var decodedSizeLimit = Parameters.BinaryStorage.ImageDecodedSizeLimit;
                if (decodedSizeLimit > 0)
                {
                    var frameCount = System.Math.Max(codec.FrameCount, 1);
                    var limitBytes = (long)decodedSizeLimit.Value * 1024 * 1024;
                    long estimatedBytes;
                    try
                    {
                        estimatedBytes = checked((long)codec.Info.Width * codec.Info.Height * frameCount * 4);
                    }
                    catch (System.OverflowException)
                    {
                        return Error.Types.IncorrectFileFormat;
                    }
                    if (estimatedBytes > limitBytes)
                    {
                        return Error.Types.TooLargeFile;
                    }
                }
            }
            var newTotalFileSize = context.PostedFiles.Sum(x => x.Size);
            if (OverTenantStorageSize(
                BinaryUtilities.UsedTenantStorageSize(context: context),
                newTotalFileSize,
                context.ContractSettings.StorageSize))
            {
                return Error.Types.OverTenantStorageSize;
            }
            if (ss?.GetColumn(
                context: context,
                columnName: columnName)?.AllowImage == false)
            {
                return Error.Types.BadRequest;
            }
            return Error.Types.None;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static Error.Types OnDeletingImage(
            Context context, SiteSettings ss, BinaryModel binaryModel)
        {
            if (!context.CanUpdate(ss: ss))
            {
                return Error.Types.HasNotPermission;
            }
            if (binaryModel.AccessStatus != Databases.AccessStatuses.Selected)
            {
                return Error.Types.NotFound;
            }
            return Error.Types.None;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static Error.Types OnUploading(
            Context context,
            Column column,
            Attachments attachments)
        {
            if (!context.ContractSettings.Attachments())
            {
                return Error.Types.BadRequest;
            }
            if (OverLimitQuantity(
                attachments: attachments,
                limitQuantity: column.LimitQuantity))
            {
                return Error.Types.OverLimitQuantity;
            }
            var errorType = OverLimitSize(
                    attachments: attachments,
                    column: column);
            if (errorType != Error.Types.None)
            {
                return errorType;
            }
            var providerName = BinaryUtilities.BinaryStorageProvider(column);
            var totalLimitErrorType = CheckTotalLimitSize(
                    attachments: attachments,
                    providerName: providerName,
                    externalTotalLimitSize: column.LocalFolderTotalLimitSize,
                    dbTotalLimitSize: column.TotalLimitSize); 
            if (totalLimitErrorType != Error.Types.None)
            {
                return totalLimitErrorType;
            }
            if (OverTenantStorageSize(
                totalFileSize: BinaryUtilities.UsedTenantStorageSize(context: context),
                newTotalFileSize: attachments
                    .Select(o => o.Added == true
                        ? o.Size
                        : o.Deleted == true
                            ? o.Size * -1
                            : 0)
                    .Sum()
                    .ToDecimal(),
                storageSize: context.ContractSettings.StorageSize))
            {
                return Error.Types.OverTenantStorageSize;
            }
            return Error.Types.None;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static Error.Types OnUploading(
            Context context,
            SiteSettings ss,
            Dictionary<string, Attachments> attachmentsHash)
        {
            if (!context.ContractSettings.Attachments())
            {
                return Error.Types.BadRequest;
            }
            if (attachmentsHash.Values.Any(attachments => InvalidTempReference(
                context: context,
                attachments: attachments)))
            {
                return Error.Types.InvalidRequest;
            }
            foreach (var keyValue in attachmentsHash)
            {
                var column = ss.GetColumn(
                    context: context,
                    columnName: keyValue.Key);
                var attachments = keyValue.Value;
                if (OverLimitQuantity(
                    attachments: attachments,
                    limitQuantity: column.LimitQuantity))
                {
                    return Error.Types.OverLimitQuantity;
                }
                var errorType = OverLimitSize(
                    attachments: attachments,
                    column: column);
                if (errorType != Error.Types.None)
                {
                    return errorType;
                }
                var providerName = BinaryUtilities.BinaryStorageProvider(column);
                var totalLimitErrorType = CheckTotalLimitSize(
                        attachments: attachments,
                        providerName: providerName,
                        externalTotalLimitSize: column.LocalFolderTotalLimitSize,
                        dbTotalLimitSize: column.TotalLimitSize);
                if (totalLimitErrorType != Error.Types.None)
                {
                    return totalLimitErrorType;
                }
                if (OverTenantStorageSize(
                    totalFileSize: BinaryUtilities.UsedTenantStorageSize(context: context),
                    newTotalFileSize: attachmentsHash
                        .Select(o =>
                            o.Value.Where(p => p.Added == true).Select(p => p.Size).Sum()
                                - o.Value.Where(p => p.Deleted == true).Select(p => p.Size).Sum())
                        .Sum()
                        .ToDecimal(),
                    storageSize: context.ContractSettings.StorageSize))
                {
                    return Error.Types.OverTenantStorageSize;
                }
            }
            return Error.Types.None;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        private static bool InvalidTempReference(
            Context context,
            Attachments attachments)
        {
            if (!Attachments.UsesLocalTemporaryStorage(api: context.Api))
            {
                return false;
            }
            var invalidReference = attachments?.FirstOrDefault(o =>
                o.Added == true
                && o.Base64 == null
                && o.Base64Binary == null
                && !Attachment.TryGetTempFilePath(o.Guid, o.Name ?? o.FileName, out _));
            if (invalidReference == null)
            {
                return false;
            }
            new SysLogModel(
                context: context,
                method: $"{nameof(BinaryValidators)}.{nameof(OnUploading)}",
                message: $"Invalid attachment temp reference. Guid='{invalidReference.Guid}' Name='{invalidReference.Name ?? invalidReference.FileName}'",
                sysLogType: SysLogModel.SysLogTypes.Info);
            return true;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static Error.Types OnUploading(
            Context context,
            Attachments attachments)
        {
            if (!context.ContractSettings.Attachments())
            {
                return Error.Types.BadRequest;
            }
            if (InvalidTempReference(
                context: context,
                attachments: attachments))
            {
                return Error.Types.BadRequest;
            }
            if (OverLimitQuantity(
                attachments: attachments,
                limitQuantity: Parameters.BinaryStorage.LimitQuantity))
            {
                return Error.Types.OverLimitQuantity;
            }
            var providerName = BinaryUtilities.BinaryStorageProvider();
            var totalLimitErrorType = CheckTotalLimitSize(
                    attachments: attachments,
                    providerName: providerName,
                    externalTotalLimitSize: Parameters.BinaryStorage.MaxSize,
                    dbTotalLimitSize: Parameters.BinaryStorage.MaxSize);
            if (totalLimitErrorType != Error.Types.None)
            {
                return totalLimitErrorType;
            }
            if (OverTenantStorageSize(
                totalFileSize: BinaryUtilities.UsedTenantStorageSize(context: context),
                newTotalFileSize: attachments
                    .Select(o => o.Added == true
                        ? o.Size
                        : o.Deleted == true
                            ? o.Size * -1
                            : 0)
                    .Sum()
                    .ToDecimal(),
                storageSize: context.ContractSettings.StorageSize))
            {
                return Error.Types.OverTenantStorageSize;
            }
            return Error.Types.None;
        }

        public static ErrorData OnUploadingToReference(
            Context context,
            long referenceId)
        {
            var itemModel = new ItemModel(
                context: context,
                referenceId: referenceId);
            if (itemModel.AccessStatus != Databases.AccessStatuses.Selected)
            {
                return new ErrorData(type: Error.Types.NotFound);
            }
            var site = itemModel.ReferenceType == "Sites";
            var siteId = site
                ? itemModel.ReferenceId
                : itemModel.SiteId;
            var permissionHash = site
                ? context.PermissionHash
                : Permissions.GetPermissionHash(
                    context: context,
                    id: referenceId);
            var permission = permissionHash.Get(siteId) | permissionHash.Get(referenceId);
            var canRead = context.HasPrivilege
                || (permission & Permissions.Types.Read) == Permissions.Types.Read;
            bool hasPermission;
            switch (itemModel.ReferenceType)
            {
                case "Sites":
                    hasPermission = context.HasPrivilege
                        || (permission & Permissions.Types.Create) == Permissions.Types.Create;
                    break;
                case "Issues":
                case "Results":
                    hasPermission = context.HasPrivilege
                        || (permission & Permissions.Types.Update) == Permissions.Types.Update;
                    break;
                default:
                    return canRead
                        ? new ErrorData(type: Error.Types.HasNotPermission)
                        : new ErrorData(type: Error.Types.NotFound);
            }
            if (!hasPermission && !canRead)
            {
                return new ErrorData(type: Error.Types.NotFound);
            }
            return OnUploadingToVisibleReference(
                context: context,
                itemModel: itemModel,
                siteId: siteId,
                hasPermission: hasPermission);
        }

        private static ErrorData OnUploadingToVisibleReference(
            Context context,
            ItemModel itemModel,
            long siteId,
            bool hasPermission)
        {
            var ss = SiteSettingsUtilities.Get(
                context: context,
                siteId: siteId,
                referenceId: itemModel.ReferenceId);
            if (ss.LockedTable())
            {
                return new ErrorData(
                    type: Error.Types.LockedTable,
                    data: new string[]
                    {
                        ss.LockedTableUser.Name,
                        ss.LockedTableTime.DisplayValue.ToString(context.CultureInfo())
                    });
            }
            var readOnly = false;
            switch (itemModel.ReferenceType)
            {
                case "Issues":
                    var issueModel = BinaryUtilities.GetLatestIssue(
                        context: context,
                        ss: ss,
                        issueId: itemModel.ReferenceId);
                    if (issueModel == null)
                    {
                        return new ErrorData(type: Error.Types.NotFound);
                    }
                    readOnly = issueModel.ReadOnly;
                    if (issueModel.SavedLocked)
                    {
                        ss.SetLockedRecord(
                            context: context,
                            time: issueModel.UpdatedTime,
                            user: issueModel.Updator);
                    }
                    break;
                case "Results":
                    var resultModel = BinaryUtilities.GetLatestResult(
                        context: context,
                        ss: ss,
                        resultId: itemModel.ReferenceId);
                    if (resultModel == null)
                    {
                        return new ErrorData(type: Error.Types.NotFound);
                    }
                    readOnly = resultModel.ReadOnly;
                    if (resultModel.SavedLocked)
                    {
                        ss.SetLockedRecord(
                            context: context,
                            time: resultModel.UpdatedTime,
                            user: resultModel.Updator);
                    }
                    break;
            }
            if (ss.LockedRecord())
            {
                return new ErrorData(
                    type: Error.Types.LockedRecord,
                    data: new string[]
                    {
                        itemModel.ReferenceId.ToString(),
                        ss.LockedRecordUser.Name,
                        ss.LockedRecordTime.DisplayValue.ToString(context.CultureInfo())
                    });
            }
            return hasPermission && !readOnly
                ? new ErrorData(type: Error.Types.None)
                : new ErrorData(type: Error.Types.HasNotPermission);
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static Error.Types OnUploading(
            Context context,
            Column column,
            Attachments attachments,
            IList<PostedFile> files,
            IEnumerable<System.Net.Http.Headers.ContentRangeHeaderValue> contentRanges)
        {
            if (!context.ContractSettings.Attachments())
            {
                return Error.Types.BadRequest;
            }
            if (files.Count != contentRanges.Count())
            {
                return Error.Types.BadRequest;
            }
            if (OverLimitQuantity(
                attachments: attachments,
                limitQuantity: column.LimitQuantity,
                newFileCount: files.Count()))
            {
                return Error.Types.OverLimitQuantity;
            }
            var totalLength = default(long);
            foreach (var length in contentRanges.Select(r => r.Length ?? default(long)))
            {
                if (Parameters.BinaryStorage.IsStoreExternal(
                    BinaryUtilities.BinaryStorageProvider(column, length)))
                {
                    if (OverLimitSize(
                        length: length,
                        limitSize: column.LocalFolderLimitSize))
                    {
                        return Error.Types.OverLocalFolderLimitSize;
                    }
                }
                else
                {
                    if (OverLimitSize(
                        length: length,
                        limitSize: column.LimitSize))
                    {
                        return Error.Types.OverLimitSize;
                    }
                }
                totalLength += length;
            }
            var providerName = BinaryUtilities.BinaryStorageProvider(column);
            var totalLimitErrorType = CheckTotalLimitSize(
                    attachments: attachments,
                    providerName: providerName,
                    externalTotalLimitSize: column.LocalFolderTotalLimitSize,
                    dbTotalLimitSize: column.TotalLimitSize,
                    newFileTotalSize: totalLength); 
            if (totalLimitErrorType != Error.Types.None)
            {
                return totalLimitErrorType;
            }
            if (OverTenantStorageSize(
                BinaryUtilities.UsedTenantStorageSize(context),
                totalLength,
                context.ContractSettings.StorageSize))
            {
                return Error.Types.OverTenantStorageSize;
            }
            return Error.Types.None;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        private static bool OverLimitQuantity(
            Attachments attachments, decimal? limitQuantity)
        {
            return attachments
                .Where(o => o.Deleted != true)
                .Count()
                    > limitQuantity;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        private static bool OverLimitQuantity(
            Attachments attachments, decimal? limitQuantity, decimal newFileCount = 0)
        {
            return attachments
                .Where(o => o.Deleted != true)
                .Count() + newFileCount
                    > limitQuantity;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        private static Error.Types OverLimitSize(
            Attachments attachments, Column column)
        {
            foreach (var attachment in attachments
                .Where(o => o.Added == true && o.Deleted != true))
            {
                if (Parameters.BinaryStorage.IsStoreExternal(
                    BinaryUtilities.BinaryStorageProvider(column, attachment.Size.GetValueOrDefault())))
                {
                    if (attachment.Size > column.LocalFolderLimitSize * 1024 * 1024)
                    {
                        return Error.Types.OverLocalFolderLimitSize;
                    }
                }
                else
                {
                    if (attachment.Size > column.LimitSize * 1024 * 1024)
                    {
                        return Error.Types.OverLimitSize;
                    }
                }
            }
            return Error.Types.None;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        private static bool OverLimitSize(
            long length, decimal? limitSize)
        {
            return length > limitSize * 1024 * 1024;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        private static bool OverTotalLimitSize(
            Attachments attachments,
            decimal? totalLimitSize)
        {
            return attachments
                .Where(o => o.Deleted != true)
                .Select(o => o.Size)
                .Sum()
                    > totalLimitSize * 1024 * 1024;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        private static bool OverTotalLimitSize(
            Attachments attachments,
            System.Func<Attachment,bool> storageSelector,
            decimal? totalLimitSize)
        {
            return attachments
                .Where(o => o.Deleted != true)
                .Where(storageSelector)
                .Select(o => o.Size)
                .Sum()
                    > totalLimitSize * 1024 * 1024;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        private static bool OverTotalLimitSize(
            Attachments attachments,
            decimal? totalLimitSize,
            decimal newFileTotalSize = 0)
        {
            return attachments
                .Where(o => o.Deleted != true)
                .Select(o => o.Size)
                .Sum() + newFileTotalSize
                    > totalLimitSize * 1024 * 1024;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        private static Error.Types OverTotalLimitSize(
            Attachments attachments, Column column, long rdsLength, long localLength)
        {
            long limitSize = (long)(column.LimitSize ?? 0);
            if (attachments.Where(o => o.Deleted != true)
                .Select(o => o.Size)
                .Sum(i => i <= (limitSize * 1024 * 1024) ? i : 0) + rdsLength > column.LimitSize * 1024 * 1024)
            {
                return Error.Types.OverTotalLimitSize;
            }
            return Error.Types.None;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        private static Error.Types OverTotalLimitSize(
            Attachments attachments, Column column)
        {
            long limitSize = (long)(column.LimitSize ?? 0);
            if (attachments.Where(o => o.Deleted != true)
                .Select(o => o.Size)
                .Sum(i => i <= (limitSize * 1024 * 1024) ? i : 0) > column.TotalLimitSize * 1024 * 1024)
            {
                return Error.Types.OverTotalLimitSize;
            }
            return Error.Types.None;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        private static bool OverTenantStorageSize(
            decimal totalFileSize, decimal newTotalFileSize, decimal? storageSize)
        {
            return storageSize != null && (totalFileSize + newTotalFileSize)
                > storageSize * 1024 * 1024 * 1024;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static bool IsValidFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return false;
            }
            if (fileName.Contains('\0') ||
                fileName.Contains("..") ||
                fileName.Contains("/") ||
                fileName.Contains("\\") ||
                fileName.Contains(":") ||
                fileName.Length > 255)
            {
                return false;
            }
            return true;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static bool IsAllowedExtension(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return false;
            }
            var firstDotIndex = fileName.IndexOf('.');
            if (firstDotIndex < 0)
            {
                return true;
            }
            var parts = fileName[firstDotIndex..].Split('.');
            foreach (var part in parts)
            {
                if (string.IsNullOrEmpty(part))
                {
                    continue;
                }
                var extension = "." + part;
                if (Parameters.Form.AttachmentExcludedExtensions.Contains(extension))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static Error.Types OnValidatingFormUpload(
            Context context,
            string[] uuids,
            string[] fileUuid,
            string[] fileNames)
        {
            if (!context.IsForm)
            {
                return Error.Types.None;
            }
            if (fileUuid != null)
            {
                foreach (var uuid in fileUuid)
                {
                    if (!Validators.IsValidGuid(uuid))
                    {
                        return Error.Types.InvalidRequest;
                    }
                }
            }
            if (uuids != null)
            {
                foreach (var uuid in uuids)
                {
                    if (!Validators.IsValidGuid(uuid))
                    {
                        return Error.Types.InvalidRequest;
                    }
                }
            }
            if (fileNames != null)
            {
                foreach (var fileName in fileNames)
                {
                    if (!IsValidFileName(fileName) || !IsAllowedExtension(fileName))
                    {
                        return Error.Types.InvalidRequest;
                    }
                }
            }
            if (context.PostedFiles != null)
            {
                foreach (var file in context.PostedFiles)
                {
                    if (!IsValidFileName(file.FileName) || !IsAllowedExtension(file.FileName))
                    {
                        return Error.Types.InvalidRequest;
                    }
                }
            }
            return Error.Types.None;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static Error.Types OnUploadingTemporaryGuids(
            Context context,
            string[] guids)
        {
            return AttachmentsReferenceFilter.ExistsStoredRow(
                context: context,
                guids: guids)
                    ? Error.Types.InvalidRequest
                    : Error.Types.None;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        private static Error.Types CheckTotalLimitSize(
            Attachments attachments,
            string providerName,
            decimal? externalTotalLimitSize,
            decimal? dbTotalLimitSize,
            decimal newFileTotalSize = 0)
        {
            if (providerName == ParameterAccessor.Parts.BinaryStorageProviderNames.AutoDataBaseOrLocalFolder)
            {
                if (OverTotalLimitSize(
                    attachments: attachments,
                    totalLimitSize: dbTotalLimitSize,
                    newFileTotalSize: newFileTotalSize))
                {
                    return Error.Types.OverTotalLimitSize;
                }
            }
            else if (Parameters.BinaryStorage.IsStoreExternal(providerName))
            {
                if (OverTotalLimitSize(
                    attachments: attachments,
                    totalLimitSize: externalTotalLimitSize,
                    newFileTotalSize: newFileTotalSize))
                {
                    return Error.Types.OverLocalFolderTotalLimitSize;
                }
            }
            else
            {
                if (OverTotalLimitSize(
                    attachments: attachments,
                    totalLimitSize: dbTotalLimitSize,
                    newFileTotalSize: newFileTotalSize))
                {
                    return Error.Types.OverTotalLimitSize;
                }
            }
            return Error.Types.None;
        }
    }
}
