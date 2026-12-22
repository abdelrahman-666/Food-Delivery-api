using Talabat.Api.Dtos.Users;
using Talabat.Api.Helpers;

namespace Talabat.Api.Services;

public interface IUserService
{
    Task<UserProfileResponse> GetMeAsync();
    Task<UserProfileResponse> UpdateMeAsync(UpdateProfileRequest request);
    Task<ChangePasswordResponse> ChangePasswordAsync(ChangePasswordRequest request);
    Task<PagedResult<UserProfileResponse>> GetOwnersAsync(int? page, int? pageSize);
    Task<UserProfileResponse> CreateOwnerAsync(CreateOwnerRequest request);
}