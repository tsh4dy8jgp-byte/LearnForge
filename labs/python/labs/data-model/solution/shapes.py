"""Two classes that feel like built-in types."""

import math


class Vector:
    def __init__(self, *parts):
        self._parts = tuple(parts)

    # lab:begin Steps 1 to 5: __repr__, __len__, __iter__, __eq__, __hash__, __add__, __sub__, __mul__, __rmul__, __abs__, __bool__
    # lab:give
    def __repr__(self):
        return f"Vector({', '.join(map(repr, self._parts))})"

    def __len__(self):
        return len(self._parts)

    def __iter__(self):
        return iter(self._parts)

    def __eq__(self, other):
        return isinstance(other, Vector) and self._parts == other._parts

    def __hash__(self):
        return hash(self._parts)

    def _pairs(self, other):
        if len(self) != len(other):
            raise ValueError(f"lengths differ: {len(self)} and {len(other)}")
        return zip(self, other)

    def __add__(self, other):
        if not isinstance(other, Vector):
            return NotImplemented
        return Vector(*(a + b for a, b in self._pairs(other)))

    def __sub__(self, other):
        if not isinstance(other, Vector):
            return NotImplemented
        return Vector(*(a - b for a, b in self._pairs(other)))

    def __mul__(self, factor):
        if not isinstance(factor, (int, float)):
            return NotImplemented
        return Vector(*(a * factor for a in self))

    __rmul__ = __mul__

    def __abs__(self):
        return math.sqrt(sum(a * a for a in self))

    def __bool__(self):
        return any(self)
    # lab:end


class Table:
    def __init__(self, columns, rows):
        self._columns = list(columns)
        self._rows = [tuple(row) for row in rows]

    # lab:begin Steps 6 and 7: __len__, __contains__, __iter__ and __getitem__ for a column name or a row number
    # lab:give
    def __len__(self):
        return len(self._rows)

    def __contains__(self, column):
        return column in self._columns

    def __iter__(self):
        for row in self._rows:
            yield dict(zip(self._columns, row))

    def __getitem__(self, key):
        if isinstance(key, int):
            return dict(zip(self._columns, self._rows[key]))
        if key not in self:
            raise KeyError(f"no column {key!r}, only {', '.join(self._columns)}")
        position = self._columns.index(key)
        return [row[position] for row in self._rows]
    # lab:end
