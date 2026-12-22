using Implem.DefinitionAccessor;
using Implem.Libraries.Utilities;
using Implem.Pleasanter.Libraries.Html;
using Implem.Pleasanter.Libraries.HtmlParts;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Security;
using Implem.Pleasanter.Libraries.Settings;
using System;
using System.Linq;

namespace Implem.Pleasanter.Libraries.Responses
{
    public static class ResponseFilterDialogs
    {
        private static readonly string[] RangeFilterIdPrefixes =
        {
            "ViewFilters__",
            "ViewFiltersOnGridHeader__",
            "ProcessViewFilters__",
            "StatusControlViewFilters__",
            "DashboardPartViewFilters__"
        };

        public static Column GetRangeFilterColumn(
            Context context,
            SiteSettings ss,
            string controlId,
            string suffix,
            bool useExtendedFields = false)
        {
            var prefix = RangeFilterIdPrefixes.FirstOrDefault(o =>
                controlId?.StartsWith(o, StringComparison.Ordinal) == true);
            if (prefix == null
                || controlId.Length <= prefix.Length + suffix.Length
                || !controlId.EndsWith(suffix, StringComparison.Ordinal))
            {
                return null;
            }
            var columnName = controlId.Substring(
                prefix.Length,
                controlId.Length - prefix.Length - suffix.Length);
            var column = ss.GetColumn(
                context: context,
                columnName: columnName);
            if (column == null
                && useExtendedFields
                && Parameters.ExtendedFields.Any(o => o.Name == columnName))
            {
                column = new Column(columnName);
            }
            return column;
        }

        public static string OpenSetNumericRangeDialog(
            Context context,
            SiteSettings ss)
        {
            if (context.HasPermission(ss: ss))
            {
                var column = GetRangeFilterColumn(
                    context: context,
                    ss: ss,
                    controlId: context.Forms.ControlId(),
                    suffix: "_NumericRange");
                if (column == null)
                {
                    return Messages.ResponseNotFound(context: context).ToJson();
                }
                return new ResponseCollection(context: context)
                    .Html(
                        "#SetNumericRangeDialog",
                        new HtmlBuilder().SetNumericRangeDialog(
                            context: context,
                            ss: ss,
                            column: column,
                            itemfilter: true))
                    .ToJson();
            }
            else
            {
                return Messages.ResponseNotFound(context: context).ToJson();
            }
        }

        public static string OpenSetDateRangeDialog(
            Context context,
            SiteSettings ss)
        {
            if (context.HasPermission(ss: ss))
            {
                var column = GetRangeFilterColumn(
                    context: context,
                    ss: ss,
                    controlId: context.Forms.ControlId(),
                    suffix: "_DateRange");
                if (column == null)
                {
                    return Messages.ResponseNotFound(context: context).ToJson();
                }
                return new ResponseCollection(context: context)
                    .Html(
                        "#SetDateRangeDialog",
                        new HtmlBuilder().SetDateRangeDialog(
                            context: context,
                            ss: ss,
                            column: column,
                            itemfilter: true))
                    .ToJson();
            }
            else
            {
                return Messages.ResponseNotFound(context: context).ToJson();
            }
        }
    }
}
