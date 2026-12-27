import json
import math
import random
import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path

sys.path.insert(0, str(Path("src").resolve()))
import minisearch as m

DOCS = {"a": "Green tea and black tea", "b": "Coffee and cake", "c": "green cake", "d": "Tea with milk. Green cups!"}


def index(docs=DOCS):
    result = m.Index()
    for id, text in docs.items():
        result.add(id, text)
    return result


def ids(query, docs=DOCS):
    return sorted(id for id, _ in index(docs).search(query))


class SearchLibrary(unittest.TestCase):
    def test_tokenize(self):
        """1. tokenize: case, accents, digits, signs"""
        self.assertEqual(m.tokenize("Crème brûlée, 2 GO! STRASSE straße don't x_y"), ["creme", "brulee", "2", "go", "strasse", "strasse", "don", "t", "x", "y"])
        self.assertEqual((m.tokenize(""), m.tokenize(" .,;")), ([], []))

    def test_index(self):
        """2. Index: add, replace, remove without a trace"""
        i = index()
        self.assertEqual((len(i), "a" in i, "z" in i), (4, True, False))
        i.add("a", "only water")
        self.assertEqual(([id for id, _ in i.search("tea")], len(i)), (["d"], 4))
        i.remove("d")
        self.assertEqual((i.search("tea"), len(i)), ([], 3))
        with self.assertRaises(KeyError):
            i.remove("d")
        fresh = index({"b": DOCS["b"], "c": DOCS["c"], "a": "only water"})
        self.assertEqual(i.search("cake"), fresh.search("cake"), "removed documents still influence the score")

    def test_rank(self):
        """3. Ranking: BM25 as in the plan"""
        def bm25(f, n, avg, documents, containing):
            return math.log(1 + (documents - containing + 0.5) / (containing + 0.5)) * f * 2.2 / (f + 1.2 * (0.25 + 0.75 * n / avg))

        avg = (5 + 3 + 2 + 5) / 4
        found = index().search("green tea")
        self.assertEqual([id for id, _ in found], ["a", "d"])
        self.assertAlmostEqual(found[0][1], bm25(1, 5, avg, 4, 3) + bm25(2, 5, avg, 4, 2))
        self.assertAlmostEqual(found[1][1], bm25(1, 5, avg, 4, 3) + bm25(1, 5, avg, 4, 2))
        self.assertEqual([id for id, _ in index({"y": "tea", "x": "tea", "z": "tea"}).search("tea", limit=2)], ["x", "y"])

    def test_queries(self):
        """4. Queries: all words, -word, phrases, OR"""
        cases = {"green": ["a", "c", "d"], "green tea": ["a", "d"], '"green tea"': ["a"], "green -tea": ["c"], "GREEN -\"green tea\"": ["c", "d"],
                 "coffee OR milk": ["b", "d"], "green cake OR coffee": ["b", "c"], '"black tea" green': ["a"], "": [], "  ": [], "tea -milk OR coffee -cake": ["a"], "water": []}
        for query, expected in cases.items():
            self.assertEqual(ids(query), expected, query)

    def test_query_errors(self):
        """4. Queries: mistakes with a position"""
        for query, position in (('tea "green', 4), ("-tea", None), ("OR tea", None), ("tea OR", None), ("tea OR OR milk", None), ("tea OR -milk", None)):
            with self.assertRaises(m.QueryError, msg=query) as caught:
                index().search(query)
            self.assertIsInstance(caught.exception.position, int)
            if position is not None:
                self.assertEqual(caught.exception.position, position, query)

    def test_storage(self):
        """5. save and load: same results, safe replacement, clear errors"""
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder, "index.json")
            original = index()
            original.save(path)
            loaded = m.Index.load(path)
            for query in ("green tea", '"green tea"', "cake OR milk"):
                self.assertEqual(loaded.search(query), original.search(query))
            loaded.remove("a")
            loaded.save(path)
            self.assertEqual(len(m.Index.load(path)), 3)
            self.assertEqual([p.name for p in Path(folder).iterdir()], ["index.json"], "temporary files are left over")
            data = json.loads(path.read_text(encoding="utf-8"))
            data["version"] = 999
            path.write_text(json.dumps(data), encoding="utf-8")
            with self.assertRaises(ValueError):
                m.Index.load(path)

    def command(self, *arguments, cwd):
        env = {**__import__("os").environ, "PYTHONPATH": str(Path("src").resolve())}
        return subprocess.run([sys.executable, "-m", "minisearch.cli", *arguments], cwd=cwd, env=env, capture_output=True, text=True, encoding="utf-8", timeout=30)

    def test_command_line(self):
        """6. The commands add, search and stats"""
        with tempfile.TemporaryDirectory() as folder:
            Path(folder, "texts").mkdir()
            for id, text in DOCS.items():
                Path(folder, "texts", f"{id}.txt").write_text(text, encoding="utf-8")
            result = self.command("add", "texts", cwd=folder)
            self.assertEqual(result.returncode, 0, result.stderr[-400:])
            found = self.command("search", "green tea", "-n", "1", cwd=folder)
            self.assertEqual((found.returncode, len(found.stdout.strip().splitlines())), (0, 1))
            self.assertIn("a.txt", found.stdout)
            self.assertIn("4", self.command("stats", cwd=folder).stdout)
            self.assertEqual(self.command("search", "water", cwd=folder).returncode, 1)
            wrong = self.command("search", '"green', cwd=folder)
            self.assertNotIn("Traceback", wrong.stderr)
            self.assertNotEqual(wrong.returncode, 0)

    def test_speed(self):
        """7. Speed: 3,000 documents, quick searches"""
        rnd = random.Random(1)
        words = [f"{a}{b}{c}" for a in "bdfgk" for b in ("an", "el", "ir", "ot") for c in ("da", "mi", "so", "tu", "ve")]
        docs = {str(n): " ".join(rnd.choices(words, k=60)) for n in range(3000)}
        megabytes = sum(map(len, docs.values())) / 1e6
        start = time.perf_counter()
        i = index(docs)
        self.assertLess(time.perf_counter() - start, 3 + 3 * megabytes, "indexing is slow")
        start = time.perf_counter()
        for n in range(20):
            i.search(f"{words[n]} {words[n + 30]}")
        self.assertLess((time.perf_counter() - start) / 20, 0.05, "a search takes more than 50 milliseconds")
        query = f"{words[3]} {words[40]}"
        slow = {id for id, text in docs.items() if set(query.split()) <= set(text.split())}
        self.assertEqual({id for id, _ in i.search(query, 3000)}, slow)
