using Implem.DefinitionAccessor;
using Implem.Libraries.Utilities;
using Implem.Pleasanter.Libraries.Html;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Responses;
using Implem.Pleasanter.Libraries.Settings;
using System.Collections.Generic;
namespace Implem.Pleasanter.Libraries.HtmlParts
{
    public static class HtmlSkystarFeatureGuide
    {
        private static readonly HashSet<string> ViewActions = new HashSet<string>
        {
            "index",
            "calendar",
            "crosstab",
            "gantt",
            "burndown",
            "timeseries",
            "analy",
            "kamban",
            "imagelib"
        };

        public static HtmlBuilder SkystarFeatureGuide(
            this HtmlBuilder hb,
            Context context,
            SiteSettings ss)
        {
            if (context.Theme() != "skystar"
                || context.Ajax
                || context.IsForm
                || !Parameters.Service.ShowStartGuide
                || context.DisableStartGuide == true
                || (ss?.ReferenceType != "Issues" && ss?.ReferenceType != "Results"))
            {
                return hb;
            }
            var feature = ViewActions.Contains(context.Action)
                ? "views"
                : context.Action == "edit" || context.Action == "new"
                    ? "editor"
                    : null;
            if (feature == null)
            {
                return hb;
            }
            var steps = feature == "views"
                ? ViewSteps(context: context)
                : EditorSteps(context: context);
            return hb.Div(attributes: new HtmlAttributes()
                .Id("SkystarFeatureGuide")
                .Add("data-feature", feature)
                .Add("data-steps", steps.ToJson())
                .Add("data-previous", Displays.Previous(context: context))
                .Add("data-next", Displays.SkystarGuideNext(context: context))
                .Add("data-done", Displays.SkystarGuideDone(context: context))
                .Add("data-skip", Displays.SkystarGuideSkip(context: context)));
        }

        private static List<SkystarStartGuideStep> ViewSteps(Context context)
        {
            return new List<SkystarStartGuideStep>
            {
                Step(
                    target: "#ViewModeMenuContainer",
                    title: Displays.SkystarGuideViewModesTitle(context: context),
                    body: Displays.SkystarGuideViewModesBody(context: context)),
                Step(
                    target: "#_ViewSelectorField",
                    title: Displays.SkystarGuideViewSelectorTitle(context: context),
                    body: Displays.SkystarGuideViewSelectorBody(context: context)),
                Step(
                    target: "#ViewFilters",
                    title: Displays.SkystarGuideFiltersTitle(context: context),
                    body: Displays.SkystarGuideFiltersBody(context: context)),
                Step(
                    target: "#Aggregations",
                    title: Displays.SkystarGuideAggregationsTitle(context: context),
                    body: Displays.SkystarGuideAggregationsBody(context: context)),
                Step(
                    target: "#NewMenuContainer",
                    title: Displays.SkystarGuideNewRecordTitle(context: context),
                    body: Displays.SkystarGuideNewRecordBody(context: context))
            };
        }

        private static List<SkystarStartGuideStep> EditorSteps(Context context)
        {
            return new List<SkystarStartGuideStep>
            {
                Step(
                    target: "#EditorTabs",
                    title: Displays.SkystarGuideTabsTitle(context: context),
                    body: Displays.SkystarGuideTabsBody(context: context)),
                Step(
                    target: "#EditorComments",
                    title: Displays.SkystarGuideCommentsTitle(context: context),
                    body: Displays.SkystarGuideCommentsBody(context: context)),
                Step(
                    target: "#MainCommandsContainer, #SkystarFab",
                    title: Displays.SkystarGuideActionsTitle(context: context),
                    body: Displays.SkystarGuideActionsBody(context: context))
            };
        }

        private static SkystarStartGuideStep Step(string target, string title, string body)
        {
            return new SkystarStartGuideStep
            {
                Target = target,
                Placement = SkystarStartGuideStep.Placements.Bottom,
                Title = title,
                Body = body
            };
        }
    }
}
