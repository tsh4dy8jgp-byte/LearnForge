"""add city"""

import sqlalchemy as sa
from alembic import op

revision = "0002"
down_revision = "0001"


def upgrade():
    # lab:begin A column that may be empty, and the index ix_customer_city
    op.add_column("customer", sa.Column("city", sa.String(80), nullable=True))
    op.create_index("ix_customer_city", "customer", ["city"])
    # lab:end


def downgrade():
    # lab:begin
    op.drop_index("ix_customer_city", "customer")
    op.drop_column("customer", "city")
    # lab:end
