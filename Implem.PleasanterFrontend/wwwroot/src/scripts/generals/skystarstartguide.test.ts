// @vitest-environment happy-dom
import { afterEach, beforeAll, beforeEach, describe, expect, it, type Mock, vi } from 'vitest';

import { installPleasanterGlobals } from '../../test/setup';

type GuideApi = {
    startSkystarStartGuide: () => void;
    setStartGuide: Mock<(value: number) => void>;
};

const LOCK = 'sg-tour-scroll-lock';
const root = document.documentElement;

const visibleRect =
    (top = 100) =>
    () =>
        ({
            top,
            left: 10,
            width: 100,
            height: 30,
            right: 110,
            bottom: top + 30,
            x: 10,
            y: top,
            toJSON: () => ({})
        }) as DOMRect;

let p: GuideApi;

/** 対象要素 (表示扱い) と #SkystarStartGuide を用意する */
const renderGuide = (targets: { id: string; top?: number }[]) => {
    const steps = targets.map(({ id }) => ({ Target: `#${id}`, Placement: 'Bottom', Title: id, Body: `${id} body` }));
    document.body.innerHTML = `<div id="SkystarStartGuide" data-steps='${JSON.stringify(steps)}'></div>`;
    targets.forEach(({ id, top }) => {
        const element = document.createElement('div');
        element.id = id;
        element.getBoundingClientRect = visibleRect(top);
        document.body.append(element);
    });
};

const tooltip = () => document.querySelector<HTMLElement>('.sg-tour-tooltip');
const button = (className: string) => document.querySelector<HTMLButtonElement>(`.${className}`)!;
const keydown = (key: string, target: EventTarget = document.body) => {
    const event = new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true });
    target.dispatchEvent(event);
    return event;
};
const wheel = () => {
    const event = new Event('wheel', { bubbles: true, cancelable: true });
    document.body.dispatchEvent(event);
    return event;
};

describe('skystarstartguide scroll lock', () => {
    beforeAll(async () => {
        // モジュール末尾の $(() => ...) による自動起動は止める
        vi.stubGlobal('$', vi.fn());
        p = installPleasanterGlobals() as unknown as GuideApi;
        p.setStartGuide = vi.fn();
        await import('./skystarstartguide');
    });

    beforeEach(() => {
        p.setStartGuide.mockClear();
        Object.defineProperty(window, 'innerWidth', { value: 1015, configurable: true });
        Object.defineProperty(root, 'clientWidth', { value: 1000, configurable: true });
        Object.defineProperty(window, 'innerHeight', { value: 800, configurable: true });
    });

    afterEach(() => {
        // 進行中のツアーを確実に終わらせて次のテストへ持ち越さない
        if (tooltip()) keydown('Escape');
        document.body.innerHTML = '';
        root.className = '';
        root.removeAttribute('style');
    });

    it('locks scrolling on start and releases it on finish', () => {
        renderGuide([{ id: 'StepA' }, { id: 'StepB' }]);

        p.startSkystarStartGuide();

        expect(root.classList.contains(LOCK)).toBe(true);
        expect(root.style.getPropertyValue('--sg-tour-scrollbar-width')).toBe('15px');
        expect(wheel().defaultPrevented).toBe(true);

        button('sg-tour-skip').click();

        expect(root.classList.contains(LOCK)).toBe(false);
        expect(root.style.getPropertyValue('--sg-tour-scrollbar-width')).toBe('');
        expect(tooltip()).toBeNull();
        expect(p.setStartGuide).toHaveBeenCalledWith(1);
        // capture 付きリスナーが外れていること
        expect(wheel().defaultPrevented).toBe(false);
        expect(keydown('PageDown').defaultPrevented).toBe(false);
    });

    it('releases the lock when the last step is completed', () => {
        renderGuide([{ id: 'StepA' }]);

        p.startSkystarStartGuide();
        expect(root.classList.contains(LOCK)).toBe(true);

        button('sg-tour-next').click();

        expect(root.classList.contains(LOCK)).toBe(false);
        expect(tooltip()).toBeNull();
    });

    it('blocks scroll keys but lets Space activate buttons', () => {
        renderGuide([{ id: 'StepA' }, { id: 'StepB' }]);
        p.startSkystarStartGuide();

        expect(keydown('PageDown').defaultPrevented).toBe(true);
        expect(keydown('ArrowDown').defaultPrevented).toBe(true);
        expect(keydown(' ').defaultPrevented).toBe(true);
        expect(keydown(' ', button('sg-tour-next')).defaultPrevented).toBe(false);
        expect(keydown('a').defaultPrevented).toBe(false);
    });

    it('shows the focus ring class only after Tab', () => {
        renderGuide([{ id: 'StepA' }]);
        p.startSkystarStartGuide();

        expect(tooltip()!.classList.contains('sg-tour-keyboard')).toBe(false);
        keydown('Tab');
        expect(tooltip()!.classList.contains('sg-tour-keyboard')).toBe(true);
    });

    it('lets Enter activate a focused Skip button instead of advancing', () => {
        renderGuide([{ id: 'StepA' }, { id: 'StepB' }]);
        p.startSkystarStartGuide();

        const event = keydown('Enter', button('sg-tour-skip'));

        expect(event.defaultPrevented).toBe(false);
        expect(button('sg-tour-counter').textContent).toBe('1 / 2');
    });

    it('still scrolls off-screen targets into view programmatically', () => {
        renderGuide([{ id: 'StepA', top: 2000 }]);
        const target = document.getElementById('StepA')!;
        const scrollIntoView = vi.fn();
        target.scrollIntoView = scrollIntoView;

        p.startSkystarStartGuide();

        expect(scrollIntoView).toHaveBeenCalledWith({ block: 'center' });
    });

    it('goes back to the first visible step when earlier targets disappeared', () => {
        renderGuide([{ id: 'StepA' }, { id: 'StepB' }]);
        p.startSkystarStartGuide();
        button('sg-tour-next').click();
        expect(document.getElementById('StepB')!.classList.contains('sg-tour-target')).toBe(true);

        document.getElementById('StepA')!.remove();
        button('sg-tour-prev').click();

        expect(document.getElementById('StepB')!.classList.contains('sg-tour-target')).toBe(true);
        expect(button('sg-tour-counter').textContent).toBe('2 / 2');
    });
});
