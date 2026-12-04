# Email Client – Python, Java and C#

Three standalone desktop applications for preparing a student email and sending it to the student's **personal email address** through a school-configured SMTP server. No application sends to a lecturer, sends in bulk, stores credentials, or pretends to send without SMTP acceptance.

## Applications and technologies

| App | GUI | Mail implementation | Requirements |
|---|---|---|---|
| Python | Tkinter | `smtplib`, `email.message` | Python 3.10+ |
| Java | Swing | Jakarta Mail / Eclipse Angus | JDK 17+, Maven 3.9+ |
| C# | Windows Forms | `System.Net.Mail` | Windows, .NET 8+ |

Each UI has sender email/password, SMTP host/port/security, student details, a generated `MSSV - Họ và Tên` subject, editable Vietnamese message, multiple attachments, connection test, send, and clear controls. Email is MIME multipart with styled HTML and plain-text fallback. Network activity does not block the UI.

## Configure SMTP

Obtain the correct SMTP host, port, authentication requirements, and App Password policy from the school's IT department. There are intentionally no preset school credentials or hostnames.

- **STARTTLS:** typically port 587.
- **Implicit SSL/TLS:** typically port 465; supported by all three apps. C# uses MailKit for implicit TLS because `System.Net.Mail.SmtpClient` only supports STARTTLS.
- **None:** only when explicitly allowed by the SMTP administrator.

Do not use a normal account password if the school requires an App Password. Credentials are only held in process memory for the session. Use **Test SMTP Connection** before sending.

## Run

### Python

```powershell
cd EmailClient\Python
python main.py
```

No third-party packages are required. The Python distribution must include Tkinter.

### Java

Install JDK 17+ and Maven, then:

```powershell
cd EmailClient\Java
mvn clean package
java -jar target\student-email-client-1.0.0.jar
```

Maven downloads Jakarta Mail/Angus and build plugins on the first build.

### C#

On Windows with .NET 8 SDK:

```powershell
cd EmailClient\CSharp
dotnet run
```

## Use and verify delivery

1. Enter the school-authorized sender account and SMTP settings; test the connection.
2. Fill in the student's ID, name, class and **personal recipient email**. The recipient must be a valid email address different from the sender.
3. Review the generated subject and editable message.
4. Add attachments if needed and send. A success notice is shown only after the SMTP submission completes.
5. Check the personal recipient's Inbox, Spam/Junk and attachments. SMTP acceptance confirms submission, not final inbox delivery. For invalid-recipient tests, use a test account or a deliberately invalid address only if permitted; do not target a lecturer.

## Practical report screenshots

Capture real screenshots on the target machine after configuring an authorized account:

1. Python GUI with fields populated (hide/clear the password before capture).
2. Python successful SMTP-send confirmation.
3. The actual received Python email in the personal mailbox.
4. Java GUI with fields populated (hide/clear the password).
5. Java successful SMTP-send confirmation.
6. C# GUI with fields populated (hide/clear the password).
7. C# successful SMTP-send confirmation.
8. The actual received HTML email with one or more attachments visible.

Screenshots are not included or simulated. Never include a password, App Password, or other credential in report images.

## Offline validation

Without a real school SMTP account, syntax/build and MIME generation can be checked locally, but authentication and real delivery cannot be truthfully claimed. Exercise server rejection, wrong credentials, invalid recipient, missing fields and network failure only against an authorized test mailbox/server. GUI tests require a desktop session.
