// @vitest-environment happy-dom
import { describe, it, expect } from 'vitest';
import hljs from 'highlight.js';

/**
 * markdown-field の閲覧表示で、コードブロックの言語名が code 要素の class にどう入るかの単体テスト。
 *
 * markdown-field はコンストラクタで子の textarea を読む。happy-dom は定義済みの要素を
 * 子を組む前に作るため、全件の要素を先に文書へ置き、その後でモジュールを読み込んで定義する。
 * 読み込みはフックの時間切れにかからないよう、beforeAll ではなくファイルの読み込み時に行う。
 */

const sourceCode = 'const x = 1;';

const normalLangs = ['js', 'c++'];

const unusualLangs: Array<[string, string]> = [
    ['二重引用符と空白と =', 'x" data-x="1'],
    ['二重引用符のすぐ後に属性', 'x"data-x="1'],
    ['一重引用符と空白と =', "x' data-x='1"],
    ['< と >', 'x"><b data-x="1"></b><b'],
    ['文字参照', 'x&quot; data-x=&quot;1']
];

const numericReferenceLang = 'sample&#34;v2';
const allLangs = ['', ...normalLangs, ...unusualLangs.map(([, lang]) => lang), numericReferenceLang];

/** 言語名 lang のコードブロックを本文に持つ、閲覧専用の markdown-field を文書に置く */
function appendField(lang: string, index: number) {
    const field = document.createElement('markdown-field');
    field.dataset.index = String(index);
    const textarea = document.createElement('textarea');
    textarea.id = `Body${index}`;
    textarea.dataset.readonly = '1';
    textarea.textContent = `[md]\`\`\`${lang}\n${sourceCode}\n\`\`\``;
    field.appendChild(textarea);
    document.body.appendChild(field);
}

/** 言語名 lang で描いた閲覧表示の要素と、その中の code 要素を返す */
function viewerOf(lang: string) {
    const index = allLangs.indexOf(lang);
    const viewer = document.querySelector(`markdown-field[data-index="${index}"] .md-viewer`) as HTMLDivElement;
    return { viewer, code: viewer.querySelector('pre code') as HTMLElement };
}

allLangs.forEach(appendField);
await import('./markdownField');

describe('コードブロックの言語名', () => {
    it.each(normalLangs)('ふつうの言語名 %s は language- を付けて class に入る', lang => {
        const { code } = viewerOf(lang);
        expect(code.getAttribute('class')).toBe(`hljs language-${lang}`);
    });

    it.each(normalLangs)('登録済みの言語名 %s は、その言語でハイライトする', lang => {
        const { code } = viewerOf(lang);
        expect(hljs.getLanguage(lang)).toBeDefined();
        expect(code.innerHTML).toBe(hljs.highlight(sourceCode, { language: lang }).value);
    });

    it.each(unusualLangs)('%s を含む言語名は、class の値に収まり、属性や要素を足さない', (_, lang) => {
        const { viewer, code } = viewerOf(lang);
        expect(viewer.querySelectorAll('[data-x]')).toHaveLength(0);
        expect(viewer.querySelectorAll('pre code')).toHaveLength(1);
        expect(code.getAttribute('class')).toBe(`hljs language-${lang}`);
    });

    it('言語名に10進数の文字参照があっても、引用符とその後の文字は class 属性の値に収まる', () => {
        const { code } = viewerOf(numericReferenceLang);
        expect(code.getAttributeNames()).toEqual(['class']);
        expect(code.className).toMatch(/^hljs language-sample(?:"|&#34;)v2$/);
    });

    it('言語名が無いときは、hljs の class だけが付く', () => {
        const { code } = viewerOf('');
        expect(code.getAttribute('class')?.trim()).toBe('hljs');
    });
});
