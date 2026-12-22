import './validator.browserGlobals';
import '../../../plugins/jquery.validate.min.js';
import '../_elements.js';
import './validator.js';

import { describe, it, expect, beforeAll, afterEach } from 'vitest';
import jquery from 'jquery';

/**
 * generals/validator/validator.js の検証の設定を、実ブラウザで確かめる。
 * jQuery Validation 本体 (src/plugins/jquery.validate.min.js) をそのまま使う。
 */

type ValidatorApi = {
    valid: () => boolean;
    validate: () => { elements: () => JQuery<HTMLElement> };
    rules: (command?: string, rule?: Record<string, unknown>) => Record<string, unknown>;
};

const $ = jquery;
const api = (selector: string) => $(selector) as unknown as JQuery<HTMLElement> & ValidatorApi;
const applyValidator = () => (window.$p as unknown as { applyValidator: () => void }).applyValidator();
const formValidate = ($form: JQuery<HTMLElement>, $control: JQuery<HTMLElement>) =>
    (
        window.$p as unknown as {
            formValidate: ($form: JQuery<HTMLElement>, $control: JQuery<HTMLElement>) => void;
        }
    ).formValidate($form, $control);

/** フォームを置く。属性の値は、HTML の解釈を通さずに attr で入れる */
function mountForm(html: string, attrs: Record<string, Record<string, string>> = {}) {
    const host = document.createElement('div');
    host.className = 'validator-test';
    host.innerHTML = html;
    document.body.appendChild(host);
    Object.entries(attrs).forEach(([selector, values]) => $(host).find(selector).attr(values));
    return host;
}

/** 欄のエラーの表示 (ライブラリが作る label) */
function errorLabel(id: string) {
    return document.getElementById(`${id}-error`);
}

beforeAll(async () => {
    // validator.js の $(function () { ... }) を済ませてから始める
    await new Promise<void>(resolve => $(() => resolve()));
});

afterEach(() => {
    document.querySelectorAll('.validator-test').forEach(el => el.remove());
});

describe('メッセージを文字として表示する', () => {
    it('正規表現のエラーメッセージが未設定のときは既定の文言を表示する', () => {
        mountForm(
            `<form id="F"><div class="container-normal">
                <input type="text" id="T" name="T" value="abc" data-validate-regex="^[0-9]+$">
            </div></form>`
        );
        applyValidator();

        expect(api('#F').valid()).toBe(false);
        expect(errorLabel('T')?.textContent).toBe('Der eingegebene Wert ist ungültig.');

        $('#T').val('123');
        expect(api('#F').valid()).toBe(true);
    });

    it('項目の設定から来るメッセージ (data-validate-regex-errormessage) のタグは、要素にならず文字として見える', () => {
        mountForm(
            `<form id="F"><div class="container-normal">
                <input type="text" id="T" name="T" value="x" data-validate-regex="^none$">
            </div></form>`,
            { '#T': { 'data-validate-regex-errormessage': '<b data-x="1">message</b>' } }
        );
        applyValidator();

        expect(api('#F').valid()).toBe(false);
        const label = errorLabel('T');
        expect(label?.textContent).toBe('<b data-x="1">message</b>');
        expect(label?.querySelector('b')).toBeNull();
    });

    it('ライブラリが欄から読むメッセージ (data-msg-*・title) も、文字として見える', () => {
        mountForm(
            `<form id="F"><div class="container-normal">
                <input type="text" id="D" name="D" value="" data-rule-required="true">
                <input type="text" id="R" name="R" value="" required>
            </div></form>`,
            {
                '#D': { 'data-msg-required': '<b>data message</b>' },
                '#R': { title: '<b>title message</b>' }
            }
        );
        applyValidator();

        expect(api('#F').valid()).toBe(false);
        expect(errorLabel('D')?.textContent).toBe('<b>data message</b>');
        expect(errorLabel('D')?.querySelector('b')).toBeNull();
        expect(errorLabel('R')?.textContent).toBe('<b>title message</b>');
        expect(errorLabel('R')?.querySelector('b')).toBeNull();
    });

    it('validate() を引数なしで先に呼んだフォームでも、メッセージは文字として見える', () => {
        mountForm(
            `<form id="G">
                <input type="text" id="G1" name="G1" value="">
            </form>`
        );
        api('#G').validate();
        api('#G1').rules('add', { required: true, messages: { required: '<b>message</b>' } });

        expect(api('#G').valid()).toBe(false);
        expect(errorLabel('G1')?.textContent).toBe('<b>message</b>');
        expect(errorLabel('G1')?.querySelector('b')).toBeNull();
    });
});

