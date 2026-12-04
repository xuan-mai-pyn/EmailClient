package emailclient;

import jakarta.mail.AuthenticationFailedException;
import jakarta.mail.MessagingException;
import java.awt.BorderLayout;
import java.awt.Color;
import java.awt.Dimension;
import java.awt.Font;
import java.io.File;
import java.util.ArrayList;
import java.util.List;
import java.util.concurrent.ExecutionException;
import javax.swing.BorderFactory;
import javax.swing.DefaultListModel;
import javax.swing.JButton;
import javax.swing.JComboBox;
import javax.swing.JFileChooser;
import javax.swing.JFrame;
import javax.swing.JLabel;
import javax.swing.JList;
import javax.swing.JOptionPane;
import javax.swing.JPanel;
import javax.swing.JPasswordField;
import javax.swing.JScrollPane;
import javax.swing.JTextArea;
import javax.swing.JTextField;
import javax.swing.SwingWorker;
import javax.swing.UIManager;
import javax.swing.Box;
import javax.swing.BoxLayout;
import javax.swing.filechooser.FileNameExtensionFilter;
import javax.swing.event.DocumentEvent;
import javax.swing.event.DocumentListener;
import java.awt.GridBagConstraints;
import java.awt.GridBagLayout;
import java.awt.Insets;

public final class EmailGUI extends JFrame {
    private static final Color BG = new Color(243, 246, 251);
    private static final Color INK = new Color(23, 43, 77);
    private static final Color ACCENT = new Color(23, 105, 224);
    private final JTextField sender = new JTextField();
    private final JPasswordField password = new JPasswordField();
    private final JTextField host = new JTextField();
    private final JTextField port = new JTextField("587");
    private final JComboBox<String> security = new JComboBox<>(
            new String[]{"STARTTLS", "SSL/TLS (implicit)", "None"});
    private final JTextField studentId = new JTextField();
    private final JTextField name = new JTextField();
    private final JTextField studentClass = new JTextField();
    private final JTextField recipient = new JTextField();
    private final JTextField subject = new JTextField();
    private final JTextArea body = new JTextArea(7, 40);
    private final DefaultListModel<File> attachmentModel = new DefaultListModel<>();
    private final JList<File> attachmentList = new JList<>(attachmentModel);
    private final JLabel status = new JLabel("Ready");
    private final JButton sendButton = new JButton("Send Email");

