import $ from 'jquery';

/**
 * generals のスクリプトは、実行時にグローバルの $ (jQuery) を使う。
 * テストで generals のスクリプトを import する前に、このモジュールを import して、$ を用意する。
 * (import は書いた順に評価されるため、generals のスクリプトより先に書く)
 */
const w = window as unknown as Record<string, unknown>;
w.$ = $;
w.jQuery = $;
