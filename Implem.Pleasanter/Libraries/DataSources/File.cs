using Implem.DefinitionAccessor;
using Implem.Libraries.Utilities;
using Implem.ParameterAccessor.Parts;
using Implem.Pleasanter.Libraries.General;
using Implem.Pleasanter.Libraries.Requests;
using System.IO;
namespace Implem.Pleasanter.Libraries.DataSources
{
    public static class File
    {
        public static void DeleteTemp(
            Context context,
            string guid,
            bool deleteLocal = false)
        {
            if (!Validators.IsValidGuid(guid))
            {
                return;
            }
            if (!deleteLocal
                && Parameters.BinaryStorage.TemporaryBinaryStorageProvider == BinaryStorageProviderNames.Rds)
            {
                Repository.ExecuteNonQuery(
                    context: context,
                    statements: Rds.DeleteBinaries(
                        factory: context,
                        where: Rds.BinariesWhere()
                            .TenantId(context.TenantId)
                            .BinaryType("Temporary")
                            .Guid(guid)));
            }
            else
            {
                if (Directory.Exists(Path.Combine(Directories.Temp(), guid)))
                {
                    Directory.Delete(Path.Combine(Directories.Temp(), guid), true);
                }
            }
        }
        public static string Extension(this IHttpPostedFile file)
        {
            return Path.GetExtension(file.FileName);
        }

        public static byte[] Byte(this IHttpPostedFile file)
        {
            using (var inputStream = file.InputStream())
            {
                using (var memoryStream = new MemoryStream())
                {
                    inputStream.CopyTo(memoryStream);
                    return memoryStream.ToArray();
                }
            }
        }

        public static string WriteToTemp(this IHttpPostedFile file, Context context)
        {
            return file.WriteToTemp(
                context: context,
                fileName: file.FileName);
        }

        public static string WriteToTemp(
            this IHttpPostedFile file,
            Context context,
            string fileName)
        {
            var guid = Strings.NewGuid();
            if (Parameters.BinaryStorage.TemporaryBinaryStorageProvider == BinaryStorageProviderNames.Rds
                && context.Controller == "binaries"
                && context.Action == "upload")
            {
                return guid;
            }
            var folderPath = Path.Combine(Path.Combine(Directories.Temp(), guid));
            if (!folderPath.Exists()) Directory.CreateDirectory(folderPath);
            var filePath = Path.Combine(
                folderPath,
                Path.GetFileName(fileName));
            file.SaveAs(filePath);
            return guid;
        }
    }
}