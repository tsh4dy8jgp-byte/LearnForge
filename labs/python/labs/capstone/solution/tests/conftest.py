from datetime import UTC, datetime

import pytest
from booking import create_app
from booking.models import User, Workshop


class World:
    """The clock and the mail server of a test."""

    def __init__(self):
        self.now, self.sent, self.down = datetime(2026, 12, 1, 12, tzinfo=UTC), [], False

    def send(self, to, subject, text, key):
        if self.down:
            raise ConnectionError("down")
        self.sent.append((to, subject))


@pytest.fixture
def world():
    return World()


@pytest.fixture
def app(world, tmp_path):
    app = create_app({"TESTING": True, "SECRET_KEY": "test", "DATABASE_URL": f"sqlite:///{tmp_path}/test.db", "CLOCK": lambda: world.now, "MAILER": world})
    assert app.test_cli_runner().invoke(args=["init-db"]).exit_code == 0
    yield app
    app.extensions["engine"].dispose()


@pytest.fixture
def people(app):
    """Five users and one workshop with two places."""
    with app.extensions["sessions"].begin() as session:
        users = [User(email=f"{name}@example.org", password_hash="-") for name in ("ana", "ben", "cem", "dia", "eva")]
        session.add_all([*users, Workshop(id=1, title="Pottery", starts=datetime(2026, 12, 24, 18), places=2)])
    return users
