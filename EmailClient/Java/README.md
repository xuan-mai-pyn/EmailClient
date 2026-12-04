# Java Email Client

## Requirements and run

- JDK 17 or newer and Maven 3.9 or newer.
- From this directory, build the executable JAR with dependencies:

```powershell
mvn clean package
java -jar target/student-email-client-1.0.0.jar
```

## Configuration and use

Set the school sender address, its password/App Password, SMTP host, port and security mode in the window. Common settings are STARTTLS on port 587 and implicit SSL/TLS on port 465; use the values published by the school. Test the connection first. Credentials are only held in memory and never logged or stored.

Fill in student ID, name, class and the student's personal recipient address. The subject is `MSSV - Họ và Tên`; edit the suggested Vietnamese plain-text message before sending if needed. Add multiple attachments with **Browse Attachment**, remove selected files, then use **Send Email**. The message includes both HTML and plain-text alternatives. The GUI uses a background worker during network operations.

Check the recipient's Inbox and Spam/Junk folder, then verify the received HTML rendering and attachments. SMTP acceptance confirms submission, not guaranteed final delivery. For the report, capture the actual Java window, its successful send notification and the real received message; do not use fabricated screenshots.
