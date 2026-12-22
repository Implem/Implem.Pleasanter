using Implem.DefinitionAccessor;
using Implem.Libraries.DataSources.SqlServer;
using Implem.Libraries.Utilities;
using Implem.Pleasanter.Libraries.DataSources;
using Implem.Pleasanter.Libraries.DataTypes;
using Implem.Pleasanter.Libraries.General;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Security;
using Implem.Pleasanter.Libraries.Settings;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Data;
using System.IO;
using System.Linq;
using Implem.Pleasanter.Models;
using Implem.Pleasanter.Libraries.DataSources.BinaryStorages;
namespace Implem.Pleasanter.Libraries.Responses
{
    public static class FileContentResults
    {
        public const string DefaultDownloadName = "download";
        public const string OctetStreamContentType = "application/octet-stream";
        public const string PdfContentType = "application/pdf";

        public static ResponseFile Download(
            Context context,
            string guid,
            BinaryReadMode readMode = BinaryReadMode.Stream)
        {
            var dataRow = GetBinariesTable(
                context: context,
                guid: guid);
            if (dataRow == null)
            {
                return null;
            }
            switch (dataRow.String("BinaryType"))
            {
                case "Images":
                    return Bytes(
                        context: context,
                        dataRow: dataRow,
                        thumbnail: context.QueryStrings.Bool("thumbnail"),
                        readMode: readMode);
                case "ExportData":
                    return context.CanExport(
                        ss: SiteSettingsUtilities.Get(
                            context: context,
                            siteId: dataRow.Long("ReferenceId")),
                        site: true)
                            ? Generated(file: Bytes(
                                context: context,
                                dataRow: dataRow,
                                readMode: readMode))
                            : null;
                default:
                    return Bytes(
                        context: context,
                        dataRow: dataRow,
                        readMode: readMode);
            }
        }

        public static ContentResultInheritance DownloadByApi(Context context, string guid)
        {
            DataRow dataRow = GetBinariesTable(context, guid);
            var file = dataRow != null
                ? Bytes(
                    context: context,
                    dataRow: dataRow,
                    readMode: BinaryReadMode.Buffer)
                : null;
            return file != null
                ? file.ToContentResult(
                    id: dataRow.Long("BinaryId"),
                    referenceId: dataRow.Long("ReferenceId"),
                    binaryType: dataRow.String("BinaryType"),
                    guid: dataRow.String("Guid"),
                    extension: dataRow.String("Extension"),
                    size: dataRow.Long("Size"),
                    creator: dataRow.Long("Creator"),
                    updator: dataRow.Long("Updator"),
                    createdTime: dataRow.DateTime("CreatedTime"),
                    updatedTime: dataRow.DateTime("UpdatedTime"))
                : ApiResults.Error(
                    context: context,
                    errorData: new ErrorData(type: Error.Types.NotFound));
        }

        public static long GetReferenceId(Context context, string guid)
        {
            var referenceId = Rds.ExecuteScalar_long(
                context: context,
                statements: new SqlStatement[]
                {
                    Rds.SelectBinaries(
                        column: Rds.BinariesColumn()
                            .ReferenceId(),
                        join: Rds.BinariesJoinDefault()
                            .Add(new SqlJoin(
                                tableBracket: "[Items]",
                                joinType: SqlJoin.JoinTypes.Inner,
                                joinExpression: "[Binaries].[ReferenceId]=[Items].[ReferenceId]"))
                            .Add(new SqlJoin(
                                tableBracket: "[Sites]",
                                joinType: SqlJoin.JoinTypes.Inner,
                                joinExpression: "[Items].[SiteId]=[Sites].[SiteId]")),
                        where: Rds.BinariesWhere()
                            .TenantId(context.TenantId)
                            .Guid(guid)
                            .CanRead(
                                context: context,
                                idColumnBracket: "\"Binaries\".\"ReferenceId\"",
                                _using: !context.Publish))
                });
            return referenceId;
        }

        public static Attachment LinkBinary(Context context, Attachment attachment, Column column)
        {
            DataRow dataRow = GetBinariesTable(
                context: context,
                guid: attachment.Guid);
            if (dataRow != null)
            {
                attachment.ReferenceId = dataRow.Long("ReferenceId");
                attachment.Name = dataRow.String("FileName");
                attachment.Size = dataRow.Long("Size");
                attachment.SetHashCode(
                    context: context,
                    column: column,
                    bin: dataRow.Bytes("Bin"));
            }
            return attachment;
        }

