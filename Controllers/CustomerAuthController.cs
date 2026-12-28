using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Whisk_Bliss.Data;
using Whisk_Bliss.DTOs;
using Whisk_Bliss.Models;
using Whisk_Bliss.Services;

namespace Whisk_Bliss.Controllers;

[ApiController]
[Route("api/customer-auth")]
public class CustomerAuthController : ControllerBase
{
    private static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(5);
    private const int MaxOtpAttempts = 5;
    private const string RegisterPurpose = "Register";
    private const string LoginPurpose = "Login";

    private readonly MyDbContext _db;
    private readonly IEmailOtpSender _emailOtpSender;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<CustomerAuthController> _logger;
    private readonly IJwtTokenService _jwtTokenService;
   // private readonly ITokenRevocationService _tokenRevocationService;

    public CustomerAuthController(
        MyDbContext db,
        IEmailOtpSender emailOtpSender,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger<CustomerAuthController> logger,
        IJwtTokenService jwtTokenService)
    {
        _db = db;
        _emailOtpSender = emailOtpSender;
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
        _jwtTokenService = jwtTokenService;
		//_tokenRevocationService = tokenRevocationService;

	}

    // POST api/customer-auth/register
    [AllowAnonymous]
    [EnableRateLimiting("CustomerOtpRequest")]
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        _ = GetHashKey();

        var name = request.Name.Trim();
        var email = request.Email.Trim();
        var phoneNo = request.PhoneNo.Trim();

        var alreadyExists = await _db.Customers.AnyAsync(customer =>
            customer.PhoneNo == phoneNo || customer.Email == email,
            cancellationToken);

        if (alreadyExists)
        {
            if (_environment.IsDevelopment())
            {
                return Conflict(new
                {
                    message = "This phone number or email is already registered. Use the login endpoint instead."
                });
            }

            return Accepted(new
            {
                message = "If those details can be registered, a verification code will be sent."
            });
        }

