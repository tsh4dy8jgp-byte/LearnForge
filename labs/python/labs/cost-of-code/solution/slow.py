"""Correct and slow. Do not change this file: the check compares your versions with it."""


def duplicates(items):
    """Items that occur more than once, each once, in order of their first occurrence."""
    result = []
    for i, item in enumerate(items):
        if item in items[i + 1:] and item not in result:
            result.append(item)
    return result


def common(first, second):
    """Items of first that also occur in second, in the order of first."""
    return [item for item in first if item in second]


def join_orders(orders, customers):
    """orders: (order id, customer id), customers: (customer id, name). Orders without a customer get None."""
    result = []
    for order, customer in orders:
        name = None
        for known, known_name in customers:
            if known == customer:
                name = known_name
        result.append((order, name))
    return result


def window_sums(values, size):
    """The sum of every group of `size` neighbours."""
    return [sum(values[i:i + size]) for i in range(len(values) - size + 1)]


def count_below(ordered, limits):
    """For each limit: how many values of the sorted list are smaller?"""
    return [sum(1 for value in ordered if value < limit) for limit in limits]


def pair_with_sum(ordered, target):
    """Two different positions of a sorted list whose values add up to target: (small, large), or None."""
    for i, a in enumerate(ordered):
        for b in ordered[i + 1:]:
            if a + b == target:
                return a, b
    return None


def range_sums(values, ranges):
    """For each (start, stop): the sum of values[start:stop]."""
    return [sum(values[start:stop]) for start, stop in ranges]


def top(values, k):
    """The k largest values, largest first."""
    values, result = list(values), []
    for _ in range(min(k, len(values))):
        largest = max(values)
        values.remove(largest)
        result.append(largest)
    return result
