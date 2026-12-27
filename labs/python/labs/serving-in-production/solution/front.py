"""An app that will stand behind one proxy. gunicorn starts it with "front:create_app()"."""

import os
import time

from flask import Flask, request
from werkzeug.middleware.proxy_fix import ProxyFix


def create_app():
    app = Flask(__name__)
    proxies = int(os.environ.get("TRUSTED_PROXIES", "0"))
    # lab:begin Wrap app.wsgi_app in ProxyFix(..., x_for=, x_proto=, x_host=) only if there are proxies.
    # lab:give assert proxies >= 0 and ProxyFix
    if proxies > 0:
        app.wsgi_app = ProxyFix(app.wsgi_app, x_for=proxies, x_proto=proxies, x_host=proxies)
    # lab:end

    @app.get("/")
    def index():
        return {"visitor": request.remote_addr, "scheme": request.scheme}

    @app.get("/slow/<int:tenths>")
    def slow(tenths):
        time.sleep(min(tenths, 100) / 10)
        return {"done": True}

    return app
