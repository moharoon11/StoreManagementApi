using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NLog;
using StoreManagement.Api.Dtos;
using StoreManagement.Api.Helpers;
using StoreManagement.Api.Repositories;
using StoreManagement.Api.Services;

namespace StoreManagement.Api.Controllers
{
    [Authorize]
    [Route("api/dashboard")]
    public class DashboardController : BaseApiController
    {
        private static readonly Logger Logger = LogManager.GetLogger("DashboardController");
        private readonly IDashboardRepository _dashboardRepository;
        private readonly IReadCacheService _readCache;

        public DashboardController(IDashboardRepository dashboardRepository, IReadCacheService readCache)
        {
            _dashboardRepository = dashboardRepository;
            _readCache = readCache;
        }

        [HttpGet]
        public async Task<IActionResult> GetDashboard()
        {
            Logger.Debug("GetDashboard started.");
            var summary = await _readCache.GetOrCreateAsync(
                CurrentUserId, $"dashboard:{CurrentUserId}", TimeSpan.FromSeconds(45),
                () => _dashboardRepository.GetDashboardSummaryAsync(CurrentUserId));
            return Ok(ApiResponse<DashboardSummaryDto>.SuccessResult(summary, "Dashboard statistics retrieved."));
        }
    }
}
