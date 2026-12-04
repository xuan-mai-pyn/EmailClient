# C# Email Client

## Requirements and run

- Windows and .NET 8 SDK or newer.
- From this directory:

```powershell
dotnet run
```

Or publish a self-contained Windows desktop application with `dotnet publish -c Release -r win-x64 --self-contained true`.

## SMTP note

Enter the school's SMTP host, port, sender and password/App Password. Sending uses the requested built-in `System.Net.Mail.SmtpClient` for STARTTLS (commonly port 587) and None. Because that built-in API cannot negotiate implicit SSL/TLS, the **SSL/TLS (implicit)** option uses MailKit (commonly port 465). The connection test connects and authenticates without sending a test message. Credentials remain in memory and are not logged or persisted.

Test the SMTP connection, complete student ID, name, class and personal recipient email, edit the suggested message if needed, add/remove attachments and send. The app produces plain-text and HTML alternatives and keeps network work asynchronous so the window remains responsive.

Check the personal recipient's Inbox, Spam/Junk folder, HTML rendering and attachments. Success means the SMTP server accepted the message, not that it necessarily reached the Inbox. Capture actual application/send/received-message screenshots using the authorized school account; no screenshots are fabricated.
