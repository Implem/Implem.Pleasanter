const CONTAINER_ID = 'MainCommandsContainer';
const COMMANDS_ID = 'MainCommands';
const SLOT_ID = 'SkystarCommandBar';
const SAVE_BAR_ID = 'SkystarSaveBar';
const BACK_ID = 'GoBack';
const PRIMARY_IDS = [
    'UpdateCommand',
    'CreateCommand',
    'UpdateByGridCommand',
    'UpdateDashboardPartLayouts',
    'BulkProcessCommand'
];
const SAVE_IDS = ['UpdateCommand', 'CreateCommand'];
// Shown in the save bar even without unsaved changes.
const CTA_IDS = ['OpenSiteTitleDialog'];

let dirty = false;

const container = (): HTMLElement | null => {
    const el = document.getElementById(CONTAINER_ID);
    return el?.dataset.unsaved !== undefined ? el : null;
};

const isShown = (button: HTMLElement): boolean => button.style.display !== 'none';

const isUsable = (button: HTMLButtonElement | null): button is HTMLButtonElement =>
    !!button && isShown(button) && !button.disabled && !button.classList.contains('ui-state-disabled');

const labelOf = (button: HTMLElement): string => button.textContent?.trim() ?? '';

const saveButton = (): HTMLButtonElement | null => {
    for (const id of SAVE_IDS) {
        const button = document.getElementById(id) as HTMLButtonElement | null;
        if (isUsable(button)) return button;
    }
    return null;
};

const ctaButton = (): HTMLButtonElement | null => {
    for (const id of CTA_IDS) {
        const button = document.getElementById(id) as HTMLButtonElement | null;
        if (isUsable(button) && !button.classList.contains('hidden')) return button;
    }
    return null;
};

const commitActiveField = (): void => {
    const active = document.activeElement;
    if (active instanceof HTMLElement && active !== document.body) active.blur();
};

const mount = (root: HTMLElement): void => {
    const nav = document.querySelector<HTMLElement>('#Application > nav.both');
    if (!nav) return;
    let slot = document.getElementById(SLOT_ID);
    if (!slot) {
        slot = document.createElement('div');
        slot.id = SLOT_ID;
        nav.appendChild(slot);
    }
    if (!slot.dataset.form) {
        const form = root.closest('form');
        if (form?.id) slot.dataset.form = form.id;
    }
    if (root.parentElement !== slot) slot.appendChild(root);
    const formId = slot.dataset.form;
    if (formId) root.querySelectorAll<HTMLButtonElement>('button:not([form])').forEach(b => b.setAttribute('form', formId));
    document.body.classList.add('uk-commandbar');
};

const buildOverflow = (root: HTMLElement, commands: HTMLElement): void => {
    commands.querySelector(':scope > .uk-cmd-overflow')?.remove();
    const buttons = Array.from(commands.querySelectorAll<HTMLButtonElement>(':scope > button'));
    const secondary: HTMLButtonElement[] = [];
    buttons.forEach(button => {
        button.classList.remove('uk-cmd-back', 'uk-cmd-primary', 'uk-cmd-secondary', 'uk-cmd-in-menu');
        if (button.id === BACK_ID) {
            button.classList.add('uk-cmd-back');
            const label = labelOf(button);
            button.setAttribute('aria-label', label);
            if (!button.title) button.title = label;
        } else if (PRIMARY_IDS.includes(button.id)) {
            button.classList.add('uk-cmd-primary');
        } else {
            button.classList.add('uk-cmd-secondary');
            if (isShown(button)) secondary.push(button);
        }
    });
    if (secondary.length < 2) return;

    const bar = document.createElement('div');
    bar.className = 'Base__MenuBar MenuBar uk-menubar uk-menubar-end uk-cmd-overflow';
    bar.setAttribute('role', 'menubar');
    const menu = document.createElement('div');
    menu.className = 'Base__Menu Menu uk-menu uk-menu-has-list';
    const title = document.createElement('div');
    title.className = 'Base__Menu--Title uk-menu-title';
    title.setAttribute('role', 'menuitem');
    title.setAttribute('aria-haspopup', 'menu');
    title.setAttribute('aria-expanded', 'false');
    const trigger = document.createElement('a');
    trigger.href = '#';
    trigger.className = 'uk-cmd-more material-symbols-outlined';
    trigger.textContent = 'more_horiz';
    trigger.title = root.dataset.more ?? '';
    trigger.setAttribute('aria-label', root.dataset.more ?? '');
    title.appendChild(trigger);
    const list = document.createElement('div');
    list.className = 'Base__MenuList MenuList uk-menu-list';
    list.setAttribute('role', 'menu');

    const ordered = [
        ...secondary.filter(b => !b.classList.contains('button-negative')),
        ...secondary.filter(b => b.classList.contains('button-negative'))
    ];
    let separated = false;
    ordered.forEach(button => {
        const danger = button.classList.contains('button-negative');
        if (danger && !separated && list.childElementCount > 0) {
            const separator = document.createElement('div');
            separator.className = 'uk-menu-separator';
            separator.setAttribute('role', 'separator');
            list.appendChild(separator);
            separated = true;
        }
        const item = document.createElement('div');
        item.className = `Base__MenuItem MenuItem uk-menu-item${danger ? ' uk-menu-item-danger' : ''}`;
        item.setAttribute('role', 'none');
        const link = document.createElement('a');
        link.href = '#';
        link.textContent = labelOf(button);
        link.dataset.commandId = button.id;
        if (!isUsable(button)) link.setAttribute('aria-disabled', 'true');
        item.appendChild(link);
        list.appendChild(item);
        button.classList.add('uk-cmd-in-menu');
    });
    menu.append(title, list);
    bar.appendChild(menu);
    commands.appendChild(bar);
};

