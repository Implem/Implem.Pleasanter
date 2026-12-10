const NAV_OPEN = 'uk-nav-open';
const FAB_OPEN = 'uk-fab-open';

const ICONS: Record<string, string> = {
    GoBack: 'arrow_back',
    UpdateCommand: 'save',
    CreateCommand: 'save',
    UpdateByGridCommand: 'save',
    UpdateDashboardPartLayouts: 'save',
    OpenCopyDialogCommand: 'content_copy',
    ReferenceCopyCommand: 'content_copy',
    MoveTargetsCommand: 'drive_file_move',
    BulkMoveTargetsCommand: 'drive_file_move',
    EditOutgoingMail: 'mail',
    RegistrationId: 'mail',
    RegistrationApproval: 'how_to_reg',
    DeleteCommand: 'delete',
    OpenDeleteSiteDialogCommand: 'delete',
    BulkDeleteCommand: 'delete_sweep',
    OpenExportSelectorDialogCommand: 'download',
    ExportCrosstabCommand: 'download',
    EditImportSettings: 'upload',
    OpenBulkUpdateSelectorDialogCommand: 'edit_note',
    EditOnGridCommand: 'edit',
    BulkProcessCommand: 'play_arrow',
    BulkProcessCancelCommand: 'close'
};
const PRIMARY_IDS = [
    'UpdateCommand',
    'CreateCommand',
    'UpdateByGridCommand',
    'UpdateDashboardPartLayouts',
    'BulkProcessCommand'
];

const isSkystar = (): boolean => (document.getElementById('Theme') as HTMLInputElement | null)?.value === 'skystar';

const icon = (name: string): HTMLSpanElement => {
    const span = document.createElement('span');
    span.className = 'material-symbols-outlined';
    span.setAttribute('aria-hidden', 'true');
    span.textContent = name;
    return span;
};

const commandButtons = (): HTMLButtonElement[] =>
    Array.from(document.querySelectorAll<HTMLButtonElement>('#MainCommands > button')).filter(
        button => button.style.display !== 'none' && !button.disabled && !button.classList.contains('ui-state-disabled')
    );

const setFabOpen = (open: boolean): void => {
    document.body.classList.toggle(FAB_OPEN, open);
    const fab = document.getElementById('SkystarFab');
    fab?.setAttribute('aria-expanded', String(open));
    const glyph = fab?.querySelector('.material-symbols-outlined');
    if (glyph) glyph.textContent = open ? 'close' : 'menu';
};

const setNavOpen = (open: boolean): void => {
    if (open) setFabOpen(false);
    document.body.classList.toggle(NAV_OPEN, open);
    document.getElementById('SkystarNavToggle')?.setAttribute('aria-expanded', String(open));
};

const buildNavToggle = (): void => {
    const header = document.getElementById('Header');
    const menuBar = document.getElementById('MenuBar');
    if (!header || !menuBar || document.getElementById('SkystarNavToggle')) return;
    const toggle = document.createElement('button');
    toggle.type = 'button';
    toggle.id = 'SkystarNavToggle';
    toggle.setAttribute('aria-label', menuBar.dataset.menuLabel ?? '');
    toggle.setAttribute('aria-controls', 'MenuBar');
    toggle.setAttribute('aria-expanded', 'false');
    toggle.appendChild(icon('menu'));
    header.prepend(toggle);
    const backdrop = document.createElement('div');
    backdrop.id = 'SkystarNavBackdrop';
    menuBar.before(backdrop);
};

const SEARCH_OPEN = 'uk-search-open';

const setSearchOpen = (open: boolean): void => {
    document.body.classList.toggle(SEARCH_OPEN, open);
    document.getElementById('SkystarSearchToggle')?.setAttribute('aria-expanded', String(open));
    if (open) document.querySelector<HTMLInputElement>('#SearchField input')?.focus();
};

const buildSearchToggle = (): void => {
    const header = document.getElementById('Header');
    const input = document.querySelector<HTMLInputElement>('#SearchField input');
    if (!header || !input || document.getElementById('SkystarSearchToggle')) return;
    const toggle = document.createElement('button');
    toggle.type = 'button';
    toggle.id = 'SkystarSearchToggle';
    toggle.setAttribute('aria-label', input.placeholder);
    toggle.setAttribute('aria-controls', 'SearchField');
    toggle.setAttribute('aria-expanded', 'false');
    toggle.appendChild(icon('search'));
    const account = document.getElementById('AccountMenuActions');
    if (account) account.before(toggle);
    else header.appendChild(toggle);
};

const syncSubtitle = (): void => {
    const link = document.querySelector<HTMLElement>('#Breadcrumb .uk-breadcrumb-item:last-child .uk-breadcrumb-link');
    if (!link) return;
    const aggregations = document.getElementById('Aggregations');
    const count = aggregations?.querySelector(':scope > .data')?.textContent?.trim();
    const label = aggregations?.querySelector(':scope > .label')?.textContent?.trim();
    const subtitle = count ? `${label ? `${label} ` : ''}${count}` : '';
    if (subtitle) {
        if (link.dataset.subtitle !== subtitle) link.dataset.subtitle = subtitle;
    } else if (link.dataset.subtitle !== undefined) {
        delete link.dataset.subtitle;
    }
};

