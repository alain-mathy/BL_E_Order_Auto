using BL_E_Order_Auto.Shared.DTOs.Product;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.Interfaces
{
    public interface IProductService
    {
        Task<IEnumerable<ProductDto>> GetAllAsync(int? categoryId = null, bool onlyAvailable = false, bool onlyPromotions = false);
        Task<ProductDto?> GetByIdAsync(int id);
        Task<ProductDto?> CreateAsync(CreateProductDto dto);
        Task<bool> UpdateAsync(int id, UpdateProductDto dto);
        Task<bool> DeleteAsync(int id);
    }
}
