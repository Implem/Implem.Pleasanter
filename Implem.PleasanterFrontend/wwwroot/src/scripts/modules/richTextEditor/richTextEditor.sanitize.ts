import DOMPurify from 'dompurify';

/**
 * リッチテキストの閲覧表示 (読み取り専用・disabled・スマートデザインのビューア) に描く HTML を絞る。
 *
 * 閲覧表示は、保存された本文をエディタを通さずにページの DOM へ描く。ページ全体から要素を探す処理が
 * 本文の要素をアプリの要素と取り違えないよう、次のように絞る。
 * - フォームの部品のタグを残さない (中の文字は残す)
 * - style のタグを残さない (中の文字も残さない)
 * - id・name は、本文ごとの前置き (user-content-<本文の印>-) を必ず 1 回付けて残す。
 *   本文の中の飛び先を指すページ内リンク (a の href="#…") も、同じ前置きの形に書き換えて対にする
 * - ページの要素を id で指す属性 (for・headers・aria-controls など) と、popover 系・commandfor・command を残さない
 * - data-* のうち、SunEditor が使う data-se-* 以外を残さない
 * - class の語のうち、SunEditor が残す語 (既定の allowedClassName と同じ規則) 以外を残さない
 *
 * ほかのタグは DOMPurify の既定で絞る (script・iframe などは既定で落ちる)。
 * 編集中のエディタの内容は、SunEditor 自身の許可リストで絞られるので、ここは通らない。
 */
const VIEWER_SANITIZE_CONFIG = {
    // DOMPurify の既定では target を落とすため、別タブで開くリンクを保つ
    ADD_ATTR: ['target', 'rel'],
    // id・name の前置きはフックが付ける。この指定は、フックより後で、VIEWER_NAMED_PROP_PREFIX で
    // 始まらない値にだけ同じ前置きを付けるので、フックの付けた前置きの上には重ならない。
    // DOMPurify は、前置きの付いた後の値が document・form の組み込みのプロパティの名前と同じなら落とす
    // (SANITIZE_DOM の既定)。前置きの付いた値は、組み込みの名前とも、ページの要素の id・name とも重ならない
    SANITIZE_NAMED_PROPS: true,
    FORBID_TAGS: [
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
        'dialog',
        // ページ全体に効くので、本文から入れさせない (SunEditor は style のタグを書かない)
        'style'
    ],
    // id を値に取る属性は、値が前置きの付かない id のままで、本文の中でなくページの要素を指す。
    // popover・command は、それぞれ popovertarget・commandfor と組で使う属性
    FORBID_ATTR: [
        'for',
        'popover',
        'popovertarget',
        'popovertargetaction',
        'commandfor',
        'command',
        'headers',
        'list',
        'aria-activedescendant',
        'aria-controls',
        'aria-describedby',
        'aria-details',
        'aria-errormessage',
        'aria-flowto',
        'aria-labelledby',
        'aria-owns'
    ]
};

/**
 * 本文の id・name に付く前置きの頭。DOMPurify の SANITIZE_NAMED_PROPS が付ける文字列 (DOMPurify の側では変えられない) と同じ。
 * 本文ごとの前置きは、この後ろに本文の印と - を足した形 (user-content-<本文の印>-) にする。
 */
const VIEWER_NAMED_PROP_PREFIX = 'user-content-';

/** 残す class の語 (SunEditor 3 の既定の allowedClassName と同じ規則) */
const VIEWER_ALLOWED_CLASS = /^__se__|^se-|^katex|^MathJax|^language-/;

/** 残す data-* (SunEditor が使う data-se-*) */
const VIEWER_ALLOWED_DATA_ATTR = /^data-se-/;

/** HTML の名前空間 (ページ内リンクの書き換えと、a の name の飛び先は、HTML の a だけが対象) */
const HTML_NAMESPACE = 'http://www.w3.org/1999/xhtml';

/** 描いている本文の前置き (sanitizeViewerHtml の呼び出しの間だけ使う) */
let currentPrefix = VIEWER_NAMED_PROP_PREFIX;

/** パーセントデコードした値を返す (デコードできない値は null) */
function decodeFragment(value: string): string | null {
    try {
        return decodeURIComponent(value);
    } catch {
        return null;
    }
}

