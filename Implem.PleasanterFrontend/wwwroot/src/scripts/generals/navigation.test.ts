// @vitest-environment happy-dom
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';

// setupFiles が用意した $p に、transition が載る
import './navigation.js';

/**
 * $p.transition の単体テスト。
 * 実際のページ遷移は起こさず、location を差し替えて href に入った値だけを見る。
 */

const initialHref = 'http://localhost/items/1/index';

type TransitionHost = { transition: (url?: string) => void };

const $p = (globalThis as unknown as { $p: TransitionHost }).$p;
let fakeLocation: { href: unknown };

beforeEach(() => {
    fakeLocation = { href: initialHref };
    vi.stubGlobal('location', fakeLocation);
});

afterEach(() => {
    vi.unstubAllGlobals();
});

describe('$p.transition', () => {
    it.each([
        ['小文字', 'javascript:void 0'],
        ['大文字小文字の混在', 'JavaScript:void 0'],
        ['前に空白', '  javascript:void 0'],
        ['前に制御文字', '\u0001javascript:void 0'],
        ['途中にタブ', 'java\tscript:void 0'],
        ['途中に改行', 'java\r\nscript:void 0'],
        ['文字の参照', '&#106;avascript&colon;void 0'],
        ['vbscript', 'VBScript:void 0'],
        ['data', 'data:text/plain,a']
    ])('リンクにしないスキームの URL には移らない: %s', (_label, url) => {
        $p.transition(url);
        expect(fakeLocation.href).toBe(initialHref);
    });

    it.each([
        ['相対パス', 'items/2/edit'],
        ['/ で始まる', '/items/2/edit'],
        ['? だけ', '?View=1'],
        ['# だけ', '#top'],
        ['https', 'https://example.com/a'],
        ['http', 'http://example.com/a'],
        ['mailto', 'mailto:a@example.com'],
        ['空', ''],
        ['undefined', undefined]
    ])('それ以外の URL には、今までどおり移る: %s', (_label, url) => {
        $p.transition(url);
        expect(fakeLocation.href).toBe(url);
    });
});
