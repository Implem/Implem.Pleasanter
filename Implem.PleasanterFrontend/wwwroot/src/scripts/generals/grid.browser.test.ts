import '../../test/browserGlobals';
import './grid.js';

import { describe, it, expect, afterEach } from 'vitest';
import jquery from 'jquery';

/**
 * generals/grid.js の $p.setDashboardGrid が、スクロールの処理を付ける先を、実ブラウザで確かめる。
 * ダッシュボードの一覧のパーツの表 (Grid_<パーツの ID>) にだけ付け、
 * リッチテキストの閲覧表示などの、id に Grid_ を含む要素や、Grid_ の後ろが数字でない要素には付けないことを見る。
 */

const $ = jquery;
const p = window.$p as unknown as {
    setDashboardGrid: () => void;
    dashboardPaging: (selector: string, target: unknown) => void;
};

/** ダッシュボードの部品の枠 (gridstack の .grid-stack-item) に、part を入れて置く */
function mountPart(part: string) {
    const item = document.createElement('div');
    item.className = 'grid-stack-item grid-test';
    item.innerHTML = `<div class="grid-stack-item-content">${part}</div>`;
    document.body.appendChild(item);
}

afterEach(() => {
    document.querySelectorAll('.grid-test').forEach(el => el.remove());
});

describe('ダッシュボードの一覧のパーツのスクロール', () => {
    it('一覧のパーツの表にだけ処理を付け、閲覧表示の、id に Grid_ を含む要素には付けない', () => {
        // 一覧のパーツ (DashboardUtilities.cs の形を縮めたもの)。セルの中に閲覧表示がある
        mountPart(
            '<div id="DashboardPart_5" class="dashboard-index-container"><table id="Grid_5" class="grid"><tbody><tr><td>' +
                '<div class="sun-editor-editable"><p id="user-content-5-Body-Grid_7">a</p></div>' +
                '</td></tr></tbody></table></div>'
        );
        // 一覧でない部品の中の閲覧表示
        mountPart(
            '<div id="DashboardPart_6"><div class="sun-editor-editable"><p id="user-content-5-Body-Grid_6">b</p></div></div>'
        );
        const selectors: string[] = [];
        p.dashboardPaging = selector => selectors.push(selector);

        p.setDashboardGrid();
        $('.grid-test').trigger('scroll');

        expect(selectors).toEqual(['Grid_5']);
    });

    it('一覧のパーツの中の、Grid_ の後ろが数字でない要素には付けない', () => {
        mountPart(
            '<div id="DashboardPart_5" class="dashboard-index-container"><table id="Grid_5" class="grid"><tbody><tr><td>' +
                '<span id="Grid_x">a</span><span id="Grid_5_1">b</span>' +
                '</td></tr></tbody></table></div>'
        );
        const selectors: string[] = [];
        p.dashboardPaging = selector => selectors.push(selector);

        p.setDashboardGrid();
        $('.grid-test').trigger('scroll');

        expect(selectors).toEqual(['Grid_5']);
    });

    it('一覧のパーツのセルの中の Markdown の閲覧表示の、id が Grid_ で始まる要素には付けない', () => {
        // 一覧のセルの Markdown の欄 (TdExtensions.cs と markdownField.ts の閲覧表示の形を縮めたもの)
        mountPart(
            '<div id="DashboardPart_5" class="dashboard-index-container"><table id="Grid_5" class="grid"><tbody><tr><td>' +
                '<div class="grid-title-body"><markdown-field><textarea disabled>c</textarea>' +
                '<div class="md-viewer md"><pre><code class="hljs language-x" id="Grid_8">c</code></pre></div>' +
                '</markdown-field></div>' +
                '</td></tr></tbody></table></div>'
        );
        const selectors: string[] = [];
        p.dashboardPaging = selector => selectors.push(selector);

        p.setDashboardGrid();
        $('.grid-test').trigger('scroll');

        expect(selectors).toEqual(['Grid_5']);
    });
});