/**
 * 整えた後の本文 (body) の中で、ページ内リンク (HTML の a の href="#…") が本文の中の飛び先を指すとき、
 * href を、その飛び先の前置きの付いた値を指す形に書き換える。
 * 飛び先は、整えた後に残った要素の id と、HTML の a の name (どちらも前置きの付いた値) で決める。
 * 落とされた要素・属性の名前は飛び先に数えない。
 * 照合はブラウザと同じ順に行う。href のフラグメントを URL の形 (ブラウザがパーセントエンコードした形) で
 * 飛び先の元の値と比べ、無ければパーセントデコードした値で比べる。書き換えた href も、当たったのと同じ
 * 照合で前置きの付いた飛び先に当たるよう、URL の形で当たったときは、その値に前置きを付け、デコードした
 * 値で当たったときは、飛び先の元の値をエンコードして前置きを付ける (ブラウザのデコードで元の値に戻る)。
 * 前置きは英数字と -・_ だけで、エンコード・デコードで形が変わらない。
 * 本文の中に無い名前 (#top・ページの要素の id など) を指すもの・# だけのもの・# で始まらないもの
 * (別のページの …#abc など) は変えない。
 * 自分のページを完全な URL で指すもの (https://…/items/1#abc など) も # で始まらないので変えず、
 * 前置きの付いた飛び先と対にならない。
 */
function prefixInPageLinks(body: HTMLElement) {
    const targets = new Set<string>();
    const addTarget = (value: string | null) => {
        if (value?.startsWith(currentPrefix)) targets.add(value.slice(currentPrefix.length));
    };
    body.querySelectorAll('[id]').forEach(element => addTarget(element.getAttribute('id')));
    body.querySelectorAll('a[name]').forEach(element => {
        if (element.namespaceURI === HTML_NAMESPACE) addTarget(element.getAttribute('name'));
    });
    if (targets.size === 0) return;
    body.querySelectorAll('a[href^="#"]').forEach(link => {
        if (link.namespaceURI !== HTML_NAMESPACE) return;
        const href = link.getAttribute('href')!;
        if (href === '#') return;
        // ブラウザが照合に使う、パーセントエンコードした形のフラグメント
        const fragment = new URL(href, document.baseURI).hash.slice(1);
        if (targets.has(fragment)) {
            link.setAttribute('href', `#${currentPrefix}${fragment}`);
            return;
        }
        const decoded = decodeFragment(fragment);
        if (decoded !== null && targets.has(decoded)) {
            link.setAttribute('href', `#${currentPrefix}${encodeURIComponent(decoded)}`);
        }
    });
}

/**
 * ページ内リンク (HTML の a の href="#…") が、本文の前置き (user-content-<scope>-) の付いた値を指すとき、
 * 飛び先の照合に使う値を、ブラウザと同じ順 (URL の形のフラグメント、パーセントデコードした値) に返す。
 * そうでないリンク (本文の外を指すもの・# だけのもの・# で始まらないもの) は、空の配列を返す。
 */
function inPageLinkValues(link: Element, scope: string): string[] {
    if (link.namespaceURI !== HTML_NAMESPACE) return [];
    const href = link.getAttribute('href');
    if (!href?.startsWith('#')) return [];
    const prefix = `${VIEWER_NAMED_PROP_PREFIX}${scope}-`;
    const fragment = new URL(href, document.baseURI).hash.slice(1);
    return [fragment, decodeFragment(fragment)].filter((value): value is string => !!value?.startsWith(prefix));
}

/** ページ内リンクが、本文の前置き (user-content-<scope>-) の付いた値を指すかを返す */
export function isViewerInPageLink(link: Element, scope: string): boolean {
    return inPageLinkValues(link, scope).length > 0;
}

/**
 * 本文の前置き (user-content-<scope>-) の付いた値を指すページ内リンクの、飛び先を返す。
 * 照合は prefixInPageLinks と同じく、ブラウザと同じ順に行う。href のフラグメントを URL の形で、無ければ
 * パーセントデコードした値で、それぞれ要素の id、HTML の a の name の順に探す。
 * 探すのは container の中だけ (一覧の行のように、同じ形の本文がほかにあっても、そちらへは行かない)。
 * 見つからなければ null。
 */
export function findInPageLinkTarget(container: Element, link: Element, scope: string): Element | null {
    for (const value of inPageLinkValues(link, scope)) {
        const target =
            [...container.querySelectorAll('[id]')].find(element => element.getAttribute('id') === value) ??
            [...container.querySelectorAll('a[name]')].find(
                element => element.namespaceURI === HTML_NAMESPACE && element.getAttribute('name') === value
            );
        if (target) return target;
    }
    return null;
}

/**
 * 閲覧表示の専用の DOMPurify。
 * addHook はその実体の sanitize すべてに効くため、既定の実体 (Markdown の閲覧表示が使う) と分ける。
 */
const viewerPurify = DOMPurify(window);

