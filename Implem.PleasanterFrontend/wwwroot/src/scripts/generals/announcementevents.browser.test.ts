import { describe, it, expect, beforeAll, beforeEach, afterEach, vi, type Mock } from 'vitest';
import $ from 'jquery';

import '../../test/jqueryGlobals';
import { installPleasanterGlobals } from '../../test/setup';
import './anchorevents.js';
import './announcementevents.js';

/**
 * お知らせの閉じるボタン (announcementevents.ts) を実ブラウザで確かめる。
 *
 * - 帯 (#AnnouncementModule) の中の close-announcement + data-id の要素を押すと、
 *   $p.closeAnnouncement が、押した要素で 1 回呼ばれる
 * - 閉じる要素の中のリンクを押しても呼ばれる (リンクの click の伝わりを止める anchorevents.js も読み込む)
 * - 閉じる要素がリンクのときは、リンクの既定の動きが止まる
 * - 帯の外の同じクラスの要素や、data-id の無い要素では呼ばれない (帯の外のリンクは既定の動きも止まらない)
 */

type ClosableGlobals = { $p: { closeAnnouncement: Mock } };

/** jQuery の ready に積まれた処理が終わるまで待つ */
const ready = () => new Promise<void>(resolve => $(() => resolve()));

let closeAnnouncement: Mock;

beforeAll(async () => {
    installPleasanterGlobals();
    await ready();
});

beforeEach(() => {
    closeAnnouncement = vi.fn();
    (window as unknown as ClosableGlobals).$p.closeAnnouncement = closeAnnouncement;
});

afterEach(() => {
    document.body.innerHTML = '';
    // 止まらなかったリンクで付いた # を外す
    if (location.href.includes('#')) {
        history.replaceState(history.state, '', location.href.split('#')[0]);
    }
});

/** 本物と同じく、伝わり・取り消しのできる click を送り、既定の動きが止められたかを返す */
function clickAndGetDefaultPrevented(element: HTMLElement) {
    const event = new MouseEvent('click', { bubbles: true, cancelable: true });
    element.dispatchEvent(event);
    return event.defaultPrevented;
}

/** サーバが出す帯の入れ物と、お知らせ 1 件分の入れ物の中に、本文を置く */
function mountAnnouncement(body: string, id = 405) {
    const module = document.createElement('div');
    module.id = 'AnnouncementModule';
    module.className = 'announcements';
    module.innerHTML = `<div id="AnnouncementContainer_${id}">${body}</div>`;
    document.body.appendChild(module);
    return module;
}

describe('お知らせの閉じるボタン (実 / ブラウザ)', () => {
    it('帯の中の close-announcement を押すと、その要素で 1 回呼ばれる', () => {
        const module = mountAnnouncement(
            '<span class="ui-icon ui-icon-closethick close-announcement" data-id="405"' +
                ' style="float:right;cursor:pointer;"></span>' +
                '<div style="padding:5px;">text</div>'
        );
        const button = module.querySelector('.close-announcement') as HTMLElement;
        button.click();
        expect(closeAnnouncement).toHaveBeenCalledTimes(1);
        const $control = closeAnnouncement.mock.calls[0][0] as JQuery<HTMLElement>;
        expect($control[0]).toBe(button);
        expect($control.attr('data-id')).toBe('405');
    });

    it('ボタンの中の子要素を押しても、ボタンの要素で呼ばれる', () => {
        const module = mountAnnouncement('<span class="close-announcement" data-id="7"><b>x</b></span>', 7);
        (module.querySelector('b') as HTMLElement).click();
        expect(closeAnnouncement).toHaveBeenCalledTimes(1);
        const $control = closeAnnouncement.mock.calls[0][0] as JQuery<HTMLElement>;
        expect($control[0]).toBe(module.querySelector('.close-announcement'));
    });

    it.each([
        ['href の無い a', '<a>x</a>'],
        ['href="#" の a', '<a href="#">x</a>']
    ])('閉じる要素の中の %s を押しても、閉じる要素で 1 回呼ばれる', (_, link) => {
        const module = mountAnnouncement(`<span class="close-announcement" data-id="405">${link}</span>`);
        (module.querySelector('a') as HTMLElement).click();
        expect(closeAnnouncement).toHaveBeenCalledTimes(1);
        const $control = closeAnnouncement.mock.calls[0][0] as JQuery<HTMLElement>;
        expect($control[0]).toBe(module.querySelector('.close-announcement'));
    });

    it.each([
        ['閉じる要素が href="#" の a', '<a href="#" class="close-announcement" data-id="405">x</a>'],
        ['閉じる要素の中の href="#" の a', '<span class="close-announcement" data-id="405"><a href="#">x</a></span>']
    ])('%s を押すと、閉じる要素で 1 回呼ばれ、リンクの既定の動きが止まる', (_, body) => {
        const module = mountAnnouncement(body);
        const href = location.href;
        expect(clickAndGetDefaultPrevented(module.querySelector('a') as HTMLElement)).toBe(true);
        expect(location.href).toBe(href);
        expect(closeAnnouncement).toHaveBeenCalledTimes(1);
        const $control = closeAnnouncement.mock.calls[0][0] as JQuery<HTMLElement>;
        expect($control[0]).toBe(module.querySelector('.close-announcement'));
    });

    it('帯の外の、閉じる要素と同じ形の href="#" の a では、呼ばれず、既定の動きも止まらない', () => {
        mountAnnouncement('<div>text</div>');
        const outside = document.createElement('div');
        outside.innerHTML = '<a href="#" class="close-announcement" data-id="405">x</a>';
        document.body.appendChild(outside);
        expect(clickAndGetDefaultPrevented(outside.querySelector('a') as HTMLElement)).toBe(false);
        expect(closeAnnouncement).not.toHaveBeenCalled();
    });

    it('帯の外の同じクラスの要素では、呼ばれない', () => {
        mountAnnouncement('<div>text</div>');
        const outside = document.createElement('div');
        outside.innerHTML = '<span class="close-announcement" data-id="405"></span>';
        document.body.appendChild(outside);
        (outside.querySelector('.close-announcement') as HTMLElement).click();
        expect(closeAnnouncement).not.toHaveBeenCalled();
    });

    it('data-id の無い要素では、呼ばれない', () => {
        const module = mountAnnouncement('<span class="close-announcement"></span>');
        (module.querySelector('.close-announcement') as HTMLElement).click();
        expect(closeAnnouncement).not.toHaveBeenCalled();
    });

    it('帯の中の、close-announcement でない要素では、呼ばれない', () => {
        const module = mountAnnouncement('<span class="ui-icon" data-id="405"></span>');
        (module.querySelector('.ui-icon') as HTMLElement).click();
        expect(closeAnnouncement).not.toHaveBeenCalled();
    });
});
