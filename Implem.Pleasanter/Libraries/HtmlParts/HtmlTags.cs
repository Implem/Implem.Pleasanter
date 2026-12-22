using Implem.DefinitionAccessor;
using Implem.Pleasanter.Libraries.Html;
using Implem.Pleasanter.Libraries.Resources;
using System;
namespace Implem.Pleasanter.Libraries.HtmlParts
{
    public static class HtmlTags
    {
        public static HtmlBuilder Html(
            this HtmlBuilder hb,
            string lang,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "html",
                    attributes: (attributes ?? new HtmlAttributes()).Add("lang", lang),
                    action: action)
                : hb;
        }

        public static HtmlBuilder Head(
            this HtmlBuilder hb,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "head",
                    action: action)
                : hb;
        }

        public static HtmlBuilder Meta(
            this HtmlBuilder hb,
            string httpEquiv = null,
            string content = null,
            string charset = null,
            string name = null,
            bool _using = true)
        {
            return _using
                ? hb.Append(
                    tag: "meta",
                    closeLevel: 1,
                    attributes: new HtmlAttributes()
                        .Add("http-equiv", httpEquiv)
                        .Add("content", content)
                        .Add("charset", charset)
                        .Add("name", name))
                : hb;
        }

        public static HtmlBuilder Link(
            this HtmlBuilder hb,
            string href = null,
            string rel = null,
            bool _using = true,
            bool crossorigin =false)
        {
            return _using
                ? hb.Append(
                    tag: "link",
                    closeLevel: 1,
                    attributes: new HtmlAttributes()
                        .Href(href)
                        .Rel(rel)
                        .Crossorigin(crossorigin))
                : hb;
        }

        public static HtmlBuilder Title(
            this HtmlBuilder hb,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "title",
                    action: action)
                : hb;
        }

        public static HtmlBuilder Body(
            this HtmlBuilder hb,
            string style,
            string id = null,
            string css = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "body",
                    id: id,
                    css: css,
                    attributes: new HtmlAttributes()
                        .Id(id)
                        .Add("style", style),
                    action: action)
                : hb;
        }

        public static HtmlBuilder Header(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "header",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Footer(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "footer",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Nav(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "nav",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Table(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "table",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Caption(
            this HtmlBuilder hb,
            string caption,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true)
        {
            return _using
                ? hb.Append(
                    tag: "caption",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: () => hb
                        .Text(text: caption))
                : hb;
        }

        public static HtmlBuilder Caption(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "caption",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder THead(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "thead",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder TBody(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "tbody",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Th(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "th",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Tr(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "tr",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Td(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "td",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder H(
            this HtmlBuilder hb,
            int number,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "h" + number,
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Section(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "section",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Div(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "div",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder P(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "p",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Pre(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "pre",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Label(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "label",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Input(
            this HtmlBuilder hb,
            string id = null,
            string name = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true)
        {
            return _using
                ? hb.Append(
                    tag: "input",
                    closeLevel: 1,
                    attributes: (attributes ?? new HtmlAttributes())
                        .Id(id)
                        .Name(name)
                        .Class(css))
                : hb;
        }

        public static HtmlBuilder TextArea(
            this HtmlBuilder hb,
            string id = null,
            string name = null,
            string css = null,
            string placeholder = null,
            HtmlAttributes attributes = null,
            bool disabled = false,
            bool _using = true,
            string text = null)
        {
            return _using
                ? hb.Append(
                    tag: "textarea",
                    attributes: (attributes ?? new HtmlAttributes())
                        .Id(id)
                        .Name(name)
                        .Class(css)
                        .Disabled(disabled)
                        .Placeholder(placeholder),
                    action: () => hb
                        .Text(text: "\n" + text))
                : hb;
        }

        public static HtmlBuilder Button(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "button",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Select(
            this HtmlBuilder hb,
            string id = null,
            string name = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "select",
                    attributes: (attributes ?? new HtmlAttributes())
                        .Id(id)
                        .Name(name)
                        .Class(css),
                    action: action)
                : hb;
        }

        public static HtmlBuilder Option(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "option",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Span(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "span",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Em(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "em",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Ul(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "ul",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Ol(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "ol",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder Li(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "li",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder A(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            string href = null,
            string target = null,
            string dataTooltip = null,
            HtmlAttributes attributes = null,
            string text = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "a",
                    id: id,
                    css: css,
                    attributes: (attributes ?? new HtmlAttributes())
                        .Id(id)
                        .Class(css)
                        .Href(href)
                        .DataTooltip(dataTooltip)
                        .Target(target),
                    action: action != null
                        ? action
                        : () => hb.Text(text))
                : hb;
        }

        public static HtmlBuilder Form(
            this HtmlBuilder hb,
            HtmlAttributes attributes,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "form",
                    attributes: attributes.AutoComplete(
                        "off",
                        Parameters.General.DisableAutoComplete),
                    action: action)
                : hb;
        }

        public static HtmlBuilder Time(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "time",
                    id: id,
                    css: css,
                    attributes: attributes,
                    action: action)
                : hb;
        }

        public static HtmlBuilder FieldSet(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            string legendText = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "fieldset",
                    id: id,
                    css: Css.Class("fieldset cf", css),
                    attributes: attributes,
                    action: () =>
                    {
                        if (legendText != string.Empty)
                        {
                            hb.Append(
                                tag: "legend",
                                id: null,
                                css: "legend",
                                attributes: null,
                                action: () => hb.Text(legendText));
                        }
                        action?.Invoke();
                    })
                : hb;
        }

        public static HtmlBuilder Img(
            this HtmlBuilder hb,
            string id = null,
            string alt = "image",
            string css = null,
            string src = null,
            bool _using = true)
        {
            return _using
                ? hb.Append(
                    tag: "img",
                    attributes: new HtmlAttributes()
                        .Id(id)
                        .Alt(alt)
                        .Class(css)
                        .Src(src),
                    closeLevel: 1)
                : hb;
        }

        public static HtmlBuilder Video(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            bool _using = true)
        {
            return _using
                ? hb.Append(
                    tag: "video",
                    attributes: new HtmlAttributes()
                        .Id(id)
                        .Class(css),
                    action: () => hb
                        .Raw(text: string.Empty))
                : hb;
        }

        public static HtmlBuilder Canvas(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            bool _using = true)
        {
            return _using
                ? hb.Append(
                    tag: "canvas",
                    attributes: new HtmlAttributes()
                        .Id(id)
                        .Class(css),
                    action: () => hb
                        .Raw(text: string.Empty))
                : hb;
        }

        public static HtmlBuilder Style(
            this HtmlBuilder hb,
            string src = null,
            string type = null,
            string style = null,
            bool _using = true)
        {
            return _using
                ? hb.Append(
                    tag: "style",
                    attributes: new HtmlAttributes()
                        .Src(src)
                        .Type(type),
                    action: () => hb
                        .Raw(text: style))
                : hb;
        }

        public static HtmlBuilder HeadLink(
            this HtmlBuilder hb,
            string src = null,
            string type = null,
            bool _using = true)
        {
            return _using
                ? hb.Append(
                    tag: "style",
                    attributes: new HtmlAttributes()
                        .Src(src)
                        .Type(type))
                : hb;
        }

        public static HtmlBuilder Script(
            this HtmlBuilder hb,
            string id = null,
            string src = null,
            string script = null,
            bool _using = true,
            string type = null,
            bool crossorigin = false,
            string nonce = null,
            bool async = false,
            bool defer = false)
        {
            return _using
                ? hb.Append(
                    tag: "script",
                    id: id,
                    css: null,
                    attributes: new HtmlAttributes()
                        .Src(src)
                        .Type(type)
                        .Nonce(nonce)
                        .Crossorigin(crossorigin)
                        .Async(async)
                        .Defer(defer),
                    action: () => hb
                        .Raw(text: script))
                : hb;
        }

        public static HtmlBuilder DateField(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "date-field",
                    id: id,
                    css: css,
                    attributes: (attributes ?? new HtmlAttributes())
                        .Id(id)
                        .Class(css)
                        .DataHideCurrent(Parameters.General.HideCurrentTimeIcon),
                    action: action)
                : hb;
        }

        public static HtmlBuilder MarkdownField(
            this HtmlBuilder hb,
            HtmlAttributes attributes = null,
            string text = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "markdown-field",
                    attributes: (attributes ?? new HtmlAttributes()),
                    action: action)
                : hb;
        }

        public static HtmlBuilder CodeEditor(
            this HtmlBuilder hb,
            HtmlAttributes attributes = null,
            string text = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "code-editor",
                    attributes: (attributes ?? new HtmlAttributes()),
                    action: action)
                : hb;
        }

        public static HtmlBuilder RichTextEditor(
            this HtmlBuilder hb,
            HtmlAttributes attributes = null,
            string text = null,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "rt-editor",
                    attributes: (attributes ?? new HtmlAttributes()),
                    action: action)
                : hb;
        }

        public static HtmlBuilder SmartDesignLink(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            string text = null,
            bool _using = true,
            Action action = null)
        {
            var showable = !Parameters.DisableAds()
                && (!Parameters.CommercialLicense() || Parameters.Service.Demo);
            return _using
                ? hb.Append(
                    tag: "smart-design-link",
                    id: id,
                    css: css,
                    attributes: (attributes ?? new HtmlAttributes())
                        .Id(id)
                        .Class(css)
                        .DataSupportUrl(showable),
                    action: action != null
                        ? action
                        : () => hb.Text(text))
                : hb;
        }

        public static HtmlBuilder GridContainer(
            this HtmlBuilder hb,
            string id = null,
            string css = null,
            HtmlAttributes attributes = null,
            bool scrollable = false,
            bool _using = true,
            Action action = null)
        {
            return _using
                ? hb.Append(
                    tag: "grid-container",
                    id: id,
                    css: css,
                    attributes: (attributes ?? new HtmlAttributes())
                        .DataScrollable(scrollable),
                    action: action)
                : hb;
        }

    }
}