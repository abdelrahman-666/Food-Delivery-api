using Talabat.Api.Dtos.Admin;

namespace Talabat.Api.Services;

public interface IStatsService
{
    Task<RevenueStatsResponse> GetRevenueStatsAsync();
}
