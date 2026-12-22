import { describe, it, expect, vi } from 'vitest';
import DOMPurify from 'dompurify';

/**
 * markdown-field の閲覧表示で、リンク・画像・UNC/notes のリンク・数値文字参照がどう描かれるかを実ブラウザで確かめる。
 * (happy-dom の上では DOMPurify が先頭の要素を落とすなど実ブラウザと結果が違うため、browser のテストにする)
 *
 * markdown-field はコンストラクタで子の textarea を読む。全件の要素を先に文書へ置き、
 * その後でモジュールを読み込んで定義する(定義した時に、置いた要素が作られて描かれる)。
 * #AnchorTargetBlank を置くので、リンクには target・rel が付く。
 *
 * 文字列を返す DOMPurify.sanitize の結果は、属性の値の中の > をエスケープしない版のブラウザと
 * 同じ文字列に置き換える。閲覧表示が、無害化の結果を文字列に戻して組み直していないことを、
 * 今のブラウザの上でも確かめるため。
 */
const sanitize = DOMPurify.sanitize.bind(DOMPurify);
vi.spyOn(DOMPurify, 'sanitize').mockImplementation(((source: string | Node, config?: object) => {
    const result = sanitize(source, config ?? {});
    return typeof result === 'string' ? result.replace(/&gt;/g, '>') : result;
}) as typeof DOMPurify.sanitize);

/** 描いた結果を、属性の順によらない文字列にする */
function canon(node: Node): string {
    if (node.nodeType === Node.TEXT_NODE) return JSON.stringify((node as Text).data);
    if (node.nodeType !== Node.ELEMENT_NODE) return '';
    const elem = node as Element;
    const attrs = Array.from(elem.attributes)
        .map(attr => `${attr.name}=${JSON.stringify(attr.value)}`)
        .sort()
        .join(' ');
    const children = Array.from(elem.childNodes).map(canon).join('');
    return `<${elem.localName}${attrs ? ` ${attrs}` : ''}>${children}</${elem.localName}>`;
}

