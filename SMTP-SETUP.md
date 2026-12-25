# SMTP setup

The application sends booking inquiries, password-reset messages, RSVP reminders, and gig-change notifications through the SMTP server configured for its environment.

## Local development with Mailpit

Run Mailpit with its SMTP listener on `localhost:1025`, then run the web application in the `Development` environment. The local `TirolerbandAalburg.Web/appsettings.Development.json` is configured with `Smtp:Host` = `localhost`, `Smtp:Port` = `1025`, `Smtp:EnableSsl` = `false`, and empty SMTP credentials. Mail is captured by Mailpit instead of being delivered to recipients.

For a fresh checkout, copy the `Smtp` section from `TirolerbandAalburg.Web/appsettings.Development.Example.json` into your local `appsettings.Development.json`. The development settings file is ignored by version control because it can also contain local database credentials.

## Production

Configure the production SMTP server independently of Mailpit. Supply `Smtp:Host`, `Smtp:Port`, `Smtp:EnableSsl`, `Smtp:Username`, `Smtp:Password`, `Smtp:FromAddress`, and `Smtp:FromName` through deployment configuration (for example, environment variables named `Smtp__Host`, `Smtp__Port`, etc.) or the deployment's private `appsettings.Production.json`. Keep credentials in the deployment's secret store. If the server does not require authentication, leave the username empty. Set `BookingEmail` and `AppBaseUrl` for the deployment as needed.

The shared `appsettings.json` does not point to Mailpit; production must provide its own SMTP host. Do not deploy the local development settings file.
