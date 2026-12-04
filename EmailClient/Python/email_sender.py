import mimetypes
import os
import re
import smtplib
import ssl
from email.message import EmailMessage
from email.utils import parseaddr
from html import escape


class EmailValidationError(ValueError):
    pass


class SMTPAuthenticationError(ConnectionError):
    pass


class SMTPConnectionError(ConnectionError):
    pass


def _valid_email(value):
    address = parseaddr(value)[1]
    return address == value and re.fullmatch(r"[^@\s]+@[^@\s]+\.[^@\s]+", address) is not None


def _connect(settings, security):
    host = settings["server"]
    port = int(settings["port"])
    context = ssl.create_default_context()
    try:
        if security == "SSL/TLS (implicit)":
            client = smtplib.SMTP_SSL(host, port, timeout=20, context=context)
        else:
            client = smtplib.SMTP(host, port, timeout=20)
            client.ehlo()
            if security == "STARTTLS":
                client.starttls(context=context)
                client.ehlo()
        client.login(settings["sender"], settings["password"])
        return client
    except smtplib.SMTPAuthenticationError as exc:
        raise SMTPAuthenticationError("SMTP authentication failed.") from exc
    except (OSError, smtplib.SMTPException, ssl.SSLError) as exc:
        raise SMTPConnectionError("SMTP connection failed: {}".format(exc)) from exc


class EmailSender:
    @staticmethod
    def validate_settings(settings, body="", require_message=True):
        required = {
            "sender": "School email",
            "password": "Password / App Password",
            "server": "SMTP server",
            "port": "SMTP port",
        }
        if require_message:
            required.update({
                "student_id": "Student ID",
                "name": "Full name",
                "class": "Class",
                "recipient": "Personal recipient email",
            })
        missing = [label for key, label in required.items() if not settings.get(key)]
        if missing:
            raise EmailValidationError("Please complete: {}.".format(", ".join(missing)))
        if not _valid_email(settings["sender"]):
            raise EmailValidationError("Enter a valid school sender email address.")
        if settings.get("recipient"):
            if not _valid_email(settings["recipient"]):
                raise EmailValidationError("Enter a valid personal recipient email address.")
            if settings["sender"].casefold() == settings["recipient"].casefold():
                raise EmailValidationError("The personal recipient must be different from the sender.")
        try:
            port = int(settings["port"])
        except ValueError as exc:
            raise EmailValidationError("SMTP port must be a number from 1 to 65535.") from exc
        if not 1 <= port <= 65535:
            raise EmailValidationError("SMTP port must be a number from 1 to 65535.")
        if require_message and not body.strip():
            raise EmailValidationError("Email body cannot be empty.")

    @staticmethod
    def test_connection(settings, security):
        client = _connect(settings, security)
        try:
            client.noop()
        finally:
            client.quit()

    @staticmethod
    def send(settings, security, subject, body, attachments):
        EmailSender.validate_settings(settings, body)
        message = EmailMessage()
        message["From"] = settings["sender"]
        message["To"] = settings["recipient"]
        message["Subject"] = subject
        message.set_content(body)

        escaped = escape(body).replace("\n", "<br>\n")
        html = ("<!doctype html><html><body style=\"margin:0;background:#f3f6fb;"
                "font-family:Arial,sans-serif;color:#172b4d;padding:32px\">"
                "<main style=\"max-width:640px;margin:auto;background:#fff;padding:32px;"
                "border-radius:12px\"><h2 style=\"color:#1769e0\">Thông tin sinh viên</h2>"
                "<div style=\"font-size:15px;line-height:1.8\">{}</div></main></body></html>").format(escaped)
        message.add_alternative(html, subtype="html")

        for path in attachments:
            if not os.path.isfile(path):
                raise EmailValidationError("Attachment does not exist: {}".format(path))
            content_type, _ = mimetypes.guess_type(path)
            if content_type is None or "/" not in content_type:
                content_type = "application/octet-stream"
            maintype, subtype = content_type.split("/", 1)
            with open(path, "rb") as file:
                message.add_attachment(file.read(), maintype=maintype, subtype=subtype,
                                       filename=os.path.basename(path))

        client = _connect(settings, security)
        try:
            client.send_message(message)
        except smtplib.SMTPAuthenticationError as exc:
            raise SMTPAuthenticationError("SMTP authentication failed.") from exc
        except smtplib.SMTPRecipientsRefused as exc:
            raise EmailValidationError("SMTP rejected the recipient email address.") from exc
        except (OSError, smtplib.SMTPException, ssl.SSLError) as exc:
            raise SMTPConnectionError("SMTP send failed: {}".format(exc)) from exc
        finally:
            try:
                client.quit()
            except (OSError, smtplib.SMTPException):
                client.close()
