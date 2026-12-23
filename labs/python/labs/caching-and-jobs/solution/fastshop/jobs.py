"""A queue in the database. Times are UTC without a time zone."""

from datetime import datetime, timedelta

from sqlalchemy import or_, select, update
from sqlalchemy.orm import Session

from .models import Job, MailSent, Order

PAUSES = [timedelta(minutes=minutes) for minutes in (1, 2, 4, 8)]
LOCK = timedelta(minutes=5)


def enqueue(session, kind, payload, now=None):
    """Add a job to the transaction of the caller. Do not commit."""
    # lab:begin
    session.add(Job(kind=kind, payload=payload, run_at=now or datetime.min))
    # lab:end


def take(engine, now):
    """Reserve the next job for five minutes and return its id, or None if there is nothing to do."""
    # lab:begin Read a candidate, then UPDATE ... WHERE id = ... and it is still free. rowcount tells whether you got it. If not, look again.
    free = (Job.state == "waiting", Job.run_at <= now, or_(Job.locked_until.is_(None), Job.locked_until <= now))
    while True:
        with Session(engine) as session, session.begin():
            id = session.scalar(select(Job.id).where(*free).order_by(Job.run_at, Job.id).limit(1))
            if id is None:
                return None
            if session.execute(update(Job).where(Job.id == id, *free).values(locked_until=now + LOCK)).rowcount == 1:
                return id
    # lab:end


def work_once(engine, handlers, now):
    """Take one job and run handlers[kind](session, payload) in one transaction with marking it as done.

    After an error try again after 1, 2, 4 and 8 minutes, then the job is dead. Return False if there was no job.
    """
    # lab:begin Catch Exception and not BaseException. A worker that is killed cannot tidy up either.
    id = take(engine, now)
    if id is None:
        return False
    try:
        with Session(engine) as session, session.begin():
            job = session.get(Job, id)
            handlers[job.kind](session, job.payload)
            job.state, job.locked_until, job.error = "done", None, None
    except Exception as error:
        with Session(engine) as session, session.begin():
            job = session.get(Job, id)
            job.error, job.locked_until = f"{type(error).__name__}: {error}", None
            if job.tries < len(PAUSES):
                job.run_at = now + PAUSES[job.tries]
            else:
                job.state = "dead"
            job.tries += 1
    return True
    # lab:end


def send_order_mail(mailer):
    """Return a handler that sends one mail for {"order_id": ...}, also if the job runs twice."""

    def handler(session, payload):
        # lab:begin mailer.send(to, text, key). The key lets the mail provider recognise a repetition after a crash at the worst moment.
        order = session.get(Order, payload["order_id"])
        if session.get(MailSent, order.id):
            return
        mailer.send(order.email, f"Thank you for order {order.id}", key=f"order-{order.id}")
        session.add(MailSent(order_id=order.id))
        # lab:end

    return handler
