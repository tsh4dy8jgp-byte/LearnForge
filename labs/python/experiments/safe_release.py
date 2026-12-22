"""Cross-check "A safe release": run all 27 releases on a real cluster, with visitors, and count the errors.

    kind load docker-image tea:1.0.0 postgres:18
    python safe_release.py                                  one round, about ten minutes
    python safe_release.py --rounds 3                       as measured for the course
    python safe_release.py --only ready-wait-expand         one combination, about a minute and a half

It works in the namespace release-lab of a cluster on your own computer. tea:1.0.0 is the image from the lab
"Writing good Dockerfiles"; only its Flask, Gunicorn and psycopg are used. Keep the computer quiet meanwhile.
"""

import itertools
import json
import os
import subprocess
import sys
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import yaml

from compare import finish, options

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
os.environ.setdefault("LAB_CLUSTER", "1")
from support.cluster import KUBECTL as PROGRAM, context  # noqa: E402

NAMESPACE = "release-lab"
KUBECTL = [PROGRAM, "--context", context(), "--namespace", NAMESPACE]

PROBE = {
    "ready": "readinessProbe:\n  httpGet: {path: /health/ready, port: 8000}\n  periodSeconds: 1\n  timeoutSeconds: 5",
    "port": "readinessProbe:\n  tcpSocket: {port: 8000}\n  periodSeconds: 1\n  timeoutSeconds: 5",
    "live": "livenessProbe:\n  httpGet: {path: /health/ready, port: 8000}\n  initialDelaySeconds: 10",
}
END = {
    "wait": "terminationGracePeriodSeconds: 45\nlifecycle:\n  preStop: {sleep: {seconds: 5}}",
    "default": "terminationGracePeriodSeconds: 30",
    "short": "terminationGracePeriodSeconds: 5\nlifecycle:\n  preStop: {sleep: {seconds: 5}}",
}
TABLES = {
    "expand": "-- before the release\nALTER TABLE teas ADD COLUMN title text;\n-- one release later\nALTER TABLE teas DROP COLUMN name;",
    "rename": "-- before the release\nALTER TABLE teas RENAME COLUMN name TO title;",
    "after": "-- after the release\nALTER TABLE teas RENAME COLUMN name TO title;",
}
APP = """
import os, time
import psycopg
from flask import Flask, abort
VERSION, STYLE, BROKEN = os.environ["VERSION"], os.environ["STYLE"], os.environ.get("BROKEN")
time.sleep(3)  # A real app loads its modules and settings here.
app = Flask(__name__)
READ = {"name": "SELECT name FROM teas LIMIT 5", "title": "SELECT title FROM teas LIMIT 5", "both": "SELECT coalesce(title, name) FROM teas LIMIT 5"}[STYLE]
WRITE = {"name": "INSERT INTO teas (name) VALUES ('Oolong')", "title": "INSERT INTO teas (title) VALUES ('Oolong')", "both": "INSERT INTO teas (name, title) VALUES ('Oolong', 'Oolong')"}[STYLE]
def run(sql):
    if BROKEN: raise RuntimeError("a setting is missing")
    with psycopg.connect(os.environ["DB"], autocommit=True) as db: return db.execute(sql).rowcount
@app.get("/")
def home(): return VERSION
@app.get("/report")
def report(): time.sleep(25); return VERSION
@app.get("/teas")
def teas(): run(READ); return VERSION
@app.post("/teas")
def add(): run(WRITE); return VERSION
@app.get("/health/ready")
def ready():
    try: run(READ); return "ok"
    except Exception: abort(503)
"""
CLIENT = """
import collections, http.client, json, sys, threading, time
stop, errors, last = threading.Event(), collections.defaultdict(collections.Counter), {}
def ask(kind, method, path, again=False, timeout=45):
    while True:
        connection = http.client.HTTPConnection("SERVICE", timeout=timeout)
        try:
            try: connection.connect()
            except OSError as error:
                if again and not stop.is_set(): time.sleep(0.05); continue
                raise
            connection.request(method, path); answer = connection.getresponse(); text = answer.read().decode()
            if answer.status == 200: last[kind] = text
            else: errors[kind][str(answer.status)] += 1
        except (OSError, http.client.HTTPException) as error:
            if kind == "teas":  # A connection that breaks is tried again, unless the experiment is over.
                if stop.is_set(): return
                continue
            errors[kind][type(error).__name__] += 1
        finally: connection.close()
        return
def loop(kind, pause, *calls):
    while not stop.is_set():
        for call in calls: ask(kind, *call); time.sleep(pause)
threads = [threading.Thread(target=ask, args=("report", "GET", "/report", True)) for _ in range(8)]
threads += [threading.Thread(target=loop, args=("home", 0.005, ("GET", "/"))) for _ in range(3)]
threads += [threading.Thread(target=loop, args=("teas", 0.1, ("GET", "/teas", True, 3), ("POST", "/teas", True, 3))) for _ in range(3)]
for thread in threads: thread.start()
time.sleep(1); print("ready", flush=True)
sys.stdin.readline(); stop.set()
for thread in threads: thread.join()
print(json.dumps(errors), flush=True)
"""


