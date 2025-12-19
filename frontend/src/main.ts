/**
 * Main Entry Point - Kütüphane Otomasyonu Frontend
 */

import './style.css';
import { ThemeManager } from './modules/theme';
import { Sidebar } from './modules/sidebar';
import { DynamicSelect, initDynamicSelects } from './modules/dynamic-select';
import { AuthorListManager, initAuthorLists } from './modules/author-list';
import { BookForm, initBookForm } from './modules/book-form';

// Initialize modules when DOM is ready
document.addEventListener('DOMContentLoaded', () => {
    // Initialize theme manager (dark/light mode)
    ThemeManager.init();

    // Initialize sidebar (mobile toggle, menu, search)
    Sidebar.init();

    // Initialize dynamic select components
    initDynamicSelects();

    // Initialize author list managers
    initAuthorLists();

    // Initialize book form if present
    initBookForm();

    console.log('Kütüphane Otomasyonu initialized');
});

// Export for potential use in other scripts
export { ThemeManager, Sidebar, DynamicSelect, AuthorListManager, BookForm };
