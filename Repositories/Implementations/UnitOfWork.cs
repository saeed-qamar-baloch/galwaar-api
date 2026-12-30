using RekhtaBalochi.Data;
using RekhtaBalochi.Models.Entities;
using RekhtaBalochi.Repositories.Interfaces;

namespace RekhtaBalochi.Repositories.Implementations;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    private IBaseRepository<Poet>? _poets;
    private IBaseRepository<Content>? _contents;
    private IBaseRepository<ContentTag>? _contentTags;
    private IBaseRepository<Book>? _books;
    private IBaseRepository<BookContent>? _bookContents;
    private IBaseRepository<Category>? _categories;
    private IBaseRepository<Tag>? _tags;
    private IBaseRepository<Language>? _languages;
    private IBaseRepository<AudioTrack>? _audioTracks;
    private IBaseRepository<Comment>? _comments;
    private IBaseRepository<Like>? _likes;
    private IBaseRepository<UserFavorite>? _userFavorites;
    private IBaseRepository<UserBookmark>? _userBookmarks;
    private IBaseRepository<Follow>? _follows;
    private IBaseRepository<Notification>? _notifications;
    private IBaseRepository<AdminLog>? _adminLogs;

    public UnitOfWork(ApplicationDbContext context) => _context = context;

    public IBaseRepository<Poet> Poets => _poets ??= new BaseRepository<Poet>(_context);
    public IBaseRepository<Content> Contents => _contents ??= new BaseRepository<Content>(_context);
    public IBaseRepository<ContentTag> ContentTags => _contentTags ??= new BaseRepository<ContentTag>(_context);
    public IBaseRepository<Book> Books => _books ??= new BaseRepository<Book>(_context);
    public IBaseRepository<BookContent> BookContents => _bookContents ??= new BaseRepository<BookContent>(_context);
    public IBaseRepository<Category> Categories => _categories ??= new BaseRepository<Category>(_context);
    public IBaseRepository<Tag> Tags => _tags ??= new BaseRepository<Tag>(_context);
    public IBaseRepository<Language> Languages => _languages ??= new BaseRepository<Language>(_context);
    public IBaseRepository<AudioTrack> AudioTracks => _audioTracks ??= new BaseRepository<AudioTrack>(_context);
    public IBaseRepository<Comment> Comments => _comments ??= new BaseRepository<Comment>(_context);
    public IBaseRepository<Like> Likes => _likes ??= new BaseRepository<Like>(_context);
    public IBaseRepository<UserFavorite> UserFavorites => _userFavorites ??= new BaseRepository<UserFavorite>(_context);
    public IBaseRepository<UserBookmark> UserBookmarks => _userBookmarks ??= new BaseRepository<UserBookmark>(_context);
    public IBaseRepository<Follow> Follows => _follows ??= new BaseRepository<Follow>(_context);
    public IBaseRepository<Notification> Notifications => _notifications ??= new BaseRepository<Notification>(_context);
    public IBaseRepository<AdminLog> AdminLogs => _adminLogs ??= new BaseRepository<AdminLog>(_context);

    public async Task<int> SaveChangesAsync() => await _context.SaveChangesAsync();
    public int SaveChanges() => _context.SaveChanges();

    public void Dispose() => _context.Dispose();
}
