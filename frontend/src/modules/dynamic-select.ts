/**
 * DynamicSelect - Select2-like component with search, keyboard navigation, and quick-add
 * HTMX-inspired declarative approach with TypeScript
 */

export interface SelectOption {
    id: number | string;
    text: string;
    extra?: string;
}

export interface DynamicSelectConfig {
    element: HTMLElement;
    searchUrl: string;
    quickAddUrl?: string;
    placeholder?: string;
    multiple?: boolean;
    allowAdd?: boolean;
    minChars?: number;
    debounceMs?: number;
    onSelect?: (option: SelectOption) => void;
    onRemove?: (option: SelectOption) => void;
}

export class DynamicSelect {
    private config: DynamicSelectConfig;
    private container!: HTMLElement;
    private input!: HTMLInputElement;
    private dropdown!: HTMLElement;
    private selectedContainer!: HTMLElement;
    private hiddenInputs!: HTMLElement;
    private selectedOptions: SelectOption[] = [];
    private searchTimeout: ReturnType<typeof setTimeout> | null = null;
    private isOpen = false;
    private inputName: string;
    private highlightedIndex = -1;
    private currentOptions: SelectOption[] = [];

    constructor(config: DynamicSelectConfig) {
        this.config = {
            placeholder: 'Ara veya seç...',
            multiple: false,
            allowAdd: true,
            minChars: 3,
            debounceMs: 250,
            ...config
        };
        this.inputName = config.element.dataset.name || 'selected';
        this.init();
    }

    private init(): void {
        this.createUI();
        this.bindEvents();
        this.loadInitialValues();
    }

    private createUI(): void {
        const el = this.config.element;
        el.innerHTML = '';
        el.classList.add('dynamic-select', 'relative');

        // Selected tags (for multiple)
        this.selectedContainer = document.createElement('div');
        this.selectedContainer.className = 'ds-tags flex flex-wrap gap-1.5 mb-2 empty:hidden';

        // Input wrapper
        const inputWrapper = document.createElement('div');
        inputWrapper.className = 'relative';

        this.input = document.createElement('input');
        this.input.type = 'text';
        this.input.placeholder = this.config.placeholder!;
        this.input.autocomplete = 'off';
        this.input.className = `w-full px-4 py-3 pr-20 rounded-xl border border-border bg-bg-secondary 
            text-text-primary placeholder-text-muted focus:outline-none focus:ring-2 
            focus:ring-accent focus:border-transparent transition-all`;

        // Action buttons
        const actions = document.createElement('div');
        actions.className = 'absolute right-2 top-1/2 -translate-y-1/2 flex items-center gap-1';
        actions.innerHTML = `
            <button type="button" class="ds-clear p-1.5 text-text-muted hover:text-text-primary rounded-lg hover:bg-bg-tertiary transition-all opacity-0 pointer-events-none" title="Temizle">
                <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 18L18 6M6 6l12 12"/>
                </svg>
            </button>
            ${this.config.allowAdd ? `
                <button type="button" class="ds-add p-1.5 text-accent hover:text-accent-hover rounded-lg hover:bg-accent/10 transition-all" title="Yeni Ekle">
                    <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 4v16m8-8H4"/>
                    </svg>
                </button>
            ` : ''}
            <span class="ds-spinner hidden p-1.5">
                <svg class="w-4 h-4 animate-spin text-text-muted" fill="none" viewBox="0 0 24 24">
                    <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"/>
                    <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z"/>
                </svg>
            </span>
            <span class="ds-chevron p-1.5 text-text-muted transition-transform">
                <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 9l-7 7-7-7"/>
                </svg>
            </span>
        `;

        inputWrapper.appendChild(this.input);
        inputWrapper.appendChild(actions);

        // Dropdown
        this.dropdown = document.createElement('div');
        this.dropdown.className = `ds-dropdown absolute z-50 w-full mt-1 bg-bg-primary border border-border 
            rounded-xl shadow-2xl shadow-black/10 max-h-72 overflow-y-auto opacity-0 invisible 
            scale-95 origin-top transition-all duration-150`;

        // Hidden inputs for form submission
        this.hiddenInputs = document.createElement('div');
        this.hiddenInputs.className = 'hidden';

        el.appendChild(this.selectedContainer);
        el.appendChild(inputWrapper);
        el.appendChild(this.dropdown);
        el.appendChild(this.hiddenInputs);
    }

