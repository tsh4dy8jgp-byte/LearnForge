"""Workshops may cost something. Version 1.0.0 does not know the column, so it needs a default value."""

import sqlalchemy as sa
from alembic import op

revision = "0002"
down_revision = "0001"
branch_labels = None
depends_on = None


def upgrade():
    # Without this limit the migration could wait for a long query, and everybody else behind it.
    if op.get_bind().dialect.name == "postgresql":
        op.execute("SET lock_timeout = '3s'")
    op.add_column("workshop", sa.Column("price_cents", sa.Integer(), nullable=False, server_default="0"))


def downgrade():
    op.drop_column("workshop", "price_cents")
