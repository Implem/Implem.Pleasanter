const isSkystar = (): boolean => (document.getElementById('Theme') as HTMLInputElement | null)?.value === 'skystar';

const BAR = '.uk-menubar';
const MENU = '.uk-menu';
const TITLE = '.uk-menu-title';
const LIST = '.uk-menu-list';
const OPEN = 'is-open';
const ITEM_FOCUSABLE =
    '.uk-menu-item > a, .uk-menu-item > smart-design-link > a, .uk-menu-item > button, .uk-menu-item > [tabindex]';

const menusOf = (bar: Element): HTMLElement[] =>
    Array.from(bar.children).filter(
        (el): el is HTMLElement => el instanceof HTMLElement && el.matches(MENU) && el.style.display !== 'none'
    );

const titleOf = (menu: Element): HTMLElement | null => menu.querySelector<HTMLElement>(`:scope > ${TITLE}`);

const listOf = (menu: Element): HTMLElement | null => menu.querySelector<HTMLElement>(`:scope > ${LIST}`);

const focusTarget = (title: HTMLElement): HTMLElement => title.querySelector<HTMLElement>('a[href]') ?? title;

const itemsOf = (list: Element): HTMLElement[] =>
    Array.from(list.querySelectorAll<HTMLElement>(ITEM_FOCUSABLE)).filter(
        el => el.closest(LIST) === list && el.getClientRects().length > 0
    );

const placeList = (list: HTMLElement): void => {
    list.classList.remove('uk-menu-list-align-end');
    const rect = list.getBoundingClientRect();
    if (rect.right > window.innerWidth - 8) {
        list.classList.add('uk-menu-list-align-end');
    }
};

const close = (menu: Element): void => {
    menu.classList.remove(OPEN);
    titleOf(menu)?.setAttribute('aria-expanded', 'false');
};

const closeAll = (except?: Element): void => {
    document.querySelectorAll(`${BAR} > ${MENU}.${OPEN}`).forEach(menu => {
        if (menu !== except) close(menu);
    });
};

const open = (menu: HTMLElement, focusFirst = false): void => {
    const list = listOf(menu);
    if (!list) return;
    closeAll(menu);
    menu.classList.add(OPEN);
    titleOf(menu)?.setAttribute('aria-expanded', 'true');
    placeList(list);
    if (focusFirst) itemsOf(list)[0]?.focus();
};

const isOpen = (menu: Element): boolean => menu.classList.contains(OPEN);

const barHasOpenMenu = (bar: Element): boolean => menusOf(bar).some(isOpen);

const initBar = (bar: HTMLElement): void => {
    if (bar.dataset.ukInit) return;
    bar.dataset.ukInit = '1';
    const menus = menusOf(bar);
    menus.forEach((menu, i) => {
        const title = titleOf(menu);
        if (!title) return;
        const target = focusTarget(title);
        target.tabIndex = i === 0 ? 0 : -1;
        if (target !== title) title.removeAttribute('tabindex');
        listOf(menu)
            ?.querySelectorAll<HTMLElement>(ITEM_FOCUSABLE)
            .forEach(item => {
                item.setAttribute('role', 'menuitem');
                item.tabIndex = -1;
            });
    });
};

const moveBarFocus = (bar: Element, from: Element, delta: number, keepOpen: boolean): void => {
    const menus = menusOf(bar);
    if (!menus.length) return;
    const index = menus.findIndex(m => m === from);
    const next = menus[(index + delta + menus.length) % menus.length];
    const title = titleOf(next);
    if (!title) return;
    menus.forEach(m => {
        const t = titleOf(m);
        if (t) focusTarget(t).tabIndex = -1;
    });
    const target = focusTarget(title);
    target.tabIndex = 0;
    target.focus();
    if (keepOpen && listOf(next)) {
        open(next, true);
    } else {
        closeAll();
    }
};

document.addEventListener('click', e => {
    if (!isSkystar()) return;
    const target = e.target as Element | null;
    if (!target) return;
    const title = target.closest<HTMLElement>(`${BAR} > ${MENU} > ${TITLE}`);
    if (title) {
        const menu = title.parentElement as HTMLElement;
        if (!listOf(menu)) {
            closeAll();
            return;
        }
        const anchor = target.closest('a');
        const href = anchor?.getAttribute('href');
        if (anchor && href && href !== '#' && !anchor.hasAttribute('onclick')) return;
        e.preventDefault();
        if (isOpen(menu)) {
            close(menu);
        } else {
            open(menu);
        }
        return;
    }
    if (target.closest(`${BAR} ${LIST} .uk-menu-item:not(.uk-menu-item-has-list) > *`)) {
        closeAll();
        return;
    }
    if (!target.closest(BAR)) closeAll();
});

