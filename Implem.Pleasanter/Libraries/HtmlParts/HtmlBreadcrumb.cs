using Implem.Libraries.Utilities;
using Implem.Pleasanter.Libraries.Html;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Responses;
using Implem.Pleasanter.Libraries.Security;
using Implem.Pleasanter.Libraries.Server;
using Implem.Pleasanter.Libraries.Settings;
using System.Collections.Generic;
using System.Linq;
using System.Web;
namespace Implem.Pleasanter.Libraries.HtmlParts
{
    public static class HtmlBreadcrumb
    {
        public static HtmlBuilder Breadcrumb(
            this HtmlBuilder hb, Context context, SiteSettings ss, View view, bool _using)
        {
            if (
                context.IsForm
                || (!context.Authenticated && !context.Publish)
                || !_using)
            {
                return hb;
            }

            switch (context.Controller)
            {
                case "admins":
                    return Breadcrumb(
                        hb: hb,
                        context: context,
                        ss: ss,
                        controller: context.Controller);
                case "depts":
                    hb.CopyDirectUrlToClipboard(
                        context: context,
                        view: view);
                    return Permissions.CanManageTenant(context: context)
                        ? Breadcrumb(
                            hb: hb,
                            context: context,
                            ss: ss,
                            controller: context.Controller,
                            display: Displays.Depts(context: context))
                        : (context.UserSettings?.EnableManageTenant == true)
                            ? BreadcrumbWithoutAdmins(
                                hb: hb,
                                context: context,
                                ss: ss,
                                controller: context.Controller,
                                display: Displays.Depts(context: context))
                            : Breadcrumb(
                                hb: hb,
                                context: context,
                                ss: ss);
                case "parameters":
                    return hb.ParametersBreadcrumb(
                        context: context,
                        ss: ss);
                case "tenants":
                    return hb.TenantsBreadcrumb(
                        context: context,
                        ss: ss);
                case "groups":
                    hb.CopyDirectUrlToClipboard(
                        context: context,
                        view: view);
                    return Permissions.CanManageTenant(context: context)
                        ? Breadcrumb(
                            hb: hb,
                            context: context,
                            ss: ss,
                            controller: context.Controller,
                            display: Displays.Groups(context: context))
                        : (context.UserSettings?.EnableManageTenant == true)
                            ? BreadcrumbWithoutAdmins(
                                hb: hb,
                                context: context,
                                ss: ss,
                                controller: context.Controller,
                                display: Displays.Groups(context: context))
                            : Breadcrumb(
                                hb: hb,
                                context: context,
                                ss: ss);
                case "users":
                    switch (context.Action)
                    {
                        case "editapi":
                            return hb.Breadcrumb(
                                context: context,
                                ss: ss,
                                data: new Dictionary<string, string>
                                {
                                    {
                                        Locations.Get(
                                            context: context,
                                            parts: new string[]
                                            {
                                                "Users",
                                                "EditApi"
                                            }),
                                        Displays.ApiSettings(context: context)
                                    }
                                });
                        default:
                            hb.CopyDirectUrlToClipboard(
                                context: context,
                                view: view);
                            return Permissions.CanManageTenant(context: context)
                                ? Breadcrumb(
                                    hb: hb,
                                    context: context,
                                    ss: ss,
                                    controller: context.Controller,
                                    display: Displays.Users(context: context))
                                : (context.UserSettings?.EnableManageTenant == true)
                                    ? BreadcrumbWithoutAdmins(
                                        hb: hb,
                                        context: context,
                                        ss: ss,
                                        controller: context.Controller,
                                        display: Displays.Users(context: context))
                                    : Breadcrumb(
                                        hb: hb,
                                        context: context,
                                        ss: ss);
                    }
                case "syslogs":
                    hb.CopyDirectUrlToClipboard(
                        context: context,
                        view: view);
                    return Breadcrumb(
                        hb: hb,
                        context: context,
                        ss: ss,
                        controller: context.Controller,
                        display: Displays.SysLogs(context: context));
                case "mcplogs":
                    hb.CopyDirectUrlToClipboard(
                        context: context,
                        view: view);
                    return Breadcrumb(
                        hb: hb,
                        context: context,
                        ss: ss,
                        controller: context.Controller,
                        display: Displays.McpLogs(context: context));
                case "backgroundjobs":
                    return BreadcrumbWithoutAdmins(
                        hb: hb,
                        context: context,
                        ss: ss,
                        controller: context.Controller,
                        display: Displays.BackgroundJobs(context: context));
                case "registrations":
                    return Permissions.CanManageTenant(context: context)
                        ? Breadcrumb(
                            hb: hb,
                            context: context,
                            ss: ss,
                            controller: context.Controller,
                            display: Displays.Registrations(context: context))
                        : Breadcrumb(
                            hb: hb,
                            context: context,
                            ss: ss);
                case "publishes":
                case "items":
                    return hb
                        .CopyDirectUrlToClipboard(
                            context: context,
                            view: view)
                        .Breadcrumb(
                            context: context,
                            ss: ss);
                case "permissions":
                    return hb.Breadcrumb(context: context, ss: ss);
                default:
                    return hb;
            }
        }