viewerPurify.addHook('uponSanitizeAttribute', (_, data) => {
    if (data.attrName === 'id' || data.attrName === 'name') {
        // 元の値が前置きの形でも、本文ごとの前置きを必ず 1 回付ける
        data.attrValue = `${currentPrefix}${data.attrValue}`;
    } else if (data.attrName === 'class') {
        const kept = data.attrValue
            .split(/\s+/)
            .filter(name => VIEWER_ALLOWED_CLASS.test(name))
            .join(' ');
        if (kept) {
            data.attrValue = kept;
        } else {
            data.keepAttr = false;
        }
    } else if (data.attrName.startsWith('data-') && !VIEWER_ALLOWED_DATA_ATTR.test(data.attrName)) {
        data.keepAttr = false;
    }
});

// 別タブで開くリンクに、既存の rel (nofollow など) を残したまま noopener・noreferrer を足す
// (開いた先のページから window.opener で元のページを操作させない)
viewerPurify.addHook('afterSanitizeAttributes', node => {
    // target の値は、HTML の a では大文字・小文字を区別せずに照合する
    if (!node.matches('a[target="_blank"]')) return;
    const rel = new Set((node.getAttribute('rel') ?? '').split(/\s+/).filter(Boolean));
    rel.add('noopener');
    rel.add('noreferrer');
    node.setAttribute('rel', [...rel].join(' '));
});

/**
 * 閲覧表示に描く HTML を返す。
 * scope は本文の印 (acquireViewerScope が返す値)。id・name と、本文の中の飛び先を指す href に、
 * user-content-<scope>- を付ける。保存された元の本文を渡すので、描き直しても前置きは 1 回だけになる。
 * ビューアの出力の期待値をテストで作れるよう、モジュールの関数として公開している。
 */
export function sanitizeViewerHtml(html: string, scope: string): string {
    currentPrefix = `${VIEWER_NAMED_PROP_PREFIX}${scope}-`;
    try {
        // 整えた後の body を受け取り、ページ内リンクを書き換えてから、DOMPurify と同じく innerHTML で文字列にする
        // (本文の解析は DOMPurify の 1 回だけ)
        // RETURN_DOM のときは body 要素が返る。body 要素ができない本文 (frameset だけの本文など) では null が返るので、
        // 文字列で返すときの DOMPurify と同じく、空文字にする
        const body = viewerPurify.sanitize(html, {
            ...VIEWER_SANITIZE_CONFIG,
            RETURN_DOM: true
        }) as HTMLElement | null;
        if (!body) return '';
        prefixInPageLinks(body);
        return body.innerHTML;
    } finally {
        currentPrefix = VIEWER_NAMED_PROP_PREFIX;
    }
}

/** 画面の中で、本文の印に使う番号 (レコード ID・項目名が取れないとき、印が重なったときに使う) */
let viewerSequence = 0;

/** 画面に描いている閲覧表示の、本文の印 */
const scopesInUse = new Set<string>();

/** 印に使える文字 (英数字) だけを残す */
function scopePart(value: string | null | undefined): string {
    return (value ?? '').replace(/[^0-9A-Za-z]/g, '');
}

/**
 * 閲覧表示ごとに、画面の中で重ならない本文の印を返す。形は <レコード ID>-<項目名>。
 * - レコード ID: 一覧の行 (tr[data-id]) の中なら行の ID、それ以外はページの #Id の値 (0 は無いと見なす)。
 *   #Id は描いた時点の値を読むので、表示しているレコードの ID と一致するとは限らない
 *   (新規作成の画面ではサイトの ID になるなど)。印は重ならないための値で、レコードを指す値ではない
 * - 項目名: textarea の id (<参照の型>_<項目名>…) の 2 つ目。_ が無い id はそのまま
 * 取れない部分は、画面の中の番号 (n<番号>) で代える。
 * 同じ印が画面に既にあれば (履歴の一覧・同じサイトの一覧のパーツが 2 つなど)、_<番号> を足す。
 * レコード ID・項目名・番号には英数字しか入らず、- と _ は区切りにだけ使うので、前置きと元の値の境は
 * 1 通りに決まり、本文に書いた値で、ほかの本文の前置きの付いた値を作れない。
 * 要素が画面から外れたら、releaseViewerScope で返す。
 */
export function acquireViewerScope(element: Element, controller: HTMLTextAreaElement): string {
    const rowId = element.closest('tr[data-id]')?.getAttribute('data-id');
    const pageId = (document.querySelector('#Id') as HTMLInputElement | null)?.value;
    const recordId = scopePart(rowId ?? (pageId === '0' ? '' : pageId)) || `n${++viewerSequence}`;
    const fieldName = scopePart(controller.id.split('_')[1] ?? controller.id) || `n${++viewerSequence}`;
    const base = `${recordId}-${fieldName}`;
    let scope = base;
    while (scopesInUse.has(scope)) {
        scope = `${base}_${++viewerSequence}`;
    }
    scopesInUse.add(scope);
    return scope;
}

/** acquireViewerScope で受け取った印を返す */
export function releaseViewerScope(scope: string) {
    scopesInUse.delete(scope);
}