def kubectl(*args, stdin=None, ok=True):
    result = subprocess.run([*KUBECTL, *args], input=stdin, capture_output=True, text=True)
    if ok and result.returncode:
        raise RuntimeError(" ".join(args)[:200] + "\n" + result.stderr)
    return result.stdout


def apply(*documents):
    kubectl("apply", "-f", "-", stdin="---\n".join(yaml.safe_dump(d) for d in documents))


def sql(database, *statements):
    kubectl("exec", "db-0", "--", "psql", "-q", "-U", "postgres", "-d", database, "-v", "ON_ERROR_STOP=1", *[part for s in statements for part in ("-c", s)])


def deployment(name, database, probe, end, version, style, broken):
    settings = yaml.safe_load(END[end])
    container = {
        "name": "web",
        "image": "tea:1.0.0",
        "command": [
            "gunicorn",
            "--preload",
            "--bind=0.0.0.0:8000",
            "--worker-class=gthread",
            "--threads=24",
            "--graceful-timeout=30",
            "--worker-tmp-dir=/dev/shm",
            "--chdir=/code",
            "shop:app",
        ],
        "env": [
            {"name": k, "value": v}
            for k, v in {"VERSION": version, "STYLE": style, "DB": f"postgresql://postgres:local@db/{database}", **({"BROKEN": "yes"} if broken else {})}.items()
        ],
        "volumeMounts": [{"name": "code", "mountPath": "/code"}],
        **yaml.safe_load(PROBE[probe]),
        **({"lifecycle": settings["lifecycle"]} if "lifecycle" in settings else {}),
    }
    return {
        "apiVersion": "apps/v1",
        "kind": "Deployment",
        "metadata": {"name": name},
        "spec": {
            "replicas": 2,
            "strategy": {"rollingUpdate": {"maxSurge": 1, "maxUnavailable": 0}},
            "selector": {"matchLabels": {"app": name}},
            "template": {
                "metadata": {"labels": {"app": name, "version": version}},
                "spec": {
                    "terminationGracePeriodSeconds": settings["terminationGracePeriodSeconds"],
                    "automountServiceAccountToken": False,
                    "containers": [container],
                    "volumes": [{"name": "code", "configMap": {"name": "code"}}],
                },
            },
        },
    }


def release(probe, end, tables, broken, round):
    """One real release from version 1 to version 2 with visitors. Returns (version afterwards, errors by kind of visitor)."""
    name = f"{probe}-{end}-{tables}-{'b' if broken else 'g'}{round}"
    database = name.replace("-", "_")
    sql("postgres", f"DROP DATABASE IF EXISTS {database} WITH (FORCE)", f"CREATE DATABASE {database}")
    sql(database, "CREATE TABLE teas (name text)", "INSERT INTO teas VALUES ('Assam')")
    apply(
        deployment(name, database, probe, end, "1", "name", False),
        {"apiVersion": "v1", "kind": "Service", "metadata": {"name": name}, "spec": {"selector": {"app": name}, "ports": [{"port": 80, "targetPort": 8000}]}},
    )
    kubectl("rollout", "status", f"deployment/{name}", "--timeout=60s")
    time.sleep(5)
    client = subprocess.Popen(
        [*KUBECTL, "exec", "-i", "client", "--", "python", "-c", CLIENT.replace("SERVICE", name)], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True
    )
    try:
        assert client.stdout.readline().strip() == "ready", client.stderr.read()
        before, after = {
            "expand": ("ALTER TABLE teas ADD COLUMN title text", None),
            "rename": ("ALTER TABLE teas RENAME COLUMN name TO title", None),
            "after": (None, "ALTER TABLE teas RENAME COLUMN name TO title"),
        }[tables]
        if before:
            sql(database, before)
        apply(deployment(name, database, probe, end, "2", "both" if tables == "expand" else "title", broken))
        started = time.monotonic()
        done = "successfully rolled out" in kubectl("rollout", "status", f"deployment/{name}", "--timeout=30s", ok=False)
        if after and done:
            time.sleep(12)  # A Job for the migration needs a moment to start, too.
            sql(database, after)
        # Without a readiness probe a release counts as finished before the program has started. So watch long enough.
        time.sleep(max(4, 25 - (time.monotonic() - started)))
        out, _ = client.communicate("stop\n", timeout=60)
        errors = json.loads(out.splitlines()[-1])
    finally:
        client.kill()
        kubectl("delete", "deployment,service", name, "--wait=false", ok=False)
    return ("2" if done else "1"), errors