        public static HtmlBuilder ParametersBreadcrumb(
            this HtmlBuilder hb,
            Context context,
            SiteSettings ss)
        {
            return Permissions.CanManageParameters(context: context)
                ? Breadcrumb(
                    hb: hb,
                    context: context,
                    ss: ss,
                    controller: context.Controller,
                    display: Displays.Parameters(context: context),
                    action: "Edit")
                : Breadcrumb(
                    hb: hb,
                    context: context,
                    ss: ss);
        }

        public static HtmlBuilder TenantsBreadcrumb(
            this HtmlBuilder hb,
            Context context,
            SiteSettings ss)
        {
            return Permissions.CanManageTenant(context: context)
                ? Breadcrumb(
                    hb: hb,
                    context: context,
                    ss: ss,
                    controller: context.Controller,
                    display: Displays.Tenants(context: context),
                    action: "Edit")
                : (context.UserSettings?.EnableManageTenant == true)
                    ? BreadcrumbWithoutAdmins(
                        hb: hb,
                        context: context,
                        ss: ss,
                        controller: context.Controller,
                        display: Displays.Tenants(context: context),
                        action: "Edit")
                    : Breadcrumb(
                        hb: hb,
                        context: context,
                        ss: ss);
        }

        private static HtmlBuilder Breadcrumb(
            HtmlBuilder hb,
            Context context,
            SiteSettings ss,
            string controller,
            string display = null,
            string action = null)
        {
            return display != null
                ? hb.Breadcrumb(context: context, ss: ss, data: new Dictionary<string, string>
                {
                    {
                        Locations.Admins(context: context),
                        Displays.Admin(context: context)
                    },
                    {
                        (action == "Edit")
                            ? Locations.Edit(
                                context: context,
                                controller: controller)
                            : Locations.Index(
                                context: context,
                                controller: controller),
                        display
                    }
                })
                : hb.Breadcrumb(context: context, ss: ss, data: new Dictionary<string, string>
                {
                    {
                        Locations.Admins(context: context),
                        Displays.Admin(context: context)
                    }
                });
        }

        private static HtmlBuilder BreadcrumbWithoutAdmins(
            HtmlBuilder hb,
            Context context,
            SiteSettings ss,
            string controller,
            string display = null,
            string action = null)
        {
            return display != null
                ? hb.Breadcrumb(context: context, ss: ss, data: new Dictionary<string, string>
                {
                    {
                        (action == "Edit")
                            ? Locations.Edit(
                                context: context,
                                controller: controller)
                            : Locations.Index(
                                context: context,
                                controller: controller),
                        display
                    }
                })
                : hb.Breadcrumb(context: context, ss: ss);
        }

        public static HtmlBuilder Breadcrumb(this HtmlBuilder hb, Context context, SiteSettings ss)
        {
            return hb.Breadcrumb(
                context: context,
                ss: ss,
                data: SiteInfo.TenantCaches.Get(context.TenantId)?
                    .SiteMenu
                    .Breadcrumb(
                        context: context,
                        siteId: ss.SiteId)
                    .ToDictionary(
                        o => !o.HasOnlyOneChild()
                            ? Locations.ItemIndex(
                                context: context,
                                id: o.SiteId)
                            : Locations.ItemEdit(
                                context: context,
                                id: o.OnlyOneChildId),
                        o => o.Title));
        }

        private static HtmlBuilder Breadcrumb(
            this HtmlBuilder hb,
            Context context,
            SiteSettings ss,
            Dictionary<string, string> data = null)
        {
            if (context.Theme() == "skystar")
            {
                return hb.SkystarBreadcrumb(
                    context: context,
                    ss: ss,
                    data: data);
            }
            return hb.Ul(id: "Breadcrumb", action: () =>
            {
                if (!context.Publish)
                {
                    hb.Li(
                        href: Locations.Top(context: context),
                        text: Displays.Top(context: context));
                }
                data?.ForEach(item => hb
                    .Li(
                        href: item.Key,
                        text: item.Value));
                hb.TrashBox(
                    context: context,
                    ss: ss);
            });
        }

        private static HtmlBuilder Li(this HtmlBuilder hb, string href, string text)
        {
            return hb.Li(
                css: "item",
                action: () => hb
                    .A(
                        href: href,
                        dataTooltip: text,
                        action: () => hb.Span(
                            css: "label",
                            action: () => hb.Text(text: text)))
                    .Span(
                        css: "separator",
                        action: () => hb.Text(text: ">")));
        }

