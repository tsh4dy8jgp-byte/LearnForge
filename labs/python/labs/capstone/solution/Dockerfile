# syntax=docker/dockerfile:1
ARG PYTHON=python:3.14-slim

FROM ${PYTHON} AS build
RUN python -m venv /venv
COPY requirements.txt .
RUN --mount=type=cache,target=/root/.cache/pip /venv/bin/pip install -r requirements.txt

FROM ${PYTHON}
RUN useradd --uid 10001 --no-create-home app
WORKDIR /app
ENV PATH=/venv/bin:$PATH PYTHONUNBUFFERED=1 PYTHONDONTWRITEBYTECODE=1 FLASK_APP=booking
COPY --from=build /venv /venv
COPY booking/ booking/
ARG VERSION=dev
ENV APP_VERSION=${VERSION}
USER 10001
EXPOSE 8000 9000
# The same image is web, worker (flask work) and migration (flask init-db).
# Port 9000 is only for Prometheus: the app shows /metrics on METRICS_PORT and nowhere else.
CMD ["gunicorn", "--bind", "0.0.0.0:8000", "--bind", "0.0.0.0:9000", "--worker-class", "gthread", "--threads", "8", "--graceful-timeout", "30", "--worker-tmp-dir", "/dev/shm", "booking:create_app()"]
