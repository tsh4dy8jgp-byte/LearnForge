"""Bills for a small restaurant. Amounts are in cents. Each function has exactly one bug."""


def subtotal(lines):
    """lines holds (name, quantity, price). Return the sum of quantity times price."""
    total = 0
    for name, quantity, price in lines:
        # lab:begin Bug 1
        # lab:give total = quantity * price
        total += quantity * price  # The total was replaced in every round instead of growing.
        # lab:end
    return total


def split_evenly(total, people):
    """Split so that the shares add up to total. The first people pay the extra cents."""
    share, rest = divmod(total, people)
    # lab:begin Bug 2
    # lab:give return [share + 1 if i <= rest else share for i in range(people)]
    return [share + 1 if i < rest else share for i in range(people)]  # i starts at 0, so <= gives one person too many the extra cent.
    # lab:end


def with_tip(total, percent):
    """Add a tip and round to a whole cent, halves up."""
    # lab:begin Bug 3
    # lab:give return total + total * percent // 100
    return total + (total * percent + 50) // 100  # // cut the fraction off instead of rounding it.
    # lab:end


# lab:begin Bug 4
# lab:give def add_order(name, quantity, price, order=[]):
# lab:give     order.append((name, quantity, price))
# lab:give     return order
def add_order(name, quantity, price, order=None):
    """Return the order with one more line. Without an order, start a new one."""
    order = [] if order is None else order  # The default list was shared by all tables.
    order.append((name, quantity, price))
    return order
# lab:end


def without_free_items(lines):
    """Return the lines that cost something."""
    # lab:begin Bug 5
    # lab:give for line in lines:
    # lab:give     if line[2] == 0:
    # lab:give         lines.remove(line)
    # lab:give return lines
    return [line for line in lines if line[2] != 0]  # Removing while looping skipped the next line and changed the caller's list.
    # lab:end


def most_expensive(lines):
    """Return the name of the item with the highest price, or None without items."""
    # lab:begin Bug 6
    # lab:give best_name, best_price = None, 0
    # lab:give for name, quantity, price in lines:
    # lab:give     if quantity * price > best_price:
    # lab:give         best_name, best_price = name, price
    # lab:give return best_name
    best_name, best_price = None, 0
    for name, _, price in lines:
        if price > best_price:  # The sum of the line was compared with a single price.
            best_name, best_price = name, price
    return best_name
    # lab:end