/** 名前・本文・期待する描いた結果(canon の形) */
const fixtures: Array<[string, string, string]> = [
    [
        'md: 文字の装飾',
        '[md]# 見出し\n**太字** と _斜体_ と ~~取り消し~~',
        '<h1>"見出し"</h1>"\\n"<p><strong>"太字"</strong>" と "<em>"斜体"</em>" と "<del>"取り消し"</del></p>"\\n"'
    ],
    [
        'md: リンク',
        '[md][リンク](https://example.com/a?b=1&c=2 "題")',
        '<p><a href="https://example.com/a?b=1&c=2" rel="noopener noreferrer" target="_blank" title="題">"リンク"</a></p>"\\n"'
    ],
    [
        'md: 自動リンク',
        '[md]https://example.com/path_a と www.example.com',
        '<p><a href="https://example.com/path_a" rel="noopener noreferrer" target="_blank">"https://example.com/path_a"</a>" と "<a href="http://www.example.com" rel="noopener noreferrer" target="_blank">"www.example.com"</a></p>"\\n"'
    ],
    [
        'md: 画像',
        '[md]![画像](/binaries/abc/show "題")',
        '<p></p><figure><img alt="画像" src="/binaries/abc/show?thumbnail=1" title="題"></img></figure><p></p>"\\n"'
    ],
    [
        'md: リンクの中の画像',
        '[md][![画像](/binaries/abc/show)](https://example.com/)',
        '<p><a href="https://example.com/" rel="noopener noreferrer" target="_blank"><img alt="画像" src="/binaries/abc/show?thumbnail=1"></img></a></p>"\\n"'
    ],
    [
        'md: UNC のリンク',
        '[md][共有](\\\\server\\share\\dir\\file.txt)',
        '<p><a href="file://\\\\\\\\server\\\\share\\\\dir\\\\file.txt" rel="noopener noreferrer" target="_blank">"共有"</a></p>"\\n"'
    ],
    [
        'md: UNC のリンクと題',
        '[md][共有](\\\\server\\share\\file.txt "題")',
        '<p><a href="file://\\\\\\\\server\\\\share\\\\file.txt" rel="noopener noreferrer" target="_blank" title="題">"共有"</a></p>"\\n"'
    ],
    [
        'md: 平文の UNC',
        '[md]場所は \\\\server\\share\\dir\\file.txt です',
        '<p>"場所は "<a href="file://\\\\\\\\server\\\\share\\\\dir\\\\file.txt" rel="noopener noreferrer" target="_blank">"\\\\\\\\server\\\\share\\\\dir\\\\file.txt"</a>" です"</p>"\\n"'
    ],
    [
        'md: notes のリンク',
        '[md][ノーツ](notes://server/db/view)',
        '<p><a href="notes://server/db/view" rel="noopener noreferrer" target="_blank">"ノーツ"</a></p>"\\n"'
    ],
    [
        'md: notes のリンクと題',
        "[md][ノーツ](notes://server/db/view '題')",
        '<p><a href="notes://server/db/view" rel="noopener noreferrer" target="_blank" title="題">"ノーツ"</a></p>"\\n"'
    ],
    [
        'md: 平文の notes',
        '[md]notes://server/db/view を開く',
        '<p><a href="notes://server/db/view" rel="noopener noreferrer" target="_blank">"notes://server/db/view"</a>" を開く"</p>"\\n"'
    ],
    [
        'md: リンクの文字が UNC',
        '[md][\\\\server\\share\\a](\\\\server\\share\\a)',
        '<p><a href="file://\\\\\\\\server\\\\share\\\\a" rel="noopener noreferrer" target="_blank">"\\\\\\\\server\\\\share\\\\a"</a></p>"\\n"'
    ],
    [
        'md: リンクの文字の中の UNC',
        '[md][場所 \\\\server\\share\\a](https://example.com/)',
        '<p><a href="https://example.com/" rel="noopener noreferrer" target="_blank">"場所 \\\\\\\\server\\\\share\\\\a"</a></p>"\\n"'
    ],
    [
        'md: 題の中の UNC',
        '[md][x](https://example.com/ "\\\\server\\share\\a")',
        '<p><a href="https://example.com/" rel="noopener noreferrer" target="_blank" title="\\\\\\\\server\\\\share\\\\a">"x"</a></p>"\\n"'
    ],
    [
        'md: UNC の画像',
        '[md]![画像](\\\\server\\share\\a.png)',
        '<p></p><figure><img alt="画像" src="\\\\\\\\server\\\\share\\\\a.png?thumbnail=1"></img></figure><p></p>"\\n"'
    ],
    [
        'md: UNC のリンクの中の UNC の画像',
        '[md][![画像](\\\\server\\share\\a.png)](\\\\server\\share\\b)',
        '<p><a href="file://\\\\\\\\server\\\\share\\\\b" rel="noopener noreferrer" target="_blank">"![画像](\\\\\\\\server\\\\share\\\\a.png)"</a></p>"\\n"'
    ],
    [
        'md: 表に無い番号',
        '[md][x](http://ph.invalid/5/) と http://ph.invalid/6/',
        '<p>"x と http://ph.invalid/6/"</p>"\\n"'
    ],
    [
        'md: 書いた番号と UNC',
        '[md]\\\\server\\share\\a と [y](http://ph.invalid/0/)',
        '<p><a href="file://\\\\\\\\server\\\\share\\\\a" rel="noopener noreferrer" target="_blank">"\\\\\\\\server\\\\share\\\\a"</a>" と "<a href="file://\\\\\\\\server\\\\share\\\\a" rel="noopener noreferrer" target="_blank">"y"</a></p>"\\n"'
    ],
    [
        'md: 番号の後ろに続きがあるリンク',
        '[md][x](http://ph.invalid/0/more) \\\\server\\share\\a',
        '<p><a href="\\\\\\\\server\\\\share\\\\amore" rel="noopener noreferrer" target="_blank">"x"</a>" "<a href="file://\\\\\\\\server\\\\share\\\\a" rel="noopener noreferrer" target="_blank">"\\\\\\\\server\\\\share\\\\a"</a></p>"\\n"'
    ],
    [
        'md: インラインコード',
        '[md]`\\\\server\\share\\a` と `notes://s/d` と `a&#95;b`',
        '<p><code>"\\\\\\\\server\\\\share\\\\a"</code>" と "<code>"notes://s/d"</code>" と "<code>"a_b"</code></p>"\\n"'
    ],
    [
        'md: コードブロック',
        "[md]```js\nconst a = '\\\\server\\share\\a';\nconst b = 1 > 0 && '&#95;';\n```",
        '<div class="md-code-block">"\\n                    "<button class="md-code-copy">"\\n                        "<span class="md-btn-icon material-symbols-outlined">"content_copy"</span>"\\n                        "<pre class="md-code-copy-item" name="copy_data">"const a = \'\\\\\\\\server\\\\share\\\\a\';\\nconst b = 1 > 0 && \'_\';"</pre>"\\n                    "</button>"\\n                    "<div class="md-code-copied">"Copied!"</div>"\\n                    "<pre><code class="hljs language-js"><span class="hljs-keyword">"const"</span>" a = "<span class="hljs-string">"\'\\\\\\\\server\\\\share\\\\a\'"</span>";\\n"<span class="hljs-keyword">"const"</span>" b = "<span class="hljs-number">"1"</span>" > "<span class="hljs-number">"0"</span>" && "<span class="hljs-string">"\'_\'"</span>";"</code></pre>"\\n                "</div>'
    ],
    [
        'md: 言語の無いコードブロック',
        '[md]```\nplain & <text> notes://s/d\n```',
        '<div class="md-code-block">"\\n                    "<button class="md-code-copy">"\\n                        "<span class="md-btn-icon material-symbols-outlined">"content_copy"</span>"\\n                        "<pre class="md-code-copy-item" name="copy_data">"plain & <text> notes://s/d"</pre>"\\n                    "</button>"\\n                    "<div class="md-code-copied">"Copied!"</div>"\\n                    "<pre><code class="hljs">"plain "<span class="hljs-meta">"& <text> notes:"<span class="hljs-comment">"//s/d"</span></span></code></pre>"\\n                "</div>'
    ],
    [
        'md: 表',
        '[md]| 列1 | 列2 |\n|---|:-:|\n| a | [b](https://example.com/) |',
        '<table>"\\n"<thead>"\\n"<tr>"\\n"<th>"列1"</th>"\\n"<th align="center">"列2"</th>"\\n"</tr>"\\n"</thead>"\\n"<tbody><tr>"\\n"<td>"a"</td>"\\n"<td align="center"><a href="https://example.com/" rel="noopener noreferrer" target="_blank">"b"</a></td>"\\n"</tr>"\\n"</tbody></table>"\\n"'
    ],
    [
        'md: タスクリスト',
        '[md]- [ ] 未\n- [x] 済\n\n1. 一\n2. 二',
        '<ul>"\\n"<li><input disabled="" type="checkbox"></input>" 未"</li>"\\n"<li><input checked="" disabled="" type="checkbox"></input>" 済"</li>"\\n"</ul>"\\n"<ol>"\\n"<li>"一"</li>"\\n"<li>"二"</li>"\\n"</ol>"\\n"'
    ],
    [
        'md: 引用と区切り',
        '[md]> 引用\n\n---\n本文',
        '<blockquote>"\\n"<p>"引用"</p>"\\n"</blockquote>"\\n"<hr></hr>"\\n"<p>"本文"</p>"\\n"'
    ],
    [
        'md: 文字の中の数値文字参照',
        '[md]a&#95;b と [c&#95;d](https://example.com/) と **e&#38;#95;f**',
        '<p>"a_b と "<a href="https://example.com/" rel="noopener noreferrer" target="_blank">"c_d"</a>" と "<strong>"e_f"</strong></p>"\\n"'
    ],
    [
        'md: 特別な数値文字参照',
        '[md][&#0;&#128;&#129;&#159;&#55296;&#1114112;&#12354;](https://example.com/)',
        '<p><a href="https://example.com/" rel="noopener noreferrer" target="_blank">"\uFFFD\u0080\u0081\u009F\uFFFD\uFFFDあ"</a></p>"\\n"'
    ],
    ['md: 生の HTML', '[md]<b>太字</b> <img src=x> &lt;', '<p>"<b>太字</b> <img src=x> <"</p>"\\n"'],
    [
        'notes: 平文',
        '一行目\n二行目 # 見出しでない * _ ~ | ` - リスト + 1. 番号 [ ] [x] ---',
        '<div class="notes">"一行目\\n二行目 # 見出しでない * _ ~ | ` -\u00a0リスト +\u00a01.\u00a0番号 [\u00a0] [x] ---"<br></br></div>'
    ],
    [
        'notes: URL とメール',
        'https://example.com/a_b と a_b@example.com',
        '<div class="notes"><a href="https://example.com/a_b" rel="noopener noreferrer" target="_blank">"https://example.com/a_b"</a>" と "<a href="mailto:a_b@example.com" rel="noopener noreferrer" target="_blank">"a_b@example.com"</a><br></br></div>'
    ],
    [
        'notes: リンク',
        '[リンク](https://example.com/ "題")',
        '<div class="notes"><a href="https://example.com/" rel="noopener noreferrer" target="_blank" title="題">"リンク"</a><br></br></div>'
    ],
    [
        'notes: 画像',
        '![画像](/binaries/abc/show)',
        '<div class="notes"><figure><img alt="画像" src="/binaries/abc/show?thumbnail=1"></img></figure><br></br></div>'
    ],
    [
        'notes: UNC と notes',
        '場所 \\\\server\\share\\a と notes://server/db と [共有](\\\\server\\share\\b)',
        '<div class="notes">"場所 "<a href="file://\\\\\\\\server\\\\share\\\\a" rel="noopener noreferrer" target="_blank">"\\\\\\\\server\\\\share\\\\a"</a>" と "<a href="notes://server/db" rel="noopener noreferrer" target="_blank">"notes://server/db"</a>" と "<a href="file://\\\\\\\\server\\\\share\\\\b" rel="noopener noreferrer" target="_blank">"共有"</a><br></br></div>'
    ],
    ['notes: 生の HTML', '<b>x</b> & &amp; &#95;', '<div class="notes">"<b>x</b> & &amp; _"<br></br></div>'],
    ['notes: 空行と改行', 'a\n\nb\n', '<div class="notes">"a\\n\\nb"<br></br></div>'],
    [
        'notes: 属性の中の記号',
        '[相対](/items/1#top "a_b") ![a_b](/binaries/abc/show "c*d")',
        '<div class="notes"><a href="/items/1#top" rel="noopener noreferrer" target="_blank" title="a_b">"相対"</a>" "<figure><img alt="a_b" src="/binaries/abc/show?thumbnail=1" title="c*d"></img></figure><br></br></div>'
    ],
    [
        'md: 属性の中の数値文字参照',
        '[md][x](https://example.com/&#95;a "t&#95;u") ![p&#95;q](/binaries/abc/show "r&#95;s")',
        '<p><a href="https://example.com/_a" rel="noopener noreferrer" target="_blank" title="t_u">"x"</a>" "</p><figure><img alt="p_q" src="/binaries/abc/show?thumbnail=1" title="r_s"></img></figure><p></p>"\\n"'
    ],
    [
        'md: 属性の中の特別な数値文字参照',
        '[md][x](https://example.com/ "&#0;&#128;&#12354;")',
        '<p><a href="https://example.com/" rel="noopener noreferrer" target="_blank" title="\uFFFD\u20ACあ">"x"</a></p>"\\n"'
    ],
    [
        'md: UNC のリンクの中の数値文字参照',
        '[md][共有](\\\\server\\share\\a&#95;b&#12354;c)',
        '<p><a href="file://\\\\\\\\server\\\\share\\\\a_bあc" rel="noopener noreferrer" target="_blank">"共有"</a></p>"\\n"'
    ],
    [
        'md: 平文の UNC の中の数値文字参照',
        '[md]\\\\server\\share\\a&#95;b',
        '<p><a href="file://\\\\\\\\server\\\\share\\\\a_b" rel="noopener noreferrer" target="_blank">"\\\\\\\\server\\\\share\\\\a_b"</a></p>"\\n"'
    ],
    [
        'md: notes のリンクの中の数値文字参照',
        '[md][ノーツ](notes://server/db&#95;x)',
        '<p><a href="notes://server/db_x" rel="noopener noreferrer" target="_blank">"ノーツ"</a></p>"\\n"'
    ],
    [
        'md: 平文の notes の中の数値文字参照',
        '[md]notes://server/db&#95;x',
        '<p><a href="notes://server/db_x" rel="noopener noreferrer" target="_blank">"notes://server/db_x"</a></p>"\\n"'
    ],
    [
        'md: UNC の画像と題の中の数値文字参照',
        '[md]![画像](\\\\server\\share\\a&#95;b.png) [x](https://example.com/ "\\\\server\\share\\c&#95;d")',
        '<p></p><figure><img alt="画像" src="\\\\\\\\server\\\\share\\\\a_b.png?thumbnail=1"></img></figure>" "<a href="https://example.com/" rel="noopener noreferrer" target="_blank" title="\\\\\\\\server\\\\share\\\\c_d">"x"</a><p></p>"\\n"'
    ],
    [
        'md: UNC・notes の中の 16 進・名前付きの文字参照',
        '[md][h](\\\\server\\share\\a&#x5F;b&amp;c) notes://server/d&#x5F;e&amp;f',
        '<p><a href="file://\\\\\\\\server\\\\share\\\\a&#x5F;b&amp;c" rel="noopener noreferrer" target="_blank">"h"</a>" "<a href="notes://server/d&#x5F;e&amp;f" rel="noopener noreferrer" target="_blank">"notes://server/d&#x5F;e&amp;f"</a></p>"\\n"'
    ],
    [
        'notes: UNC・notes の中の数値文字参照',
        '[共有](\\\\server\\share\\a&#95;b) と \\\\server\\share\\c&#95;d と notes://server/e&#95;f と [ノーツ](notes://server/g&#95;h)',
        '<div class="notes"><a href="file://\\\\\\\\server\\\\share\\\\a_b" rel="noopener noreferrer" target="_blank">"共有"</a>" と "<a href="file://\\\\\\\\server\\\\share\\\\c_d" rel="noopener noreferrer" target="_blank">"\\\\\\\\server\\\\share\\\\c_d"</a>" と "<a href="notes://server/e_f" rel="noopener noreferrer" target="_blank">"notes://server/e_f"</a>" と "<a href="notes://server/g_h" rel="noopener noreferrer" target="_blank">"ノーツ"</a><br></br></div>'
    ],
    [
        'notes: UNC・notes の中の 16 進・名前付きの文字参照',
        '\\\\server\\share\\a&#x5F;b&amp;c と notes://server/d&#x5F;e&amp;f',
        '<div class="notes"><a href="file://\\\\\\\\server\\\\share\\\\a&#x5F;b&amp;c" rel="noopener noreferrer" target="_blank">"\\\\\\\\server\\\\share\\\\a&#x5F;b&amp;c"</a>" と "<a href="notes://server/d&#x5F;e&amp;f" rel="noopener noreferrer" target="_blank">"notes://server/d&#x5F;e&amp;f"</a><br></br></div>'
    ]
];

