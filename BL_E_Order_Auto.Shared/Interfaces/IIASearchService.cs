using BL_E_Order_Auto.Shared.DTOs.Product;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.Interfaces
{
    public interface IAISearchService
    {
        Task<IEnumerable<ProductDto>> SearchProductsWithAiAsync(string query);
    }
}
