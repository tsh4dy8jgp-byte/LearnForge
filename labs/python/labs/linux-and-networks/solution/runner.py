"""Tools for processes and networks. Needs Linux, macOS or WSL."""

import signal
import socket
import stat
import subprocess
import sys
import time
from pathlib import Path


def port_state(host, port, timeout=1.0):
    """ "open", "refused", "timeout" or "unknown host"."""
    # lab:begin socket.create_connection raises ConnectionRefusedError, TimeoutError or socket.gaierror. Close the connection.
    try:
        with socket.create_connection((host, port), timeout):
            return "open"
    except ConnectionRefusedError:
        return "refused"
    except TimeoutError:
        return "timeout"
    except socket.gaierror:
        return "unknown host"
    # lab:end


def wait_for(host, port, seconds, pause=0.1):
    """True as soon as the port is open, False after so many seconds."""
    # lab:begin time.monotonic() and not time.time()
    limit = time.monotonic() + seconds
    while time.monotonic() < limit:
        if port_state(host, port, timeout=max(0.05, min(1.0, limit - time.monotonic()))) == "open":
            return True
        time.sleep(pause)
    return False
    # lab:end


def listeners(text):
    """{port: True if others can reach it} from the output of `ss -ltn`.

    The fourth column is the local address: 127.0.0.1:5432, 0.0.0.0:80, *:8080, [::1]:631, [::]:22, 127.0.0.53%lo:53.
    A port may appear twice. One address that others can reach is enough.
    """
    # lab:begin rpartition(":") separates address and port. Everything that starts with 127. and [::1] is local.
    found = {}
    for line in text.splitlines()[1:]:
        columns = line.split()
        if len(columns) < 4:
            continue
        address, _, port = columns[3].rpartition(":")
        outside = not address.startswith("127.") and address != "[::1]"
        found[int(port)] = found.get(int(port), False) or outside
    return found
    # lab:end


def too_open(path):
    """True if the group or others may read, write or execute the file."""
    # lab:begin Path(path).stat().st_mode, stat.S_IRWXG and stat.S_IRWXO
    return bool(Path(path).stat().st_mode & (stat.S_IRWXG | stat.S_IRWXO))
    # lab:end


def exit_code(returncode):
    """subprocess gives -15 after SIGTERM, a shell gives 143."""
    # lab:begin
    return 128 - returncode if returncode < 0 else returncode
    # lab:end


def supervise(command, grace=10.0):
    """Run a command until it ends. Pass SIGTERM and SIGINT on as SIGTERM. SIGKILL after the grace time.

    Return the exit code as a shell does, and 127 if there is no such program.
    """
    # lab:begin Start the process, install handlers that only remember the time and send SIGTERM, then wait in small steps.
    try:
        process = subprocess.Popen(command)
    except FileNotFoundError:
        return 127
    asked = []

    def stop(number, frame):
        if not asked:
            asked.append(time.monotonic())
            process.terminate()

    before = {number: signal.signal(number, stop) for number in (signal.SIGTERM, signal.SIGINT)}
    try:
        while True:
            try:
                return exit_code(process.wait(timeout=0.05))
            except subprocess.TimeoutExpired:
                if asked and time.monotonic() - asked[0] > grace:
                    process.kill()
    finally:
        for number, handler in before.items():
            signal.signal(number, handler)
    # lab:end


if __name__ == "__main__":
    sys.exit(supervise(sys.argv[1:]))
