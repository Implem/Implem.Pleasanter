// @vitest-environment happy-dom
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';
import $ from 'jquery';

// @ts-expect-error anchor.js は型宣言を持たない
import { isBlockedAnchorHref } from './anchor.js';

/**
 * リンクの列のリンク先の判定(isBlockedAnchorHref)と、値を変えたときのリンクの書き換え(showAnchorViewer)の単体テスト。
 * isBlockedAnchorHref の表は HtmlAnchorsTest.cs の IsBlocked の表と同じにする(片方を変えたら、もう片方も変える)。
 */

type AnchorHost = { showAnchorViewer: ($control: JQuery) => void };

const $p = (globalThis as unknown as { $p: AnchorHost }).$p;

describe('isBlockedAnchorHref', () => {
    it.each([
        ['javascript:window.__x=1', true],
        ['JavaScript:window.__x=1', true],
        ['JAVASCRIPT:window.__x=1', true],
        [' javascript:window.__x=1', true],
        ['\u0001javascript:window.__x=1', true],
        ['\u0000\u001fjavascript:x', true],
        ['java\tscript:window.__x=1', true],
        ['java\nscript:window.__x=1', true],
        ['java\rscript:x', true],
        ['&#106;avascript:window.__x=1', true],
        ['&#x6A;avascript:window.__x=1', true],
        ['&#X6a;avascript:x', true],
        ['&#106avascript:x', true],
        ['&#0000000106;avascript:x', true],
        ['javascript&colon;window.__x=1', true],
        ['java&Tab;script:x', true],
        ['java&NewLine;script:x', true],
        ['&#32;javascript:x', true],
        ['vbscript:msgbox(1)', true],
        ['VBScript:x', true],
        ['data:text/html,<script>window.__x=1</script>', true],
        ['DATA:text/html,x', true],
        ['javascript&#58;x', true],
        ['javascript&#x3A//x', true],
        ['&#9;javascript:x', true],
        ['&#x0000000000000020;javascript:x', true],
        ['&#0000032;javascript:x', true],
        ['&#0;javascript:x', false],
        ['&#;javascript:x', false],
        ['&#x;javascript:x', false],
        ['&#x6Aavascript:x', false],
        ['&#1114111;javascript:x', false],
        ['&#1114112;javascript:x', false],
        ['&#x110000;javascript:x', false],
        ['&#10000032;javascript:x', false],
        ['&#99999999999999999999;javascript:x', false],
        ['&#xD7FF;javascript:x', false],
        ['&#xD800;javascript:x', false],
        ['&#xDFFF;javascript:x', false],
        ['&#xE000;javascript:x', false],
        ['%6Aavascript:window.__x=1', false],
        ['javascript%3Awindow.__x=1', false],
        ['&amp;#106;avascript:x', false],
        ['http://example.invalid/a', false],
        ['https://example.invalid/search?q=a&b=c', false],
        ['mailto:a@example.invalid', false],
        ['tel:0312345678', false],
        ['/items/1', false],
        ['../x', false],
        ['?q=1', false],
        ['#top', false],
        ['file://server/share/a.txt', false],
        ['msteams:/l/chat/0/0', false],
        ['notes://server/db.nsf', false],
        ['https://例え.jp/パス?q=日本語', false],
        ['a:b', false],
        ['12:30', false],
        ['', false],
        [null, false],
        ['javascriptx', false],
        ['xjavascript:y', false]
    ])('%j → %s', (href, expected) => {
        expect(isBlockedAnchorHref(href)).toBe(expected);
    });
});

describe('$p.showAnchorViewer', () => {
    beforeEach(() => {
        vi.stubGlobal('$', $);
        document.body.innerHTML =
            '<div id="Results_ClassA.viewer" data-format="{Value}">' +
            '<a href="https://example.invalid/first">https://example.invalid/first</a>' +
            '</div>' +
            '<input id="Results_ClassA" type="text">';
    });

    afterEach(() => {
        vi.unstubAllGlobals();
        document.body.innerHTML = '';
    });

    const show = (value: string) => {
        const $control = $('#Results_ClassA');
        $control.val(value);
        $p.showAnchorViewer($control);
        return document.querySelector('a') as HTMLAnchorElement;
    };

    it('止めるスキームになったら href を外し、ふつうの値に戻したら href を付け直す', () => {
        const blocked = show('javascript:alert(1)');
        expect(blocked.hasAttribute('href')).toBe(false);
        expect(blocked.textContent).toBe('javascript:alert(1)');

        const restored = show('https://example.invalid/second');
        expect(restored.getAttribute('href')).toBe('https://example.invalid/second');
        expect(restored.textContent).toBe('https://example.invalid/second');
    });

    it('AnchorFormat に値を入れたリンク先の全体で判定する', () => {
        document.querySelector('div')?.setAttribute('data-format', 'java{Value}');
        const blocked = show('script:alert(1)');
        expect(blocked.hasAttribute('href')).toBe(false);
        expect(blocked.textContent).toBe('script:alert(1)');
    });
});
