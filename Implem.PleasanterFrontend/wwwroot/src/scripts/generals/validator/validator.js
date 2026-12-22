// リッチテキストの閲覧表示の中身 (richTextEditor.ts の viewerInit が作る .sun-editor-editable の子孫)
// 保存された本文の一部なので、中の入力欄は検証しない
// (ライブラリの ignore と、アプリが規則を足す・外す対象 (outsideRichTextViewer) の両方から除く)
const richTextViewerContents = 'rt-editor .sun-editor-editable *';
// アプリが規則を足す・外す対象から、リッチテキストの閲覧表示の中身を除く
// rules('add')・rules('remove') は ignore を見ないため、対象を選ぶときに必ず通す
const outsideRichTextViewer = function (elements) {
    return $(elements).not(richTextViewerContents);
};
// $p.getControl と同じ項目の欄を、閲覧表示の外から選ぶ
// $p.getControl は ID で 1 つだけ選ぶため、閲覧表示の中に同じ ID の要素が前にあると、そちらを返す
// 返した要素の ID で全件を取り直し、閲覧表示の外の先頭を使う (外に無ければ空)
const getControlOutsideRichTextViewer = function (name) {
    const id = $($p.getControl(name)).attr('id');
    return id === undefined
        ? $()
        : outsideRichTextViewer(document.querySelectorAll('#' + CSS.escape(id))).first();
};
// 比べる相手 (equalTo) は、要素の ID の形 (#ID) に限る
// サーバ側の Validators.IsElementIdSelector と同じ定義
const elementIdSelectorPattern = /^#[A-Za-z0-9_-]+$/;

// 検証は、どの入口 (validate() の引数なし・valid() など) で作られても、この既定を引き継ぐ
// メッセージは文字として表示する
$.validator.setDefaults({
    escapeHtml: true,
    ignore: [$.validator.defaults.ignore, richTextViewerContents].join(', ')
});

// $p.display の文言は HTML の文字参照を含むため、文字に戻してから検証のメッセージに使う
const displayText = function (id) {
    return new DOMParser().parseFromString($p.display(id), 'text/html').documentElement.textContent;
};

