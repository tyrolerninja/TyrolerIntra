namespace TirolerbandAalburg.Web.Services;

public record EmailMessage(string Recipient, string RecipientName, string Subject, string Body);
