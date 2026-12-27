"""Recursive tools, two ways to put things in order, and a puzzle solver."""

import random
from functools import cache


def flatten(items):
    """[1, [2, [3]], []] becomes [1, 2, 3]. Only lists are opened, texts and tuples stay whole."""
    # lab:begin
    result = []
    for item in items:
        if isinstance(item, list):
            result += flatten(item)
        else:
            result.append(item)
    return result
    # lab:end


def deep_get(data, path, default=None):
    """deep_get({"a": {"b": 5}}, "a.b") returns 5. Return the default if any part of the path is missing."""
    # lab:begin Take the first name, and solve the rest of the path with a smaller problem.
    name, _, rest = path.partition(".")
    if not isinstance(data, dict) or name not in data:
        return default
    return deep_get(data[name], rest, default) if rest else data[name]
    # lab:end


def merge_sort(items, key=lambda item: item):
    """Return a new sorted list. Stable, O(n log n), without sorted() or sort()."""
    # lab:begin For equal keys take the item from the left half first.
    if len(items) <= 1:
        return list(items)
    middle = len(items) // 2
    left, right = merge_sort(items[:middle], key), merge_sort(items[middle:], key)
    result, i, j = [], 0, 0
    while i < len(left) and j < len(right):
        if key(right[j]) < key(left[i]):
            result.append(right[j])
            j += 1
        else:
            result.append(left[i])
            i += 1
    return result + left[i:] + right[j:]
    # lab:end


def quickselect(items, k):
    """Return the k-th smallest item, k = 0 for the smallest. Raise IndexError for an impossible k."""
    # lab:begin Split by a random pivot into smaller, equal and larger. Go on in one part only.
    if not 0 <= k < len(items):
        raise IndexError(k)
    pivot = random.choice(items)
    smaller = [item for item in items if item < pivot]
    equal = sum(item == pivot for item in items)
    if k < len(smaller):
        return quickselect(smaller, k)
    if k < len(smaller) + equal:
        return pivot
    return quickselect([item for item in items if item > pivot], k - len(smaller) - equal)
    # lab:end


def subsets(items):
    """All selections: subsets([1, 2]) returns [[], [1], [2], [1, 2]] in any order."""
    # lab:begin Each selection contains the first item or does not contain it.
    if not items:
        return [[]]
    rest = subsets(items[1:])
    return rest + [[items[0], *some] for some in rest]
    # lab:end


def change(amount, coins):
    """The smallest number of coins that pays the amount, or None if that is impossible."""
    # lab:begin Write an inner function with @cache that solves the problem for one amount.
    @cache
    def fewest(rest):
        if rest == 0:
            return 0
        options = [fewest(rest - coin) for coin in coins if coin <= rest]
        possible = [n for n in options if n is not None]
        return min(possible) + 1 if possible else None

    return fewest(amount)
    # lab:end


def queens(n):
    """Return a list with the column of the queen in each row, or None if there is no solution."""
    # lab:begin Place row by row. Two queens attack each other in the same column or on a diagonal.
    def place(columns):
        row = len(columns)
        if row == n:
            return columns
        for column in range(n):
            if all(column != c and abs(column - c) != row - r for r, c in enumerate(columns)):
                if solution := place([*columns, column]):
                    return solution
        return None

    return place([])
    # lab:end


def walk(node):
    """Return the names of a tree in depth-first order: node first, then its parts from left to right.

    A node is a tuple (name, [parts]). The tree may be 50,000 levels deep, so use a loop with a stack.
    """
    # lab:begin
    names, stack = [], [node]
    while stack:
        name, parts = stack.pop()
        names.append(name)
        stack.extend(reversed(parts))
    return names
    # lab:end
