
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SalonSphere.Application.DTOs;
using SalonSphere.Application.DTOs.Auth;
using SalonSphere.Application.Helper;
using SalonSphere.Application.Interfaces;
using SalonSphere.Core.Entities;
using SalonSphere.Infrastructure.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace SalonSphere.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _config;
        private readonly EmailOtpSettings _otpSettings;
        private readonly SalonSettings _salonSettings;
        private readonly IEmailService _emailService;

        public AuthService(ApplicationDbContext context, IConfiguration config, IEmailService emailService, IOptions<EmailOtpSettings> otpSettings, IOptions<SalonSettings> salonSettings)
        {
            _context = context;
            _config = config;
            _emailService = emailService;
            _otpSettings = otpSettings.Value;
            _salonSettings = salonSettings.Value;
        }

        // ==========================================
        // REGISTER
        // ==========================================

        public async Task<ApiResponse<RegisterResDto>> RegisterAsync(RegisterReqDto request)
        {
            string email = request.Email.Trim().ToLowerInvariant();

            // 1. Check duplicate email
            bool emailExists = await _context.Users.AnyAsync(x => x.Email == email);

            if (emailExists)
            {
                return new ApiResponse<RegisterResDto>
                {
                    Success = false,
                    Message = "This email is already registered.",
                    Data = null
                };
            }

            // 2. Verify SalonOwner role
            var ownerRole = await _context.Roles.FirstOrDefaultAsync(x => x.RoleName == "SalonOwner");

            if (ownerRole == null)
            {
                return new ApiResponse<RegisterResDto>
                {
                    Success = false,
                    Message = "SalonOwner role not found.",
                    Data = null
                };
            }

            User user;
            Salon salon;

            // 3. Create Salon and User inside transaction
            await using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    // Create Salon
                    salon = new Salon
                    {
                        SalonName = request.SalonName.Trim(),
                        Phone = request.Phone.Trim(),
                        Email = email,
                        Address = request.Address,
                        City = request.City,
                        State = request.State,
                        Pincode = request.Pincode,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };

                    _context.Salons.Add(salon);
                    await _context.SaveChangesAsync();

                    // Create Salon Owner
                    user = new User
                    {
                        SalonId = salon.SalonId,
                        RoleId = ownerRole.RoleId,
                        FullName = request.FullName.Trim(),
                        Email = email,
                        Phone = request.Phone.Trim(),
                        PasswordHash = HashPassword(request.Password),
                        IsActive = true,
                        IsEmailVerified = false,
                        CreatedAt = DateTime.UtcNow
                    };

                    _context.Users.Add(user);
                    await _context.SaveChangesAsync();

                    // Commit database transaction
                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }

            // 4. Send OTP after database commit
            bool emailSent = await CreateAndSendOtpAsync(user);

            // 5. Registration response
            return new ApiResponse<RegisterResDto>
            {
                Success = true,

                Message = emailSent ? "Registration successful. OTP sent to your email."
                                     : "Registration successful, but OTP email could not be sent. Please resend OTP.",

                Data = new RegisterResDto
                {
                    UserId = user.UserId,
                    SalonId = salon.SalonId,
                    FullName = user.FullName,
                    Email = user.Email,
                    SalonName = salon.SalonName
                }
            };
        }

        // ==========================================
        // LOGIN
        // ==========================================

        public async Task<ApiResponse<LoginResDto>> LoginAsync(LoginReqDto request)
        {
            string email = request.Email.Trim().ToLowerInvariant();

            // 1. Find user
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Email == email);

            if (user == null)
            {
                return new ApiResponse<LoginResDto>
                {
                    Success = false,
                    Message = "Invalid email or password.",
                    Data = null
                };
            }

            // 2. Check account status
            if (!user.IsActive)
            {
                return new ApiResponse<LoginResDto>
                {
                    Success = false,
                    Message = "Your account is inactive.",
                    Data = null
                };
            }

            // 3. Verify password
            if (!VerifyPassword(request.Password, user.PasswordHash))
            {
                return new ApiResponse<LoginResDto>
                {
                    Success = false,
                    Message = "Invalid email or password.",
                    Data = null
                };
            }

            // 4. Check email verification
            if (!user.IsEmailVerified)
            {
                return new ApiResponse<LoginResDto>
                {
                    Success = false,
                    Message = "Please verify your email before logging in.",
                    Data = null
                };
            }

            // 5. Get user role
            var role = await _context.Roles
                .FirstOrDefaultAsync(x => x.RoleId == user.RoleId);

            if (role == null)
            {
                return new ApiResponse<LoginResDto>
                {
                    Success = false,
                    Message = "User role not found.",
                    Data = null
                };
            }

            // 6. Generate JWT
            var token = GenerateJwtToken(
                user.UserId,
                user.Email,
                role.RoleName);

            // 7. Return success response
            return new ApiResponse<LoginResDto>
            {
                Success = true,
                Message = "Login successful.",
                Data = new LoginResDto
                {
                    UserId = user.UserId,
                    SalonId = user.SalonId,
                    FullName = user.FullName,
                    Email = user.Email,
                    Role = role.RoleName,
                    AccessToken = token,
                    TokenType = "Bearer",
                    ExpiresAt = DateTime.UtcNow.AddMinutes(Convert.ToDouble(_config["Jwt:ExpiryInMinutes"]))
                }
            };
        }



        public async Task<ApiResponse<object?>> ForgotPasswordAsync(ForgotPasswordReqDto request)
        {
            const string responseMessage = "If your email is registered, a password reset link will be sent.";

            try
            {
                // 1. Normalize email
                string email = request.Email.Trim().ToLowerInvariant();

                var user = await _context.Users.FirstOrDefaultAsync(x => x.Email == email);

                // Do not reveal whether email exists
                if (user == null)
                {
                    return new ApiResponse<object?>
                    {
                        Success = true,
                        Message = responseMessage,
                        Data = null
                    };
                }

                // 2. Get salon name from database
                string salonName = await _context.Salons
                    .Where(x => x.SalonId == user.SalonId)
                    .Select(x => x.SalonName)
                    .FirstOrDefaultAsync() ?? _salonSettings.SalonName;

                // 3. Invalidate previous active reset tokens
                var previousTokens = await _context.PasswordResetTokens
                    .Where(x => x.UserId == user.UserId && !x.IsUsed)
                    .ToListAsync();

                foreach (var previous in previousTokens)
                {
                    previous.IsUsed = true;
                }

                // 4. Generate secure random token
                string token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                    .Replace("+", "-")
                    .Replace("/", "_")
                    .TrimEnd('=');

                // 5. Store only SHA256 hash
                string tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

                var resetToken = new PasswordResetToken
                {
                    UserId = user.UserId,
                    TokenHash = tokenHash,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(15),
                    IsUsed = false,
                    CreatedAt = DateTime.UtcNow
                };

                _context.PasswordResetTokens.Add(resetToken);

                await _context.SaveChangesAsync();

                // 6. Get frontend URL
                string frontendUrl = _config["AppSettings:FrontendBaseUrl"]?? throw new InvalidOperationException("AppSettings:FrontendBaseUrl is not configured.");

                string resetLink = $"{frontendUrl.TrimEnd('/')}/reset-password?token={Uri.EscapeDataString(token)}";

                // 7. Encode dynamic HTML values
                string safeName = WebUtility.HtmlEncode(user.FullName);
                string safeSalonName = WebUtility.HtmlEncode(salonName);
                string safePlatformName = WebUtility.HtmlEncode(_salonSettings.ShortSalonName);
                string safeResetLink = WebUtility.HtmlEncode(resetLink);

                // 8. Professional password reset email
                string htmlMessage = $@"
                    <!DOCTYPE html>
                    <html>
                    <head>
                        <meta charset='UTF-8'>
                        <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                        <title>Password Reset</title>
                    </head>

                    <body style='margin:0; padding:0; background-color:#f4f5f7;
                                 font-family:Arial, Helvetica, sans-serif;'>

                        <table width='100%' cellpadding='0' cellspacing='0'
                               style='background-color:#f4f5f7; padding:35px 15px;'>

                            <tr>
                                <td align='center'>

                                    <table width='100%' cellpadding='0' cellspacing='0'
                                           style='max-width:550px; background-color:#ffffff;
                                                  border-radius:12px; overflow:hidden;'>

                                        <!-- Header -->
                                        <tr>
                                            <td align='center'
                                                style='background-color:#29243d; padding:30px 20px;'>

                                                <h1 style='margin:0; color:#ffffff;
                                                           font-size:25px;'>
                                                    {safeSalonName}
                                                </h1>

                                                <p style='margin:8px 0 0; color:#d8d3e8;
                                                          font-size:13px;'>
                                                    Account Security
                                                </p>

                                            </td>
                                        </tr>

                                        <!-- Main Content -->
                                        <tr>
                                            <td style='padding:35px 30px;'>

                                                <h2 style='margin:0 0 18px; color:#29243d;
                                                           font-size:22px;'>
                                                    Reset Your Password
                                                </h2>

                                                <p style='color:#555555; font-size:15px;
                                                          line-height:1.7;'>
                                                    Hello <strong>{safeName}</strong>,
                                                </p>

                                                <p style='color:#555555; font-size:15px;
                                                          line-height:1.7;'>
                                                    We received a request to reset the password
                                                    associated with your
                                                    <strong>{safeSalonName}</strong> account.
                                                </p>

                                                <p style='color:#555555; font-size:15px;
                                                          line-height:1.7;'>
                                                    Click the button below to create a new password.
                                                </p>

                                                <!-- Reset Button -->
                                                <table width='100%' cellpadding='0' cellspacing='0'
                                                       style='margin:30px 0;'>
                                                    <tr>
                                                        <td align='center'>

                                                            <a href='{safeResetLink}'
                                                               target='_blank'
                                                               style='display:inline-block;
                                                                      background-color:#29243d;
                                                                      color:#ffffff;
                                                                      padding:15px 35px;
                                                                      font-size:15px;
                                                                      font-weight:bold;
                                                                      text-decoration:none;
                                                                      border-radius:7px;'>
                                                                Reset My Password
                                                            </a>

                                                        </td>
                                                    </tr>
                                                </table>

                                                <!-- Expiry Notice -->
                                                <table width='100%' cellpadding='0' cellspacing='0'
                                                       style='margin:20px 0;'>
                                                    <tr>
                                                        <td style='background-color:#f5f3fa;
                                                                   border-left:4px solid #8b7cc3;
                                                                   padding:15px;'>

                                                            <p style='margin:0; color:#51466f;
                                                                      font-size:13px;
                                                                      line-height:1.6;'>
                                                                <strong>Link Expiration:</strong>
                                                                This password reset link is valid
                                                                for <strong>15 minutes</strong>
                                                                only.
                                                            </p>

                                                        </td>
                                                    </tr>
                                                </table>

                                                <p style='color:#777777; font-size:13px;
                                                          line-height:1.7;'>
                                                    If the button does not work, copy and paste
                                                    the following link into your browser:
                                                </p>

                                                <p style='font-size:12px; line-height:1.6;
                                                          word-break:break-all;'>
                                                    <a href='{safeResetLink}'
                                                       style='color:#6554a4;'>
                                                        {safeResetLink}
                                                    </a>
                                                </p>

                                                <!-- Security Notice -->
                                                <table width='100%' cellpadding='0' cellspacing='0'
                                                       style='margin-top:22px;'>
                                                    <tr>
                                                        <td style='background-color:#fff8e8;
                                                                   border-left:4px solid #e5a52e;
                                                                   padding:15px;'>

                                                            <p style='margin:0; color:#795b20;
                                                                      font-size:13px;
                                                                      line-height:1.6;'>
                                                                <strong>Security Notice:</strong>
                                                                If you did not request a password
                                                                reset, please ignore this email.
                                                                Your existing password will remain
                                                                unchanged.
                                                            </p>

                                                        </td>
                                                    </tr>
                                                </table>

                                                <p style='margin-top:28px; color:#555555;
                                                          font-size:14px; line-height:1.6;'>
                                                    Best Regards,<br>
                                                    <strong>{safeSalonName} Team</strong>
                                                </p>

                                            </td>
                                        </tr>

                                        <!-- Footer -->
                                        <tr>
                                            <td align='center'
                                                style='background-color:#f8f8fa;
                                                       padding:20px;'>

                                                <p style='margin:0; color:#888888;
                                                          font-size:12px;'>
                                                    Powered by
                                                    <strong style='color:#29243d;'>
                                                        {safePlatformName}
                                                    </strong>
                                                </p>

                                                <p style='margin:8px 0 0; color:#aaaaaa;
                                                          font-size:11px;'>
                                                    This is an automated email.
                                                    Please do not reply.
                                                </p>

                                            </td>
                                        </tr>

                                    </table>

                                </td>
                            </tr>
                        </table>

                    </body>
                    </html>";

                // 9. Send email
                string subject = $"{salonName} - Password Reset";

                await _emailService.SendEmailAsync(user.Email,subject,htmlMessage);

                return new ApiResponse<object?>
                {
                    Success = true,
                    Message = responseMessage,
                    Data = null
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Forgot Password Error: {ex}");

                // Keep the response generic
                return new ApiResponse<object?>
                {
                    Success = true,
                    Message = responseMessage,
                    Data = null
                };
            }
        }


        public async Task<ApiResponse<object?>> ResetPasswordAsync(ResetPasswordReqDto request)
        {
            string tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.Token)));

            var resetToken = await _context.PasswordResetTokens.Include(x => x.User).FirstOrDefaultAsync(x => x.TokenHash == tokenHash);

            if (resetToken == null || resetToken.IsUsed || resetToken.ExpiresAt <= DateTime.UtcNow)
            {
                return new ApiResponse<object?>
                {
                    Success = false,
                    Message = "Invalid or expired password reset link.",
                    Data = null
                };
            }

            // Update password using existing PBKDF2 helper
            resetToken.User.PasswordHash = HashPassword(request.NewPassword);

            // Mark token as used
            resetToken.IsUsed = true;

            // Invalidate any other active reset tokens
            var otherTokens = await _context.PasswordResetTokens
                .Where(x => x.UserId == resetToken.UserId && !x.IsUsed && x.PasswordResetTokenId != resetToken.PasswordResetTokenId).ToListAsync();

            foreach (var item in otherTokens)
            {
                item.IsUsed = true;
            }

            await _context.SaveChangesAsync();

            return new ApiResponse<object?>
            {
                Success = true,
                Message = "Password reset successfully.",
                Data = null
            };
        }





        // ==========================================
        // CHANGE PASSWORD
        // ==========================================

        public async Task<ApiResponse<object?>> ChangePasswordAsync(int userId, ChangePasswordReqDto request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
            {
                return new ApiResponse<object?>
                {
                    Success = false,
                    Message = "User not found.",
                    Data = null
                };
            }

            // Verify current password
            if (!VerifyPassword(request.CurrentPassword, user.PasswordHash))
            {
                return new ApiResponse<object?>
                {
                    Success = false,
                    Message = "Current password is incorrect.",
                    Data = null
                };
            }

            // Prevent using the same password
            if (request.CurrentPassword == request.NewPassword)
            {
                return new ApiResponse<object?>
                {
                    Success = false,
                    Message = "New password must be different from current password.",
                    Data = null
                };
            }

            // Hash and update new password
            user.PasswordHash = HashPassword(request.NewPassword);

            await _context.SaveChangesAsync();

            return new ApiResponse<object?>
            {
                Success = true,
                Message = "Password changed successfully.",
                Data = null
            };
        }

        // ==========================================
        // GENERATE AND SEND OTP
        // ==========================================

        private async Task<bool> CreateAndSendOtpAsync(User user)
        {
            try
            {
                // 1. Get salon name from database
                string salonName = await _context.Salons.Where(x => x.SalonId == user.SalonId).Select(x => x.SalonName).FirstOrDefaultAsync() ?? _salonSettings.SalonName;

                // 2. Mark previous active OTPs as used
                var previousOtps = await _context.EmailOtps.Where(x => x.UserId == user.UserId && !x.IsUsed).ToListAsync();

                foreach (var previousOtp in previousOtps)
                {
                    previousOtp.IsUsed = true;
                }

                // 3. Generate secure 6-digit OTP
                string otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

                // 4. Create OTP record
                var emailOtp = new EmailOtp
                {
                    UserId = user.UserId,
                    OtpHash = HashOtp(user.UserId, user.Email, otp),
                    ExpiresAt = DateTime.UtcNow.AddMinutes(_otpSettings.ExpiryMinutes),
                    Attempts = 0,
                    IsUsed = false,
                    CreatedAt = DateTime.UtcNow
                };

                _context.EmailOtps.Add(emailOtp);

                await _context.SaveChangesAsync();

                // 5. Encode dynamic values for HTML
                string safeName = WebUtility.HtmlEncode(user.FullName);
                string safeSalonName = WebUtility.HtmlEncode(salonName);
                string safePlatformName = WebUtility.HtmlEncode(_salonSettings.ShortSalonName);

                int expiryMinutes = _otpSettings.ExpiryMinutes;

                // 6. Professional HTML email template
                string htmlMessage = $@"
                        <!DOCTYPE html>
                        <html>
                        <head>
                        <meta charset='UTF-8'>
                        <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                        <title>Email Verification</title>
                        </head>

                        <body style='margin:0; padding:0; background-color:#f4f5f7;
                                    font-family:Arial, Helvetica, sans-serif;'>

                        <table width='100%' cellpadding='0' cellspacing='0'
                                style='background-color:#f4f5f7; padding:35px 15px;'>

                            <tr>
                                <td align='center'>

                                    <table width='100%' cellpadding='0' cellspacing='0'
                                            style='max-width:550px; background-color:#ffffff;
                                                    border-radius:12px; overflow:hidden;'>

                                        <!-- Header -->
                                        <tr>
                                            <td align='center'
                                                style='background-color:#29243d; padding:30px 20px;'>

                                                <h1 style='margin:0; color:#ffffff;
                                                            font-size:25px;'>
                                                    {safeSalonName}
                                                </h1>

                                                <p style='margin:8px 0 0; color:#d8d3e8;
                                                            font-size:13px;'>
                                                    Email Verification
                                                </p>

                                            </td>
                                        </tr>

                                        <!-- Main Content -->
                                        <tr>
                                            <td style='padding:35px 30px;'>

                                                <h2 style='margin:0 0 18px; color:#29243d;
                                                            font-size:22px;'>
                                                    Verify Your Email Address
                                                </h2>

                                                <p style='color:#555555; font-size:15px;
                                                            line-height:1.7; margin:0 0 15px;'>
                                                    Hello <strong>{safeName}</strong>,
                                                </p>

                                                <p style='color:#555555; font-size:15px;
                                                            line-height:1.7;'>
                                                    Thank you for registering with
                                                    <strong>{safeSalonName}</strong>.
                                                    Please use the verification code below
                                                    to verify your email address.
                                                </p>

                                                <!-- OTP Box -->
                                                <table width='100%' cellpadding='0' cellspacing='0'
                                                        style='margin:25px 0;'>
                                                    <tr>
                                                        <td align='center'
                                                            style='background-color:#f5f3fa;
                                                                    border:1px dashed #8b7cc3;
                                                                    border-radius:10px;
                                                                    padding:25px 15px;'>

                                                            <p style='margin:0 0 12px;
                                                                        color:#777777;
                                                                        font-size:12px;
                                                                        text-transform:uppercase;
                                                                        letter-spacing:2px;'>
                                                                Your Verification Code
                                                            </p>

                                                            <h1 style='margin:0;
                                                                        color:#29243d;
                                                                        font-size:36px;
                                                                        letter-spacing:10px;'>
                                                                {otp}
                                                            </h1>

                                                        </td>
                                                    </tr>
                                                </table>

                                                <p style='color:#555555; font-size:14px;
                                                            line-height:1.6;'>
                                                    This verification code will expire in
                                                    <strong>{expiryMinutes} minutes</strong>.
                                                </p>

                                                <!-- Security Notice -->
                                                <table width='100%' cellpadding='0' cellspacing='0'
                                                        style='margin-top:22px;'>
                                                    <tr>
                                                        <td style='background-color:#fff8e8;
                                                                    border-left:4px solid #e5a52e;
                                                                    padding:15px;'>

                                                            <p style='margin:0; color:#795b20;
                                                                        font-size:13px;
                                                                        line-height:1.6;'>
                                                                <strong>Security Notice:</strong>
                                                                Never share this OTP with anyone.
                                                                Our team will never ask you for
                                                                this verification code.
                                                            </p>

                                                        </td>
                                                    </tr>
                                                </table>

                                                <p style='margin-top:28px; color:#555555;
                                                            font-size:14px; line-height:1.6;'>
                                                    If you did not request this verification,
                                                    you can safely ignore this email.
                                                </p>

                                                <p style='margin-top:25px; color:#555555;
                                                            font-size:14px; line-height:1.6;'>
                                                    Best Regards,<br>
                                                    <strong>{safeSalonName} Team</strong>
                                                </p>

                                            </td>
                                        </tr>

                                        <!-- Footer -->
                                        <tr>
                                            <td align='center'
                                                style='background-color:#f8f8fa;
                                                        padding:20px;'>

                                                <p style='margin:0; color:#888888;
                                                            font-size:12px;'>
                                                    Powered by
                                                    <strong style='color:#29243d;'>
                                                        {safePlatformName}
                                                    </strong>
                                                </p>

                                                <p style='margin:8px 0 0; color:#aaaaaa;
                                                            font-size:11px;'>
                                                    This is an automated email.
                                                    Please do not reply.
                                                </p>

                                            </td>
                                        </tr>

                                    </table>

                                </td>
                            </tr>
                        </table>

                        </body>
                        </html>";

                // 7. Send verification email
                string subject = $"{salonName} - Email Verification OTP";

                await _emailService.SendEmailAsync(user.Email, subject, htmlMessage);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"OTP Error: {ex}");
                return false;
            }
        }







        // ==========================================
        // HASH OTP USING HMAC-SHA256
        // ==========================================

        private string HashOtp(int userId, string email, string otp)
        {
            if (string.IsNullOrWhiteSpace(_otpSettings.SecretKey))
            {
                throw new InvalidOperationException("OTP secret key is not configured.");
            }

            string input = $"{userId}:{email}:{otp}";

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_otpSettings.SecretKey));

            byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(input));

            return Convert.ToHexString(hash);
        }

        // ==========================================
        // VERIFY OTP HASH
        // ==========================================

        private bool VerifyOtpHash(int userId, string email, string otp, string storedHash)
        {
            try
            {
                byte[] expectedHash = Convert.FromHexString(storedHash);

                byte[] actualHash = Convert.FromHexString(HashOtp(userId, email, otp));

                return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // ==========================================
        // VERIFY EMAIL OTP
        // ==========================================

        public async Task<ApiResponse<object?>> VerifyEmailAsync(VerifyEmailReqDto request)
        {
            string email = request.Email.Trim().ToLowerInvariant();

            var user = await _context.Users.FirstOrDefaultAsync(x => x.Email == email);

            if (user == null)
            {
                return new ApiResponse<object?>
                {
                    Success = false,
                    Message = "Invalid email or OTP.",
                    Data = null
                };
            }

            if (user.IsEmailVerified)
            {
                return new ApiResponse<object?>
                {
                    Success = true,
                    Message = "Email is already verified.",
                    Data = null
                };
            }

            // Get latest unused OTP
            var otpRecord = await _context.EmailOtps
                .Where(x => x.UserId == user.UserId && !x.IsUsed)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync();

            if (otpRecord == null)
            {
                return new ApiResponse<object?>
                {
                    Success = false,
                    Message = "OTP not found. Please request a new OTP.",
                    Data = null
                };
            }

            // Check expiry
            if (otpRecord.ExpiresAt <= DateTime.UtcNow)
            {
                otpRecord.IsUsed = true;

                await _context.SaveChangesAsync();

                return new ApiResponse<object?>
                {
                    Success = false,
                    Message = "OTP has expired. Please request a new OTP.",
                    Data = null
                };
            }

            // Check maximum attempts
            if (otpRecord.Attempts >= _otpSettings.MaxAttempts)
            {
                otpRecord.IsUsed = true;

                await _context.SaveChangesAsync();

                return new ApiResponse<object?>
                {
                    Success = false,
                    Message = "Maximum OTP attempts exceeded. Please request a new OTP.",
                    Data = null
                };
            }

            // Increment attempts
            otpRecord.Attempts++;

            bool isValid = VerifyOtpHash(user.UserId, user.Email, request.Otp, otpRecord.OtpHash);

            if (!isValid)
            {
                if (otpRecord.Attempts >= _otpSettings.MaxAttempts)
                {
                    otpRecord.IsUsed = true;
                }

                await _context.SaveChangesAsync();

                return new ApiResponse<object?>
                {
                    Success = false,
                    Message = "Invalid OTP.",
                    Data = null
                };
            }

            // OTP verified successfully
            otpRecord.IsUsed = true;
            user.IsEmailVerified = true;

            await _context.SaveChangesAsync();

            return new ApiResponse<object?>
            {
                Success = true,
                Message = "Email verified successfully.",
                Data = null
            };
        }

        // ==========================================
        // RESEND OTP
        // ==========================================

        public async Task<ApiResponse<object?>> ResendOtpAsync(ResendOtpReqDto request)
        {
            string email = request.Email.Trim().ToLowerInvariant();

            var user = await _context.Users.FirstOrDefaultAsync(x => x.Email == email);

            if (user == null)
            {
                return new ApiResponse<object?>
                {
                    Success = false,
                    Message = "User not found.",
                    Data = null
                };
            }

            if (user.IsEmailVerified)
            {
                return new ApiResponse<object?>
                {
                    Success = false,
                    Message = "Email is already verified.",
                    Data = null
                };
            }

            // Get latest OTP
            var latestOtp = await _context.EmailOtps
                .Where(x => x.UserId == user.UserId)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync();

            // Check resend cooldown
            if (latestOtp != null)
            {
                var elapsedSeconds = (DateTime.UtcNow - latestOtp.CreatedAt).TotalSeconds;

                if (elapsedSeconds < _otpSettings.ResendCooldownSeconds)
                {
                    int remainingSeconds = _otpSettings.ResendCooldownSeconds - (int)elapsedSeconds;

                    return new ApiResponse<object?>
                    {
                        Success = false,
                        Message = $"Please wait {remainingSeconds} seconds before requesting another OTP.",
                        Data = null
                    };
                }
            }

            // Generate and send new OTP
            bool emailSent = await CreateAndSendOtpAsync(user);

            return new ApiResponse<object?>
            {
                Success = emailSent,

                Message = emailSent ? "A new OTP has been sent to your email." : "Unable to send OTP email. Please try again later.",
                Data = null
            };
        }

        // ==========================================
        // GENERATE JWT TOKEN
        // ==========================================

        private string GenerateJwtToken(int userId, string email, string role)
        {
            var jwtSection = _config.GetSection("Jwt");

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSection["Key"]!));

            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var expiryMinutes = Convert.ToDouble(jwtSection["ExpiryInMinutes"]);

            var expires = DateTime.UtcNow.AddMinutes(expiryMinutes);

            var claims = new[]
            {
                new Claim( ClaimTypes.NameIdentifier,userId.ToString()),

                new Claim(ClaimTypes.Email,email),

                new Claim(ClaimTypes.Role,role)
            };

            var token = new JwtSecurityToken(
                issuer: jwtSection["Issuer"],
                audience: jwtSection["Audience"],
                claims: claims,
                expires: expires,
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        // ==========================================
        // VERIFY PASSWORD
        // ==========================================

        private bool VerifyPassword(string password, string storedHash)
        {
            try
            {
                var parts = storedHash.Split('$');

                if (parts.Length != 3 || parts[0] != "PBKDF2")
                {
                    return false;
                }

                byte[] salt = Convert.FromBase64String(parts[1]);

                byte[] expectedHash = Convert.FromBase64String(parts[2]);

                byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 600000, HashAlgorithmName.SHA256, 32);

                return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // ==========================================
        // HASH PASSWORD USING PBKDF2
        // ==========================================

        private static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);

            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 600000, HashAlgorithmName.SHA256, 32);

            return $"PBKDF2${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }
    }
}
