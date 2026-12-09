using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Product
{
    public class ProductReviewsSummaryDto
    {
        public double AverageRating { get; set; }
        public int TotalReviews { get; set; }
        public bool CanCurrentUserReview { get; set; }
        public List<ProductReviewDto> Reviews { get; set; } = new();
    }

}
