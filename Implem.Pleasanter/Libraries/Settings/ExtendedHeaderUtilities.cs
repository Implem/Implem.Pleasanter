namespace Implem.Pleasanter.Libraries.Settings
{
    public static class ExtendedHeaderUtilities
    {
        public static void KeepStoredExtendedHeader(SiteSettings ss, SiteSettings storedSs)
        {
            if (ss == null)
            {
                return;
            }
            ss.ExtendedHeader = storedSs?.ExtendedHeader;
        }
    }
}