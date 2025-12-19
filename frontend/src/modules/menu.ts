/**
 * Menu Configuration - Defines sidebar menu structure
 */

export interface MenuItem {
    id: string;
    label: string;
    icon: string;
    href?: string;
    children?: MenuItem[];
}

/**
 * Main menu configuration for the library system
 */
export const menuConfig: MenuItem[] = [
    {
        id: 'dashboard',
        label: 'Dashboard',
        icon: 'fa-solid fa-home',
        href: '/'
    },
    {
        id: 'kitaplar',
        label: 'Kitaplar',
        icon: 'fa-solid fa-book',
        children: [
            { id: 'kitap-listesi', label: 'Tüm Kitaplar', icon: 'fa-solid fa-list', href: '/Kitaplar' },
            { id: 'kitap-ekle', label: 'Kitap Ekle', icon: 'fa-solid fa-plus', href: '/Kitaplar/Ekle' },
            { id: 'kategoriler', label: 'Kategoriler', icon: 'fa-solid fa-tags', href: '/Kitaplar/Kategoriler' },
            { id: 'yazarlar', label: 'Yazarlar', icon: 'fa-solid fa-pen-fancy', href: '/Kitaplar/Yazarlar' },
            { id: 'yayinevleri', label: 'Yayınevleri', icon: 'fa-solid fa-building', href: '/Kitaplar/Yayinevleri' }
        ]
    },
    {
        id: 'uyeler',
        label: 'Üyeler',
        icon: 'fa-solid fa-users',
        children: [
            { id: 'uye-listesi', label: 'Tüm Üyeler', icon: 'fa-solid fa-list', href: '/Uyeler' },
            { id: 'uye-ekle', label: 'Üye Ekle', icon: 'fa-solid fa-user-plus', href: '/Uyeler/Ekle' },
            { id: 'uyelik-turleri', label: 'Üyelik Türleri', icon: 'fa-solid fa-id-card', href: '/Uyeler/Turler' }
        ]
    },
    {
        id: 'islemler',
        label: 'Ödünç İşlemleri',
        icon: 'fa-solid fa-exchange-alt',
        children: [
            { id: 'odunc-ver', label: 'Ödünç Ver', icon: 'fa-solid fa-hand-holding', href: '/Islemler/OduncVer' },
            { id: 'iade-al', label: 'İade Al', icon: 'fa-solid fa-undo', href: '/Islemler/IadeAl' },
            { id: 'aktif-oduncler', label: 'Aktif Ödünçler', icon: 'fa-solid fa-clock', href: '/Islemler/Aktif' },
            { id: 'geciken-kitaplar', label: 'Geciken Kitaplar', icon: 'fa-solid fa-exclamation-triangle', href: '/Islemler/Geciken' },
            { id: 'islem-gecmisi', label: 'İşlem Geçmişi', icon: 'fa-solid fa-history', href: '/Islemler/Gecmis' }
        ]
    },
    {
        id: 'raporlar',
        label: 'Raporlar',
        icon: 'fa-solid fa-chart-bar',
        children: [
            { id: 'gunluk-rapor', label: 'Günlük Rapor', icon: 'fa-solid fa-calendar-day', href: '/Raporlar/Gunluk' },
            { id: 'aylik-rapor', label: 'Aylık Rapor', icon: 'fa-solid fa-calendar-alt', href: '/Raporlar/Aylik' },
            { id: 'en-cok-okunan', label: 'En Çok Okunan', icon: 'fa-solid fa-fire', href: '/Raporlar/EnCokOkunan' },
            { id: 'istatistikler', label: 'İstatistikler', icon: 'fa-solid fa-chart-pie', href: '/Raporlar/Istatistikler' }
        ]
    },
    {
        id: 'ayarlar',
        label: 'Ayarlar',
        icon: 'fa-solid fa-cog',
        children: [
            { id: 'genel-ayarlar', label: 'Genel Ayarlar', icon: 'fa-solid fa-sliders-h', href: '/Ayarlar' },
            { id: 'kutuphane-bilgileri', label: 'Kütüphane Bilgileri', icon: 'fa-solid fa-info-circle', href: '/Ayarlar/Kutuphane' },
            { id: 'kullanicilar', label: 'Kullanıcılar', icon: 'fa-solid fa-user-cog', href: '/Ayarlar/Kullanicilar' },
            { id: 'yedekleme', label: 'Yedekleme', icon: 'fa-solid fa-database', href: '/Ayarlar/Yedekleme' }
        ]
    }
];

/**
 * Get menu item by ID
 */
export function getMenuItemById(id: string): MenuItem | undefined {
    for (const item of menuConfig) {
        if (item.id === id) return item;
        if (item.children) {
            const child = item.children.find(c => c.id === id);
            if (child) return child;
        }
    }
    return undefined;
}

/**
 * Get parent menu item for a child ID
 */
export function getParentMenuItem(childId: string): MenuItem | undefined {
    for (const item of menuConfig) {
        if (item.children?.some(c => c.id === childId)) {
            return item;
        }
    }
    return undefined;
}
