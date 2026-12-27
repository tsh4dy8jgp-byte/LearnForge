"""The same results as slow.py, but for 200,000 items. Write the growth into each docstring."""

import heapq
from bisect import bisect_left
from collections import Counter
from itertools import accumulate


def duplicates(items):
    # lab:begin
    counts = Counter(items)
    return [item for item, count in counts.items() if count > 1]
    # lab:end


def common(first, second):
    # lab:begin
    known = set(second)
    return [item for item in first if item in known]
    # lab:end


def join_orders(orders, customers):
    # lab:begin If a customer id occurs twice, the last name counts.
    names = dict(customers)
    return [(order, names.get(customer)) for order, customer in orders]
    # lab:end


def window_sums(values, size):
    # lab:begin Add the value that comes in, subtract the one that leaves.
    if size > len(values):
        return []
    total = sum(values[:size])
    result = [total]
    for i in range(size, len(values)):
        total += values[i] - values[i - size]
        result.append(total)
    return result
    # lab:end


def count_below(ordered, limits):
    # lab:begin The module bisect
    return [bisect_left(ordered, limit) for limit in limits]
    # lab:end


def pair_with_sum(ordered, target):
    # lab:begin One index at each end. Any matching pair is fine.
    low, high = 0, len(ordered) - 1
    while low < high:
        total = ordered[low] + ordered[high]
        if total == target:
            return ordered[low], ordered[high]
        if total < target:
            low += 1
        else:
            high -= 1
    return None
    # lab:end


def range_sums(values, ranges):
    # lab:begin itertools.accumulate with initial=0
    before = list(accumulate(values, initial=0))
    return [before[stop] - before[start] for start, stop in ranges]
    # lab:end


def top(values, k):
    # lab:begin A heap of size k: O(n log k)
    return heapq.nlargest(k, values)
    # lab:end
