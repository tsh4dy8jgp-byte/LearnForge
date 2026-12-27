"""Six data structures, built by hand."""

import itertools
from collections import OrderedDict


def balanced(text):
    """Check (), [] and {}. Return None if all is well, otherwise the position of the first mistake.

    A closing bracket that does not fit counts at its own position. If brackets stay open, return the position of the last one opened.
    """
    # lab:begin Keep pairs (sign, position) on the stack.
    closes, stack = {")": "(", "]": "[", "}": "{"}, []
    for position, sign in enumerate(text):
        if sign in "([{":
            stack.append((sign, position))
        elif sign in closes:
            if not stack or stack.pop()[0] != closes[sign]:
                return position
    return stack[-1][1] if stack else None
    # lab:end


class History:
    """A value with undo and redo. A new value after an undo removes what could be redone."""

    def __init__(self, value):
        self.value = value
        self._undo, self._redo = [], []

    def set(self, value):
        # lab:begin
        self._undo.append(self.value)
        self._redo.clear()
        self.value = value
        # lab:end

    def undo(self):
        """Go one step back. Return False if there is nothing to undo."""
        # lab:begin
        if not self._undo:
            return False
        self._redo.append(self.value)
        self.value = self._undo.pop()
        return True
        # lab:end

    def redo(self):
        # lab:begin
        if not self._redo:
            return False
        self._undo.append(self.value)
        self.value = self._redo.pop()
        return True
        # lab:end


class MinHeap:
    """push and pop in O(log n). The children of position i are 2i + 1 and 2i + 2."""

    def __init__(self):
        self._items = []

    def __len__(self):
        return len(self._items)

    def push(self, item):
        # lab:begin Append the item. Then swap it with its parent (i - 1) // 2 as long as it is smaller.
        items, i = self._items, len(self._items)
        items.append(item)
        while i and items[i] < items[(i - 1) // 2]:
            parent = (i - 1) // 2
            items[i], items[parent] = items[parent], items[i]
            i = parent
        # lab:end

    def pop(self):
        """Remove and return the smallest item. Raise IndexError if the heap is empty."""
        # lab:begin Move the last item to the front. Then swap it with its smaller child as long as that child is smaller.
        items = self._items
        last = items.pop()
        if not items:
            return last
        smallest, items[0], i = items[0], last, 0
        while (child := 2 * i + 1) < len(items):
            if child + 1 < len(items) and items[child + 1] < items[child]:
                child += 1
            if not items[child] < items[i]:
                break
            items[i], items[child] = items[child], items[i]
            i = child
        return smallest
        # lab:end


class Scheduler:
    """Jobs by priority, 0 first. Equal priorities run in order of arrival. Jobs may not be comparable."""

    def __init__(self):
        self._heap, self._numbers, self._cancelled, self._names = MinHeap(), itertools.count(), set(), {}  # name: number

    def add(self, name, job, priority=5):
        """Raise ValueError if a job with this name is waiting."""
        # lab:begin Push (priority, number, name, job).
        if name in self._names:
            raise ValueError(f"{name} is already waiting")
        self._names[name] = next(self._numbers)
        self._heap.push((priority, self._names[name], name, job))
        # lab:end

    def cancel(self, name):
        """Forget a waiting job. Return False if there is none with this name."""
        # lab:begin Searching the heap is slow. Remember the number of the cancelled job, and skip it in run_next.
        number = self._names.pop(name, None)
        if number is None:
            return False
        self._cancelled.add(number)
        return True
        # lab:end

    def run_next(self):
        """Call the next job and return its result. Return None if nothing waits."""
        # lab:begin
        while len(self._heap):
            _, number, name, job = self._heap.pop()
            if number in self._cancelled:
                self._cancelled.discard(number)
                continue
            del self._names[name]
            return job()
        return None
        # lab:end


class SearchTree:
    """A binary search tree without balancing. Each key is stored once."""

    def __init__(self, keys=()):
        self._root = None  # a node is a list [key, left, right]
        for key in keys:
            self.insert(key)

    def insert(self, key):
        # lab:begin A loop is enough. Go left (index 1) or right (index 2) until the place is free.
        if self._root is None:
            self._root = [key, None, None]
            return
        node = self._root
        while node[0] != key:
            side = 1 if key < node[0] else 2
            if node[side] is None:
                node[side] = [key, None, None]
                return
            node = node[side]
        # lab:end

    def __contains__(self, key):
        # lab:begin
        node = self._root
        while node and node[0] != key:
            node = node[1 if key < node[0] else 2]
        return node is not None
        # lab:end

    def __iter__(self):
        """Yield the keys in order."""
        # lab:begin yield from helps.
        def visit(node):
            if node:
                yield from visit(node[1])
                yield node[0]
                yield from visit(node[2])

        return visit(self._root)
        # lab:end

    def at_least(self, value):
        """The smallest key >= value, or None. Do not visit all nodes."""
        # lab:begin Remember the best key so far when you go left.
        node, best = self._root, None
        while node:
            if node[0] >= value:
                best, node = node[0], node[1]
            else:
                node = node[2]
        return best
        # lab:end


class Trie:
    """Search suggestions: words with a weight."""

    def __init__(self):
        self._root = {}

    def add(self, word, weight=1):
        """Add a word. Adding it again adds up the weights."""
        # lab:begin One dictionary per letter. A key such as None can mark the end of a word.
        node = self._root
        for letter in word:
            node = node.setdefault(letter, {})
        node[None] = node.get(None, 0) + weight
        # lab:end

    def suggest(self, start, count=3):
        """The words with this start, highest weight first, equal weights alphabetically."""
        # lab:begin Walk to the node of the start. Then collect all words below it.
        node = self._root
        for letter in start:
            if letter not in node:
                return []
            node = node[letter]
        found, stack = [], [(start, node)]
        while stack:
            word, node = stack.pop()
            for letter, below in node.items():
                if letter is None:
                    found.append((-below, word))
                else:
                    stack.append((word + letter, below))
        return [word for _, word in sorted(found)[:count]]
        # lab:end


class LruCache:
    """Keeps the `limit` entries that were used last. get and put take one step each."""

    def __init__(self, limit):
        self.limit = limit
        self._data = OrderedDict()

    def get(self, key, default=None):
        # lab:begin OrderedDict.move_to_end marks an entry as just used.
        if key not in self._data:
            return default
        self._data.move_to_end(key)
        return self._data[key]
        # lab:end

    def put(self, key, value):
        # lab:begin popitem(last=False) removes the oldest entry.
        self._data[key] = value
        self._data.move_to_end(key)
        if len(self._data) > self.limit:
            self._data.popitem(last=False)
        # lab:end
