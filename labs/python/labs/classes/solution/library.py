"""A library that never gets into an impossible state."""


class LibraryError(Exception):
    pass


class Book:
    """Invariant: at least one copy, and 0 <= available <= copies."""

    # lab:begin Write __init__, the read-only property available, and __repr__. Keep the number of lent copies inside.
    # lab:give def __init__(self, title, author, copies=1):
    # lab:give     raise NotImplementedError
    def __init__(self, title, author, copies=1):
        if not title.strip():
            raise ValueError("a book needs a title")
        if copies < 1:
            raise ValueError("a book needs at least one copy")
        self.title, self.author, self.copies = title, author, copies
        self._lent = 0

    @property
    def available(self):
        return self.copies - self._lent

    def lend_copy(self):
        if not self.available:
            raise LibraryError(f"no copy of {self.title} is left")
        self._lent += 1

    def return_copy(self):
        self._lent -= 1

    def __repr__(self):
        return f"Book({self.title!r}, {self.author!r}, copies={self.copies})"
    # lab:end


class Member:
    """Invariant: never more loans than the limit."""

    # lab:begin Write __init__ and can_borrow. Every member needs a list of their own.
    # lab:give def __init__(self, name, limit=3):
    # lab:give     raise NotImplementedError
    def __init__(self, name, limit=3):
        self.name, self.limit = name, limit
        self.loans = []

    def can_borrow(self):
        return len(self.loans) < self.limit
    # lab:end


class Library:
    # lab:begin Write __init__, add, find, lend, take_back and the classmethod from_lines.
    # lab:give def __init__(self):
    # lab:give     raise NotImplementedError
    def __init__(self):
        self._books = []

    @classmethod
    def from_lines(cls, lines):
        library = cls()
        for line in lines:
            title, author, copies = line.strip().split(";")
            library.add(Book(title, author, int(copies)))
        return library

    def add(self, book):
        for known in self._books:
            if (known.title, known.author) == (book.title, book.author):
                known.copies += book.copies
                return
        self._books.append(book)

    def find(self, title):
        for book in self._books:
            if book.title.casefold() == title.casefold():
                return book
        return None

    def lend(self, title, member):
        # Every check comes before the first change, so an error leaves everything as it was.
        book = self.find(title)
        if book is None:
            raise LibraryError(f"{title} is not in this library")
        if book in member.loans:
            raise LibraryError(f"{member.name} already has {book.title}")
        if not member.can_borrow():
            raise LibraryError(f"{member.name} has reached the limit of {member.limit}")
        book.lend_copy()
        member.loans.append(book)

    def take_back(self, title, member):
        book = self.find(title)
        if book not in member.loans:
            raise LibraryError(f"{member.name} does not have {title}")
        member.loans.remove(book)
        book.return_copy()
    # lab:end
