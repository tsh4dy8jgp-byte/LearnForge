"""Two ways to send a mail. The worker calls send(to, subject, text, key)."""

import logging
import smtplib
import ssl
from email.message import EmailMessage
from email.utils import formatdate
from hashlib import sha256
from urllib.parse import unquote, urlsplit

log = logging.getLogger("booking.mail")


class LogMailer:
    """Writes mails to the log. Good for development."""

    def send(self, to, subject, text, key):
        log.info("mail_not_sent", extra={"data": {"to": to, "subject": subject, "key": key}})


class SmtpMailer:
    """smtp://mail:1025 inside of a cluster, smtps://user:password@host:465 or smtp+starttls://user:password@host:587 outside."""

    def __init__(self, url, sender, timeout=10):
        self.url, self.sender, self.timeout = urlsplit(url), sender, timeout
        if self.url.scheme not in ("smtp", "smtps", "smtp+starttls") or not self.url.hostname:
            raise RuntimeError("SMTP_URL must look like smtp://host:port, smtps://… or smtp+starttls://…")

    def send(self, to, subject, text, key):
        message = EmailMessage()
        message["From"], message["To"], message["Subject"], message["Date"] = self.sender, to, subject, formatdate()
        # The same job always has the same ID, so a repeated mail can be recognised.
        message["Message-ID"] = f"<{sha256(key.encode()).hexdigest()[:32]}@{self.sender.rpartition('@')[2]}>"
        message.set_content(text)
        with self.connect() as server:
            if self.url.username:
                server.login(unquote(self.url.username), unquote(self.url.password or ""))
            server.send_message(message)

    def connect(self):
        # Without a name smtplib asks the network for one, and on some computers that takes half a minute.
        host, port, name = self.url.hostname, self.url.port, self.sender.rpartition("@")[2]
        if self.url.scheme == "smtps":
            return smtplib.SMTP_SSL(host, port or 465, local_hostname=name, timeout=self.timeout, context=ssl.create_default_context())
        server = smtplib.SMTP(host, port or 587, local_hostname=name, timeout=self.timeout)
        if self.url.scheme == "smtp+starttls":
            server.starttls(context=ssl.create_default_context())
        return server