        private static DataRow GetBinariesTable(Context context, string guid)
        {
            if (guid.IsNullOrEmpty()) return null;

            if (context.IsForm)
            {
                return Repository.ExecuteTable(
                    context: context,
                    statements: new SqlStatement[]
                    {
                        Rds.SelectBinaries(
                            column: Rds.BinariesColumn()
                                .BinaryId()
                                .ReferenceId()
                                .Guid()
                                .BinaryType()
                                .Bin()
                                .Thumbnail()
                                .FileName()
                                .ContentType()
                                .Extension()
                                .Size()
                                .Creator()
                                .Updator()
                                .CreatedTime()
                                .UpdatedTime(),
                            where: Rds.BinariesWhere()
                                .TenantId(context.TenantId)
                                .Guid(guid)
                                .ReferenceId(context.Id)
                                .Add(raw: $"(\"Binaries\".\"CreatedTime\"=\"Binaries\".\"UpdatedTime\")")
                            )
                    })
                    .AsEnumerable()
                    .FirstOrDefault();
            }

            var join = Rds.BinariesJoinDefault()
                .Add(new SqlJoin(
                    tableBracket: "\"Items\"",
                    joinType: SqlJoin.JoinTypes.Inner,
                    joinExpression: "\"Binaries\".\"ReferenceId\"=\"Items\".\"ReferenceId\""))
                .Add(new SqlJoin(
                    tableBracket: "\"Sites\"",
                    joinType: SqlJoin.JoinTypes.Inner,
                    joinExpression: "\"Items\".\"SiteId\"=\"Sites\".\"SiteId\""));
            return Repository.ExecuteTable(
                context: context,
                statements: new SqlStatement[]
                {
                    Rds.SelectBinaries(
                        column: Rds.BinariesColumn()
                            .BinaryId()
                            .ReferenceId()
                            .Guid()
                            .BinaryType()
                            .Bin()
                            .Thumbnail()
                            .FileName()
                            .ContentType()
                            .Extension()
                            .Size()
                            .Creator()
                            .Updator()
                            .CreatedTime()
                            .UpdatedTime(),
                        join: join,
                        where: Rds.BinariesWhere()
                            .TenantId(context.TenantId)
                            .Guid(guid)
                            .CanRead(
                                context: context,
                                idColumnBracket: "\"Binaries\".\"ReferenceId\"",
                                _using: !context.Publish)),
                    Rds.SelectBinaries(
                        column: Rds.BinariesColumn()
                            .BinaryId()
                            .ReferenceId()
                            .Guid()
                            .BinaryType()
                            .Bin()
                            .Thumbnail()
                            .FileName()
                            .ContentType()
                            .Extension()
                            .Size()
                            .Creator()
                            .Updator()
                            .CreatedTime()
                            .UpdatedTime(),
                        join: join,
                        where: Rds.BinariesWhere()
                            .TenantId(context.TenantId)
                            .Guid(guid)
                            .Add(raw: $"(\"Binaries\".\"CreatedTime\"=\"Binaries\".\"UpdatedTime\" and \"Binaries\".\"Creator\"={context.UserId})"),
                        unionType: Sqls.UnionTypes.UnionAll),
                    Rds.SelectBinaries(
                        column: Rds.BinariesColumn()
                            .BinaryId()
                            .ReferenceId()
                            .Guid()
                            .BinaryType()
                            .Bin()
                            .Thumbnail()
                            .FileName()
                            .ContentType()
                            .Extension()
                            .Size()
                            .Creator()
                            .Updator()
                            .CreatedTime()
                            .UpdatedTime(),
                        where: Rds.BinariesWhere()
                            .TenantId(context.TenantId)
                            .Guid(guid)
                            .BinaryType("ExportData"),
                        unionType: Sqls.UnionTypes.UnionAll),
                    Rds.SelectBinaries(
                        column: Rds.BinariesColumn()
                            .BinaryId()
                            .ReferenceId()
                            .Guid()
                            .BinaryType()
                            .Bin()
                            .Thumbnail()
                            .FileName()
                            .ContentType()
                            .Extension()
                            .Size()
                            .Creator()
                            .Updator()
                            .CreatedTime()
                            .UpdatedTime(),
                        where: Rds.BinariesWhere()
                            .TenantId(context.TenantId)
                            .Guid(guid)
                            .BinaryType("TenantManagementImages"),
                        unionType: Sqls.UnionTypes.UnionAll)
                })
                    .AsEnumerable()
                    .FirstOrDefault();
        }

        public static bool RefererIsTenantManagement(Context context)
        {
            if (!context.UrlReferrer.IsNullOrEmpty())
            {
                var url = new UriBuilder(context.UrlReferrer);
                var ret = url.Path.Contains("/tenants")
                    || url.Path.Contains("/syslogs")
                    || url.Path.Contains("/depts")
                    || url.Path.Contains("/groups")
                    || url.Path.Contains("/users")
                    || url.Path.Contains("/registrations");
                return ret;
            }
            return false;
        }

