"""The rules. This module knows nothing of files, mails or the calendar of the computer."""

# lab:begin Order and Bill as frozen data classes, bill_for as a pure function, discounts as functions.
# lab:give from dataclasses import dataclass
# lab:give
# lab:give
# lab:give @dataclass(frozen=True)
# lab:give class Item:
# lab:give     name: str
# lab:give     cents: int
# lab:give     count: int
# lab:give
# lab:give
# lab:give @dataclass(frozen=True)
# lab:give class Order:
# lab:give     """id, customer, kind and items (a tuple of Item). Add the properties total and count."""
# lab:give
# lab:give
# lab:give @dataclass(frozen=True)
# lab:give class Bill:
# lab:give     """order, off. Add the property pay."""
# lab:give
# lab:give
# lab:give def bill_for(order, discounts):
# lab:give     """Each discount is a function from an order to cents. Together they take off at most half of the total."""
# lab:give     raise NotImplementedError
# lab:give
# lab:give
# lab:give def member(order):
# lab:give     """Members get 5 percent, rounded down."""
# lab:give     raise NotImplementedError
# lab:give
# lab:give
# lab:give def many_items(order):
# lab:give     """300 cents from 10 items on."""
# lab:give     raise NotImplementedError
# lab:give
# lab:give
# lab:give def large_order_on(day, wanted="monday"):
# lab:give     """Return a discount: 1000 cents from a total of 10000 on, if day is the wanted day."""
# lab:give     raise NotImplementedError
from collections.abc import Callable, Iterable
from dataclasses import dataclass


@dataclass(frozen=True)
class Item:
    name: str
    cents: int
    count: int


@dataclass(frozen=True)
class Order:
    id: str
    customer: str
    kind: str
    items: tuple[Item, ...]

    @property
    def total(self) -> int:
        return sum(item.cents * item.count for item in self.items)

    @property
    def count(self) -> int:
        return sum(item.count for item in self.items)


@dataclass(frozen=True)
class Bill:
    order: Order
    off: int

    @property
    def pay(self) -> int:
        return self.order.total - self.off


Discount = Callable[[Order], int]


def bill_for(order: Order, discounts: Iterable[Discount]) -> Bill:
    """Each discount is a function from an order to cents. Together they take off at most half of the total."""
    return Bill(order, min(sum(discount(order) for discount in discounts), order.total // 2))


def member(order: Order) -> int:
    """Members get 5 percent, rounded down."""
    return order.total * 5 // 100 if order.kind == "member" else 0


def many_items(order: Order) -> int:
    """300 cents from 10 items on."""
    return 300 if order.count >= 10 else 0


def large_order_on(day: str, wanted: str = "monday") -> Discount:
    """Return a discount: 1000 cents from a total of 10000 on, if day is the wanted day."""
    return lambda order: 1000 if day == wanted and order.total >= 10000 else 0
# lab:end
