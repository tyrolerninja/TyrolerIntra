using System.Globalization;
using System.Net;
using System.Net.Mail;

namespace TirolerbandAalburg.Web.Services;

/// <summary>
/// Sends email through the SMTP server configured for the current environment.
/// </summary>
public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<SmtpEmailService> _logger;
    private readonly string _fromAddress;
    private readonly string _fromName;
    private readonly string _bookingEmail;
    private readonly string _baseUrl;

    public SmtpEmailService(IConfiguration config, ILogger<SmtpEmailService> logger)
    {
        _config = config;
        _logger = logger;
        _fromAddress = config["Smtp:FromAddress"] ?? "noreply@tirolerbandaalburg.dk";
        _fromName = config["Smtp:FromName"] ?? "Tirolerband Aalburg";
        _bookingEmail = config["BookingEmail"] ?? "booking@tirolerbandaalburg.dk";
        _baseUrl = "https://www.tirolerbandaalburg.dk";
    }

    public async Task SendPasswordResetAsync(string toEmail, string toName, string resetUrl)
    {
        var subject = "Nulstil din adgangskode – Tirolerband Aalburg Intranet";
        var body = $"""
            Hej {toName},

            Du har bedt om at nulstille din adgangskode til Tirolerband Aalburg Intranet.

            Klik på linket herunder for at vælge en ny adgangskode:
            {resetUrl}

            Linket udløber om 1 time. Hvis du ikke har bedt om dette, kan du se bort fra denne e-mail.

            Med venlig hilsen
            Tirolerband Aalburg
            """;

        await SendAsync(toEmail, toName, subject, body);
    }

    public async Task SendRsvpReminderAsync(string toEmail, string toName, string venueName, DateOnly gigDate)
    {
        var da = new CultureInfo("da-DK");
        var dateStr = gigDate.ToString("d. MMMM yyyy", da);
        var subject = $"Husk at svare på arrangement: {venueName} {dateStr}";
        var body = $"""
            Hej {toName},

            Du har endnu ikke svaret på om du deltager i følgende arrangement:

            Spillested: {venueName}
            Dato: {dateStr}

            Log venligst ind på intranettet og registrér dit svar:
            {_baseUrl}/intranet/

            Med venlig hilsen
            Tirolerband Aalburg
            """;

        await SendAsync(toEmail, toName, subject, body);
    }

    public async Task SendBookingInquiryAsync(string fromName, string fromEmail, string? phone,
        string dateOrPeriod, string eventType, string message)
    {
        var subject = $"Ny bookingforespørgsel fra {fromName}";
        var body = $"""
            Ny bookingforespørgsel modtaget fra hjemmesiden.

            Navn: {fromName}
            E-mail: {fromEmail}
            Telefon: {phone ?? "(ikke angivet)"}
            Dato/periode: {dateOrPeriod}
            Arrangementstype: {eventType}

            Besked:
            {message}
            """;

        await SendAsync(_bookingEmail, "Tirolerband Aalburg", subject, body);
    }

    public async Task<int> SendManyAsync(IEnumerable<EmailMessage> messages)
    {
        var sent = 0;
        foreach (var message in messages)
        {
            try
            {
                await SendAsync(message.Recipient, message.RecipientName, message.Subject, message.Body);
                sent++;
            }
            catch (Exception)
            {
                // SendAsync logs the failure; continue sending to the remaining recipients.
            }
        }
        return sent;
    }

    private async Task SendAsync(string toEmail, string toName, string subject, string body)
    {
        try
        {
            var host = _config["Smtp:Host"];
            if (string.IsNullOrWhiteSpace(host))
                throw new InvalidOperationException("Smtp:Host is not configured.");
            var port = int.Parse(_config["Smtp:Port"] ?? "587");
            var enableSsl = bool.Parse(_config["Smtp:EnableSsl"] ?? "true");
            var username = _config["Smtp:Username"] ?? string.Empty;
            var password = _config["Smtp:Password"] ?? string.Empty;

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = enableSsl,
                Credentials = string.IsNullOrWhiteSpace(username) ? null : new NetworkCredential(username, password),
                DeliveryMethod = SmtpDeliveryMethod.Network
            };

            var from = new MailAddress(_fromAddress, _fromName);
            var to = new MailAddress(toEmail, toName);

            using var mail = new MailMessage(from, to)
            {
                Subject = subject,
                Body = body,
                IsBodyHtml = false
            };

            await client.SendMailAsync(mail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {Email} with subject '{Subject}'", toEmail, subject);
            throw;
        }
    }
}
