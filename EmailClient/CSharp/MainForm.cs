using System.Drawing;
using System.Net.Mail;
using System.Net.Sockets;
using System.Security.Authentication;

namespace EmailClient;

internal sealed class MainForm : Form
{
    private static readonly Color Ink = Color.FromArgb(23, 43, 77);
    private static readonly Color Accent = Color.FromArgb(23, 105, 224);
    private readonly TextBox sender = new();
    private readonly TextBox password = new() { UseSystemPasswordChar = true };
    private readonly TextBox host = new();
    private readonly TextBox port = new() { Text = "587" };
    private readonly ComboBox security = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox studentId = new();
    private readonly TextBox fullName = new();
    private readonly TextBox studentClass = new();
    private readonly TextBox recipient = new();
    private readonly TextBox subject = new() { ReadOnly = true };
    private readonly TextBox body = new() { Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly ListBox attachments = new() { SelectionMode = SelectionMode.MultiExtended };
    private readonly Label status = new() { Text = "Ready", AutoSize = true };
    private readonly Button sendButton = new() { Text = "Send Email", BackColor = Accent, ForeColor = Color.White };
    private bool updatingBody;

    internal MainForm()
    {
        Text = "Email Client | Student Mail";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(800, 680);
        Size = new Size(990, 800);
        BackColor = Color.FromArgb(243, 246, 251);
        Font = new Font("Segoe UI", 9F);
        BuildUi();
        studentId.TextChanged += (_, _) => { UpdateSubject(); UpdateBody(); };
        fullName.TextChanged += (_, _) => { UpdateSubject(); UpdateBody(); };
        studentClass.TextChanged += (_, _) => UpdateBody();
        recipient.TextChanged += (_, _) => UpdateBody();
        body.TextChanged += (_, _) => { if (!updatingBody) body.Tag = "custom"; };
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20, 0, 20, 16),
            ColumnCount = 1,
            RowCount = 3,
            BackColor = BackColor
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        Controls.Add(root);

        var header = new Panel { Dock = DockStyle.Fill, BackColor = Ink, Padding = new Padding(22, 11, 12, 8) };
        var title = new Label
        {
            Text = "Email Client", ForeColor = Color.White, Font = new Font("Segoe UI", 20, FontStyle.Bold),
            AutoSize = true, Location = new Point(20, 8)
        };
        var subtitle = new Label
        {
            Text = "Send a personalized student email securely", ForeColor = Color.FromArgb(200, 215, 238),
            AutoSize = true, Location = new Point(22, 45)
        };
        header.Controls.Add(title);
        header.Controls.Add(subtitle);
        root.Controls.Add(header, 0, 0);

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            AutoScroll = true,
            Padding = new Padding(0, 12, 0, 5),
            BackColor = BackColor
        };
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 165));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 165));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 135));
        root.Controls.Add(content, 0, 1);

        var smtp = Section("SMTP account", 3);
        AddField(smtp, 0, 0, "School email", sender);
        AddField(smtp, 0, 2, "Password / App Password", password);
        AddField(smtp, 1, 0, "SMTP server", host);
        AddField(smtp, 1, 2, "Port", port);
        security.Items.AddRange(["STARTTLS", "SSL/TLS (implicit)", "None"]);
        security.SelectedIndex = 0;
        AddField(smtp, 2, 0, "Security", security);
        var test = new Button { Text = "Test SMTP Connection", AutoSize = true };
        test.Click += async (_, _) => await RunOperationAsync(true);
        AddField(smtp, 2, 2, "", test);
        content.Controls.Add(smtp, 0, 0);

        var student = Section("Student information", 3);
        AddField(student, 0, 0, "Student ID (MSSV)", studentId);
        AddField(student, 0, 2, "Full name", fullName);
        AddField(student, 1, 0, "Class", studentClass);
        AddField(student, 1, 2, "Personal recipient email", recipient);
        AddField(student, 2, 0, "Subject", subject, 3);
        content.Controls.Add(student, 0, 1);

        var message = Section("Email message", 1);
        body.Dock = DockStyle.Fill;
        body.Font = new Font("Segoe UI", 10F);
        body.Margin = new Padding(7);
        message.Controls.Add(body, 0, 1);
        content.Controls.Add(message, 0, 2);

        var files = Section("Attachments", 2);
        attachments.Dock = DockStyle.Fill;
        files.Controls.Add(attachments, 0, 1);
        files.SetRowSpan(attachments, 2);
        var fileButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        var browse = new Button { Text = "Browse Attachment", AutoSize = true };
        browse.Click += (_, _) => BrowseFiles();
        var remove = new Button { Text = "Remove selected", AutoSize = true };
        remove.Click += (_, _) =>
        {
            foreach (var item in attachments.SelectedItems.Cast<string>().ToArray())
                attachments.Items.Remove(item);
        };
        fileButtons.Controls.Add(browse);
        fileButtons.Controls.Add(remove);
        files.Controls.Add(fileButtons, 1, 1);
        files.SetRowSpan(fileButtons, 2);
        content.Controls.Add(files, 0, 3);

        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = BackColor };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.Controls.Add(status, 0, 0);
        status.Anchor = AnchorStyles.Left;
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        sendButton.AutoSize = true;
        sendButton.FlatStyle = FlatStyle.Flat;
        sendButton.Click += async (_, _) => await RunOperationAsync(false);
        var clear = new Button { Text = "Clear", AutoSize = true };
        clear.Click += (_, _) => ClearForm();
        buttons.Controls.Add(sendButton);
        buttons.Controls.Add(clear);
        footer.Controls.Add(buttons, 1, 0);
        root.Controls.Add(footer, 0, 2);
    }

    private static TableLayoutPanel Section(string title, int columns)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = columns,
            RowCount = 4,
            BackColor = Color.White,
            Padding = new Padding(9, 4, 9, 8),
            Margin = new Padding(0, 0, 0, 8)
        };
        if (columns == 1)
        {
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        }
        else
        {
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 175));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            if (columns > 2)
            {
                panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 175));
                panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            }
        }
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3F));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3F));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 33.4F));
        panel.Paint += (_, e) => ControlPaint.DrawBorder(e.Graphics, panel.ClientRectangle,
            Color.FromArgb(220, 228, 239), ButtonBorderStyle.Solid);
        panel.Tag = title;
        var heading = new Label
        {
            Text = title, Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = Ink,
            AutoSize = true, BackColor = Color.White, Anchor = AnchorStyles.Left
        };
        panel.Controls.Add(heading, 0, 0);
        panel.SetColumnSpan(heading, columns);
        return panel;
    }

    private static void AddField(TableLayoutPanel panel, int row, int column, string label,
        Control input, int columnSpan = 1)
    {
        row++;
        var labelColumn = column == 0 ? 0 : 2;
        var inputColumn = labelColumn + 1;
        if (!string.IsNullOrEmpty(label))
        {
            panel.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, labelColumn, row);
            panel.Controls.Add(input, inputColumn, row);
        }
        else
        {
            panel.Controls.Add(input, inputColumn, row);
        }
        input.Dock = DockStyle.Fill;
        input.Margin = new Padding(4, 3, 8, 3);
        if (columnSpan > 1) panel.SetColumnSpan(input, columnSpan);
    }

    private void UpdateSubject() => subject.Text = $"{studentId.Text.Trim()} - {fullName.Text.Trim()}";

    private void UpdateBody()
    {
        if (body.Tag as string == "custom") return;
        updatingBody = true;
        body.Text = $"Dear thầy,\r\n\r\nEm xin gửi thầy thông tin sinh viên:\r\n\r\n"
            + $"Họ và tên: {fullName.Text.Trim()}\r\nMSSV: {studentId.Text.Trim()}\r\n"
            + $"Lớp: {studentClass.Text.Trim()}\r\nEmail cá nhân: {recipient.Text.Trim()}\r\n\r\nEm xin cảm ơn thầy!";
        updatingBody = false;
    }

    private void BrowseFiles()
    {
        using var chooser = new OpenFileDialog { Multiselect = true, Title = "Choose attachments" };
        if (chooser.ShowDialog(this) != DialogResult.OK) return;
        foreach (var path in chooser.FileNames)
            if (!attachments.Items.Contains(path)) attachments.Items.Add(path);
    }

    private EmailSettings ReadSettings()
    {
        if (!int.TryParse(port.Text.Trim(), out var parsedPort))
            throw new ArgumentException("SMTP port must be a number from 1 to 65535.");
        return new EmailSettings(sender.Text.Trim(), password.Text, host.Text.Trim(), parsedPort,
            recipient.Text.Trim(), security.SelectedItem?.ToString() ?? "STARTTLS");
    }

    private async Task RunOperationAsync(bool testOnly)
    {
        EmailSettings settings;
        try
        {
            settings = ReadSettings();
            EmailSender.Validate(settings, testOnly ? null : body.Text);
            if (!testOnly && (string.IsNullOrWhiteSpace(studentId.Text)
                || string.IsNullOrWhiteSpace(fullName.Text) || string.IsNullOrWhiteSpace(studentClass.Text)))
                throw new ArgumentException("Complete student ID, full name and class.");
        }
        catch (ArgumentException exception)
        {
            MessageBox.Show(this, exception.Message, "Missing or invalid information",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        sendButton.Enabled = false;
        status.Text = testOnly ? "Testing SMTP connection..." : "Sending email...";
        try
        {
            if (testOnly)
            {
                await EmailSender.TestConnectionAsync(settings, CancellationToken.None);
            }
            else
            {
                var files = attachments.Items.Cast<string>().ToArray();
                await EmailSender.SendAsync(settings, subject.Text, body.Text, files, CancellationToken.None);
            }
            status.Text = testOnly ? "SMTP connection succeeded." : "Email accepted by SMTP server.";
            MessageBox.Show(this, testOnly ? "SMTP connection and authentication succeeded."
                    : "The SMTP server confirmed the message was sent.",
                testOnly ? "Connection successful" : "Email sent", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (SmtpAuthenticationException exception)
        {
            status.Text = "Operation failed.";
            MessageBox.Show(this, exception.Message, "SMTP authentication failed",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception exception) when (exception is MailKit.Net.Smtp.SmtpCommandException
            or MailKit.Net.Smtp.SmtpProtocolException)
        {
            status.Text = "Operation failed.";
            MessageBox.Show(this, exception.Message, "SMTP operation failed",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception exception) when (exception is SmtpException or IOException or SocketException
            or AuthenticationException or InvalidOperationException)
        {
            status.Text = "Operation failed.";
            MessageBox.Show(this, exception.Message, "Email was not sent",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            sendButton.Enabled = true;
        }
    }

    private void ClearForm()
    {
        sender.Clear();
        password.Clear();
        host.Clear();
        port.Text = "587";
        security.SelectedIndex = 0;
        studentId.Clear();
        fullName.Clear();
        studentClass.Clear();
        recipient.Clear();
        attachments.Items.Clear();
        body.Tag = null;
        UpdateBody();
        status.Text = "Ready";
    }
}
