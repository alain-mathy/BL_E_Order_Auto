using BL_E_Order_Auto.Shared.DTOs.Product;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.Interfaces
{
    public interface IReviewService
    {
        Task<ProductReviewsSummaryDto> GetProductReviewsAsync(int productId);
        Task<ProductReviewDto?> SubmitReviewAsync(CreateProductReviewDto dto);
        Task<bool> DeleteReviewAsync(int reviewId);
    }
}
