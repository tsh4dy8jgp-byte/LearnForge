"""Send reminders by mail. The first version is hard to test: it reads the clock, sleeps and sends real mail."""

import smtplib
import time
from dataclasses import dataclass
from email.message import EmailMessage


@dataclass
class Reminder:
    to: str
    text: str
    due: float  # seconds, as in time.time()
    sent: bool = False


class SmtpMail:
    def send(self, to, text):
        message = EmailMessage()
        message["To"], message["Subject"] = to, "Reminder"
        message.set_content(text)
        with smtplib.SMTP("localhost") as server:
            server.send_message(message)


class Reminders:
    # lab:begin Take mail, clock and sleep as parameters. The defaults are SmtpMail(), time.time and time.sleep.
    # lab:give def __init__(self):
    # lab:give     self.open = []
    # lab:give
    # lab:give def add(self, reminder):
    # lab:give     self.open.append(reminder)
    # lab:give
    # lab:give def send_due(self):
    # lab:give     """Send what is due and return how many were sent."""
    # lab:give     count = 0
    # lab:give     for reminder in self.open:
    # lab:give         if reminder.due < time.time():
    # lab:give             SmtpMail().send(reminder.to, reminder.text)
    # lab:give             count += 1
    # lab:give     return count
    WAITS = (1, 2, 4)

    def __init__(self, mail=None, clock=time.time, sleep=time.sleep):
        self._mail = mail or SmtpMail()
        self._clock = clock
        self._sleep = sleep
        self._reminders = []

    def add(self, reminder):
        self._reminders.append(reminder)

    def send_due(self):
        """Send what is due and return how many were sent."""
        count = 0
        for reminder in self._reminders:
            if not reminder.sent and reminder.due <= self._clock() and self._deliver(reminder):
                reminder.sent = True
                count += 1
        return count

    def _deliver(self, reminder):
        for wait in (*self.WAITS, None):
            try:
                self._mail.send(reminder.to, reminder.text)
                return True
            except ConnectionError:
                if wait is not None:
                    self._sleep(wait)
        return False
    # lab:end