        private static ResponseFile Bytes(
            Context context,
            DataRow dataRow,
            bool thumbnail = false,
            BinaryReadMode readMode = BinaryReadMode.Stream)
        {
            var contentType = dataRow.String("ContentType");
            if (thumbnail)
            {
                var dbThumbnail = dataRow.Bytes(name: "Thumbnail");
                if (dbThumbnail?.Length > 0)
                {
                    return new ResponseFile(
                        fileContent: new MemoryStream(
                            dbThumbnail,
                            false),
                        fileDownloadName: dataRow.String(name: "FileName"),
                        contentType: contentType.IsNullOrEmpty()
                            ? "image/bmp"
                            : "image/png");
                }
                var storageThumbnail = dataRow.String(name: "BinaryType") == "Images"
                    ? StorageThumbnail(
                        context: context,
                        dataRow: dataRow)
                    : null;
                if (storageThumbnail?.Length > 0)
                {
                    return new ResponseFile(
                        fileContent: new MemoryStream(
                            storageThumbnail,
                            false),
                        fileDownloadName: dataRow.String(name: "FileName"),
                        contentType: "image/png");
                }
            }
            var bin = dataRow.Bytes(name: "Bin");
            if (bin != null)
            {
                return new ResponseFile(
                    fileContent: new MemoryStream(bin, false),
                    fileDownloadName: dataRow.String("FileName"),
                    contentType: contentType);
            }
            else
            {
                var binaryType = dataRow.String("BinaryType") == "TenantManagementImages"
                    ? "Images"
                    : dataRow.String("BinaryType");
                var providerName = binaryType == "Attachments"
                    ? BinaryUtilities.BinaryStorageProvider()
                    : Parameters.BinaryStorage.GetImagesProvider();
                var provider = BinaryStorageProviderFactory.Create(providerName);
                if (provider == null)
                {
                    return new ResponseFile(
                        fileContent: new FileInfo(
                            Path.Combine(Directories.BinaryStorage(), binaryType, dataRow.String("Guid"))),
                        fileDownloadName: dataRow.String("FileName"),
                        contentType: contentType);
                }
                var objectName = $"{binaryType}/{dataRow.String("Guid")}";
                Stream stream = null;
                try
                {
                    stream = Read(
                        provider: provider,
                        objectName: objectName,
                        contentType: contentType,
                        readMode: readMode);
                    if (stream == null)
                    {
                        new SysLogModel(
                            context: context,
                            method: nameof(Bytes),
                            message: $"Download failed. Blob={objectName} Error=NotFound",
                            sysLogType: SysLogModel.SysLogTypes.Exception);
                        return null;
                    }
                    return new ResponseFile(
                        fileContent: stream,
                        fileDownloadName: dataRow.String("FileName"),
                        contentType: contentType);
                }
                catch (Exception e)
                {
                    stream?.Dispose();
                    new SysLogModel(
                        context: context,
                        method: nameof(Bytes),
                        message: $"Download failed. Blob={objectName} Error={e.Message}",
                        errStackTrace: e.StackTrace,
                        sysLogType: SysLogModel.SysLogTypes.Exception);
                    return null;
                }
            }
        }

        private static byte[] StorageThumbnail(
            Context context,
            DataRow dataRow)
        {
            var guid = dataRow.String(name: "Guid");
            var objectName = $"Images/{guid}_thumbnail";
            try
            {
                var provider = BinaryStorageProviderFactory.Create(
                    provider: Parameters.BinaryStorage.GetImagesProvider());
                if (provider == null)
                {
                    return Files.Bytes(path: Path.Combine(
                        Directories.BinaryStorage(),
                        "Images",
                        $"{guid}_thumbnail"));
                }
                return provider.Download(objectName: objectName);
            }
            catch (Exception e)
            {
                new SysLogModel(
                    context: context,
                    method: nameof(StorageThumbnail),
                    message: $"Download failed. Blob={objectName} Error={e.Message}",
                    errStackTrace: e.StackTrace,
                    sysLogType: SysLogModel.SysLogTypes.Exception);
                return null;
            }
        }

        private static Stream Read(
            IBinaryStorageProvider provider,
            string objectName,
            string contentType,
            BinaryReadMode readMode)
        {
            var buffered = readMode == BinaryReadMode.Buffer
                || (readMode == BinaryReadMode.BufferIfPreviewable
                    && Parameters.BinaryStorage.IsContentPreviewable(contentType));
            if (!buffered)
            {
                return provider.OpenRead(objectName);
            }
            var bytes = provider.Download(objectName);
            return bytes != null
                ? new MemoryStream(bytes, false)
                : null;
        }

