import '../../test/browserGlobals';
import './_data.js';

import { describe, it, expect, afterEach } from 'vitest';
import jquery from 'jquery';

/**
 * generals/_data.js の $p.setMustData が、送るデータに入れる要素を、実ブラウザで確かめる。
 * 新規作成・一括更新ではフォームのコントロールの値を全部、そのほかでは always-send のものを入れ、
 * リッチテキスト・Markdown の閲覧表示の中の本文の要素は、class・id がコントロールと似た形でも入れないことを見る。
 */

const $ = jquery;
const p = window.$p as unknown as {
    setMustData: ($form: JQuery, action?: string) => void;
    getData: () => Record<string, unknown>;
    tableName: () => string;
};

/** フォームのコントロール (HtmlControls.cs の形を縮めたもの) */
const CONTROLS =
    '<input id="Issues_ClassA" class="control-textbox" value="a-1">' +
    '<select id="Issues_ClassB" class="control-dropdown"><option value="b-1" selected>b-1</option></select>' +
    '<input type="checkbox" id="Issues_CheckA" class=" always-send control-checkbox" checked>' +
    '<input id="Issues_NumA" class="control-spinner control-auto-postback" value="5">' +
    '<textarea id="Issues_DescriptionA" class="control-textarea">d-1</textarea>' +
    '<span id="Issues_ClassC" class="control-text always-send" data-value="c-1">c-1</span>' +
    '<span id="Issues_ClassD" class="control-text">d-1</span>';

/**
 * リッチテキストの閲覧表示 (richTextEditor.ts の viewerInit が描く形)。
 * 本文の要素の id には前置きが付き、前置きの後ろがコントロールと同じ列を指す
 */
const RICH_TEXT_VIEWER =
    '<rt-editor><textarea id="Issues_Body" data-readonly="1">body</textarea>' +
    '<div class="sun-editor-editable">' +
    '<ol><li class="se-control-x" id="user-content-5-Body-Issues_ClassA" value="7">x</li></ol>' +
    '<p><span class="se-control-y" id="user-content-5-Body-Issues_NumA">9</span></p>' +
    '<p class="control-z" id="user-content-5-Body-Issues_ClassB">z</p>' +
    '</div></rt-editor>';

/**
 * Markdown の欄 (HtmlControls.cs の MarkDown と、markdownField.ts の閲覧表示の形)。
 * 欄の textarea はコントロールとして送る。閲覧表示の中の本文の要素は、class に control- を含み、
 * id がコントロールと同じ列を指す
 */
const MARKDOWN_FIELD =
    '<markdown-field><textarea id="Issues_DescriptionB" class="control-markdown">m-1</textarea>' +
    '<div class="md-viewer md">' +
    '<pre><code class="hljs language-x control-w" id="Issues_CheckA">w</code></pre>' +
    '<ol><li class="control-v" id="Issues_NumA" value="8">v</li></ol>' +
    '</div></markdown-field>';

/** 更新などのときも送る (always-send) コントロール */
const ALWAYS_SEND_CONTROLS =
    '<input id="Issues_ClassA" class="control-textbox always-send" value="a-1">' +
    '<input id="Issues_NumA" class="control-spinner" data-always-send="1" value="5">' +
    '<input id="Issues_ClassB" class="control-textbox" value="b-1">';

/**
 * Markdown の欄の閲覧表示の中に、always-send の class・data-always-send を持ち、
 * id が always-send のコントロールと同じ列を指す本文の要素
 */
const MARKDOWN_FIELD_ALWAYS_SEND =
    '<markdown-field><textarea id="Issues_DescriptionB" class="control-markdown">m-1</textarea>' +
    '<div class="md-viewer md">' +
    '<pre><code class="hljs language-x always-send" id="Issues_ClassA">w</code></pre>' +
    '<ol><li data-always-send="1" id="Issues_NumA" value="8">v</li></ol>' +
    '</div></markdown-field>';

/** 送信するデータ ($p.getData が返す物) */
let data: Record<string, unknown>;

/** フォームに html を置き、action の形で $p.setMustData を呼ぶ */
function setMustData(html: string, action: string | undefined) {
    const $form = $('<form class="must-data-test"></form>').html(html).appendTo(document.body);
    data = {};
    p.getData = () => data;
    p.tableName = () => 'Issues';
    p.setMustData($form, action);
}

/** 新規作成で送るコントロールの値 (読み取り専用の span は always-send のものだけ) */
const CREATE_DATA = {
    Issues_ClassA: 'a-1',
    Issues_ClassB: 'b-1',
    Issues_CheckA: true,
    Issues_NumA: '5',
    Issues_DescriptionA: 'd-1',
    Issues_ClassC: 'c-1'
};

/** 一括更新で送るコントロールの値 (読み取り専用の span も送る) */
const BULK_UPDATE_DATA = {
    ...CREATE_DATA,
    Issues_ClassD: 'd-1'
};

/** Markdown の欄の値 */
const MARKDOWN_DATA = {
    Issues_DescriptionB: 'm-1'
};

afterEach(() => {
    document.querySelectorAll('.must-data-test').forEach(el => el.remove());
});

describe('新規作成のとき送るデータ', () => {
    it('フォームのコントロールの値を全部入れる', () => {
        setMustData(CONTROLS, 'create');

        expect(data).toEqual(CREATE_DATA);
    });

    it('リッチテキストの閲覧表示の中の要素は入れない', () => {
        setMustData(CONTROLS + RICH_TEXT_VIEWER, 'create');

        expect(data).toEqual(CREATE_DATA);
    });

    it('Markdown の欄の値は入れ、閲覧表示の中の要素は入れない', () => {
        setMustData(CONTROLS + MARKDOWN_FIELD, 'create');

        expect(data).toEqual({ ...CREATE_DATA, ...MARKDOWN_DATA });
    });
});

describe('一括更新のとき送るデータ', () => {
    it('フォームのコントロールの値を全部入れる', () => {
        setMustData(CONTROLS, 'BulkUpdate');

        expect(data).toEqual(BULK_UPDATE_DATA);
    });

    it('リッチテキストの閲覧表示の中の要素は入れない', () => {
        setMustData(CONTROLS + RICH_TEXT_VIEWER, 'BulkUpdate');

        expect(data).toEqual(BULK_UPDATE_DATA);
    });

    it('Markdown の欄の値は入れ、閲覧表示の中の要素は入れない', () => {
        setMustData(CONTROLS + MARKDOWN_FIELD, 'BulkUpdate');

        expect(data).toEqual({ ...BULK_UPDATE_DATA, ...MARKDOWN_DATA });
    });
});

describe('新規作成・一括更新でないとき送るデータ', () => {
    it('always-send のコントロールの値だけを入れる', () => {
        setMustData(ALWAYS_SEND_CONTROLS, undefined);

        expect(data).toEqual({
            Issues_ClassA: 'a-1',
            Issues_NumA: '5'
        });
    });

    it('Markdown の閲覧表示の中の、always-send の要素は入れない', () => {
        setMustData(ALWAYS_SEND_CONTROLS + MARKDOWN_FIELD_ALWAYS_SEND, undefined);

        expect(data).toEqual({
            Issues_ClassA: 'a-1',
            Issues_NumA: '5'
        });
    });
});
