using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Promotion
{
    public class CreatePromotionDto
    {
        [Required(ErrorMessage = "Promotion title is required.")]
        [MaxLength(100, ErrorMessage = "Title cannot exceed 100 characters.")]
        public string Title { get; set; } = string.Empty;

        [Range(1, 99, ErrorMessage = "Discount percentage must be between 1% and 99%.")]
        public decimal DiscountPercentage { get; set; }

        [Required(ErrorMessage = "Start date is required.")]
        public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;

        [Required(ErrorMessage = "End date is required.")]
        public DateTime EndDate { get; set; } = DateTime.UtcNow.Date.AddDays(7);

        public bool IsActive { get; set; } = true;

        [Required(ErrorMessage = "Product is required.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid product.")]
        public int ProductId { get; set; }
    }
}
