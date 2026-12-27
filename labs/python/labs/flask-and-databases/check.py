import tempfile
import threading
import unittest
from pathlib import Path

import toolshed
from sqlalchemy import event


class FlaskAndDatabases(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        self.addCleanup(self.folder.cleanup)
        self.app = toolshed.create_app({"DATABASE_URL": f"sqlite:///{Path(self.folder.name, 'shed.db')}"})
        self.engine = self.app.extensions["engine"]
        self.addCleanup(self.engine.dispose)
        result = self.app.test_cli_runner().invoke(args=["init-db"])
        self.assertEqual(result.exit_code, 0, result.output)
        self.client = self.app.test_client()
        self.queries = []
        event.listen(self.engine, "before_cursor_execute", lambda *args: self.queries.append(args[2]))

    def tool(self, name="saw"):
        response = self.client.post("/tools", json={"name": name})
        self.assertEqual(response.status_code, 201, response.text)
        return response.json["id"]

    def test_session(self):
        """1. One session for each request, closed at the end"""
        from toolshed.db import get_db
        closed = []
        with self.app.app_context():
            session = get_db()
            self.assertIs(session, get_db())
            original = session.close
            session.close = lambda: (closed.append(1), original())
        self.assertEqual(closed, [1])
        with self.app.app_context():
            self.assertIsNot(session, get_db())

    def test_tools(self):
        """2. Create and show tools"""
        id = self.tool()
        self.assertEqual(self.client.get(f"/tools/{id}").json, {"id": id, "name": "saw", "borrowed_by": None})
        self.assertEqual([self.client.post("/tools", json=data).status_code for data in ({"name": "saw"}, {"name": " "}, {}, [], {"name": "x" * 81}, {"name": 5})], [409, 422, 422, 422, 422, 422])
        self.assertEqual(self.client.get("/tools/99").status_code, 404)

    def test_loans(self):
        """3. and 4. Borrow and give back"""
        id = self.tool()
        def borrow(member):
            return self.client.post(f"/tools/{id}/loans", json={"member": member}).status_code
        self.assertEqual((borrow("Ana"), borrow("Ben")), (201, 409))
        self.assertEqual(self.client.get(f"/tools/{id}").json["borrowed_by"], "Ana")
        self.assertEqual([self.client.delete(f"/tools/{id}/loans").status_code for _ in range(2)], [204, 409])
        self.assertEqual((borrow("Ben"), self.client.post("/tools/99/loans", json={"member": "Ana"}).status_code), (201, 404))

    def test_race(self):
        """3. Ten members click at the same moment, one gets the tool"""
        id, codes, barrier = self.tool(), [], threading.Barrier(10)

        def click(n):
            client = self.app.test_client()
            barrier.wait()
            codes.append(client.post(f"/tools/{id}/loans", json={"member": f"m{n}"}).status_code)

        threads = [threading.Thread(target=click, args=(n,)) for n in range(10)]
        for thread in threads:
            thread.start()
        for thread in threads:
            thread.join()
        self.assertEqual(sorted(codes), [201] + [409] * 9)

    def test_pages(self):
        """5. Keyset paging: every tool once, next ends with null"""
        ids = [self.tool(f"t{n}") for n in range(7)]
        seen, address, pages = [], "/tools?limit=3", 0
        while address:
            page = self.client.get(address).json
            seen += [item["id"] for item in page["items"]]
            address, pages = page["next"], pages + 1
            if pages == 1:
                self.tool("added while reading")
        self.assertEqual((seen[:7], pages), (ids, 3))
        self.assertTrue(any("tool.id >" in query for query in self.queries), "continue after the last id, without an offset")
        self.assertEqual(len(self.client.get("/tools?limit=100000").json["items"]), 8)
        self.assertEqual(self.client.get("/tools?limit=8").json["next"], None)

    def test_history(self):
        """6. The history, in at most two queries"""
        for name in ("saw", "drill", "axe"):
            id = self.tool(name)
            self.client.post(f"/tools/{id}/loans", json={"member": "Ana"})
            if name != "axe":
                self.client.delete(f"/tools/{id}/loans")
        self.queries.clear()
        self.assertEqual(self.client.get("/members/Ana/loans").json, [{"tool": "axe", "open": True}, {"tool": "drill", "open": False}, {"tool": "saw", "open": False}])
        self.assertLessEqual(len(self.queries), 2)
        self.assertEqual(self.client.get("/members/Nobody/loans").json, [])

    def test_after_error(self):
        """7. Errors leave nothing behind"""
        self.tool()
        for _ in range(12):
            self.assertEqual(self.client.post("/tools", json={"name": "saw"}).status_code, 409)
        self.tool("still works")
        self.assertEqual(self.engine.pool.checkedout(), 0, "connections were not given back")
