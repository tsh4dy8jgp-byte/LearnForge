# syntax=docker/dockerfile:1
ARG PYTHON=python:3.14-slim

# Everything that is only needed for the installation stays in this stage.
FROM ${PYTHON} AS build
RUN python -m venv /venv
COPY requirements.txt .
RUN --mount=type=cache,target=/root/.cache/pip /venv/bin/pip install -r requirements.txt

FROM ${PYTHON}
RUN useradd --uid 10001 --no-create-home app
WORKDIR /app
ENV PATH=/venv/bin:$PATH PYTHONUNBUFFERED=1 PYTHONDONTWRITEBYTECODE=1
COPY --from=build /venv /venv
COPY tea/ tea/
# This changes with each release, so it stands below everything that takes time.
ARG VERSION=dev
ENV APP_VERSION=${VERSION}
# A number, so that Kubernetes can see that it is not root.
USER 10001
EXPOSE 8000
HEALTHCHECK --interval=10s --timeout=3s --start-period=10s CMD ["python", "-c", "import urllib.request; urllib.request.urlopen('http://127.0.0.1:8000/health/live', timeout=2)"]
CMD ["gunicorn", "--bind", "0.0.0.0:8000", "--threads", "8", "--worker-tmp-dir", "/dev/shm", "--access-logfile", "-", "tea:create_app()"]
