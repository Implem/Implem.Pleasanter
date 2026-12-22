import { describe, it, expect, beforeAll, afterEach } from 'vitest';
import jquery from 'jquery';

/**
 * generals/calendar.ts の、標準カレンダーの帯と FullCalendar の予定の表示を、実ブラウザで確かめる。
 * - 帯をドラッグしている間の表示 (draggable の helper) は、帯の文字を文字のまま入れ、要素を作らない
 * - 帯の題名 (title-label) とツールチップ (title 属性) は、題名の文字をそのまま見せる
 * jQuery UI と FullCalendar は読み込まず、calendar.ts が渡す設定を受け取って、その関数を直接呼ぶ。
 */

const $ = jquery;

interface CalendarItemJson {
    Id: number;
    SiteId: number;
    Title: string;
    From: string;
    StatusHtml?: string;
}

interface EventMountInfo {
    el: HTMLElement;
    event: {
        title: string;
        start: Date;
        end: Date | null;
        extendedProps: Record<string, unknown>;
    };
    view: { type: string };
}

/** 帯に付けた draggable の設定 */
let draggableOptions: { helper: (this: HTMLElement) => JQuery } | undefined;

/** FullCalendar.Calendar に渡した設定 */
let fullCalendarOptions: { eventDidMount: (info: EventMountInfo) => void } | undefined;

const p = {
    // サーバの data-id と同じ yyyy/M/d の形
    shortDateString: (date: Date) => `${date.getFullYear()}/${date.getMonth() + 1}/${date.getDate()}`,
    shortDate: (date: Date) => new Date(date.getFullYear(), date.getMonth(), date.getDate()),
    dateDiff: (_: string, a: Date, b: Date) => Math.round((a.getTime() - b.getTime()) / 86400000),
    dateTimeFormatString: () => '2026/11/24',
    setCalendar: undefined as unknown as (suffix?: string) => void
};

beforeAll(async () => {
    Object.assign(window, { $: jquery, jQuery: jquery, $p: p });
    const fn = $.fn as unknown as Record<string, unknown>;
    fn.draggable = function (this: JQuery, options: typeof draggableOptions) {
        draggableOptions = options;
        return this;
    };
    fn.droppable = function (this: JQuery) {
        return this;
    };
    Object.assign(window, {
        FullCalendar: {
            Calendar: class {
                constructor(_: HTMLElement, options: typeof fullCalendarOptions) {
                    fullCalendarOptions = options;
                }
                render() {}
                destroy() {}
            }
        }
    });
    await import('./calendar');
});

afterEach(() => {
    document.querySelectorAll('.calendar-test').forEach(el => el.remove());
    draggableOptions = undefined;
    fullCalendarOptions = undefined;
});

/** 標準カレンダー (HtmlCalendar.cs の形を縮めたもの) を、1 日だけの月で置き、items を描く */
function mountStandardCalendar(items: CalendarItemJson[]) {
    const host = document.createElement('div');
    host.id = 'MainForm';
    host.className = 'calendar-test';
    host.innerHTML =
        '<input id="CalendarType" value="Standard">' +
        '<input id="CalendarTimePeriod" value="Monthly">' +
        '<input id="CalendarCanUpdate" value="1">' +
        '<input id="CalendarJson">' +
        '<div id="Calendar" class="calendar-container"><div>' +
        '<div class="container" data-id="2026/11/24"><div><div class="day">24</div></div></div>' +
        '</div></div>';
    document.body.appendChild(host);
    // グループで分けないとき、サーバの JSON には group が無い (null の項目は出さない)
    $('#CalendarJson').val(JSON.stringify([{ items }]));
    p.setCalendar();
    return host.querySelector<HTMLElement>('#Calendar .item')!;
}

/** FullCalendar のカレンダーを置き、予定 1 つを描いたときの eventDidMount を呼ぶ */
function mountFullCalendarEvent(title: string) {
    const host = document.createElement('div');
    host.id = 'MainForm';
    host.className = 'calendar-test';
    host.innerHTML =
        '<input id="CalendarType" value="FullCalendar">' +
        '<input id="CalendarStart" value=""><input id="CalendarViewType" value="dayGridMonth">' +
        '<div id="Calendar" class="calendar-container"></div>';
    document.body.appendChild(host);
    p.setCalendar();
    const el = document.createElement('a');
    host.appendChild(el);
    fullCalendarOptions!.eventDidMount({
        el,
        event: {
            title,
            start: new Date(2026, 10, 24),
            end: null,
            extendedProps: { tooltipEnd: '2026-11-24T00:00:00', format: 'Ymd' }
        },
        view: { type: 'dayGridMonth' }
    });
    return el;
}

/** &・<・>・引用符を含む題名 */
const TITLE_WITH_SYMBOLS = `a & b <c> "d" 'e'`;

describe('標準カレンダーの帯をドラッグしている間の表示', () => {
    it('状況の表示名にタグの形の文字があっても、要素を作らず、帯の文字のまま見せる', () => {
        // 状況はサーバがエンコードして描く (Status.StyleBody)。表示名は <b>x</b> という文字
        const item = mountStandardCalendar([
            {
                Id: 1,
                SiteId: 2,
                Title: 'title-1',
                From: '2026-11-24T00:00:00',
                StatusHtml: '<span class="status-1">&lt;b&gt;x&lt;/b&gt;</span>'
            }
        ]);

        const $helper = draggableOptions!.helper.call(item);

        expect($helper.children()).toHaveLength(0);
        expect($helper.text()).toBe($(item).text());
        expect($helper.text()).toContain('<b>x</b>');
    });

    it('題名にタグの形の文字があっても、要素を作らず、文字のまま見せる', () => {
        const item = mountStandardCalendar([{ Id: 1, SiteId: 2, Title: '<b>x</b>', From: '2026-11-24T00:00:00' }]);

        const $helper = draggableOptions!.helper.call(item);

        expect($helper.children()).toHaveLength(0);
        expect($helper.text()).toContain('<b>x</b>');
    });
});

describe('題名とツールチップ', () => {
    it('標準カレンダーの帯の題名とツールチップに、題名の文字をそのまま見せる', () => {
        const item = mountStandardCalendar([
            { Id: 1, SiteId: 2, Title: TITLE_WITH_SYMBOLS, From: '2026-11-24T00:00:00' }
        ]);

        expect(item.querySelector('.title-label')!.textContent).toBe(TITLE_WITH_SYMBOLS);
        expect(item.querySelector('.title')!.getAttribute('title')).toBe(`${TITLE_WITH_SYMBOLS} -- 2026/11/24`);
    });

    it('FullCalendar の予定のツールチップに、題名の文字をそのまま見せる', () => {
        const el = mountFullCalendarEvent(TITLE_WITH_SYMBOLS);

        expect(el.getAttribute('title')).toBe(`${TITLE_WITH_SYMBOLS} -- 2026/11/24`);
    });
});
