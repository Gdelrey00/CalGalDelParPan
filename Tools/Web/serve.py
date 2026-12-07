"""
Local test server for the web build, applying the same headers as WebBuild/vercel.json.

    python Tools/Web/serve.py            # serves WebBuild/ on http://localhost:8080
    python Tools/Web/serve.py 9000       # another port
    python Tools/Web/serve.py 8080 --no-headers   # simulate a host that ignores vercel.json

Only the standard library is used.
"""
import http.server
import json
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "WebBuild"))


def load_rules(apply_headers):
    if not apply_headers:
        return []
    path = os.path.join(ROOT, "vercel.json")
    if not os.path.exists(path):
        print("warning: no vercel.json in", ROOT)
        return []
    with open(path, encoding="utf-8") as f:
        config = json.load(f)
    rules = []
    for entry in config.get("headers", []):
        # vercel.json sources here only use literal text plus "(.*)" groups
        pattern = "^" + re.escape(entry["source"]).replace(re.escape("(.*)"), "(.*)") + "$"
        rules.append((re.compile(pattern), {h["key"]: h["value"] for h in entry["headers"]}))
    return rules


class Handler(http.server.SimpleHTTPRequestHandler):
    rules = []

    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=ROOT, **kwargs)

    def guess_type(self, path):
        if path.endswith(".wasm"):
            return "application/wasm"
        return super().guess_type(path)

    def end_headers(self):
        url_path = self.path.split("?", 1)[0]
        for pattern, headers in self.rules:
            if pattern.match(url_path):
                for key, value in headers.items():
                    self.send_header(key, value)
        self.send_header("Cache-Control", "no-cache")
        super().end_headers()

    def send_header(self, keyword, value):
        # let a vercel.json Content-Type override the guessed one
        if keyword.lower() == "content-type":
            url_path = self.path.split("?", 1)[0]
            for pattern, headers in self.rules:
                if pattern.match(url_path) and "Content-Type" in headers and value != headers["Content-Type"]:
                    return
        super().send_header(keyword, value)


def main():
    port = int(sys.argv[1]) if len(sys.argv) > 1 and sys.argv[1].isdigit() else 8080
    Handler.rules = load_rules("--no-headers" not in sys.argv)
    if not os.path.exists(os.path.join(ROOT, "index.html")):
        sys.exit("No build found in " + ROOT + ". Run CalGalDelParPan > Build Web (WebGL for Vercel) first.")
    print("Serving", ROOT, "on http://localhost:%d (%d header rules)" % (port, len(Handler.rules)))
    http.server.ThreadingHTTPServer(("127.0.0.1", port), Handler).serve_forever()


if __name__ == "__main__":
    main()
