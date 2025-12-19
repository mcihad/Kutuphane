/**
 * Sidebar Manager - Handles sidebar interactions
 * Mobile toggle, tree menu expand/collapse, and search
 */

export class Sidebar {
    private static isOpen: boolean = false;
    private static sidebarElement: HTMLElement | null = null;
    private static overlayElement: HTMLElement | null = null;

    /**
     * Initialize sidebar functionality
     */
    static init(): void {
        this.sidebarElement = document.getElementById('sidebar');
        this.overlayElement = document.getElementById('sidebar-overlay');

        this.setupMobileToggle();
        this.setupMenuItems();
        this.setupSearch();
        this.setupOverlay();
        this.checkScreenSize();

        // Listen for window resize
        window.addEventListener('resize', () => this.checkScreenSize());
    }

    /**
     * Toggle sidebar visibility (mobile)
     */
    static toggle(): void {
        this.isOpen = !this.isOpen;
        this.updateSidebarState();
    }

    /**
     * Open sidebar
     */
    static open(): void {
        this.isOpen = true;
        this.updateSidebarState();
    }

    /**
     * Close sidebar
     */
    static close(): void {
        this.isOpen = false;
        this.updateSidebarState();
    }

    /**
     * Update sidebar DOM state
     */
    private static updateSidebarState(): void {
        if (!this.sidebarElement || !this.overlayElement) return;

        if (this.isOpen) {
            this.sidebarElement.classList.remove('-translate-x-full');
            this.sidebarElement.classList.add('translate-x-0');
            this.overlayElement.classList.remove('hidden', 'opacity-0');
            this.overlayElement.classList.add('opacity-100');
            document.body.classList.add('overflow-hidden', 'md:overflow-auto');
        } else {
            this.sidebarElement.classList.add('-translate-x-full');
            this.sidebarElement.classList.remove('translate-x-0');
            this.overlayElement.classList.add('opacity-0');
            setTimeout(() => {
                this.overlayElement?.classList.add('hidden');
            }, 200);
            document.body.classList.remove('overflow-hidden');
        }
    }

    /**
     * Setup mobile toggle button
     */
    private static setupMobileToggle(): void {
        const toggleButtons = document.querySelectorAll('[data-sidebar-toggle]');

        toggleButtons.forEach(button => {
            button.addEventListener('click', (e) => {
                e.stopPropagation();
                this.toggle();
            });
        });
    }

    /**
     * Setup overlay click to close
     */
    private static setupOverlay(): void {
        this.overlayElement?.addEventListener('click', () => {
            this.close();
        });
    }

    /**
     * Setup expandable menu items
     */
    private static setupMenuItems(): void {
        const menuItems = document.querySelectorAll('[data-menu-toggle]');

        menuItems.forEach(item => {
            item.addEventListener('click', (e) => {
                e.preventDefault();
                const targetId = item.getAttribute('data-menu-toggle');
                if (targetId) {
                    this.toggleMenuItem(targetId);
                }
            });
        });
    }

    /**
     * Toggle menu item expand/collapse
     */
    static toggleMenuItem(targetId: string): void {
        const submenu = document.getElementById(targetId);
        const toggle = document.querySelector(`[data-menu-toggle="${targetId}"]`);
        const arrow = toggle?.querySelector('[data-menu-arrow]');

        if (!submenu) return;

        const isExpanded = !submenu.classList.contains('hidden');

        if (isExpanded) {
            submenu.classList.add('hidden');
            arrow?.classList.remove('rotate-90');
        } else {
            submenu.classList.remove('hidden');
            arrow?.classList.add('rotate-90');
        }
    }

    /**
     * Expand specific menu item
     */
    static expandItem(targetId: string): void {
        const submenu = document.getElementById(targetId);
        const toggle = document.querySelector(`[data-menu-toggle="${targetId}"]`);
        const arrow = toggle?.querySelector('[data-menu-arrow]');

        if (!submenu) return;

        submenu.classList.remove('hidden');
        arrow?.classList.add('rotate-90');
    }

    /**
     * Collapse specific menu item
     */
    static collapseItem(targetId: string): void {
        const submenu = document.getElementById(targetId);
        const toggle = document.querySelector(`[data-menu-toggle="${targetId}"]`);
        const arrow = toggle?.querySelector('[data-menu-arrow]');

        if (!submenu) return;

        submenu.classList.add('hidden');
        arrow?.classList.remove('rotate-90');
    }

    /**
     * Setup search functionality
     */
    private static setupSearch(): void {
        const searchInput = document.getElementById('sidebar-search') as HTMLInputElement;

        if (!searchInput) return;

        searchInput.addEventListener('input', (e) => {
            const query = (e.target as HTMLInputElement).value.toLowerCase().trim();
            this.filterMenuItems(query);
        });
    }

    /**
     * Filter menu items based on search query
     */
    static filterMenuItems(query: string): void {
        const menuItems = document.querySelectorAll('[data-menu-item]');
        const submenus = document.querySelectorAll('[data-submenu]');

        if (!query) {
            // Show all items when search is cleared
            menuItems.forEach(item => {
                (item as HTMLElement).classList.remove('hidden');
            });
            // Collapse all submenus
            submenus.forEach(submenu => {
                submenu.classList.add('hidden');
                const toggle = document.querySelector(`[data-menu-toggle="${submenu.id}"]`);
                const arrow = toggle?.querySelector('[data-menu-arrow]');
                arrow?.classList.remove('rotate-90');
            });
            return;
        }

        menuItems.forEach(item => {
            const text = item.getAttribute('data-menu-item')?.toLowerCase() || '';
            const element = item as HTMLElement;

            if (text.includes(query)) {
                element.classList.remove('hidden');

                // Expand parent submenu if exists
                const parentSubmenu = element.closest('[data-submenu]');
                if (parentSubmenu) {
                    parentSubmenu.classList.remove('hidden');
                    const toggle = document.querySelector(`[data-menu-toggle="${parentSubmenu.id}"]`);
                    const arrow = toggle?.querySelector('[data-menu-arrow]');
                    arrow?.classList.add('rotate-90');
                }
            } else {
                element.classList.add('hidden');
            }
        });
    }

    /**
     * Check screen size and adjust sidebar accordingly
     */
    private static checkScreenSize(): void {
        const isMobile = window.innerWidth < 768;

        if (isMobile) {
            // On mobile, sidebar should be closed by default
            if (!this.isOpen) {
                this.sidebarElement?.classList.add('-translate-x-full');
                this.sidebarElement?.classList.remove('translate-x-0');
            }
        } else {
            // On desktop, sidebar should always be visible
            this.sidebarElement?.classList.remove('-translate-x-full');
            this.sidebarElement?.classList.add('translate-x-0');
            this.overlayElement?.classList.add('hidden');
            document.body.classList.remove('overflow-hidden');
        }
    }
}
