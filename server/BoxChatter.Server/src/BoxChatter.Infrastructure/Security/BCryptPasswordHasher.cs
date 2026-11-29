using BoxChatter.Application.Interfaces;

namespace BoxChatter.Infrastructure.Security
{
    /// <summary>
    /// BCrypt-based implementation of <see cref="IPasswordHasher"/>.
    /// </summary>
    public class BCryptPasswordHasher : IPasswordHasher
    {
        private const int WorkFactor = 11;

        /// <inheritdoc />
        public string Hash(string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password, workFactor: WorkFactor);
        }

        /// <inheritdoc />
        public bool Verify(string password, string passwordHash)
        {
            return BCrypt.Net.BCrypt.Verify(password, passwordHash);
        }
    }
}
