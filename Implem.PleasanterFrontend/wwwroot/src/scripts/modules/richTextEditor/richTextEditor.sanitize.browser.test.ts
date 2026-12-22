import { describe, it, expect, onTestFinished } from 'vitest';
import DOMPurify from 'dompurify';

import { acquireViewerScope, releaseViewerScope, sanitizeViewerHtml } from './richTextEditor.sanitize';

/**
 * リッチテキストの閲覧表示に描く HTML (sanitizeViewerHtml) を実ブラウザで確かめる。
 * (happy-dom の上では DOMPurify の結果が実ブラウザと違い、先頭の要素が消えるなどするため、browser のテストにする)
 *
 * 閲覧表示に残さない物 (フォームの部品・ページの要素を id で指す属性・data-se-* 以外の data-*・
 * SunEditor が残さない class の語)、id・name に付く本文ごとの前置きとページ内リンクの対、本文の印の決め方、
 * SunEditor が保存する形が今までどおり残ることを確かめる。
 * あわせて、閲覧表示の設定とフックが、Markdown の閲覧表示 (既定の DOMPurify) に届かないことを確かめる。
 */

/** HTML を閲覧表示と同じく描いて、その要素を返す (scope は本文の印) */
function render(html: string, scope = 't') {
    const viewer = document.createElement('div');
    viewer.className = 'viewer';
    viewer.innerHTML = sanitizeViewerHtml(html, scope);
    return viewer;
}

/** render した要素を文書に置く (ページの側の id の照合・ページ内リンクの移動を確かめるため。テストごとに外す) */
function mount(html: string, scope = 't') {
    const viewer = render(html, scope);
    document.body.appendChild(viewer);
    onTestFinished(() => viewer.remove());
    return viewer;
}

const FORM_TAGS = [
    'form',
    'input',
    'select',
    'option',
    'optgroup',
    'textarea',
    'button',
    'label',
    'datalist',
    'output',
    'fieldset',
    'legend',
    'meter',
    'progress',
    'data',
    'dialog'
];

// Markdown の閲覧表示は、要素を文書に置いてからモジュールを読み込んで描く
// (markdown-field はコンストラクタで子の textarea を読むため、子を組み終えてから要素を定義させる)
const markdownField = document.createElement('markdown-field');
const markdownSource = document.createElement('textarea');
markdownSource.id = 'MarkdownBody';
markdownSource.dataset.readonly = '1';
markdownSource.textContent = '[md]- [ ] task\n\n```js\nconst x = 1;\n```';
markdownField.appendChild(markdownSource);
document.body.appendChild(markdownField);
await import('../markdownField/markdownField');