const ensureSaveBar = (root: HTMLElement): HTMLElement => {
    let bar = document.getElementById(SAVE_BAR_ID);
    if (bar) return bar;
    bar = document.createElement('div');
    bar.id = SAVE_BAR_ID;
    bar.setAttribute('role', 'status');
    bar.setAttribute('aria-live', 'polite');
    const text = document.createElement('span');
    text.className = 'uk-savebar-text';
    text.textContent = root.dataset.unsaved ?? '';
    const discard = document.createElement('button');
    discard.type = 'button';
    discard.className = 'uk-savebar-discard';
    discard.textContent = root.dataset.discard ?? '';
    const save = document.createElement('button');
    save.type = 'button';
    save.className = 'uk-savebar-save';
    const shortcut = document.createElement('kbd');
    shortcut.textContent = /Mac|iP(hone|ad)/.test(navigator.userAgent) ? '⌘S' : 'Ctrl+S';
    save.append(document.createElement('span'), shortcut);
    bar.append(text, discard, save);
    document.body.appendChild(bar);
    return bar;
};

const syncSaveBar = (): void => {
    const root = container();
    if (!root) return;
    const bar = ensureSaveBar(root);
    const cta = saveButton() ? null : ctaButton();
    const target = saveButton() ?? cta;
    const show = !!cta || (!!target && (dirty || !!window.$p?.formChanged));
    bar.classList.toggle('is-cta', !!cta);
    const label = bar.querySelector<HTMLElement>('.uk-savebar-save > span');
    if (label && target) label.textContent = labelOf(target);
    bar.classList.toggle('is-visible', show);
    document.body.classList.toggle('uk-savebar-open', show);
};

const enhance = (): void => {
    const root = container();
    const commands = document.getElementById(COMMANDS_ID);
    if (!root || !commands || commands.dataset.ukEnhanced) return;
    commands.dataset.ukEnhanced = '1';
    mount(root);
    buildOverflow(root, commands);
    syncSaveBar();
};

const save = (): void => {
    const target = saveButton();
    if (!target) return;
    commitActiveField();
    target.click();
};

document.addEventListener('click', e => {
    const target = e.target as Element | null;
    if (!target || !container()) return;
    const proxy = target.closest<HTMLElement>('.uk-cmd-overflow [data-command-id]');
    if (proxy) {
        e.preventDefault();
        if (proxy.getAttribute('aria-disabled') === 'true') return;
        const button = document.getElementById(proxy.dataset.commandId ?? '') as HTMLButtonElement | null;
        if (isUsable(button)) button.click();
        return;
    }
    if (target.closest(`#${SAVE_BAR_ID} .uk-savebar-save`)) {
        if (!saveButton()) {
            ctaButton()?.click();
            return;
        }
        save();
        return;
    }
    if (target.closest(`#${SAVE_BAR_ID} .uk-savebar-discard`)) {
        dirty = false;
        if (window.$p) window.$p.formChanged = false;
        location.reload();
    }
});

document.addEventListener('keydown', e => {
    if (!(e.metaKey || e.ctrlKey) || e.altKey || e.key.toLowerCase() !== 's' || !container()) return;
    if (!saveButton()) return;
    e.preventDefault();
    save();
});

document.addEventListener('input', e => {
    const target = e.target as Element | null;
    if (!container() || !target?.closest('#MainForm') || target.closest('.not-set-form-changed')) return;
    if (!dirty) {
        dirty = true;
        syncSaveBar();
    }
});

const hookFormState = (): void => {
    const p = window.$p;
    if (!p || (p.setFormChanged as { ukHooked?: boolean }).ukHooked) return;
    const original = p.setFormChanged;
    const hooked = function (this: unknown, ...args: Parameters<typeof original>) {
        original.apply(this, args);
        syncSaveBar();
    };
    (hooked as { ukHooked?: boolean }).ukHooked = true;
    p.setFormChanged = hooked;
    $(document).on('ajaxComplete', () => {
        if (!p.formChanged) dirty = false;
        syncSaveBar();
    });
};

const observer = new MutationObserver(() => {
    const commands = document.getElementById(COMMANDS_ID);
    if (commands && !commands.dataset.ukEnhanced) requestAnimationFrame(enhance);
});

const init = (): void => {
    if (!container()) return;
    hookFormState();
    enhance();
    observer.observe(document.body, { childList: true, subtree: true });
};

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
} else {
    init();
}

export {};
