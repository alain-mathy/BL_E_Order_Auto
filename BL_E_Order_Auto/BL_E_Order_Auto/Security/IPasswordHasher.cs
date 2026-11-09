namespace BL_E_Order_Auto.Security
{
    /// <summary>
    /// Defines methods for hashing and verifying user passwords.
    /// </summary>
    public interface IPasswordHasher
    {
        /// <summary>
        /// Hashes a plain-text password.
        /// </summary>
        /// <param name="password">The plain-text password to hash.</param>
        /// <returns>A secure, combined string containing the salt and the password hash.</returns>
        string HashPassword(string password);

        /// <summary>
        /// Verifies a plain-text password against a combined stored hash string.
        /// </summary>
        /// <param name="password">The plain-text password to verify.</param>
        /// <param name="storedHash">The combined stored salt and hash string.</param>
        /// <returns>True if the password matches; otherwise, false.</returns>
        bool VerifyPassword(string password, string storedHash);
    }
}
