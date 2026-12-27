"""Tables of the shop."""

from datetime import datetime

from sqlalchemy import JSON, Index
from sqlalchemy.orm import DeclarativeBase, Mapped, mapped_column


class Base(DeclarativeBase):
    pass


class Order(Base):
    __tablename__ = "orders"
    __table_args__ = (Index("orders_report", "shop", "month"),)
    id: Mapped[int] = mapped_column(primary_key=True)
    shop: Mapped[str]
    month: Mapped[str]
    cents: Mapped[int]
    email: Mapped[str]


class Job(Base):
    """state is "waiting", "done" or "dead". A worker holds a job until locked_until."""

    __tablename__ = "job"
    __table_args__ = (Index("job_next", "state", "run_at"),)
    id: Mapped[int] = mapped_column(primary_key=True)
    kind: Mapped[str]
    payload: Mapped[dict] = mapped_column(JSON)
    state: Mapped[str] = mapped_column(default="waiting")
    run_at: Mapped[datetime]
    locked_until: Mapped[datetime | None]
    tries: Mapped[int] = mapped_column(default=0)
    error: Mapped[str | None]


class MailSent(Base):
    """One row for each order whose mail was sent."""

    __tablename__ = "mail_sent"
    order_id: Mapped[int] = mapped_column(primary_key=True)