describe('閲覧表示に残さないもの', () => {
    it('フォームの部品のタグは残さず、中の文字は残す', () => {
        const viewer = render(
            '<p>before</p>' +
                '<form><input type="text" value="v">' +
                '<select multiple><optgroup label="group"><option>opt</option></optgroup></select>' +
                '<textarea>area</textarea><button type="button">btn</button><label>lbl</label></form>' +
                '<fieldset><legend>leg</legend></fieldset><output>out</output><data value="1">dat</data>' +
                '<meter value="1">met</meter><progress value="1">pro</progress><dialog open>dlg</dialog>' +
                '<datalist><option value="1"></option></datalist><p>after</p>'
        );

        expect(viewer.querySelectorAll(FORM_TAGS.join(','))).toHaveLength(0);
        for (const text of ['before', 'opt', 'area', 'btn', 'lbl', 'leg', 'out', 'dat', 'met', 'pro', 'dlg', 'after']) {
            expect(viewer.textContent).toContain(text);
        }
    });

    it('style のタグは中の文字ごと残さず、ページの要素の見た目を変えない', () => {
        const pageElement = document.createElement('p');
        pageElement.className = 'page-element';
        document.body.appendChild(pageElement);
        onTestFinished(() => pageElement.remove());
        const viewer = mount('<p>before</p><style>.page-element { visibility: hidden; }</style><p>after</p>');

        expect(viewer.querySelector('style')).toBeNull();
        expect(viewer.textContent).toBe('beforeafter');
        expect(getComputedStyle(pageElement).visibility).toBe('visible');
    });

    it('id・name は前置きを付けて残し、ページの要素を id で指す属性は残さない', () => {
        const viewer = render(
            '<p id="BaseUrl" name="Body" title="t">p</p>' +
                '<span for="Body" popover="auto" popovertarget="Body" popovertargetaction="show" ' +
                'commandfor="Body" command="show-modal">s</span>'
        );
        const p = viewer.querySelector('p')!;
        const span = viewer.querySelector('span')!;

        expect(p.id).toBe('user-content-t-BaseUrl');
        expect(p.getAttribute('name')).toBe('user-content-t-Body');
        expect(p.getAttribute('title')).toBe('t');
        for (const name of ['for', 'popover', 'popovertarget', 'popovertargetaction', 'commandfor', 'command']) {
            expect(span.hasAttribute(name)).toBe(false);
        }
    });

    it('本文の id・name は、ページの要素の id・name と一致しない', () => {
        const viewer = mount(
            '<p id="BaseUrl">1</p><p id="ApplicationPath">2</p><a id="Token" name="Token">3</a>' +
                '<img src="https://example.com/a.png" name="BaseUrl">'
        );

        for (const id of ['BaseUrl', 'ApplicationPath', 'Token']) {
            expect(document.getElementById(id)).toBeNull();
            expect(document.getElementById(`user-content-t-${id}`)?.closest('.viewer')).toBe(viewer);
        }
        expect(document.getElementsByName('Token')).toHaveLength(0);
        expect(document.getElementsByName('BaseUrl')).toHaveLength(0);
    });

    it('本文の img・form の name で、ページの document の組み込みのプロパティが上書きされない', () => {
        // img・form の name は、document の名前付きのプロパティになる
        const viewer = mount(
            '<img src="https://example.com/a.png" name="getElementById"><img src="https://example.com/b.png" name="cookie">'
        );

        expect(Array.from(viewer.querySelectorAll('img'), img => img.getAttribute('name'))).toEqual([
            'user-content-t-getElementById',
            'user-content-t-cookie'
        ]);
        expect(typeof document.getElementById).toBe('function');
        expect(typeof document.cookie).toBe('string');
    });

    it('id を値に取る属性を残さず、id を指さない aria-*・role・tabindex は残す', () => {
        const idRefAttrs = [
            'aria-activedescendant',
            'aria-controls',
            'aria-describedby',
            'aria-details',
            'aria-errormessage',
            'aria-flowto',
            'aria-labelledby',
            'aria-owns',
            'list'
        ];
        const viewer = render(
            `<ul><li ${idRefAttrs.map(name => `${name}="Body"`).join(' ')} aria-label="l" aria-hidden="true" ` +
                'role="note" tabindex="0">li</li></ul>' +
                '<table><tbody><tr><th>h</th><td headers="Body">c</td></tr></tbody></table>'
        );
        const li = viewer.querySelector('li')!;
        const td = viewer.querySelector('td')!;

        for (const name of idRefAttrs) {
            expect(li.hasAttribute(name)).toBe(false);
        }
        expect(td.hasAttribute('headers')).toBe(false);
        expect(li.getAttribute('aria-label')).toBe('l');
        expect(li.getAttribute('aria-hidden')).toBe('true');
        expect(li.getAttribute('role')).toBe('note');
        expect(li.getAttribute('tabindex')).toBe('0');
    });

    it('data-* は data-se-* だけを残す', () => {
        const viewer = render(
            '<div data-url="1" data-target="1" data-x="1" data-se-x="1">d</div>' +
                '<img src="https://example.com/a.png" data-se-size="240px,auto" data-index="0" data-file-name="a.png">'
        );
        const div = viewer.querySelector('div')!;
        const img = viewer.querySelector('img')!;

        expect(div.getAttributeNames().filter(name => name.startsWith('data-'))).toEqual(['data-se-x']);
        expect(img.getAttribute('data-se-size')).toBe('240px,auto');
        expect(img.hasAttribute('data-index')).toBe(false);
        expect(img.hasAttribute('data-file-name')).toBe(false);
    });

    it('class は SunEditor が残す語だけを残し、残る語が無ければ属性ごと残さない', () => {
        const viewer = render(
            '<p class="grid-row __se__p-spaced menu-sort se-component">a</p>' +
                '<p class="katex-x MathJax_x language-js dashboard-timeline-item">b</p>' +
                '<p class="grid-row tab-container">c</p>'
        );
        const [a, b, c] = Array.from(viewer.querySelectorAll('p'));

        expect(a.getAttribute('class')).toBe('__se__p-spaced se-component');
        expect(b.getAttribute('class')).toBe('katex-x MathJax_x language-js');
        expect(c.hasAttribute('class')).toBe(false);
    });
});

