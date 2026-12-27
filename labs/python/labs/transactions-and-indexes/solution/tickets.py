"""Sell tickets correctly, even when many people click at the same moment."""

import sqlite3

SCHEMA = """
CREATE TABLE IF NOT EXISTS event (id INTEGER PRIMARY KEY, name TEXT NOT NULL, city TEXT NOT NULL, day TEXT NOT NULL,
                                  free INTEGER NOT NULL CHECK (free >= 0), version INTEGER NOT NULL DEFAULT 1);
CREATE TABLE IF NOT EXISTS booking (id INTEGER PRIMARY KEY, event_id INTEGER NOT NULL REFERENCES event(id), customer TEXT NOT NULL,
                                    created TEXT NOT NULL, cancelled INTEGER NOT NULL DEFAULT 0);
"""

QUERIES = {
    "bookings of an event": "SELECT customer FROM booking WHERE event_id = ?",
    "latest bookings of a customer": "SELECT * FROM booking WHERE customer = ? ORDER BY created DESC LIMIT 10",
    "bookings of a customer since a day": "SELECT * FROM booking WHERE customer = ? AND created >= ?",
    "events in a city from a day on": "SELECT * FROM event WHERE city = ? AND day >= ? ORDER BY day",
    "how many events in a city": "SELECT COUNT(*) FROM event WHERE city = ?",
}


def connect(path):
    """Open the database: wait up to 10 seconds for others, WAL mode, foreign keys, no automatic transactions."""
    # lab:begin timeout=10 and isolation_level=None. Then two PRAGMAs.
    # lab:give return sqlite3.connect(path)
    db = sqlite3.connect(path, timeout=10, isolation_level=None)
    db.execute("PRAGMA journal_mode = WAL")
    db.execute("PRAGMA foreign_keys = ON")
    return db
    # lab:end


class Transaction:
    """with Transaction(db): starts with BEGIN IMMEDIATE, commits at the end, and rolls back after an error."""

    def __init__(self, db):
        self.db = db

    # lab:begin __enter__ and __exit__
    def __enter__(self):
        self.db.execute("BEGIN IMMEDIATE")
        return self.db

    def __exit__(self, kind, error, trace):
        self.db.execute("COMMIT" if kind is None else "ROLLBACK")
        return False
    # lab:end


def buy(db, event_id, customer, now):
    """Take one place and write a booking. Return the number of the booking, or None if nothing is free."""
    # lab:begin UPDATE with a condition, then look at rowcount. cursor.lastrowid is the number of a new row.
    with Transaction(db):
        if not take_place(db, event_id):
            return None
        return db.execute("INSERT INTO booking (event_id, customer, created) VALUES (?, ?, ?)", (event_id, customer, now)).lastrowid
    # lab:end


def take_place(db, event_id):
    # lab:begin
    return db.execute("UPDATE event SET free = free - 1 WHERE id = ? AND free > 0", (event_id,)).rowcount == 1
    # lab:end


def cancel(db, booking_id):
    """Cancel a booking and give the place back. Return False if it does not exist or is cancelled already."""
    # lab:begin
    with Transaction(db):
        if db.execute("UPDATE booking SET cancelled = 1 WHERE id = ? AND cancelled = 0", (booking_id,)).rowcount == 0:
            return False
        db.execute("UPDATE event SET free = free + 1 WHERE id = (SELECT event_id FROM booking WHERE id = ?)", (booking_id,))
        return True
    # lab:end


class Full(Exception):
    """There is no free place."""


def transfer_booking(db, booking_id, event_id):
    """Move an active booking to another event. Raise Full, and change nothing, if that event has no free place."""
    # lab:begin An exception inside the block rolls everything back.
    with Transaction(db):
        db.execute("UPDATE event SET free = free + 1 WHERE id = (SELECT event_id FROM booking WHERE id = ? AND cancelled = 0)", (booking_id,))
        if not take_place(db, event_id):
            raise Full(event_id)
        db.execute("UPDATE booking SET event_id = ? WHERE id = ?", (event_id, booking_id))
    # lab:end


def rename_event(db, event_id, name, version):
    """Change the name if the version is still the same. Return False if somebody else was faster."""
    # lab:begin
    changed = db.execute("UPDATE event SET name = ?, version = version + 1 WHERE id = ? AND version = ?", (name, event_id, version))
    return changed.rowcount == 1
    # lab:end


def create_indexes(db):
    """At most three indexes, so that no query in QUERIES reads a whole table."""
    # lab:begin Which columns are compared with =, which with a range, and which give the order?
    db.execute("CREATE INDEX IF NOT EXISTS booking_event ON booking(event_id)")
    db.execute("CREATE INDEX IF NOT EXISTS booking_customer_created ON booking(customer, created)")
    db.execute("CREATE INDEX IF NOT EXISTS event_city_day ON event(city, day)")
    # lab:end


def import_bookings(db, rows):
    """Insert rows (event id, customer, created) all together or not at all. Return their number."""
    # lab:begin executemany
    with Transaction(db):
        return db.executemany("INSERT INTO booking (event_id, customer, created) VALUES (?, ?, ?)", rows).rowcount
    # lab:end
