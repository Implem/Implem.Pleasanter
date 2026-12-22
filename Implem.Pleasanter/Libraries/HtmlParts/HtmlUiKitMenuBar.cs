using Implem.Pleasanter.Libraries.Html;
using System;
namespace Implem.Pleasanter.Libraries.HtmlParts
{
    public static class HtmlUiKitMenuBar
    {
        public static HtmlBuilder UiMenuBar(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            string ariaLabel = null,
            Action action = null)
        {
            return hb.Div(
                id: id,
                css: Css("Base__MenuBar MenuBar uk-menubar", css),
                attributes: new HtmlAttributes()
                    .Add("role", "menubar")
                    .Add("aria-label", ariaLabel, _using: !string.IsNullOrEmpty(ariaLabel)),
                action: action);
        }

        public static HtmlBuilder UiMenu(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool hasList = true,
            Action title = null,
            Action list = null)
        {
            return hb.Div(
                id: id,
                css: Css("Base__Menu Menu uk-menu", css)
                    + (hasList ? " uk-menu-has-list" : string.Empty),
                attributes: attributes,
                action: () =>
                {
                    hb.Div(
                        css: "Base__Menu--Title uk-menu-title",
                        attributes: new HtmlAttributes()
                            .Add("role", "menuitem")
                            .Add("tabindex", "-1")
                            .Add("aria-haspopup", "menu", _using: hasList)
                            .Add("aria-expanded", "false", _using: hasList),
                        action: title);
                    if (hasList)
                    {
                        list?.Invoke();
                    }
                });
        }

        public static HtmlBuilder UiMenuList(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            Action action = null)
        {
            return hb.Div(
                id: id,
                css: Css("Base__MenuList MenuList uk-menu-list", css),
                attributes: new HtmlAttributes()
                    .Add("role", "menu"),
                action: action);
        }

        public static HtmlBuilder UiMenuItem(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            string style = null,
            Action action = null,
            Action subList = null)
        {
            return hb.Div(
                id: id,
                css: Css("Base__MenuItem MenuItem uk-menu-item", css)
                    + (subList != null ? " uk-menu-item-has-list" : string.Empty),
                attributes: new HtmlAttributes()
                    .Add("role", "none")
                    .Style(style),
                action: () =>
                {
                    action?.Invoke();
                    subList?.Invoke();
                });
        }

        public static HtmlBuilder UiMenuSeparator(this HtmlBuilder hb)
        {
            return hb.Div(
                css: "Base__MenuItem--Separator uk-menu-separator",
                attributes: new HtmlAttributes()
                    .Add("role", "separator"));
        }

        private static string Css(string baseCss, string css)
        {
            return string.IsNullOrEmpty(css)
                ? baseCss
                : $"{baseCss} {css}";
        }
    }
}
