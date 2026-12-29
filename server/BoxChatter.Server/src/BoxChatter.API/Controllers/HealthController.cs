using BoxChatter.Application.Models.Responses;
using BoxChatter.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;

namespace BoxChatter.API.Controllers
{
    /// <summary>
    /// Exposes system and database health check endpoints.
    /// </summary>
    [ApiController]
    [Route("[controller]")]
    public class HealthController : ControllerBase
    {
        private readonly AppDbContext _dbContext;
        private readonly IHostEnvironment _environment;
        private readonly ILogger<HealthController> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="HealthController"/> class.
        /// </summary>
        /// <param name="dbContext">The application database context.</param>
        /// <param name="environment">The hosting environment metadata.</param>
        /// <param name="logger">The logger instance.</param>
        public HealthController(
            AppDbContext dbContext,
            IHostEnvironment environment,
            ILogger<HealthController> logger)
        {
            _dbContext = dbContext;
            _environment = environment;
            _logger = logger;
        }

        /// <summary>
        /// Lightweight liveness probe that does not wake or query the database.
        /// </summary>
        [HttpGet("live")]
        [HttpHead("live")]
        [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status200OK)]
        public IActionResult GetLiveness()
        {
            return Ok(new HealthResponse
            {
                Status = "Healthy",
                Database = "Skipped",
                Environment = _environment.EnvironmentName,
                TimestampUtc = DateTime.UtcNow
            });
        }

        /// <summary>
        /// Checks API availability and MySQL database connectivity.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// <c>200 OK</c> when the database is reachable; otherwise, <c>503 Service Unavailable</c>.
        /// </returns>
        [HttpGet]
        [HttpHead]
        [HttpGet("ready")]
        [HttpHead("ready")]
        [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status503ServiceUnavailable)]
        public async Task<IActionResult> GetHealth(CancellationToken cancellationToken)
        {
            var isDatabaseConnected = false;

            using var probeCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            probeCts.CancelAfter(TimeSpan.FromSeconds(5));

            try
            {
                isDatabaseConnected = await _dbContext.Database.CanConnectAsync(probeCts.Token);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Database health check failed while probing MySQL connectivity.");
            }

            var response = new HealthResponse
            {
                Status = isDatabaseConnected ? "Healthy" : "Unhealthy",
                Database = isDatabaseConnected ? "Connected" : "Disconnected",
                Environment = _environment.EnvironmentName,
                TimestampUtc = DateTime.UtcNow
            };

            if (!isDatabaseConnected)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, response);
            }

            return Ok(response);
        }
    }
}