const buildFab = (): void => {
    if (document.getElementById('SkystarFab')) return;
    const label = document.getElementById('MainCommandsContainer')?.dataset.more ?? '';
    const fab = document.createElement('button');
    fab.type = 'button';
    fab.id = 'SkystarFab';
    fab.setAttribute('aria-label', label);
    fab.setAttribute('aria-haspopup', 'menu');
    fab.setAttribute('aria-expanded', 'false');
    fab.appendChild(icon('menu'));
    const dial = document.createElement('div');
    dial.id = 'SkystarFabMenu';
    dial.setAttribute('role', 'menu');
    const scrim = document.createElement('div');
    scrim.id = 'SkystarFabScrim';
    document.body.append(scrim, dial, fab);
};

const fillDial = (): void => {
    const dial = document.getElementById('SkystarFabMenu');
    if (!dial) return;
    dial.replaceChildren();
    const buttons = commandButtons();
    const primary = buttons.filter(b => PRIMARY_IDS.includes(b.id));
    const danger = buttons.filter(b => !PRIMARY_IDS.includes(b.id) && b.classList.contains('button-negative'));
    const rest = buttons.filter(b => !primary.includes(b) && !danger.includes(b));
    [...danger, ...rest, ...primary].forEach(button => {
        const item = document.createElement('button');
        item.type = 'button';
        item.className = 'uk-fab-action';
        if (primary.includes(button)) item.classList.add('is-primary');
        if (danger.includes(button)) item.classList.add('is-danger');
        item.setAttribute('role', 'menuitem');
        item.dataset.commandId = button.id;
        const text = document.createElement('span');
        text.className = 'uk-fab-label';
        text.textContent = button.textContent?.trim() ?? '';
        const badge = document.createElement('span');
        badge.className = 'uk-fab-mini';
        badge.appendChild(icon(ICONS[button.id] ?? 'chevron_right'));
        item.append(text, badge);
        dial.appendChild(item);
    });
};

const syncFab = (): void => {
    const hasCommands = commandButtons().length > 0;
    document.body.classList.toggle('uk-fab-available', hasCommands);
    if (!hasCommands) setFabOpen(false);
};

document.addEventListener('click', e => {
    const target = e.target as Element | null;
    if (!target || !isSkystar()) return;
    if (target.closest('#SkystarNavToggle')) {
        setNavOpen(!document.body.classList.contains(NAV_OPEN));
        return;
    }
    if (target.closest('#SkystarSearchToggle')) {
        setSearchOpen(!document.body.classList.contains(SEARCH_OPEN));
        return;
    }
    if (target.closest('#SkystarNavBackdrop')) {
        setNavOpen(false);
        return;
    }
    if (
        document.body.classList.contains(NAV_OPEN) &&
        target.closest('#MenuBar .uk-menu-item > a, #MenuBar .uk-menu:not(.uk-menu-has-list) a')
    ) {
        setNavOpen(false);
    }
    if (target.closest('#SkystarFab')) {
        const open = !document.body.classList.contains(FAB_OPEN);
        if (open) fillDial();
        setFabOpen(open);
        return;
    }
    if (target.closest('#SkystarFabScrim')) {
        setFabOpen(false);
        return;
    }
    const action = target.closest<HTMLElement>('#SkystarFabMenu [data-command-id]');
    if (action) {
        setFabOpen(false);
        const active = document.activeElement;
        if (active instanceof HTMLElement && active !== document.body) active.blur();
        (document.getElementById(action.dataset.commandId ?? '') as HTMLButtonElement | null)?.click();
    }
});

document.addEventListener('keydown', e => {
    if (e.key !== 'Escape' || !isSkystar()) return;
    setNavOpen(false);
    setFabOpen(false);
    setSearchOpen(false);
});

let syncScheduled = false;

const observer = new MutationObserver(() => {
    if (syncScheduled) return;
    syncScheduled = true;
    requestAnimationFrame(() => {
        syncScheduled = false;
        syncFab();
        syncSubtitle();
    });
});

const init = (): void => {
    if (!isSkystar()) return;
    buildNavToggle();
    buildSearchToggle();
    buildFab();
    syncFab();
    syncSubtitle();
    const commands = document.getElementById('Application');
    if (commands)
        observer.observe(commands, {
            childList: true,
            subtree: true,
            attributes: true,
            attributeFilter: ['style', 'disabled']
        });
    window.matchMedia('(width > 768px)').addEventListener('change', e => {
        if (e.matches) {
            setNavOpen(false);
            setFabOpen(false);
            setSearchOpen(false);
        }
    });
};

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
} else {
    init();
}

export {};
