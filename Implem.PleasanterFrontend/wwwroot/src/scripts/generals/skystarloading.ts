// Skystar: replaces the full-screen #LoaderContainer overlay with the uikit Spinner in the toolbar
// (breadcrumb / command bar, or the header when there is no toolbar). Other themes keep the overlay.

const SPINNER_ID = 'SkystarLoading';

const SPINNER_SVG =
    '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" ' +
    'stroke-linejoin="round" aria-hidden="true"><path d="M21 12a9 9 0 1 1-6.219-8.56"/></svg>';

const isSkystar = (): boolean => (document.getElementById('Theme') as HTMLInputElement | null)?.value === 'skystar';

const isVisible = (element: Element | null): element is HTMLElement =>
    !!element && element.getBoundingClientRect().height > 0;

const spinner = (): HTMLElement => {
    let element = document.getElementById(SPINNER_ID);
    if (!element) {
        element = document.createElement('span');
        element.id = SPINNER_ID;
        element.className = 'uk-spinner';
        element.setAttribute('role', 'status');
        element.setAttribute('aria-label', 'Loading');
        element.hidden = true;
        element.innerHTML = SPINNER_SVG;
    }
    return element;
};

// The command bar slot is created after load and the toolbar can be hidden (mobile), so place on every show.
const place = (element: HTMLElement): void => {
    const nav = document.querySelector('#Application > nav.both');
    if (isVisible(nav)) {
        const commandBar = document.getElementById('SkystarCommandBar');
        if (commandBar?.parentElement === nav) {
            if (element.nextElementSibling !== commandBar) nav.insertBefore(element, commandBar);
        } else if (element.parentElement !== nav) {
            nav.appendChild(element);
        }
        element.classList.remove('uk-spinner-header');
        return;
    }
    const header = document.getElementById('Header');
    if (header && element.parentElement !== header) header.appendChild(element);
    element.classList.add('uk-spinner-header');
};

const show = (): void => {
    const element = spinner();
    place(element);
    element.hidden = false;
};

const hide = (): void => {
    const element = document.getElementById(SPINNER_ID);
    if (element) element.hidden = true;
};

const init = (): void => {
    const p = window.$p;
    if (!p || !isSkystar() || typeof p.loading !== 'function' || typeof p.loaded !== 'function') return;
    if ((p.loading as { ukHooked?: boolean }).ukHooked) return;
    const loading = p.loading;
    const loaded = p.loaded;
    const hookedLoading = function (this: unknown, ...args: Parameters<typeof loading>) {
        loading.apply(this, args);
        show();
    };
    (hookedLoading as { ukHooked?: boolean }).ukHooked = true;
    p.loading = hookedLoading;
    p.loaded = function (this: unknown, ...args: Parameters<typeof loaded>) {
        // Hide even if the original throws, so the spinner never stays stuck.
        try {
            loaded.apply(this, args);
        } finally {
            hide();
        }
    };
    // A page restored from the back/forward cache keeps the spinner shown by the navigation that left it.
    window.addEventListener('pageshow', event => {
        if (event.persisted) hide();
    });
};

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
} else {
    init();
}

export {};
