"""Fixtures for all tests."""

from datetime import date

import pytest
from library_app import create_app


class Clock:
    """The present day. A test can change it: clock.today = date(2026, 12, 24)."""

    def __init__(self):
        self.today = date(2026, 12, 1)

    def __call__(self):
        return self.today


@pytest.fixture
def clock():
    return Clock()


@pytest.fixture
def app(clock):
    """A new application for each test."""
    # lab:begin
    return create_app({"TESTING": True, "CLOCK": clock})
    # lab:end


@pytest.fixture
def client(app):
    """A visitor without a login."""
    # lab:begin
    return app.test_client()
    # lab:end


@pytest.fixture
def login(app):
    """A function: login("ana") returns a new client that is logged in."""
    # lab:begin The passwords are "ana-password" and so on.
    def log_in(name):
        client = app.test_client()
        assert client.post("/login", json={"name": name, "password": f"{name}-password"}).status_code == 204
        return client

    return log_in
    # lab:end


@pytest.fixture
def book(login):
    """A function: book("Emma") adds a book and returns its id."""
    librarian = login("lin")
    return lambda title: librarian.post("/books", json={"title": title}).json["id"]
