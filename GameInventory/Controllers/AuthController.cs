using GameInventory.DTOs.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using GameInventory.Services;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace GameInventory.Controllers
{
    /// <summary>
    /// Authentication controller handling user registration, login, password reset, and email confirmation
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        /// <summary>
        /// ASP.NET Identity UserManager for user operations
        /// </summary>
        private readonly UserManager<ApplicationUser> _userManager;

        /// <summary>
        /// ASP.NET Identity SignInManager for authentication operations
        /// </summary>
        private readonly SignInManager<ApplicationUser> _signInManager;

        /// <summary>
        /// Email service for sending confirmation and reset emails
        /// </summary>
        private readonly IEmailService _emailService;

        /// <summary>
        /// In-memory cache for storing temporary registration data
        /// </summary>
        private readonly IMemoryCache _cache;

        /// <summary>
        /// Application configuration for accessing settings
        /// </summary>
        private readonly IConfiguration _config;

        /// <summary>
        /// Holds how long password reset links stay valid
        /// </summary>
        private readonly DataProtectionTokenProviderOptions _tokenOptions;

        private readonly ILogger<AuthController> _logger;

        /// <summary>
        /// Minimum time between two reset emails to the same account
        /// </summary>
        private static readonly TimeSpan ResetEmailCooldown = TimeSpan.FromMinutes(1);

        /// <summary>
        /// Initializes a new instance of the AuthController
        /// </summary>
        /// <param name="userManager">User management service</param>
        /// <param name="signInManager">Sign-in management service</param>
        /// <param name="emailService">Email sending service</param>
        /// <param name="cache">Memory cache for temporary data storage</param>
        /// <param name="config">Application configuration</param>
        /// <param name="tokenOptions">Reset token settings</param>
        /// <param name="logger">Logger</param>
        public AuthController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IEmailService emailService,
            IMemoryCache cache,
            IConfiguration config,
            IOptions<DataProtectionTokenProviderOptions> tokenOptions,
            ILogger<AuthController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailService = emailService;
            _cache = cache;
            _config = config;
            _tokenOptions = tokenOptions.Value;
            _logger = logger;
        }

        /// <summary>
        /// Initiates user registration by sending a confirmation email
        /// Two-step process: 1) Store registration data temporarily, 2) Send confirmation email
        /// </summary>
        /// <param name="request">Registration details (email, password, etc.)</param>
        /// <returns>Success message indicating confirmation email was sent</returns>
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            // Validate the incoming request model
            if (!ModelState.IsValid)
                return BadRequest(new
                {
                    errors = ModelState.Values.SelectMany(v => v.Errors)
                                               .Select(e => e.ErrorMessage)
                });

            // Check if user already exists to prevent duplicate registrations
            if (await _userManager.FindByEmailAsync(request.Email) != null)
                return BadRequest(new { message = "User already exists." });

            // Generate a unique token for email confirmation
            var token = Guid.NewGuid().ToString();

            // Store registration data in cache with 15-minute expiration
            // This allows us to complete registration after email confirmation
            _cache.Set(token, request, TimeSpan.FromMinutes(15));

            // Generate confirmation link that points to our confirmation endpoint
            var link = Url.Action("ConfirmEmail", "Auth", new { token }, Request.Scheme);

            // Send confirmation email to the user
            await _emailService.SendEmailAsync(
                request.Email,
                "Confirm your GameInventory account",
                $"Please click this link to confirm your account:\n\n{link}"
            );

            return Ok(new { message = "Confirmation email sent. Please verify to complete registration." });
        }

        /// <summary>
        /// Completes user registration after email confirmation
        /// Creates the actual user account using cached registration data
        /// </summary>
        /// <param name="token">Confirmation token from email link</param>
        /// <returns>Success message indicating account creation</returns>
        [HttpGet("confirm-email")]
        public async Task<IActionResult> ConfirmEmail(string token)
        {
            // Retrieve registration data from cache using the token
            if (!_cache.TryGetValue<RegisterRequest>(token, out var request))
                return BadRequest(new { message = "Invalid or expired confirmation link." });

            // Double-check that user doesn't already exist (race condition protection)
            if (await _userManager.FindByEmailAsync(request.Email) != null)
                return BadRequest(new { message = "User already exists." });

            // Create the ApplicationUser entity
            var user = new ApplicationUser { UserName = request.Email, Email = request.Email };

            // Attempt to create the user with the provided password
            var result = await _userManager.CreateAsync(user, request.Password);

            if (!result.Succeeded)
                return BadRequest(new { errors = result.Errors.Select(e => e.Description) });

            // Generate and immediately confirm the email confirmation token
            // This marks the email as confirmed since they clicked the email link
            var confirmToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            await _userManager.ConfirmEmailAsync(user, confirmToken);

            // Clean up: remove the registration data from cache
            _cache.Remove(token);

            return Ok(new { message = "Email confirmed and account created!" });
        }

        /// <summary>
        /// Authenticates a user and returns a JWT token for API access
        /// </summary>
        /// <param name="request">Login credentials (email and password)</param>
        /// <returns>JWT token on successful authentication</returns>
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            // Validate the login request
            if (!ModelState.IsValid)
                return BadRequest(new
                {
                    errors = ModelState.Values.SelectMany(v => v.Errors)
                                               .Select(e => e.ErrorMessage)
                });

            // Find user by email address
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
                return Unauthorized(new
                {
                    message = "Account does not exist. If you created one, please confirm your email."
                });

            // Ensure the user has confirmed their email before allowing login
            if (!await _userManager.IsEmailConfirmedAsync(user))
                return Unauthorized(new
                {
                    message = "Email not confirmed. Please check your inbox."
                });

            // Verify the password without signing the user in (we'll use JWT instead of cookies)
            var signIn = await _signInManager.CheckPasswordSignInAsync(user, request.Password, false);
            if (!signIn.Succeeded)
                return Unauthorized(new { message = "Incorrect password." });

            // Generate JWT token for authenticated API access
            var jwt = new TokenService(_config).GenerateJwtToken(user);
            return Ok(new { token = jwt });
        }

        /// <summary>
        /// Starts a password reset by emailing a link to the frontend's reset page.
        /// Always returns the same message, so it doesn't reveal if the email exists.
        /// </summary>
        /// <param name="model">Contains email address for password reset</param>
        /// <returns>Generic success message</returns>
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = await _userManager.FindByEmailAsync(model.Email);

            // Send at most one email per account per minute, so nobody can use
            // this endpoint to flood someone's inbox.
            var cooldownKey = ResetCooldownKey(user?.Id);
            if (user?.Email != null && !_cache.TryGetValue(cooldownKey, out _))
            {
                _cache.Set(cooldownKey, true, ResetEmailCooldown);

                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var resetUrl = QueryHelpers.AddQueryString($"{FrontendBaseUrl}/reset-password", new Dictionary<string, string?>
                {
                    ["email"] = user.Email,
                    ["token"] = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token))
                });
                var validMinutes = (int)_tokenOptions.TokenLifespan.TotalMinutes;

                if (!await TrySendAsync(user.Email, PasswordEmails.ResetLink(user.Email, resetUrl, validMinutes)))
                    _cache.Remove(cooldownKey); // let them retry straight away
            }

            return Ok(new { message = "If an account exists for that email, a reset link has been sent." });
        }

        /// <summary>
        /// Checks a reset link without using it up, so the frontend can say a link
        /// has expired before the user types a new password.
        /// </summary>
        /// <param name="model">Email and token from the reset link</param>
        /// <returns>Whether the link still works</returns>
        [HttpPost("verify-reset-token")]
        public async Task<IActionResult> VerifyResetToken([FromBody] VerifyResetTokenRequest model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = await _userManager.FindByEmailAsync(model.Email);
            var token = DecodeResetToken(model.Token);
            var valid = user != null
                && token != null
                && await _userManager.VerifyUserTokenAsync(
                    user,
                    _userManager.Options.Tokens.PasswordResetTokenProvider,
                    UserManager<ApplicationUser>.ResetPasswordTokenPurpose,
                    token);

            return Ok(new { valid });
        }

        /// <summary>
        /// Completes password reset process with new password
        /// </summary>
        /// <param name="model">Contains email, reset token, and new password</param>
        /// <returns>Success or error message</returns>
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            const string badLinkMessage = "This reset link has expired or has already been used. Please request a new one.";

            var user = await _userManager.FindByEmailAsync(model.Email);
            var token = DecodeResetToken(model.Token);
            if (user == null || token == null)
                return BadRequest(new { code = "invalid_reset_link", message = badLinkMessage });

            // Attempt to reset the password using the token
            var result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);

            if (!result.Succeeded)
            {
                // Expired, already-used or tampered link
                if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken)))
                    return BadRequest(new { code = "invalid_reset_link", message = badLinkMessage });

                // Anything else is usually a password rule (e.g. needs a digit)
                var errors = result.Errors.Select(e => e.Description).ToList();
                return BadRequest(new { message = string.Join(" ", errors), errors });
            }

            // The link is used up, so allow a new one straight away
            _cache.Remove(ResetCooldownKey(user.Id));

            // Tell the owner, in case someone else got into their inbox
            await TrySendAsync(user.Email!, PasswordEmails.PasswordChanged(user.Email!, $"{FrontendBaseUrl}/forgot-password"));

            return Ok(new { message = "Password has been reset successfully." });
        }

        /// <summary>
        /// Frontend base URL from configuration, so each environment supplies its own.
        /// </summary>
        private string FrontendBaseUrl =>
            (_config["FrontendBaseUrl"] ?? "http://localhost:5173").TrimEnd('/');

        private static string ResetCooldownKey(string? userId) => $"password-reset-cooldown:{userId}";

        /// <summary>
        /// Reads the token from a reset link. Returns null if it's malformed.
        /// </summary>
        private static string? DecodeResetToken(string token)
        {
            try
            {
                return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            }
            catch (FormatException)
            {
                return null;
            }
        }

        /// <summary>
        /// Sends a password email. Failures are logged rather than returned: an error
        /// would reveal that the account exists, or make a finished reset look failed.
        /// </summary>
        private async Task<bool> TrySendAsync(string to, EmailContent email)
        {
            try
            {
                await _emailService.SendEmailAsync(to, email.Subject, email.Text, email.Html);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not send the \"{Subject}\" email.", email.Subject);
                return false;
            }
        }
    }
}
