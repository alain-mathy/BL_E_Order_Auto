using BL_E_Order_Auto.Shared.DTOs.Product;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.Interfaces
{
    public interface IWishlistService
    {
        Task<IEnumerable<ProductDto>> GetMyWishlistProductsAsync();
        Task<HashSet<int>> GetMyWishlistProductIdsAsync();
        Task<bool> ToggleProductAsync(int productId);
        Task<bool> RemoveProductAsync(int productId);
    }
}
