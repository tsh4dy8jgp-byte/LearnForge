"""The rules for bookings. Nothing here knows about HTTP. The caller commits."""

from sqlalchemy import delete, func, select, update

from .jobs import enqueue
from .models import Booking, User, Workshop


class Unknown(Exception):
    """There is no such thing for this person."""


class Conflict(Exception):
    """The request is clear, but it does not fit the present state."""


def lock(session, workshop_id, now):
    """Lock one workshop until the end of the transaction. All changes of its bookings happen one after the other."""
    if session.execute(update(Workshop).where(Workshop.id == workshop_id).values(version=Workshop.version + 1)).rowcount == 0:
        raise Unknown("There is no such workshop.")
    workshop = session.get(Workshop, workshop_id, populate_existing=True)
    if workshop.starts <= now:
        raise Conflict("The workshop has started already.")
    return workshop


def mail(session, booking_id, user, workshop, subject, now):
    enqueue(session, {"to": user.email, "subject": subject, "text": f"{workshop.title}, {workshop.starts:%Y-%m-%d %H:%M} UTC", "key": f"booking-{booking_id}-{subject}"}, now)


def book(session, user, workshop_id, now):
    """Book a place, or join the waiting list. Return the status."""
    workshop = lock(session, workshop_id, now)
    if session.scalar(select(Booking.id).where(Booking.workshop_id == workshop_id, Booking.user_id == user.id)):
        raise Conflict("You have booked this workshop already.")
    taken = session.scalar(select(func.count(Booking.id)).where(Booking.workshop_id == workshop_id, Booking.status == "booked"))
    booking = Booking(workshop_id=workshop_id, user_id=user.id, status="booked" if taken < workshop.places else "waiting")
    session.add(booking)
    session.flush()
    mail(session, booking.id, user, workshop, "Your place is booked" if booking.status == "booked" else "You are on the waiting list", now)
    return booking.status


def cancel(session, user, workshop_id, now):
    """Give the place back. The first person waiting gets it in the same transaction."""
    workshop = lock(session, workshop_id, now)
    status = session.scalar(select(Booking.status).where(Booking.workshop_id == workshop_id, Booking.user_id == user.id))
    if status is None:
        raise Unknown("You have not booked this workshop.")
    session.execute(delete(Booking).where(Booking.workshop_id == workshop_id, Booking.user_id == user.id))
    if status == "booked":
        following = session.scalar(select(Booking).where(Booking.workshop_id == workshop_id, Booking.status == "waiting").order_by(Booking.id).limit(1))
        if following:
            following.status = "booked"
            mail(session, following.id, session.get(User, following.user_id), workshop, "You have moved up", now)


def coming(now):
    """A query for (Workshop, number of booked places) of all coming workshops."""
    taken = select(func.count(Booking.id)).where(Booking.workshop_id == Workshop.id, Booking.status == "booked").scalar_subquery()
    return select(Workshop, taken).where(Workshop.starts > now)


def bookings_of(user):
    """A query for (Booking, Workshop) of one person."""
    return select(Booking, Workshop).join(Workshop).where(Booking.user_id == user.id).order_by(Workshop.starts, Workshop.id)
