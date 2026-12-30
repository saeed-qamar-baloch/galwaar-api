using AutoMapper;
using RekhtaBalochi.DTOs.Admin;
using RekhtaBalochi.DTOs.Auth;
using RekhtaBalochi.DTOs.Book;
using RekhtaBalochi.DTOs.Comment;
using RekhtaBalochi.DTOs.Content;
using RekhtaBalochi.DTOs.Poet;
using RekhtaBalochi.Models.Entities;

namespace RekhtaBalochi.Mapping;

public class AutoMapperProfile : Profile
{
    public AutoMapperProfile()
    {
        // ── User ─────────────────────────────────────────────────────────────
        CreateMap<ApplicationUser, UserProfileDto>()
            .ForMember(d => d.FullName, o => o.Ignore()); // computed property

        CreateMap<ApplicationUser, AdminUserListDto>()
            .ForMember(d => d.FullName, o => o.MapFrom(s => $"{s.FirstName} {s.LastName}".Trim()))
            .ForMember(d => d.Roles, o => o.Ignore()); // populated by service

        // ── Poet ─────────────────────────────────────────────────────────────
        CreateMap<Poet, PoetListDto>();
        CreateMap<Poet, PoetDetailDto>()
            .ForMember(d => d.IsFollowedByCurrentUser, o => o.Ignore());
        CreateMap<Poet, PoetSummaryDto>();

        CreateMap<CreatePoetDto, Poet>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.Slug, o => o.Ignore())
            .ForMember(d => d.ContentCount, o => o.Ignore())
            .ForMember(d => d.FollowerCount, o => o.Ignore())
            .ForMember(d => d.ViewCount, o => o.Ignore())
            .ForMember(d => d.IsVerified, o => o.Ignore())
            .ForMember(d => d.IsActive, o => o.Ignore())
            .ForMember(d => d.IsFeatured, o => o.Ignore())
            .ForMember(d => d.User, o => o.Ignore())
            .ForMember(d => d.Contents, o => o.Ignore())
            .ForMember(d => d.Books, o => o.Ignore())
            .ForMember(d => d.Followers, o => o.Ignore())
            .ForMember(d => d.CreatedAt, o => o.Ignore())
            .ForMember(d => d.UpdatedAt, o => o.Ignore());

        CreateMap<UpdatePoetDto, Poet>()
            .IncludeBase<CreatePoetDto, Poet>();

        // ── Content ──────────────────────────────────────────────────────────
        CreateMap<Content, ContentListDto>()
            .ForMember(d => d.BodyPreview,
                o => o.MapFrom(s => s.Body.Length > 200 ? s.Body.Substring(0, 200) + "…" : s.Body))
            .ForMember(d => d.Poet, o => o.MapFrom(s => s.Poet))
            .ForMember(d => d.Category, o => o.MapFrom(s => s.Category))
            .ForMember(d => d.LanguageName, o => o.MapFrom(s => s.Language != null ? s.Language.Name : null));

        CreateMap<Content, ContentDetailDto>()
            .IncludeBase<Content, ContentListDto>()
            .ForMember(d => d.Tags,
                o => o.MapFrom(s => s.ContentTags.Select(ct => ct.Tag)))
            .ForMember(d => d.AudioTracks, o => o.MapFrom(s => s.AudioTracks))
            .ForMember(d => d.IsLikedByCurrentUser, o => o.Ignore())
            .ForMember(d => d.IsFavoritedByCurrentUser, o => o.Ignore())
            .ForMember(d => d.IsBookmarkedByCurrentUser, o => o.Ignore());

        CreateMap<CreateContentDto, Content>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.Slug, o => o.Ignore())
            .ForMember(d => d.ViewCount, o => o.Ignore())
            .ForMember(d => d.LikeCount, o => o.Ignore())
            .ForMember(d => d.CommentCount, o => o.Ignore())
            .ForMember(d => d.ShareCount, o => o.Ignore())
            .ForMember(d => d.FavoriteCount, o => o.Ignore())
            .ForMember(d => d.IsApproved, o => o.Ignore())
            .ForMember(d => d.IsActive, o => o.Ignore())
            .ForMember(d => d.PublishedAt, o => o.Ignore())
            .ForMember(d => d.SubmittedByUserId, o => o.Ignore())
            .ForMember(d => d.SubmittedBy, o => o.Ignore())
            .ForMember(d => d.Poet, o => o.Ignore())
            .ForMember(d => d.Category, o => o.Ignore())
            .ForMember(d => d.Language, o => o.Ignore())
            .ForMember(d => d.ContentTags, o => o.Ignore())
            .ForMember(d => d.BookContents, o => o.Ignore())
            .ForMember(d => d.Comments, o => o.Ignore())
            .ForMember(d => d.Likes, o => o.Ignore())
            .ForMember(d => d.Favorites, o => o.Ignore())
            .ForMember(d => d.Bookmarks, o => o.Ignore())
            .ForMember(d => d.AudioTracks, o => o.Ignore())
            .ForMember(d => d.CreatedAt, o => o.Ignore())
            .ForMember(d => d.UpdatedAt, o => o.Ignore());

        CreateMap<UpdateContentDto, Content>().IncludeBase<CreateContentDto, Content>();

        // ── Category ─────────────────────────────────────────────────────────
        CreateMap<Category, CategorySummaryDto>();

        // ── Tag ───────────────────────────────────────────────────────────────
        CreateMap<Tag, TagSummaryDto>();

        // ── AudioTrack ───────────────────────────────────────────────────────
        CreateMap<AudioTrack, AudioTrackDto>();

        // ── Book ─────────────────────────────────────────────────────────────
        CreateMap<Book, BookListDto>()
            .ForMember(d => d.Poet, o => o.MapFrom(s => s.Poet));
        CreateMap<Book, BookDetailDto>()
            .IncludeBase<Book, BookListDto>();

        CreateMap<CreateBookDto, Book>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.Slug, o => o.Ignore())
            .ForMember(d => d.ViewCount, o => o.Ignore())
            .ForMember(d => d.DownloadCount, o => o.Ignore())
            .ForMember(d => d.Poet, o => o.Ignore())
            .ForMember(d => d.BookContents, o => o.Ignore())
            .ForMember(d => d.CreatedAt, o => o.Ignore())
            .ForMember(d => d.UpdatedAt, o => o.Ignore());

        CreateMap<UpdateBookDto, Book>().IncludeBase<CreateBookDto, Book>();

        // ── Comment ──────────────────────────────────────────────────────────
        CreateMap<Comment, CommentDto>()
            .ForMember(d => d.User, o => o.MapFrom(s => s.User))
            .ForMember(d => d.Replies, o => o.MapFrom(s => s.Replies))
            .ForMember(d => d.IsCurrentUserOwner, o => o.Ignore());

        CreateMap<ApplicationUser, CommentUserDto>()
            .ForMember(d => d.FullName, o => o.MapFrom(s => $"{s.FirstName} {s.LastName}".Trim()));
    }
}
