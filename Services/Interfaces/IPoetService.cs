using RekhtaBalochi.DTOs.Common;
using RekhtaBalochi.DTOs.Poet;

namespace RekhtaBalochi.Services.Interfaces;

public interface IPoetService
{
    Task<PagedResponseDto<PoetListDto>> GetPoetsAsync(PoetFilterParams filter);
    Task<PoetDetailDto> GetPoetBySlugAsync(string slug, string? currentUserId = null);
    Task<IEnumerable<PoetListDto>> GetFeaturedPoetsAsync(int count = 10);
    Task<PoetDetailDto> CreatePoetAsync(CreatePoetDto dto);
    Task<PoetDetailDto> UpdatePoetAsync(int id, UpdatePoetDto dto);
    Task DeletePoetAsync(int id);
    Task<bool> FollowPoetAsync(int poetId, string userId);
    Task<bool> UnfollowPoetAsync(int poetId, string userId);
    Task IncrementViewCountAsync(int poetId);
}
