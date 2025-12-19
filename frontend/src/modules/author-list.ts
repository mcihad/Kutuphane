/**
 * AuthorListManager - Book author list with roles (multiple authors with drag-drop ordering)
 */

export interface AuthorItem {
    id: number;
    name: string;
    role: string;
    order: number;
}

export interface AuthorListConfig {
    containerId: string;
    addButtonId: string;
    inputName?: string;
    searchUrl?: string;
    quickAddUrl?: string;
    roles?: string[];
}

const defaultRoles = ['Yazar', 'Editör', 'Derleyen', 'Önsöz Yazarı', 'Çevirmen'];

export class AuthorListManager {
    private config: AuthorListConfig;
    private container: HTMLElement;
    private addButton: HTMLElement;
    private authors: AuthorItem[] = [];
    private inputName: string;
    private roles: string[];

    constructor(config: AuthorListConfig) {
        this.config = {
            searchUrl: '/Author/GetSelectList',
            quickAddUrl: '/Author/QuickCreate',
            inputName: 'Authors',
            roles: defaultRoles,
            ...config
        };

        this.container = document.getElementById(config.containerId)!;
        this.addButton = document.getElementById(config.addButtonId)!;
        this.inputName = this.config.inputName!;
        this.roles = this.config.roles!;

        this.init();
    }

    private init(): void {
        this.addButton?.addEventListener('click', () => this.openSearchModal());
        this.loadInitialData();
    }

    private loadInitialData(): void {
        const data = this.container?.dataset.initial;
        if (data) {
            try {
                this.authors = JSON.parse(data);
            } catch (e) {
                console.warn('AuthorListManager: Invalid initial data');
            }
        }
        this.render();
    }

    private openSearchModal(): void {
        const modal = this.getOrCreateModal();
        this.resetModalContent(modal);
        modal.classList.remove('hidden');

        setTimeout(() => {
            (modal.querySelector('#alm-search-input') as HTMLInputElement)?.focus();
        }, 100);
    }

    private getOrCreateModal(): HTMLElement {
        let modal = document.getElementById('alm-modal');
        if (!modal) {
            modal = document.createElement('div');
            modal.id = 'alm-modal';
            modal.className = 'fixed inset-0 z-[100] hidden';
            modal.innerHTML = `
                <div class="alm-overlay absolute inset-0 bg-black/50 backdrop-blur-sm"></div>
                <div class="absolute top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 
                    bg-bg-primary rounded-2xl shadow-2xl w-full max-w-lg max-h-[80vh] 
                    overflow-hidden flex flex-col border border-border">
                    <div class="alm-header p-4 border-b border-border">
                        <h3 class="text-lg font-semibold text-text-primary">Yazar Seç veya Ekle</h3>
                    </div>
                    <div class="alm-search p-4 border-b border-border">
                        <div class="relative">
                            <svg class="absolute left-3 top-1/2 -translate-y-1/2 w-5 h-5 text-text-muted" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z"/>
                            </svg>
                            <input type="text" id="alm-search-input" placeholder="Yazar ara..."
                                class="w-full pl-10 pr-4 py-2.5 rounded-xl border border-border bg-bg-secondary 
                                    text-text-primary placeholder-text-muted focus:ring-2 focus:ring-accent focus:border-transparent" />
                        </div>
                    </div>
                    <div id="alm-results" class="alm-results flex-1 overflow-y-auto p-2 min-h-[200px]">
                        <div class="text-center text-text-muted py-8">Aramak için yazın...</div>
                    </div>
                    <div class="alm-footer p-4 border-t border-border">
                        <button type="button" id="alm-new-btn" class="w-full px-4 py-2.5 bg-accent text-white 
                            rounded-xl font-medium hover:bg-accent-hover transition-colors flex items-center justify-center gap-2">
                            <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 4v16m8-8H4"/>
                            </svg>
                            Yeni Yazar Oluştur
                        </button>
                    </div>
                </div>
            `;
            document.body.appendChild(modal);
        }
        return modal;
    }

    private resetModalContent(modal: HTMLElement): void {
        // Reset search
        const searchInput = modal.querySelector('#alm-search-input') as HTMLInputElement;
        if (searchInput) searchInput.value = '';

        const results = modal.querySelector('#alm-results')!;
        results.innerHTML = '<div class="text-center text-text-muted py-8">Aramak için yazın...</div>';

        // Bind events
        modal.querySelector('.alm-overlay')?.addEventListener('click', () => this.closeModal());

        let searchTimeout: ReturnType<typeof setTimeout>;
        searchInput?.addEventListener('input', () => {
            clearTimeout(searchTimeout);
            searchTimeout = setTimeout(() => this.searchAuthors(searchInput.value), 300);
        });

        modal.querySelector('#alm-new-btn')?.addEventListener('click', () => {
            this.showNewAuthorForm(modal, searchInput?.value || '');
        });
    }

