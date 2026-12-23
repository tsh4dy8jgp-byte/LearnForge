"""Joins the rules with whatever source and notifier it receives."""

import sys

import core


def run_billing(source, notifier, discounts):
    """Bill all orders, notify customers who pay more than 5000 cents, and return the report as text."""
    # lab:begin
    bills = [core.bill_for(order, discounts) for order in source.orders()]
    for bill in bills:
        if bill.pay > 5000:
            notifier.notify(bill.order.customer, f"Your bill: {euro(bill.pay)}")
    lines = [f"{b.order.id} {b.order.customer}: {euro(b.order.total)} - {euro(b.off)} = {euro(b.pay)}" for b in bills]
    return "\n".join(["BILLS", *lines, f"SUM {euro(sum(b.pay for b in bills))}"]) + "\n"
    # lab:end


def euro(cents):
    return f"{cents / 100:.2f}"


if __name__ == "__main__":
    from adapters import CsvOrders, PrintNotifier

    today = sys.argv[1] if len(sys.argv) > 1 else "monday"
    print(run_billing(CsvOrders("orders.csv"), PrintNotifier(), [core.member, core.many_items, core.large_order_on(today)]))
