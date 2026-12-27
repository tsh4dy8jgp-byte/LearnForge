"""one customer for each e-mail address"""

from alembic import op

revision = "0005"
down_revision = "0004"


def upgrade():
    # lab:begin First tidy up the data with SQL, then create the constraint uq_customer_email.
    op.execute("UPDATE customer SET email = lower(trim(email))")
    op.execute("""
        UPDATE purchase SET customer_id = (
            SELECT min(same.id) FROM customer same JOIN customer mine ON mine.email = same.email WHERE mine.id = purchase.customer_id
        )
    """)
    op.execute("DELETE FROM customer WHERE id NOT IN (SELECT min(id) FROM customer GROUP BY email)")
    with op.batch_alter_table("customer") as batch:
        batch.create_unique_constraint("uq_customer_email", ["email"])
    # lab:end


def downgrade():
    # lab:begin Deleted customers cannot come back. Remove only the constraint.
    with op.batch_alter_table("customer") as batch:
        batch.drop_constraint("uq_customer_email", type_="unique")
    # lab:end