    public EmailGUI() {
        super("Email Client | Student Mail");
        setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE);
        setMinimumSize(new Dimension(790, 680));
        setSize(970, 800);
        setLocationRelativeTo(null);
        getContentPane().setBackground(BG);
        UIManager.put("Label.font", new Font("Segoe UI", Font.PLAIN, 13));
        UIManager.put("TextField.font", new Font("Segoe UI", Font.PLAIN, 13));
        UIManager.put("Button.font", new Font("Segoe UI", Font.BOLD, 12));
        buildUi();
        addSubjectListeners();
        addStudentListeners();
        updateSubject();
        updateBody();
    }

    private void buildUi() {
        JPanel root = new JPanel(new BorderLayout(0, 12));
        root.setBackground(BG);
        root.setBorder(BorderFactory.createEmptyBorder(0, 20, 18, 20));
        setContentPane(root);

        JPanel header = new JPanel();
        header.setBackground(INK);
        header.setLayout(new BoxLayout(header, BoxLayout.Y_AXIS));
        header.setBorder(BorderFactory.createEmptyBorder(18, 24, 18, 24));
        JLabel title = new JLabel("Email Client");
        title.setForeground(Color.WHITE);
        title.setFont(new Font("Segoe UI", Font.BOLD, 23));
        JLabel subtitle = new JLabel("Send a personalized student email securely");
        subtitle.setForeground(new Color(200, 215, 238));
        header.add(title);
        header.add(Box.createVerticalStrut(4));
        header.add(subtitle);
        root.add(header, BorderLayout.NORTH);

        JPanel content = new JPanel();
        content.setBackground(BG);
        content.setLayout(new BoxLayout(content, BoxLayout.Y_AXIS));
        root.add(content, BorderLayout.CENTER);

        JPanel smtp = section("SMTP account");
        addField(smtp, 0, 0, "School email", sender);
        addField(smtp, 0, 2, "Password / App Password", password);
        addField(smtp, 1, 0, "SMTP server", host);
        addField(smtp, 1, 2, "Port", port);
        addField(smtp, 2, 0, "Security", security);
        JButton test = new JButton("Test SMTP Connection");
        test.addActionListener(event -> runOperation(true));
        addField(smtp, 2, 2, "", test);
        content.add(smtp);

        JPanel student = section("Student information");
        addField(student, 0, 0, "Student ID (MSSV)", studentId);
        addField(student, 0, 2, "Full name", name);
        addField(student, 1, 0, "Class", studentClass);
        addField(student, 1, 2, "Personal recipient email", recipient);
        student.add(new JLabel("Subject"), constraints(2, 0));
        subject.setEditable(false);
        GridBagConstraints subjectConstraints = constraints(2, 1);
        subjectConstraints.gridwidth = 3;
        student.add(subject, subjectConstraints);
        content.add(student);

        JPanel message = section("Email message");
        message.setLayout(new BorderLayout(0, 6));
        body.setFont(new Font("Segoe UI", Font.PLAIN, 13));
        body.setLineWrap(true);
        body.setWrapStyleWord(true);
        body.setBorder(BorderFactory.createEmptyBorder(9, 10, 9, 10));
        message.add(new JScrollPane(body), BorderLayout.CENTER);
        content.add(message);

        JPanel files = section("Attachments");
        files.setLayout(new BorderLayout(12, 0));
        attachmentList.setVisibleRowCount(3);
        files.add(new JScrollPane(attachmentList), BorderLayout.CENTER);
        JPanel fileButtons = new JPanel();
        fileButtons.setBackground(Color.WHITE);
        fileButtons.setLayout(new BoxLayout(fileButtons, BoxLayout.Y_AXIS));
        JButton browse = new JButton("Browse Attachment");
        browse.addActionListener(event -> browseFiles());
        JButton remove = new JButton("Remove selected");
        remove.addActionListener(event -> {
            for (File file : attachmentList.getSelectedValuesList()) attachmentModel.removeElement(file);
        });
        fileButtons.add(browse);
        fileButtons.add(Box.createVerticalStrut(6));
        fileButtons.add(remove);
        files.add(fileButtons, BorderLayout.EAST);
        content.add(files);

        JPanel footer = new JPanel(new BorderLayout(8, 0));
        footer.setBackground(BG);
        footer.add(status, BorderLayout.CENTER);
        JPanel buttons = new JPanel();
        buttons.setBackground(BG);
        sendButton.setBackground(ACCENT);
        sendButton.setForeground(Color.WHITE);
        sendButton.addActionListener(event -> runOperation(false));
        JButton clear = new JButton("Clear");
        clear.addActionListener(event -> clearForm());
        buttons.add(sendButton);
        buttons.add(clear);
        footer.add(buttons, BorderLayout.EAST);
        root.add(footer, BorderLayout.SOUTH);
    }

    private JPanel section(String title) {
        JPanel panel = new JPanel(new GridBagLayout());
        panel.setBackground(Color.WHITE);
        panel.setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createTitledBorder(BorderFactory.createLineBorder(new Color(220, 228, 239)),
                        title, 0, 0, new Font("Segoe UI", Font.BOLD, 13), INK),
                BorderFactory.createEmptyBorder(7, 9, 9, 9)));
        panel.setAlignmentX(LEFT_ALIGNMENT);
        panel.setMaximumSize(new Dimension(Integer.MAX_VALUE, 180));
        return panel;
    }

    private GridBagConstraints constraints(int row, int column) {
        GridBagConstraints c = new GridBagConstraints();
        c.gridx = column;
        c.gridy = row;
        c.insets = new Insets(5, 6, 5, 8);
        c.anchor = GridBagConstraints.WEST;
        c.fill = column % 2 == 1 ? GridBagConstraints.HORIZONTAL : GridBagConstraints.NONE;
        c.weightx = column % 2 == 1 ? 1 : 0;
        return c;
    }

    private void addField(JPanel panel, int row, int column, String label, java.awt.Component field) {
        GridBagConstraints labelC = constraints(row, column);
        if (!label.isEmpty()) panel.add(new JLabel(label), labelC);
        GridBagConstraints fieldC = constraints(row, column + 1);
        fieldC.weightx = 1;
        fieldC.fill = GridBagConstraints.HORIZONTAL;
        panel.add(field, fieldC);
    }

    private void addSubjectListeners() {
        DocumentListener listener = new DocumentListener() {
            public void insertUpdate(DocumentEvent e) { updateSubject(); }
            public void removeUpdate(DocumentEvent e) { updateSubject(); }
            public void changedUpdate(DocumentEvent e) { updateSubject(); }
        };
        studentId.getDocument().addDocumentListener(listener);
        name.getDocument().addDocumentListener(listener);
    }

    private void addStudentListeners() {
        DocumentListener listener = new DocumentListener() {
            public void insertUpdate(DocumentEvent e) { updateBody(); }
            public void removeUpdate(DocumentEvent e) { updateBody(); }
            public void changedUpdate(DocumentEvent e) { updateBody(); }
        };
        studentId.getDocument().addDocumentListener(listener);
        name.getDocument().addDocumentListener(listener);
        studentClass.getDocument().addDocumentListener(listener);
        recipient.getDocument().addDocumentListener(listener);
        body.getDocument().addDocumentListener(new DocumentListener() {
            public void insertUpdate(DocumentEvent e) { customBody = true; }
            public void removeUpdate(DocumentEvent e) { customBody = true; }
            public void changedUpdate(DocumentEvent e) { customBody = true; }
        });
    }

    private boolean customBody;

    private void updateSubject() {
        subject.setText(studentId.getText().trim() + " - " + name.getText().trim());
    }

    private void updateBody() {
        if (customBody) return;
        body.setText("Dear thầy,\n\nEm xin gửi thầy thông tin sinh viên:\n\n"
                + "Họ và tên: " + name.getText().trim() + "\n"
                + "MSSV: " + studentId.getText().trim() + "\n"
                + "Lớp: " + studentClass.getText().trim() + "\n"
                + "Email cá nhân: " + recipient.getText().trim() + "\n\nEm xin cảm ơn thầy!");
        customBody = false;
    }

    private void browseFiles() {
        JFileChooser chooser = new JFileChooser();
        chooser.setMultiSelectionEnabled(true);
        if (chooser.showOpenDialog(this) == JFileChooser.APPROVE_OPTION) {
            for (File file : chooser.getSelectedFiles()) {
                if (!contains(file)) attachmentModel.addElement(file);
            }
        }
    }

    private boolean contains(File candidate) {
        for (int i = 0; i < attachmentModel.size(); i++) {
            if (attachmentModel.get(i).equals(candidate)) return true;
        }
        return false;
    }

    private EmailSender.Settings settings() {
        try {
            return new EmailSender.Settings(sender.getText().trim(), new String(password.getPassword()),
                    host.getText().trim(), Integer.parseInt(port.getText().trim()),
                    recipient.getText().trim(), (String) security.getSelectedItem());
        } catch (NumberFormatException exception) {
            throw new IllegalArgumentException("SMTP port must be a number from 1 to 65535.");
        }
    }

    private void runOperation(boolean testOnly) {
        final EmailSender.Settings config;
        final String text = body.getText();
        try {
            config = settings();
            EmailSender.validate(config, testOnly ? null : text, !testOnly);
            if (!testOnly && (studentId.getText().isBlank() || name.getText().isBlank()
                    || studentClass.getText().isBlank())) {
                throw new IllegalArgumentException("Complete student ID, full name and class.");
            }
        } catch (IllegalArgumentException exception) {
            JOptionPane.showMessageDialog(this, exception.getMessage(), "Missing or invalid information",
                    JOptionPane.WARNING_MESSAGE);
            return;
        }

        sendButton.setEnabled(false);
        status.setText(testOnly ? "Testing SMTP connection..." : "Sending email...");
        File[] files = new File[attachmentModel.size()];
        for (int i = 0; i < files.length; i++) files[i] = attachmentModel.get(i);

        new SwingWorker<Void, Void>() {
            @Override
            protected Void doInBackground() throws Exception {
                if (testOnly) EmailSender.testConnection(config);
                else EmailSender.send(config, subject.getText(), text, files);
                return null;
            }

            @Override
            protected void done() {
                sendButton.setEnabled(true);
                try {
                    get();
                    status.setText(testOnly ? "SMTP connection succeeded." : "Email accepted by SMTP server.");
                    JOptionPane.showMessageDialog(EmailGUI.this,
                            testOnly ? "SMTP connection and authentication succeeded."
                                    : "The SMTP server confirmed the message was sent.",
                            testOnly ? "Connection successful" : "Email sent", JOptionPane.INFORMATION_MESSAGE);
                } catch (InterruptedException exception) {
                    Thread.currentThread().interrupt();
                    showFailure(exception);
                } catch (ExecutionException exception) {
                    showFailure(exception.getCause());
                }
            }
        }.execute();
    }

    private void showFailure(Throwable error) {
        status.setText("Operation failed.");
        String message;
        if (error instanceof AuthenticationFailedException) {
            message = "SMTP authentication failed. Check the school email and password/App Password.";
        } else if (error instanceof MessagingException) {
            message = "SMTP connection or send failed: " + error.getMessage();
        } else {
            message = error.getMessage() == null ? "Operation failed." : error.getMessage();
        }
        JOptionPane.showMessageDialog(this, message, "Email was not sent", JOptionPane.ERROR_MESSAGE);
    }

    private void clearForm() {
        sender.setText("");
        password.setText("");
        host.setText("");
        port.setText("587");
        security.setSelectedItem("STARTTLS");
        studentId.setText("");
        name.setText("");
        studentClass.setText("");
        recipient.setText("");
        attachmentModel.clear();
        customBody = false;
        updateBody();
        status.setText("Ready");
    }
}
