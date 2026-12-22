RIGHTS = {  # address without a login: expected status
    "/": 200, "/health": 200, "/login": 200, "/register": 200, "/me": 401, "/workshops/new": 401, "/workshops/1": 200, "/api/workshops": 200, "/api/me/bookings": 401,
    "/health/live": 200, "/health/ready": 200, "/metrics": 200,
}


def test_every_page_has_an_entry(app, people):
    client = app.test_client()
    pages = {rule.rule.replace("<int:id>", "1") for rule in app.url_map.iter_rules() if "GET" in rule.methods and rule.endpoint != "static"}
    assert pages == set(RIGHTS)
    assert {page: client.get(page).status_code for page in pages} == RIGHTS


def test_forms_need_a_token(app, people):
    client = app.test_client()
    posts = [rule.rule.replace("<int:id>", "1") for rule in app.url_map.iter_rules() if "POST" in rule.methods and not rule.rule.startswith("/api/")]
    assert {client.post(address).status_code for address in posts} == {400}
