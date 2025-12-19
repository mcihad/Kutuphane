/**
 * BookForm - Book creation/edit form controller
 * Orchestrates dynamic selects and author list
 */

import { initDynamicSelects } from './dynamic-select';
import { initAuthorLists } from './author-list';

export interface BookFormConfig {
    formId?: string;
}

export class BookForm {
    private form: HTMLFormElement | null = null;

    constructor(config: BookFormConfig = {}) {
        this.form = document.getElementById(config.formId || 'bookForm') as HTMLFormElement;
        if (this.form) {
            this.init();
        }
    }

    private init(): void {
        // Initialize all dynamic selects in the form
        initDynamicSelects();

        // Initialize author list manager
        initAuthorLists();

        // Initialize the category multi-select with primary selection
        this.initCategorySelect();

        // Initialize tab navigation
        this.initTabs();

        // Form validation
        this.form?.addEventListener('submit', (e) => this.handleSubmit(e));
    }

    private initCategorySelect(): void {
        const container = document.getElementById('categoriesContainer');
        if (!container) return;

        // Category checkbox handling with primary selection
        container.querySelectorAll('.category-checkbox').forEach(checkbox => {
            checkbox.addEventListener('change', () => {
                const item = checkbox.closest('.category-item') as HTMLElement;
                const starBtn = item?.querySelector('.primary-star') as HTMLElement;
                const checked = (checkbox as HTMLInputElement).checked;

                if (starBtn) {
                    starBtn.classList.toggle('hidden', !checked);
                }
                item?.classList.toggle('border-accent', checked);
                item?.classList.toggle('bg-accent/5', checked);

                // If unchecked and was primary, unset primary
                if (!checked) {
                    const radio = item?.querySelector('.primary-radio') as HTMLInputElement;
                    if (radio?.checked) {
                        radio.checked = false;
                    }
                }
            });
        });
    }

    private initTabs(): void {
        const tabs = document.querySelectorAll('.book-tab-btn');
        const contents = document.querySelectorAll('.book-tab-content');

        tabs.forEach(tab => {
            tab.addEventListener('click', () => {
                const target = tab.getAttribute('data-tab');

                // Update tab buttons
                tabs.forEach(t => {
                    t.classList.toggle('active', t === tab);
                    t.classList.toggle('border-accent', t === tab);
                    t.classList.toggle('text-accent', t === tab);
                    t.classList.toggle('border-transparent', t !== tab);
                    t.classList.toggle('text-text-muted', t !== tab);
                });

                // Update content
                contents.forEach(c => {
                    c.classList.toggle('hidden', c.id !== `tab-${target}`);
                });
            });
        });

        // Activate first tab
        const firstTab = tabs[0] as HTMLElement;
        firstTab?.click();
    }

    private handleSubmit(e: Event): void {
        const requiredFields = this.form?.querySelectorAll('[required]');
        let valid = true;

        requiredFields?.forEach(field => {
            const input = field as HTMLInputElement;
            if (!input.value.trim()) {
                valid = false;
                input.classList.add('ring-2', 'ring-red-500');

                // Show error
                let error = input.parentElement?.querySelector('.field-error');
                if (!error) {
                    error = document.createElement('p');
                    error.className = 'field-error text-red-500 text-sm mt-1';
                    input.parentElement?.appendChild(error);
                }
                error.textContent = 'Bu alan zorunludur';
            } else {
                input.classList.remove('ring-2', 'ring-red-500');
                input.parentElement?.querySelector('.field-error')?.remove();
            }
        });

        if (!valid) {
            e.preventDefault();
            // Scroll to first error
            const firstError = this.form?.querySelector('.ring-red-500');
            firstError?.scrollIntoView({ behavior: 'smooth', block: 'center' });
        }
    }
}

/**
 * Auto-initialize book form if present
 */
export function initBookForm(): void {
    const form = document.getElementById('bookForm');
    if (form) {
        new BookForm();
    }
}

// Export modules for global access
export { DynamicSelect, initDynamicSelects } from './dynamic-select';
export { AuthorListManager, initAuthorLists } from './author-list';
