"""expand: first_name and last_name next to full_name"""

import sqlalchemy as sa
from alembic import op

revision = "0003"
down_revision = "0002"

# A migration describes the tables it needs by itself. It must not import models.py, because that file will change.
customer = sa.table("customer", sa.column("id", sa.Integer), sa.column("full_name", sa.String), sa.column("first_name", sa.String), sa.column("last_name", sa.String))


def upgrade():
    # lab:begin Add two columns that may be empty. Then read the rows with op.get_bind() and update them. Remove spaces around the names.
    op.add_column("customer", sa.Column("first_name", sa.String(80), nullable=True))
    op.add_column("customer", sa.Column("last_name", sa.String(80), nullable=True))
    connection = op.get_bind()
    for id, full_name in connection.execute(sa.select(customer.c.id, customer.c.full_name)).all():
        first, _, last = full_name.strip().rpartition(" ")
        connection.execute(sa.update(customer).where(customer.c.id == id).values(first_name=first.strip(), last_name=last))
    # lab:end


def downgrade():
    # lab:begin
    op.drop_column("customer", "last_name")
    op.drop_column("customer", "first_name")
    # lab:end
