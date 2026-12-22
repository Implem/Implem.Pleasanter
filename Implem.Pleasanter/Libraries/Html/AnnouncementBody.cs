using AngleSharp;
using AngleSharp.Dom;
using Ganss.Xss;
using Implem.Libraries.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
namespace Implem.Pleasanter.Libraries.Html
{
    public static class AnnouncementBody
    {
        public static readonly IReadOnlyList<string> RemovedTags = new[]
        {
            "button",
            "datalist",
            "fieldset",
            "form",
            "input",
            "keygen",
            "label",
            "legend",
            "meter",
            "optgroup",
            "option",
            "output",
            "progress",
            "select",
            "textarea"
        };

        public static readonly IReadOnlyList<string> RemovedAttributes = new[]
        {
            "action"
        };

        public static readonly IReadOnlyList<string> AddedAttributes = new[]
        {
            "class",
            "data-id"
        };

        public static readonly IReadOnlyList<string> RemovedClasses = new[]
        {
            "main-form",
            "tab-container"
        };

        public static readonly IReadOnlyList<string> AllowedSchemes = new[]
        {
            "http",
            "https",
            "mailto"
        };

        private static readonly Regex AttachmentPath = new Regex(
            pattern: @"^(?:/[0-9A-Za-z_\-]+)*/binaries/[0-9A-Za-z]+/show(?:\?[0-9A-Za-z=&_\-]*)?$",
            options: RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex AbsoluteUrl = new Regex(
            pattern: @"^https?://(?<authority>[0-9A-Za-z.\-]+(?::[0-9]+)?)(?<path>/.*)$",
            options: RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex CssUrl = new Regex(
            pattern: @"url\(\s*(?:""(?<url>[^""]*)""|'(?<url>[^']*)'|(?<url>[^)\s""']*))\s*\)",
            options: RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex CssUnsafe = new Regex(
            pattern: @"\\|image-set\s*\(|\bimage\s*\(|\bsrc\s*\(",
            options: RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly HtmlSanitizer Sanitizer = CreateSanitizer();

        private static HtmlSanitizer CreateSanitizer()
        {
            var sanitizer = new HtmlSanitizer(Options());
            sanitizer.PostProcessNode += static (_, e) => RemoveDisallowedValues(element: e.Node as IElement);
            return sanitizer;
        }

        private static void RemoveDisallowedValues(IElement element)
        {
            if (element == null)
            {
                return;
            }
            var removedClasses = RemovedClasses
                .Where(name => element.ClassList.Contains(name))
                .ToArray();
            if (removedClasses.Any())
            {
                element.ClassList.Remove(removedClasses);
                if (element.ClassList.Length == 0)
                {
                    element.RemoveAttribute("class");
                }
            }
            if (element.HasAttribute("data-id")
                && !IsDigits(element.GetAttribute("data-id")))
            {
                element.RemoveAttribute("data-id");
            }
        }

        private static bool IsDigits(string value)
        {
            return !value.IsNullOrEmpty()
                && value.All(static c => c >= '0' && c <= '9');
        }

        private static void RemoveRequestUrls(IElement body, Uri server)
        {
            foreach (var element in body.QuerySelectorAll("[src]"))
            {
                if (!IsAttachmentUrl(
                    url: element.GetAttribute("src"),
                    server: server))
                {
                    element.RemoveAttribute("src");
                }
            }
            foreach (var element in body.QuerySelectorAll("[style]"))
            {
                if (!IsAllowedStyle(
                    style: element.GetAttribute("style"),
                    server: server))
                {
                    element.RemoveAttribute("style");
                }
            }
        }

        private static bool IsAllowedStyle(string style, Uri server)
        {
            if (style.IsNullOrEmpty())
            {
                return true;
            }
            if (CssUnsafe.IsMatch(style))
            {
                return false;
            }
            var matches = CssUrl.Matches(style);
            var count = Regex.Matches(
                input: style,
                pattern: @"url\(",
                options: RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).Count;
            return matches.Count == count
                && matches.All(match => IsAttachmentUrl(
                    url: match.Groups["url"].Value,
                    server: server));
        }

        private static bool IsAttachmentUrl(string url, Uri server)
        {
            var value = url?.Trim();
            if (value.IsNullOrEmpty())
            {
                return false;
            }
            if (AttachmentPath.IsMatch(value))
            {
                return true;
            }
            var match = AbsoluteUrl.Match(value);
            return match.Success
                && server != null
                && AttachmentPath.IsMatch(match.Groups["path"].Value)
                && Uri.TryCreate(value, UriKind.Absolute, out var uri)
                && uri.Host.Equals(server.Host, StringComparison.OrdinalIgnoreCase)
                && uri.Port == server.Port;
        }

        public static HtmlSanitizerOptions Options()
        {
            return new HtmlSanitizerOptions
            {
                AllowedTags = new HashSet<string>(
                    HtmlSanitizerDefaults.AllowedTags.Except(
                        RemovedTags,
                        StringComparer.OrdinalIgnoreCase),
                    StringComparer.OrdinalIgnoreCase),
                AllowedAttributes = new HashSet<string>(
                    HtmlSanitizerDefaults.AllowedAttributes
                        .Except(RemovedAttributes, StringComparer.OrdinalIgnoreCase)
                        .Concat(AddedAttributes),
                    StringComparer.OrdinalIgnoreCase),
                AllowedSchemes = new HashSet<string>(
                    AnnouncementBody.AllowedSchemes,
                    StringComparer.OrdinalIgnoreCase),
                AllowedCssProperties = new HashSet<string>(
                    HtmlSanitizerDefaults.AllowedCssProperties,
                    StringComparer.OrdinalIgnoreCase)
            };
        }

        public static string RemoveScripts(string html, string server)
        {
            if (html.IsNullOrEmpty())
            {
                return html;
            }
            using var dom = Sanitizer.SanitizeDom(html);
            if (dom.Body == null)
            {
                return string.Empty;
            }
            RemoveRequestUrls(
                body: dom.Body,
                server: Uri.TryCreate(server, UriKind.Absolute, out var serverUri)
                    ? serverUri
                    : null);
            return dom.Body.ChildNodes.ToHtml(Sanitizer.OutputFormatter);
        }
    }
}
