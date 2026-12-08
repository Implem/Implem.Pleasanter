using Implem.Libraries.Utilities;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace Implem.DefinitionAccessor
{
    public static class Directories
    {
        private const string CodeDefinerDirectoryName = "Implem.CodeDefiner";
        private const string DefinitionAccessorDirectoryName = "Implem.DefinitionAccessor";
        private const string LibrariesDirectoryName = "Implem.Libraries";
        private const string PleasanterTestDirectoryName = "Implem.PleasanterTest";

        public static string ServicePath()
        {
            return new DirectoryInfo(Environments.CurrentDirectoryPath).Parent.FullName;
        }

        public static string CodeDefiner(params string[] pathes)
        {
            return CurrentPath(CodeDefinerDirectoryName, pathes.ToList());
        }

        public static string DefinitionAccessor(params string[] pathes)
        {
            return CurrentPath(DefinitionAccessorDirectoryName, pathes.ToList());
        }

        public static string Libraries(params string[] pathes)
        {
            return CurrentPath(LibrariesDirectoryName, pathes.ToList());
        }

        public static string PleasanterTest(params string[] pathes)
        {
            return CurrentPath(PleasanterTestDirectoryName, pathes.ToList());
        }

        public static string Outputs(params string[] pathes)
        {
            if (Environments.CodeDefiner)
            {
                return Path.Combine(Environments.CurrentDirectoryPath, pathes.Join(Path.DirectorySeparatorChar.ToString()));
            }
            else
            {
                var list = pathes.ToList();
                list.Insert(0, Environments.CurrentDirectoryPath);
                return Path.Combine(list.ToArray());
            }
        }

        public static string Wwwroot()
        {
            return Path.Combine(Environments.CurrentDirectoryPath, "wwwroot");
        }

        public static string Definitions(string fileName = "")
        {
            return Outputs("App_Data", "Definitions") + fileName.IsNotEmpty(Path.DirectorySeparatorChar + fileName);
        }

        public static string Sqls(string dbms)
        {
            return Outputs("App_Data", "Definitions", "Sqls", dbms);
        }

        public static string Displays()
        {
            return Outputs("App_Data", "Displays");
        }

        public static string Temp()
        {
            return Path.Combine(Environments.CurrentDirectoryPath, "App_Data", "Temp");
        }

        public static string Logs()
        {
            return Path.Combine(Environments.CurrentDirectoryPath, "App_Data", "Logs");
        }

        public static string Histories()
        {
            return Path.Combine(Environments.CurrentDirectoryPath, "App_Data", "Histories");
        }

        public static string BackgroundJobExport()
        {
            return Path.Combine(
                BackgroundJobOutputBase(),
                "Export");
        }

        public static string BackgroundJobSitePackageExport()
        {
            return Path.Combine(
                BackgroundJobOutputBase(),
                "SitePackage");
        }

        private static string BackgroundJobOutputBase()
        {
            var path = Parameters.BackgroundJobs.OutputFilePath;
            return Path.IsPathRooted(path)
                ? path
                : Path.Combine(Environments.CurrentDirectoryPath, path);
        }

        public static string BackgroundJobImport()
        {
            return Path.Combine(
                BackgroundJobInputBase(),
                "Import");
        }

        public static string BackgroundJobSitePackageImport()
        {
            return Path.Combine(
                BackgroundJobInputBase(),
                "SitePackage");
        }

        private static string BackgroundJobInputBase()
        {
            var path = Parameters.BackgroundJobs.InputFilePath;
            return Path.IsPathRooted(path)
                ? path
                : Path.Combine(Environments.CurrentDirectoryPath, path);
        }

        public static string BinaryStorage()
        {
            var path = Parameters.BinaryStorage.Path;
            return path.IsNullOrEmpty()
                ? Path.Combine(Environments.CurrentDirectoryPath, "App_Data", "BinaryStorage")
                : path;
        }

        internal static string CurrentPath(string directoryName, List<string> pathes)
        {
            pathes.Insert(0, ServicePath());
            pathes.Insert(1, directoryName);
            return Path.Combine(pathes.ToArray());
        }
    }
}