        public static ResponseFile DownloadTemp(Context context, string guid)
        {
            if (Parameters.BinaryStorage.TemporaryBinaryStorageProvider == ParameterAccessor.Parts.BinaryStorageProviderNames.Rds)
            {
                var dataRow = Repository.ExecuteTable(
                    context: context,
                    statements: Rds.SelectBinaries(
                        column: Rds.BinariesColumn()
                            .Guid()
                            .BinaryType()
                            .Bin()
                            .Thumbnail()
                            .FileName(),
                        where: Rds.BinariesWhere()
                            .BinaryType("Temporary")
                            .Guid(guid)))
                    .AsEnumerable()
                    .FirstOrDefault();
                return Bytes(context: context, dataRow: dataRow);
            }
            else
            {
                var folderPath = Path.Combine(Path.Combine(Directories.Temp(), guid));
                var files = Directory.GetFiles(folderPath);
                return new ResponseFile(new FileInfo(files[0]), Path.GetFileName(files[0]));
            }
        }

        public static FileContentResult ToFileContentResult(this FileContentResult content)
        {
            return new FileContentResult(content.FileContents, content.ContentType)
            {
                FileDownloadName = content.FileDownloadName
            };
        }

        public static FileStreamResult FileStreamResult(ResponseFile file)
        {
            if (file == null)
            {
                return null;
            }
            else if (file.IsFileInfo())
            {
                return new FileStreamResult(System.IO.File.OpenRead(file.FileInfo.FullName), file.ContentType)
                {
                    FileDownloadName = file.FileDownloadName
                };
            }
            else
            {
                return new FileStreamResult(file.FileContentsStream, file.ContentType)
                {
                    FileDownloadName = file.FileDownloadName
                };
            }
        }

        public static ActionResult ShowResult(ResponseFile file)
        {
            return ShowResult(
                file: file,
                binaryStorage: Parameters.BinaryStorage);
        }

        public static ActionResult ShowResult(
            ResponseFile file,
            ParameterAccessor.Parts.BinaryStorage binaryStorage)
        {
            if (file == null)
            {
                return null;
            }
            var generated = file.Origin == ResponseFileOrigin.Generated;
            if (!binaryStorage.IsContentPreviewable(contentType: file.ContentType))
            {
                return generated
                    ? FileStreamResult(file: file)
                    : AttachmentResult(
                        file: file,
                        contentType: OctetStreamContentType);
            }
            var content = file.FileStream();
            return generated
                || ParameterAccessor.Parts.BinaryStorage.MediaType(contentType: file.ContentType) == PdfContentType
                    ? new FileContentResult(
                        content.FileContents,
                        content.ContentType)
                    : new SandboxFileContentResult(
                        fileContents: content.FileContents,
                        contentType: content.ContentType);
        }

        public static FileStreamResult DownloadResult(ResponseFile file)
        {
            return DownloadResult(
                file: file,
                binaryStorage: Parameters.BinaryStorage);
        }

        public static FileStreamResult DownloadResult(
            ResponseFile file,
            ParameterAccessor.Parts.BinaryStorage binaryStorage)
        {
            if (file == null)
            {
                return null;
            }
            if (file.Origin == ResponseFileOrigin.Generated)
            {
                return FileStreamResult(file: file);
            }
            return AttachmentResult(
                file: file,
                contentType: binaryStorage.IsContentPreviewable(contentType: file.ContentType)
                    ? file.ContentType
                    : OctetStreamContentType);
        }

        public static FileStreamResult ApiDownloadResult(ResponseFile file)
        {
            if (file == null)
            {
                return null;
            }
            if (file.Origin == ResponseFileOrigin.Generated)
            {
                return FileStreamResult(file: file);
            }
            return AttachmentResult(
                file: file,
                contentType: file.ContentType);
        }

        public static string DownloadName(string fileName)
        {
            return fileName.IsNullOrEmpty()
                ? DefaultDownloadName
                : fileName;
        }

        public static int ResponseSize(ResponseFile file)
        {
            return (int)Math.Min(
                file?.StreamLength ?? 0,
                int.MaxValue);
        }

        private static FileStreamResult AttachmentResult(ResponseFile file, string contentType)
        {
            return new FileStreamResult(
                file.IsFileInfo()
                    ? System.IO.File.OpenRead(file.FileInfo.FullName)
                    : file.FileContentsStream,
                contentType)
            {
                FileDownloadName = DownloadName(fileName: file.FileDownloadName)
            };
        }

        private static ResponseFile Generated(ResponseFile file)
        {
            if (file != null)
            {
                file.Origin = ResponseFileOrigin.Generated;
            }
            return file;
        }
    }
}