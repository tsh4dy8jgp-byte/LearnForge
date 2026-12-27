"""first version of the shop"""

import sqlalchemy as sa
from alembic import op

revision = "0001"
down_revision = None


def upgrade():
    op.create_table("customer", sa.Column("id", sa.Integer, primary_key=True), sa.Column("full_name", sa.String(160), nullable=False), sa.Column("email", sa.String(200), nullable=False))
    op.create_table("purchase", sa.Column("id", sa.Integer, primary_key=True),
                    sa.Column("customer_id", sa.Integer, sa.ForeignKey("customer.id", name="fk_purchase_customer"), nullable=False), sa.Column("cents", sa.Integer, nullable=False))
    op.create_index("ix_purchase_customer_id", "purchase", ["customer_id"])


def downgrade():
    op.drop_table("purchase")
    op.drop_table("customer")
