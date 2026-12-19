using BoxChatter.Application.Interfaces;
using BoxChatter.Domain.Entities;
using BoxChatter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Infrastructure.Repositories
{
    /// <summary>
    /// Repository implementation for <see cref="Call"/> persistence and lookup.
    /// </summary>
    public class CallRepository : GenericRepository<Call>, ICallRepository
    {
        private readonly AppDbContext _dbContext;

        /// <summary>
        /// Initializes a new instance of the <see cref="CallRepository"/> class.
        /// </summary>
        /// <param name="dbContext">The application database context.</param>
        public CallRepository(AppDbContext dbContext)
            : base(dbContext)
        {
            _dbContext = dbContext;
        }

        /// <inheritdoc />
        public async Task<Call?> GetByIdWithUsersAsync(Guid callId, CancellationToken cancellationToken = default)
        {
            return await _dbContext.Calls
                .Include(c => c.Caller)
                .Include(c => c.Callee)
                .FirstOrDefaultAsync(c => c.Id == callId, cancellationToken);
        }
    }
}
