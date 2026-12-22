const isSkystar = (): boolean => (document.getElementById('Theme') as HTMLInputElement | null)?.value === 'skystar';

const DESKTOP_QUERY = '(width > 768px)';

const heightOf = (element: Element | null): number =>
    element ? Math.round(element.getBoundingClientRect().height) : 0;

const setVar = (name: string, height: number): void => {
    const value = `${height}px`;
    const style = document.documentElement.style;
    if (style.getPropertyValue(name) !== value) style.setProperty(name, value);
};

const init = (): void => {
    if (!document.getElementById('Header') || !isSkystar()) return;
    const header = (): Element | null => document.getElementById('Header');
    const nav = (): Element | null => document.querySelector('#Application > nav');
    const observed = new Set<Element>();
    let frame = 0;

    const update = (): void => {
        frame = 0;
        const headerElement = header();
        const navElement = nav();
        setVar('--skystar-header-h', heightOf(headerElement));
        setVar('--skystar-nav-h', heightOf(navElement));
        watch(headerElement);
        watch(navElement);
    };
    const schedule = (): void => {
        if (!frame) frame = requestAnimationFrame(update);
    };
    const resizeObserver = new ResizeObserver(schedule);
    const watch = (element: Element | null): void => {
        observed.forEach(item => {
            if (!item.isConnected) {
                resizeObserver.unobserve(item);
                observed.delete(item);
            }
        });
        if (!element || observed.has(element)) return;
        resizeObserver.observe(element, { box: 'border-box' });
        observed.add(element);
    };

    window.addEventListener('resize', schedule, { passive: true });
    window.matchMedia(DESKTOP_QUERY).addEventListener('change', () => {
        update();
        schedule();
    });
    $(document).on('ajaxComplete', schedule);
    const application = document.getElementById('Application');
    if (application) new MutationObserver(schedule).observe(application, { childList: true });

    document.body.classList.add('uk-fixed-header');
    update();
};

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
} else {
    init();
}
