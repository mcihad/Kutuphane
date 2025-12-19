# Kütüphane Otomasyonu - Tasarım Talimatları

## 📋 Genel Bilgiler

Bu döküman, Kütüphane Otomasyonu projesinin frontend tasarım standartlarını ve uygulama yönergelerini içerir.

### Proje Yapısı

```
Kutuphane/
├── frontend/
│   └── src/
│       ├── main.ts              # Ana giriş noktası
│       ├── style.css            # Tailwind importları ve global stiller
│       └── modules/
│           ├── theme.ts         # Tema yönetimi (dark/light mode)
│           ├── sidebar.ts       # Sidebar bileşen mantığı
│           ├── menu.ts          # Menü ve navigasyon işlevleri
│           └── search.ts        # Arama işlevselliği
├── Views/
│   ├── Shared/
│   │   └── _Layout.cshtml       # Ana layout
│   └── ...
└── wwwroot/                     # Build çıktısı
    ├── css/app.css
    └── js/app.js
```

---

## 🛠️ Teknoloji Stack

| Teknoloji | Versiyon | Amaç |
|-----------|----------|------|
| Tailwind CSS | 4.x | Utility-first CSS framework |
| TypeScript | 5.x | Tip güvenli JavaScript |
| Vite | 7.x | Hızlı build ve development araçları |
| Font Awesome | 6.x | İkon kütüphanesi |

> [!IMPORTANT]
> **CDN kullanılmayacak!** Tüm bağımlılıklar npm üzerinden yüklenecek ve build edilecek.

---

## 🎨 Tasarım İlkeleri

### 1. Mobile First

Tüm tasarımlar önce mobil cihazlar için yapılmalı, ardından daha büyük ekranlara genişletilmelidir.

```css
/* Önce mobil */
.sidebar {
    @apply w-full fixed inset-0 -translate-x-full;
}

/* Tablet ve üzeri */
@screen md {
    .sidebar {
        @apply w-64 translate-x-0;
    }
}

/* Desktop */
@screen lg {
    .sidebar {
        @apply w-72;
    }
}
```

### 2. Tema Sistemi (Dark/Light Mode)

Tema tercihi `localStorage` içinde saklanır ve sayfa yüklendiğinde otomatik uygulanır.

#### Tema Değişkenleri

```css
@theme {
    /* Light Mode (varsayılan) */
    --color-bg-primary: #ffffff;
    --color-bg-secondary: #f8fafc;
    --color-bg-sidebar: #1e293b;
    --color-text-primary: #0f172a;
    --color-text-secondary: #64748b;
    --color-accent: #3b82f6;
    --color-accent-hover: #2563eb;
    --color-border: #e2e8f0;
}

.dark {
    /* Dark Mode */
    --color-bg-primary: #0f172a;
    --color-bg-secondary: #1e293b;
    --color-bg-sidebar: #0f172a;
    --color-text-primary: #f8fafc;
    --color-text-secondary: #94a3b8;
    --color-accent: #60a5fa;
    --color-accent-hover: #3b82f6;
    --color-border: #334155;
}
```

#### localStorage Anahtarı

```typescript
const THEME_KEY = 'kutuphane-theme';
type Theme = 'light' | 'dark';
```

### 3. Tailwind CSS Kullanımı

> [!CAUTION]
> Zorunlu olmadıkça özel CSS sınıfları **YAZILMAYACAK**. Tailwind utility sınıfları tercih edilecek.

**Doğru:**
```html
<div class="flex items-center gap-4 p-6 bg-white dark:bg-slate-800 rounded-xl shadow-sm">
```

**Yanlış:**
```html
<div class="custom-card">
```

---

## 📐 Layout Yapısı

### Ana Sayfa Düzeni

```
┌─────────────────────────────────────────────────────────────┐
│                         HEADER                               │
│  [☰ Menu]  [Logo - Kütüphane]              [🌙/☀️] [Profil]  │
├──────────────────┬──────────────────────────────────────────┤
│                  │                                           │
│    SIDEBAR       │                                           │
│                  │                MAIN CONTENT               │
│  ├── 📚 Kitaplar │                                           │
│  │   ├── Tümü   │                (Dashboard /               │
│  │   ├── Ekle   │                 İşlem Alanı)              │
│  │   └── ...    │                                           │
│  ├── 👥 Üyeler   │                                           │
│  ├── 📋 İşlemler │                                           │
│  ├── 📊 Raporlar │                                           │
│  └── ⚙️ Ayarlar  │                                           │
│                  │                                           │
│  [🔍 Ara...]     │                                           │
│                  │                                           │
└──────────────────┴──────────────────────────────────────────┘
```

### Responsive Breakpoints

| Breakpoint | Genişlik | Sidebar Davranışı |
|------------|----------|-------------------|
| xs-sm | 0-767px | Gizli, hamburger menü ile açılır |
| md-lg | 768-1023px | Sabit, daraltılmış (64px) |
| xl+ | 1024px+ | Sabit, genişletilmiş (288px) |

---

## 🧱 Bileşenler

### 1. Header

```html
<header class="fixed top-0 left-0 right-0 h-16 z-50
               bg-white dark:bg-slate-900
               border-b border-slate-200 dark:border-slate-700
               flex items-center justify-between px-4">
    <!-- Sol: Hamburger + Logo -->
    <!-- Sağ: Tema Geçiş + Profil -->
</header>
```

### 2. Sidebar

Sidebar, tree yapısında ve aranabilir menü içerir.

**Özellikler:**
- Açılır/kapanır alt menüler (collapse)
- Arama kutusu ile filtreleme
- Aktif sayfa vurgulama
- Smooth animasyonlar

