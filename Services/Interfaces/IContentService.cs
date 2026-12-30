using RekhtaBalochi.DTOs.Common;
using RekhtaBalochi.DTOs.Content;

namespace RekhtaBalochi.Services.Interfaces;

public interface IContentService
{
    Task<PagedResponseDto<ContentListDto>> GetContentsAsync(ContentFilterParams filter, string? currentUserId = null);
    Task<ContentDetailDto> GetContentBySlugAsync(string slug, string? currentUserId = null, bool ignorePublishedFilter = false);
    Task<IEnumerable<ContentListDto>> GetFeaturedContentsAsync(int count = 10);
    Task<IEnumerable<ContentListDto>> GetTrendingContentsAsync(int count = 10);
    Task<IEnumerable<ContentListDto>> GetRelatedContentsAsync(int contentId, int count = 6);
    Task<ContentDetailDto> CreateContentAsync(CreateContentDto dto, string submittedByUserId);
    Task<ContentDetailDto> UpdateContentAsync(int id, UpdateContentDto dto);
    Task DeleteContentAsync(int id);
    Task PublishContentAsync(int id);
    Task UnpublishContentAsync(int id);
    Task ApproveContentAsync(int id);
    Task<bool> ToggleLikeAsync(int contentId, string userId);
    Task<bool> ToggleFavoriteAsync(int contentId, string userId);
    Task<bool> ToggleBookmarkAsync(int contentId, string userId);
    Task IncrementViewCountAsync(int contentId);
    Task<PagedResponseDto<ContentListDto>> GetUserFavoritesAsync(string userId, int page, int pageSize);
    Task<PagedResponseDto<ContentListDto>> GetUserBookmarksAsync(string userId, int page, int pageSize);
}
