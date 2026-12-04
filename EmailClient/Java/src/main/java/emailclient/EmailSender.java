package emailclient;

import jakarta.mail.Authenticator;
import jakarta.mail.Message;
import jakarta.mail.MessagingException;
import jakarta.mail.PasswordAuthentication;
import jakarta.mail.Session;
import jakarta.mail.Transport;
import jakarta.mail.internet.InternetAddress;
import jakarta.mail.internet.MimeBodyPart;
import jakarta.mail.internet.MimeMessage;
import jakarta.mail.internet.MimeMultipart;
import jakarta.activation.DataHandler;
import jakarta.activation.FileDataSource;
import java.io.File;
import java.util.Properties;
import java.util.regex.Pattern;

public final class EmailSender {
    private static final Pattern EMAIL = Pattern.compile("^[^\\s@]+@[^\\s@]+\\.[^\\s@]+$");

    private EmailSender() { }

    public record Settings(String sender, String password, String host, int port, String recipient,
                           String security) { }

    public static void validate(Settings settings, String body, boolean requireRecipient) {
        if (settings.sender().isBlank() || settings.password().isBlank() || settings.host().isBlank()
                || (requireRecipient && settings.recipient().isBlank())) {
            throw new IllegalArgumentException("Complete the sender email, password and SMTP server"
                    + (requireRecipient ? " and recipient." : "."));
        }
        if (!EMAIL.matcher(settings.sender()).matches()
                || (requireRecipient && !EMAIL.matcher(settings.recipient()).matches())) {
            throw new IllegalArgumentException("Enter valid sender and personal recipient email addresses.");
        }
        if (requireRecipient && settings.sender().equalsIgnoreCase(settings.recipient())) {
            throw new IllegalArgumentException("The personal recipient must be different from the sender.");
        }
        if (settings.port() < 1 || settings.port() > 65535) {
            throw new IllegalArgumentException("SMTP port must be a number from 1 to 65535.");
        }
        if (body != null && body.isBlank()) {
            throw new IllegalArgumentException("Email body cannot be empty.");
        }
    }

    private static Session session(Settings settings) {
        Properties props = new Properties();
        props.put("mail.smtp.host", settings.host());
        props.put("mail.smtp.port", Integer.toString(settings.port()));
        props.put("mail.smtp.auth", "true");
        props.put("mail.smtp.connectiontimeout", "20000");
        props.put("mail.smtp.timeout", "20000");
        props.put("mail.smtp.writetimeout", "20000");
        switch (settings.security()) {
            case "SSL/TLS (implicit)" -> {
                props.put("mail.smtp.ssl.enable", "true");
                props.put("mail.smtp.starttls.enable", "false");
            }
            case "STARTTLS" -> {
                props.put("mail.smtp.starttls.enable", "true");
                props.put("mail.smtp.starttls.required", "true");
                props.put("mail.smtp.ssl.enable", "false");
            }
            default -> {
                props.put("mail.smtp.starttls.enable", "false");
                props.put("mail.smtp.ssl.enable", "false");
            }
        }
        return Session.getInstance(props, new Authenticator() {
            @Override
            protected PasswordAuthentication getPasswordAuthentication() {
                return new PasswordAuthentication(settings.sender(), settings.password());
            }
        });
    }

    public static void testConnection(Settings settings) throws MessagingException {
        validate(settings, null, false);
        Transport transport = session(settings).getTransport("smtp");
        try {
            transport.connect(settings.host(), settings.port(), settings.sender(), settings.password());
        } finally {
            if (transport.isConnected()) {
                transport.close();
            }
        }
    }

    public static void send(Settings settings, String subject, String body, File[] attachments)
            throws MessagingException {
        validate(settings, body, true);
        Session session = session(settings);
        MimeMessage message = new MimeMessage(session);
        message.setFrom(new InternetAddress(settings.sender()));
        message.setRecipient(Message.RecipientType.TO, new InternetAddress(settings.recipient()));
        message.setSubject(subject, "UTF-8");

        MimeBodyPart plain = new MimeBodyPart();
        plain.setText(body, "UTF-8");
        MimeBodyPart html = new MimeBodyPart();
        html.setContent(buildHtml(body), "text/html; charset=UTF-8");
        MimeMultipart alternative = new MimeMultipart("alternative");
        alternative.addBodyPart(plain);
        alternative.addBodyPart(html);
        MimeBodyPart messageBody = new MimeBodyPart();
        messageBody.setContent(alternative);

        MimeMultipart mixed = new MimeMultipart("mixed");
        mixed.addBodyPart(messageBody);
        for (File file : attachments) {
            if (!file.isFile()) {
                throw new IllegalArgumentException("Attachment does not exist: " + file.getAbsolutePath());
            }
            MimeBodyPart attachment = new MimeBodyPart();
            attachment.setDataHandler(new DataHandler(new FileDataSource(file)));
            attachment.setFileName(file.getName());
            mixed.addBodyPart(attachment);
        }
        message.setContent(mixed);
        Transport.send(message);
    }

    private static String buildHtml(String body) {
        String escaped = body.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")
                .replace("\"", "&quot;").replace("'", "&#39;").replace("\n", "<br>\n");
        return "<!doctype html><html><body style=\"margin:0;background:#f3f6fb;"
                + "font-family:Arial,sans-serif;color:#172b4d;padding:32px\"><main "
                + "style=\"max-width:640px;margin:auto;background:#fff;padding:32px;"
                + "border-radius:12px\"><h2 style=\"color:#1769e0\">Thông tin sinh viên</h2>"
                + "<div style=\"font-size:15px;line-height:1.8\">" + escaped
                + "</div></main></body></html>";
    }
}
