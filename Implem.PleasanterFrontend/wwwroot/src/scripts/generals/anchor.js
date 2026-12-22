$p.toggleAnchor = function ($control) {
    if ($control.is(':visible')) {
        $p.toggleInput($control, false);
    } else {
        $p.toggleInput($control, true);
        $($control).focus();
    }
};

$p.toggleInput = function ($control, edit) {
    var id = $control.attr('id');
    if ($('[id="' + id + '.editor"]').length !== 0) {
        $('[id="' + id + '.viewer"]').toggle(!edit);
        $('[id="' + id + '"]').toggle(edit);
    }
};

// リンクとして出すリンク先の判定。HtmlAnchors.cs の IsBlocked と同じ規則にそろえる。
// ブラウザが URL を読むときと同じ順で整えてから、先頭のスキームを見る。
// 参照を 1 回だけ戻す → 途中のタブと改行を除く → 前後の空白と制御文字を除く → スキームを小文字で比べる。
const blockedAnchorSchemes = ['javascript', 'vbscript', 'data'];
export const isBlockedAnchorHref = function (href) {
    if (!href) return false;
    let url = String(href).replace(
        /&#(?:[xX]([0-9a-fA-F]+)|([0-9]+));?|&(colon|Tab|NewLine);/g,
        function (match, hex, dec, name) {
            if (name === 'colon') return ':';
            if (name === 'Tab') return '\t';
            if (name === 'NewLine') return '\n';
            const digits = (hex !== undefined ? hex : dec).replace(/^0+/, '');
            if (digits.length > 7) return '�';
            const codePoint =
                digits.length === 0 ? 0 : parseInt(digits, hex !== undefined ? 16 : 10);
            return codePoint > 0 &&
                codePoint <= 0x10ffff &&
                (codePoint < 0xd800 || codePoint > 0xdfff)
                ? String.fromCodePoint(codePoint)
                : '�';
        }
    );
    url = url.replace(/[\t\n\r]/g, '');
    let start = 0;
    let end = url.length;
    while (start < end && url.charCodeAt(start) <= 0x20) start++;
    while (end > start && url.charCodeAt(end - 1) <= 0x20) end--;
    url = url.slice(start, end);
    const match = /^([a-zA-Z][a-zA-Z0-9+.-]*):/.exec(url);
    return match !== null && blockedAnchorSchemes.indexOf(match[1].toLowerCase()) >= 0;
};

$p.showAnchorViewer = function ($control) {
    var $viewer = $('[id="' + $control.attr('id') + '.viewer"]');
    if ($viewer.length === 1) {
        var anchorTag = $viewer.children('a')[0];
        var anchorFormat = $viewer.attr('data-format');
        const href = anchorFormat.replace('{Value}', $control.val());
        if (isBlockedAnchorHref(href)) {
            anchorTag.removeAttribute('href');
        } else {
            anchorTag.href = href;
        }
        anchorTag.text = $control.val();
        $p.toggleInput($control, false);
    }
};
