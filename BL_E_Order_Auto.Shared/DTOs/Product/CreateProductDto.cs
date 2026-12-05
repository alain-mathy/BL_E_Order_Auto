using BL_E_Order_Auto.Shared.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Product
{
    public class CreateProductDto
    {
        [Required(ErrorMessage = "Product name is required.")]
        [MaxLength(150, ErrorMessage = "Product name cannot exceed 150 characters.")]
        public string Name { get; set; } = string.Empty;

        [MaxLength(100, ErrorMessage = "Brand cannot exceed 100 characters.")]
        public string? Brand { get; set; }

        [MaxLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
        public string? Description { get; set; }

        [MaxLength(255, ErrorMessage = "Image URL cannot exceed 255 characters.")]
        public string? ImageUrl { get; set; }

        public NutriScore NutriScore { get; set; } = NutriScore.None;

        [Range(0, 100, ErrorMessage = "VAT rate must be between 0 and 100.")]
        public decimal VatRate { get; set; } = 6.00m;

        // Unit option
        public bool IsSoldByUnit { get; set; } = true;

        [Range(0.01, 99999.99, ErrorMessage = "Unit price must be greater than 0.")]
        public decimal UnitPrice { get; set; }

        [Required(ErrorMessage = "Unit label is required.")]
        [MaxLength(50, ErrorMessage = "Unit label cannot exceed 50 characters.")]
        public string UnitLabel { get; set; } = "piece";

        // Pack option
        public bool HasPackOption { get; set; }

        [Range(2, 1000, ErrorMessage = "Pack quantity must be at least 2.")]
        public int? PackQuantity { get; set; }

        [Range(0.01, 99999.99, ErrorMessage = "Pack price must be greater than 0.")]
        public decimal? PackPrice { get; set; }

        [MaxLength(50, ErrorMessage = "Pack label cannot exceed 50 characters.")]
        public string? PackLabel { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Pack stock quantity cannot be negative.")]
        public int? PackStockQuantity { get; set; }


        [Range(0, int.MaxValue, ErrorMessage = "Stock quantity cannot be negative.")]
        public int StockQuantity { get; set; }

        public bool IsAvailable { get; set; } = true;

        [Required(ErrorMessage = "Category is required.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid category.")]
        public int CategoryId { get; set; }
    }
}
