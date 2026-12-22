# Workshop booking in operation

This file is the contract for the capstone. `python lab.py check capstone` tests it. Everything from the contract of the web project
stays valid: copy your package `booking`, its tests and `pyproject.toml` into this folder first. If your version is not finished, take
the model solution of the web project.

## Milestone 1: container

| File | Contract |
| --- | --- |
| `requirements.txt` | all packages with exact versions |
| `Dockerfile`, `.dockerignore` | two stages, slim Python 3.13 or newer, a numeric user above 0, `VERSION` as a build argument, no tests inside. The same image runs `gunicorn`, `flask init-db` and `flask work` |
| `compose.yaml` | services `db`, `migrate`, `web`, `worker`, `mail` (Mailpit). `PORT` (8000) and `MAIL_PORT` (8025) choose the ports on 127.0.0.1. `SECRET_KEY` and `DB_PASSWORD` come from `.env` and are demanded. The image is called `booking:1.1.0` |

| Setting | Meaning |
| --- | --- |
| `SMTP_URL` | `smtp://host:port`, `smtps://user:password@host:465` or `smtp+starttls://user:password@host:587`. Missing: mails go to the log |
| `MAIL_FROM` | the sender, `booking@example.org` by default |
| `APP_VERSION` | shown by `/health/ready` |
| `METRICS_PORT` | if set, `/metrics` answers only on this port and is 404 on all others |
| `HEARTBEAT` | the worker touches this file in each round |

`Message-ID` of a mail depends only on the key of its job: a repeated mail has the same ID.

## Milestone 2: cluster

| Request | Answer |
| --- | --- |
| `GET /health/live` | 200 as long as the process works; does not ask the database |
| `GET /health/ready` | 200 if the database answers and its tables are at least as new as the code needs, else 503. Tables that are newer are fine |
| `GET /metrics` | `http_requests_total{method,route,status}`, `http_request_seconds{route}`, `booking_jobs_waiting`. Health pages are not counted |

Each request writes one JSON line to standard output with `event` = `request`, `level`, `method`, `route`, `status`, `ms` and
`trace_id`. The trace ID comes from the header `traceparent` or is new. It is also in the answer as `X-Trace-Id`. The part of the
address after `?` never appears in a log.

| Folder | Contract |
| --- | --- |
| `k8s/base` | Deployments `web` and `worker`, Service `web`, Job `migrate`, StatefulSet and Service `db`, CronJob `backup`, network policies. The image is called `booking`, without a tag |
| `k8s/secrets.example.yaml` | the Secrets `booking` (`SECRET_KEY`, `DATABASE_URL`, perhaps `SMTP_URL`) and `booking-db` (`POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_DB`) with values that are clearly not real. No overlay contains them |
| `k8s/overlays/test` | namespace `booking-test`, image `booking:1.1.0`, one web pod, a Deployment `mail` with Mailpit that receives all mails |
| `k8s/overlays/production` | namespace `booking`, an image from a registry with a full version, autoscaler with 2 to 6 pods, a budget, an HTTPRoute, `HTTPS=1` |

All pods meet the standard "restricted" with a read-only file system. The database accepts connections only from pods of web, worker,
migration and backup. Web accepts visitors only from the namespace `gateway`, on port 8000.

## Milestone 3: releases

| File | Contract |
| --- | --- |
| `booking/migrations` | a second revision adds `workshop.price_cents`. Version 1.0.0 goes on working with the new tables |
| `POST /workshops/new` | a new field `price` in euros, may be empty: `12.50` or `12,50`; 422 for amounts below 0 or with more than two places |
| `GET /api/workshops` | each item also has `price_cents` |
| `.github/workflows/release.yml` | tests, then the image, only for tags; actions by commit ID; few rights |
| `alerts.yaml` | errors (severity `page`), slow answers, waiting mails; each with a link to a page |
| `docs/on-call.md` | one heading for each alert, and one called `Restore` |

## Tests on demand

| Variable | Effect |
| --- | --- |
| `LAB_DOCKER=1` | builds the image, starts Compose under a name of its own, books a place, finds the mail, removes everything |
| `LAB_CLUSTER=1` | installs the test overlay in a new namespace of your local cluster, books a place, finds the mail, makes and restores a backup. Load the image first: `kind load docker-image booking:1.1.0` |
