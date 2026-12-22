using System;
using Implem.DefinitionAccessor;
using Implem.Libraries.Utilities;
using Implem.Pleasanter.Libraries.DataSources;
using Implem.Pleasanter.Libraries.General;
using Implem.Pleasanter.Libraries.Html;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Responses;
using Implem.Pleasanter.Libraries.Settings;
using Implem.Pleasanter.Models;
using static Implem.Pleasanter.Libraries.ServerScripts.ServerScriptModel;

namespace Implem.Pleasanter.Libraries.HtmlParts
{
    public static class HtmlHeaders
    {
        public static HtmlBuilder Header(
            this HtmlBuilder hb,
            Context context,
            SiteSettings ss,
            long siteId,
            string referenceType,
            Error.Types errorType,
            bool useNavigationMenu,
            bool useSearch,
            ServerScriptModelRow serverScriptModelRow)
        {
            return hb
                .LicenseExpiredAlert(context: context)
                .RecordLimitAlert(context: context)
                .Announcement(context: context)
                .Header(
                    id: "Header",
                    action: () => hb
                        .HeaderLogo(
                            context: context,
                            ss: ss,
                            _using: context.ThemeVersionOver2_0() && context.Action == "login"
                                ? false
                                : true)
                        .NavigationMenu(
                            context: context,
                            ss: ss,
                            siteId: siteId,
                            referenceType: referenceType,
                            errorType: errorType,
                            useNavigationMenu: useNavigationMenu,
                            useSearch: useSearch,
                            serverScriptModelRow: serverScriptModelRow));
        }

        public static HtmlBuilder LicenseExpiredAlert(this HtmlBuilder hb, Context context)
        {
            if (!Parameters.GracePeriod()) return hb;
            if (context.IsForm) return hb; // フォーム画面ではライセンス切れアラートを表示しない
            return hb
                .Div(
                    attributes: new HtmlAttributes()
                        .Id("LicenseExpiredAlert")
                        .Class("body license-expired-alert"),
                    action: () => hb.Text(text: Displays.LicenseExpiredAlert(context: context))
                );
        }

        public static HtmlBuilder RecordLimitAlert(this HtmlBuilder hb, Context context)
        {
            if (context.Authenticated == false || context.IsForm || context.Publish) return hb;
            var text = RecordLimitAlertText(context: context);
            if (text.IsNullOrEmpty()) return hb;
            return hb
                .Div(
                    attributes: new HtmlAttributes()
                        .Id(value: "RecordLimitAlert")
                        .Class(value: "body record-limit-alert"),
                    action: () => hb.Text(text: text)
                );
        }

        private static string RecordLimitAlertText(Context context)
        {
            var contractSettings = context.ContractSettings;
            var totalRecordCount = context.TenantTotalRecordCount;
            if (contractSettings.OverTotalRecords(totalRecordCount: totalRecordCount))
            {
                return Displays.OverLimitRecords(context: context);
            }
            var nearTotalRecords = contractSettings.NearTotalRecords(
                totalRecordCount: totalRecordCount);
            if (nearTotalRecords == false) return null;
            var cultureInfo = context.CultureInfoCurrency(language: context.Language);
            return Displays.NearLimitRecords(
                context: context,
                data: new string[]
                {
                    contractSettings.TotalRecords.Value.ToString(
                        format: "N0",
                        provider: cultureInfo),
                    contractSettings.TotalRecordsWarningThreshold.Value.ToString(
                        format: "N0",
                        provider: cultureInfo)
                });
        }

        public static HtmlBuilder Announcement(this HtmlBuilder hb, Context context)
        {
            var siteId = Parameters.Service.AnnouncementSiteId;
            if (siteId > 0)
            {
                var ss = SiteSettingsUtilities.Get(
                    context: context,
                    siteId: siteId);
                var now = DateTime.Now;
                var issueCollection = new IssueCollection(
                    context: context,
                    ss: ss,
                    where: Rds.IssuesWhere()
                        .SiteId(Parameters.Service.AnnouncementSiteId)
                        .Status(_operator: $"<{Parameters.General.CompletionCode}")
                        .StartTime(now, _operator: "<=")
                        .CompletionTime(now, _operator: ">="));
                hb.Div(
                    attributes: new HtmlAttributes()
                        .Id("AnnouncementModule")
                        .Class("announcements"),
                    _using: !context.IsForm, // フォーム画面ではアナウンスを表示しない
                    action: () => issueCollection.ForEach(issueModel =>
                    {
                        if (!IsHiddenAnnouncement(
                            context: context,
                            issueModel: issueModel))
                        {
                            hb.Div(
                                attributes: new HtmlAttributes()
                                    .Id($"AnnouncementContainer_{issueModel.IssueId}")
                                    .Class("annonymous", _using: !context.Authenticated),
                                action: () => hb.Raw(text: AnnouncementBody.RemoveScripts(
                                    html: issueModel.Body,
                                    server: context.Server)));
                        }
                    }));
            }
            return hb;
        }

