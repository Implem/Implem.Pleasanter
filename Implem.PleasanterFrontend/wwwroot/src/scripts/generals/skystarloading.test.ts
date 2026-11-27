// @vitest-environment happy-dom
import { afterEach, beforeEach, describe, expect, it, type Mock, vi } from 'vitest';

import { installPleasanterGlobals } from '../../test/setup';

type LoadingStub = {
    loading: Mock<() => void>;
    loaded: Mock<() => void>;
};

const rect = (height: number) => () =>
    ({ top: 0, left: 0, width: 100, height, right: 100, bottom: height, x: 0, y: 0, toJSON: () => ({}) }) as DOMRect;

/** #Theme / toolbar / header を用意し、$p.loading/loaded をスタブしてからモジュールを読み込む */
const setup = async (theme: string, { navVisible = true } = {}) => {
    document.body.innerHTML = `
        <input type="hidden" id="Theme" value="${theme}">
        <header id="Header"></header>
        <div id="Application">
            <nav class="both"><div id="Breadcrumb"></div><div id="SkystarCommandBar"></div></nav>
        </div>
        <div id="LoaderContainer" style="display:none"></div>`;
    const nav = document.querySelector<HTMLElement>('#Application > nav.both')!;
    nav.getBoundingClientRect = rect(navVisible ? 40 : 0);

    const p = installPleasanterGlobals() as unknown as LoadingStub;
    const originalLoading = vi.fn<() => void>(() => {
        document.getElementById('LoaderContainer')!.style.display = 'block';
    });
    const originalLoaded = vi.fn<() => void>(() => {
        document.getElementById('LoaderContainer')!.style.display = 'none';
    });
    p.loading = originalLoading;
    p.loaded = originalLoaded;

    vi.resetModules();
    await import('./skystarloading');

    return { p, originalLoading, originalLoaded, nav };
};

const spinner = () => document.getElementById('SkystarLoading');

describe('skystarloading', () => {
    beforeEach(() => {
        document.body.innerHTML = '';
    });

    afterEach(() => {
        document.body.innerHTML = '';
    });

    it('shows the toolbar spinner on loading and hides it on loaded (skystar)', async () => {
        const { p, originalLoading, originalLoaded, nav } = await setup('skystar');

        p.loading();

        expect(originalLoading).toHaveBeenCalledTimes(1);
        const element = spinner()!;
        expect(element).not.toBeNull();
        expect(element.hidden).toBe(false);
        expect(element.parentElement).toBe(nav);
        expect(element.nextElementSibling?.id).toBe('SkystarCommandBar');
        expect(element.classList.contains('uk-spinner-header')).toBe(false);
        expect(element.querySelector('svg')).not.toBeNull();

        p.loaded();

        expect(originalLoaded).toHaveBeenCalledTimes(1);
        expect(spinner()!.hidden).toBe(true);
    });

    it('falls back to the header when the toolbar is not visible', async () => {
        const { p } = await setup('skystar', { navVisible: false });

        p.loading();

        const element = spinner()!;
        expect(element.parentElement?.id).toBe('Header');
        expect(element.classList.contains('uk-spinner-header')).toBe(true);
    });

    it('reuses a single spinner across nested loading calls', async () => {
        const { p } = await setup('skystar');

        p.loading();
        p.loading();

        expect(document.querySelectorAll('#SkystarLoading')).toHaveLength(1);

        p.loaded();
        expect(spinner()!.hidden).toBe(true);
    });

    it('does not wrap twice when the module is evaluated again', async () => {
        const { p, originalLoading } = await setup('skystar');
        const hooked = p.loading;

        vi.resetModules();
        await import('./skystarloading');

        expect(p.loading).toBe(hooked);
        p.loading();
        expect(originalLoading).toHaveBeenCalledTimes(1);
    });

    it('hides the spinner even when the original loaded throws', async () => {
        const { p, originalLoaded } = await setup('skystar');
        originalLoaded.mockImplementation(() => {
            throw new Error('boom');
        });

        p.loading();
        expect(() => p.loaded()).toThrow('boom');
        expect(spinner()!.hidden).toBe(true);
    });

    it('hides a spinner restored from the back/forward cache', async () => {
        const { p } = await setup('skystar');

        p.loading();
        const event = new Event('pageshow') as Event & { persisted: boolean };
        Object.defineProperty(event, 'persisted', { value: true });
        window.dispatchEvent(event);

        expect(spinner()!.hidden).toBe(true);
    });

    it('leaves other themes untouched', async () => {
        const { p, originalLoading, originalLoaded } = await setup('default');

        expect(p.loading).toBe(originalLoading);
        expect(p.loaded).toBe(originalLoaded);

        p.loading();
        expect(spinner()).toBeNull();
        expect(document.getElementById('LoaderContainer')!.style.display).toBe('block');
    });

    it('does not throw when $p.loading is not defined yet', async () => {
        installPleasanterGlobals();
        document.body.innerHTML = '<input type="hidden" id="Theme" value="skystar">';

        vi.resetModules();
        await expect(import('./skystarloading')).resolves.toBeDefined();
    });
});
