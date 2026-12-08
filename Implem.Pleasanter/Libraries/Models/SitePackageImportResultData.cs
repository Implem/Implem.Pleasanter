using Implem.Pleasanter.Libraries.General;
namespace Implem.Pleasanter.Libraries.Models
{
    public class SitePackageImportResultData
    {
        public int SiteCount { get; set; }
        public int DataCount { get; set; }
        public ErrorData ErrorData { get; set; }

        public bool HasError()
        {
            return ErrorData != null
                && ErrorData.Type != Error.Types.None;
        }
    }
}