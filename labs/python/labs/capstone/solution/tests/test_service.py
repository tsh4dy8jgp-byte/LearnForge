import random
from datetime import datetime

import pytest
from booking import service
from booking.models import Booking
from sqlalchemy import select

BEFORE, START = datetime(2026, 12, 24, 17, 59, 59), datetime(2026, 12, 24, 18)


def statuses(session):
    return dict(session.execute(select(Booking.user_id, Booking.status).order_by(Booking.id)).all())


def test_moves_up_in_order(app, people):
    ana, ben, cem, dia, _ = people
    with app.extensions["sessions"]() as session:
        assert [service.book(session, user, 1, BEFORE) for user in (ana, ben, cem, dia)] == ["booked", "booked", "waiting", "waiting"]
        service.cancel(session, ana, 1, BEFORE)
        assert statuses(session) == {ben.id: "booked", cem.id: "booked", dia.id: "waiting"}


def test_nothing_changes_after_the_start(app, people):
    with app.extensions["sessions"]() as session:
        for action in (service.book, service.cancel):
            with pytest.raises(service.Conflict):
                action(session, people[0], 1, START)


@pytest.mark.parametrize("seed", range(5))
def test_invariants(app, people, seed):
    """Whatever people do: never too many, and nobody waits while a place is free."""
    choice = random.Random(seed)
    with app.extensions["sessions"]() as session:
        for _ in range(40):
            user, action = choice.choice(people), choice.choice([service.book, service.cancel])
            try:
                action(session, user, 1, BEFORE)
                session.commit()
            except (service.Conflict, service.Unknown):
                session.rollback()
            states = list(statuses(session).values())
            assert states.count("booked") <= 2
            assert "waiting" not in states or states.count("booked") == 2
