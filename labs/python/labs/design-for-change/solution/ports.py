"""What the application needs from the outside world, in its own words."""

from collections.abc import Iterable
from typing import Protocol

from core import Order


# lab:begin Two Protocols: OrderSource with orders(), and Notifier with notify(customer, text).
# lab:give class OrderSource(Protocol):
# lab:give     """Delivers orders. Add the method orders()."""
# lab:give
# lab:give
# lab:give class Notifier(Protocol):
# lab:give     """Tells a customer something. Add the method notify(customer, text)."""
class OrderSource(Protocol):
    def orders(self) -> Iterable[Order]: ...


class Notifier(Protocol):
    def notify(self, customer: str, text: str) -> None: ...
# lab:end
