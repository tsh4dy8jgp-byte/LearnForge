"""Alembic asks this file which database to use. The address comes from the environment."""

import os
import sys
from pathlib import Path

from alembic import context
from sqlalchemy import create_engine

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from models import Base  # noqa: E402

url = os.environ.get("SHOP_DATABASE_URL", "sqlite:///shop.db")
engine = create_engine(url)
with engine.connect() as connection:
    # SQLite cannot change a column. In batch mode Alembic builds a new table and copies the rows.
    context.configure(connection=connection, target_metadata=Base.metadata, render_as_batch=True, compare_type=True)
    with context.begin_transaction():
        context.run_migrations()
engine.dispose()