const titleWithGt = String.raw`[md][http://ph.invalid/](\\srv\share "a>b") "data-probe="1"class="probe"`;
const leadingReferenceMd =
    '[md][x](&#106;avascript:void(0)) ![y](&#106;avascript:void(0)) [z](&#9;&#106;avascript:void(0))';
const leadingReferenceNotes = '[x](&#106;avascript:void(0)) ![y](&#106;avascript:void(0))';

const allValues = [...fixtures.map(([, value]) => value), titleWithGt, leadingReferenceMd, leadingReferenceNotes];

/** 本文 value を持つ、閲覧専用の markdown-field を文書に置く */
function appendField(value: string, index: number) {
    const field = document.createElement('markdown-field');
    field.dataset.index = String(index);
    const textarea = document.createElement('textarea');
    textarea.id = `Body${index}`;
    textarea.dataset.readonly = '1';
    textarea.textContent = value;
    field.appendChild(textarea);
    document.body.appendChild(field);
}

/** 本文 value で描いた閲覧表示の要素を返す */
function viewerOf(value: string) {
    const index = allValues.indexOf(value);
    return document.querySelector(`markdown-field[data-index="${index}"] .md-viewer`) as HTMLDivElement;
}

/** fixtures の名前から、描いた閲覧表示の要素を返す */
function viewerNamed(name: string) {
    return viewerOf(fixtures.find(([fixtureName]) => fixtureName === name)![1]);
}

