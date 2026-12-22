import { Marked } from 'marked';
import DOMPurify from 'dompurify';
import hljs from 'highlight.js';
import $ from 'jquery';

import type { Tokens, Token } from 'marked';

import { ImageViewerModal } from '../../generals/modal/imageViewerModal';
import styleCode from './markdownField.scss?inline';
import highlightStyle from 'highlight.js/styles/github-dark.css?inline';

type ViewerType = 'auto' | 'manual' | 'disabled';

class MarkdownFieldElement extends HTMLElement {
    static ALLOWED_IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/gif', 'image/webp', 'image/bmp'];
    static AnchorTargetBlank?: boolean;
    static isStyleAppended: boolean = false;
    static imageViewerModal: HTMLElement;
    private isEditable: boolean = false;
    private isDisabled: boolean = false;
    private isReadonly: boolean = false;
    private isComment: boolean = false;
    private isImageUsable: boolean = false;
    private isCameraDisabled: boolean = false;
    private switchTimeId?: number | NodeJS.Timeout;
    private ColumnId: string;
    private controller: HTMLTextAreaElement;
    private viewerElem: HTMLDivElement | null = null;
    private editorBtnElem: HTMLButtonElement | null = null;
    private viewerBtnElem: HTMLButtonElement | null = null;
    private filesBtnElem: HTMLInputElement | null = null;
    private photoBtnElem: HTMLButtonElement | null = null;
    private viewerType: ViewerType = 'auto';
    private static readonly PLACEHOLDER_BASE = 'http://ph.invalid/';
    private static readonly PLACEHOLDER_BASE_ESCAPED = MarkdownFieldElement.PLACEHOLDER_BASE.replace(
        /[.*+?^${}()|[\]\\]/g,
        '\\$&'
    );
    private static readonly PLACEHOLDER_HREF_REGEX = new RegExp(
        `^${MarkdownFieldElement.PLACEHOLDER_BASE_ESCAPED}(\\d+)/$`,
        'i'
    );
    // 退避の表に入れる URL の先頭の形(UNC か notes://)
    private static readonly STORED_URL_PREFIX_REGEX = /^(?:\\\\|notes:\/\/)/i;
    // 数値文字参照の 128〜159 を、HTML の読み込みと同じく Windows-1252 の文字に読み替える表
    private static readonly C1_REPLACEMENTS = [
        0x20ac, 0x81, 0x201a, 0x192, 0x201e, 0x2026, 0x2020, 0x2021, 0x2c6, 0x2030, 0x160, 0x2039, 0x152, 0x8d, 0x17d,
        0x8f, 0x90, 0x2018, 0x2019, 0x201c, 0x201d, 0x2022, 0x2013, 0x2014, 0x2dc, 0x2122, 0x161, 0x203a, 0x153, 0x9d,
        0x17e, 0x178
    ];
    private static readonly URL_REGEX: RegExp = /(?:(?:https?|ftp):\/\/|www\.)(?:[a-zA-Z0-9-]+\.?)+[^\s<]*/gi;
    private static readonly EMAIL_REGEX: RegExp =
        /[A-Za-z0-9._+-]+@[a-zA-Z0-9_-]+(?:\.[a-zA-Z0-9_-]*[a-zA-Z0-9])+(?![_-])/g;
    private customSchemeLinks: Array<{ url: string; displayText?: string }> = [];
    private uncPathRegex: RegExp =
        /\B\\\\[^\\/:*?"<>|\r\n\s]+\\[^\\/:*?"<>|\r\n\s]+(?:\\[^\\/:*?"<>|\r\n()\s]*(?:\([^\\/:*?"<>|\r\n()]*\)[^\\/:*?"<>|\r\n()\s]*)?)*[^\\/:*?"<>|\r\n()[\]\s]/gi;
    private mdLinkCustomSchemeRegex: RegExp =
        /(\[(?:[^\\[\]]|\\.|![^\]]*\]\([^)]*\))*\]\()((?:\\\\|notes:\/\/)[^()\s]*(?:\([^()]*\)[^()\s]*)*)(\s+(?:"[^"]*"|'[^']*'))?(\))/gi;
    private notesLinkRegex: RegExp = /\bnotes:\/\/[^\s<()>[\]"]+/gi;

    constructor() {
        super();
        this.initStyle();
        this.initHtml();
        this.controller = this.querySelector('textarea')!;
        this.ColumnId = this.controller.id;
    }

    connectedCallback() {
        this.isDisabled = Boolean(this.controller.disabled);
        this.isReadonly = this.isDisabled || Boolean(this.controller.dataset.readonly);
        this.isComment = this.controller.hasAttribute('data-comment');
        this.isCameraDisabled = this.controller.hasAttribute('data-camera-disabled');
        this.isImageUsable = this.controller.classList.contains('upload-image');
        if (this.controller.dataset.enablelightbox === '1' && !MarkdownFieldElement.imageViewerModal) {
            MarkdownFieldElement.imageViewerModal = document.createElement('image-viewer-modal');
            document.body.appendChild(MarkdownFieldElement.imageViewerModal);
        }
        this.initModule();
        this.addEvents(this.isReadonly);
    }

    private initModule() {
        this.controller.classList.add('md-editor');
        this.viewerType = (this.controller.dataset.viewerType as ViewerType) || 'auto';
        this.viewerElem = this.querySelector('.md-viewer');
        if (MarkdownFieldElement.AnchorTargetBlank === undefined) {
            MarkdownFieldElement.AnchorTargetBlank = document.querySelector('#AnchorTargetBlank') ? true : false;
        }
        if (this.isComment) this.classList.add('is-comment');
        if (!this.isReadonly) {
            this.editorBtnElem = this.querySelector('.md-btn.is-editor');
            this.viewerBtnElem = this.querySelector('.md-btn.is-viewer');
            this.filesBtnElem = this.querySelector('.md-btn.is-files input');
            this.photoBtnElem = this.querySelector('.md-btn.is-photo');
            switch (this.viewerType) {
                case 'auto':
                    this.viewerBtnElem?.remove();
                    break;
                case 'disabled':
                    this.viewerElem?.remove();
                    this.viewerBtnElem?.remove();
                    this.editorBtnElem?.remove();
                    this.showEditor();
                    this.viewerMarked = undefined;
                    break;
            }
            if (!this.isImageUsable) {
                this.filesBtnElem?.remove();
                this.photoBtnElem?.remove();
                this.querySelector('.bottom-tools')?.remove();
            }
            if (this.isCameraDisabled) {
                this.photoBtnElem?.remove();
            }
            if (this.viewerType === 'disabled') return;
            if (this.controller.value || this.isComment) {
                this.showViewer();
            } else {
                this.showEditor();
            }
        } else {
            this.querySelector('.md-btn.is-editor')?.remove();
            this.querySelector('.md-btn.is-viewer')?.remove();
            this.querySelector('.bottom-tools')?.remove();
            this.viewerElem?.classList.add('control-text', 'not-send');
            this.controller.disabled = true;
            if (this.isDisabled) {
                this.classList.add('is-disabled');
                this.controller.remove();
            }
            this.showViewer();
        }
    }

    private addEvents(isReadonly: boolean = false) {
        if (!isReadonly) {
            switch (this.viewerType) {
                case 'auto':
                    this.controller.addEventListener('focusout', this.onEditorFocusout);
                    break;
                case 'manual':
                    this.viewerBtnElem?.addEventListener('click', this.onViewerBtnClick);
                    break;
            }
            if (this.viewerType !== 'disabled') {
                this.viewerElem?.addEventListener('dblclick', this.onViewerDoubleClick);
                this.editorBtnElem?.addEventListener('click', this.onEditorBtnClick);
            }
            this.controller.addEventListener('input', this.onEditorInput);
            this.controller.addEventListener('change', this.onEditorChange);
        }
        if (this.viewerType !== 'disabled') {
            this.viewerElem?.addEventListener('click', this.onViewerClick);
        }
        if (this.isImageUsable) {
            this.controller.addEventListener('paste', this.onEditorPaste);
            this.filesBtnElem?.addEventListener('click', this.onFilesClick);
            this.filesBtnElem?.addEventListener('change', this.onFilesUpdate);
            this.photoBtnElem?.addEventListener('click', this.onPhotoBtnClick);
        }
    }

    public showEditor(autoFocus?: boolean) {
        this.setAttribute('data-editable', '');
        this.isEditable = true;
        this.setEditorHeight();
        if (autoFocus) this.controller.focus({ preventScroll: true });
    }

    private viewerMarked? = new Marked({
        gfm: true,
        breaks: true,
        renderer: {
            html: token => this.escapeHtml(token.text),
            link: token => this.mdRenderLink(token),
            image: token => this.mdRenderImage(token),
            code: token => this.mdRenderCode(token)
        }
    });

    private renderLinkText = (token: Tokens.Link): string => {
        if ('tokens' in token && token.tokens && token.tokens.length > 0) {
            return token.tokens.map(t => this.renderInlineToken(t)).join('');
        }
        return this.escapeHtml(decodeURIComponent(token.text));
    };

    private renderInlineToken = (token: Token): string => {
        switch (token.type) {
            case 'link': {
                return this.mdRenderLink(token as Tokens.Link);
            }
            case 'image': {
                const imgToken = token as Tokens.Image;
                const href = imgToken.href.toLowerCase();
                if (href.startsWith('javascript:') || href.startsWith('data:')) {
                    return `<span class="invalid-image" title="Invalid image URL">${this.escapeHtml(imgToken.text)}</span>`;
                }
                return `<img src="${this.escapeAttribute(encodeURI(imgToken.href))}?thumbnail=1" alt="${this.escapeAttribute(imgToken.text)}"${imgToken.title ? ` title="${this.escapeAttribute(imgToken.title)}"` : ''}>`;
            }
            case 'strong':
                if ('tokens' in token && token.tokens) {
                    return `<strong>${token.tokens.map(t => this.renderInlineToken(t)).join('')}</strong>`;
                }
                return `<strong>${this.escapeHtml(token.text)}</strong>`;
            case 'em':
                if ('tokens' in token && token.tokens) {
                    return `<em>${token.tokens.map(t => this.renderInlineToken(t)).join('')}</em>`;
                }
                return `<em>${this.escapeHtml(token.text)}</em>`;
            case 'del':
                if ('tokens' in token && token.tokens) {
                    return `<del>${token.tokens.map(t => this.renderInlineToken(t)).join('')}</del>`;
                }
                return `<del>${this.escapeHtml(token.text)}</del>`;
            case 'codespan':
                return `<code>${this.escapeHtml(this.restorePlaceholdersInText(token.text))}</code>`;
            case 'text':
                return this.escapeHtml(token.text);
            case 'escape':
                return this.escapeHtml(token.text);
            case 'br':
                return '<br>';
            case 'html':
                return this.escapeHtml(token.raw);
            default:
                if ('text' in token) {
                    return this.escapeHtml(token.text || '');
                }
                return this.escapeHtml(token.raw || '');
        }
    };

    private mdRenderLink = (token: Tokens.Link) => {
        const title = token.title ? ` title="${this.escapeAttribute(token.title)}"` : '';
        const linkText = this.renderLinkText(token);
        return `<a href="${this.escapeAttribute(token.href)}"${title}>${linkText}</a>`;
    };

    private mdRenderImage = (token: Tokens.Image) => {
        const href = token.href.toLowerCase();
        if (href.startsWith('javascript:') || href.startsWith('data:')) {
            return `<figure><span class="invalid-image" title="Invalid image URL">${this.escapeHtml(token.text)}</span></figure>`;
        }
        return /*html */ `<figure><img src="${this.escapeAttribute(encodeURI(token.href))}?thumbnail=1" alt="${this.escapeAttribute(token.text)}"${token.title ? ` title="${this.escapeAttribute(token.title)}"` : ''}></figure>`;
    };

    private mdRenderCode = (token: Tokens.Code) => {
        const lang = (token.lang || '').trim();
        const text = this.restorePlaceholdersInText(token.text);
        let highlighted: string;
        if (lang && hljs.getLanguage(lang)) {
            highlighted = hljs.highlight(text, { language: lang }).value;
        } else {
            highlighted = hljs.highlightAuto(text).value;
        }
        return `<div class="md-code-block">
                    <button class="md-code-copy">
                        <span class="md-btn-icon material-symbols-outlined">content_copy</span>
                        <pre class="md-code-copy-item" name="copy_data">${this.escapeHtml(text)}</pre>
                    </button>
                    <div class="md-code-copied">Copied!</div>
                    <pre><code class="hljs ${lang ? `language-${this.escapeHtml(lang)}` : ''}">${highlighted}</code></pre>
                </div>`;
    };

    private notesRender = (token: Token): string => {
        switch (token.type) {
            case 'link': {
                return this.mdRenderLink(token as Tokens.Link);
            }
            case 'image': {
                return this.mdRenderImage(token as Tokens.Image);
            }
            case 'text':
            case 'paragraph':
                if ('tokens' in token && token.tokens?.length) {
                    return token.tokens.map(_token => this.notesRender(_token)).join('');
                } else {
                    return token.raw;
                }
            case 'space':
            case 'br':
                return token.raw;
            case 'escape':
                return token.text;
            default:
                return token.raw;
        }
    };

    private escapeHtml(str: string): string {
        return str
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&apos;');
    }

    // 属性の値は、数値文字参照を文字に直してからエスケープする。無害化はこの文字の値で確かめる
    private escapeAttribute(str: string): string {
        return this.escapeHtml(this.decodeNumericReferences(str));
    }

    private restorePlaceholdersInText(text: string, toValue: (url: string) => string = url => url): string {
        return text.replace(
            new RegExp(`${MarkdownFieldElement.PLACEHOLDER_BASE_ESCAPED}(\\d+)/`, 'g'),
            (match, indexStr) => {
                const entry = this.customSchemeLinks[parseInt(indexStr, 10)];
                return entry !== undefined ? toValue(entry.url) : match;
            }
        );
    }

    // 退避の表の URL を、属性の値にする形にする。数値文字参照は文字に直す。
    // 文字のノードに戻す URL は restoreNumericReferencesInText が文字に直すので、ここは属性の値にだけ使う。
    // 直した値の先頭が退避したときの形でなければ、書いたままの値を使う
    private storedUrlForAttribute(url: string): string {
        const decoded = this.decodeNumericReferences(url);
        return MarkdownFieldElement.STORED_URL_PREFIX_REGEX.test(decoded) ? decoded : url;
    }

    private escapeMarkdown(str: string): string {
        const autoLinks: string[] = [];
        str = str.replace(/\uE001/g, '\uE001\uE001');
        str = str.replace(MarkdownFieldElement.URL_REGEX, match => {
            autoLinks.push(match);
            return `\uE001ESC${autoLinks.length - 1}\uE001`;
        });
        str = str.replace(MarkdownFieldElement.EMAIL_REGEX, match => {
            autoLinks.push(match);
            return `\uE001ESC${autoLinks.length - 1}\uE001`;
        });
        str = str
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/#/g, '&#35;')
            .replace(/\*/g, '&#42;')
            .replace(/_/g, '&#95;')
            .replace(/~/g, '&#126;')
            .replace(/- /g, '-&nbsp;')
            .replace(/\+ /g, '+&nbsp;')
            .replace(/\* /g, '&#42;&nbsp;')
            .replace(/\[ \](?!\()/g, '&#91;&nbsp;&#93;')
            .replace(/\[x\](?!\()/gi, '&#91;x&#93;')
            .replace(/\d+\. /g, m => m.replace(/\. /, '&#46;&nbsp;'))
            .replace(/\\/g, '\\\\')
            .replace(/`/g, '&#96;')
            .replace(/\|/g, '&#124;')
            .replace(/---/g, '&#45;&#45;&#45;');
        str = str.replace(/\uE001ESC(\d+)\uE001/g, (_, i) => autoLinks[parseInt(i, 10)]);
        return str.replace(/\uE001\uE001/g, '\uE001');
    }

    private replaceWithPlaceholders(md: string): string {
        this.customSchemeLinks = [];
        const codeBlocks: string[] = [];
        md = md.replace(/\uE000/g, '\uE000\uE000');
        const protectCode = (match: string): string => {
            const idx = codeBlocks.length;
            codeBlocks.push(match);
            return `\uE000ESC${idx}\uE000`;
        };
        // インラインコード（複数バックティック・単体バックティック）を保護
        // URL 正規表現がバッククオートを消費してコードスパン構文を壊すのを防ぐ
        // フェンス・インデントコードブロックは mdRenderCode 内の restorePlaceholdersInText で復元する
        md = md.replace(/(`{2,})(?:(?!\n\n)[\s\S])+?\1|`[^`\n]+`/g, protectCode);
        const storePath = (url: string, displayText?: string): string => {
            const index = this.customSchemeLinks.length;
            this.customSchemeLinks.push({ url, displayText });
            return `${MarkdownFieldElement.PLACEHOLDER_BASE}${index}/`;
        };
        this.mdLinkCustomSchemeRegex.lastIndex = 0;
        md = md.replace(this.mdLinkCustomSchemeRegex, (_, prefix, url, title, suffix) => {
            const linkText = prefix.slice(1, -2);
            return `${prefix}${storePath(url, linkText)}${title || ''}${suffix}`;
        });
        this.uncPathRegex.lastIndex = 0;
        md = md.replace(this.uncPathRegex, url => storePath(url));
        this.notesLinkRegex.lastIndex = 0;
        md = md.replace(this.notesLinkRegex, url => storePath(url));
        md = md.replace(/\uE000ESC(\d+)\uE000/g, (match, i) => {
            const idx = parseInt(i, 10);
            return idx < codeBlocks.length ? codeBlocks[idx] : match;
        });
        return md.replace(/\uE000\uE000/g, '\uE000');
    }

    private static textNodesOf(root: Node): Text[] {
        const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
        const nodes: Text[] = [];
        for (let node = walker.nextNode(); node; node = walker.nextNode()) {
            nodes.push(node as Text);
        }
        return nodes;
    }

    private static attributesOf(root: DocumentFragment | Element): Attr[] {
        return Array.from(root.querySelectorAll('*')).flatMap(elem => Array.from(elem.attributes));
    }

    private static containsPlaceholder(elem: Element): boolean {
        const base = MarkdownFieldElement.PLACEHOLDER_BASE;
        return (
            MarkdownFieldElement.textNodesOf(elem).some(text => text.data.includes(base)) ||
            MarkdownFieldElement.attributesOf(elem).some(attr => attr.value.includes(base))
        );
    }

    private restoreFromPlaceholders(fragment: DocumentFragment) {
        fragment.querySelectorAll('a[href]').forEach(anchor => {
            // 退避したときの形(PLACEHOLDER_BASE + 番号 + /)のリンク先だけを、退避の表から戻す
            const match = MarkdownFieldElement.PLACEHOLDER_HREF_REGEX.exec(anchor.getAttribute('href') ?? '');
            if (!match) return;
            const entry = this.customSchemeLinks[parseInt(match[1], 10)];
            // 表に無い番号は、リンクを外して中身だけを残す
            if (entry === undefined) {
                anchor.replaceWith(...Array.from(anchor.childNodes));
                return;
            }
            // 中身にプレースホルダーが残っているのは、平文の UNC/notes の URL が自動リンクになったとき。
            // [text](\\url) で書いた元の文字があればそれを、なければ元の URL を表示する
            if (MarkdownFieldElement.containsPlaceholder(anchor)) {
                anchor.textContent = entry.displayText ?? entry.url;
            }
            const url = this.storedUrlForAttribute(entry.url);
            const isUnc = url.startsWith('\\\\');
            anchor.setAttribute('href', isUnc ? `file://${url}` : url);
        });
        // 文字や属性の値に残ったプレースホルダーを、元の URL に戻す
        MarkdownFieldElement.textNodesOf(fragment).forEach(text => {
            const restored = this.restorePlaceholdersInText(text.data);
            if (restored !== text.data) text.data = restored;
        });
        MarkdownFieldElement.attributesOf(fragment).forEach(attr => {
            const restored = this.restorePlaceholdersInText(attr.value, url => this.storedUrlForAttribute(url));
            if (restored !== attr.value) attr.value = restored;
        });
    }

    private decodeNumericReferences(str: string): string {
        return str.replace(/&#(\d+);/g, (_, digits: string) => {
            const code = parseInt(digits, 10);
            if (code === 0 || code > 0x10ffff || (code >= 0xd800 && code <= 0xdfff)) return '\uFFFD';
            if (code >= 0x80 && code <= 0x9f)
                return String.fromCodePoint(MarkdownFieldElement.C1_REPLACEMENTS[code - 0x80]);
            return String.fromCodePoint(code);
        });
    }

    // エスケープされて文字のまま残った数値文字参照(&#NNN;)を、文字のノードの上でだけ文字に戻す。
    // 属性の値は escapeAttribute(描く前)と storedUrlForAttribute(退避の表から戻すとき)が文字に直すので、ここでは触らない
    private restoreNumericReferencesInText(fragment: DocumentFragment) {
        fragment.normalize();
        MarkdownFieldElement.textNodesOf(fragment).forEach(text => {
            const decoded = this.decodeNumericReferences(text.data);
            if (decoded !== text.data) text.data = decoded;
        });
    }

    private finalizeViewerDom() {
        this.viewerElem!.querySelectorAll('pre code a').forEach(a => {
            const textNode = document.createTextNode(a.textContent || '');
            a.replaceWith(textNode);
        });
        if (MarkdownFieldElement.AnchorTargetBlank) {
            this.viewerElem!.querySelectorAll('a').forEach(a => {
                const anchor = a as HTMLAnchorElement;
                anchor.target = '_blank';
                anchor.rel = 'noopener noreferrer';
            });
        }
    }

    public showViewer() {
        if (!this.viewerMarked || !this.viewerElem) return;
        if (this.controller.value || this.isReadonly || this.isComment) {
            let md = this.controller.value;
            md = this.replaceWithPlaceholders(md);
            if (md.indexOf('[md]') === 0) {
                md = md.slice(4);
                md = String(this.viewerMarked!.parse(md));
            } else {
                const tokens = this.viewerMarked?.lexer(this.escapeMarkdown(md));
                md = tokens!.map(token => this.notesRender(token)).join('');
                md = `<div class="notes">${md}<br></div>`;
            }
            // body 要素ができない本文 (frameset だけの本文など) では null が返るので、空の表示にする
            const fragment =
                DOMPurify.sanitize(md, {
                    ADD_ATTR: ['title'],
                    RETURN_DOM_FRAGMENT: true
                }) ?? document.createDocumentFragment();
            this.restoreFromPlaceholders(fragment);
            this.restoreNumericReferencesInText(fragment);
            this.viewerElem!.replaceChildren(fragment);
            this.finalizeViewerDom();
            this.removeAttribute('data-editable');
            this.isEditable = false;
        } else if (!this.controller.value) {
            this.viewerElem!.innerHTML = '';
            if (!this.isReadonly && !this.isComment) {
                this.showEditor();
            }
        }
    }

    private setEditorHeight = () => {
        if (CSS.supports('field-sizing', 'content') || this.viewerType === 'disabled') return;

        const BORDER_ADJUSTMENT = 2;
        const dummy = document.createElement('textarea');
        const ctrlStyle = window.getComputedStyle(this.controller);
        dummy.style.visibility = 'hidden';
        dummy.style.position = 'absolute';
        dummy.style.width = `${this.controller.clientWidth}px`;
        dummy.style.font = ctrlStyle.font;
        dummy.style.lineHeight = ctrlStyle.lineHeight;
        dummy.style.padding = ctrlStyle.padding;
        dummy.style.boxSizing = ctrlStyle.boxSizing;
        dummy.textContent = this.controller.value;
        document.body.appendChild(dummy);
        const heightValue = dummy.scrollHeight + BORDER_ADJUSTMENT;
        document.body.removeChild(dummy);
        if (heightValue) this.style.setProperty('--component-height', `${heightValue}px`);
    };

    private getSelectedFileBinary(event: Event) {
        const input = event.target as HTMLInputElement;
        if (input.files && input.files.length > 0) {
            this.uploadBinary(input.files[0]);
            input.value = '';
        }
    }

    private getClipboardBinary(event: ClipboardEvent) {
        if (event.clipboardData && event.clipboardData.types.indexOf('text/plain') === -1) {
            const items = event.clipboardData.items;
            Array.from(items).forEach(item => {
                const blob = item.getAsFile();
                if (blob && item.type.indexOf('image') !== -1) {
                    this.uploadBinary(blob);
                }
            });
        }
    }

    private uploadBinary(blob: File) {
        if (!blob || !MarkdownFieldElement.ALLOWED_IMAGE_TYPES.includes(blob.type)) {
            return;
        }
        if (!$p.validateImageUploadFileSize(blob)) {
            return;
        }
        const dir = $p.isForm() ? 'formbinaries' : 'binaries';
        const uploadController = `${dir}/uploadimage`;
        const trElem = document.getElementById(this.ColumnId)?.closest('tr');
        const dialogIdField: HTMLInputElement | null = document.querySelector('#EditorInDialogRecordId');
        let url: string = (document.querySelector('#BaseUrl') as HTMLInputElement).value;
        if (trElem) {
            url += trElem.dataset.id + '/_action_';
        } else if (dialogIdField) {
            url += dialogIdField.value + '/_action_';
        } else {
            url = document.querySelector('.main-form')!.getAttribute('action')!;
        }
        url = url.replace('_action_', `${uploadController}`);

        const formData = new FormData();
        formData.append('ControlId', this.ColumnId);
        if (blob) formData.append('file', blob);

        $p.multiUpload(url, formData, undefined, undefined, (json: string) => {
            const jsonData = JSON.parse(json);
            interface JsonDataEntry {
                Method: string;
                Target: string;
                Value?: string;
                [key: string]: unknown;
            }
            if ($p.handleMessageFromJson(jsonData)) {
                return;
            }
            const obj = (jsonData as JsonDataEntry[]).find(
                entry => entry.Method === 'InsertText' && entry.Target === `#${this.ColumnId}`
            );
            const insertValue = obj ? obj.Value : undefined;
            if (insertValue) {
                const start = this.controller.value;
                const caret = this.controller.selectionStart ?? 0;
                const next = caret + (insertValue as string).length;
                this.controller.value = start.slice(0, caret) + insertValue + start.slice(caret);
                this.controller.setSelectionRange(next, next);
                this.onEditorChange();
                if (this.controller.offsetParent !== null) {
                    this.controller.focus();
                }
            }
        });
    }

    private openImageViewer = (event: Event) => {
        const path = event.composedPath();
        if ((path[0] as HTMLElement).tagName === 'IMG' && (path[1] as HTMLElement).tagName === 'FIGURE') {
            const imgNode = path[0] as HTMLImageElement;
            const wrap = this.closest('tr') ?? document;
            if (wrap !== document) event.stopPropagation();
            if (MarkdownFieldElement.imageViewerModal) {
                event.preventDefault();
                const imgNodes: NodeListOf<HTMLImageElement> = wrap.querySelectorAll('markdown-field figure img');
                (MarkdownFieldElement.imageViewerModal as ImageViewerModal).show(imgNode, imgNodes);
            } else {
                const imgSrc = imgNode.src.split('?thumbnail')[0];
                window.open(imgSrc, '_blank', 'noopener,noreferrer');
            }
        }
    };

    private copyCodeBlock = (event: Event) => {
        const path = event.composedPath();
        if ((path[0] as HTMLElement).classList.contains('md-code-copy')) {
            event.stopPropagation();
            const buttonNode = path[0] as HTMLImageElement;
            const wrap = buttonNode.closest('.md-code-block');
            const rawText = buttonNode.querySelector('.md-code-copy-item')?.textContent || '';
            let code: string;
            try {
                code = decodeURIComponent(rawText);
            } catch {
                code = rawText;
            }
            navigator.clipboard.writeText(code);
            wrap?.classList.add('is-copied');
            setTimeout(() => wrap?.classList.remove('is-copied'), 1500);
        }
    };

    private onEditorFocusout = () => {
        this.switchTimeId = setTimeout(() => {
            this.showViewer();
        }, 150);
    };

    private onEditorPaste = (event: ClipboardEvent) => {
        this.getClipboardBinary(event);
    };

    private onEditorBtnClick = () => {
        this.showEditor(true);
    };

    private onViewerBtnClick = () => {
        this.showViewer();
    };

    private onFilesClick = () => {
        clearTimeout(this.switchTimeId);
    };

    private onFilesUpdate = (event: Event) => {
        this.getSelectedFileBinary(event);
    };

    private onPhotoBtnClick = () => {
        clearTimeout(this.switchTimeId);
        $p.openVideo(this.ColumnId);
    };

    private onViewerClick = (event: Event) => {
        this.openImageViewer(event);
        this.copyCodeBlock(event);
    };

    private onViewerDoubleClick = () => {
        this.showEditor(true);
    };

    private onEditorChange = () => {
        $p.set($(this.controller), this.controller.value);
        if (!this.isEditable) this.showViewer();
    };

    private onEditorInput = () => {
        this.setEditorHeight();
    };

    private initHtml() {
        this.innerHTML += /* html*/ `
            <div class="md-viewer md"></div>
            <button type="button" class="md-btn is-editor">
                <span class="md-btn-icon material-symbols-outlined">edit</span>
            </button>
            <button type="button" class="md-btn is-viewer">
                <span class="md-btn-icon material-symbols-outlined">edit_off</span>
            </button>
            <ul class="bottom-tools">
                <li>
                    <label type="button" class="md-btn is-files">
                        <span class="md-btn-icon material-symbols-outlined">imagesmode</span>
                        <input type="file" accept="${MarkdownFieldElement.ALLOWED_IMAGE_TYPES.join(',')}">
                    </label>
                </li>
                <li>
                    <button type="button" class="md-btn is-photo">
                        <span class="md-btn-icon material-symbols-outlined">add_a_photo</span>
                    </button>
                </li>
            </ul>
        `;
    }

    private initStyle() {
        if (MarkdownFieldElement.isStyleAppended) return;
        const style = document.createElement('style');
        style.textContent = styleCode + highlightStyle;
        document.head.appendChild(style);
        MarkdownFieldElement.isStyleAppended = true;
    }

    disconnectedCallback() {
        this.controller.removeEventListener('focusout', this.onEditorFocusout);
        this.controller.removeEventListener('input', this.onEditorInput);
        this.controller.removeEventListener('paste', this.onEditorPaste);
        this.controller.removeEventListener('change', this.onEditorChange);
        this.viewerElem?.removeEventListener('click', this.onViewerClick);
        this.viewerElem?.removeEventListener('dblclick', this.onViewerDoubleClick);
        this.editorBtnElem?.removeEventListener('click', this.onEditorBtnClick);
        this.viewerBtnElem?.removeEventListener('click', this.onViewerBtnClick);
        this.filesBtnElem?.removeEventListener('click', this.onFilesClick);
        this.filesBtnElem?.removeEventListener('change', this.onFilesUpdate);
        this.photoBtnElem?.removeEventListener('click', this.onPhotoBtnClick);
        clearTimeout(this.switchTimeId);
    }
}

customElements.define('markdown-field', MarkdownFieldElement);
