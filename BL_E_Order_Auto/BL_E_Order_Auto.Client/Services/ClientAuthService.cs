using BL_E_Order_Auto.Shared.DTOs.Auth;
using BL_E_Order_Auto.Shared.Interfaces;
using System.Net.Http.Json;

namespace BL_E_Order_Auto.Client.Services
{
    /// <summary>
    /// Client-side implementation of the authentication service making HTTP REST calls to the server API endpoints.
    /// </summary>
    public class ClientAuthService : IAuthService
    {
        private readonly HttpClient _httpClient;

        /// <summary>
        /// Initializes a new instance of the <see cref="ClientAuthService"/> class.
        /// </summary>
        /// <param name="httpClient">The HTTP client used to interact with the backend API.</param>
        public ClientAuthService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<bool> LoginAsync(LoginDto loginDto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/auth/login", loginDto);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> RegisterAsync(RegisterDto registerDto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/auth/register", registerDto);
            return response.IsSuccessStatusCode;
        }

        public async Task LogoutAsync()
        {
            await _httpClient.PostAsync("api/auth/logout", null);
        }

        public async Task<bool> SendVerificationCodeAsync(SendVerificationCodeDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/auth/send-code", dto);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> VerifyRegistrationCodeAsync(VerifyCodeDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/auth/verify-email", dto);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> VerifyResetPasswordCodeAsync(VerifyCodeDto dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/auth/verify-reset-code", dto);
            return response.IsSuccessStatusCode;
        }

    }
}
