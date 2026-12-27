"""Tests for library_app.py. Write at least one for each sentence of its docstring."""

# lab:begin Start like this: def test_search(client, book): ...
from datetime import date


def titles(client, address="/books"):
    return [entry["title"] for entry in client.get(address).json]


def test_list_and_search(client, book):
    for title in ("Persuasion", "Emma", "emil"):
        book(title)
    assert titles(client) == ["emil", "Emma", "Persuasion"]
    assert titles(client, "/books?q=EM") == ["emil", "Emma"]


def test_only_librarians_add(client, login):
    codes = [visitor.post("/books", json={"title": "Emma"}).status_code for visitor in (client, login("ana"), login("lin"))]
    assert codes == [401, 403, 201]
    assert login("lin").post("/books", json={"title": " "}).status_code == 422


def test_loan(client, login, book):
    id, ana, ben = book("Emma"), login("ana"), login("ben")
    assert client.post(f"/books/{id}/loan").status_code == 401
    assert ana.post("/books/99/loan").status_code == 404
    assert [visitor.post(f"/books/{id}/loan").status_code for visitor in (ana, ben)] == [201, 409]
    assert client.get("/books").json[0]["available"] is False


def test_at_most_three(login, book):
    ana = login("ana")
    assert [ana.post(f"/books/{book(title)}/loan").status_code for title in "abcd"] == [201, 201, 201, 409]


def test_return(login, book):
    id, ana, ben = book("Emma"), login("ana"), login("ben")
    ana.post(f"/books/{id}/loan")
    assert [visitor.post(f"/books/{id}/return").status_code for visitor in (ben, ana, ana)] == [404, 204, 404]
    assert ben.post(f"/books/{id}/loan").status_code == 201


def test_late(login, book, clock):
    ana = login("ana")
    ana.post(f"/books/{book('Emma')}/loan")
    clock.today = date(2026, 12, 15)
    assert ana.get("/me/loans").json == [{"title": "Emma", "due": "2026-12-15", "late": False}]
    clock.today = date(2026, 12, 16)
    assert ana.get("/me/loans").json[0]["late"] is True


def test_html_is_text(client, book):
    book("<b>Emma</b>")
    assert "&lt;b&gt;Emma" in client.get("/").text
# lab:end
