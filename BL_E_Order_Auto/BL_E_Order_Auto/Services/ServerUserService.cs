using BL_E_Order_Auto.Data;
using BL_E_Order_Auto.Security;
using BL_E_Order_Auto.Shared.DTOs.User;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BL_E_Order_Auto.Services
{
    public class ServerUserService : IUserService
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ServerUserService(
            AppDbContext context,
            IPasswordHasher passwordHasher,
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _httpContextAccessor = httpContextAccessor;
        }

        private ClaimsPrincipal? CurrentUser => _httpContextAccessor.HttpContext?.User;

        private bool IsAdmin() => CurrentUser?.IsInRole("Admin") == true;

        private bool CanAccessOrModifyUser(int targetUserId)
        {
            if (CurrentUser?.Identity?.IsAuthenticated != true)
                return false;

            if (IsAdmin())
                return true;

            var currentUserIdClaim = CurrentUser.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(currentUserIdClaim, out int currentUserId) && currentUserId == targetUserId;
        }

        public async Task<IEnumerable<UserDto>> GetAllAsync()
        {
            if (!IsAdmin())
                throw new UnauthorizedAccessException("Admin privileges are required.");

            return await _context.Users
                .AsNoTracking()
                .Include(u => u.Role)
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Email = u.Email,
                    DateOfBirth = u.DateOfBirth,
                    Street = u.Street,
                    HouseNumber = u.HouseNumber,
                    PostalCode = u.PostalCode,
                    City = u.City,
                    RoleName = u.Role.Name,
                    CreatedAt = u.CreatedAt,
                    LastLogin = u.LastLogin,
                    IsDeleted = u.IsDeleted
                })
                .ToListAsync();
        }

        public async Task<UserDto?> GetByIdAsync(int id)
        {
            if (!IsAdmin())
                throw new UnauthorizedAccessException("Admin privileges are required.");

            return await _context.Users
                .AsNoTracking()
                .Include(u => u.Role)
                .Where(u => u.Id == id)
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Email = u.Email,
                    DateOfBirth = u.DateOfBirth,
                    Street = u.Street,
                    HouseNumber = u.HouseNumber,
                    PostalCode = u.PostalCode,
                    City = u.City,
                    RoleName = u.Role.Name,
                    CreatedAt = u.CreatedAt,
                    LastLogin = u.LastLogin
                })
                .FirstOrDefaultAsync();
        }

        public async Task<UserDto?> GetByEmailAsync(string email)
        {
            if (!IsAdmin())
                throw new UnauthorizedAccessException("Admin privileges are required.");

            return await _context.Users
                .AsNoTracking()
                .Include(u => u.Role)
                .Where(u => u.Email == email)
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Email = u.Email,
                    DateOfBirth = u.DateOfBirth,
                    Street = u.Street,
                    HouseNumber = u.HouseNumber,
                    PostalCode = u.PostalCode,
                    City = u.City,
                    RoleName = u.Role.Name,
                    CreatedAt = u.CreatedAt,
                    LastLogin = u.LastLogin
                })
                .FirstOrDefaultAsync();
        }

        public async Task<bool> UpdateAsync(int id, UpdateUserDto dto)
        {
            if (!CanAccessOrModifyUser(id))
                throw new UnauthorizedAccessException("You are not authorized to update this user.");

            var user = await _context.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
                return false;

            // Check if the new email is already taken by another user
            bool emailExists = await _context.Users
                .AnyAsync(u => u.Email == dto.Email && u.Id != id);
            if (emailExists)
                return false;

            user.FirstName = dto.FirstName;
            user.LastName = dto.LastName;
            user.Email = dto.Email;
            user.DateOfBirth = dto.DateOfBirth;
            user.Street = dto.Street;
            user.HouseNumber = dto.HouseNumber;
            user.PostalCode = dto.PostalCode;
            user.City = dto.City;

            await _context.SaveChangesAsync();

            // Refresh the authentication cookie if the current user updated their own profile
            var httpContext = _httpContextAccessor.HttpContext;
            var currentUserIdClaim = CurrentUser?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (httpContext != null
                && !httpContext.Response.HasStarted
                && int.TryParse(currentUserIdClaim, out int currentUserId)
                && currentUserId == user.Id)
            {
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
            }
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            if (!CanAccessOrModifyUser(id))
                throw new UnauthorizedAccessException("You are not authorized to delete this user.");

            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return false;

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ChangePasswordAsync(int id, ChangePasswordDto dto)
        {
            if (!CanAccessOrModifyUser(id))
                throw new UnauthorizedAccessException("You are not authorized to change this password.");

            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return false;

            if (!_passwordHasher.VerifyPassword(dto.CurrentPassword, user.PasswordHash))
                return false;

            user.PasswordHash = _passwordHasher.HashPassword(dto.NewPassword);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ResetPasswordAsync(ResetPasswordDto dto)
        {
            string normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail && !u.IsDeleted);

            if (user == null)
                return false;

            // Use your existing password hashing helper here
            user.PasswordHash = _passwordHasher.HashPassword(dto.NewPassword);
            user.IsEmailConfirmed = true;
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<UserDto?> GetCurrentProfileAsync()
        {
            var userIdClaim = CurrentUser?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int currentUserId))
                return null;

            return await _context.Users
                .AsNoTracking()
                .Include(u => u.Role)
                .Where(u => u.Id == currentUserId)
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Email = u.Email,
                    DateOfBirth = u.DateOfBirth,
                    Street = u.Street,
                    HouseNumber = u.HouseNumber,
                    PostalCode = u.PostalCode,
                    City = u.City,
                    RoleName = u.Role.Name,
                    CreatedAt = u.CreatedAt,
                    LastLogin = u.LastLogin
                })
                .FirstOrDefaultAsync();
        }

    }
}
