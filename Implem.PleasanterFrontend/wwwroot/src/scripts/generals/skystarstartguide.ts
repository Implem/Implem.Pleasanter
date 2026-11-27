import './tooltip/ui-tooltip';

type StepPlacement = 'Top' | 'Bottom';

interface Step {
    Target: string;
    Placement: StepPlacement;
    Title: string;
    Body: string;
}

const PADDING = 8;
const GAP = 14;
const SCROLL_LOCK_CLASS = 'sg-tour-scroll-lock';
const SCROLL_KEYS = new Set([' ', 'PageUp', 'PageDown', 'Home', 'End', 'ArrowUp', 'ArrowDown']);

const createElement = <K extends keyof HTMLElementTagNameMap>(
    tag: K,
    className?: string,
    text?: string
): HTMLElementTagNameMap[K] => {
    const element = document.createElement(tag);

    if (className) {
        element.className = className;
    }

    if (text !== undefined) {
        element.textContent = text;
    }

    return element;
};

const icon = (name: string): HTMLSpanElement => {
    const span = createElement('span', 'material-symbols-outlined', name);
    span.setAttribute('aria-hidden', 'true');
    return span;
};

const isVisible = (target: Element | null): target is HTMLElement => {
    if (!target) {
        return false;
    }

    const { width, height } = target.getBoundingClientRect();

    return width > 0 && height > 0;
};

const resolveTarget = (selector: string): HTMLElement | null =>
    Array.from(document.querySelectorAll<HTMLElement>(selector)).find(isVisible) ?? null;

const parseSteps = (root: HTMLElement): Step[] => {
    try {
        return JSON.parse(root.dataset.steps ?? '[]') as Step[];
    } catch {
        return [];
    }
};

class StartGuideTour {
    private index = 0;
    private target: HTMLElement | null = null;

    private readonly overlay = createElement('div', 'sg-tour-overlay');
    private readonly spotlight = createElement('div', 'sg-tour-spotlight');
    private readonly tooltip = createElement('ui-tooltip', 'sg-tour-tooltip');
    private readonly title = createElement('span');
    private readonly body = createElement('span');
    private readonly skipButton = createElement('button', 'sg-tour-skip');
    private readonly counter = createElement('span', 'sg-tour-counter');
    private readonly prevButton = createElement('button', 'sg-tour-prev');
    private readonly nextButton = createElement('button', 'sg-tour-next');
    private readonly nextLabel = createElement('span');
    private readonly nextIcon = icon('arrow_forward');

    constructor(
        private readonly steps: Step[],
        private readonly labels: { next: string; done: string; skip: string; previous: string },
        private readonly onFinish: () => void
    ) {
        this.tooltip.setAttribute('role', 'dialog');
        this.tooltip.setAttribute('aria-live', 'polite');
        this.tooltip.setAttribute('align', 'start');
        this.tooltip.setAttribute('offset', String(PADDING + GAP));

        this.title.slot = 'header';
        this.skipButton.slot = 'footer';
        this.counter.slot = 'footer';
        this.prevButton.slot = 'footer';
        this.nextButton.slot = 'footer';

        this.skipButton.type = 'button';
        this.prevButton.type = 'button';
        this.nextButton.type = 'button';
        this.skipButton.textContent = labels.skip;
        this.prevButton.title = labels.previous;
        this.prevButton.setAttribute('aria-label', labels.previous);
        this.prevButton.append(icon('arrow_back'));
        this.nextButton.append(this.nextLabel, this.nextIcon);

        this.tooltip.append(this.title, this.body, this.skipButton, this.counter, this.prevButton, this.nextButton);
    }

    start() {
        document.body.append(this.overlay, this.spotlight, this.tooltip);

        this.nextButton.addEventListener('click', this.next);
        this.prevButton.addEventListener('click', this.previous);
        this.skipButton.addEventListener('click', this.finish);
        this.overlay.addEventListener('click', this.swallowClick);

        window.addEventListener('resize', this.placeSpotlight);
        window.addEventListener('scroll', this.placeSpotlight, true);
        window.addEventListener('wheel', this.blockScroll, { capture: true, passive: false });
        window.addEventListener('touchmove', this.blockScroll, { capture: true, passive: false });
        document.addEventListener('keydown', this.onKeyDown, true);

        this.lockScroll();

        try {
            this.go(0);
        } catch (error) {
            this.finish();
            throw error;
        }
    }

    private next = () => {
        this.go(this.index + 1);
    };

    private previous = () => {
        if (this.index > 0) {
            this.go(this.index - 1, -1);
        }
    };

    private swallowClick = (event: MouseEvent) => {
        event.stopPropagation();
    };

    // ツアー中はユーザー操作によるスクロールを止める（scrollIntoView は影響を受けない）
    private lockScroll() {
        const root = document.documentElement;
        const scrollbarWidth = window.innerWidth - root.clientWidth;

        root.style.setProperty('--sg-tour-scrollbar-width', `${scrollbarWidth}px`);
        root.classList.add(SCROLL_LOCK_CLASS);
    }

    private unlockScroll() {
        const root = document.documentElement;

        root.classList.remove(SCROLL_LOCK_CLASS);
        root.style.removeProperty('--sg-tour-scrollbar-width');
    }

