using BL_E_Order_Auto.Data;
using BL_E_Order_Auto.Entities;
using BL_E_Order_Auto.Security;
using BL_E_Order_Auto.Shared.DTOs.Auth;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BL_E_Order_Auto.Services
{
    /// <summary>
    /// Server-side implementation of the authentication service handling database validation and cookie issuance.
    /// </summary>
    public class ServerAuthService : IAuthService
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IEmailService _emailService;

        public ServerAuthService(
            AppDbContext context,
            IPasswordHasher passwordHasher,
            IHttpContextAccessor httpContextAccessor,
            IEmailService emailService)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _httpContextAccessor = httpContextAccessor;
            _emailService = emailService;
        }

        public async Task<bool> LoginAsync(LoginDto loginDto)
        {
            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email == loginDto.Email);

            if (user == null || !_passwordHasher.VerifyPassword(loginDto.Password, user.PasswordHash))
            {
                return false;
            }

            if (!user.IsEmailConfirmed) return false;

            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null)
            {
                return false;
            }

            var displayName = !string.IsNullOrWhiteSpace(user.FirstName) && !string.IsNullOrWhiteSpace(user.LastName)
                ? $"{user.FirstName} {user.LastName}"
                : user.Email;

                        var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, displayName),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.GivenName, user.FirstName),
                new(ClaimTypes.Surname, user.LastName),
                new(ClaimTypes.Role, user.Role.Name)
            };

            var claimsIdentity = new ClaimsIdentity(claims, "CustomAuthType", ClaimTypes.Name, ClaimTypes.Role);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            };

            await httpContext.SignInAsync("CustomAuthType", new ClaimsPrincipal(claimsIdentity), authProperties);

            // Update the last login timestamp
            user.LastLogin = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<bool> RegisterAsync(RegisterDto registerDto)
        {
            bool emailExists = await _context.Users.AnyAsync(u => u.Email == registerDto.Email);
            if (emailExists)
            {
                return false;
            }

            // Default role for new online registrations is Customer (Id = 2)
            var customerRole = await _context.Roles.FindAsync(2);
            if (customerRole == null)
            {
                return false;
            }

            string hashedPassword = _passwordHasher.HashPassword(registerDto.Password);

            var newUser = new User
            {
                Gender = registerDto.Gender,
                FirstName = registerDto.FirstName,
                LastName = registerDto.LastName,
                Email = registerDto.Email,
                PasswordHash = hashedPassword,
                DateOfBirth = registerDto.DateOfBirth,
                Street = registerDto.Street,
                HouseNumber = registerDto.HouseNumber,
                PostalCode = registerDto.PostalCode,
                City = registerDto.City,
                RoleId = customerRole.Id,
                IsEmailConfirmed = false
            };

            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();
            await SendVerificationCodeAsync(new SendVerificationCodeDto { Email = newUser.Email, Purpose = "Register" });

            return true;
        }

        public async Task LogoutAsync()
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext != null)
            {
                await httpContext.SignOutAsync("CustomAuthType");
            }
        }

        private static string GenerateSixDigitCode()
        {
            return Random.Shared.Next(100000, 999999).ToString();
        }

        public async Task<bool> SendVerificationCodeAsync(SendVerificationCodeDto dto)
        {
            string normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail && !u.IsDeleted);

            if (user == null)
                return false;

            string code = GenerateSixDigitCode();
            user.VerificationCode = code;
            user.VerificationCodeExpiresAt = DateTime.UtcNow.AddMinutes(15);
            await _context.SaveChangesAsync();

            bool isReset = dto.Purpose.Equals("ResetPassword", StringComparison.OrdinalIgnoreCase);
            string subject = isReset
                ? "Collect & Go - Password Reset Verification Code"
                : "Collect & Go - Verify Your Email Address";

            string title = isReset ? "Reset Your Password" : "Confirm Your Email Address";
            string description = isReset
                ? "Use the 6-digit security code below to verify your identity and reset your password."
                : "Welcome to Collect & Go! Enter the 6-digit verification code below to activate your account.";

            string htmlBody = $@"
        <div style='font-family: Arial, sans-serif; color: #333; max-width: 520px; margin: auto;'>
            <h2 style='color: #0d6efd;'>{title}</h2>
            <p>Hello {user.FirstName},</p>
            <p>{description}</p>
            <div style='background-color: #f8f9fa; border: 1px solid #dee2e6; border-radius: 8px; padding: 20px; text-align: center; margin: 24px 0;'>
                <span style='font-size: 32px; font-weight: bold; letter-spacing: 8px; color: #0d6efd;'>{code}</span>
            </div>
            <p style='font-size: 13px; color: #6c757d;'>This code will expire in <strong>15 minutes</strong>. If you did not request this, please ignore this email.</p>
        </div>";

            await _emailService.SendEmailWithAttachmentAsync(
                user.Email,
                $"{user.FirstName} {user.LastName}",
                subject,
                htmlBody);

            return true;
        }

        public async Task<bool> VerifyRegistrationCodeAsync(VerifyCodeDto dto)
        {
            string normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail && !u.IsDeleted);

            if (user == null
                || user.VerificationCode != dto.Code
                || !user.VerificationCodeExpiresAt.HasValue
                || user.VerificationCodeExpiresAt.Value < DateTime.UtcNow)
            {
                return false;
            }

            user.IsEmailConfirmed = true;
            user.VerificationCode = null;
            user.VerificationCodeExpiresAt = null;
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> VerifyResetPasswordCodeAsync(VerifyCodeDto dto)
        {
            string normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail && !u.IsDeleted);

            if (user == null
                || user.VerificationCode != dto.Code
                || !user.VerificationCodeExpiresAt.HasValue
                || user.VerificationCodeExpiresAt.Value < DateTime.UtcNow)
            {
                return false;
            }

            // Clear the used code so it cannot be replayed
            user.VerificationCode = null;
            user.VerificationCodeExpiresAt = null;
            await _context.SaveChangesAsync();

            return true;
        }

    }
}

