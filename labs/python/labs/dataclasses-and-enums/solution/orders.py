"""Orders of a small shop, as records that check themselves."""

import json
from dataclasses import asdict, dataclass, field
from enum import Enum

# lab:begin Write Status, Line, Address, MOVES, Order, to_json and from_json.


class Status(Enum):
    OPEN = "open"
    PAID = "paid"
    SHIPPED = "shipped"
    CANCELLED = "cancelled"


MOVES = {
    Status.OPEN: {Status.PAID, Status.CANCELLED},
    Status.PAID: {Status.SHIPPED, Status.CANCELLED},
    Status.SHIPPED: set(),
    Status.CANCELLED: set(),
}


@dataclass(frozen=True)
class Line:
    sku: str
    quantity: int
    cents: int

    def __post_init__(self):
        if self.quantity < 1:
            raise ValueError(f"quantity must be at least 1, got {self.quantity}")
        if self.cents < 0:
            raise ValueError(f"cents must not be negative, got {self.cents}")

    @property
    def total(self):
        return self.quantity * self.cents


@dataclass(frozen=True)
class Address:
    name: str
    city: str
    note: str = ""


@dataclass
class Order:
    id: int
    address: Address
    lines: list[Line] = field(default_factory=list)
    status: Status = Status.OPEN

    @property
    def total(self):
        return sum(line.total for line in self.lines)

    def move_to(self, status):
        if status not in MOVES[self.status]:
            raise ValueError(f"an order cannot go from {self.status.value} to {status.value}")
        self.status = status


def to_json(order):
    return json.dumps({**asdict(order), "status": order.status.value}, ensure_ascii=False)


def from_json(text):
    data = json.loads(text)
    return Order(
        id=data["id"],
        address=Address(**data["address"]),
        lines=[Line(**line) for line in data["lines"]],
        status=Status(data["status"]),
    )
# lab:end