$(function () {
    $.validator.addMethod('c_attachments_required', function (value, element) {
        var $control = $('[id="' + $(element).data('name') + '.items"]');
        return $control.find('.control-attachments-item:not(.preparation-delete)').length > 0;
    });
    $.validator.addMethod('c_num', function (value, element) {
        const lang = $('#Language').val();
        return this.optional(element) || $p.parseCurrencyString(value, lang) !== null;
    });
    $.validator.addMethod('c_min_num', function (value, element, params) {
        if (this.optional(element)) return true;
        const lang = $('#Language').val();
        const num = $p.parseCurrencyString(value, lang);
        if (num === null) return false;
        return num >= parseFloat(params);
    });
    $.validator.addMethod('c_max_num', function (value, element, params) {
        if (this.optional(element)) return true;
        const lang = $('#Language').val();
        const num = $p.parseCurrencyString(value, lang);
        if (num === null) return false;
        return num <= parseFloat(params);
    });
    $.validator.addMethod('c_regex', function (value, element, params) {
        try {
            return this.optional(element) || new RegExp(params).test(value);
        } catch (e) {
            return false;
        }
    });
    $.validator.addMethod('maxlength', function (value, element, params) {
        try {
            if ($('#data-validation-maxlength-type').val() === 'Regex') {
                return (
                    value.length +
                        value.replace(
                            new RegExp(
                                '[' + $('#data-validation-maxlength-regex').val() + ']',
                                'g'
                            ),
                            ''
                        ).length <=
                    parseFloat(params)
                );
            } else {
                return value.length <= parseFloat(params);
            }
        } catch (e) {
            return false;
        }
    });

    $p.setValidationError = function ($form) {
        $form.find('.ui-tabs li').each(function () {
            $('.control-markdown.error').each(function () {
                var markdownField = $(this).get(0).closest('markdown-field');
                if (markdownField && !$(this).is(':visible')) {
                    markdownField.showEditor();
                }
            });
            var $control = $('#' + $(this).attr('aria-controls')).find(
                'input.error:first:not(.search)'
            );
            if ($control.length === 1) {
                $(this).closest('.ui-tabs').tabs('option', 'active', $(this).index());
                $control.focus();
            }
        });
    };

    $p.formValidate = function ($form, $control) {
        outsideRichTextViewer($form.find('input, select, textarea')).each(function () {
            // SunEditor 関連要素は即スキップ
            if ($(this).is('[class^="se-"]')) return;
            // type 属性のない input もスキップ
            if (this.tagName.toLowerCase() === 'input' && !$(this).attr('type')) return;
            // フォームに属していない or バリデーション未初期化もスキップ
            if (!this.form || !$(this.form).data('validator')) return;

            $(this).rules('remove');
        });
        if (!$control.data('validations') || $control.hasClass('merge-validations')) {
            $p.applyValidator();
        }
        if ($control.data('validations')) {
            $.each($control.data('validations'), function (i, validation) {
                var $target = getControlOutsideRichTextViewer(validation.ColumnName);
                if (validation.Required) {
                    if ($target.hasClass('control-attachments')) {
                        $target.rules('add', {
                            c_attachments_required: true
                        });
                    } else {
                        $target.rules('add', {
                            required: true
                        });
                    }
                }
                if (validation.ClientRegexValidation) {
                    $target.rules('add', {
                        c_regex: validation.ClientRegexValidation,
                        messages: { c_regex: validation.RegexValidationMessage }
                    });
                }
                if (validation.Min != undefined) {
                    $target.rules('add', {
                        c_min_num: validation.Min
                    });
                }
                if (validation.Max != undefined) {
                    $target.rules('add', {
                        c_max_num: validation.Max
                    });
                }
            });
        }
        $form.validate({
            errorPlacement: function (error, element) {
                // 複数選択の分類項目に対応するためエラー表示の位置をフィールドの最下段に移動する
                element.closest('.container-normal').append(error);
            }
        });
    };

    $p.parseCurrencyString = function (input, lang) {
        if (!input || input.trim() === '') return 0;
        const raw = input.trim();
        let format;
        switch (lang) {
            case 'en':
            case 'zh_tw':
                // en-US / zh-TW: -$1,000,000.00 または $1,000,000.00
                format = {
                    currencyRegex: /\$/,
                    mainPattern: /^-?\s?(\$\s?)?[0-9][0-9,]*(\.[0-9]+)?$/,
                    bannedPatterns: [
                        /\$\$/,
                        /,,/,
                        /,$/,
                        /\.[0-9]*,/,
                        /\$-/,
                        /[0-9]\s*\$/,
                        /^[.,]/,
                        /[.,]\s*$/,
                        /\$.*\$/,
                        /[^0-9$,\\.\-\s]/
                    ]
                };
                break;
            case 'zh':
            case 'ja':
                // zh-CN / ja-JP: -¥1,000,000.00 または ¥1,000,000.00
                format = {
                    currencyRegex: /[¥\\￥]/,
                    mainPattern: /^-?\s?([¥\\￥])?[0-9][0-9,]*(\.[0-9]+)?$/,
                    bannedPatterns: [
                        /,,/,
                        /,$/,
                        /\.[0-9]*,/,
                        /^\s*[¥\\￥]-/,
                        /[0-9]\s*[¥\\￥]$/,
                        /^\./
                    ]
                };
                break;
            case 'es':
            case 'de':
                format = {
                    currencyRegex: /[€]/,
                    mainPattern: /^-?\s?[0-9][0-9.,]*(\s?€)?$/,
                    bannedPatterns: [
                        /\.{2,}/,
                        /,{2,}/,
                        /,[0-9]*\./,
                        /[€].*[€]/,
                        /^[,\\.]/,
                        /\s\d/,
                        /[.,]\s*€/,
                        /[.,]\s*$/,
                        /^€/
                    ]
                };
                break;
            case 'ko':
                format = {
                    currencyRegex: /₩/,
                    mainPattern: /^-?\s?(₩\s?)?[0-9][0-9,]*(\.[0-9]+)?$/,
                    bannedPatterns: [
                        /₩₩/,
                        /,,/,
                        /,$/,
                        /\.[0-9]*,/,
                        /₩-/,
                        /[0-9]\s*₩/,
                        /^[.,]/,
                        /[.,]\s*$/,
                        /[₩].*[₩]/,
                        /[^0-9₩,.\-\s]/
                    ]
                };
                break;
            case 'vn':
                format = {
                    currencyRegex: /[₫]/,
                    mainPattern: /^-?\s?[0-9][0-9.,]*(\s?₫)?$/,
                    bannedPatterns: [
                        /\.{2,}/,
                        /,{2,}/,
                        /,[0-9]*\./,
                        /[₫].*[₫]/,
                        /^[,\\.]/,
                        /\s\d/,
                        /[.,]\s*₫/,
                        /[.,]\s*$/,
                        /^₫/
                    ]
                };
                break;
            default:
                return null;
        }
        if (!format.mainPattern.test(raw)) return null;
        for (let i = 0; i < format.bannedPatterns.length; i++) {
            if (format.bannedPatterns[i].test(raw)) {
                return null;
            }
        }
        let normalized = raw.replace(format.currencyRegex, '').replace(/\s/g, '');
        if (lang === 'de' || lang === 'es' || lang === 'vn') {
            // ドットは千区切りなので除去、カンマを小数点に
            normalized = normalized.replace(/\./g, '').replace(/,/g, '.');
        } else {
            // 英語・日本語・中国語・韓国語: カンマ除去、小数点ドットは残す
            normalized = normalized.replace(/,/g, '');
        }
        const num = parseFloat(normalized);
        if (isNaN(num)) return null;
        return num; // 符号は parseFloat が処理するので再適用しない
    };

    $p.applyValidator();
});
$p.applyValidator = function () {
    $.extend($.validator.messages, {
        required: displayText('ValidateRequired'),
        c_attachments_required: displayText('ValidateRequired'),
        c_num: displayText('ValidateNumber'),
        c_min_num: displayText('ValidateMinNumber'),
        c_max_num: displayText('ValidateMaxNumber'),
        c_regex: displayText('ValidationFormat'),
        date: displayText('ValidateDate'),
        email: displayText('ValidateEmail'),
        equalTo: displayText('ValidateEqualTo'),
        maxlength: displayText('ValidateMaxLength'),
        url: displayText('ValidationFormat'),
        number: displayText('ValidationFormat'),
        digits: displayText('ValidationFormat'),
        creditcard: displayText('ValidationFormat'),
        minlength: displayText('ValidationFormat'),
        rangelength: displayText('ValidationFormat'),
        range: displayText('ValidationFormat'),
        max: displayText('ValidationFormat'),
        min: displayText('ValidationFormat')
    });
    $('form').each(function () {
        $(this).validate({
            // SunEditor 関連要素とリッチテキストの閲覧表示の中身は除外
            ignore: ['[class^="se-"]', richTextViewerContents].join(', '),
            errorPlacement: function (error, element) {
                // 複数選択の分類項目に対応するためエラー表示の位置をフィールドの最下段に移動する
                element.closest('.container-normal').append(error);
            }
        });
    });
    outsideRichTextViewer('[data-validate-required="1"]').each(function () {
        $(this).rules('add', { required: true });
    });
    outsideRichTextViewer('[data-validate-attachments-required="1"]').each(function () {
        $(this).rules('add', { c_attachments_required: true });
    });
    outsideRichTextViewer('[data-validate-number="1"]').each(function () {
        $(this).rules('add', { c_num: true });
    });
    outsideRichTextViewer('[data-validate-min-number]').each(function () {
        $(this).rules('add', { c_min_num: $(this).attr('data-validate-min-number') });
    });
    outsideRichTextViewer('[data-validate-max-number]').each(function () {
        $(this).rules('add', { c_max_num: $(this).attr('data-validate-max-number') });
    });
    outsideRichTextViewer('[data-validate-date="1"]').each(function () {
        $(this).rules('add', { date: true });
    });
    outsideRichTextViewer('[data-validate-email="1"]').each(function () {
        $(this).rules('add', { email: true });
    });
    outsideRichTextViewer('[data-validate-equal-to]').each(function () {
        const target = $(this).attr('data-validate-equal-to');
        if (!elementIdSelectorPattern.test(target)) return;
        $(this).rules('add', { equalTo: target });
    });
    outsideRichTextViewer('[data-validate-maxlength]').each(function () {
        $(this).rules('add', {
            maxlength: $(this).attr('data-validate-maxlength'),
            messages: {
                maxlength: displayText('ValidateMaxLength').replace(
                    '{0}',
                    $(this).attr('data-validate-maxlength')
                )
            }
        });
    });
    outsideRichTextViewer('[data-validate-regex]').each(function () {
        $(this).rules('add', {
            c_regex: $(this).attr('data-validate-regex'),
            messages: { c_regex: $(this).attr('data-validate-regex-errormessage') }
        });
    });
};