        private static bool IsHiddenAnnouncement(
            Context context,
            IssueModel issueModel)
        {
            var hideOther = issueModel.CheckHash.TryGetValue("CheckA", out bool checkA) ? checkA : false;
            var hideLogin = issueModel.CheckHash.TryGetValue("CheckB", out bool checkB) ? checkB : false;
            var hideTop = issueModel.CheckHash.TryGetValue("CheckC", out bool checkC) ? checkC : false;
            var allowClose = issueModel.CheckHash.TryGetValue("CheckD", out bool checkD) ? checkD : false;
            var isLogin = context.Controller.ToLower() == "users" && context.Action.ToLower() == "login";
            var isTop = context.Controller.ToLower() == "items" && context.Id == 0;
            if (allowClose)
            {
                if (context.SessionData.ContainsKey($"ClosedAnnouncement:{issueModel.IssueId}"))
                {
                    return true;
                }
            }
            return isLogin && hideLogin
                || isTop && hideTop
                || !isLogin && !isTop && hideOther;
        }

        public static HtmlBuilder HeaderLogo(
            this HtmlBuilder hb,
            Context context,
            SiteSettings ss,
            bool _using = true)
        {
            if (!_using) return hb;

            var existsImage = BinaryUtilities.ExistsTenantImage(
                context: context,
                ss: ss,
                referenceId: context.TenantId,
                sizeType: Images.ImageData.SizeTypes.Logo);
            var title = Title(context: context);

            if (context.IsForm || !context.Authenticated)
            {
                return hb
                    .H(
                        number: 2,
                        id: "Logo",
                        action: () => BuildLogoContent());
            }
            
            return hb
                    .H(number: 2, id: "Logo", action: () => hb
                    .A(
                        attributes: new HtmlAttributes().Href(context.Publish
                            ? ss.ReferenceType == "Wikis"
                                ? Locations.ItemEdit(
                                    context: context,
                                    id: context.Id)
                                : Locations.ItemIndex(
                                    context: context,
                                    id: context.SiteId)
                            : Locations.Top(context: context)),
                        action: () => BuildLogoContent()));
                        
            HtmlBuilder BuildLogoContent()
            {
                return hb
                    .LogoImage(
                        context: context,
                        showTitle: !title.IsNullOrEmpty(),
                        existsTenantImage: existsImage)
                    .Span(
                        id: "ProductLogo",
                        action: () => hb.Text(text: title));
            }
        }

        private static HtmlBuilder LogoImage(
            this HtmlBuilder hb, Context context, bool showTitle, bool existsTenantImage)
        {
            return existsTenantImage && !context.Publish && !context.IsForm
                ? hb.Img(
                    id: "CorpLogo",
                    src: Locations.Get(
                        context: context,
                        parts: new string[]
                        {
                            "Binaries",
                            "TenantImageLogo",
                            BinaryUtilities.TenantImageUpdatedTime(
                                context,
                                SiteSettingsUtilities.TenantsSiteSettings(context),
                                context.TenantId,
                                Images.ImageData.SizeTypes.Logo)
                                .ToString("?yyyyMMddHHmmss")
                        }))
                : hb.Img(
                    id: "CorpLogo",
                    src: Locations.Images(
                        context: context,
                        parts: showTitle
                            ? "logo-corp.png"
                            : "logo-corp-with-title.png"));
        }

        private static string Title(Context context)
        {
            return Strings.CoalesceEmpty(
                context.LogoType == TenantModel.LogoTypes.ImageAndTitle
                    ? context.TenantTitle
                    : string.Empty,
                Parameters.General.DisplayLogoText
                     ? Displays.ProductName(context: context)
                     : string.Empty);
        }
    }
}