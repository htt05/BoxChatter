using BoxChatter.Application.Interfaces;
using BoxChatter.Infrastructure.Data;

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
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