        var customer = new Customer
        {
            Name = name,
            Email = email,
            PhoneNo = phoneNo,
            CreatedAt = DateTime.UtcNow
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(cancellationToken);

        var sent = await StartOtpAsync(customer, RegisterPurpose, cancellationToken);
        if (!sent && _environment.IsDevelopment())
        {
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                message = "The customer row was saved, but the email could not be sent. Check the Visual Studio Output window for the SMTP error."
            });
        }

        return Accepted(new
        {
            message = "If those details can be registered, a verification code will be sent."
        });
    }

    // POST api/customer-auth/register/resend-otp
    [AllowAnonymous]
    [EnableRateLimiting("CustomerOtpRequest")]
    [HttpPost("register/resend-otp")]
    public async Task<IActionResult> ResendRegistrationOtp(
        [FromBody] RequestCustomerOtp request,
        CancellationToken cancellationToken)
    {
        var customer = await FindCustomerByPhoneAsync(request.PhoneNo, cancellationToken);
        if (customer is not null)
        {
            var sent = await StartOtpAsync(customer, RegisterPurpose, cancellationToken);
            if (!sent && _environment.IsDevelopment())
            {
                return StatusCode(StatusCodes.Status502BadGateway, new
                {
                    message = "The email could not be sent. Check the Visual Studio Output window for the SMTP error."
                });
            }
        }

        return Accepted(new
        {
            message = "If the phone number matches an account, a verification code will be sent."
        });
    }

    // POST api/customer-auth/register/verify-otp
    [AllowAnonymous]
    [EnableRateLimiting("CustomerOtpVerify")]
    [HttpPost("register/verify-otp")]
    public async Task<IActionResult> VerifyRegistrationOtp(
        [FromBody] VerifyCustomerOtp request,
        CancellationToken cancellationToken)
    {
        var customer = await FindCustomerByPhoneAsync(request.PhoneNo, cancellationToken);
        if (customer is null ||
            !await VerifyAndConsumeOtpAsync(
                customer, RegisterPurpose, request.Code, cancellationToken))
        {
            return InvalidOtp();
        }

        var token = _jwtTokenService.CreateCustomerToken(customer);
        return Ok(new
        {
            message = "Email verified. You are signed in.",
            accessToken = token.AccessToken,
            tokenType = token.TokenType,
            expiresAtUtc = token.ExpiresAtUtc,
            customer = CustomerResult(customer)
        });
    }

    // POST api/customer-auth/login
    // Customer enters phone number; the one-time code is emailed to the
    // address already saved on the Customer row.
    [AllowAnonymous]
    [EnableRateLimiting("CustomerOtpRequest")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] RequestCustomerOtp request,
        CancellationToken cancellationToken)
    {
        var customer = await FindCustomerByPhoneAsync(request.PhoneNo, cancellationToken);
        if (customer is not null)
        {
            var sent = await StartOtpAsync(customer, LoginPurpose, cancellationToken);
            if (!sent && _environment.IsDevelopment())
            {
                return StatusCode(StatusCodes.Status502BadGateway, new
                {
                    message = "The login code could not be emailed. Check the Visual Studio Output window for the SMTP error."
                });
            }
        }

        // Return the same response whether or not this phone number exists.
        return Accepted(new
        {
            message = "If the phone number matches an account, a login code will be sent to its saved email."
        });
    }

    // POST api/customer-auth/login/verify-otp
    [AllowAnonymous]
    [EnableRateLimiting("CustomerOtpVerify")]
    [HttpPost("login/verify-otp")]
    public async Task<IActionResult> VerifyLoginOtp(
        [FromBody] VerifyCustomerOtp request,
        CancellationToken cancellationToken)
    {
        var customer = await FindCustomerByPhoneAsync(request.PhoneNo, cancellationToken);
        if (customer is null ||
            !await VerifyAndConsumeOtpAsync(
                customer, LoginPurpose, request.Code, cancellationToken))
        {
            return InvalidOtp();
        }

        var token = _jwtTokenService.CreateCustomerToken(customer);
        return Ok(new
        {
            message = "You are signed in.",
            accessToken = token.AccessToken,
            tokenType = token.TokenType,
            expiresAtUtc = token.ExpiresAtUtc,
            customer = CustomerResult(customer)
        });
    }

    // GET api/customer-auth/me
    [Authorize(AuthenticationSchemes = JwtSchemes.Customer)]
    [HttpGet("me")]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var customer = await GetSignedInCustomerAsync(cancellationToken);
        return customer is null ? Unauthorized() : Ok(CustomerResult(customer));
    }

    // PUT api/customer-auth/me. Updates this signed-in customer's own name.
    [Authorize(AuthenticationSchemes = JwtSchemes.Customer)]
    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe(
        [FromBody] UpdateCustomerProfileRequest request,
        CancellationToken cancellationToken)
    {
        var customer = await GetSignedInCustomerAsync(cancellationToken);
        if (customer is null)
        {
            return Unauthorized();
        }

        customer.Name = request.Name.Trim();
        await _db.SaveChangesAsync(cancellationToken);
        return Ok(CustomerResult(customer));
    }

    // DELETE api/customer-auth/me. Keep order history; anonymize this profile.
    [Authorize(AuthenticationSchemes = JwtSchemes.Customer)]
    [HttpDelete("me")]
    public async Task<IActionResult> DeleteMe(CancellationToken cancellationToken)
    {
        var customer = await GetSignedInCustomerAsync(cancellationToken);
        if (customer is null)
        {
            return Unauthorized();
        }

        var challenges = await _db.CustomerOtpChallenges
            .Where(challenge => challenge.CustomerId == customer.Id)
            .ToListAsync(cancellationToken);
        _db.CustomerOtpChallenges.RemoveRange(challenges);

        var hasOrders = await _db.Orders
            .AnyAsync(order => order.CustomerId == customer.Id, cancellationToken);

        if (hasOrders)
        {
            // The existing Orders foreign key cascades on delete. Anonymize
            // instead so deleting a profile never deletes order history.
            customer.Name = "Deleted customer";
            customer.Email = null;
            customer.PhoneNo = null;
            await _db.SaveChangesAsync(cancellationToken);
        }
        else
        {
            _db.Customers.Remove(customer);
            await _db.SaveChangesAsync(cancellationToken);
        }

       // RevokeCurrentToken();
        return NoContent();
    }

	//private void RevokeCurrentToken() // ⭐ ADDED
	//{
	//	var jti = User.FindFirstValue(JwtRegisteredClaimNames.Jti);
	//	if (string.IsNullOrWhiteSpace(jti))
	//		return;

	//	var expClaim = User.FindFirstValue(JwtRegisteredClaimNames.Exp);
	//	var expiresAtUtc = long.TryParse(expClaim, out var unixSeconds) // ⭐ CHANGED
	//		? DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime
	//		: DateTime.UtcNow.AddMinutes(20);

	//	_tokenRevocationService.RevokeToken(jti, expiresAtUtc);
	//}



	// POST api/customer-auth/logout
	[Authorize(AuthenticationSchemes = JwtSchemes.Customer)]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var tokenId = User.FindFirstValue(JwtRegisteredClaimNames.Jti);
        if (!string.IsNullOrWhiteSpace(tokenId) &&
            !await _db.RevokedTokens.AnyAsync(
                item => item.TokenId == tokenId,
                cancellationToken))
        {
            var expiresAtUtc = DateTime.UtcNow.AddMinutes(20);
            var expValue = User.FindFirstValue(JwtRegisteredClaimNames.Exp);
            if (long.TryParse(expValue, out var unixSeconds))
                expiresAtUtc = DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime;

            _db.RevokedTokens.Add(new RevokedToken
            {
                TokenId = tokenId,
                ExpiresAtUtc = expiresAtUtc
            });
            await _db.SaveChangesAsync(cancellationToken);
        }

        return NoContent();
    }

    private async Task<Customer?> FindCustomerByPhoneAsync(
        string phoneNo,
        CancellationToken cancellationToken)
    {
        var customers = await _db.Customers
            .Where(customer => customer.PhoneNo == phoneNo.Trim() &&
                               customer.Email != null)
            .Take(2)
            .ToListAsync(cancellationToken);

        return customers.Count == 1 ? customers[0] : null;
    }

    private async Task<Customer?> GetSignedInCustomerAsync(
        CancellationToken cancellationToken)
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idValue, out var customerId))
        {
            return null;
        }

        return await _db.Customers.FirstOrDefaultAsync(
            customer => customer.Id == customerId &&
                        customer.Email != null &&
                        customer.PhoneNo != null,
            cancellationToken);
    }

    private async Task<bool> StartOtpAsync(
        Customer customer,
        string purpose, //vqrj pyew pcpc eimy

		CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(customer.Email))
        {
            return false;
        }

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var oldChallenges = await _db.CustomerOtpChallenges
            .Where(item => item.CustomerId == customer.Id)
            .ToListAsync(cancellationToken);
        _db.CustomerOtpChallenges.RemoveRange(oldChallenges);

        var now = DateTime.UtcNow;
        var challenge = new CustomerOtpChallenge
        {
            CustomerId = customer.Id,
            Purpose = purpose,
            CodeHash = HashOtp(customer.Id, purpose, code),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.Add(OtpLifetime),
            FailedAttempts = 0
        };

        _db.CustomerOtpChallenges.Add(challenge);
        await _db.SaveChangesAsync(cancellationToken);

        try
        {
            await _emailOtpSender.SendOtpAsync(customer.Email, code, cancellationToken);
            return true;
        }
        catch (Exception exception)
        {
            _db.CustomerOtpChallenges.Remove(challenge);
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogError(exception, "Could not send a customer OTP email.");
            return false;
        }
    }

    private async Task<bool> VerifyAndConsumeOtpAsync(
        Customer customer,
        string purpose,
        string code,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var challenge = await _db.CustomerOtpChallenges
            .Where(item => item.CustomerId == customer.Id &&
                           item.Purpose == purpose &&
                           item.ExpiresAtUtc > now)
            .OrderByDescending(item => item.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (challenge is null)
        {
            return false;
        }

        var expected = Encoding.UTF8.GetBytes(challenge.CodeHash);
        var submitted = Encoding.UTF8.GetBytes(HashOtp(customer.Id, purpose, code));
        var isValid = CryptographicOperations.FixedTimeEquals(expected, submitted);

        if (!isValid)
        {
            challenge.FailedAttempts++;
            if (challenge.FailedAttempts >= MaxOtpAttempts)
            {
                _db.CustomerOtpChallenges.Remove(challenge);
            }

            await _db.SaveChangesAsync(cancellationToken);
            return false;
        }

        // Delete the challenge after success so the code cannot be replayed.
        _db.CustomerOtpChallenges.Remove(challenge);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static object CustomerResult(Customer customer) => new
    {
        customer.Id,
        customer.Name,
        customer.Email,
        customer.PhoneNo,
        customer.CreatedAt
    };

    private IActionResult InvalidOtp() => Unauthorized(new
    {
        message = "The code is invalid or expired."
    });

    private byte[] GetHashKey()
    {
        var configuredKey = _configuration["Otp:HmacKey"];
        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            throw new InvalidOperationException(
                "Set the Otp:HmacKey user secret before using OTP sign-in.");
        }

        var key = Encoding.UTF8.GetBytes(configuredKey);
        if (key.Length < 32)
        {
            throw new InvalidOperationException(
                "Otp:HmacKey must be at least 32 bytes long.");
        }

        return key;
    }

    private string HashOtp(int customerId, string purpose, string code)
    {
        // The value may have been copied from an email/UI using a non-ASCII
        // decimal digit set. Canonicalize it before hashing so generation and
        // verification use the same representation.
        var normalizedCode = NormalizeOtpCode(code);
        var input = Encoding.UTF8.GetBytes($"{customerId}:{purpose}:{normalizedCode}");
        var hash = HMACSHA256.HashData(GetHashKey(), input);
        return Convert.ToBase64String(hash);
    }

    private static string NormalizeOtpCode(string code)
    {
        var trimmed = code.Trim();
        var normalized = new StringBuilder(trimmed.Length);

        foreach (var character in trimmed)
        {
            if (character is >= '0' and <= '9')
            {
                normalized.Append(character);
                continue;
            }

            var digit = CharUnicodeInfo.GetDecimalDigitValue(character);
            if (digit >= 0)
            {
                normalized.Append((char)('0' + digit));
                continue;
            }

            normalized.Append(character);
        }

        return normalized.ToString();
    }
}

