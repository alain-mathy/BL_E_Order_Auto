using BL_E_Order_Auto.Shared.DTOs.Auth;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.Interfaces
{
    /// <summary>
    /// Defines the core contract for authentication operations across the application.
    /// </summary>
    public interface IAuthService
    {
        /// <summary>
        /// Authenticates a user based on login credentials.
        /// </summary>
        /// <param name="loginDto">The user login credentials.</param>
        /// <returns>A task representing the operation, returning true if authentication succeeded; otherwise, false.</returns>
        Task<bool> LoginAsync(LoginDto loginDto);

        /// <summary>
        /// Registers a new user account into the system.
        /// </summary>
        /// <param name="registerDto">The user registration details.</param>
        /// <returns>A task representing the operation, returning true if registration succeeded; otherwise, false.</returns>
        Task<bool> RegisterAsync(RegisterDto registerDto);

        /// <summary>
        /// Signs out the currently authenticated user session.
        /// </summary>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task LogoutAsync();
    }
}
