using RekhtaBalochi.Models.Entities;

namespace RekhtaBalochi.Repositories.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IBaseRepository<Poet> Poets { get; }
    IBaseRepository<Content> Contents { get; }
    IBaseRepository<ContentTag> ContentTags { get; }
    IBaseRepository<Book> Books { get; }
    IBaseRepository<BookContent> BookContents { get; }
    IBaseRepository<Category> Categories { get; }
    IBaseRepository<Tag> Tags { get; }
    IBaseRepository<Language> Languages { get; }
    IBaseRepository<AudioTrack> AudioTracks { get; }
    IBaseRepository<Comment> Comments { get; }
    IBaseRepository<Like> Likes { get; }
    IBaseRepository<UserFavorite> UserFavorites { get; }
    IBaseRepository<UserBookmark> UserBookmarks { get; }
    IBaseRepository<Follow> Follows { get; }
    IBaseRepository<Notification> Notifications { get; }
    IBaseRepository<AdminLog> AdminLogs { get; }

    Task<int> SaveChangesAsync();
    int SaveChanges();
}
