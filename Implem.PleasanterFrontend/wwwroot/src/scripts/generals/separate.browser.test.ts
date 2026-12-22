import '../../test/browserGlobals';
import './separate.js';

import { describe, it, expect, afterEach } from 'vitest';
import jquery from 'jquery';

/**
 * generals/separate.js の、分割のダイアログの作業量の合計を、実ブラウザで確かめる。
 * ページのほかの所 (リッチテキストの閲覧表示など) に、id に SeparateWorkValue_ を含む要素があっても、
 * ダイアログの欄だけを合計することを見る。作業量の変更・分割数の変更 (spin・change)・
 * 作業量が元の作業量を超えたときの合計し直しの、どの経路でも同じであることを見る。
 */

const $ = jquery;
const p = window.$p as unknown as {
    separateSettings: () => void;
    getData: () => Record<string, unknown>;
};

/**
 * 分割のダイアログ (HtmlSeparates.cs の形を縮めたもの)。元の作業量は 10。欄は 2 つ見えていて、1 つ隠れている。
 * 分割数を変えると、separate.js が .item に hidden の class を付け外しする
 */
const DIALOG =
    '<style>#SeparateSettings .hidden { display: none; }</style>' +
    '<div id="SeparateSettings">' +
    '<input id="SeparateNumber" value="3">' +
    '<div class="item both"><input id="SeparateTitle_1" value="t-1">' +
    '<span id="SourceWorkValue" data-value="10">10</span><input type="hidden" id="WorkValueUnit" value="h"></div>' +
    '<div class="item both"><input id="SeparateWorkValue_2" value="0"></div>' +
    '<div class="item both"><input id="SeparateWorkValue_3" value="0"></div>' +
    '<div class="item both hidden"><input id="SeparateWorkValue_4" value="5"></div>' +
    '</div>';

/** ダイアログの外に置く、id に SeparateWorkValue_ を含み、値を持つ要素 (閲覧表示が描く形と、前置きの無い形) */
const OUTSIDE_ELEMENTS =
    '<div class="sun-editor-editable"><ol>' +
    '<li id="user-content-5-Body-SeparateWorkValue_2" value="7">a</li>' +
    '<li id="SeparateWorkValue_9" value="4">b</li>' +
    '</ol></div>';

/** 送信するデータ ($p.getData が返す物) */
let data: Record<string, unknown>;

/** ダイアログの前に otherHtml を置き、分割の処理を付ける */
async function mount(otherHtml: string) {
    const host = document.createElement('div');
    host.className = 'separate-test';
    host.innerHTML = otherHtml + DIALOG;
    document.body.appendChild(host);
    data = {};
    p.getData = () => data;
    p.separateSettings();
    // separateSettings は $(function () { ... }) の中で欄に処理を付けるので、それを済ませる
    await new Promise<void>(resolve => $(() => resolve()));
}

function changeWorkValue(id: string, value: string) {
    $(`#${id}`).val(value).trigger('change');
}

afterEach(() => {
    document.querySelectorAll('.separate-test').forEach(el => el.remove());
});

describe('分割の作業量の合計', () => {
    it('ダイアログの、見えている欄を合計し、残りを元の作業量に入れる', async () => {
        await mount('');

        changeWorkValue('SeparateWorkValue_2', '3');
        changeWorkValue('SeparateWorkValue_3', '2');

        expect($('#SourceWorkValue').text()).toBe('5h');
        expect(data.SourceWorkValue).toBe(5);
    });

    it('ダイアログの外に、id に SeparateWorkValue_ を含み、値を持つ要素があっても、合計に入れない', async () => {
        await mount(OUTSIDE_ELEMENTS);

        changeWorkValue('SeparateWorkValue_2', '3');

        expect($('#SourceWorkValue').text()).toBe('7h');
        expect(data.SourceWorkValue).toBe(7);
    });

    it('分割数を change で変えると、見えるようになった欄も合計し、ダイアログの外の要素は入れない', async () => {
        await mount(OUTSIDE_ELEMENTS);
        changeWorkValue('SeparateWorkValue_2', '3');
        changeWorkValue('SeparateWorkValue_3', '2');

        $('#SeparateNumber').val('4').trigger('change');

        // 3 + 2 + 5 (隠れていた欄) = 10
        expect($('#SourceWorkValue').text()).toBe('0h');
        expect(data.SourceWorkValue).toBe(0);
    });

    it('分割数を spin で減らすと、隠れた欄を合計から外し、ダイアログの外の要素は入れない', async () => {
        await mount(OUTSIDE_ELEMENTS);
        changeWorkValue('SeparateWorkValue_2', '3');
        changeWorkValue('SeparateWorkValue_3', '2');

        $('#SeparateNumber').trigger('spin', [{ value: 2 }]);

        // 見えている欄は SeparateWorkValue_2 だけ
        expect($('#SourceWorkValue').text()).toBe('7h');
        expect(data.SourceWorkValue).toBe(7);
    });

    it('作業量が元の作業量を超えると、その欄を残りの値に戻して合計し直し、ダイアログの外の要素は入れない', async () => {
        await mount(OUTSIDE_ELEMENTS);
        changeWorkValue('SeparateWorkValue_2', '3');

        const event = $.Event('spin');
        $('#SeparateWorkValue_3').trigger(event, [{ value: 9 }]);

        // 3 + 9 は 10 を超えるので、SeparateWorkValue_3 を 10 - 3 = 7 に戻す
        expect(event.isDefaultPrevented()).toBe(true);
        expect($('#SeparateWorkValue_3').val()).toBe('7');
        expect($('#SourceWorkValue').text()).toBe('0h');
        expect(data.SourceWorkValue).toBe(0);
    });
});
