import jquery from 'jquery';

/**
 * validator.browser.test.ts 用。jquery.validate.min.js と validator.js は、
 * 読み込んだ時点でグローバルの jQuery と $p を使うため、それより先に用意する。
 * (ES の import は書いた順に評価されるので、テストでは最初に import する)
 *
 * display() の文言は、本物の display.ts と同じく HTML の文字参照を含む形にしておく。
 */
export const displays: Record<string, string> = {
    ValidationFormat: 'Der eingegebene Wert ist ung&#252;ltig.',
    ValidateRequired: 'Dieses Feld muss ausgef&#252;llt werden.',
    ValidateMaxLength: 'Bitte {0} Zeichen &#252;berpr&#252;fen.',
    ValidateEqualTo: 'Der eingegebene Text stimmt nicht &#252;berein.'
};

Object.assign(window, { $: jquery, jQuery: jquery });
window.$p = {
    display: (id: string) => displays[id] ?? id
} as unknown as Window['$p'];
