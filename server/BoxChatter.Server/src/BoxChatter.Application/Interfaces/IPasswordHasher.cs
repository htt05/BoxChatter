namespace BoxChatter.Application.Interfaces
{
    /// <summary>
    /// Defines password hashing and verification operations.
    /// </summary>
    public interface IPasswordHasher
    {
        /// <summary>
        /// Computes a salted hash for the specified plaintext password.
        /// </summary>
        /// <param name="password">The plaintext password to hash.</param>
        /// <returns>The hashed password string.</returns>
        string Hash(string password);

        /// <summary>
        /// Verifies that a plaintext password matches the stored hash.
        /// </summary>
        /// <param name="password">The plaintext password to verify.</param>
        /// <param name="passwordHash">The stored password hash.</param>
        /// <returns><c>true</c> if the password matches; otherwise, <c>false</c>.</returns>
        bool Verify(string password, string passwordHash);
    }
}
