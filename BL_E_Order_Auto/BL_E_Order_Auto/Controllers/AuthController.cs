using BL_E_Order_Auto.Shared.DTOs.Auth;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BL_E_Order_Auto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        /// <summary>
        /// Initializes a new instance of the <see cref="AuthController"/> class.
        /// </summary>
        /// <param name="authService">The business logic authentication service contract.</param>
        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>
        /// Authenticates a user credentials and establishes a secure server cookie session.
        /// </summary>
        /// <param name="loginDto">The login credentials payload.</param>
        /// <returns>An HTTP 200 OK status on success; otherwise, HTTP 401 Unauthorized.</returns>
        [HttpPost("login")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
        {
            bool isSuccess = await _authService.LoginAsync(loginDto);

            if (!isSuccess)
            {
                return Unauthorized("Invalid credentials");
            }

            return Ok();
        }

        /// <summary>
        /// Registers a new customer user account within the system.
        /// </summary>
        /// <param name="registerDto">The registration detailed payload.</param>
        /// <returns>An HTTP 200 OK status on success; otherwise, HTTP 400 BadRequest.</returns>
        [HttpPost("register")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Register([FromBody] RegisterDto registerDto)
        {
            bool isSuccess = await _authService.RegisterAsync(registerDto);

            if (!isSuccess)
            {
                return BadRequest("Registration failed");
            }

            return Ok();
        }

        /// <summary>
        /// Destroys the active cookie session and logs out the current user.
        /// </summary>
        /// <returns>An HTTP 200 OK confirmation status.</returns>
        [HttpPost("logout")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> Logout()
        {
            await _authService.LogoutAsync();
            return Ok();
        }

        /// <summary>
        /// Sends a verification code.
        /// </summary>
        /// <param name="dto">The details required to send the verification code.</param>
        /// <returns>An action result indicating whether the verification code was sent. Returns 200 OK if successful; otherwise,
        /// returns 400 Bad Request.</returns>
        [HttpPost("send-code")]
        public async Task<IActionResult> SendVerificationCode([FromBody] SendVerificationCodeDto dto)
        {
            bool sent = await _authService.SendVerificationCodeAsync(dto);
            return sent ? Ok() : BadRequest("Unable to send verification code.");
        }

        /// <summary>
        /// Verifies an email registration code.
        /// </summary>
        /// <param name="dto">The verification code to validate.</param>
        /// <returns>An <see cref="OkResult"/> if the code is valid; otherwise, a <see cref="BadRequestObjectResult"/>.</returns>
        [HttpPost("verify-email")]
        public async Task<IActionResult> VerifyEmail([FromBody] VerifyCodeDto dto)
        {
            bool verified = await _authService.VerifyRegistrationCodeAsync(dto);
            return verified ? Ok() : BadRequest("Invalid or expired verification code.");
        }

        /// <summary>
        /// Verifies a password reset code.
        /// </summary>
        /// <param name="dto">The verification code to validate.</param>
        /// <returns>An <see cref="OkResult"/> if the code is valid; otherwise, a <see cref="BadRequestObjectResult"/>.</returns>
        [HttpPost("verify-reset-code")]
        public async Task<IActionResult> VerifyResetCode([FromBody] VerifyCodeDto dto)
        {
            bool verified = await _authService.VerifyResetPasswordCodeAsync(dto);
            return verified ? Ok() : BadRequest("Invalid or expired verification code.");
        }

    }
}
