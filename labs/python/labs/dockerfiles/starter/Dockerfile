# This file works. Nearly every line can be better.
FROM python:latest
ENV ADMIN_PASSWORD=tea-and-biscuits
WORKDIR /app
COPY . .
RUN pip install -r requirements.txt
CMD flask --app tea run --host 0.0.0.0 --port 8000
