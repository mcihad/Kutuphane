using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Kutuphane.Models;

namespace Kutuphane.Data;

/// <summary>
/// Veritabanı başlatıcı - varsayılan veriler
/// </summary>
public static class DbInitializer
{
    /// <summary>
    /// Varsayılan roller ve admin kullanıcısını oluşturur
    /// </summary>
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

        // Veritabanını oluştur
        await context.Database.EnsureCreatedAsync();

        // Rolleri oluştur
        await CreateRolesAsync(roleManager);

        // Varsayılan admin kullanıcısını oluştur
        await CreateAdminUserAsync(userManager, context);

        // Örnek kütüphane oluştur
        await CreateSampleLibraryAsync(context);

        // Katalog örnek verileri
        await CreateSampleLanguagesAsync(context);
        await CreateSampleCategoriesAsync(context);
        await CreateSampleAuthorsAsync(context);
        await CreateSamplePublishersAsync(context);
        await CreateSampleBooksAsync(context);

        // Üye sistemi örnek verileri
        await CreateSampleMemberTypesAsync(context);
        await CreateSampleMembersAsync(context);
    }

    private static async Task CreateRolesAsync(RoleManager<ApplicationRole> roleManager)
    {
        foreach (var roleName in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var role = new ApplicationRole(roleName)
                {
                    Description = Roles.Descriptions.GetValueOrDefault(roleName, string.Empty)
                };
                await roleManager.CreateAsync(role);
            }
        }
    }

    private static async Task CreateAdminUserAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context)
    {
        const string adminUserName = "admin";
        const string adminPassword = "admin";

        var adminUser = await userManager.FindByNameAsync(adminUserName);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminUserName,
                Email = "admin@kutuphane.local",
                EmailConfirmed = true,
                FirstName = "Sistem",
                LastName = "Yöneticisi",
                Title = "Süper Yönetici",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(adminUser, adminPassword);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, Roles.SuperAdmin);

                // Admin kullanıcısını merkez kütüphaneye ata
                var merkezLibrary = context.Libraries.FirstOrDefault(l => l.Code == "CU-MERKEZ");
                if (merkezLibrary != null)
                {
                    context.UserLibraries.Add(new UserLibrary
                    {
                        UserId = adminUser.Id,
                        LibraryId = merkezLibrary.Id,
                        IsPrimary = true,
                        AssignedAt = DateTime.UtcNow
                    });
                    await context.SaveChangesAsync();
                }
            }
        }
    }

    private static async Task CreateSampleLibraryAsync(ApplicationDbContext context)
    {
        if (!context.Libraries.Any())
        {
            var libraries = new List<Library>
            {
                new()
                {
                    Name = "Merkez Kütüphane",
                    Code = "CU-MERKEZ",
                    Description = "Cumhuriyet Üniversitesi Merkez Kütüphanesi",
                    Address = "Cumhuriyet Üniversitesi Kampüsü, Sivas",
                    Phone = "0346 219 10 10",
                    Email = "kutuphane@cumhuriyet.edu.tr",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new()
                {
                    Name = "Tıp Fakültesi Kütüphanesi",
                    Code = "CU-TIP",
                    Description = "Tıp Fakültesi Kütüphanesi",
                    Address = "Tıp Fakültesi, Cumhuriyet Üniversitesi, Sivas",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new()
                {
                    Name = "Mühendislik Fakültesi Kütüphanesi",
                    Code = "CU-MUH",
                    Description = "Mühendislik Fakültesi Kütüphanesi",
                    Address = "Mühendislik Fakültesi, Cumhuriyet Üniversitesi, Sivas",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                }
            };

            context.Libraries.AddRange(libraries);
            await context.SaveChangesAsync();
        }
    }

    private static async Task CreateSampleLanguagesAsync(ApplicationDbContext context)
    {
        if (!context.Languages.Any())
        {
            var languages = new List<Language>
            {
                new() { Name = "Türkçe", Code = "tr", NativeName = "Türkçe", IsActive = true },
                new() { Name = "İngilizce", Code = "en", NativeName = "English", IsActive = true },
                new() { Name = "Almanca", Code = "de", NativeName = "Deutsch", IsActive = true },
                new() { Name = "Fransızca", Code = "fr", NativeName = "Français", IsActive = true },
                new() { Name = "Rusça", Code = "ru", NativeName = "Русский", IsActive = true },
                new() { Name = "Arapça", Code = "ar", NativeName = "العربية", IsActive = true },
                new() { Name = "Farsça", Code = "fa", NativeName = "فارسی", IsActive = true },
                new() { Name = "İspanyolca", Code = "es", NativeName = "Español", IsActive = true },
                new() { Name = "İtalyanca", Code = "it", NativeName = "Italiano", IsActive = true },
                new() { Name = "Japonca", Code = "ja", NativeName = "日本語", IsActive = true },
                new() { Name = "Çince", Code = "zh", NativeName = "中文", IsActive = true },
                new() { Name = "Latince", Code = "la", NativeName = "Latina", IsActive = true },
                new() { Name = "Yunanca", Code = "el", NativeName = "Ελληνικά", IsActive = true },
                new() { Name = "Osmanlıca", Code = "ota", NativeName = "لسان عثمانى", IsActive = true }
            };

            context.Languages.AddRange(languages);
            await context.SaveChangesAsync();
        }
    }

    private static async Task CreateSampleCategoriesAsync(ApplicationDbContext context)
    {
        if (!context.Categories.Any())
        {
            // Ana kategoriler
            var edebiyat = new Category { Name = "Edebiyat", Code = "800", Icon = "fa-solid fa-book-open", Level = 0, Order = 1 };
            var bilim = new Category { Name = "Bilim", Code = "500", Icon = "fa-solid fa-flask", Level = 0, Order = 2 };
            var tarih = new Category { Name = "Tarih", Code = "900", Icon = "fa-solid fa-landmark", Level = 0, Order = 3 };
            var felsefe = new Category { Name = "Felsefe", Code = "100", Icon = "fa-solid fa-brain", Level = 0, Order = 4 };
            var sosyal = new Category { Name = "Sosyal Bilimler", Code = "300", Icon = "fa-solid fa-users", Level = 0, Order = 5 };
            var teknoloji = new Category { Name = "Teknoloji", Code = "600", Icon = "fa-solid fa-microchip", Level = 0, Order = 6 };
            var sanat = new Category { Name = "Sanat", Code = "700", Icon = "fa-solid fa-palette", Level = 0, Order = 7 };

            context.Categories.AddRange(edebiyat, bilim, tarih, felsefe, sosyal, teknoloji, sanat);
            await context.SaveChangesAsync();

            // Alt kategoriler - Edebiyat
            var roman = new Category { Name = "Roman", Code = "813", ParentId = edebiyat.Id, Level = 1, Order = 1 };
            var siir = new Category { Name = "Şiir", Code = "811", ParentId = edebiyat.Id, Level = 1, Order = 2 };
            var tiyatro = new Category { Name = "Tiyatro", Code = "812", ParentId = edebiyat.Id, Level = 1, Order = 3 };
            var deneme = new Category { Name = "Deneme", Code = "814", ParentId = edebiyat.Id, Level = 1, Order = 4 };

            context.Categories.AddRange(roman, siir, tiyatro, deneme);
            await context.SaveChangesAsync();

            // Alt kategoriler - Roman
            context.Categories.AddRange(
                new Category { Name = "Klasik Roman", ParentId = roman.Id, Level = 2, Order = 1 },
                new Category { Name = "Çağdaş Roman", ParentId = roman.Id, Level = 2, Order = 2 },
                new Category { Name = "Tarihi Roman", ParentId = roman.Id, Level = 2, Order = 3 },
                new Category { Name = "Polisiye", ParentId = roman.Id, Level = 2, Order = 4 },
                new Category { Name = "Bilim Kurgu", ParentId = roman.Id, Level = 2, Order = 5 },
                new Category { Name = "Fantastik", ParentId = roman.Id, Level = 2, Order = 6 }
            );

            // Alt kategoriler - Bilim
            context.Categories.AddRange(
                new Category { Name = "Matematik", Code = "510", ParentId = bilim.Id, Level = 1, Order = 1 },
                new Category { Name = "Fizik", Code = "530", ParentId = bilim.Id, Level = 1, Order = 2 },
                new Category { Name = "Kimya", Code = "540", ParentId = bilim.Id, Level = 1, Order = 3 },
                new Category { Name = "Biyoloji", Code = "570", ParentId = bilim.Id, Level = 1, Order = 4 },
                new Category { Name = "Astronomi", Code = "520", ParentId = bilim.Id, Level = 1, Order = 5 }
            );

            await context.SaveChangesAsync();
        }
    }

    private static async Task CreateSampleAuthorsAsync(ApplicationDbContext context)
    {
        if (!context.Authors.Any())
        {
            var authors = new List<Author>
            {
                new() { FirstName = "Fyodor", LastName = "Dostoyevski", Nationality = "Rus", BirthDate = new DateTime(1821, 11, 11), DeathDate = new DateTime(1881, 2, 9), BirthPlace = "Moskova, Rusya" },
                new() { FirstName = "Lev", LastName = "Tolstoy", Nationality = "Rus", BirthDate = new DateTime(1828, 9, 9), DeathDate = new DateTime(1910, 11, 20), BirthPlace = "Yasnaya Polyana, Rusya" },
                new() { FirstName = "Yaşar", LastName = "Kemal", Nationality = "Türk", BirthDate = new DateTime(1923, 10, 6), DeathDate = new DateTime(2015, 2, 28), BirthPlace = "Osmaniye" },
                new() { FirstName = "Orhan", LastName = "Pamuk", Nationality = "Türk", BirthDate = new DateTime(1952, 6, 7), BirthPlace = "İstanbul" },
                new() { FirstName = "Sabahattin", LastName = "Ali", Nationality = "Türk", BirthDate = new DateTime(1907, 2, 25), DeathDate = new DateTime(1948, 4, 2), BirthPlace = "Gümülcine" },
                new() { FirstName = "Franz", LastName = "Kafka", Nationality = "Çek", BirthDate = new DateTime(1883, 7, 3), DeathDate = new DateTime(1924, 6, 3), BirthPlace = "Prag" },
                new() { FirstName = "Albert", LastName = "Camus", Nationality = "Fransız", BirthDate = new DateTime(1913, 11, 7), DeathDate = new DateTime(1960, 1, 4), BirthPlace = "Cezayir" },
                new() { FirstName = "Gabriel", LastName = "García Márquez", Nationality = "Kolombiyalı", BirthDate = new DateTime(1927, 3, 6), DeathDate = new DateTime(2014, 4, 17), BirthPlace = "Aracataca, Kolombiya" },
                new() { FirstName = "Oğuz", LastName = "Atay", Nationality = "Türk", BirthDate = new DateTime(1934, 10, 12), DeathDate = new DateTime(1977, 12, 13), BirthPlace = "İnebolu" },
                new() { FirstName = "Ahmet Hamdi", LastName = "Tanpınar", Nationality = "Türk", BirthDate = new DateTime(1901, 6, 23), DeathDate = new DateTime(1962, 1, 24), BirthPlace = "İstanbul" },
                new() { FirstName = "Nazım", LastName = "Hikmet", Nationality = "Türk", BirthDate = new DateTime(1902, 1, 15), DeathDate = new DateTime(1963, 6, 3), BirthPlace = "Selanik" },
                new() { FirstName = "William", LastName = "Shakespeare", Nationality = "İngiliz", BirthDate = new DateTime(1564, 4, 23), DeathDate = new DateTime(1616, 4, 23), BirthPlace = "Stratford-upon-Avon, İngiltere" }
            };

            context.Authors.AddRange(authors);
            await context.SaveChangesAsync();
        }
    }

    private static async Task CreateSamplePublishersAsync(ApplicationDbContext context)
    {
        if (!context.Publishers.Any())
        {
            var publishers = new List<Publisher>
            {
                new() { Name = "İş Bankası Kültür Yayınları", ShortName = "İBKY", Country = "Türkiye", City = "İstanbul", FoundedYear = 1982, Website = "https://www.iskultur.com.tr" },
                new() { Name = "Yapı Kredi Yayınları", ShortName = "YKY", Country = "Türkiye", City = "İstanbul", FoundedYear = 1992, Website = "https://www.ykykultur.com.tr" },
                new() { Name = "Can Yayınları", Country = "Türkiye", City = "İstanbul", FoundedYear = 1981, Website = "https://www.canyayinlari.com" },
                new() { Name = "İletişim Yayınları", Country = "Türkiye", City = "İstanbul", FoundedYear = 1983, Website = "https://www.iletisim.com.tr" },
                new() { Name = "Alfa Yayınları", Country = "Türkiye", City = "İstanbul", FoundedYear = 1990 },
                new() { Name = "Everest Yayınları", Country = "Türkiye", City = "İstanbul", FoundedYear = 2000 },
                new() { Name = "Remzi Kitabevi", Country = "Türkiye", City = "İstanbul", FoundedYear = 1927 },
                new() { Name = "Penguin Books", Country = "İngiltere", City = "Londra", FoundedYear = 1935, Website = "https://www.penguin.co.uk" },
                new() { Name = "Oxford University Press", ShortName = "OUP", Country = "İngiltere", City = "Oxford", FoundedYear = 1586, Website = "https://www.oup.com" },
                new() { Name = "Cambridge University Press", ShortName = "CUP", Country = "İngiltere", City = "Cambridge", FoundedYear = 1534, Website = "https://www.cambridge.org" }
            };

            context.Publishers.AddRange(publishers);
            await context.SaveChangesAsync();
        }
    }

    private static async Task CreateSampleBooksAsync(ApplicationDbContext context)
    {
        if (!context.Books.Any())
        {
            // Gerekli verileri al
            var rusca = await context.Languages.FirstOrDefaultAsync(l => l.Code == "ru");
            var turkce = await context.Languages.FirstOrDefaultAsync(l => l.Code == "tr");
            var romanCat = await context.Categories.FirstOrDefaultAsync(c => c.Name == "Roman");
            var siirCat = await context.Categories.FirstOrDefaultAsync(c => c.Name == "Şiir");
            var dostoyevski = await context.Authors.FirstOrDefaultAsync(a => a.LastName == "Dostoyevski");
            var tolstoy = await context.Authors.FirstOrDefaultAsync(a => a.LastName == "Tolstoy");
            var yasarKemal = await context.Authors.FirstOrDefaultAsync(a => a.LastName == "Kemal");
            var orhanPamuk = await context.Authors.FirstOrDefaultAsync(a => a.LastName == "Pamuk");
            var sabahattinAli = await context.Authors.FirstOrDefaultAsync(a => a.LastName == "Ali" && a.FirstName == "Sabahattin");
            var nazimHikmet = await context.Authors.FirstOrDefaultAsync(a => a.LastName == "Hikmet");
            var ibky = await context.Publishers.FirstOrDefaultAsync(p => p.ShortName == "İBKY");
            var yky = await context.Publishers.FirstOrDefaultAsync(p => p.ShortName == "YKY");
            var can = await context.Publishers.FirstOrDefaultAsync(p => p.Name == "Can Yayınları");
            var merkezLibrary = await context.Libraries.FirstOrDefaultAsync(l => l.Code == "CU-MERKEZ");

            if (dostoyevski == null || romanCat == null || ibky == null || merkezLibrary == null) return;

            // 1. Suç ve Ceza
            var sucVeCeza = new Book
            {
                Title = "Suç ve Ceza",
                OriginalTitle = "Преступление и наказание",
                Description = "Raskolnikov adlı genç bir hukuk öğrencisinin işlediği cinayet ve bunun ardından yaşadığı vicdan azabını anlatan psikolojik roman.",
                OriginalLanguageId = rusca?.Id,
                FirstPublishedYear = 1866,
                Keywords = "roman, klasik, rus edebiyatı, psikolojik",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.Books.Add(sucVeCeza);
            await context.SaveChangesAsync();

            context.BookAuthors.Add(new BookAuthor { BookId = sucVeCeza.Id, AuthorId = dostoyevski.Id, Role = "Yazar", Order = 0 });
            context.BookCategories.Add(new BookCategory { BookId = sucVeCeza.Id, CategoryId = romanCat.Id, IsPrimary = true });
            await context.SaveChangesAsync();

            // Suç ve Ceza - İBKY Baskı
            var sucEdition1 = new BookEdition
            {
                BookId = sucVeCeza.Id,
                Isbn13 = "978-6053321958",
                EditionNumber = 1,
                PublisherId = ibky?.Id,
                PublishedYear = 2020,
                LanguageId = turkce?.Id,
                PageCount = 656,
                BindingType = "Ciltsiz",
                Price = 125,
                Currency = "TRY",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.BookEditions.Add(sucEdition1);
            await context.SaveChangesAsync();

            // Kopya ekle
            context.BookCopies.Add(new BookCopy
            {
                EditionId = sucEdition1.Id,
                LibraryId = merkezLibrary.Id,
                InventoryNumber = "2024-001",
                ShelfFloor = "1",
                ShelfSection = "A",
                ShelfNumber = "12",
                ShelfRow = "3",
                Status = BookCopyStatus.Available,
                Condition = BookCondition.Excellent,
                AcquisitionType = AcquisitionType.Purchase,
                AcquisitionDate = DateTime.UtcNow.AddMonths(-6),
                IsLoanable = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });
            context.BookCopies.Add(new BookCopy
            {
                EditionId = sucEdition1.Id,
                LibraryId = merkezLibrary.Id,
                InventoryNumber = "2024-002",
                ShelfFloor = "1",
                ShelfSection = "A",
                ShelfNumber = "12",
                ShelfRow = "3",
                Status = BookCopyStatus.OnLoan,
                Condition = BookCondition.Good,
                AcquisitionType = AcquisitionType.Donation,
                IsLoanable = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });

            // 2. Savaş ve Barış
            var savasVeBaris = new Book
            {
                Title = "Savaş ve Barış",
                OriginalTitle = "Война и мир",
                Description = "1812 Napolyon Savaşları döneminde Rus aristokratlarının hayatını anlatan destansı roman.",
                OriginalLanguageId = rusca?.Id,
                FirstPublishedYear = 1869,
                VolumeCount = 4,
                Keywords = "roman, klasik, rus edebiyatı, tarih, savaş",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.Books.Add(savasVeBaris);
            await context.SaveChangesAsync();
            context.BookAuthors.Add(new BookAuthor { BookId = savasVeBaris.Id, AuthorId = tolstoy!.Id, Role = "Yazar", Order = 0 });
            context.BookCategories.Add(new BookCategory { BookId = savasVeBaris.Id, CategoryId = romanCat.Id, IsPrimary = true });

            // 3. İnce Memed
            if (yasarKemal != null)
            {
                var inceMemed = new Book
                {
                    Title = "İnce Memed",
                    Description = "Çukurova'da geçen, efsanevi eşkıya İnce Memed'in hikayesi.",
                    OriginalLanguageId = turkce?.Id,
                    FirstPublishedYear = 1955,
                    SeriesName = "İnce Memed Serisi",
                    SeriesOrder = 1,
                    Keywords = "roman, türk edebiyatı, çukurova, eşkıya",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                context.Books.Add(inceMemed);
                await context.SaveChangesAsync();
                context.BookAuthors.Add(new BookAuthor { BookId = inceMemed.Id, AuthorId = yasarKemal.Id, Role = "Yazar", Order = 0 });
                context.BookCategories.Add(new BookCategory { BookId = inceMemed.Id, CategoryId = romanCat.Id, IsPrimary = true });
            }

            // 4. Kürk Mantolu Madonna
            if (sabahattinAli != null)
            {
                var kurkMantolu = new Book
                {
                    Title = "Kürk Mantolu Madonna",
                    Description = "Berlin'de yaşanan imkansız bir aşkın hikayesi.",
                    OriginalLanguageId = turkce?.Id,
                    FirstPublishedYear = 1943,
                    Keywords = "roman, türk edebiyatı, aşk",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                context.Books.Add(kurkMantolu);
                await context.SaveChangesAsync();
                context.BookAuthors.Add(new BookAuthor { BookId = kurkMantolu.Id, AuthorId = sabahattinAli.Id, Role = "Yazar", Order = 0 });
                context.BookCategories.Add(new BookCategory { BookId = kurkMantolu.Id, CategoryId = romanCat.Id, IsPrimary = true });

                // YKY baskısı
                if (yky != null)
                {
                    var kurkEdition = new BookEdition
                    {
                        BookId = kurkMantolu.Id,
                        Isbn13 = "978-9750847851",
                        EditionNumber = 150,
                        PublisherId = yky.Id,
                        PublishedYear = 2023,
                        LanguageId = turkce?.Id,
                        PageCount = 160,
                        BindingType = "Ciltsiz",
                        Price = 75,
                        Currency = "TRY",
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    context.BookEditions.Add(kurkEdition);
                    await context.SaveChangesAsync();

                    context.BookCopies.Add(new BookCopy
                    {
                        EditionId = kurkEdition.Id,
                        LibraryId = merkezLibrary.Id,
                        InventoryNumber = "2024-003",
                        ShelfFloor = "1",
                        ShelfSection = "B",
                        ShelfNumber = "5",
                        ShelfRow = "2",
                        Status = BookCopyStatus.Available,
                        Condition = BookCondition.Good,
                        AcquisitionType = AcquisitionType.Purchase,
                        IsLoanable = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            // 5. Benim Adım Kırmızı
            if (orhanPamuk != null)
            {
                var benimAdimKirmizi = new Book
                {
                    Title = "Benim Adım Kırmızı",
                    OriginalTitle = "My Name is Red",
                    Description = "16. yüzyıl İstanbul'unda minyatür sanatçıları arasında geçen bir cinayet ve sanat hikayesi.",
                    OriginalLanguageId = turkce?.Id,
                    FirstPublishedYear = 1998,
                    Keywords = "roman, osmanlı, minyatür, sanat, nobel",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                context.Books.Add(benimAdimKirmizi);
                await context.SaveChangesAsync();
                context.BookAuthors.Add(new BookAuthor { BookId = benimAdimKirmizi.Id, AuthorId = orhanPamuk.Id, Role = "Yazar", Order = 0 });
                context.BookCategories.Add(new BookCategory { BookId = benimAdimKirmizi.Id, CategoryId = romanCat.Id, IsPrimary = true });
            }

            // 6. Memleketimden İnsan Manzaraları (Şiir)
            if (nazimHikmet != null && siirCat != null)
            {
                var memleketimden = new Book
                {
                    Title = "Memleketimden İnsan Manzaraları",
                    Description = "Nazım Hikmet'in başyapıtı sayılan destansı şiir.",
                    OriginalLanguageId = turkce?.Id,
                    FirstPublishedYear = 1967,
                    VolumeCount = 5,
                    Keywords = "şiir, türk edebiyatı, destan",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                context.Books.Add(memleketimden);
                await context.SaveChangesAsync();
                context.BookAuthors.Add(new BookAuthor { BookId = memleketimden.Id, AuthorId = nazimHikmet.Id, Role = "Yazar", Order = 0 });
                context.BookCategories.Add(new BookCategory { BookId = memleketimden.Id, CategoryId = siirCat.Id, IsPrimary = true });
            }

            await context.SaveChangesAsync();
        }
    }

    private static async Task CreateSampleMemberTypesAsync(ApplicationDbContext context)
    {
        if (!context.MemberTypes.Any())
        {
            var types = new List<MemberType>
            {
                new() 
                { 
                    Name = "Öğrenci (Lisans)", 
                    Description = "Lisans öğrencileri için standart üyelik", 
                    MaxBookLimit = 3, 
                    LoanPeriodDays = 15, 
                    DailyFineAmount = 1.00m, 
                    IsActive = true 
                },
                new() 
                { 
                    Name = "Öğrenci (Lisansüstü)", 
                    Description = "Yüksek lisans ve doktora öğrencileri", 
                    MaxBookLimit = 5, 
                    LoanPeriodDays = 20, 
                    DailyFineAmount = 1.00m, 
                    IsActive = true 
                },
                new() 
                { 
                    Name = "Akademisyen", 
                    Description = "Akademik personel üyeliği", 
                    MaxBookLimit = 10, 
                    LoanPeriodDays = 30, 
                    DailyFineAmount = 0.50m, 
                    IsActive = true 
                },
                new() 
                { 
                    Name = "İdari Personel", 
                    Description = "Üniversite idari personeli", 
                    MaxBookLimit = 5, 
                    LoanPeriodDays = 30, 
                    DailyFineAmount = 1.00m, 
                    IsActive = true 
                },
                new() 
                { 
                    Name = "Sivil", 
                    Description = "Üniversite dışı kayıtlı üyeler", 
                    MaxBookLimit = 2, 
                    LoanPeriodDays = 15, 
                    DailyFineAmount = 2.00m, 
                    IsActive = true 
                }
            };

            context.MemberTypes.AddRange(types);
            await context.SaveChangesAsync();
        }
    }

    private static async Task CreateSampleMembersAsync(ApplicationDbContext context)
    {
        if (!context.Members.Any())
        {
            var ogrenciType = await context.MemberTypes.FirstOrDefaultAsync(m => m.Name == "Öğrenci (Lisans)");
            var akademisyenType = await context.MemberTypes.FirstOrDefaultAsync(m => m.Name == "Akademisyen");
            var library = await context.Libraries.FirstOrDefaultAsync(l => l.Code == "CU-MERKEZ");

            if (ogrenciType == null || akademisyenType == null || library == null) return;

            var members = new List<Member>
            {
                new()
                {
                    FirstName = "Ahmet",
                    LastName = "Yılmaz",
                    IdentityNumber = "12345678901",
                    CardNumber = "STU001",
                    MemberTypeId = ogrenciType.Id,
                    LibraryId = library.Id,
                    Email = "ahmet.yilmaz@ogrenci.cumhuriyet.edu.tr",
                    Phone = "05551234567",
                    Address = "Üniversite Kampüsü KYK Yurdu, Sivas",
                    RegistrationDate = DateTime.UtcNow.AddMonths(-3),
                    IsActive = true
                },
                new()
                {
                    FirstName = "Ayşe",
                    LastName = "Demir",
                    IdentityNumber = "23456789012",
                    CardNumber = "STU002",
                    MemberTypeId = ogrenciType.Id,
                    LibraryId = library.Id,
                    Email = "ayse.demir@ogrenci.cumhuriyet.edu.tr",
                    Phone = "05552345678",
                    Address = "Kardeşler Mah. Bağdat Cad. No:10, Sivas",
                    RegistrationDate = DateTime.UtcNow.AddMonths(-1),
                    IsActive = true
                },
                new()
                {
                    FirstName = "Mehmet",
                    LastName = "Öztürk",
                    IdentityNumber = "34567890123",
                    CardNumber = "ACAD001",
                    MemberTypeId = akademisyenType.Id,
                    LibraryId = library.Id,
                    Email = "mehmet.ozturk@cumhuriyet.edu.tr",
                    Phone = "05553456789",
                    Address = "Edebiyat Fakültesi, Oda: 205",
                    RegistrationDate = DateTime.UtcNow.AddYears(-2),
                    IsActive = true
                }
            };

            context.Members.AddRange(members);
            await context.SaveChangesAsync();
        }
    }
}
