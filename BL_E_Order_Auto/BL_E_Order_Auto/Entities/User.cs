using BL_E_Order_Auto.Shared.Enums;

namespace BL_E_Order_Auto.Entities
{
    /// <summary>
    /// Represents a user account within the system.
    /// </summary>
    public class User
    {
        /// <summary>
        /// Gets or sets the unique identifier for the user.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the gender of the user.
        /// </summary>
        public Gender Gender { get; set; } = Gender.None;

        /// <summary>
        /// Gets or sets the user's first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the user's last name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the unique email address used for login.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the hashed password (which includes the embedded salt).
        /// </summary>
        public string PasswordHash { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the user's date of birth.
        /// </summary>
        public DateOnly? DateOfBirth { get; set; }

        /// <summary>
        /// Gets or sets the year of the last birthday email.
        /// </summary>
        public int? LastBirthdayEmailYear { get; set; }

        /// <summary>
        /// Gets or sets the street address.
        /// </summary>
        public string? Street { get; set; }

        /// <summary>
        /// Gets or sets the house or building number.
        /// </summary>
        public string? HouseNumber { get; set; }

        /// <summary>
        /// Gets or sets the postal code.
        /// </summary>
        public string? PostalCode { get; set; }

        /// <summary>
        /// Gets or sets the city name.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the UTC date and time when the user record was created.
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the UTC date and time when the user record was last updated.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Gets or sets the UTC date and time of the user's last successful login.
        /// </summary>
        public DateTime? LastLogin { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user account is soft-deleted.
        /// </summary>
        public bool IsDeleted { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether the user's email address has been verified.
        /// </summary>
        public bool IsEmailConfirmed { get; set; } = false;

        /// <summary>
        /// Gets or sets the 6-digit verification code sent by email.
        /// </summary>
        public string? VerificationCode { get; set; }

        /// <summary>
        /// Gets or sets the UTC expiration date and time for the verification code.
        /// </summary>
        public DateTime? VerificationCodeExpiresAt { get; set; }


        /// <summary>
        /// Gets or sets the identifier of the associated role.
        /// </summary>
        public int RoleId { get; set; }

        /// <summary>
        /// Gets or sets the navigation property for the user's role.
        /// </summary>
        public Role Role { get; set; } = default!;
    }
}
