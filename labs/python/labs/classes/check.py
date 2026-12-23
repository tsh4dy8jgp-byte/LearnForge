import unittest

from library import Book, Library, LibraryError, Member


class Classes(unittest.TestCase):
    def setUp(self):
        try:
            self.library = Library()
            self.library.add(Book("Dune", "Herbert"))
            self.ana, self.ben = Member("Ana"), Member("Ben")
        except NotImplementedError:
            self.library = None

    def need(self):
        if self.library is None:
            raise NotImplementedError

    def refused(self, words, action, *arguments):
        with self.assertRaises(LibraryError) as caught:
            action(*arguments)
        self.assertTrue(str(caught.exception).strip(), f"say what is wrong: {words}")

    def test_book(self):
        """Book: valid books only, and available is read-only"""
        self.assertEqual(Book("Emma", "Austen", 2).available, 2)
        for title, copies in (("", 1), ("  ", 1), ("Emma", 0)):
            with self.assertRaises(ValueError):
                Book(title, "Austen", copies)
        with self.assertRaises(AttributeError):
            Book("Emma", "Austen").available = 9

    def test_repr(self):
        """Book: a helpful repr"""
        self.assertEqual(repr(Book("Dune", "Herbert", 2)), "Book('Dune', 'Herbert', copies=2)")

    def test_member(self):
        """Member: loans of their own and a limit"""
        a, b = Member("Ana", limit=1), Member("Ben")
        self.assertTrue(a.can_borrow())
        a.loans.append("x")
        self.assertEqual((a.can_borrow(), b.loans), (False, []))

    def test_add_and_find(self):
        """Library: more copies of a known book, search without case"""
        self.need()
        self.library.add(Book("Dune", "Herbert", 2))
        self.assertEqual((self.library.find("dune").copies, self.library.find("Emma")), (3, None))

    def test_lend(self):
        """lend: moves one copy to the member"""
        self.need()
        self.library.lend("dune", self.ana)
        self.assertEqual((self.library.find("Dune").available, [b.title for b in self.ana.loans]), (0, ["Dune"]))

    def test_lend_errors(self):
        """lend: refuses with a reason and changes nothing"""
        self.need()
        self.refused("unknown", self.library.lend, "Emma", self.ana)
        self.library.lend("Dune", self.ana)
        self.refused("no copy left", self.library.lend, "Dune", self.ben)
        self.library.add(Book("Dune", "Herbert"))
        self.refused("twice", self.library.lend, "Dune", self.ana)
        full = Member("Cem", limit=0)
        self.refused("limit", self.library.lend, "Dune", full)
        self.assertEqual((self.library.find("Dune").available, self.ben.loans, full.loans), (1, [], []))

    def test_take_back(self):
        """take_back: the copy is available again"""
        self.need()
        self.refused("not borrowed", self.library.take_back, "Dune", self.ana)
        self.library.lend("Dune", self.ana)
        self.library.take_back("Dune", self.ana)
        self.assertEqual((self.library.find("Dune").available, self.ana.loans), (1, []))

    def test_from_lines(self):
        """from_lines: builds a library, also for subclasses"""
        class Branch(Library):
            pass
        branch = Branch.from_lines(["Dune;Herbert;2\n", "Emma;Austen;1"])
        self.assertEqual((type(branch), branch.find("Dune").copies, branch.find("emma").author), (Branch, 2, "Austen"))
