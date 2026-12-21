using System.ComponentModel.DataAnnotations;
using StoreManagement.Api.Models;

namespace StoreManagement.Api.Dtos
{
    public class CheckoutItemDto
    {
        [Required]
        public int ProductId { get; set; }

        [Range(typeof(decimal), "0.001", "999999999999999.999", ErrorMessage = "Quantity must be greater than zero")]
        public decimal Quantity { get; set; }
    }

    public class CheckoutRequestDto
    {

        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Customer mobile number is required")]
        [StringLength(20, ErrorMessage = "Customer mobile number cannot exceed 20 characters")]
        [RegularExpression(@"^[0-9+\-\s()]{7,20}$", ErrorMessage = "Customer mobile number is invalid")]
        public string CustomerMobileNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Checkout items cannot be empty")]
        [MinLength(1, ErrorMessage = "At least one item is required for checkout")]
        public List<CheckoutItemDto> Items { get; set; } = new();

        public bool IsReceived { get; set; } = true;
        public decimal? AmountReceived { get; set; }

        [RegularExpression("^(AMOUNT|PERCENTAGE)$", ErrorMessage = "Discount type must be AMOUNT or PERCENTAGE")]
        public string? DiscountType { get; set; }

        [Range(typeof(decimal), "0", "999999999999999.99", ErrorMessage = "Discount value must not be negative")]
        public decimal? DiscountValue { get; set; }

        /// <summary>
        /// Optional calendar date of the sale. When omitted, checkout uses the
        /// server's current UTC date so existing clients retain their behavior.
        /// </summary>
        [DataType(DataType.Date)]
        public DateTime? InvoiceDate { get; set; }
    }

    public class ManualCheckoutItemDto
    {
        [StringLength(150, ErrorMessage = "Product name cannot exceed 150 characters")]
        public string? ProductName { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Rate must be valid")]
        public decimal Rate { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
        public int Quantity { get; set; }
    }

    public class ManualCheckoutRequestDto
    {
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Customer mobile number is required")]
        [StringLength(20, ErrorMessage = "Customer mobile number cannot exceed 20 characters")]
        [RegularExpression(@"^[0-9+\-\s()]{7,20}$", ErrorMessage = "Customer mobile number is invalid")]
        public string CustomerMobileNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Checkout items cannot be empty")]
        [MinLength(1, ErrorMessage = "At least one item is required for checkout")]
        public List<ManualCheckoutItemDto> Items { get; set; } = new();

        public bool IsReceived { get; set; } = true;
        public decimal? AmountReceived { get; set; }

        [RegularExpression("^(AMOUNT|PERCENTAGE)$", ErrorMessage = "Discount type must be AMOUNT or PERCENTAGE")]
        public string? DiscountType { get; set; }

        [Range(typeof(decimal), "0", "999999999999999.99", ErrorMessage = "Discount value must not be negative")]
        public decimal? DiscountValue { get; set; }

        [DataType(DataType.Date)]
        public DateTime? InvoiceDate { get; set; }
    }

    public class UpdateInvoiceDto
    {
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerMobileNumber { get; set; } = string.Empty;
        public bool IsReceived { get; set; }
        public decimal AmountReceived { get; set; }
    }

    /// <summary>
    /// Minimal response returned immediately after checkout. Full invoice
    /// details remain available through GET /api/invoices/{id}.
    /// </summary>
    public sealed class CheckoutResponseDto
    {
        public int Id { get; init; }
        public string InvoiceNumber { get; init; } = string.Empty;
        public decimal GrandTotal { get; init; }
        public decimal BalanceDue { get; init; }
        public List<InvoiceItem> Items { get; init; } = new();

        public static CheckoutResponseDto FromInvoice(Invoice invoice) => new()
        {
            Id = invoice.Id,
            InvoiceNumber = invoice.InvoiceNumber,
            GrandTotal = invoice.GrandTotal,
            BalanceDue = invoice.BalanceDue,
            Items = invoice.Items
        };
    }
}