    private async searchAuthors(term: string): Promise<void> {
        const results = document.getElementById('alm-results')!;

        if (term.length < 3) {
            results.innerHTML = '<div class="text-center text-text-muted py-8">Aramak için yazın... (en az 3 karakter)</div>';
            return;
        }

        results.innerHTML = `
            <div class="text-center text-text-muted py-8">
                <svg class="w-6 h-6 animate-spin mx-auto mb-2" fill="none" viewBox="0 0 24 24">
                    <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"/>
                    <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z"/>
                </svg>
                Aranıyor...
            </div>
        `;

        try {
            const res = await fetch(`${this.config.searchUrl}?term=${encodeURIComponent(term)}`);
            const json = await res.json();

            if (json.success && json.data?.length > 0) {
                const existingIds = new Set(this.authors.map(a => a.id));
                const filtered = json.data.filter((a: any) => !existingIds.has(a.id));

                if (filtered.length === 0) {
                    results.innerHTML = '<div class="text-center text-text-muted py-8">Tüm sonuçlar zaten ekli</div>';
                    return;
                }

                results.innerHTML = filtered.map((author: any) => `
                    <div class="alm-author-result flex items-center gap-3 p-3 rounded-xl hover:bg-bg-secondary 
                        cursor-pointer transition-colors" data-id="${author.id}" data-text="${this.escapeHtml(author.text)}">
                        <div class="w-8 h-8 rounded-full bg-accent/20 text-accent
                            flex items-center justify-center font-semibold text-sm">
                            ${author.text.charAt(0).toUpperCase()}
                        </div>
                        <div class="flex-1 min-w-0">
                            <div class="font-medium text-text-primary truncate">${this.escapeHtml(author.text)}</div>
                        </div>
                        <svg class="w-5 h-5 text-accent flex-shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 4v16m8-8H4"/>
                        </svg>
                    </div>
                `).join('');

                results.querySelectorAll('.alm-author-result').forEach(el => {
                    el.addEventListener('click', () => {
                        const id = parseInt(el.getAttribute('data-id')!);
                        const name = el.getAttribute('data-text')!;
                        this.addAuthor(id, name);
                        this.closeModal();
                    });
                });
            } else {
                results.innerHTML = `
                    <div class="text-center text-text-muted py-8">
                        <span class="font-medium">"${this.escapeHtml(term)}"</span> bulunamadı
                    </div>
                `;
            }
        } catch (err) {
            results.innerHTML = '<div class="text-center text-red-500 py-8">Arama hatası</div>';
        }
    }

