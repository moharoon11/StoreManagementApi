using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NLog;
using StoreManagement.Api.Dtos;
using StoreManagement.Api.Helpers;
using StoreManagement.Api.Models;
using StoreManagement.Api.Repositories;
using StoreManagement.Api.Services;

namespace StoreManagement.Api.Controllers
{
    [Authorize]
    [Route("api/billing")]
    public class BillingController : BaseApiController
    {
        private static readonly Logger Logger = LogManager.GetLogger("BillingController");
        private readonly IBillingRepository _billingRepository;
        private readonly IReadCacheService _readCache;

        public BillingController(IBillingRepository billingRepository, IReadCacheService readCache)
        {
            _billingRepository = billingRepository;
            _readCache = readCache;
        }

        [HttpPost("checkout")]
        public async Task<IActionResult> Checkout([FromBody] CheckoutRequestDto request)
        {
            Logger.Debug("Checkout started.");
            if (!ModelState.IsValid ||
                string.IsNullOrWhiteSpace(request.CustomerMobileNumber) ||
                request.Items == null ||
                !request.Items.Any())
            {
                return BadRequest(ApiResponse.ErrorResult(
                    "Provide a customer mobile number and at least one product."));
            }

            var invoice = await _billingRepository.ProcessCheckoutAsync(CurrentUserId, request);
            _readCache.RemoveForUser(CurrentUserId);
            return Ok(ApiResponse<CheckoutResponseDto>.SuccessResult(
                CheckoutResponseDto.FromInvoice(invoice),
                "Checkout completed and invoice generated successfully."));
        }

        [HttpPost("manual-checkout")]
        public async Task<IActionResult> ManualCheckout([FromBody] ManualCheckoutRequestDto request)
        {
            Logger.Debug("Manual Checkout started.");
            if (!ModelState.IsValid ||
                string.IsNullOrWhiteSpace(request.CustomerMobileNumber) ||
                request.Items == null ||
                !request.Items.Any())
            {
                return BadRequest(ApiResponse.ErrorResult(
                    "Provide a customer mobile number and at least one item."));
            }

            var invoice = await _billingRepository.ProcessManualCheckoutAsync(CurrentUserId, request);
            _readCache.RemoveForUser(CurrentUserId);
            return Ok(ApiResponse<CheckoutResponseDto>.SuccessResult(
                CheckoutResponseDto.FromInvoice(invoice),
                "Manual checkout completed and invoice generated successfully."));
        }
    }
}
