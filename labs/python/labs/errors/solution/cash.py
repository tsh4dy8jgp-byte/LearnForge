"""A cash machine that explains every refusal and never loses money."""

from decimal import Decimal, InvalidOperation


class BankError(Exception):
    """Base class for the errors of this bank."""


class TemporaryError(BankError):
    """The bank is busy. Trying again can help."""


# lab:begin Define InsufficientFunds as a kind of BankError. It takes the missing amount and keeps it as .missing
# lab:give class InsufficientFunds:
# lab:give     pass
class InsufficientFunds(BankError):
    def __init__(self, missing):
        super().__init__(f"{missing} is missing")
        self.missing = missing
# lab:end


def parse_amount(text):
    """Turn "20", " 20.50 " or "20,50" into a Decimal. Raise ValueError with the text in the message otherwise."""
    # lab:begin Catch InvalidOperation from Decimal. Then refuse nan, amounts that are not positive, and fractions of a cent.
    try:
        amount = Decimal(text.strip().replace(",", "."))
    except InvalidOperation as error:
        raise ValueError(f"{text!r} is not an amount") from error
    if not amount.is_finite() or amount <= 0:
        raise ValueError(f"{text!r} is not a positive amount")
    if amount != amount.quantize(Decimal("0.01")):
        raise ValueError(f"{text!r} has more than two decimals")
    return amount
    # lab:end


def withdraw(account, amount):
    """Lower account["balance"], or raise InsufficientFunds and leave the balance as it was."""
    # lab:begin Test first, change last.
    if amount > account["balance"]:
        raise InsufficientFunds(amount - account["balance"])
    account["balance"] -= amount
    # lab:end


def deposit(account, amount):
    if account.get("closed"):
        raise BankError("the account is closed")
    account["balance"] += amount


def transfer(source, target, amount):
    """Move money. When the deposit fails, put the money back and raise the same error again."""
    # lab:begin A plain raise inside except raises the current error again.
    withdraw(source, amount)
    try:
        deposit(target, amount)
    except BankError:
        source["balance"] += amount
        raise
    # lab:end


def first_valid(texts):
    """Return the first amount that parse_amount accepts. If none is valid, raise BankError from the last ValueError."""
    # lab:begin The name in "except ValueError as error" disappears after the block, so keep the error under another name.
    last = None
    for text in texts:
        try:
            return parse_amount(text)
        except ValueError as error:
            last = error
    raise BankError("no valid amount") from last
    # lab:end


def retry(action, times):
    """Call action() up to `times` times. Retry only TemporaryError. Raise it when the last try fails."""
    # lab:begin
    for attempt in range(1, times + 1):
        try:
            return action()
        except TemporaryError:
            if attempt == times:
                raise
    # lab:end
