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

        /// <summary>
        /// Sends a verification code using the specified details.  
        /// </summary>
        /// <param name="dto">The details required to send the verification code.</param>
        /// <returns>A task representing the asynchronous operation. The result is true if the verification code was sent
        /// successfully; otherwise, false.</returns>
        Task<bool> SendVerificationCodeAsync(SendVerificationCodeDto dto);

        /// <summary>
        /// Verifies a registration code asynchronously.
        /// </summary>
        /// <param name="dto">The registration code verification details.</param>
        /// <returns>A task whose result is <c>true</c> if the registration code is valid; otherwise, <c>false</c>.</returns>
        Task<bool> VerifyRegistrationCodeAsync(VerifyCodeDto dto);

        /// <summary>
        /// Verifies whether the password reset code is valid.
        /// </summary>
        /// <param name="dto">The verification code details.</param>
        /// <returns><see langword="true"/> when the password reset code is valid; otherwise, <see langword="false"/>.</returns>
        Task<bool> VerifyResetPasswordCodeAsync(VerifyCodeDto dto);

    }
}
