"""contract: full_name disappears"""

import sqlalchemy as sa
from alembic import op

revision = "0004"
down_revision = "0003"


def upgrade():
    # lab:begin with op.batch_alter_table("customer") as batch: ... works for SQLite and PostgreSQL.
    with op.batch_alter_table("customer") as batch:
        batch.alter_column("first_name", existing_type=sa.String(80), nullable=False)
        batch.alter_column("last_name", existing_type=sa.String(80), nullable=False)
        batch.drop_column("full_name")
    # lab:end


def downgrade():
    # lab:begin Add full_name as a column that may be empty, fill it, then forbid NULL. No space in front if there is no first name.
    op.add_column("customer", sa.Column("full_name", sa.String(160), nullable=True))
    op.execute("UPDATE customer SET full_name = trim(first_name || ' ' || last_name)")
    with op.batch_alter_table("customer") as batch:
        batch.alter_column("full_name", existing_type=sa.String(160), nullable=False)
        batch.alter_column("first_name", existing_type=sa.String(80), nullable=True)
        batch.alter_column("last_name", existing_type=sa.String(80), nullable=True)
    # lab:end