    private bindEvents(): void {
        // Focus/blur
        this.input.addEventListener('focus', () => this.open());
        this.input.addEventListener('blur', () => {
            // Delay to allow click on dropdown
            setTimeout(() => {
                if (!this.container?.contains(document.activeElement)) {
                    this.close();
                }
            }, 150);
        });

        // Search with debounce
        this.input.addEventListener('input', () => {
            if (this.searchTimeout) clearTimeout(this.searchTimeout);

            const term = this.input.value.trim();
            if (term.length < this.config.minChars!) {
                this.showSpinner(false);
                this.renderEmpty(''); // Clear dropdown
                return;
            }

            this.showSpinner(true);
            this.searchTimeout = setTimeout(() => this.search(), this.config.debounceMs);
        });

        // Keyboard navigation
        this.input.addEventListener('keydown', (e) => this.handleKeyboard(e));

        // Click outside
        document.addEventListener('click', (e) => {
            if (!this.config.element.contains(e.target as Node)) {
                this.close();
            }
        });

        // Clear button
        this.config.element.querySelector('.ds-clear')?.addEventListener('click', (e) => {
            e.stopPropagation();
            this.clear();
            this.input.focus();
        });

        // Add button
        this.config.element.querySelector('.ds-add')?.addEventListener('click', (e) => {
            e.stopPropagation();
            this.openQuickAdd();
        });
    }

    private handleKeyboard(e: KeyboardEvent): void {
        switch (e.key) {
            case 'Escape':
                this.close();
                break;
            case 'ArrowDown':
                e.preventDefault();
                this.navigate(1);
                break;
            case 'ArrowUp':
                e.preventDefault();
                this.navigate(-1);
                break;
            case 'Enter':
                e.preventDefault();
                if (this.highlightedIndex >= 0 && this.currentOptions[this.highlightedIndex]) {
                    this.select(this.currentOptions[this.highlightedIndex]);
                }
                break;
            case 'Backspace':
                if (!this.input.value && this.config.multiple && this.selectedOptions.length > 0) {
                    this.remove(this.selectedOptions[this.selectedOptions.length - 1]);
                }
                break;
        }
    }

    private navigate(direction: number): void {
        const opts = this.dropdown.querySelectorAll('.ds-option');
        if (opts.length === 0) return;

        this.highlightedIndex = Math.max(0, Math.min(opts.length - 1, this.highlightedIndex + direction));

        opts.forEach((o, i) => {
            const isHighlighted = i === this.highlightedIndex;
            o.classList.toggle('bg-accent/10', isHighlighted);
            o.classList.toggle('text-accent', isHighlighted);
        });

        opts[this.highlightedIndex]?.scrollIntoView({ block: 'nearest' });
    }

    private loadInitialValues(): void {
        const dataStr = this.config.element.dataset.initial;
        if (!dataStr) return;

        try {
            const data = JSON.parse(dataStr);
            const items = Array.isArray(data) ? data : [data];
            items.forEach(opt => this.addToSelection(opt, false));
        } catch (e) {
            console.warn('DynamicSelect: Invalid initial data', e);
        }
    }

    private async search(): Promise<void> {
        const term = this.input.value.trim();

        try {
            const url = new URL(this.config.searchUrl, window.location.origin);
            url.searchParams.set('term', term);

            const res = await fetch(url.toString());
            const json = await res.json();

            if (json.success && Array.isArray(json.data)) {
                this.currentOptions = this.filterSelected(json.data);
                this.renderOptions();
            } else {
                this.currentOptions = [];
                this.renderEmpty(term);
            }
        } catch (err) {
            console.error('DynamicSelect: Search failed', err);
            this.renderError();
        } finally {
            this.showSpinner(false);
        }
    }

    private filterSelected(options: SelectOption[]): SelectOption[] {
        const ids = new Set(this.selectedOptions.map(o => String(o.id)));
        return options.filter(o => !ids.has(String(o.id)));
    }

