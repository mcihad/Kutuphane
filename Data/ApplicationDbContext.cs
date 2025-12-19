using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Kutuphane.Models;

namespace Kutuphane.Data;

/// <summary>
/// Uygulama veritabanı bağlamı
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // Kütüphane Yönetimi
    public DbSet<Library> Libraries { get; set; }
    public DbSet<UserLibrary> UserLibraries { get; set; }

    // Katalog Yönetimi
    public DbSet<Language> Languages { get; set; }
    public DbSet<Author> Authors { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<Publisher> Publishers { get; set; }

    // Kitap Yönetimi
    public DbSet<Book> Books { get; set; }
    public DbSet<BookAuthor> BookAuthors { get; set; }
    public DbSet<BookCategory> BookCategories { get; set; }
    public DbSet<BookEdition> BookEditions { get; set; }
    public DbSet<EditionTranslator> EditionTranslators { get; set; }
    public DbSet<BookCopy> BookCopies { get; set; }

    public DbSet<MemberType> MemberTypes { get; set; }
    public DbSet<Member> Members { get; set; }

    // Ödünç Yönetimi
    public DbSet<Loan> Loans { get; set; }

    // İşlem Geçmişi
    public DbSet<ActivityLog> ActivityLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Library konfigürasyonu
        builder.Entity<Library>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Code).IsUnique();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(50);
        });

        // UserLibrary konfigürasyonu
        builder.Entity<UserLibrary>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.UserId, e.LibraryId }).IsUnique();

            entity.HasOne(e => e.User)
                .WithMany(u => u.UserLibraries)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Library)
                .WithMany(l => l.UserLibraries)
                .HasForeignKey(e => e.LibraryId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.AssignedByUser)
                .WithMany()
                .HasForeignKey(e => e.AssignedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Language konfigürasyonu
        builder.Entity<Language>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Code).IsUnique();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(10);
        });

        // Author konfigürasyonu
        builder.Entity<Author>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
        });

        // Category konfigürasyonu (Tree yapısı)
        builder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);

            entity.HasOne(e => e.Parent)
                .WithMany(e => e.Children)
                .HasForeignKey(e => e.ParentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Publisher konfigürasyonu
        builder.Entity<Publisher>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
        });

        // Book konfigürasyonu
        builder.Entity<Book>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Uuid).IsUnique();
            entity.Property(e => e.Title).IsRequired().HasMaxLength(500);

            entity.HasOne(e => e.OriginalLanguage)
                .WithMany(l => l.OriginalBooks)
                .HasForeignKey(e => e.OriginalLanguageId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.CreatedByUser)
                .WithMany()
                .HasForeignKey(e => e.CreatedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // BookAuthor konfigürasyonu
        builder.Entity<BookAuthor>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.BookId, e.AuthorId, e.Role }).IsUnique();

            entity.HasOne(e => e.Book)
                .WithMany(b => b.BookAuthors)
                .HasForeignKey(e => e.BookId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Author)
                .WithMany(a => a.BookAuthors)
                .HasForeignKey(e => e.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // BookCategory konfigürasyonu
        builder.Entity<BookCategory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.BookId, e.CategoryId }).IsUnique();

            entity.HasOne(e => e.Book)
                .WithMany(b => b.BookCategories)
                .HasForeignKey(e => e.BookId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Category)
                .WithMany(c => c.BookCategories)
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // BookEdition konfigürasyonu
        builder.Entity<BookEdition>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Uuid).IsUnique();
            entity.HasIndex(e => e.Isbn13);
            entity.HasIndex(e => e.Isbn10);
            entity.HasIndex(e => e.Barcode);

            entity.HasOne(e => e.Book)
                .WithMany(b => b.Editions)
                .HasForeignKey(e => e.BookId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Publisher)
                .WithMany(p => p.BookEditions)
                .HasForeignKey(e => e.PublisherId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.Language)
                .WithMany(l => l.TranslatedEditions)
                .HasForeignKey(e => e.LanguageId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // EditionTranslator konfigürasyonu
        builder.Entity<EditionTranslator>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.EditionId, e.AuthorId }).IsUnique();

            entity.HasOne(e => e.Edition)
                .WithMany(ed => ed.Translators)
                .HasForeignKey(e => e.EditionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Author)
                .WithMany()
                .HasForeignKey(e => e.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // BookCopy konfigürasyonu
        builder.Entity<BookCopy>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Uuid).IsUnique();
            entity.HasIndex(e => e.Barcode);
            entity.HasIndex(e => e.InventoryNumber);

            entity.HasOne(e => e.Edition)
                .WithMany(ed => ed.Copies)
                .HasForeignKey(e => e.EditionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Library)
                .WithMany()
                .HasForeignKey(e => e.LibraryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Identity tablo isimlerini özelleştir
        builder.Entity<ApplicationUser>().ToTable("Users");
        builder.Entity<ApplicationRole>().ToTable("Roles");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserRole<string>>().ToTable("UserRoles");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserClaim<string>>().ToTable("UserClaims");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserLogin<string>>().ToTable("UserLogins");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityRoleClaim<string>>().ToTable("RoleClaims");
        builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserToken<string>>().ToTable("UserTokens");
    }
}
