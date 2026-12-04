import tkinter as tk
import queue
import threading
from tkinter import filedialog, messagebox, ttk

from email_sender import EmailSender, EmailValidationError, SMTPConnectionError, SMTPAuthenticationError


BG = "#f3f6fb"
INK = "#172b4d"
MUTED = "#62748e"
ACCENT = "#1769e0"


class EmailClientApp:
    def __init__(self, root):
        self.root = root
        self.root.title("Email Client | Student Mail")
        self.root.geometry("1020x800")
        self.root.minsize(820, 680)
        self.root.configure(bg=BG)
        self.attachments = []
        self.variables = {}
        self.results = queue.Queue()
        self.test_button = None
        self._build_ui()
        self._update_subject()
        self._update_body()
        self.root.after(100, self._poll_results)

    def _build_ui(self):
        style = ttk.Style()
        style.theme_use("clam")
        style.configure("TFrame", background=BG)
        style.configure("Card.TLabelframe", background="white", bordercolor="#dce4ef")
        style.configure("Card.TLabelframe.Label", background="white", foreground=INK, font=("Segoe UI", 10, "bold"))
        style.configure("TLabel", background="white", foreground=INK, font=("Segoe UI", 9))
        style.configure("TEntry", padding=7)
        style.configure("TCombobox", padding=6)
        style.configure("TButton", padding=(11, 8), font=("Segoe UI", 9, "bold"))
        style.configure("Accent.TButton", background=ACCENT, foreground="white")
        style.map("Accent.TButton", background=[("active", "#0f55bd"), ("disabled", "#93acd0")])

        header = tk.Frame(self.root, bg=INK, padx=24, pady=17)
        header.pack(fill="x")
        tk.Label(header, text="Email Client", bg=INK, fg="white", font=("Segoe UI", 20, "bold")).pack(anchor="w")
        tk.Label(header, text="Send a personalized student email securely", bg=INK, fg="#c8d7ee",
                 font=("Segoe UI", 10)).pack(anchor="w", pady=(3, 0))

        content = ttk.Frame(self.root, padding=(22, 14, 22, 18))
        content.pack(fill="both", expand=True)
        content.columnconfigure(0, weight=1)
        content.rowconfigure(2, weight=1)

        smtp = ttk.LabelFrame(content, text="  SMTP account  ", style="Card.TLabelframe", padding=12)
        smtp.grid(row=0, column=0, sticky="ew", pady=(0, 10))
        smtp.columnconfigure(1, weight=1)
        smtp.columnconfigure(3, weight=1)
        self._field(smtp, "School email", "sender", 0, 0)
        self._field(smtp, "Password / App Password", "password", 0, 2, show="*")
        self._field(smtp, "SMTP server", "server", 1, 0)
        self._field(smtp, "Port", "port", 1, 2)
        ttk.Label(smtp, text="Security").grid(row=2, column=0, sticky="w", padx=(0, 8), pady=5)
        self.security = tk.StringVar(value="STARTTLS")
        ttk.Combobox(smtp, textvariable=self.security, state="readonly",
                     values=("STARTTLS", "SSL/TLS (implicit)", "None"), width=25).grid(
                         row=2, column=1, sticky="ew", pady=5)
        self.test_button = ttk.Button(smtp, text="Test SMTP Connection", command=self._test_connection)
        self.test_button.grid(row=2, column=3, sticky="e", pady=5)

        student = ttk.LabelFrame(content, text="  Student information  ", style="Card.TLabelframe", padding=12)
        student.grid(row=1, column=0, sticky="ew", pady=(0, 10))
        student.columnconfigure(1, weight=1)
        student.columnconfigure(3, weight=1)
        self._field(student, "Student ID (MSSV)", "student_id", 0, 0)
        self._field(student, "Full name", "name", 0, 2)
        self._field(student, "Class", "class", 1, 0)
        self._field(student, "Personal recipient email", "recipient", 1, 2)
        ttk.Label(student, text="Subject").grid(row=2, column=0, sticky="w", padx=(0, 8), pady=5)
        self.subject = tk.StringVar()
        ttk.Entry(student, textvariable=self.subject, state="readonly").grid(
            row=2, column=1, columnspan=3, sticky="ew", pady=5)
        self.variables["student_id"].trace_add("write", self._update_subject)
        self.variables["name"].trace_add("write", self._update_subject)
        for key in ("name", "student_id", "class", "recipient"):
            self.variables[key].trace_add("write", self._update_body)

        message = ttk.LabelFrame(content, text="  Email message  ", style="Card.TLabelframe", padding=12)
        message.grid(row=2, column=0, sticky="nsew", pady=(0, 10))
        message.rowconfigure(0, weight=1)
        message.columnconfigure(0, weight=1)
        self.body = tk.Text(message, wrap="word", height=11, font=("Segoe UI", 10),
                            relief="solid", bd=1, padx=10, pady=9, undo=True)
        self.body.grid(row=0, column=0, sticky="nsew")
        scroll = ttk.Scrollbar(message, orient="vertical", command=self.body.yview)
        scroll.grid(row=0, column=1, sticky="ns")
        self.body.configure(yscrollcommand=scroll.set)
        self.body.bind("<<Modified>>", self._mark_custom_body)

        files = ttk.LabelFrame(content, text="  Attachments  ", style="Card.TLabelframe", padding=10)
        files.grid(row=3, column=0, sticky="ew", pady=(0, 10))
        files.columnconfigure(0, weight=1)
        self.file_list = tk.Listbox(files, height=3, selectmode=tk.EXTENDED, font=("Segoe UI", 9),
                                    relief="solid", bd=1, activestyle="none")
        self.file_list.grid(row=0, column=0, rowspan=2, sticky="ew", padx=(0, 12))
        ttk.Button(files, text="Browse Attachment", command=self._browse).grid(row=0, column=1, sticky="ew", pady=2)
        ttk.Button(files, text="Remove selected", command=self._remove_attachment).grid(row=1, column=1, sticky="ew", pady=2)

        footer = ttk.Frame(content)
        footer.grid(row=4, column=0, sticky="ew")
        footer.columnconfigure(0, weight=1)
        self.status = tk.StringVar(value="Ready")
        ttk.Label(footer, textvariable=self.status, foreground=MUTED).grid(row=0, column=0, sticky="w")
        self.send_button = ttk.Button(footer, text="Send Email", style="Accent.TButton", command=self._send)
        self.send_button.grid(row=0, column=1, padx=(8, 8))
        ttk.Button(footer, text="Clear", command=self._clear).grid(row=0, column=2)

    def _field(self, parent, label, key, row, column, show=None):
        ttk.Label(parent, text=label).grid(row=row, column=column, sticky="w", padx=(0, 8), pady=5)
        value = tk.StringVar()
        self.variables[key] = value
        ttk.Entry(parent, textvariable=value, show=show).grid(
            row=row, column=column + 1, sticky="ew", padx=(0, 14), pady=5)

    def _update_subject(self, *_):
        self.subject.set("{} - {}".format(self.variables["student_id"].get().strip(),
                                          self.variables["name"].get().strip()))

    def _update_body(self, *_):
        if getattr(self, "_custom_body", False):
            return
        values = {key: self.variables[key].get().strip()
                  for key in ("name", "student_id", "class", "recipient")}
        text = ("Dear thầy,\n\nEm xin gửi thầy thông tin sinh viên:\n\n"
                "Họ và tên: {name}\nMSSV: {student_id}\nLớp: {class}\n"
                "Email cá nhân: {recipient}\n\nEm xin cảm ơn thầy!").format(**values)
        self.body.delete("1.0", "end")
        self.body.insert("1.0", text)
        self.body.edit_modified(False)

    def _mark_custom_body(self, _event):
        if self.body.edit_modified():
            self._custom_body = True
            self.body.edit_modified(False)

    def _browse(self):
        for path in filedialog.askopenfilenames(title="Choose attachments"):
            if path not in self.attachments:
                self.attachments.append(path)
                self.file_list.insert("end", path)

    def _remove_attachment(self):
        for index in reversed(self.file_list.curselection()):
            self.file_list.delete(index)
            del self.attachments[index]

    def _settings(self):
        return {key: value.get().strip() for key, value in self.variables.items()}

    def _test_connection(self):
        try:
            EmailSender.validate_settings(self._settings(), require_message=False)
        except EmailValidationError as exc:
            messagebox.showwarning("Missing information", str(exc), parent=self.root)
            return
        self._busy(True, "Testing SMTP connection...")
        settings = self._settings()
        security = self.security.get()
        threading.Thread(target=self._run_connection_test, args=(settings, security), daemon=True).start()

    def _run_connection_test(self, settings, security):
        try:
            EmailSender.test_connection(settings, security)
        except Exception as exc:
            self.results.put(("error", exc, "Connection test failed"))
        else:
            self.results.put(("connection", None, None))

    def _send(self):
        try:
            EmailSender.validate_settings(self._settings(), self.body.get("1.0", "end-1c"))
        except EmailValidationError as exc:
            messagebox.showwarning("Missing or invalid information", str(exc), parent=self.root)
            return
        self._busy(True, "Sending email...")
        settings = self._settings()
        security = self.security.get()
        subject = self.subject.get()
        body = self.body.get("1.0", "end-1c")
        attachments = list(self.attachments)
        threading.Thread(target=self._run_send, args=(settings, security, subject, body, attachments),
                         daemon=True).start()

    def _run_send(self, settings, security, subject, body, attachments):
        try:
            EmailSender.send(settings, security, subject, body, attachments)
        except Exception as exc:
            self.results.put(("error", exc, "Email was not sent"))
        else:
            self.results.put(("sent", None, None))

    def _poll_results(self):
        try:
            while True:
                kind, error, title = self.results.get_nowait()
                if kind == "error":
                    self._show_send_error(error, title)
                elif kind == "connection":
                    self.status.set("SMTP connection succeeded.")
                    messagebox.showinfo("SMTP connection",
                                        "SMTP authentication and connection succeeded.", parent=self.root)
                else:
                    self.status.set("Email accepted by the SMTP server.")
                    messagebox.showinfo("Email sent",
                                        "The SMTP server confirmed the message was sent.", parent=self.root)
                self._busy(False, self.status.get() if kind == "sent" else "Ready")
        except queue.Empty:
            pass
        self.root.after(100, self._poll_results)

    def _show_send_error(self, exc, title):
        self.status.set("Operation failed.")
        if isinstance(exc, SMTPAuthenticationError):
            detail = "SMTP authentication failed. Check the school email and password/App Password."
        elif isinstance(exc, SMTPConnectionError):
            detail = "Could not connect to SMTP. Check server, port, security mode, network and certificate."
        else:
            detail = str(exc)
        messagebox.showerror(title, detail, parent=self.root)

    def _busy(self, busy, text):
        self.send_button.configure(state="disabled" if busy else "normal")
        self.test_button.configure(state="disabled" if busy else "normal")
        self.status.set(text)

    def _clear(self):
        for key, value in self.variables.items():
            value.set("")
        self.security.set("STARTTLS")
        self.attachments.clear()
        self.file_list.delete(0, "end")
        self._custom_body = False
        self._update_body()
        self.status.set("Ready")


if __name__ == "__main__":
    root = tk.Tk()
    EmailClientApp(root)
    root.mainloop()