describe('ページ内リンク', () => {
    // 飛び先には title="target" を付ける。値は、ブラウザがフラグメントを照合する形 (そのまま・デコードした値) を 1 つずつ
    const inPageLinks: Array<[string, string]> = [
        ['a の id', '<p><a href="#to-a-id">go</a></p><p><a id="to-a-id" title="target">t</a></p>'],
        ['a の name', '<p><a href="#to-a-name">go</a></p><p><a name="to-a-name" title="target">t</a></p>'],
        ['見出しの id', '<p><a href="#h_1">go</a></p><h2 id="h_1" title="target">t</h2>'],
        ['日本語の href と id', '<p><a href="#見出し1">go</a></p><h2 id="見出し1" title="target">t</h2>'],
        [
            'エンコードした href と日本語の id',
            '<p><a href="#%E8%A6%8B%E5%87%BA%E3%81%972">go</a></p><h2 id="見出し2" title="target">t</h2>'
        ],
        [
            '日本語の href とエンコードした id',
            '<p><a href="#見出し3">go</a></p><h2 id="%E8%A6%8B%E5%87%BA%E3%81%973" title="target">t</h2>'
        ],
        [
            '前置きの形の href と id',
            '<p><a href="#user-content-to-prefixed">go</a></p><h2 id="user-content-to-prefixed" title="target">t</h2>'
        ],
        [
            '前置きの形までエンコードした href と id',
            '<p><a href="#user-content%2Dencoded">go</a></p><h2 id="user-content-encoded" title="target">t</h2>'
        ],
        ['飛び先より後ろのリンク', '<h2 id="h_after" title="target">t</h2><p><a href="#h_after">go</a></p>'],
        [
            'パーセントの形と日本語の両方が入った id と、それをエンコードした href',
            '<p><a href="#%2541%E8%A6%8B%E5%87%BA%E3%81%97">go</a></p><h2 id="%41見出し" title="target">t</h2>'
        ]
    ];

    it.each(inPageLinks)('%s は、リンクを押すと飛び先へ移る', async (_, html) => {
        const viewer = mount(html);
        const link = viewer.querySelector<HTMLAnchorElement>('a[href]')!;
        const target = viewer.querySelector('[title="target"]');

        expect(link.getAttribute('href')).toMatch(/^#user-content-t-/);
        link.click();
        await expect.poll(() => document.querySelector(':target')).toBe(target);
    });

    it('# だけ・別のページの …#abc・絶対の URL の href は変えない', () => {
        const hrefs = ['#', 'https://example.com/page#abc', '/items/1#abc', 'page.html#abc', 'https://example.com/'];
        const viewer = render(hrefs.map(href => `<a href="${href}">x</a>`).join(''));

        expect(Array.from(viewer.querySelectorAll('a'), a => a.getAttribute('href'))).toEqual(hrefs);
    });

    it('本文の中に無い名前 (#top・ページの要素の id・a 以外の name) を指す href は変えない', () => {
        const viewer = render(
            '<p><a href="#top">1</a><a href="#Comments">2</a><a href="#para">3</a><a href="#nothing">4</a></p>' +
                '<p name="para">p</p>'
        );

        expect(Array.from(viewer.querySelectorAll('a'), a => a.getAttribute('href'))).toEqual([
            '#top',
            '#Comments',
            '#para',
            '#nothing'
        ]);
    });

    it('#top は、本文に top の飛び先が無ければ、ページの先頭へ移る', async () => {
        const viewer = mount('<p><a href="#top">top</a></p>');
        window.scrollTo(0, 0);
        const spacer = document.createElement('div');
        spacer.style.height = '3000px';
        document.body.prepend(spacer);
        onTestFinished(() => spacer.remove());
        window.scrollTo(0, 2000);

        viewer.querySelector('a')!.click();

        await expect.poll(() => window.scrollY).toBe(0);
    });

    it('落とされる要素・属性の名前は飛び先に数えず、その名前を指す href は変えない', () => {
        const viewer = render(
            '<p><a href="#Comments">1</a><a href="#Body">2</a><a href="#svg-link">3</a></p>' +
                '<input id="Comments"><textarea id="Body">b</textarea>' +
                '<svg><a name="svg-link"><text>s</text></a></svg>'
        );

        expect(Array.from(viewer.querySelectorAll('p a'), a => a.getAttribute('href'))).toEqual([
            '#Comments',
            '#Body',
            '#svg-link'
        ]);
    });

    it('飛び先の元の値はデコードして比べず、パーセントの形の id は、同じ形のリンクとだけ対になる', async () => {
        // ページの側の要素
        const pageTarget = document.createElement('p');
        pageTarget.id = 'PageTarget';
        document.body.appendChild(pageTarget);
        onTestFinished(() => pageTarget.remove());
        // %50 は P。本文の飛び先の id は、パーセントの形そのもの
        const viewer = mount(
            '<p><a href="#PageTarget">1</a><a href="#%50ageTarget">2</a></p><h2 id="%50ageTarget">t</h2>'
        );
        const [toPage, toBody] = Array.from(viewer.querySelectorAll('p a'));

        expect(toPage.getAttribute('href')).toBe('#PageTarget');
        expect(toBody.getAttribute('href')).toBe('#user-content-t-%50ageTarget');
        (toBody as HTMLAnchorElement).click();
        await expect.poll(() => document.querySelector(':target')).toBe(viewer.querySelector('h2'));
        (toPage as HTMLAnchorElement).click();
        await expect.poll(() => document.querySelector(':target')).toBe(pageTarget);
    });
});

describe('本文ごとの前置き', () => {
    it('2 つの本文を同じ画面に描いても、同じ元の値の id・name が重ならず、それぞれのリンクが自分の本文の飛び先へ移る', async () => {
        const html = '<p><a href="#h_1">go</a><a name="mark"></a></p><h2 id="h_1" title="target">t</h2>';
        const first = mount(html, '5-Body');
        const second = mount(html, '6-Body');

        expect(first.querySelector('h2')!.id).toBe('user-content-5-Body-h_1');
        expect(second.querySelector('h2')!.id).toBe('user-content-6-Body-h_1');
        expect(document.querySelectorAll('[id$="-h_1"]')).toHaveLength(2);
        expect(document.getElementsByName('user-content-5-Body-mark')).toHaveLength(1);
        expect(document.getElementsByName('user-content-6-Body-mark')).toHaveLength(1);

        first.querySelector('a')!.click();
        await expect.poll(() => document.querySelector(':target')).toBe(first.querySelector('h2'));
        second.querySelector('a')!.click();
        await expect.poll(() => document.querySelector(':target')).toBe(second.querySelector('h2'));
    });

    it('元の値が前置きの形でも、本文の前置きを必ず 1 回付ける (ほかの本文の id の形を、本文に書いても重ならない)', () => {
        const other = mount('<h2 id="x">t</h2>', '5-Body');
        const viewer = mount(
            '<p><a href="#user-content-5-Body-x">go</a></p><h2 id="user-content-5-Body-x">t</h2>',
            '6-Body'
        );

        expect(viewer.querySelector('h2')!.id).toBe('user-content-6-Body-user-content-5-Body-x');
        expect(viewer.querySelector('a')!.getAttribute('href')).toBe('#user-content-6-Body-user-content-5-Body-x');
        expect(document.querySelectorAll('[id="user-content-5-Body-x"]')).toHaveLength(1);
        expect(other.querySelector('h2')!.id).toBe('user-content-5-Body-x');
    });

    it('保存された元の本文から描き直すと、前置きは 1 回だけになる', () => {
        const html = '<p><a href="#x" name="y">go</a></p><h2 id="x">t</h2>';
        const expected =
            '<p><a href="#user-content-t-x" name="user-content-t-y">go</a></p><h2 id="user-content-t-x">t</h2>';

        expect(sanitizeViewerHtml(html, 't')).toBe(expected);
        expect(sanitizeViewerHtml(html, 't')).toBe(expected);
    });
});

describe('本文の印', () => {
    /** 本文の印を受け取り、テストの後に返す */
    function acquire(element: Element, controllerId: string) {
        const controller = document.createElement('textarea');
        controller.id = controllerId;
        const scope = acquireViewerScope(element, controller);
        onTestFinished(() => releaseViewerScope(scope));
        return scope;
    }

    /** ページのレコードの ID (#Id) を置く */
    function setPageId(value: string) {
        const input = document.createElement('input');
        input.type = 'hidden';
        input.id = 'Id';
        input.value = value;
        document.body.appendChild(input);
        onTestFinished(() => input.remove());
    }

    it('編集の画面では、ページのレコードの ID と、textarea の id の項目名を使う', () => {
        setPageId('123');
        const element = document.createElement('rt-editor');

        expect(acquire(element, 'Issues_Body')).toBe('123-Body');
        expect(acquire(element, 'Results_DescriptionA')).toBe('123-DescriptionA');
    });

    it('一覧の行の中では、行の ID を使い、項目名が取れなければ画面の中の番号で代える', () => {
        setPageId('9');
        const table = document.createElement('table');
        table.innerHTML = '<tbody><tr data-id="45"><td><rt-editor></rt-editor></td></tr></tbody>';

        expect(acquire(table.querySelector('rt-editor')!, '')).toMatch(/^45-n\d+$/);
    });

    it('一覧編集の行の id (<参照の型>_<項目名>_<サイト ID>_<行>) からも、項目名を取る', () => {
        const table = document.createElement('table');
        table.innerHTML = '<tbody><tr data-id="7"><td><rt-editor></rt-editor></td></tr></tbody>';

        expect(acquire(table.querySelector('rt-editor')!, 'Issues_Body_3_7')).toBe('7-Body');
    });

    it('レコードの ID が無い (新規作成は 0)・取れないときは、画面の中の番号で代える', () => {
        setPageId('0');
        const element = document.createElement('rt-editor');

        expect(acquire(element, 'Issues_Body')).toMatch(/^n\d+-Body$/);
        expect(acquire(element, 'MessageEditor')).toMatch(/^n\d+-MessageEditor$/);
    });

    it('同じレコードの同じ項目が、同じ画面に 2 回出ても、印が重ならない', () => {
        const table = document.createElement('table');
        table.innerHTML =
            '<tbody><tr data-id="45"><td><rt-editor></rt-editor></td></tr>' +
            '<tr data-id="45"><td><rt-editor></rt-editor></td></tr></tbody>';
        const [first, second] = Array.from(table.querySelectorAll('rt-editor'));

        const firstScope = acquire(first, 'Issues_Body');
        const secondScope = acquire(second, 'Issues_Body');

        expect(firstScope).toBe('45-Body');
        expect(secondScope).toMatch(/^45-Body_\d+$/);
    });

    it('返した印は、また使える', () => {
        const element = document.createElement('rt-editor');
        const controller = document.createElement('textarea');
        controller.id = 'Issues_Body';
        setPageId('88');

        const scope = acquireViewerScope(element, controller);
        releaseViewerScope(scope);

        expect(acquire(element, 'Issues_Body')).toBe(scope);
    });
});

describe('閲覧表示に今までどおり残すもの', () => {
    // SunEditor 3 が保存する形に合わせて書いた例 (画像の配置・図・表・罫線・段落や文字の装飾・リンク)
    const savedForms: Array<[string, string]> = [
        [
            '左寄せの画像',
            '<div class="se-component se-image-container __se__float-left"><figure style="width: 240px;">' +
                '<img src="https://example.com/a.png" alt="a" data-se-size="240px,auto" style="width: 240px;">' +
                '</figure></div>'
        ],
        [
            'リンクと説明の付いた中央寄せの画像',
            '<div class="se-component se-image-container __se__float-center"><figure style="margin: auto;">' +
                '<a href="https://example.com/" target="_blank" rel="noopener noreferrer">' +
                '<img src="https://example.com/b.png" alt="b"></a><figcaption>caption</figcaption></figure></div>'
        ],
        [
            '列の幅を固定した表',
            '<table class="se-table-layout-fixed" style="width: 100%;"><colgroup><col style="width: 50%;">' +
                '<col style="width: 50%;"></colgroup><tbody><tr><th>h</th><td colspan="1" rowspan="1">c</td></tr>' +
                '</tbody></table>'
        ],
        [
            '罫線と段落・文字の装飾',
            '<p class="__se__p-bordered">p</p><hr class="__se__solid">' +
                '<p><span class="__se__t-shadow">s</span><strong>b</strong><em>i</em><u>u</u><del>d</del>' +
                '<span style="color: rgb(255, 0, 0); font-size: 16px;">c</span><sub>1</sub><sup>2</sup></p>' +
                '<blockquote><p>q</p></blockquote><ol><li>1</li></ol><ul><li>2</li></ul><pre>pre</pre>'
        ],
        [
            '別タブで開くリンク',
            '<p><a href="https://example.com/" target="_blank" rel="nofollow noopener noreferrer">link</a></p>'
        ]
    ];

    it.each(savedForms)('%s は、同じ HTML のまま残る', (_, html) => {
        expect(sanitizeViewerHtml(html, 't')).toBe(html);
    });

    it('別タブで開くリンクに rel が無ければ noopener・noreferrer を足し、ある rel は残す', () => {
        const viewer = render(
            '<a href="https://example.com/1" target="_blank">1</a>' +
                '<a href="https://example.com/2" target="_blank" rel="nofollow">2</a>' +
                '<a href="https://example.com/3">3</a>'
        );
        const [a1, a2, a3] = Array.from(viewer.querySelectorAll('a'));

        expect(a1.getAttribute('rel')).toBe('noopener noreferrer');
        expect(a2.getAttribute('rel')).toBe('nofollow noopener noreferrer');
        expect(a3.hasAttribute('rel')).toBe(false);
    });

    it('target の大文字・小文字が違う別タブのリンクにも、noopener・noreferrer を足す', () => {
        const viewer = render(
            '<a href="https://example.com/1" target="_BLANK">1</a>' +
                '<a href="https://example.com/2" target="_Blank" rel="nofollow">2</a>'
        );
        const [a1, a2] = Array.from(viewer.querySelectorAll('a'));

        expect(a1.getAttribute('rel')).toBe('noopener noreferrer');
        expect(a2.getAttribute('rel')).toBe('nofollow noopener noreferrer');
    });

    it('SVG の中の別タブのリンクにも、noopener・noreferrer を足す', () => {
        const viewer = render(
            '<svg><a href="https://example.com/1" target="_blank"><text>1</text></a>' +
                '<a href="https://example.com/2"><text>2</text></a></svg>'
        );
        const [a1, a2] = Array.from(viewer.querySelectorAll('svg a'));

        expect(a1.namespaceURI).toBe('http://www.w3.org/2000/svg');
        expect(a1.getAttribute('rel')).toBe('noopener noreferrer');
        expect(a2.hasAttribute('rel')).toBe(false);
    });
});

describe('body 要素ができない本文', () => {
    it.each([
        ['frameset だけの本文', '<frameset><frame src="https://example.com/"></frameset>'],
        ['コメントの後に frameset が続く本文', '<!-- c --><frameset></frameset>']
    ])('%s は、例外にならず、既定の DOMPurify の文字列と同じく空文字になる', (_, html) => {
        expect(DOMPurify.sanitize(html)).toBe('');
        expect(sanitizeViewerHtml(html, 't')).toBe('');
    });
});

describe('閲覧表示の設定は、既定の DOMPurify に届かない', () => {
    it('既定の DOMPurify は、id・data-*・class を今までどおり残す', () => {
        const holder = document.createElement('div');
        holder.innerHTML = DOMPurify.sanitize('<p id="x" data-x="1" class="grid-row">a</p><input type="checkbox">');
        const p = holder.querySelector('p')!;

        expect(p.id).toBe('x');
        expect(p.getAttribute('data-x')).toBe('1');
        expect(p.getAttribute('class')).toBe('grid-row');
        expect(holder.querySelector('input')).not.toBeNull();
    });

    it('Markdown の閲覧表示は、コピーのボタン・タスクリストのチェック欄・hljs の class を今までどおり残す', () => {
        const viewer = markdownField.querySelector('.md-viewer')!;

        expect(viewer.querySelector('button.md-code-copy')).not.toBeNull();
        expect(viewer.querySelector('pre.md-code-copy-item[name="copy_data"]')).not.toBeNull();
        expect(viewer.querySelector('input[type="checkbox"][disabled]')).not.toBeNull();
        expect(viewer.querySelector('pre code')?.getAttribute('class')).toBe('hljs language-js');
        expect(viewer.querySelector('pre code [class^="hljs-"]')).not.toBeNull();
    });
});
