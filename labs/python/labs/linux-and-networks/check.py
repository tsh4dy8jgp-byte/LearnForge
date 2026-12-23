import os
import signal
import socket
import subprocess
import sys
import tempfile
import threading
import time
import unittest
from pathlib import Path
from unittest import mock

import runner as r

SS = """State    Recv-Q   Send-Q     Local Address:Port      Peer Address:Port   Process
LISTEN   0        128              0.0.0.0:22             0.0.0.0:*
LISTEN   0        4096         127.0.0.53%lo:53           0.0.0.0:*
LISTEN   0        244            127.0.0.1:5432           0.0.0.0:*
LISTEN   0        128                [::1]:631               [::]:*
LISTEN   0        511                    *:8080                *:*
LISTEN   0        128            127.0.0.1:9000           0.0.0.0:*
LISTEN   0        128                 [::]:9000              [::]:*
"""


@unittest.skipIf(os.name == "nt", "this lab needs Linux, macOS or WSL")
class LinuxAndNetworks(unittest.TestCase):
    def server(self):
        listener = socket.create_server(("127.0.0.1", 0))
        self.addCleanup(listener.close)
        return listener.getsockname()[1]

    def test_port_state(self):
        """1. port_state"""
        port = self.server()
        self.assertEqual(r.port_state("127.0.0.1", port), "open")
        free = socket.create_server(("127.0.0.1", 0))
        closed = free.getsockname()[1]
        free.close()
        self.assertEqual(r.port_state("127.0.0.1", closed), "refused")
        for error, state in ((TimeoutError, "timeout"), (socket.gaierror, "unknown host")):
            with mock.patch("socket.create_connection", side_effect=error):
                self.assertEqual(r.port_state("db", 5432), state)

    def test_wait_for(self):
        """2. wait_for"""
        with socket.create_server(("127.0.0.1", 0)) as listener:
            port = listener.getsockname()[1]
        started = time.monotonic()
        self.assertFalse(r.wait_for("127.0.0.1", port, 0.4))
        self.assertLess(time.monotonic() - started, 1)
        late = []
        timer = threading.Timer(0.3, lambda: late.append(socket.create_server(("127.0.0.1", port))))
        timer.start()
        self.assertTrue(r.wait_for("127.0.0.1", port, 5))
        late[0].close()

    def test_listeners(self):
        """3. listeners"""
        self.assertEqual(r.listeners(SS), {22: True, 53: False, 5432: False, 631: False, 8080: True, 9000: True})
        self.assertEqual(r.listeners(SS.splitlines()[0] + "\n\n"), {})

    def test_too_open(self):
        """4. too_open"""
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder, "key")
            path.write_text("secret", encoding="utf-8")
            result = {}
            for mode in (0o600, 0o400, 0o640, 0o604, 0o755):
                path.chmod(mode)
                result[oct(mode)] = r.too_open(path)
        self.assertEqual(result, {"0o600": False, "0o400": False, "0o640": True, "0o604": True, "0o755": True})

    def run_supervisor(self, program, grace, ask=True):
        """Start supervise in a process of its own, send SIGTERM when the program is ready, return (code, output, seconds)."""
        command = [sys.executable, "-c", f"import sys, runner; sys.exit(runner.supervise([sys.executable, '-c', {program!r}], grace={grace}))"]
        process = subprocess.Popen(command, stdout=subprocess.PIPE, text=True)
        self.addCleanup(process.kill)
        first = process.stdout.readline()
        started = time.monotonic()
        if ask:
            process.send_signal(signal.SIGTERM)
        rest = process.communicate(timeout=20)[0]
        return process.returncode, first + rest, time.monotonic() - started

    def test_codes(self):
        """5. supervise returns the codes of a shell"""
        self.assertEqual([r.supervise([sys.executable, "-c", f"import sys; sys.exit({n})"]) for n in (0, 3)], [0, 3])
        self.assertEqual(r.supervise(["there-is-no-such-program"]), 127)
        self.assertEqual(r.supervise([sys.executable, "-c", "import os, signal; os.kill(os.getpid(), signal.SIGKILL)"]), 137)

    def test_polite(self):
        """5. supervise passes SIGTERM on and lets the program finish"""
        program = "import signal, sys, time\nsignal.signal(signal.SIGTERM, lambda *_: sys.exit(0))\ntry:\n    print('ready', flush=True)\n    time.sleep(30)\nfinally:\n    time.sleep(0.3)\n    print('finished', flush=True)"
        code, output, _ = self.run_supervisor(program, 5)
        self.assertEqual((code, output.split()), (0, ["ready", "finished"]))

    def test_impolite(self):
        """5. supervise ends a program that does not react"""
        program = "import signal, time\nsignal.signal(signal.SIGTERM, signal.SIG_IGN)\nprint('ready', flush=True)\ntime.sleep(30)"
        code, _, seconds = self.run_supervisor(program, 0.5)
        self.assertEqual(code, 137)
        self.assertTrue(0.4 < seconds < 5, f"{seconds:.1f} seconds")