    private blockScroll = (event: Event) => {
        event.preventDefault();
    };

    private onKeyDown = (event: KeyboardEvent) => {
        const actions: Record<string, (() => void) | undefined> = {
            Escape: this.finish,
            Enter: this.next,
            ArrowRight: this.next,
            ArrowLeft: this.index > 0 ? this.previous : undefined
        };

        if (event.key === 'Tab') {
            this.tooltip.classList.add('sg-tour-keyboard');
        }

        const isButton = event.target instanceof HTMLButtonElement;

        // フォーカス中のボタン (スキップ / 前へ) は Enter で自身を押す (既定動作に任せる)
        if (event.key === 'Enter' && isButton) {
            return;
        }

        const action = actions[event.key];

        if (!action) {
            if (SCROLL_KEYS.has(event.key) && !(event.key === ' ' && isButton)) {
                event.preventDefault();
            }

            return;
        }

        event.preventDefault();
        action();
    };

    private go(index: number, direction: 1 | -1 = 1) {
        if (index < 0) {
            // 前のステップの対象がすべて消えていたら、先頭から表示できるステップへ戻す
            this.go(0);
            return;
        }

        if (index >= this.steps.length) {
            this.finish();
            return;
        }

        this.target?.classList.remove('sg-tour-target');

        this.index = index;

        const step = this.steps[index];
        const target = resolveTarget(step.Target);

        if (!target) {
            this.go(index + direction, direction);
            return;
        }

        this.target = target;
        this.target.classList.add('sg-tour-target');

        const isLast = index === this.steps.length - 1;

        this.title.textContent = step.Title;
        this.body.textContent = step.Body;
        this.counter.textContent = `${index + 1} / ${this.steps.length}`;
        this.nextLabel.textContent = isLast ? this.labels.done : this.labels.next;
        this.nextIcon.textContent = isLast ? 'check' : 'arrow_forward';
        this.nextButton.classList.toggle('sg-tour-next-done', isLast);
        this.prevButton.hidden = index === 0;

        const { top, bottom } = target.getBoundingClientRect();

        if (top < 0 || bottom > window.innerHeight) {
            target.scrollIntoView({ block: 'center' });
        }

        this.placeSpotlight();

        this.tooltip.placement = step.Placement === 'Top' ? 'top' : 'bottom';
        this.tooltip.show(target);

        this.nextButton.focus({ preventScroll: true });
    }

    private placeSpotlight = () => {
        if (!this.target) {
            return;
        }

        const { top, left, width, height } = this.target.getBoundingClientRect();

        Object.assign(this.spotlight.style, {
            top: `${top - PADDING}px`,
            left: `${left - PADDING}px`,
            width: `${width + PADDING * 2}px`,
            height: `${height + PADDING * 2}px`
        });
    };

    private finish = () => {
        this.target?.classList.remove('sg-tour-target');
        this.target = null;

        this.tooltip.hide();
        this.overlay.remove();
        this.spotlight.remove();
        this.tooltip.remove();

        window.removeEventListener('resize', this.placeSpotlight);
        window.removeEventListener('scroll', this.placeSpotlight, true);
        window.removeEventListener('wheel', this.blockScroll, true);
        window.removeEventListener('touchmove', this.blockScroll, true);
        document.removeEventListener('keydown', this.onKeyDown, true);

        this.unlockScroll();

        this.onFinish();
    };
}

let activeTour: StartGuideTour | null = null;

const runTour = (root: HTMLElement | null, onFinish: () => void): boolean => {
    if (!root || activeTour) {
        return false;
    }

    const steps = parseSteps(root).filter(step => resolveTarget(step.Target));

    if (steps.length === 0) {
        return false;
    }

    const labels = {
        next: root.dataset.next ?? 'Next',
        done: root.dataset.done ?? 'Done',
        skip: root.dataset.skip ?? 'Skip',
        previous: root.dataset.previous ?? 'Previous'
    };

    activeTour = new StartGuideTour(steps, labels, () => {
        activeTour = null;
        onFinish();
    });

    activeTour.start();

    return true;
};

const startSkystarStartGuide = () => {
    runTour(document.getElementById('SkystarStartGuide'), () => $p.setStartGuide(1));
};

const featureGuideKey = (root: HTMLElement): string => {
    const userId = (document.getElementById('UserId') as HTMLInputElement | null)?.value ?? '';
    return `skystar-guide:${root.dataset.feature ?? ''}:${userId}`;
};

const readSeen = (key: string): boolean => {
    try {
        return localStorage.getItem(key) === '1';
    } catch {
        return false;
    }
};

const writeSeen = (key: string): void => {
    try {
        localStorage.setItem(key, '1');
    } catch {
        return;
    }
};

const startSkystarFeatureGuide = (force = false) => {
    const root = document.getElementById('SkystarFeatureGuide');

    if (!root) {
        return;
    }

    const key = featureGuideKey(root);

    if (!force && readSeen(key)) {
        return;
    }

    runTour(root, () => writeSeen(key));
};

export const SkystarStartGuide = {
    startSkystarStartGuide,
    startSkystarFeatureGuide
};

Object.assign($p, SkystarStartGuide);

$(() => {
    startSkystarStartGuide();
    window.setTimeout(() => startSkystarFeatureGuide(), 400);
});
