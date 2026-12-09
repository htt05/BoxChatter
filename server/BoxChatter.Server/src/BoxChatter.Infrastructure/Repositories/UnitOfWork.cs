using BoxChatter.Application.Interfaces;
using BoxChatter.Domain.Exceptions;
using BoxChatter.Infrastructure.Data;
using MySqlConnector;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Infrastructure.Repositories
{
    /// <summary>
    /// Coordinates saving pending Entity Framework Core changes in a single transaction.
    /// </summary>
    public class UnitOfWork : IUnitOfWork
    {
        private readonly AppDbContext _dbContext;

        /// <summary>
        /// Initializes a new instance of the <see cref="UnitOfWork"/> class.
        /// </summary>
        /// <param name="dbContext">The application database context.</param>
        public UnitOfWork(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <inheritdoc />
        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
            {
                throw new AppException("A conflicting record already exists.", 409);
            }
        }

        private static bool IsUniqueConstraintViolation(DbUpdateException exception)
        {
            return exception.InnerException is MySqlException mySqlEx
                && mySqlEx.Number == (int)MySqlErrorCode.DuplicateKeyEntry;
        }
    }
}
