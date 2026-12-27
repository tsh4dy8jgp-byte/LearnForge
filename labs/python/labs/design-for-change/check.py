import ast
import contextlib
import importlib.util
import io
import tempfile
import unittest
from dataclasses import FrozenInstanceError
from pathlib import Path

import adapters
import app
import core

HERE = Path(__file__).parent / "solution"
spec = importlib.util.spec_from_file_location("legacy_original", HERE / "legacy.py")
legacy = importlib.util.module_from_spec(spec)
spec.loader.exec_module(legacy)


def order(kind="regular", *items):
    return core.Order("1", "Ana", kind, tuple(core.Item(*item) for item in items or [("tea", 350, 2)]))


def imports(path):
    for node in ast.walk(ast.parse(Path(path).read_text(encoding="utf-8"))):
        if isinstance(node, ast.Import):
            yield from (name.name.split(".")[0] for name in node.names)
        elif isinstance(node, ast.ImportFrom):
            yield (node.module or "").split(".")[0]


class DesignForChange(unittest.TestCase):
    def test_data(self):
        """3. Order and Bill know their sums and cannot be changed"""
        o = order("member", ("tea", 350, 2), ("mug", 800, 1))
        self.assertEqual((o.total, o.count, core.Bill(o, 100).pay), (1500, 3, 1400))
        with self.assertRaises(FrozenInstanceError):
            o.kind = "staff"

    def test_discounts(self):
        """4. The three discounts"""
        self.assertEqual((core.member(order("member", ("x", 399, 1))), core.member(order())), (19, 0))
        self.assertEqual((core.many_items(order("a", ("x", 1, 10))), core.many_items(order("a", ("x", 1, 9)))), (300, 0))
        large = order("a", ("x", 10000, 1))
        self.assertEqual((core.large_order_on("monday")(large), core.large_order_on("sunday")(large), core.large_order_on("monday")(order())), (1000, 0, 0))

    def test_new_discount(self):
        """4. A new discount needs no change in bill_for"""
        bill = core.bill_for(order("member"), [core.member, lambda o: 100])
        self.assertEqual((bill.off, bill.pay), (135, 565))
        self.assertEqual(core.bill_for(order(), [lambda o: 9999]).off, 350, "at most half of the total")
        self.assertEqual(core.bill_for(order(), []).off, 0)

    def test_core_is_clean(self):
        """5. core.py imports nothing from the outside world, and nothing imports legacy"""
        allowed = {"collections", "dataclasses", "typing", "functools", "enum", "__future__"}
        self.assertLessEqual(set(imports("core.py")), allowed)
        self.assertFalse([n.id for n in ast.walk(ast.parse(Path("core.py").read_text(encoding="utf-8"))) if isinstance(n, ast.Name) and n.id in ("open", "print", "input")])
        for name in ("core.py", "app.py", "adapters.py", "ports.py"):
            self.assertNotIn("legacy", set(imports(name)))
        import ports
        self.assertTrue(hasattr(ports.OrderSource, "orders") and hasattr(ports.Notifier, "notify"))

    def test_any_source(self):
        """6. run_billing works with any source and any notifier"""
        class Source:
            def orders(self):
                return [order(), order("regular", ("pot", 4500, 2))]

        class Notes(list):
            def notify(self, customer, text):
                self.append((customer, text))

        notes = Notes()
        self.assertEqual(app.run_billing(Source(), notes, []), "BILLS\n1 Ana: 7.00 - 0.00 = 7.00\n1 Ana: 90.00 - 0.00 = 90.00\nSUM 97.00\n")
        self.assertEqual(notes, [("Ana", "Your bill: 90.00")])

    def test_same_as_before(self):
        """7. The same report and the same mails as before"""
        more = "\n".join(f"{n},C{n},{('regular', 'member', 'staff')[n % 3]},a:{n * 137}:{n % 12 + 1};b:{n * 11 + 1}:1" for n in range(1, 40))
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder, "orders.csv")
            path.write_text((HERE / "orders.csv").read_text(encoding="utf-8") + more + "\n", encoding="utf-8")
            for day in ("monday", "friday"):
                results = []
                for run in (lambda: legacy.run(path, day), lambda: app.run_billing(adapters.CsvOrders(path), adapters.PrintNotifier(), [core.member, core.many_items, core.large_order_on(day)])):
                    printed = io.StringIO()
                    with contextlib.redirect_stdout(printed):
                        text = run()
                    results.append((text, printed.getvalue()))
                self.assertEqual(results[0], results[1])