**Menü Yapısı:**
```typescript
interface MenuItem {
    id: string;
    label: string;
    icon: string;          // Font Awesome class
    href?: string;         // Sayfa linki
    children?: MenuItem[]; // Alt menüler
}
```

### 3. Dashboard Cards

```html
<div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6">
    <div class="p-6 bg-white dark:bg-slate-800 rounded-2xl shadow-sm
                border border-slate-100 dark:border-slate-700
                hover:shadow-md transition-shadow">
        <div class="flex items-center gap-4">
            <div class="w-12 h-12 rounded-xl bg-blue-100 dark:bg-blue-900/30
                        flex items-center justify-center">
                <i class="fa-solid fa-book text-blue-600 dark:text-blue-400 text-xl"></i>
            </div>
            <div>
                <p class="text-2xl font-bold text-slate-900 dark:text-white">1,234</p>
                <p class="text-sm text-slate-500 dark:text-slate-400">Toplam Kitap</p>
            </div>
        </div>
    </div>
</div>
```

---

## 🎭 İkon Sistemi

Font Awesome 6 kullanılacak. Kurulum:

```bash
npm install @fortawesome/fontawesome-free
```

**Import (style.css):**
```css
@import "@fortawesome/fontawesome-free/css/all.css";
```

**Kullanım:**
```html
<i class="fa-solid fa-book"></i>       <!-- Dolu ikon -->
<i class="fa-regular fa-bookmark"></i>  <!-- Boş ikon -->
<i class="fa-brands fa-github"></i>     <!-- Brand ikon -->
```

### Sık Kullanılan İkonlar

| Öğe | İkon |
|-----|------|
| Kitaplar | `fa-solid fa-book` |
| Üyeler | `fa-solid fa-users` |
| İşlemler | `fa-solid fa-exchange-alt` |
| Raporlar | `fa-solid fa-chart-bar` |
| Ayarlar | `fa-solid fa-cog` |
| Arama | `fa-solid fa-search` |
| Dark Mode | `fa-solid fa-moon` |
| Light Mode | `fa-solid fa-sun` |
| Menü | `fa-solid fa-bars` |
| Kapat | `fa-solid fa-times` |

---

## 🎨 Renk Paleti

> [!CAUTION]
> **Mor renk (purple) kullanımı kesinlikle yasaktır!** 
> Mor yerine alternatif renkler: `teal`, `cyan`, `indigo`, `emerald`

### Ana Renkler

| Renk | Light Mode | Dark Mode | Kullanım |
|------|------------|-----------|----------|
| Primary | `#3b82f6` | `#60a5fa` | Accent, butonlar, linkler |
| Success | `#22c55e` | `#4ade80` | Başarılı işlemler |
| Warning | `#f59e0b` | `#fbbf24` | Uyarılar |
| Danger | `#ef4444` | `#f87171` | Hatalar, silme işlemleri |
| Info | `#06b6d4` | `#22d3ee` | Bilgi mesajları |

### Nötr Renkler (Slate)

Tailwind'in `slate` renk paleti kullanılacak:
- Arka planlar: `slate-50` → `slate-950`
- Metinler: `slate-900` → `slate-100`
- Kenarlıklar: `slate-200` → `slate-700`

---

## 📱 Animasyonlar ve Geçişler

### Standart Geçiş

```html
class="transition-all duration-200 ease-in-out"
```

### Hover Efektleri

```html
class="hover:bg-slate-100 dark:hover:bg-slate-700 transition-colors"
```

### Sidebar Toggle

```typescript
const sidebar = document.getElementById('sidebar');
sidebar?.classList.toggle('-translate-x-full');
sidebar?.classList.toggle('translate-x-0');
```

---

## 📝 TypeScript Modül Yapısı

Her modül tekil sorumluluk ilkesine uygun olmalıdır:

```typescript
// modules/theme.ts
export class ThemeManager {
    private static readonly THEME_KEY = 'kutuphane-theme';
    
    static init(): void { /* ... */ }
    static toggle(): void { /* ... */ }
    static get(): 'light' | 'dark' { /* ... */ }
    static set(theme: 'light' | 'dark'): void { /* ... */ }
}

// modules/sidebar.ts
export class Sidebar {
    static init(): void { /* ... */ }
    static toggle(): void { /* ... */ }
    static search(query: string): void { /* ... */ }
    static expandItem(id: string): void { /* ... */ }
    static collapseItem(id: string): void { /* ... */ }
}
```

### main.ts Entegrasyonu

```typescript
import './style.css';
import { ThemeManager } from './modules/theme';
import { Sidebar } from './modules/sidebar';

// DOM hazır olduğunda
document.addEventListener('DOMContentLoaded', () => {
    ThemeManager.init();
    Sidebar.init();
});
```

---

## ⚠️ Yapılmaması Gerekenler

1. ❌ CDN kullanmak
2. ❌ Bootstrap veya jQuery kullanmak
3. ❌ Gereksiz özel CSS sınıfları yazmak
4. ❌ Inline style kullanmak
5. ❌ JavaScript yerine TypeScript dışı kod yazmak
6. ❌ Mobil tasarımı göz ardı etmek
7. ❌ Dark mode desteğini unutmak
8. ❌ Mor renk (purple) kullanmak
9. ❌ Aşırı border-radius kullanmak (form elemanları max `rounded-md`, kartlar max `rounded-lg`)

---

## ✅ Build ve Test

```bash
# Development
npm run dev

# Production build
npm run build
# Output: wwwroot/js/app.js, wwwroot/css/app.css
```

---

## 📚 Kaynaklar

- [Tailwind CSS Docs](https://tailwindcss.com/docs)
- [Font Awesome Icons](https://fontawesome.com/icons)
- [TypeScript Handbook](https://www.typescriptlang.org/docs/)
