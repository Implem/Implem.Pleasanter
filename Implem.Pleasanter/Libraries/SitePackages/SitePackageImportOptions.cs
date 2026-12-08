using System.Linq;
using Implem.DefinitionAccessor;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Models.Sites;
using static Implem.ParameterAccessor.Parts.Types;
namespace Implem.Pleasanter.Libraries.SitePackages
{
    public class SitePackageImportOptions
    {
        public bool IncludeData { get; set; }
        public bool IncludeSitePermission { get; set; }
        public bool IncludeRecordPermission { get; set; }
        public bool IncludeColumnPermission { get; set; }
        public bool IncludeNotifications { get; set; }
        public bool IncludeReminders { get; set; }

        public static SitePackageImportOptions Get(
            Context context,
            SitePackageApiModel apiData = null)
        {
            return new SitePackageImportOptions
            {
                IncludeData = Parameters.SitePackage.IncludeDataOnImport != OptionTypes.Disabled
                    && (apiData?.SelectedSites.Any(static site => site.IncludeData == true)
                        ?? context.Forms.Bool("IncludeData")),
                IncludeSitePermission = Parameters.SitePackage.IncludeSitePermissionOnImport != OptionTypes.Disabled
                    && (apiData?.IncludeSitePermission
                        ?? context.Forms.Bool("IncludeSitePermission")),
                IncludeRecordPermission = Parameters.SitePackage.IncludeRecordPermissionOnImport != OptionTypes.Disabled
                    && (apiData?.IncludeRecordPermission
                        ?? context.Forms.Bool("IncludeRecordPermission")),
                IncludeColumnPermission = Parameters.SitePackage.IncludeColumnPermissionOnImport != OptionTypes.Disabled
                    && (apiData?.IncludeColumnPermission
                        ?? context.Forms.Bool("IncludeColumnPermission")),
                IncludeNotifications = Parameters.SitePackage.IncludeNotificationsOnImport != OptionTypes.Disabled
                    && (apiData?.IncludeNotifications
                        ?? context.Forms.Bool("IncludeNotifications")),
                IncludeReminders = Parameters.SitePackage.IncludeRemindersOnImport != OptionTypes.Disabled
                    && (apiData?.IncludeReminders
                        ?? context.Forms.Bool("IncludeReminders"))
            };
        }
    }
}