using System.Text;
using System.Text.Json;
using BoxChatter.API.Extensions;
using BoxChatter.API.Filters;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace BoxChatter.API.Controllers
{
    /// <summary>
    /// Exposes authentication, token rotation, and password management endpoints.
    /// </summary>
    [ApiController]
    [Route("api/auth")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class AuthController : ControllerBase
    {
        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };
        private readonly IAuthService _authService;
        private readonly JwtSettings _jwtSettings;
        private readonly IValidator<RegisterRequest> _registerValidator;
        private readonly IValidator<LoginRequest> _loginValidator;
        private readonly IValidator<ChangePasswordRequest> _changePasswordValidator;

        /// <summary>
        /// Initializes a new instance of the <see cref="AuthController"/> class.
        /// </summary>
        /// <param name="authService">The authentication service.</param>
        /// <param name="jwtSettings">The JWT and cookie settings.</param>
        /// <param name="registerValidator">Validator for registration requests.</param>
        /// <param name="loginValidator">Validator for login requests.</param>
        /// <param name="changePasswordValidator">Validator for password change requests.</param>
        public AuthController(
            IAuthService authService,
            IOptions<JwtSettings> jwtSettings,
            IValidator<RegisterRequest> registerValidator,
            IValidator<LoginRequest> loginValidator,
            IValidator<ChangePasswordRequest> changePasswordValidator)
        {
            _authService = authService;
            _jwtSettings = jwtSettings.Value;
            _registerValidator = registerValidator;
            _loginValidator = loginValidator;
            _changePasswordValidator = changePasswordValidator;
        }

        /// <summary>
        /// Registers a new user account and sets the refresh token cookie.
        /// </summary>
        /// <param name="request">The registration details.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The created authentication response containing the access token and user summary.</returns>
        [HttpPost("register")]
        [AllowAnonymous]
        [EnableRateLimiting(RateLimitExtensions.AuthStrictPolicy)]
        [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        public async Task<ActionResult<AuthResponse>> Register(
            [FromBody] RegisterRequest request,
            CancellationToken cancellationToken)
        {
            var validationResult = await _registerValidator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validationResult.ToDictionary()));
            }

            var ipAddress = GetClientIpAddress();
            var (response, rawRefreshToken) = await _authService.RegisterAsync(request, ipAddress, cancellationToken);

            SetRefreshTokenCookie(rawRefreshToken);
            return StatusCode(StatusCodes.Status201Created, response);
        }

        /// <summary>
        /// Authenticates a user by email or username and sets the refresh token cookie.
        /// </summary>
        /// <param name="request">The login credentials.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The authentication response containing the access token and user summary.</returns>
        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting(RateLimitExtensions.AuthStrictPolicy)]
        [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        public async Task<ActionResult<AuthResponse>> Login(
            [FromBody] LoginRequest request,
            CancellationToken cancellationToken)
        {
            var validationResult = await _loginValidator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validationResult.ToDictionary()));
            }

            var ipAddress = GetClientIpAddress();
            var (response, rawRefreshToken) = await _authService.LoginAsync(request, ipAddress, cancellationToken);

            SetRefreshTokenCookie(rawRefreshToken);
            return Ok(response);
        }

        /// <summary>
        /// Rotates the refresh token (from JSON body or HttpOnly cookie) and issues a new access token.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The refreshed authentication response.</returns>
        [HttpPost("refresh-token")]
        [AllowAnonymous]
        [RequireCsrfHeader]
        [EnableRateLimiting(RateLimitExtensions.AuthRefreshPolicy)]
        [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        public async Task<ActionResult<AuthResponse>> RefreshToken(CancellationToken cancellationToken)
        {
            var rawRefreshToken = await ResolveRefreshTokenAsync(cancellationToken);
            var ipAddress = GetClientIpAddress();

            var (response, newRawRefreshToken) = await _authService.RefreshTokenAsync(
                rawRefreshToken,
                ipAddress,
                cancellationToken);

            if (!string.IsNullOrEmpty(newRawRefreshToken))
            {
                SetRefreshTokenCookie(newRawRefreshToken);
            }

            return Ok(response);
        }

        /// <summary>
        /// Revokes the active refresh token (from JSON body or HttpOnly cookie) and clears the refresh token cookie.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>An empty 200 OK response.</returns>
        [HttpPost("logout")]
        [AllowAnonymous]
        [RequireCsrfHeader]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Logout(CancellationToken cancellationToken)
        {
            var rawRefreshToken = await ResolveRefreshTokenAsync(cancellationToken);
            var currentUserId = User.TryGetCurrentUserId();
            await _authService.LogoutAsync(rawRefreshToken, currentUserId, cancellationToken);

            DeleteRefreshTokenCookie();
            return Ok();
        }

        /// <summary>
        /// Retrieves the profile summary of the currently authenticated user.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The authenticated user's summary.</returns>
        [HttpGet("me")]
        [Authorize]
        [ProducesResponseType(typeof(UserSummaryResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<UserSummaryResponse>> GetCurrentUser(CancellationToken cancellationToken)
        {
            var userId = User.GetCurrentUserId();
            var user = await _authService.GetCurrentUserAsync(userId, cancellationToken);
            return Ok(user);
        }

        /// <summary>
        /// Changes the authenticated user's password and revokes existing refresh tokens.
        /// </summary>
        /// <param name="request">The password change payload.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>An empty 200 OK response.</returns>
        [HttpPut("change-password")]
        [Authorize]
        [EnableRateLimiting(RateLimitExtensions.AuthStrictPolicy)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> ChangePassword(
            [FromBody] ChangePasswordRequest request,
            CancellationToken cancellationToken)
        {
            var validationResult = await _changePasswordValidator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return ValidationProblem(new ValidationProblemDetails(validationResult.ToDictionary()));
            }

            var userId = User.GetCurrentUserId();
            await _authService.ChangePasswordAsync(userId, request, cancellationToken);

            DeleteRefreshTokenCookie();
            return Ok();
        }

        private async Task<string?> ResolveRefreshTokenAsync(CancellationToken cancellationToken)
        {
            if (Request.HasJsonContentType() && (Request.ContentLength is null or > 0))
            {
                using var reader = new StreamReader(Request.Body, Encoding.UTF8, leaveOpen: true);
                var body = await reader.ReadToEndAsync(cancellationToken);

                if (!string.IsNullOrWhiteSpace(body))
                {
                    try
                    {
                        var payload = JsonSerializer.Deserialize<RefreshTokenRequest>(body, _jsonOptions);
                        if (!string.IsNullOrWhiteSpace(payload?.RefreshToken))
                        {
                            return payload.RefreshToken;
                        }
                    }
                    catch (JsonException)
                    {
                        throw new AppException("Invalid refresh token payload.", StatusCodes.Status400BadRequest);
                    }
                }
            }

            return Request.Cookies[_jwtSettings.CookieName];
        }

        private string? GetClientIpAddress()
        {
            return HttpContext.Connection.RemoteIpAddress?.ToString();
        }

        private void SetRefreshTokenCookie(string rawRefreshToken)
        {
            var cookieOptions = BuildRefreshCookieOptions();
            cookieOptions.Expires = DateTimeOffset.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);

            Response.Cookies.Append(_jwtSettings.CookieName, rawRefreshToken, cookieOptions);
        }

        private void DeleteRefreshTokenCookie()
        {
            var cookieOptions = BuildRefreshCookieOptions();
            Response.Cookies.Delete(_jwtSettings.CookieName, cookieOptions);
        }

        private CookieOptions BuildRefreshCookieOptions()
        {
            var sameSite = Enum.TryParse<SameSiteMode>(_jwtSettings.CookieSameSite, ignoreCase: true, out var parsed)
                ? parsed
                : SameSiteMode.Lax;

            var isSecure = _jwtSettings.RequireHttpsCookie || Request.IsHttps || sameSite == SameSiteMode.None;

            return new CookieOptions
            {
                HttpOnly = true,
                Secure = isSecure,
                SameSite = sameSite,
                Path = "/api/auth"
            };
        }
    }
}
