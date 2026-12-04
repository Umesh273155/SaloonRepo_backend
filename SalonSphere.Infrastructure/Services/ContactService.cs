
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SalonSphere.Application.DTOs.Contacts;
using SalonSphere.Application.Helper;
using SalonSphere.Application.Interfaces;
using SalonSphere.Core.Entities;
using SalonSphere.Infrastructure.Data;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SalonSphere.Infrastructure.Services
{
    public class ContactService : IContactService
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;

        public ContactService(ApplicationDbContext context, IEmailService emailService, IConfiguration configuration)
        {
            _context = context;
            _emailService = emailService;
            _configuration = configuration;
        }


        public async Task<ApiResponse<bool>> SubmitInquiryAsync(CreateContactInquiryDto request)
        {
            try
            {
                if (request == null)
                {
                    return new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "Invalid request.",
                        Data = false
                    };
                }

                // Trim all inputs
                var name = request.Name?.Trim();
                var email = request.Email?.Trim();
                var phone = request.Phone?.Trim();
                var subject = request.Subject?.Trim();
                var message = request.Message?.Trim();

                // Required field validation
                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(phone) || string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(message))
                {
                    return new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "All contact fields are required.",
                        Data = false
                    };
                }

                // Length validation
                if (name.Length < 2 || name.Length > 100 || email.Length > 150 || phone.Length != 10 || subject.Length < 2 || subject.Length > 100 || message.Length < 10 || message.Length > 2000)
                {
                    return new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "One or more fields have invalid length.",
                        Data = false
                    };
                }

                // Email format validation
                if (!new EmailAddressAttribute().IsValid(email))
                {
                    return new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "Please enter a valid email address.",
                        Data = false
                    };
                }

                // Phone validation: exactly 10 digits
                if (!System.Text.RegularExpressions.Regex.IsMatch(phone, @"^[0-9]{10}$"))
                {
                    return new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "Please enter a valid 10-digit phone number.",
                        Data = false
                    };
                }

                // Reject control characters in user input
                var headerFields = new[] { name, email, phone, subject };

                if (headerFields.Any(value => value.Any(char.IsControl)) || message.Any(c => char.IsControl(c) && c != '\r' && c != '\n' && c != '\t'))
                {
                    return new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "Invalid characters detected.",
                        Data = false
                    };
                }

                // Validate email separately against control characters
                if (email.Any(char.IsControl))
                {
                    return new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "Invalid email address.",
                        Data = false
                    };
                }

                // Get configured SalonId
                int salonId = _configuration.GetValue<int>("SalonSettings:SalonId");

                if (salonId <= 0)
                {
                    return new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "Salon configuration is missing.",
                        Data = false
                    };
                }

                // Get active salon
                var salon = await _context.Salons
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.SalonId == salonId && x.IsActive);

                if (salon == null)
                {
                    return new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "Salon not found or inactive.",
                        Data = false
                    };
                }

                // Create inquiry
                var inquiry = new ContactInquiry
                {
                    SalonId = salon.SalonId,
                    Name = name,
                    Email = email,
                    Phone = phone,
                    Subject = subject,
                    Message = message,
                    Status = "New",
                    CreatedAt = DateTime.UtcNow
                };

                // Save inquiry before sending email
                await _context.ContactInquiries.AddAsync(inquiry);
                await _context.SaveChangesAsync();

                // Check salon email
                if (string.IsNullOrWhiteSpace(salon.Email))
                {
                    return new ApiResponse<bool>
                    {
                        Success = true,
                        Message = "Your message has been saved successfully.",
                        Data = true
                    };
                }

                // HTML encode all customer input
                var customerName = WebUtility.HtmlEncode(name);
                var customerEmail = WebUtility.HtmlEncode(email);
                var customerPhone = WebUtility.HtmlEncode(phone);
                var customerSubject = WebUtility.HtmlEncode(subject);

                var customerMessage = WebUtility.HtmlEncode(message)
                    .Replace("\r\n", "<br>")
                    .Replace("\n", "<br>");

                var emailSubject = $"New Contact Inquiry - {salon.SalonName}";

                var htmlMessage = $@"
                                    <h2>New Contact Inquiry</h2>

                                    <p>A customer has submitted a new inquiry through your website.</p>

                                    <table cellpadding='8' cellspacing='0' border='1'
                                           style='border-collapse:collapse;'>
                                        <tr>
                                            <td><strong>Customer Name</strong></td>
                                            <td>{customerName}</td>
                                        </tr>
                                        <tr>
                                            <td><strong>Email</strong></td>
                                            <td>{customerEmail}</td>
                                        </tr>
                                        <tr>
                                            <td><strong>Phone</strong></td>
                                            <td>{customerPhone}</td>
                                        </tr>
                                        <tr>
                                            <td><strong>Subject</strong></td>
                                            <td>{customerSubject}</td>
                                        </tr>
                                        <tr>
                                            <td><strong>Message</strong></td>
                                            <td>{customerMessage}</td>
                                        </tr>
                                    </table>

                                    <p><strong>Inquiry ID:</strong> {inquiry.ContactInquiryId}</p>
                                ";

                // Send email notification
                try
                {
                    await _emailService.SendEmailAsync(salon.Email, emailSubject, htmlMessage);
                }
                catch (Exception ex)
                {
                    return new ApiResponse<bool>
                    {
                        Success = true,
                        Message = "Your message has been saved successfully. Our team will contact you soon.",
                        Data = true
                    };
                }

                return new ApiResponse<bool>
                {
                    Success = true,
                    Message = "Your message has been submitted successfully. Our team will contact you soon.",
                    Data = true
                };
            }
            catch (Exception ex)
            {
                return new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Something went wrong while submitting your inquiry.",
                    Data = false
                };
            }
        }
    }
}
