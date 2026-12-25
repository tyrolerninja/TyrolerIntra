namespace TirolerbandAalburg.Web.Services;

public interface IEmailService
{
    Task SendPasswordResetAsync(string toEmail, string toName, string resetUrl);
    Task SendRsvpReminderAsync(string toEmail, string toName, string venueName, DateOnly gigDate);
    Task SendBookingInquiryAsync(string fromName, string fromEmail, string? phone,
        string dateOrPeriod, string eventType, string message);
    Task<int> SendManyAsync(IEnumerable<EmailMessage> messages);
}