    private renderOptions(): void {
        if (this.currentOptions.length === 0) {
            this.renderEmpty(this.input.value);
            return;
        }

        this.highlightedIndex = 0;
        this.dropdown.innerHTML = this.currentOptions.map((opt, i) => `
            <div class="ds-option flex items-center gap-3 px-4 py-2.5 cursor-pointer transition-colors
                hover:bg-accent/10 ${i === 0 ? 'bg-accent/5' : ''}"
                data-index="${i}">
                <span class="flex-1 truncate">${this.escapeHtml(opt.text)}</span>
                ${opt.extra ? `<span class="text-xs text-text-muted">${this.escapeHtml(opt.extra)}</span>` : ''}
            </div>
        `).join('');

        this.dropdown.querySelectorAll('.ds-option').forEach(el => {
            el.addEventListener('click', () => {
                const idx = parseInt(el.getAttribute('data-index')!);
                this.select(this.currentOptions[idx]);
            });
            el.addEventListener('mouseenter', () => {
                this.dropdown.querySelectorAll('.ds-option').forEach(o => {
                    o.classList.remove('bg-accent/10', 'text-accent');
                });
                el.classList.add('bg-accent/10');
                this.highlightedIndex = parseInt(el.getAttribute('data-index')!);
            });
        });

        this.open();
    }

    private renderEmpty(term: string): void {
        const canAdd = this.config.allowAdd && term.length > 0;
        this.dropdown.innerHTML = `
            <div class="px-4 py-8 text-center">
                <div class="text-text-muted mb-2">
                    ${term
                ? `<span class="font-medium">"${this.escapeHtml(term)}"</span> bulunamadı`
                : 'Aramak için yazın...'}
                </div>
                ${canAdd ? `
                    <button type="button" class="ds-quick-add-inline mt-2 px-4 py-2 bg-accent text-white 
                        text-sm font-medium rounded-lg hover:bg-accent-hover transition-colors">
                        + Yeni Ekle
                    </button>
                ` : ''}
            </div>
        `;

        this.dropdown.querySelector('.ds-quick-add-inline')?.addEventListener('click', () => {
            this.openQuickAdd();
        });
    }

    private renderError(): void {
        this.dropdown.innerHTML = `
            <div class="px-4 py-8 text-center text-red-500">
                Arama sırasında bir hata oluştu
            </div>
        `;
    }

    private select(option: SelectOption): void {
        this.addToSelection(option, true);

        if (!this.config.multiple) {
            this.input.value = option.text;
            this.close();
        } else {
            this.input.value = '';
            this.search(); // Refresh options
        }
    }

    private addToSelection(option: SelectOption, triggerCallback: boolean): void {
        if (this.selectedOptions.find(o => String(o.id) === String(option.id))) return;

        if (!this.config.multiple) {
            this.selectedOptions = [];
        }

        this.selectedOptions.push(option);
        this.updateUI();

        if (triggerCallback && this.config.onSelect) {
            this.config.onSelect(option);
        }
    }

    private remove(option: SelectOption): void {
        this.selectedOptions = this.selectedOptions.filter(o => String(o.id) !== String(option.id));
        this.updateUI();

        if (this.config.onRemove) {
            this.config.onRemove(option);
        }

        if (!this.config.multiple && this.selectedOptions.length === 0) {
            this.input.value = '';
        }
    }

    private updateUI(): void {
        // Tags
        if (this.config.multiple) {
            this.selectedContainer.innerHTML = this.selectedOptions.map(opt => `
                <span class="ds-tag inline-flex items-center gap-1.5 px-2.5 py-1 bg-accent/10 
                    text-accent text-sm font-medium rounded-lg" data-id="${opt.id}">
                    ${this.escapeHtml(opt.text)}
                    <button type="button" class="ds-tag-remove hover:text-accent-hover">
                        <svg class="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 18L18 6M6 6l12 12"/>
                        </svg>
                    </button>
                </span>
            `).join('');

            this.selectedContainer.querySelectorAll('.ds-tag-remove').forEach(btn => {
                btn.addEventListener('click', (e) => {
                    e.stopPropagation();
                    const id = (btn.closest('.ds-tag') as HTMLElement).dataset.id;
                    const opt = this.selectedOptions.find(o => String(o.id) === id);
                    if (opt) this.remove(opt);
                });
            });
        }

        // Hidden inputs
        this.hiddenInputs.innerHTML = this.selectedOptions.map(opt =>
            `<input type="hidden" name="${this.inputName}" value="${opt.id}" />`
        ).join('');

        // Clear button visibility
        const clearBtn = this.config.element.querySelector('.ds-clear') as HTMLElement;
        if (clearBtn) {
            const show = this.selectedOptions.length > 0 || this.input.value.length > 0;
            clearBtn.classList.toggle('opacity-0', !show);
            clearBtn.classList.toggle('pointer-events-none', !show);
        }
    }

