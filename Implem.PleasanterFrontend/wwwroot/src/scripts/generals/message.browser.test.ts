import '../../test/browserGlobals';
import './message.js';

import { describe, it, expect, afterEach } from 'vitest';

/**
 * generals/message.js の $p.clearMessage が空にする先を、実ブラウザで確かめる。
 * ページのメッセージの欄は空にし、本文の閲覧表示 (リッチテキスト・Markdown) の中の、
 * class に message を含む要素は、そのまま残すことを見る。
 */

const p = window.$p as unknown as {
    clearMessage: () => void;
};

/** ページの一部を置く (テストごとに外す) */
function mount(html: string) {
    const host = document.createElement('div');
    host.className = 'clear-test';
    host.innerHTML = html;
    document.body.appendChild(host);
}

afterEach(() => {
    document.querySelectorAll('.clear-test').forEach(el => el.remove());
});

describe('メッセージを消す', () => {
    it('ページのメッセージの欄は空にし、閲覧表示の中の、class に message を含む要素は残す', () => {
        mount(
            '<div id="Message" class="message"><div><span class="body alert-error">page</span></div></div>' +
                // リッチテキストの閲覧表示 (richTextEditor.ts の形を縮めたもの)
                '<rt-editor><textarea disabled></textarea><div><div class="sun-editor-editable">' +
                '<p class="se-message">rich</p></div></div></rt-editor>' +
                // Markdown の閲覧表示 (markdownField.ts の形を縮めたもの)
                '<markdown-field><textarea disabled></textarea><div class="md-viewer md">' +
                '<p class="message-note">md</p></div></markdown-field>'
        );

        p.clearMessage();

        expect(document.getElementById('Message')!.innerHTML).toBe('');
        expect(document.querySelector('.se-message')!.textContent).toBe('rich');
        expect(document.querySelector('.message-note')!.textContent).toBe('md');
    });
});
