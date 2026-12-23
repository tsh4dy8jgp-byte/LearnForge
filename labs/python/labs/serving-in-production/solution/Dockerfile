FROM python:3.14-slim
WORKDIR /app
RUN pip install --no-cache-dir flask==3.1.3 gunicorn==27.0.1
COPY front.py gunicorn.conf.py ./
USER 10001
CMD ["gunicorn", "front:create_app()"]
