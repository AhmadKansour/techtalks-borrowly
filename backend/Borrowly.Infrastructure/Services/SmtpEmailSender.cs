using System.Net;
using System.Net.Mail;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Borrowly.Infrastructure.Services;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly SmtpOptions _smtpOptions;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(
        IOptions<SmtpOptions> smtpOptions,
        ILogger<SmtpEmailSender> logger)
    {
        _smtpOptions = smtpOptions.Value;
        _logger = logger;
    }

    public Task SendEmailVerificationCodeAsync(
        string toEmail,
        string fullName,
        string verificationCode,
        int expiresInMinutes,
        CancellationToken ct = default)
    {
        var htmlBody = BuildCodeEmailHtml(
            fullName,
            "Welcome to Borrowly! Use the verification code below to confirm your email address:",
            verificationCode,
            $"This code expires in <strong>{expiresInMinutes} minutes</strong>. If you did not create a Borrowly account, you can safely ignore this email.");

        return SendHtmlEmailAsync(
            toEmail,
            fullName,
            "Verify your Borrowly account email",
            htmlBody,
            ct);
    }

    public Task SendPasswordResetCodeAsync(
        string toEmail,
        string fullName,
        string resetCode,
        int expiresInMinutes,
        CancellationToken ct = default)
    {
        var htmlBody = BuildCodeEmailHtml(
            fullName,
            "We received a request to reset your Borrowly password. Enter the 6-digit reset code below:",
            resetCode,
            $"This reset code expires in <strong>{expiresInMinutes} minutes</strong>. If you did not request a password reset, you can safely ignore this email.");

        return SendHtmlEmailAsync(
            toEmail,
            fullName,
            "Reset your Borrowly password",
            htmlBody,
            ct);
    }

    private static string BuildCodeEmailHtml(
        string fullName,
        string introParagraph,
        string code,
        string footerNote)
    {
        var safeName = WebUtility.HtmlEncode(fullName);
        var safeCode = WebUtility.HtmlEncode(code);

        return $"""
            <div style="font-family: Arial, sans-serif; max-width: 560px; margin: 0 auto; padding: 24px; background-color: #f6f4ee; color: #243b35; border-radius: 12px;">
              <h1 style="margin: 0 0 12px; color: #243b35;">Borrowly.</h1>
              <p style="font-size: 16px; line-height: 1.5;">Hi <strong>{safeName}</strong>,</p>
              <p style="font-size: 15px; line-height: 1.5;">{introParagraph}</p>
              <div style="margin: 24px 0; padding: 18px; text-align: center; background-color: #243b35; color: #e8a44c; font-size: 32px; font-weight: bold; letter-spacing: 8px; border-radius: 10px;">
                {safeCode}
              </div>
              <p style="font-size: 14px; color: #4f6158;">{footerNote}</p>
            </div>
            """;
    }

    private async Task SendHtmlEmailAsync(
        string toEmail,
        string fullName,
        string subject,
        string htmlBody,
        CancellationToken ct)
    {
        ValidateConfiguration();

        using var message = new MailMessage
        {
            From = new MailAddress(_smtpOptions.FromEmail, _smtpOptions.FromName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        message.To.Add(new MailAddress(toEmail, fullName));

        using var client = new SmtpClient(_smtpOptions.Host, _smtpOptions.Port)
        {
            EnableSsl = _smtpOptions.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(_smtpOptions.Username, _smtpOptions.Password),
            Timeout = 15_000
        };

        try
        {
            await client.SendMailAsync(message, ct);
            _logger.LogInformation("Email '{Subject}' sent via SMTP to {Recipient}.", subject, toEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email via SMTP host {Host}:{Port}.", _smtpOptions.Host, _smtpOptions.Port);
            throw new InvalidOperationException(
                "Unable to send email. Please verify your SMTP configuration and try again.",
                ex);
        }
    }

    private void ValidateConfiguration()
    {
        if (string.IsNullOrWhiteSpace(_smtpOptions.Host) ||
            _smtpOptions.Port <= 0 ||
            string.IsNullOrWhiteSpace(_smtpOptions.Username) ||
            string.IsNullOrWhiteSpace(_smtpOptions.Password) ||
            string.IsNullOrWhiteSpace(_smtpOptions.FromEmail) ||
            _smtpOptions.Username.StartsWith("REPLACE_", StringComparison.OrdinalIgnoreCase) ||
            _smtpOptions.Password.StartsWith("REPLACE_", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "SMTP settings are not configured. Set SMTP_HOST, SMTP_PORT, SMTP_USERNAME, SMTP_PASSWORD, and SMTP_FROM_EMAIL in .env.");
        }
    }
}
