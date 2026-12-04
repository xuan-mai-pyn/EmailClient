# Python Email Client

## Requirements

- Python 3.10 or later; Tkinter is included with the standard Windows installer.
- No third-party Python packages are needed.

Run the offline sender/MIME checks from this directory with `python -m unittest discover -s tests`.

## Run

From this directory:

```powershell
python main.py
```

## Configure and send

Enter the school-provided SMTP host, port, sender address and password/App Password in the window. Choose STARTTLS (commonly port 587), implicit SSL/TLS (commonly port 465), or None only when the school explicitly permits it. Use **Test SMTP Connection** before sending. The password is held in memory only and is never saved or logged.

Complete the student fields and the personal recipient address. The subject follows `MSSV - Họ và Tên`; the suggested Vietnamese message updates with student details and remains editable. Select one or multiple attachments, remove selected files if needed, and press **Send Email**. The app builds a multipart plain-text and HTML message and reports success only after SMTP accepts it.

Check the recipient's Inbox, Spam/Junk and attachment list. A successful SMTP submission does not guarantee delivery to the Inbox. Capture real screenshots of the application window and the received message after using an authorized school account; no sample screenshots or fabricated results are included.