/** 属性の値のリンク先を、文書の URL で解決したときのスキーム */
function schemeOf(value: string) {
    return new URL(value, document.baseURI).protocol;
}

const anchorTargetBlank = document.createElement('input');
anchorTargetBlank.type = 'hidden';
anchorTargetBlank.id = 'AnchorTargetBlank';
document.body.appendChild(anchorTargetBlank);
allValues.forEach(appendField);
await import('./markdownField');

describe('描いた結果', () => {
    it.each(fixtures)('%s', (_, value, expected) => {
        const clone = viewerOf(value).cloneNode(true);
        clone.normalize();
        expect(Array.from(clone.childNodes).map(canon).join('')).toBe(expected);
    });
});

describe('リンクの題に > を含むとき', () => {
    it('リンクの後ろに書いた引用符と = を含む文字は、属性にならず、文字として残る', () => {
        const viewer = viewerOf(titleWithGt);
        const anchor = viewer.querySelector('a')!;

        expect(viewer.querySelectorAll('[data-probe]')).toHaveLength(0);
        expect(viewer.querySelectorAll('.probe')).toHaveLength(0);
        expect(viewer.querySelectorAll('a')).toHaveLength(1);
        expect(anchor.getAttribute('href')).toBe(String.raw`file://\\srv\share`);
        expect(anchor.getAttribute('title')).toBe('a>b');
        expect(anchor.textContent).toBe('http://ph.invalid/');
        expect(viewer.querySelector('p')!.textContent).toBe('http://ph.invalid/ "data-probe="1"class="probe"');
    });
});

