using BL_E_Order_Auto.Shared.DTOs.User;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.Interfaces
{
    public interface IUserService
    {
        // Admin-only operations
        Task<IEnumerable<UserDto>> GetAllAsync();
        Task<UserDto?> GetByIdAsync(int id);
        Task<UserDto?> GetByEmailAsync(string email);

        // Authenticated user operations
        Task<bool> UpdateAsync(int id, UpdateUserDto dto);
        Task<bool> DeleteAsync(int id);
        Task<bool> ChangePasswordAsync(int id, ChangePasswordDto dto);
        Task<bool> ResetPasswordAsync(ResetPasswordDto dto);
        Task<UserDto?> GetCurrentProfileAsync();
    }
}
