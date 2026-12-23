import json
import re
import smtplib
import socketserver
import threading

import pytest
from booking.mail import SmtpMailer
from booking.pages import read_price
from sqlalchemy import text


def test_ready_needs_the_newest_tables(app):
    client = app.test_client()
    assert client.get("/health/ready").status_code == 200
    with app.extensions["engine"].begin() as connection:
        connection.execute(text("UPDATE alembic_version SET version_num = '0001'"))
    assert client.get("/health/ready").status_code == 503
    with app.extensions["engine"].begin() as connection:
        connection.execute(text("UPDATE alembic_version SET version_num = '0003'"))
    assert client.get("/health/ready").status_code == 200, "newer tables fit, because migrations only add"


def test_metrics_only_on_their_own_port(app):
    client = app.test_client()
    client.get("/")
    assert 'http_requests_total{method="GET",route="/",status="200"} 1.0' in client.get("/metrics").text
    app.config["METRICS_PORT"] = "9000"
    assert client.get("/metrics").status_code == 404
    assert client.get("/metrics", base_url="http://pod:9000").status_code == 200


def test_waiting_mails_are_counted(app, people, world):
    from booking import service

    with app.extensions["sessions"].begin() as session:
        service.book(session, people[0], 1, world.now.replace(tzinfo=None))
    assert "booking_jobs_waiting 1.0" in app.test_client().get("/metrics").text


def test_logs_are_json_and_without_queries(app, capsys):
    from booking.operations import configure_logging

    configure_logging()
    app.test_client().get("/?token=abc")
    line = json.loads(capsys.readouterr().out)
    assert (line["event"], line["route"], line["status"]) == ("request", "/", 200)
    assert "abc" not in str(line) and re.fullmatch("[0-9a-f]{32}", line["trace_id"])


@pytest.mark.parametrize(("entry", "cents"), [("", 0), ("12.50", 1250), ("12,5", 1250), (" 7 ", 700), ("0.01", 1)])
def test_price(entry, cents):
    assert read_price(entry) == cents


@pytest.mark.parametrize("entry", ["-1", "1.005", "free", "10000.01", "nan", "1e9"])
def test_wrong_price(entry):
    with pytest.raises(ValueError):
        read_price(entry)


class FakeSmtp(socketserver.StreamRequestHandler):
    """Just enough SMTP for one mail."""

    def handle(self):
        self.wfile.write(b"220 test\r\n")
        for line in self.rfile:
            command = line[:4].upper()
            if command == b"DATA":
                self.wfile.write(b"354 go\r\n")
                lines = iter(self.rfile.readline, b".\r\n")
                self.server.mails.append(b"".join(lines).decode())
            self.wfile.write(b"221 bye\r\n" if command == b"QUIT" else b"250 ok\r\n")
            if command == b"QUIT":
                return


def test_smtp():
    with socketserver.ThreadingTCPServer(("127.0.0.1", 0), FakeSmtp) as server:
        server.mails = []
        threading.Thread(target=server.serve_forever, daemon=True).start()
        mailer = SmtpMailer(f"smtp://127.0.0.1:{server.server_address[1]}", "booking@example.org")
        for _ in range(2):
            mailer.send("ana@example.org", "Your place is booked", "Pottery", "booking-1")
        server.shutdown()
    ids = [re.search(r"Message-ID: (\S+)", mail)[1] for mail in server.mails]
    assert len(ids) == 2 and ids[0] == ids[1] and "Pottery" in server.mails[0]


def test_smtp_does_not_wait_forever():
    with socketserver.TCPServer(("127.0.0.1", 0), socketserver.BaseRequestHandler) as silent:
        mailer = SmtpMailer(f"smtp://127.0.0.1:{silent.server_address[1]}", "booking@example.org", timeout=0.2)
        with pytest.raises((TimeoutError, smtplib.SMTPException, OSError)):
            mailer.send("ana@example.org", "s", "t", "k")