SITS = {
    "visitors": ("A normal afternoon", "Version 2 needs three seconds to start. Visitors open the first page again and again while the release runs.", "home"),
    "report": ("A long report", "Eight reports of 25 seconds each have just been started in the old pods when the release begins.", "report"),
    "tables": (
        "Reading and writing",
        "Version 2 calls the column title instead of name. Visitors read and add teas during the release. A connection that breaks is tried again.",
        "teas",
    ),
    "broken": (
        "A bad version",
        "A setting is missing in version 2, so every page that needs the database fails. Visitors read and add teas. A connection that breaks is tried again.",
        "teas",
    ),
}
EXPECTED = {k: {"Version": "1" if k == "broken" else "2", "Errors": "none"} for k in SITS}


def cells(probe, end, tables, round):
    good, bad = release(probe, end, tables, False, round), release(probe, end, tables, True, round)
    raw = {k: bad if k == "broken" else good for k in SITS}
    return {k: {"Version": raw[k][0], "Errors": "some" if raw[k][1].get(v[2]) else "none"} for k, v in SITS.items()}, {"good": good[1], "bad": bad[1]}


def question(total):
    outcomes = [
        {
            "choice": dict(zip(("probe", "end", "tables"), c)),
            "results": [{"situationId": k, "status": "right" if total[c][k] == EXPECTED[k] else "wrong", "cells": total[c][k]} for k in SITS],
        }
        for c in total
    ]
    return {
        "id": "safe-release-check",
        "familyId": "safe-release-check",
        "kind": "crossCheck",
        "prompt": "Version 2 replaces version 1 in a rolling update while visitors use the app. Choose one option for each part so that version 2 arrives, the bad version is held back, and no visitor gets an error.",
        "objectiveIds": ["safe-release"],
        "options": [],
        "slots": [
            {"id": "probe", "text": "1. Probe of the pod", "options": [{"id": k, "text": v} for k, v in PROBE.items()]},
            {"id": "end", "text": "2. End of the pod", "options": [{"id": k, "text": v} for k, v in END.items()]},
            {"id": "tables", "text": "3. Change of the tables", "options": [{"id": k, "text": v} for k, v in TABLES.items()]},
        ],
        "selectCount": 0,
        "reuse": False,
        "grading": {"policy": "partial", "correct": [], "matches": {"probe": "ready", "end": "wait", "tables": "expand"}},
        "explanation": "A probe that asks the database lets only working pods in, a short break and enough time let old pods finish, and a second column fits both versions while they run side by side.",
        "crossCheck": {
            "minutes": 30,
            "parts": [
                {
                    "slotId": "probe",
                    "objectiveIds": ["health-and-scaling"],
                    "language": "yaml",
                    "before": "",
                    "after": "",
                    "feedback": {
                        "ready": "A pod gets visitors only after a real question to the database has worked. A bad version never gets that far, and the release stops.",
                        "port": "The port opens even if every page that needs the database fails. So a bad version is released completely.",
                        "live": "Without a readiness probe a pod counts as ready as soon as it runs. Visitors meet a program that is still loading, and a bad version is released too.",
                    },
                },
                {
                    "slotId": "end",
                    "objectiveIds": ["health-and-scaling"],
                    "language": "yaml",
                    "before": "",
                    "after": "",
                    "feedback": {
                        "wait": "The old pod goes on answering for five seconds, until nobody is sent to it any more. Then it finishes its open requests.",
                        "default": "30 seconds are enough for open requests, but the pod stops listening at once. For a moment the cluster still sends visitors to it.",
                        "short": "The break uses up all five seconds. Whatever is still running then is cut off, such as a long report.",
                    },
                },
                {
                    "slotId": "tables",
                    "objectiveIds": ["migrations-and-postgres"],
                    "language": "sql",
                    "before": "",
                    "after": "",
                    "feedback": {
                        "expand": "Version 1 finds name and version 2 uses title. Both work side by side, and you can still go back.",
                        "rename": "From this moment version 1 asks for a column that no longer exists, while it still serves visitors.",
                        "after": "Version 2 starts before its column exists. A probe that asks the database holds the release up. With any other probe visitors see errors.",
                    },
                },
            ],
            "columns": ["Version", "Errors"],
            "situations": [{"id": k, "title": v[0], "when": v[1], "expected": EXPECTED[k]} for k, v in SITS.items()],
            "outcomes": outcomes,
        },
    }