        private static HtmlBuilder SkystarBreadcrumb(
            this HtmlBuilder hb,
            Context context,
            SiteSettings ss,
            Dictionary<string, string> data)
        {
            var items = new List<KeyValuePair<string, string>>();
            if (!context.Publish)
            {
                items.Add(new KeyValuePair<string, string>(
                    Locations.Top(context: context),
                    Displays.Top(context: context)));
            }
            if (data != null)
            {
                items.AddRange(data);
            }
            var trashBox = context.Action == "trashbox";
            return hb.Ol(
                id: "Breadcrumb",
                css: "uk-breadcrumb",
                attributes: new HtmlAttributes().Add("aria-label", "Breadcrumb"),
                action: () =>
                {
                    for (var i = 0; i < items.Count; i++)
                    {
                        var item = items[i];
                        var isHome = i == 0 && !context.Publish;
                        var isCurrent = i == items.Count - 1 && !trashBox;
                        hb.Li(
                            css: "item uk-breadcrumb-item"
                                + (isHome ? " uk-breadcrumb-home" : string.Empty)
                                + (isCurrent ? " uk-breadcrumb-current" : string.Empty),
                            action: () =>
                            {
                                hb.A(
                                    css: "uk-breadcrumb-link",
                                    href: item.Key,
                                    attributes: new HtmlAttributes()
                                        .Title(item.Value)
                                        .Add("aria-current", "page", _using: isCurrent),
                                    action: () =>
                                    {
                                        hb.Span(
                                            css: "uk-breadcrumb-icon material-symbols-outlined",
                                            attributes: new HtmlAttributes().Add("aria-hidden", "true"),
                                            _using: isHome,
                                            action: () => hb.Text(text: "home"));
                                        hb.Span(
                                            css: "label",
                                            action: () => hb.Text(text: item.Value));
                                    });
                                if (i < items.Count - 1 || trashBox)
                                {
                                    hb.SkystarBreadcrumbSeparator();
                                }
                            });
                    }
                    if (trashBox)
                    {
                        hb.Li(
                            css: "item trashbox uk-breadcrumb-item uk-breadcrumb-current",
                            attributes: new HtmlAttributes().Add("aria-current", "page"),
                            action: () => hb.Span(
                                css: "uk-breadcrumb-link",
                                action: () => hb
                                    .Span(
                                        css: "uk-breadcrumb-icon material-symbols-outlined",
                                        attributes: new HtmlAttributes().Add("aria-hidden", "true"),
                                        action: () => hb.Text(text: "delete"))
                                    .Span(
                                        css: "label",
                                        action: () => hb.Text(text: Displays.TrashBox(context: context)))));
                    }
                });
        }

        private static HtmlBuilder SkystarBreadcrumbSeparator(this HtmlBuilder hb)
        {
            return hb.Span(
                css: "separator uk-breadcrumb-separator material-symbols-outlined",
                attributes: new HtmlAttributes().Add("aria-hidden", "true"),
                action: () => hb.Text(text: "chevron_right"));
        }

        public static HtmlBuilder TrashBox(this HtmlBuilder hb, Context context, SiteSettings ss)
        {
            switch (context.Action)
            {
                case "trashbox":
                    return hb.Li(
                        css: "item trashbox",
                        action: () => hb
                            .Span(action: () => hb
                                .Text(text: Displays.TrashBox(context: context))));
                default:
                    return hb;
            }
        }

        public static HtmlBuilder CopyDirectUrlToClipboard(
            this HtmlBuilder hb, Context context, View view)
        {
            return view != null
                ? hb.Div(
                    attributes: new HtmlAttributes()
                        .Id("CopyToClipboards"),
                    action: () => hb
                        .Div(
                    attributes: new HtmlAttributes()
                        .Id("CopyDirectUrlToClipboard")
                        .Class("display-control")
                        .OnClick($"$p.copyDirectUrlToClipboard('{DirectUrl(context: context, view: view)}');"),
                    action: () => hb
                        .Span(css: "ui-icon ui-icon-link")
                        .Text(text: string.Empty)))
                : hb;
        }

        private static string DirectUrl(Context context, View view)
        {
            var queryString = HttpUtility.ParseQueryString(context.Query);
            if (view != null)
            {
                queryString["View"] = view.ToJson();
            }
            var url = Locations.AbsoluteDirectUri(context);
            switch (context.Action)
            {
                case "gridrows":
                    url = url.Replace("gridrows", "index");
                    break;
                default:
                    break;
            }
            var ub = new System.UriBuilder(url)
            {
                Query = queryString.ToString(),
            };
            if (ub.Port == 80 || ub.Port == 443)
            {
                ub.Port = -1;
            }
            return ub.ToString();
        }
    }
}
