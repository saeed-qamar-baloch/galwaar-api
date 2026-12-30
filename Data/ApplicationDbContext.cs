using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.Models.Entities;

namespace RekhtaBalochi.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Poet> Poets => Set<Poet>();
    public DbSet<Content> Contents => Set<Content>();
    public DbSet<ContentTag> ContentTags => Set<ContentTag>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<BookContent> BookContents => Set<BookContent>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<Language> Languages => Set<Language>();
    public DbSet<AudioTrack> AudioTracks => Set<AudioTrack>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Like> Likes => Set<Like>();
    public DbSet<UserFavorite> UserFavorites => Set<UserFavorite>();
    public DbSet<UserBookmark> UserBookmarks => Set<UserBookmark>();
    public DbSet<Follow> Follows => Set<Follow>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AdminLog> AdminLogs => Set<AdminLog>();
    public DbSet<PoemOfDay> PoemsOfDay => Set<PoemOfDay>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ── Rename Identity tables to cleaner names ──────────────────────────
        builder.Entity<ApplicationUser>().ToTable("Users");
        builder.Entity<IdentityRole>().ToTable("Roles");
        builder.Entity<IdentityUserRole<string>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<string>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<string>>().ToTable("UserLogins");
        builder.Entity<IdentityUserToken<string>>().ToTable("UserTokens");
        builder.Entity<IdentityRoleClaim<string>>().ToTable("RoleClaims");

        // ── ApplicationUser ──────────────────────────────────────────────────
        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.FirstName).HasMaxLength(100).IsRequired();
            e.Property(u => u.LastName).HasMaxLength(100).IsRequired();
            e.Property(u => u.ProfilePicture).HasMaxLength(500);
            e.Property(u => u.Bio).HasMaxLength(2000);
            e.Property(u => u.BioInBalochi).HasMaxLength(2000);
            e.Property(u => u.BanReason).HasMaxLength(500);
            e.Property(u => u.RefreshToken).HasMaxLength(500);
        });

        // ── Poet ─────────────────────────────────────────────────────────────
        builder.Entity<Poet>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Name).HasMaxLength(200).IsRequired();
            e.Property(p => p.NameInBalochi).HasMaxLength(200);
            e.Property(p => p.NameInUrdu).HasMaxLength(200);
            e.Property(p => p.Slug).HasMaxLength(250).IsRequired();
            e.HasIndex(p => p.Slug).IsUnique();
            e.Property(p => p.Bio).HasMaxLength(5000);
            e.Property(p => p.BioInBalochi).HasMaxLength(5000);
            e.Property(p => p.BioInUrdu).HasMaxLength(5000);
            e.Property(p => p.ProfilePicture).HasMaxLength(500);
            e.Property(p => p.CoverImage).HasMaxLength(500);
            e.Property(p => p.BirthPlace).HasMaxLength(200);
            e.Property(p => p.BirthPlaceInBalochi).HasMaxLength(200);
            e.Property(p => p.Era).HasMaxLength(100);
            e.Property(p => p.Website).HasMaxLength(500);
            e.Property(p => p.FacebookUrl).HasMaxLength(500);
            e.Property(p => p.TwitterUrl).HasMaxLength(500);
            e.Property(p => p.YoutubeUrl).HasMaxLength(500);

            e.HasOne(p => p.User)
             .WithMany()
             .HasForeignKey(p => p.UserId)
             .OnDelete(DeleteBehavior.SetNull)
             .IsRequired(false);
        });

        // ── Language ─────────────────────────────────────────────────────────
        builder.Entity<Language>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.Name).HasMaxLength(100).IsRequired();
            e.Property(l => l.NativeName).HasMaxLength(100);
            e.Property(l => l.Code).HasMaxLength(20).IsRequired();
            e.HasIndex(l => l.Code).IsUnique();
            e.Property(l => l.Script).HasMaxLength(50);
        });

        // ── Category ─────────────────────────────────────────────────────────
        builder.Entity<Category>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).HasMaxLength(150).IsRequired();
            e.Property(c => c.NameInBalochi).HasMaxLength(150);
            e.Property(c => c.NameInUrdu).HasMaxLength(150);
            e.Property(c => c.Slug).HasMaxLength(200).IsRequired();
            e.HasIndex(c => c.Slug).IsUnique();
            e.Property(c => c.Description).HasMaxLength(1000);
            e.Property(c => c.DescriptionInBalochi).HasMaxLength(1000);
            e.Property(c => c.Icon).HasMaxLength(100);
            e.Property(c => c.Color).HasMaxLength(20);
        });

        // ── Tag ───────────────────────────────────────────────────────────────
        builder.Entity<Tag>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Name).HasMaxLength(100).IsRequired();
            e.Property(t => t.NameInBalochi).HasMaxLength(100);
            e.Property(t => t.Slug).HasMaxLength(150).IsRequired();
            e.HasIndex(t => t.Slug).IsUnique();
        });

        // ── Content ──────────────────────────────────────────────────────────
        builder.Entity<Content>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Title).HasMaxLength(500).IsRequired();
            e.Property(c => c.TitleInBalochi).HasMaxLength(500);
            e.Property(c => c.TitleInUrdu).HasMaxLength(500);
            e.Property(c => c.Slug).HasMaxLength(600).IsRequired();
            e.HasIndex(c => c.Slug).IsUnique();
            e.Property(c => c.Body).IsRequired();
            e.Property(c => c.MetaTitle).HasMaxLength(160);
            e.Property(c => c.MetaDescription).HasMaxLength(320);
            e.Property(c => c.FeaturedImage).HasMaxLength(500);
            e.Property(c => c.ContentType).HasConversion<int>();

            // Indexes for performance
            e.HasIndex(c => c.ContentType);
            e.HasIndex(c => c.IsPublished);
            e.HasIndex(c => c.IsFeatured);
            e.HasIndex(c => c.PoetId);
            e.HasIndex(c => c.CategoryId);
            e.HasIndex(c => c.PublishedAt);

            e.HasOne(c => c.Poet)
             .WithMany(p => p.Contents)
             .HasForeignKey(c => c.PoetId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(c => c.Category)
             .WithMany(cat => cat.Contents)
             .HasForeignKey(c => c.CategoryId)
             .OnDelete(DeleteBehavior.SetNull)
             .IsRequired(false);

            e.HasOne(c => c.Language)
             .WithMany(l => l.Contents)
             .HasForeignKey(c => c.LanguageId)
             .OnDelete(DeleteBehavior.SetNull)
             .IsRequired(false);

            e.HasOne(c => c.SubmittedBy)
             .WithMany()
             .HasForeignKey(c => c.SubmittedByUserId)
             .OnDelete(DeleteBehavior.SetNull)
             .IsRequired(false);
        });

        // ── ContentTag (M:M join) ─────────────────────────────────────────────
        builder.Entity<ContentTag>(e =>
        {
            e.HasKey(ct => new { ct.ContentId, ct.TagId });

            e.HasOne(ct => ct.Content)
             .WithMany(c => c.ContentTags)
             .HasForeignKey(ct => ct.ContentId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(ct => ct.Tag)
             .WithMany(t => t.ContentTags)
             .HasForeignKey(ct => ct.TagId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Book ─────────────────────────────────────────────────────────────
        builder.Entity<Book>(e =>
        {
            e.HasKey(b => b.Id);
            e.Property(b => b.Title).HasMaxLength(300).IsRequired();
            e.Property(b => b.TitleInBalochi).HasMaxLength(300);
            e.Property(b => b.TitleInUrdu).HasMaxLength(300);
            e.Property(b => b.Slug).HasMaxLength(350).IsRequired();
            e.HasIndex(b => b.Slug).IsUnique();
            e.Property(b => b.Description).HasMaxLength(3000);
            e.Property(b => b.DescriptionInBalochi).HasMaxLength(3000);
            e.Property(b => b.CoverImage).HasMaxLength(500);
            e.Property(b => b.Publisher).HasMaxLength(300);
            e.Property(b => b.ISBN).HasMaxLength(30);
            e.Property(b => b.Language).HasMaxLength(50);
            e.Property(b => b.DownloadUrl).HasMaxLength(1000);

            e.HasOne(b => b.Poet)
             .WithMany(p => p.Books)
             .HasForeignKey(b => b.PoetId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── BookContent (M:M join) ────────────────────────────────────────────
        builder.Entity<BookContent>(e =>
        {
            e.HasKey(bc => new { bc.BookId, bc.ContentId });
            e.Property(bc => bc.ChapterTitle).HasMaxLength(300);

            e.HasOne(bc => bc.Book)
             .WithMany(b => b.BookContents)
             .HasForeignKey(bc => bc.BookId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(bc => bc.Content)
             .WithMany(c => c.BookContents)
             .HasForeignKey(bc => bc.ContentId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── AudioTrack ───────────────────────────────────────────────────────
        builder.Entity<AudioTrack>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.Title).HasMaxLength(300).IsRequired();
            e.Property(a => a.Description).HasMaxLength(1000);
            e.Property(a => a.FileUrl).HasMaxLength(1000).IsRequired();
            e.Property(a => a.OriginalFileName).HasMaxLength(300);
            e.Property(a => a.MimeType).HasMaxLength(50);
            e.Property(a => a.ContributorUserId).HasMaxLength(450);
            e.Property(a => a.ContributorDisplayName).HasMaxLength(200);
            e.Property(a => a.RejectionReason).HasMaxLength(500);

            e.HasIndex(a => a.ContentId);
            e.HasIndex(a => a.IsApproved);

            e.HasOne(a => a.Content)
             .WithMany(c => c.AudioTracks)
             .HasForeignKey(a => a.ContentId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(a => a.ContributorUser)
             .WithMany()
             .HasForeignKey(a => a.ContributorUserId)
             .OnDelete(DeleteBehavior.SetNull)
             .IsRequired(false);
        });

        // ── Comment ──────────────────────────────────────────────────────────
        builder.Entity<Comment>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Body).HasMaxLength(5000).IsRequired();

            e.HasIndex(c => c.ContentId);
            e.HasIndex(c => c.IsApproved);

            e.HasOne(c => c.Content)
             .WithMany(con => con.Comments)
             .HasForeignKey(c => c.ContentId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(c => c.User)
             .WithMany(u => u.Comments)
             .HasForeignKey(c => c.UserId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(c => c.ParentComment)
             .WithMany(p => p.Replies)
             .HasForeignKey(c => c.ParentCommentId)
             .OnDelete(DeleteBehavior.Restrict)
             .IsRequired(false);
        });

        // ── Like ─────────────────────────────────────────────────────────────
        builder.Entity<Like>(e =>
        {
            e.HasKey(l => l.Id);
            e.HasIndex(l => new { l.ContentId, l.UserId }).IsUnique();

            e.HasOne(l => l.Content)
             .WithMany(c => c.Likes)
             .HasForeignKey(l => l.ContentId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(l => l.User)
             .WithMany(u => u.Likes)
             .HasForeignKey(l => l.UserId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── UserFavorite ─────────────────────────────────────────────────────
        builder.Entity<UserFavorite>(e =>
        {
            e.HasKey(f => new { f.UserId, f.ContentId });

            e.HasOne(f => f.User)
             .WithMany(u => u.Favorites)
             .HasForeignKey(f => f.UserId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(f => f.Content)
             .WithMany(c => c.Favorites)
             .HasForeignKey(f => f.ContentId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── UserBookmark ─────────────────────────────────────────────────────
        builder.Entity<UserBookmark>(e =>
        {
            e.HasKey(b => new { b.UserId, b.ContentId });
            e.Property(b => b.Note).HasMaxLength(500);

            e.HasOne(b => b.User)
             .WithMany(u => u.Bookmarks)
             .HasForeignKey(b => b.UserId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(b => b.Content)
             .WithMany(c => c.Bookmarks)
             .HasForeignKey(b => b.ContentId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Follow ───────────────────────────────────────────────────────────
        builder.Entity<Follow>(e =>
        {
            e.HasKey(f => new { f.FollowerId, f.PoetId });

            e.HasOne(f => f.Follower)
             .WithMany(u => u.Follows)
             .HasForeignKey(f => f.FollowerId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(f => f.Poet)
             .WithMany(p => p.Followers)
             .HasForeignKey(f => f.PoetId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Notification ─────────────────────────────────────────────────────
        builder.Entity<Notification>(e =>
        {
            e.HasKey(n => n.Id);
            e.Property(n => n.Message).HasMaxLength(500).IsRequired();
            e.Property(n => n.ActionUrl).HasMaxLength(500);
            e.Property(n => n.Type).HasConversion<int>();
            e.HasIndex(n => new { n.UserId, n.IsRead });

            e.HasOne(n => n.User)
             .WithMany(u => u.Notifications)
             .HasForeignKey(n => n.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── PoemOfDay ─────────────────────────────────────────────────────────
        builder.Entity<PoemOfDay>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.AdminNote).HasMaxLength(500);
            e.Property(p => p.SetByUserId).HasMaxLength(450);

            // Only one poem per calendar date
            e.HasIndex(p => p.Date).IsUnique();

            e.HasOne(p => p.Content)
             .WithMany()
             .HasForeignKey(p => p.ContentId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(p => p.SetByUser)
             .WithMany()
             .HasForeignKey(p => p.SetByUserId)
             .OnDelete(DeleteBehavior.SetNull)
             .IsRequired(false);
        });

        // ── AdminLog ─────────────────────────────────────────────────────────
        builder.Entity<AdminLog>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.EntityType).HasMaxLength(100).IsRequired();
            e.Property(a => a.EntityId).HasMaxLength(100);
            e.Property(a => a.Description).HasMaxLength(1000);
            e.Property(a => a.IpAddress).HasMaxLength(50);
            e.Property(a => a.UserAgent).HasMaxLength(500);
            e.Property(a => a.Action).HasConversion<int>();
            e.HasIndex(a => a.AdminUserId);
            e.HasIndex(a => a.CreatedAt);

            e.HasOne(a => a.AdminUser)
             .WithMany(u => u.AdminLogs)
             .HasForeignKey(a => a.AdminUserId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }

    public override int SaveChanges()
    {
        UpdateTimestamps();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void UpdateTimestamps()
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Modified);

        foreach (var entry in entries)
        {
            if (entry.Entity is Content c) c.UpdatedAt = DateTime.UtcNow;
            else if (entry.Entity is Poet p) p.UpdatedAt = DateTime.UtcNow;
            else if (entry.Entity is Book b) b.UpdatedAt = DateTime.UtcNow;
            else if (entry.Entity is Comment cm) cm.UpdatedAt = DateTime.UtcNow;
            else if (entry.Entity is ApplicationUser u) u.UpdatedAt = DateTime.UtcNow;
        }
    }
}