def main():
    parser = options(__doc__)
    parser.add_argument("--rounds", type=int, default=1)
    parser.add_argument("--only", nargs="*", metavar="PROBE-END-TABLES", help="run some combinations and print the results")
    parser.add_argument("--parallel", type=int, default=4, help="releases at the same time")
    arguments = parser.parse_args()
    rounds = arguments.rounds
    chosen = [tuple(c.split("-")) for c in arguments.only or []] or list(itertools.product(PROBE, END, TABLES))
    subprocess.run([*KUBECTL, "create", "namespace", NAMESPACE], check=True)
    try:
        total = measure(chosen, rounds, arguments.parallel)
    finally:
        subprocess.run([*KUBECTL, "delete", "namespace", NAMESPACE, "--wait=false"], check=False)
    return 0 if arguments.only else finish(question(total), arguments.write)


def measure(chosen, rounds, parallel):
    apply(
        {"apiVersion": "v1", "kind": "ConfigMap", "metadata": {"name": "code"}, "data": {"shop.py": APP}},
        {
            "apiVersion": "v1",
            "kind": "Pod",
            "metadata": {"name": "client"},
            "spec": {"terminationGracePeriodSeconds": 1, "containers": [{"name": "client", "image": "tea:1.0.0", "command": ["sleep", "infinity"]}]},
        },
        {
            "apiVersion": "v1",
            "kind": "Pod",
            "metadata": {"name": "db-0", "labels": {"app": "db"}},
            "spec": {
                "containers": [
                    {
                        "name": "db",
                        "image": "postgres:18",
                        "args": ["-c", "max_connections=400", "-c", "fsync=off"],
                        "env": [{"name": "POSTGRES_PASSWORD", "value": "local"}],
                        "readinessProbe": {"exec": {"command": ["pg_isready", "-h", "127.0.0.1"]}, "periodSeconds": 1},
                    }
                ]
            },
        },
        {"apiVersion": "v1", "kind": "Service", "metadata": {"name": "db"}, "spec": {"selector": {"app": "db"}, "ports": [{"port": 5432}]}},
    )
    kubectl("wait", "pod/db-0", "pod/client", "--for=condition=Ready", "--timeout=60s")
    jobs = [(c, r) for r in range(rounds) for c in chosen]
    results = {}

    def job(item):
        c, r = item
        start = time.monotonic()
        found, raw = cells(*c, r)
        results[item] = found
        print("-".join(c), r, " ".join(f"{k}:{v['Version']}/{v['Errors']}" for k, v in found.items()), json.dumps(raw), f"{time.monotonic() - start:.0f}s", flush=True)

    with ThreadPoolExecutor(parallel) as pool:
        list(pool.map(job, jobs))
    unstable = [c for c in chosen if len({json.dumps(results[c, r]) for r in range(rounds)}) > 1]
    total = {
        c: {k: {"Version": "/".join(sorted({results[c, r][k]["Version"] for r in range(rounds)})), "Errors": max(results[c, r][k]["Errors"] for r in range(rounds))} for k in SITS}
        for c in chosen
    }
    print("different between rounds:", unstable or "none")
    return total


if __name__ == "__main__":
    sys.exit(main())
