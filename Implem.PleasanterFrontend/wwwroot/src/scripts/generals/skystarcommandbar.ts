const CONTAINER_ID = 'MainCommandsContainer';
const COMMANDS_ID = 'MainCommands';
const SLOT_ID = 'SkystarCommandBar';
const ACTION_BAR_ID = 'SkystarActionBar';
const BACK_ID = 'GoBack';
const PRIMARY_IDS = [
    'UpdateCommand',
    'CreateCommand',
    'UpdateByGridCommand',
    'UpdateDashboardPartLayouts',
    'BulkProcessCommand'
];
const SAVE_IDS = ['UpdateCommand', 'CreateCommand'];
// Shown in the action bar even without unsaved changes.
const CTA_IDS = ['OpenSiteTitleDialog'];
const SELECTION_IDS = [
    'BulkMoveTargetsCommand',
    'OpenBulkUpdateSelectorDialogCommand',
    'OpenExportSelectorDialogCommand',
    'BulkDeleteCommand'
];

let dirty = false;

const isSkystar = (): boolean => (document.getElementById('Theme') as HTMLInputElement | null)?.value === 'skystar';

const container = (): HTMLElement | null => {
    const el = document.getElementById(CONTAINER_ID);
    return isSkystar() && el?.dataset.unsaved !== undefined ? el : null;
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

type Variant = 'default' | 'primary' | 'danger';

interface BarAction {
    label: string;
    variant: Variant;
    shortcut?: string;
    run: () => void;
}

interface BarState {
    text?: string;
    dismiss?: { label: string; run: () => void };
    actions: BarAction[];
}

const SAVE_SHORTCUT = /Mac|iP(hone|ad)/.test(navigator.userAgent) ? '⌘S' : 'Ctrl+S';

let current: BarState | null = null;
let renderedKey = '';

const runCommand = (id: string): void => {
    const button = document.getElementById(id) as HTMLButtonElement | null;
    if (isUsable(button)) button.click();
};

const commandAction = (button: HTMLButtonElement, variant?: Variant): BarAction => ({
    label: labelOf(button),
    variant: variant ?? (button.classList.contains('button-negative') ? 'danger' : 'default'),
    run: () => runCommand(button.id)
});

const save = (): void => {
    const target = saveButton();
    if (!target) return;
    commitActiveField();
    target.click();
};

const discard = (): void => {
    dirty = false;
    if (window.$p) window.$p.formChanged = false;
    location.reload();
};

const clearSelection = (): void => {
    window.$p?.clearGridCheckState?.();
    syncActionBar();
};

const selection = (): { count: number; more: boolean } => {
    const ids = new Set<string>();
    document.querySelectorAll<HTMLInputElement>('#Grid .grid-check:checked').forEach(check => {
        if (check.dataset.id) ids.add(check.dataset.id);
    });
    const checkAll = (document.getElementById('GridCheckAll') as HTMLInputElement | null)?.checked ?? false;
    const offset = (document.getElementById('GridOffset') as HTMLInputElement | null)?.value;
    return { count: ids.size, more: checkAll && offset !== undefined && offset !== '-1' };
};

const barState = (root: HTMLElement): BarState | null => {
    const target = saveButton();
    if (target && (dirty || window.$p?.formChanged)) {
        return {
            text: root.dataset.unsaved,
            actions: [
                { label: root.dataset.discard ?? '', variant: 'default', run: discard },
                { label: labelOf(target), variant: 'primary', shortcut: SAVE_SHORTCUT, run: save }
            ]
        };
    }
    const cta = target ? null : ctaButton();
    if (cta) return { actions: [commandAction(cta, 'primary')] };
    const { count, more } = selection();
    const buttons = SELECTION_IDS.map(id => document.getElementById(id)).filter(
        (button): button is HTMLButtonElement => button instanceof HTMLButtonElement && isShown(button)
    );
    if (count === 0 || buttons.length === 0) return null;
    return {
        text: (root.dataset.selected ?? '{0}').replace('{0}', `${count}${more ? '+' : ''}`),
        dismiss: { label: root.dataset.clear ?? '', run: clearSelection },
        actions: buttons.map(button => commandAction(button))
    };
};

const element = <K extends keyof HTMLElementTagNameMap>(tag: K, className: string, text?: string) => {
    const el = document.createElement(tag);
    el.className = className;
    if (text !== undefined) el.textContent = text;
    return el;
};

const render = (bar: HTMLElement, state: BarState): void => {
    const key = JSON.stringify([state.text, state.dismiss?.label, state.actions.map(a => [a.label, a.variant])]);
    if (key === renderedKey) return;
    renderedKey = key;
    const children: HTMLElement[] = [];
    if (state.dismiss) {
        const dismiss = element('button', 'uk-actionbar-dismiss is-default');
        dismiss.type = 'button';
        dismiss.title = state.dismiss.label;
        dismiss.setAttribute('aria-label', state.dismiss.label);
        dismiss.appendChild(element('span', 'material-symbols-outlined', 'close'));
        children.push(dismiss);
    }
    if (state.text) children.push(element('span', 'uk-actionbar-text', state.text));
    const actions = element('div', 'uk-actionbar-actions');
    state.actions.forEach((action, index) => {
        const button = element('button', `is-${action.variant}`);
        button.type = 'button';
        button.dataset.actionIndex = String(index);
        button.appendChild(element('span', '', action.label));
        if (action.shortcut) button.appendChild(element('kbd', '', action.shortcut));
        actions.appendChild(button);
    });
    children.push(actions);
    bar.replaceChildren(...children);
};

const ensureActionBar = (): HTMLElement => {
    let bar = document.getElementById(ACTION_BAR_ID);
    if (bar) return bar;
    bar = document.createElement('div');
    bar.id = ACTION_BAR_ID;
    bar.setAttribute('role', 'toolbar');
    bar.setAttribute('aria-live', 'polite');
    bar.inert = true;
    document.body.appendChild(bar);
    return bar;
};

const syncActionBar = (): void => {
    const root = container();
    if (!root) return;
    const bar = ensureActionBar();
    const state = barState(root);
    current = state ?? current;
    if (state) render(bar, state);
    bar.classList.toggle('is-visible', !!state);
    bar.inert = !state;
    document.body.classList.toggle('uk-actionbar-open', !!state);
};

const enhance = (): void => {
    const root = container();
    const commands = document.getElementById(COMMANDS_ID);
    if (!root || !commands || commands.dataset.ukEnhanced) return;
    commands.dataset.ukEnhanced = '1';
    mount(root);
    buildOverflow(root, commands);
    syncActionBar();
};

document.addEventListener('click', e => {
    const target = e.target as Element | null;
    if (!target || !container()) return;
    const proxy = target.closest<HTMLElement>('.uk-cmd-overflow [data-command-id]');
    if (proxy) {
        e.preventDefault();
        if (proxy.getAttribute('aria-disabled') !== 'true') runCommand(proxy.dataset.commandId ?? '');
        return;
    }
    const action = target.closest<HTMLElement>(`#${ACTION_BAR_ID} [data-action-index]`);
    if (action) {
        current?.actions[Number(action.dataset.actionIndex)]?.run();
        return;
    }
    if (target.closest(`#${ACTION_BAR_ID} .uk-actionbar-dismiss`)) {
        current?.dismiss?.run();
        return;
    }
    if (target.closest('#GridCheckAll')) requestAnimationFrame(syncActionBar);
});

document.addEventListener('keydown', e => {
    if (!(e.metaKey || e.ctrlKey) || e.altKey || e.key.toLowerCase() !== 's' || !container()) return;
    if (!saveButton()) return;
    e.preventDefault();
    save();
});

document.addEventListener('change', e => {
    if (container() && (e.target as Element | null)?.closest?.('.grid-check')) syncActionBar();
});

document.addEventListener('input', e => {
    const target = e.target as Element | null;
    if (!container() || !target?.closest('#MainForm') || target.closest('.not-set-form-changed')) return;
    if (!dirty) {
        dirty = true;
        syncActionBar();
    }
});

const hookFormState = (): void => {
    const p = window.$p;
    if (!p || (p.setFormChanged as { ukHooked?: boolean }).ukHooked) return;
    const original = p.setFormChanged;
    const hooked = function (this: unknown, ...args: Parameters<typeof original>) {
        original.apply(this, args);
        syncActionBar();
    };
    (hooked as { ukHooked?: boolean }).ukHooked = true;
    p.setFormChanged = hooked;
    $(document).on('ajaxComplete', () => {
        if (!p.formChanged) dirty = false;
        syncActionBar();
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