describe('リンク先の先頭が数値文字参照のとき', () => {
    it.each([
        ['[md] の本文', leadingReferenceMd],
        ['[md] でない本文', leadingReferenceNotes]
    ])('%s で、リンク・画像のリンク先が javascript: にならない', (_, value) => {
        const viewer = viewerOf(value);
        const links = Array.from(viewer.querySelectorAll('a'));
        const images = Array.from(viewer.querySelectorAll('img'));

        expect(links.length).toBeGreaterThan(0);
        expect(images.length).toBeGreaterThan(0);
        for (const link of links) {
            const href = link.getAttribute('href');
            if (href !== null) expect(schemeOf(href)).not.toBe('javascript:');
        }
        for (const image of images) {
            const src = image.getAttribute('src');
            if (src !== null) expect(schemeOf(src)).not.toBe('javascript:');
        }
    });

    it('[md] の本文では、無害化が文字に直したリンク先を落とす', () => {
        const viewer = viewerOf(leadingReferenceMd);

        for (const link of Array.from(viewer.querySelectorAll('a'))) {
            expect(link.hasAttribute('href')).toBe(false);
        }
        expect(viewer.querySelector('img')!.hasAttribute('src')).toBe(false);
    });
});

describe('UNC・notes のリンク', () => {
    it('[text](\\\\server\\…) は file:// を付けたリンク先と、書いた文字になる', () => {
        const anchor = viewerNamed('md: UNC のリンク').querySelector('a')!;

        expect(anchor.getAttribute('href')).toBe(String.raw`file://\\server\share\dir\file.txt`);
        expect(anchor.textContent).toBe('共有');
    });

    it('平文の UNC は、元のパスを文字にしたリンクになる', () => {
        const anchor = viewerNamed('md: 平文の UNC').querySelector('a')!;

        expect(anchor.getAttribute('href')).toBe(String.raw`file://\\server\share\dir\file.txt`);
        expect(anchor.textContent).toBe(String.raw`\\server\share\dir\file.txt`);
    });

    it('notes:// のリンクは、そのままのリンク先になる', () => {
        expect(viewerNamed('md: notes のリンク').querySelector('a')!.getAttribute('href')).toBe(
            'notes://server/db/view'
        );
        const plain = viewerNamed('md: 平文の notes').querySelector('a')!;
        expect(plain.getAttribute('href')).toBe('notes://server/db/view');
        expect(plain.textContent).toBe('notes://server/db/view');
    });

    it('退避の表に無い番号のリンクは、リンクを外して文字だけを残す', () => {
        const viewer = viewerNamed('md: 表に無い番号');

        expect(viewer.querySelectorAll('a')).toHaveLength(0);
        expect(viewer.textContent).toContain('x と http://ph.invalid/6/');
    });

    it.each([
        ['md: UNC のリンクの中の数値文字参照', [[String.raw`file://\\server\share\a_bあc`, '共有']]],
        [
            'md: 平文の UNC の中の数値文字参照',
            [[String.raw`file://\\server\share\a_b`, String.raw`\\server\share\a_b`]]
        ],
        ['md: notes のリンクの中の数値文字参照', [['notes://server/db_x', 'ノーツ']]],
        ['md: 平文の notes の中の数値文字参照', [['notes://server/db_x', 'notes://server/db_x']]],
        [
            'notes: UNC・notes の中の数値文字参照',
            [
                [String.raw`file://\\server\share\a_b`, '共有'],
                [String.raw`file://\\server\share\c_d`, String.raw`\\server\share\c_d`],
                ['notes://server/e_f', 'notes://server/e_f'],
                ['notes://server/g_h', 'ノーツ']
            ]
        ]
    ])('%s: URL に書いた &#NNN; は、リンク先とリンクの文字の両方で文字になる', (name, expected) => {
        const links = Array.from(viewerNamed(name).querySelectorAll('a'));

        expect(links.map(link => [link.getAttribute('href'), link.textContent])).toEqual(expected);
    });

    it('URL に書いた 16 進・名前付きの文字参照は、リンク先とリンクの文字の両方で、書いたまま残る', () => {
        const links = Array.from(
            viewerNamed('notes: UNC・notes の中の 16 進・名前付きの文字参照').querySelectorAll('a')
        );

        expect(links.map(link => [link.getAttribute('href'), link.textContent])).toEqual([
            [String.raw`file://\\server\share\a&#x5F;b&amp;c`, String.raw`\\server\share\a&#x5F;b&amp;c`],
            ['notes://server/d&#x5F;e&amp;f', 'notes://server/d&#x5F;e&amp;f']
        ]);
    });

    it('UNC の画像のリンク先と、題の中の UNC に書いた &#NNN; は、文字になる', () => {
        const viewer = viewerNamed('md: UNC の画像と題の中の数値文字参照');

        expect(viewer.querySelector('img')!.getAttribute('src')).toBe(String.raw`\\server\share\a_b.png?thumbnail=1`);
        expect(viewer.querySelector('a')!.getAttribute('title')).toBe(String.raw`\\server\share\c_d`);
    });
});

