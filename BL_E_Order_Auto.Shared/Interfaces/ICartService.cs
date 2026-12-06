using BL_E_Order_Auto.Shared.DTOs.Cart;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.Interfaces
{
    public interface ICartService
    {
        int CurrentItemCount { get; }
        event Action? OnCartUpdated;

        Task<CartDto> GetCurrentCartAsync();
        Task<bool> AddItemAsync(AddToCartDto dto);
        Task<bool> UpdateItemQuantityAsync(int cartItemId, int quantity);
        Task<bool> RemoveItemAsync(int cartItemId);
        Task<bool> ClearCartAsync();
    }
}
