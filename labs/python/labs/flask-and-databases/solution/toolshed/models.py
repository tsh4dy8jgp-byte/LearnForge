"""Tables of the tool shed."""

from datetime import datetime

from sqlalchemy import ForeignKey, Index, String, text
from sqlalchemy.orm import DeclarativeBase, Mapped, mapped_column, relationship


class Base(DeclarativeBase):
    pass


class Tool(Base):
    __tablename__ = "tool"

    id: Mapped[int] = mapped_column(primary_key=True)
    name: Mapped[str] = mapped_column(String(80), unique=True)


class Loan(Base):
    __tablename__ = "loan"

    id: Mapped[int] = mapped_column(primary_key=True)
    tool_id: Mapped[int] = mapped_column(ForeignKey("tool.id"))
    member: Mapped[str] = mapped_column(String(80), index=True)
    taken: Mapped[datetime]
    returned: Mapped[datetime | None]
    tool: Mapped[Tool] = relationship()

    # lab:begin A unique index on tool_id for rows without a return date. sqlite_where and postgresql_where take text("returned IS NULL").
    # lab:give __table_args__ = ()
    __table_args__ = (Index("one_open_loan", "tool_id", unique=True, sqlite_where=text("returned IS NULL"), postgresql_where=text("returned IS NULL")),)
    # lab:end