describe('数値文字参照', () => {
    it('[md] でない本文に書いた &#NNN; は、文字に戻る', () => {
        const notes = viewerNamed('notes: 生の HTML').querySelector('div.notes')!;

        expect(notes.textContent).toBe('<b>x</b> & &amp; _');
    });

    it('[md] の本文の、エスケープされて文字のまま残る &#NNN; は、文字に戻る', () => {
        const viewer = viewerNamed('md: 文字の中の数値文字参照');

        expect(viewer.querySelector('strong')!.textContent).toBe('e_f');
        expect(viewerNamed('md: インラインコード').querySelectorAll('code')[2].textContent).toBe('a_b');
    });

    it('リンク・画像の属性の値の &#NNN; は、文字に直して書く', () => {
        const viewer = viewerNamed('md: 属性の中の数値文字参照');
        const anchor = viewer.querySelector('a')!;
        const image = viewer.querySelector('img')!;

        expect(anchor.getAttribute('href')).toBe('https://example.com/_a');
        expect(anchor.getAttribute('title')).toBe('t_u');
        expect(image.getAttribute('alt')).toBe('p_q');
        expect(image.getAttribute('title')).toBe('r_s');
    });

    it('[md] でない本文で、リンク・画像の属性の値の記号は、書いたとおりになる', () => {
        const viewer = viewerNamed('notes: 属性の中の記号');
        const anchor = viewer.querySelector('a')!;
        const image = viewer.querySelector('img')!;

        expect(anchor.getAttribute('href')).toBe('/items/1#top');
        expect(anchor.getAttribute('title')).toBe('a_b');
        expect(image.getAttribute('alt')).toBe('a_b');
        expect(image.getAttribute('title')).toBe('c*d');
    });
});

describe('[md] でない本文', () => {
    it('notes の枠の中に、最後に改行を付けて描く', () => {
        const notes = viewerNamed('notes: 平文').querySelector(':scope > div.notes')!;

        // リストや番号の印の後ろの空白は、Markdown として読まれないよう NBSP になる
        expect(notes.textContent!.replace(/\u00a0/g, ' ')).toBe(
            '一行目\n二行目 # 見出しでない * _ ~ | ` - リスト + 1. 番号 [ ] [x] ---'
        );
        expect(notes.lastElementChild!.localName).toBe('br');
    });
});