    private clear(): void {
        this.selectedOptions = [];
        this.input.value = '';
        this.updateUI();
    }

    private open(): void {
        if (this.isOpen) return;
        this.isOpen = true;

        this.dropdown.classList.remove('opacity-0', 'invisible', 'scale-95');
        this.dropdown.classList.add('opacity-100', 'visible', 'scale-100');

        const chevron = this.config.element.querySelector('.ds-chevron');
        chevron?.classList.add('rotate-180');

        if (this.dropdown.innerHTML === '' || !this.dropdown.querySelector('.ds-option')) {
            this.search();
        }
    }

    private close(): void {
        if (!this.isOpen) return;
        this.isOpen = false;

        this.dropdown.classList.add('opacity-0', 'invisible', 'scale-95');
        this.dropdown.classList.remove('opacity-100', 'visible', 'scale-100');

        const chevron = this.config.element.querySelector('.ds-chevron');
        chevron?.classList.remove('rotate-180');
    }

    private showSpinner(show: boolean): void {
        this.config.element.querySelector('.ds-spinner')?.classList.toggle('hidden', !show);
    }

    private openQuickAdd(): void {
        if (!this.config.quickAddUrl) return;

        const modal = this.getOrCreateModal();
        const type = this.detectType();
        const initialValue = this.input.value.trim();

        modal.querySelector('.qa-title')!.textContent = this.getModalTitle(type);
        modal.querySelector('.qa-content')!.innerHTML = this.getModalForm(type, initialValue);

        // Bind events
        modal.querySelector('.qa-save')?.addEventListener('click', () => this.saveQuickAdd(type, modal));
        modal.querySelector('.qa-cancel')?.addEventListener('click', () => this.closeModal(modal));
        modal.querySelector('.qa-overlay')?.addEventListener('click', () => this.closeModal(modal));

        modal.classList.remove('hidden');
        setTimeout(() => {
            (modal.querySelector('input') as HTMLInputElement)?.focus();
        }, 100);
    }

    private getOrCreateModal(): HTMLElement {
        let modal = document.getElementById('ds-quick-add-modal');
        if (!modal) {
            modal = document.createElement('div');
            modal.id = 'ds-quick-add-modal';
            modal.className = 'fixed inset-0 z-[100] hidden';
            modal.innerHTML = `
                <div class="qa-overlay absolute inset-0 bg-black/50 backdrop-blur-sm"></div>
                <div class="absolute top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 
                    bg-bg-primary rounded-2xl shadow-2xl w-full max-w-md p-6 border border-border">
                    <h3 class="qa-title text-lg font-semibold text-text-primary mb-4"></h3>
                    <div class="qa-content"></div>
                </div>
            `;
            document.body.appendChild(modal);
        }
        return modal;
    }

    private detectType(): string {
        const url = this.config.quickAddUrl || '';
        if (url.includes('Author')) return 'author';
        if (url.includes('Category')) return 'category';
        if (url.includes('Publisher')) return 'publisher';
        if (url.includes('Language')) return 'language';
        return 'generic';
    }

    private getModalTitle(type: string): string {
        const titles: Record<string, string> = {
            author: 'Yeni Yazar Ekle',
            category: 'Yeni Kategori Ekle',
            publisher: 'Yeni Yayınevi Ekle',
            language: 'Yeni Dil Ekle',
            generic: 'Yeni Ekle'
        };
        return titles[type] || titles.generic;
    }

