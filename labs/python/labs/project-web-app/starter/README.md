# Workshop booking

People book places in workshops. If a workshop is full, they go on a waiting list and move up when somebody cancels.

This file is the contract. `python lab.py check project-web-app` tests exactly this behaviour.

## Application

`booking.create_app(config=None)` returns the Flask application. Values in `config` win over the environment.

| Setting | Meaning | Default |
| --- | --- | --- |
| `SECRET_KEY` | needed; without it `create_app` raises `RuntimeError` with the name of the setting | |
| `DATABASE_URL` | address for SQLAlchemy | `sqlite:///booking.db` |
| `HTTPS` | `1` sets `Secure` for the cookies | off |
| `CLOCK` | only in `config`: a function that returns the time as an aware `datetime` in UTC | the real time |
| `MAILER` | only in `config`: an object with `send(to, subject, text, key)` | writes to the log |

`GET /health` answers 200 with `{"status": "ok"}` as long as the process works. It does not ask the database.

## Commands

| Command | Effect |
| --- | --- |
| `flask --app booking init-db` | creates or updates the tables with Alembic; can be repeated |
| `flask --app booking make-organiser EMAIL` | the person may create workshops; an unknown address is an error with an exit code above 0 |
| `flask --app booking make-key EMAIL` | prints a new API key as the only output line |
| `flask --app booking work --once` | runs all jobs that are due, then ends. Without `--once` it runs until it is stopped |

## Pages

All forms are sent as `application/x-www-form-urlencoded`. Every POST needs the hidden token from the form; without it the answer is 400.
Errors have a page of their own with the right status.

| Request | Fields | Behaviour |
| --- | --- | --- |
| `GET /` | | coming workshops by start; past ones are missing; shows title and free places as `3 of 8 places free` |
| `GET, POST /register` | `email`, `password` | 303 to `/login`; 422 for an address without `@` or a password under 12 characters; 409 for a known address, whatever the case |
| `GET, POST /login` | `email`, `password` | 303 to `/`; 401 if wrong; 429 after five failures in ten minutes for this address |
| `POST /logout` | | 303 to `/`; the session is worthless afterwards |
| `GET, POST /workshops/new` | `title`, `starts`, `places` | organisers only: 401 without a login, 403 for others; `starts` looks like `2027-01-15T18:00` and is UTC; 303 to the workshop; 422 for an empty title, a start in the past or places outside of 1 to 500 |
| `GET /workshops/<id>` | | title, free places and a form for booking; 404 if unknown |
| `POST /workshops/<id>/book` | | 303 to `/me`; 409 if booked already or if the workshop has started; 401 without a login |
| `POST /workshops/<id>/cancel` | | 303 to `/me`; 404 without a booking; 409 after the start |
| `GET /me` | | own bookings by start, each with `booked` or `waiting`; 401 without a login |

Rules: there are never more booked people than places. The waiting list keeps its order. If a booked person cancels, the first one waiting is booked in the same transaction.

## Mails

A mail is written as a job in the transaction of the booking. `work` sends it.

| Event | Subject |
| --- | --- |
| booked at once | `Your place is booked` |
| on the waiting list | `You are on the waiting list` |
| moved up | `You have moved up` |

`key` is different for each mail and the same for each try. If sending fails, the job is tried again after 1, 2, 4 and 8 minutes and is then set aside.

## API

`Authorization: Bearer <key>` identifies a person. Errors are `application/problem+json` with `type`, `title` and `status`.

| Request | Behaviour |
| --- | --- |
| `GET /api/workshops?limit=&after=` | no key needed; `{"items": [{"id", "title", "starts", "places", "free"}], "next": address or null}`; coming workshops by id; `limit` 1 to 50, 20 by default; `starts` ends with `Z` |
| `POST /api/workshops/<id>/bookings` | 201 with `{"workshop", "status"}`; 401, 404, 409 as above |
| `DELETE /api/workshops/<id>/bookings` | 204; 401, 404, 409 as above |
| `GET /api/me/bookings` | a list of `{"workshop", "title", "status"}` |

The database never contains a readable password, session token or API key.
