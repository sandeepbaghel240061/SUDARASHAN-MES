"""HTTP front of the SUDARASHAN-MES analytics service (standard library only).

    GET  /health          {"status": "ok", "version": "..."}
    POST /v1/forecast     {"values": [...], "horizon": 7, "seasonLength": 7}
    POST /v1/anomalies    {"values": [...], "threshold": 3.5}

Settings (environment variables):
    ANALYTICS_API_KEY   when set, every call except /health needs the header X-Api-Key with this value
    ANALYTICS_HOST      address to listen on (default 127.0.0.1; the container image sets 0.0.0.0)
    ANALYTICS_PORT      port (default 5200)
"""

from __future__ import annotations

import hmac
import json
import os
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

import analytics

VERSION = "1.0.0"
MAXIMUM_BODY_BYTES = 1_000_000


def create_handler(api_key: str | None):
    class Handler(BaseHTTPRequestHandler):
        server_version = "mes-analytics/" + VERSION

        def _send(self, status: int, body: dict) -> None:
            payload = json.dumps(body).encode("utf-8")
            self.send_response(status)
            self.send_header("Content-Type", "application/json")
            self.send_header("Content-Length", str(len(payload)))
            self.end_headers()
            self.wfile.write(payload)

        def _authorized(self) -> bool:
            if not api_key:
                return True
            supplied = self.headers.get("X-Api-Key", "")
            return hmac.compare_digest(supplied.encode("utf-8"), api_key.encode("utf-8"))

        def do_GET(self):  # noqa: N802
            if self.path == "/health":
                self._send(200, {"status": "ok", "version": VERSION})
            else:
                self._send(404, {"error": "not found"})

        def do_POST(self):  # noqa: N802
            if not self._authorized():
                self._send(401, {"error": "missing or wrong X-Api-Key"})
                return
            try:
                length = int(self.headers.get("Content-Length", "0"))
            except ValueError:
                self._send(400, {"error": "bad Content-Length"})
                return
            if length <= 0 or length > MAXIMUM_BODY_BYTES:
                self._send(400, {"error": f"the body must be 1 to {MAXIMUM_BODY_BYTES} bytes"})
                return
            try:
                body = json.loads(self.rfile.read(length))
                if not isinstance(body, dict):
                    raise analytics.InputError("The body must be a JSON object.")
                if self.path == "/v1/forecast":
                    result = analytics.forecast(body.get("values"), body.get("horizon", 7), body.get("seasonLength", 0))
                elif self.path == "/v1/anomalies":
                    result = analytics.anomalies(body.get("values"), body.get("threshold", analytics.DEFAULT_THRESHOLD))
                else:
                    self._send(404, {"error": "not found"})
                    return
                self._send(200, result)
            except (analytics.InputError, json.JSONDecodeError, UnicodeDecodeError) as problem:
                self._send(400, {"error": str(problem)})

    return Handler


def main() -> None:
    host = os.environ.get("ANALYTICS_HOST", "127.0.0.1")
    port = int(os.environ.get("ANALYTICS_PORT", "5200"))
    api_key = os.environ.get("ANALYTICS_API_KEY") or None
    if api_key is None and host not in ("127.0.0.1", "localhost"):
        print("WARNING: no ANALYTICS_API_KEY is set and the service listens on a network address.")
    server = ThreadingHTTPServer((host, port), create_handler(api_key))
    print(f"MES analytics service {VERSION} listening on {host}:{port}")
    server.serve_forever()


if __name__ == "__main__":
    main()