describe('$p.display の文言を、正しい文字で表示する', () => {
    it('文字参照を含む文言が、文字参照のままにならずに見える', () => {
        mountForm(
            `<form id="F"><div class="container-normal">
                <input type="text" id="Q" name="Q" value="" data-validate-required="1">
            </div></form>`
        );
        applyValidator();

        expect(api('#F').valid()).toBe(false);
        expect(errorLabel('Q')?.textContent).toBe('Dieses Feld muss ausgefüllt werden.');
    });

    it('{0} が、data-validate-maxlength の値に置き換わる', () => {
        mountForm(
            `<form id="F"><div class="container-normal">
                <input type="text" id="M" name="M" value="abcd" data-validate-maxlength="3">
            </div></form>`
        );
        applyValidator();

        expect(api('#F').valid()).toBe(false);
        expect(errorLabel('M')?.textContent).toBe('Bitte 3 Zeichen überprüfen.');
    });

    it('{0} が、ライブラリの書式 ($.validator.messages) でも置き換わる', () => {
        mountForm(
            `<form id="F"><div class="container-normal">
                <input type="text" id="L" name="L" value="abcd" maxlength="3">
            </div></form>`
        );
        applyValidator();

        expect(api('#F').valid()).toBe(false);
        expect(errorLabel('L')?.textContent).toBe('Bitte 3 Zeichen überprüfen.');
    });
});

describe('data-validate-equal-to は、要素の ID の形のときだけ規則にする', () => {
    const equalToForm = `<form id="F"><div class="container-normal">
            <input type="text" id="P" name="P" value="a">
            <input type="text" id="C" name="C" value="b">
        </div></form>`;

    it('ID の形なら、もう一方の欄と比べる', () => {
        mountForm(equalToForm, { '#C': { 'data-validate-equal-to': '#P' } });
        applyValidator();

        expect(api('#C').rules().equalTo).toBe('#P');
        expect(api('#F').valid()).toBe(false);
        expect(errorLabel('C')?.textContent).toBe('Der eingegebene Text stimmt nicht überein.');

        $('#C').val('a');
        expect(api('#F').valid()).toBe(true);
    });

    it.each(['<b>P</b>', '.P', '#P, #C', 'P', '#'])('ID の形でない値 (%s) は、規則にしない', value => {
        mountForm(equalToForm, { '#C': { 'data-validate-equal-to': value } });
        applyValidator();

        expect(api('#C').rules().equalTo).toBeUndefined();
        expect(api('#F').valid()).toBe(true);
    });
});

describe('リッチテキストの閲覧表示の中の入力欄は、検証しない', () => {
    // richTextEditor.ts の viewerInit が作る形: rt-editor > div > div.sun-editor-editable > 保存された本文
    const richTextForm = (formId: string) => `<form id="${formId}">
            <div class="container-normal">
                <input type="text" id="${formId}Normal" name="${formId}Normal" value="" data-rule-required="true">
            </div>
            <div class="container-normal">
                <rt-editor>
                    <textarea id="${formId}Body" name="${formId}Body" data-validate-required="1"></textarea>
                    <div><div class="sun-editor-editable">
                        <p><input type="text" id="${formId}Inner" name="${formId}Inner" value="" data-rule-required="true"></p>
                    </div></div>
                </rt-editor>
            </div>
        </form>`;

    it('閲覧表示の中の入力欄は検証せず、外の欄とリッチテキストの値の欄は今までどおり検証する', () => {
        mountForm(richTextForm('F'));
        applyValidator();

        expect(api('#F').valid()).toBe(false);
        expect(errorLabel('FNormal')).not.toBeNull();
        expect(errorLabel('FBody')).not.toBeNull();
        expect(errorLabel('FInner')).toBeNull();
        expect(api('#F').validate().elements().filter('#FInner').length).toBe(0);
    });

    it('validate() を引数なしで先に呼んだフォームでも、閲覧表示の中の入力欄は検証しない', () => {
        mountForm(richTextForm('G'));
        api('#G').validate();

        expect(api('#G').valid()).toBe(false);
        expect(errorLabel('GNormal')).not.toBeNull();
        expect(errorLabel('GInner')).toBeNull();
    });
});

