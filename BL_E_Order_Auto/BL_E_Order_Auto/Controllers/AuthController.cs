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
    }
}