    private showNewAuthorForm(modal: HTMLElement, initialValue: string): void {
        const content = modal.querySelector('.absolute:last-child') as HTMLElement;
        content.innerHTML = `
            <div class="p-4 border-b border-border">
                <h3 class="text-lg font-semibold text-text-primary">Yeni Yazar Ekle</h3>
            </div>
            <div class="p-4 space-y-4">
                <div id="alm-new-error" class="text-red-500 text-sm hidden"></div>
                <div class="grid grid-cols-2 gap-3">
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Ad *</label>
                        <input type="text" id="alm-new-firstname" value="${this.escapeHtml(initialValue)}"
                            class="w-full px-4 py-2.5 rounded-xl border border-border bg-bg-secondary 
                                text-text-primary focus:ring-2 focus:ring-accent focus:border-transparent" />
                    </div>
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Soyad</label>
                        <input type="text" id="alm-new-lastname"
                            class="w-full px-4 py-2.5 rounded-xl border border-border bg-bg-secondary 
                                text-text-primary focus:ring-2 focus:ring-accent focus:border-transparent" />
                    </div>
                </div>
                <div class="flex gap-3 pt-2">
                    <button type="button" id="alm-new-cancel" class="flex-1 px-4 py-2.5 rounded-xl font-medium 
                        bg-bg-secondary text-text-secondary hover:bg-bg-tertiary transition-colors">
                        İptal
                    </button>
                    <button type="button" id="alm-new-save" class="flex-1 px-4 py-2.5 rounded-xl font-medium 
                        bg-accent text-white hover:bg-accent-hover transition-colors">
                        Kaydet
                    </button>
                </div>
            </div>
        `;

        modal.querySelector('#alm-new-cancel')?.addEventListener('click', () => {
            this.closeModal();
        });

        modal.querySelector('#alm-new-save')?.addEventListener('click', async () => {
            const firstName = (document.getElementById('alm-new-firstname') as HTMLInputElement).value.trim();
            const lastName = (document.getElementById('alm-new-lastname') as HTMLInputElement).value.trim();
            const errorEl = document.getElementById('alm-new-error')!;

            if (!firstName) {
                errorEl.textContent = 'Ad zorunludur';
                errorEl.classList.remove('hidden');
                return;
            }

            try {
                const res = await fetch(this.config.quickAddUrl!, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ firstName, lastName })
                });
                const json = await res.json();

                if (json.success && json.data) {
                    this.addAuthor(json.data.id, json.data.text);
                    this.closeModal();
                } else {
                    errorEl.textContent = json.message || 'Kayıt başarısız';
                    errorEl.classList.remove('hidden');
                }
            } catch (err) {
                errorEl.textContent = 'Bir hata oluştu';
                errorEl.classList.remove('hidden');
            }
        });

        setTimeout(() => {
            (document.getElementById('alm-new-firstname') as HTMLInputElement)?.focus();
        }, 100);
    }

    private addAuthor(id: number, name: string, role: string = 'Yazar'): void {
        if (this.authors.find(a => a.id === id)) return;

        this.authors.push({
            id,
            name,
            role,
            order: this.authors.length
        });
        this.render();
    }

    private removeAuthor(index: number): void {
        this.authors.splice(index, 1);
        this.authors.forEach((a, i) => a.order = i);
        this.render();
    }

    private updateRole(index: number, role: string): void {
        this.authors[index].role = role;
    }

    private render(): void {
        if (!this.container) return;

        if (this.authors.length === 0) {
            this.container.innerHTML = `
                <div class="text-center py-8 text-text-muted">
                    <svg class="w-12 h-12 mx-auto mb-3 opacity-50" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" 
                            d="M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0M15 7a3 3 0 11-6 0 3 3 0 016 0zm6 3a2 2 0 11-4 0 2 2 0 014 0zM7 10a2 2 0 11-4 0 2 2 0 014 0z"/>
                    </svg>
                    <p class="font-medium">Henüz yazar eklenmedi</p>
                    <p class="text-sm mt-1">Yukarıdaki butona tıklayarak yazar ekleyebilirsiniz</p>
                </div>
            `;
            return;
        }

        this.container.innerHTML = this.authors.map((author, index) => `
            <div class="alm-item flex items-center gap-3 p-3 bg-bg-secondary rounded-xl mb-2 group" data-index="${index}">
                <span class="cursor-move text-text-muted opacity-50 group-hover:opacity-100 transition-opacity">
                    <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 8h16M4 16h16"/>
                    </svg>
                </span>
                <div class="w-8 h-8 rounded-full bg-accent/20 text-accent
                    flex items-center justify-center font-semibold text-sm flex-shrink-0">
                    ${(author.name || 'A').charAt(0).toUpperCase()}
                </div>
                <div class="flex-1 min-w-0">
                    <span class="font-medium text-text-primary">${this.escapeHtml(author.name || 'İsimsiz Yazar')}</span>
                    <input type="hidden" name="${this.inputName}[${index}].AuthorId" value="${author.id}" />
                    <input type="hidden" name="${this.inputName}[${index}].Order" value="${index}" />
                </div>
                <select name="${this.inputName}[${index}].Role" 
                    class="px-3 py-1.5 rounded-lg border border-border bg-bg-primary text-text-primary 
                        text-sm focus:ring-2 focus:ring-accent focus:border-transparent">
                    ${this.roles.map(r => `<option value="${r}" ${author.role === r ? 'selected' : ''}>${r}</option>`).join('')}
                </select>
                <button type="button" class="alm-remove p-2 text-red-500/70 hover:text-red-500 
                    hover:bg-red-500/10 rounded-lg transition-colors" data-index="${index}">
                    <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" 
                            d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16"/>
                    </svg>
                </button>
            </div>
        `).join('');

        // Bind remove buttons
        this.container.querySelectorAll('.alm-remove').forEach(btn => {
            btn.addEventListener('click', () => {
                const index = parseInt(btn.getAttribute('data-index')!);
                this.removeAuthor(index);
            });
        });

        // Bind role selects
        this.container.querySelectorAll('select').forEach((sel, index) => {
            sel.addEventListener('change', () => this.updateRole(index, sel.value));
        });
    }

    private closeModal(): void {
        document.getElementById('alm-modal')?.classList.add('hidden');
    }

    private escapeHtml(text: string): string {
        const p = document.createElement('p');
        p.textContent = text || '';
        return p.innerHTML;
    }

    // Public API
    public getAuthors(): AuthorItem[] {
        return [...this.authors];
    }

    public setAuthors(authors: AuthorItem[]): void {
        this.authors = authors;
        this.render();
    }
}

/**
 * Auto-initialize from data attributes
 */
export function initAuthorLists(): void {
    document.querySelectorAll<HTMLElement>('[data-author-list]').forEach(el => {
        const addBtnId = el.dataset.addButton;
        if (addBtnId) {
            new AuthorListManager({
                containerId: el.id,
                addButtonId: addBtnId
            });
        }
    });
}