describe('アプリが data-validate-* から規則を足すときも、閲覧表示の中の入力欄は対象にしない', () => {
    /** 閲覧表示の中に、ふつうの欄と同じ name の入力欄を置く (ふつうの欄より後ろ) */
    function mountSameNameForm(innerAttrs: Record<string, string>) {
        return mountForm(
            `<form id="F">
                <div class="container-normal">
                    <input type="text" id="Normal" name="Shared" value="x" data-validate-regex="^a$">
                    <input type="text" id="Other" name="Other" value="y">
                </div>
                <div class="container-normal">
                    <rt-editor>
                        <textarea id="Body" name="Body"></textarea>
                        <div><div class="sun-editor-editable">
                            <p><input type="text" id="Inner" name="Shared" value=""></p>
                        </div></div>
                    </rt-editor>
                </div>
                <div class="container-normal">
                    <input type="text" id="Last" name="Last" value="abcd" data-validate-maxlength="3">
                </div>
            </form>`,
            {
                '#Normal': { 'data-validate-regex-errormessage': 'normal message' },
                '#Inner': innerAttrs
            }
        );
    }

    it('同じ name のふつうの欄の規則・メッセージは変わらない', () => {
        mountSameNameForm({
            'data-validate-required': '1',
            'data-validate-equal-to': '#Other',
            'data-validate-regex': '^b$',
            'data-validate-regex-errormessage': 'inner message'
        });
        applyValidator();

        expect(api('#Normal').rules()).toEqual({ c_regex: '^a$' });
        expect(api('#F').valid()).toBe(false);
        expect(errorLabel('Normal')?.textContent).toBe('normal message');

        $('#Normal').val('a');
        $('#Last').val('abc');
        expect(api('#F').valid()).toBe(true);
    });

    it('閲覧表示の中の欄の規則が読めなくても、applyValidator は止まらず、後ろの欄に規則が付く', () => {
        // アプリが足す規則 (required) とは別の data-rule-email の depends に、セレクタとして読めない値を入れる
        mountSameNameForm({
            'data-validate-required': '1',
            'data-rule-email': '{"depends":"[["}'
        });

        expect(() => applyValidator()).not.toThrow();
        expect(api('#Last').rules().maxlength).toBe(3);
        expect(api('#F').valid()).toBe(false);
        expect(errorLabel('Last')?.textContent).toBe('Bitte 3 Zeichen überprüfen.');
    });
});

describe('formValidate は、プロセスの規則を閲覧表示の外の欄に付ける', () => {
    it('閲覧表示の中に、ふつうの欄と同じ ID の要素が前にあっても、ふつうの欄に規則が付き、検証が働く', () => {
        // $p.getControl は #Columns と #ReferenceType から ID (Issues_ClassA) を組み立てる
        mountForm(
            `<input type="hidden" id="Columns">
            <input type="hidden" id="ReferenceType" value="Issues">
            <form id="F">
                <div class="container-normal">
                    <rt-editor>
                        <textarea id="Body" name="Body"></textarea>
                        <div><div class="sun-editor-editable">
                            <p><input type="text" id="Issues_ClassA" name="Inner" value=""></p>
                        </div></div>
                    </rt-editor>
                </div>
                <div class="container-normal">
                    <input type="text" id="Issues_ClassA" name="Issues_ClassA" class="normal" value="x">
                </div>
                <button type="button" id="Process"></button>
            </form>`,
            {
                '#Columns': { value: JSON.stringify([{ ColumnName: 'ClassA', LabelText: 'Class A' }]) },
                '#Process': {
                    'data-validations': JSON.stringify([
                        {
                            ColumnName: 'ClassA',
                            ClientRegexValidation: '^a$',
                            RegexValidationMessage: 'process message'
                        }
                    ])
                }
            }
        );
        applyValidator();
        formValidate($('#F'), $('#Process'));

        expect(api('#Issues_ClassA.normal').rules()).toEqual({ c_regex: '^a$' });
        expect(api('#F').valid()).toBe(false);
        expect($('#F .normal').closest('.container-normal').find('label.error').text()).toBe('process message');

        $('#F .normal').val('a');
        expect(api('#F').valid()).toBe(true);
    });
});
