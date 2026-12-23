"""Analyse sales. A sale is {"day": "mon", "item": "tea", "qty": 2, "price": 350}, with prices in cents."""


def revenue(sales):
    """Return the sum of quantity times price."""
    # lab:begin Add up one product for each sale.
    return sum(sale["qty"] * sale["price"] for sale in sales)
    # lab:end


def count_items(sales):
    """Return a dictionary from item to the number of pieces sold."""
    # lab:begin The counting pattern, with get or Counter. Add qty, not 1.
    result = {}
    for sale in sales:
        result[sale["item"]] = result.get(sale["item"], 0) + sale["qty"]
    return result
    # lab:end


def by_day(sales):
    """Return a dictionary from day to the items of that day, in order and without duplicates."""
    # lab:begin The grouping pattern. Add an item only when it is not in the list yet.
    result = {}
    for sale in sales:
        items = result.setdefault(sale["day"], [])
        if sale["item"] not in items:
            items.append(sale["item"])
    return result
    # lab:end


def best_seller(sales):
    """Return the item with the most pieces. A tie goes to the first in the alphabet. No sales: None."""
    # lab:begin Use count_items and then min or sorted with a tuple as the key.
    counts = count_items(sales)
    return min(counts, key=lambda item: (-counts[item], item)) if counts else None
    # lab:end


def never_sold(catalogue, sales):
    """Return the items of the catalogue that were not sold, sorted."""
    # lab:begin Two sets and a minus sign.
    return sorted(set(catalogue) - {sale["item"] for sale in sales})
    # lab:end


def index_by(rows, key):
    """Return a dictionary from row[key] to the row. Raise ValueError when a key appears twice."""
    # lab:begin raise ValueError("...") stops with an error message of your own.
    result = {}
    for row in rows:
        if row[key] in result:
            raise ValueError(f"{key} {row[key]!r} appears twice")
        result[row[key]] = row
    return result
    # lab:end


def anagrams(words):
    """Return groups of words with the same letters, only groups of two or more, in order of first appearance."""
    # lab:begin "tea" and "eat" have the same sorted letters. "".join(sorted(word)) can be a key.
    groups = {}
    for word in words:
        groups.setdefault("".join(sorted(word)), []).append(word)
    return [group for group in groups.values() if len(group) > 1]
    # lab:end
