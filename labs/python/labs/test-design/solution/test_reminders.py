import pytest

from reminders import Reminder, Reminders


# lab:begin Write FakeMail and FakeClock, a fixture, and tests for steps 3 and 4.
class FakeMail:
    def __init__(self):
        self.sent, self.failures = [], 0

    def send(self, to, text):
        if self.failures:
            self.failures -= 1
            raise ConnectionError
        self.sent.append(to)


class FakeClock:
    def __init__(self):
        self.now, self.slept = 100, []

    def __call__(self):
        return self.now

    def sleep(self, seconds):
        self.slept.append(seconds)


@pytest.fixture
def world():
    mail, clock = FakeMail(), FakeClock()
    return Reminders(mail, clock, clock.sleep), mail, clock


def test_only_due_reminders_are_sent(world):
    reminders, mail, clock = world
    for name, due in (("past", 50), ("now", 100), ("later", 101)):
        reminders.add(Reminder(name, "x", due))
    assert reminders.send_due() == 2
    assert mail.sent == ["past", "now"]
    clock.now = 101
    assert reminders.send_due() == 1


def test_nothing_is_sent_twice(world):
    reminders, mail, _ = world
    reminders.add(Reminder("a", "x", 1))
    assert (reminders.send_due(), reminders.send_due(), mail.sent) == (1, 0, ["a"])


def test_waits_longer_after_each_failure(world):
    reminders, mail, clock = world
    mail.failures = 3
    reminders.add(Reminder("a", "x", 1))
    assert (reminders.send_due(), clock.slept) == (1, [1, 2, 4])


def test_failed_reminder_stays_open(world):
    reminders, mail, clock = world
    mail.failures = 4
    reminders.add(Reminder("a", "x", 1))
    assert (reminders.send_due(), clock.slept, mail.sent) == (0, [1, 2, 4], [])
    assert reminders.send_due() == 1
# lab:end
