import os
import smtplib
import sys
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from email_sender import (
    EmailSender,
    EmailValidationError,
    SMTPAuthenticationError,
)


def valid_settings():
    return {
        "sender": "student@school.example",
        "password": "not-a-real-password",
        "server": "smtp.school.example",
        "port": "587",
        "student_id": "S123",
        "name": "Student Example",
        "class": "CS01",
        "recipient": "student.personal@example.net",
    }


class FakeSMTP:
    def __init__(self):
        self.message = None
        self.closed = False

    def send_message(self, message):
        self.message = message

    def quit(self):
        self.closed = True

    def close(self):
        self.closed = True


class EmailSenderTests(unittest.TestCase):
    def test_rejects_missing_fields_invalid_recipient_and_bad_port(self):
        with self.assertRaises(EmailValidationError):
            EmailSender.validate_settings(valid_settings() | {"recipient": "not-an-email"}, "message")
        with self.assertRaises(EmailValidationError):
            EmailSender.validate_settings(valid_settings() | {"port": "70000"}, "message")
        with self.assertRaises(EmailValidationError):
            EmailSender.validate_settings({"sender": "student@school.example"}, require_message=False)

    def test_test_connection_reports_bad_credentials_without_sending(self):
        settings = valid_settings()
        failure = smtplib.SMTPAuthenticationError(535, b"authentication failed")
        with patch("email_sender.smtplib.SMTP", side_effect=failure):
            with self.assertRaises(SMTPAuthenticationError):
                EmailSender.test_connection(settings, "STARTTLS")

    def test_send_builds_plain_html_and_multiple_attachments(self):
        settings = valid_settings()
        fake = FakeSMTP()
        with tempfile.TemporaryDirectory() as folder:
            attachments = [os.path.join(folder, name) for name in ("one.txt", "two.bin")]
            for path in attachments:
                with open(path, "wb") as file:
                    file.write(b"attachment data")

            with patch("email_sender._connect", return_value=fake):
                EmailSender.send(settings, "STARTTLS", "S123 - Student Example",
                                 "Plain text", attachments)

        self.assertEqual(fake.message.get_content_type(), "multipart/mixed")
        parts = list(fake.message.iter_parts())
        self.assertEqual(parts[0].get_content_type(), "multipart/alternative")
        self.assertEqual([part.get_content_type() for part in parts[0].iter_parts()],
                         ["text/plain", "text/html"])
        self.assertEqual(len(parts[1:]), 2)
        self.assertTrue(fake.closed)


if __name__ == "__main__":
    unittest.main()
