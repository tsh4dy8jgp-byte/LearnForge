"""Mails wait in the table job. They are written in the transaction of the change that they announce."""

from datetime import timedelta

from sqlalchemy import or_, select, update

from .models import Job

PAUSES = [timedelta(minutes=minutes) for minutes in (1, 2, 4, 8)]
LOCK = timedelta(minutes=5)


def enqueue(session, payload, now):
    session.add(Job(payload=payload, run_at=now))


def take(sessions, now):
    """Reserve the next job for five minutes. Return its id or None."""
    free = (Job.state == "waiting", Job.run_at <= now, or_(Job.locked_until.is_(None), Job.locked_until <= now))
    while True:
        with sessions.begin() as session:
            id = session.scalar(select(Job.id).where(*free).order_by(Job.run_at, Job.id).limit(1))
            if id is None:
                return None
            if session.execute(update(Job).where(Job.id == id, *free).values(locked_until=now + LOCK)).rowcount == 1:
                return id


def work_once(sessions, mailer, now):
    """Send one mail. Return False if nothing is due."""
    id = take(sessions, now)
    if id is None:
        return False
    with sessions() as session:
        payload = session.get(Job, id).payload
    try:
        mailer.send(payload["to"], payload["subject"], payload["text"], payload["key"])
        problem = None
    except Exception as error:
        problem = f"{type(error).__name__}: {error}"[:500]
    with sessions.begin() as session:
        job = session.get(Job, id)
        job.locked_until, job.error = None, problem
        if problem is None:
            job.state = "done"
        elif job.tries < len(PAUSES):
            job.run_at = now + PAUSES[job.tries]
        else:
            job.state = "dead"
        job.tries += 1
    return True
