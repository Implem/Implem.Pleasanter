using Implem.Pleasanter.Libraries.General;
using Implem.Pleasanter.Libraries.Responses;
using Implem.Pleasanter.Libraries.SitePackages;
namespace Implem.Pleasanter.Libraries.Models
{
    public class SitePackageExportResultData
    {
        public SitePackage SitePackage { get; set; }

        public ResponseFile ResponseFile { get; set; }

        public int IncludeDataSiteCount { get; set; }

        public int DowngradedSiteCount { get; set; }

        public ErrorData ErrorData { get; set; }

        public bool HasError()
        {
            return ErrorData != null
                && ErrorData.Type != Error.Types.None;
        }
    }
}