    private getModalForm(type: string, initialValue: string): string {
        const escaped = this.escapeHtml(initialValue);
        const inputClass = 'w-full px-4 py-2.5 rounded-xl border border-border bg-bg-secondary text-text-primary focus:ring-2 focus:ring-accent focus:border-transparent';
        const btnClass = 'flex-1 px-4 py-2.5 rounded-xl font-medium transition-colors';

        const forms: Record<string, string> = {
            author: `
                <div class="grid grid-cols-2 gap-3 mb-4">
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Ad *</label>
                        <input type="text" class="qa-field ${inputClass}" data-field="firstName" value="${escaped}" />
                    </div>
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Soyad</label>
                        <input type="text" class="qa-field ${inputClass}" data-field="lastName" />
                    </div>
                </div>
            `,
            category: `
                <div class="space-y-4 mb-4">
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Kategori Adı *</label>
                        <input type="text" class="qa-field ${inputClass}" data-field="name" value="${escaped}" />
                    </div>
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Kod (DDC/UDC)</label>
                        <input type="text" class="qa-field ${inputClass}" data-field="code" placeholder="Örn: 800" />
                    </div>
                </div>
            `,
            publisher: `
                <div class="mb-4">
                    <label class="block text-sm font-medium text-text-primary mb-1.5">Yayınevi Adı *</label>
                    <input type="text" class="qa-field ${inputClass}" data-field="name" value="${escaped}" />
                </div>
            `,
            language: `
                <div class="space-y-4 mb-4">
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Dil Adı *</label>
                        <input type="text" class="qa-field ${inputClass}" data-field="name" value="${escaped}" />
                    </div>
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Dil Kodu * (ISO)</label>
                        <input type="text" class="qa-field ${inputClass}" data-field="code" placeholder="tr, en, de..." maxlength="10" />
                    </div>
                </div>
            `,
            generic: `
                <div class="mb-4">
                    <label class="block text-sm font-medium text-text-primary mb-1.5">Ad *</label>
                    <input type="text" class="qa-field ${inputClass}" data-field="name" value="${escaped}" />
                </div>
            `
        };

        return `
            <div class="qa-error text-red-500 text-sm mb-3 hidden"></div>
            ${forms[type] || forms.generic}
            <div class="flex gap-3">
                <button type="button" class="qa-cancel ${btnClass} bg-bg-secondary text-text-secondary hover:bg-bg-tertiary">İptal</button>
                <button type="button" class="qa-save ${btnClass} bg-accent text-white hover:bg-accent-hover">Kaydet</button>
            </div>
        `;
    }

    private async saveQuickAdd(type: string, modal: HTMLElement): Promise<void> {
        const data: Record<string, string> = {};
        const fields = modal.querySelectorAll('.qa-field') as NodeListOf<HTMLInputElement>;
        fields.forEach(f => {
            data[f.dataset.field!] = f.value.trim();
        });

        // Validation
        const errorEl = modal.querySelector('.qa-error') as HTMLElement;

        if (type === 'author' && !data.firstName) {
            errorEl.textContent = 'Ad zorunludur';
            errorEl.classList.remove('hidden');
            return;
        }
        if (type === 'language' && (!data.name || !data.code)) {
            errorEl.textContent = 'Dil adı ve kodu zorunludur';
            errorEl.classList.remove('hidden');
            return;
        }
        if ((type === 'category' || type === 'publisher') && !data.name) {
            errorEl.textContent = 'Ad zorunludur';
            errorEl.classList.remove('hidden');
            return;
        }

        try {
            const res = await fetch(this.config.quickAddUrl!, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(data)
            });

            const json = await res.json();

            if (json.success && json.data) {
                this.select({ id: json.data.id, text: json.data.text });
                this.closeModal(modal);
            } else {
                errorEl.textContent = json.message || 'Kayıt başarısız';
                errorEl.classList.remove('hidden');
            }
        } catch (err) {
            errorEl.textContent = 'Bir hata oluştu';
            errorEl.classList.remove('hidden');
        }
    }

    private closeModal(modal: HTMLElement): void {
        modal.classList.add('hidden');
    }

    private escapeHtml(text: string): string {
        const p = document.createElement('p');
        p.textContent = text || '';
        return p.innerHTML;
    }

    // Public API
    public getSelectedValues(): SelectOption[] {
        return [...this.selectedOptions];
    }

    public setValue(option: SelectOption): void {
        if (!this.config.multiple) this.clear();
        this.addToSelection(option, true);
        if (!this.config.multiple) {
            this.input.value = option.text;
        }
    }

    public setValues(options: SelectOption[]): void {
        this.clear();
        options.forEach(opt => this.addToSelection(opt, false));
    }
}

/**
 * Auto-initialize from data attributes
 * Usage: <div data-dynamic-select data-search-url="/api/search" data-name="fieldName"></div>
 */
export function initDynamicSelects(): void {
    document.querySelectorAll<HTMLElement>('[data-dynamic-select]').forEach(el => {
        new DynamicSelect({
            element: el,
            searchUrl: el.dataset.searchUrl || '',
            quickAddUrl: el.dataset.quickAddUrl,
            placeholder: el.dataset.placeholder,
            multiple: el.hasAttribute('data-multiple'),
            allowAdd: el.hasAttribute('data-allow-add'),
            minChars: parseInt(el.dataset.minChars || '3')
        });
    });
}
