/**
 * Theme Manager - Handles dark/light mode switching
 * Persists user preference to localStorage
 */

type Theme = 'light' | 'dark';

const THEME_KEY = 'kutuphane-theme';

export class ThemeManager {
    private static currentTheme: Theme = 'light';

    /**
     * Initialize theme on page load
     * Checks localStorage first, then system preference
     */
    static init(): void {
        const savedTheme = localStorage.getItem(THEME_KEY) as Theme | null;

        if (savedTheme) {
            this.currentTheme = savedTheme;
        } else {
            // Check system preference
            const prefersDark = window.matchMedia('(prefers-color-scheme: dark)').matches;
            this.currentTheme = prefersDark ? 'dark' : 'light';
        }

        this.apply();
        this.setupToggleButtons();
        this.listenSystemChanges();
    }

    /**
     * Toggle between light and dark mode
     */
    static toggle(): void {
        this.currentTheme = this.currentTheme === 'light' ? 'dark' : 'light';
        this.apply();
        this.save();
    }

    /**
     * Get current theme
     */
    static get(): Theme {
        return this.currentTheme;
    }

    /**
     * Set specific theme
     */
    static set(theme: Theme): void {
        this.currentTheme = theme;
        this.apply();
        this.save();
    }

    /**
     * Apply theme to document
     */
    private static apply(): void {
        const html = document.documentElement;

        if (this.currentTheme === 'dark') {
            html.classList.add('dark');
        } else {
            html.classList.remove('dark');
        }

        // Update toggle button icons
        this.updateToggleIcons();
    }

    /**
     * Save theme preference to localStorage
     */
    private static save(): void {
        localStorage.setItem(THEME_KEY, this.currentTheme);
    }

    /**
     * Setup click handlers for theme toggle buttons
     */
    private static setupToggleButtons(): void {
        const toggleButtons = document.querySelectorAll('[data-theme-toggle]');

        toggleButtons.forEach(button => {
            button.addEventListener('click', () => {
                this.toggle();
            });
        });
    }

    /**
     * Update toggle button icons based on current theme
     */
    private static updateToggleIcons(): void {
        const toggleButtons = document.querySelectorAll('[data-theme-toggle]');

        toggleButtons.forEach(button => {
            const sunIcon = button.querySelector('[data-theme-icon="sun"]');
            const moonIcon = button.querySelector('[data-theme-icon="moon"]');

            if (sunIcon && moonIcon) {
                if (this.currentTheme === 'dark') {
                    sunIcon.classList.remove('hidden');
                    moonIcon.classList.add('hidden');
                } else {
                    sunIcon.classList.add('hidden');
                    moonIcon.classList.remove('hidden');
                }
            }
        });
    }

    /**
     * Listen for system theme changes
     */
    private static listenSystemChanges(): void {
        window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', (e) => {
            // Only auto-switch if no saved preference
            if (!localStorage.getItem(THEME_KEY)) {
                this.currentTheme = e.matches ? 'dark' : 'light';
                this.apply();
            }
        });
    }
}