document.addEventListener('mouseover', e => {
    if (!isSkystar()) return;
    const menu = (e.target as Element | null)?.closest<HTMLElement>(`${BAR} > ${MENU}`);
    if (!menu || isOpen(menu)) return;
    const bar = menu.parentElement;
    if (!bar || !window.matchMedia('(hover: hover)').matches) return;
    if (getComputedStyle(bar).flexDirection === 'column') return;
    if (barHasOpenMenu(bar) && listOf(menu)) open(menu);
});

document.addEventListener('focusin', e => {
    if (!isSkystar()) return;
    const bar = (e.target as Element | null)?.closest<HTMLElement>(BAR);
    if (bar) initBar(bar);
});

document.addEventListener('keydown', e => {
    if (!isSkystar()) return;
    const target = e.target as HTMLElement | null;
    const bar = target?.closest<HTMLElement>(BAR);
    if (!target || !bar) {
        if (e.key === 'Escape') closeAll();
        return;
    }
    const menu = target.closest<HTMLElement>(`${BAR} > ${MENU}`);
    if (!menu) return;
    const inTitle = !!target.closest(TITLE);
    const list = listOf(menu);

    switch (e.key) {
        case 'Escape': {
            close(menu);
            const title = titleOf(menu);
            if (title) focusTarget(title).focus();
            e.preventDefault();
            break;
        }
        case 'ArrowRight':
        case 'ArrowLeft':
            moveBarFocus(bar, menu, e.key === 'ArrowRight' ? 1 : -1, isOpen(menu));
            e.preventDefault();
            break;
        case 'ArrowDown':
        case 'ArrowUp': {
            if (!list) break;
            if (inTitle) {
                open(menu, true);
            } else {
                const ownList = target.closest<HTMLElement>(LIST) ?? list;
                const items = itemsOf(ownList);
                const index = items.indexOf(target);
                const delta = e.key === 'ArrowDown' ? 1 : -1;
                items[(index + delta + items.length) % items.length]?.focus();
            }
            e.preventDefault();
            break;
        }
        case 'Enter':
        case ' ':
            if (inTitle && list) {
                if (isOpen(menu)) {
                    close(menu);
                } else {
                    open(menu, true);
                }
                e.preventDefault();
            }
            break;
        case 'Tab':
            closeAll();
            break;
    }
});

const COLOR_SCHEME_TOGGLE = '.uk-color-scheme-toggle';

const currentColorScheme = (): 'light' | 'dark' => {
    const forced = document.documentElement.dataset.colorScheme;
    if (forced === 'light' || forced === 'dark') return forced;
    return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
};

const syncColorSchemeLabels = (): void => {
    const scheme = currentColorScheme();
    document.querySelectorAll<HTMLElement>(COLOR_SCHEME_TOGGLE).forEach(toggle => {
        const label = scheme === 'dark' ? toggle.dataset.lightLabel : toggle.dataset.darkLabel;
        if (label) toggle.textContent = label;
    });
};

const toggleColorScheme = (toggle: HTMLElement): void => {
    const next = currentColorScheme() === 'dark' ? 'light' : 'dark';
    document.documentElement.dataset.colorScheme = next;
    const cookie = toggle.dataset.cookie;
    if (cookie) document.cookie = `${cookie}=${next}; path=/; max-age=31536000; SameSite=Lax`;
    syncColorSchemeLabels();
};

document.addEventListener('click', e => {
    if (!isSkystar()) return;
    const toggle = (e.target as Element | null)?.closest<HTMLElement>(COLOR_SCHEME_TOGGLE);
    if (!toggle) return;
    e.preventDefault();
    toggleColorScheme(toggle);
});

window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', () => {
    if (isSkystar()) syncColorSchemeLabels();
});

const initAll = (): void => {
    if (!isSkystar()) return;
    document.querySelectorAll<HTMLElement>(BAR).forEach(initBar);
    syncColorSchemeLabels();
};

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initAll);
} else {
    initAll();
}

window.addEventListener('resize', () => {
    if (isSkystar()) closeAll();
});

export {};
