using Implem.DefinitionAccessor;
using Implem.Libraries.Utilities;
using System;
using System.Collections.Generic;
using System.Web;
namespace Implem.Pleasanter.Libraries.Html
{
    public class HtmlAttributes : List<string>
    {
        public HtmlAttributes()
        {
        }

        public HtmlAttributes Add(string name, string value, bool _using = true)
        {
            if (value != null && _using)
            {
                Add(name);
                Add(HttpUtility.HtmlAttributeEncode(value));
            }
            return this;
        }

        public HtmlAttributes Add(Dictionary<string, string> attributes, bool _using = true)
        {
            if (attributes != null && _using)
            {
                attributes.ForEach(attribute =>
                {
                    Add(attribute.Key);
                    Add(HttpUtility.HtmlAttributeEncode(attribute.Value));
                });
            }
            return this;
        }

        public HtmlAttributes Id(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("id");
                Add(HttpUtility.HtmlAttributeEncode(value));
            }
            return this;
        }

        public HtmlAttributes Name(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("name");
                Add(HttpUtility.HtmlAttributeEncode(value));
            }
            return this;
        }

        public HtmlAttributes Class(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("class");
                Add(HttpUtility.HtmlAttributeEncode(value));
            }
            return this;
        }

        public HtmlAttributes Style(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("style");
                Add(HttpUtility.HtmlAttributeEncode(value));
            }
            return this;
        }

        public HtmlAttributes Type(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("type");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes Src(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("src");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes Value(string value, bool _using = true)
        {
            if (value != null && _using)
            {
                Add("value");
                Add(HttpUtility.HtmlEncode(value));
            }
            return this;
        }

        public HtmlAttributes RawValue(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("value");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataMax(decimal value, bool _using = true)
        {
            if (_using)
            {
                Add("data-max");
                Add(value.ToString());
            }
            return this;
        }

        public HtmlAttributes DataMin(decimal value, bool _using = true)
        {
            if (_using)
            {
                Add("data-min");
                Add(value.ToString());
            }
            return this;
        }

        public HtmlAttributes DataStep(decimal value, bool _using = true)
        {
            if (_using)
            {
                Add("data-step");
                Add(value.ToString());
            }
            return this;
        }

        public HtmlAttributes Checked(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("checked");
            }
            return this;
        }

        public HtmlAttributes Selected(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("selected");
                Add("selected");
            }
            return this;
        }

        public HtmlAttributes Multiple(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("multiple");
                Add("multiple");
            }
            return this;
        }

        public HtmlAttributes Action(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("action");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes For(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("for");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes Alt(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("alt");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes Href(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("href");
                Add(HttpUtility.HtmlAttributeEncode(value));
            }
            return this;
        }

        public HtmlAttributes Rel(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("rel");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes Target(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("target");
                Add(value);
                if (value == "_blank")
                {
                    Rel(value: "noopener noreferrer");
                }
            }
            return this;
        }

        public HtmlAttributes Title(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("title");
                Add(HttpUtility.HtmlEncode(value));
            }
            return this;
        }

        public HtmlAttributes Placeholder(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("placeholder");
                Add(HttpUtility.HtmlAttributeEncode(value));
            }
            return this;
        }

        public HtmlAttributes AutoComplete(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("autocomplete");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes AccessKey(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("accesskey");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes Accept(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("accept");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes OnClick(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("onclick");
                Add(HttpUtility.HtmlAttributeEncode(value));
            }
            return this;
        }

        public HtmlAttributes OnDblClick(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("ondblclick");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes OnChange(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("onchange");
                Add(value);
            }
            return this;
        }
        public HtmlAttributes Readonly(bool _using = true)
        {
            if (_using)
            {
                Add("readonly");
                Add("readonly");
            }
            return this;
        }

        public HtmlAttributes Disabled(bool value = false, bool _using = true)
        {
            if (value && _using)
            {
                Add("disabled");
                Add("disabled");
            }
            return this;
        }

        public HtmlAttributes Colspan(int value, bool _using = true)
        {
            if (value != 0 && _using)
            {
                Add("colspan");
                Add(value.ToString());
            }
            return this;
        }

        public HtmlAttributes Rowspan(int value, bool _using = true)
        {
            if (value != 0 && _using)
            {
                Add("rowspan");
                Add(value.ToString());
            }
            return this;
        }

        public HtmlAttributes DateTime(DateTime value, bool _using = true)
        {
            if (value.InRange() && _using)
            {
                Add("datetime");
                Add(value.ToString("s"));
            }
            return this;
        }

        public HtmlAttributes DataId(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-id");
                Add(HttpUtility.HtmlAttributeEncode(value));
            }
            return this;
        }

        public HtmlAttributes DataName(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-name");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataTimeStamp(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-time-stamp");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataType(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-type");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataFunc(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-func");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataAction(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-action");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataMethod(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-method");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataIcon(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-icon");
                Add(HttpUtility.HtmlEncode(value));
            }
            return this;
        }

        public HtmlAttributes DataSelector(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-selector");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataValidations(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-validations");
                Add(HttpUtility.HtmlAttributeEncode(value));
            }
            return this;
        }

        public HtmlAttributes DataValue(string value, bool allowEmpty = false, bool _using = true)
        {
            var hasValue = allowEmpty ? value != null : !value.IsNullOrEmpty();
            if (hasValue && _using)
            {
                Add("data-value");
                Add(HttpUtility.HtmlEncode(value));
            }
            return this;
        }

        public HtmlAttributes DataAlwaysSend(bool value, bool _using = true)
        {
            if (value)
            {
                Add("data-always-send");
                Add("1");
            }
            return this;
        }

        public HtmlAttributes DataWithoutBlank(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("data-without-blank");
                Add("1");
            }
            return this;
        }

        public HtmlAttributes DataFormat(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-format");
                Add(HttpUtility.HtmlAttributeEncode(value));
            }
            return this;
        }

        public HtmlAttributes DataTimepicker(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("data-timepicker");
                Add("1");
            }
            return this;
        }

        public HtmlAttributes DataX(string value, bool _using = true)
        {
            if (value != null && _using)
            {
                Add("data-x");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataY(string value, bool _using = true)
        {
            if (value != null && _using)
            {
                Add("data-y");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataEnter(string value, bool _using = true)
        {
            if (value != null && _using)
            {
                Add("data-enter");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataVer(int value, bool _using = true)
        {
            if (_using)
            {
                Add("data-ver");
                Add(value.ToString());
            }
            return this;
        }

        public HtmlAttributes DataLatest(int value, bool _using = true)
        {
            if (_using)
            {
                Add("data-latest");
                Add(value.ToString());
            }
            return this;
        }

        public HtmlAttributes DataConfirm(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-confirm");
                Add(HttpUtility.HtmlAttributeEncode(value));
            }
            return this;
        }

        public HtmlAttributes DataValidateRequired(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("data-validate-required");
                Add("1");
            }
            return this;
        }

        public HtmlAttributes DataValidateAttachmentsRequired(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("data-validate-attachments-required");
                Add("1");
            }
            return this;
        }

        public HtmlAttributes DataValidateNumber(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("data-validate-number");
                Add("1");
            }
            return this;
        }

        public HtmlAttributes DataValidateMinNumber(decimal value, bool _using = true)
        {
            if (_using)
            {
                Add("data-validate-min-number");
                Add(value.ToString());
            }
            return this;
        }

        public HtmlAttributes DataValidateMaxNumber(decimal value, bool _using = true)
        {
            if (_using)
            {
                Add("data-validate-max-number");
                Add(value.ToString());
            }
            return this;
        }

        public HtmlAttributes DataValidateDate(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("data-validate-date");
                Add("1");
            }
            return this;
        }

        public HtmlAttributes DataValidateEmail(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("data-validate-email");
                Add("1");
            }
            return this;
        }

        public HtmlAttributes DataValidateEqualTo(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-validate-equal-to");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataValidateMaxLength(int value, bool _using = true)
        {
            if (value > 0 && _using)
            {
                Add("data-validate-maxlength");
                Add(value.ToString());
            }
            return this;
        }

        public HtmlAttributes DataValidateRegex(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-validate-regex");
                Add(HttpUtility.HtmlEncode(value));
            }
            return this;
        }

        public HtmlAttributes DataValidateRegexErrorMessage(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-validate-regex-errormessage");
                Add(HttpUtility.HtmlEncode(value));
            }
            return this;
        }

        public HtmlAttributes DataClass(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-class");
                Add(HttpUtility.HtmlAttributeEncode(value));
            }
            return this;
        }

        public HtmlAttributes DataStyle(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-style");
                Add(HttpUtility.HtmlAttributeEncode(value));
            }
            return this;
        }

        public HtmlAttributes DataWidth(int value, bool _using = true)
        {
            if (_using)
            {
                Add("data-width");
                Add(value.ToString());
            }
            return this;
        }

        public HtmlAttributes DataOrder(int? value, bool _using = true)
        {
            if (_using && value >= 0)
            {
                Add("data-order");
                Add(value.ToString());
            }
            return this;
        }

        public HtmlAttributes DataReadOnly(bool value, bool _using = true)
        {
            if (_using && value)
            {
                Add("data-readonly");
                Add("1");
            }
            return this;
        }

        public HtmlAttributes DataSiteId(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-siteid");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataTooltip(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-tooltip");
                Add(HttpUtility.HtmlEncode(value));
            }
            return this;
        }

        public HtmlAttributes DataLang(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-lang");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataViewerType(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("data-viewer-type");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataComment(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("data-comment");
                Add("1");
            }
            return this;
        }

        public HtmlAttributes DataCameraDisabled(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("data-camera-disabled");
                Add("1");
            }
            return this;
        }

        public HtmlAttributes DataSupportUrl(bool value, bool _using = true)
        {
            if (_using && value)
            {
                Add("data-support-url");
                Add(Parameters.General.RecommendUrl1.Params(
                    Parameters.General.PleasanterSource,
                    "enterprise",
                    "smart-design"));
            }
            return this;
        }

        public HtmlAttributes DataHideCurrent(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("data-hide-current");
                Add("1");
            }
            return this;
        }

        public HtmlAttributes Crossorigin(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("crossorigin");
            }
            return this;
        }

        public HtmlAttributes Nonce(string value, bool _using = true)
        {
            if (!value.IsNullOrEmpty() && _using)
            {
                Add("nonce");
                Add(value);
            }
            return this;
        }

        public HtmlAttributes DataScrollable(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("data-scrollable");
                Add("1");
            }
            return this;
        }

        public HtmlAttributes DataCellSticky(bool? value, bool _using = true)
        {
            if (value == true && _using)
            {
                Add("data-cell-sticky");
                Add("1");
            }
            return this;
        }

        public HtmlAttributes DataCellWidth(int? value, bool _using = true)
        {
            if (value != null && value >= 50 && _using)
            {
                Add("data-cell-width");
                Add(value.ToString());
            }
            return this;
        }

        public HtmlAttributes DataCellWordWrap(bool? value, bool _using = true)
        {
            if (value == true && _using)
            {
                Add("data-cell-wordwrap");
                Add("1");
            }
            return this;
        }

        public HtmlAttributes Async(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("async");
                Add(value.ToStr());
            }
            return this;
        }

        public HtmlAttributes Defer(bool value, bool _using = true)
        {
            if (value && _using)
            {
                Add("defer");
                Add(value.ToStr());
            }
            return this;
        }
    }
}