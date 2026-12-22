import jquery from 'jquery';

/**
 * generals の JS (separate.js・grid.js など) を browser のテストで読み込む前に、
 * それらが読み込んだ時点・呼ばれた時点で使うグローバルの jQuery と $p を用意する。
 * (ES の import は書いた順に評価されるので、テストでは最初に import する)
 */
Object.assign(window, {
    $: jquery,
    jQuery: jquery
});
window.$p = {} as unknown as Window['$p'];
