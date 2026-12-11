"""Exercise a disposable local Compose stack through its gateway, using only the Python standard library."""
import base64
import hashlib
import hmac
import json
import os
import struct
import sys
import time
import uuid
from html.parser import HTMLParser
from http.cookiejar import CookieJar
from urllib.error import HTTPError
from urllib.parse import urljoin, urlsplit
from urllib.request import build_opener, HTTPCookieProcessor, Request, urlopen


class ScriptTags(HTMLParser):
    def __init__(self):
        super().__init__()
        self.scripts = []
        self.base = ""

    def handle_starttag(self, tag, attrs):
        attrs = dict(attrs)
        if tag == "script" and attrs.get("src"):
            self.scripts.append(attrs)
        if tag == "base" and attrs.get("href"):
            self.base = attrs["href"]


def check_frontends(origin):
    for path, name in [("/", "student"), ("/admin/", "teacher")]:
        with urlopen(origin + path, timeout=15) as page:
            if page.headers.get_content_type() != "text/html":
                raise RuntimeError(f"{name} entry point did not serve HTML")
            tags = ScriptTags()
            tags.feed(page.read().decode("utf-8"))
            base = urljoin(page.url, tags.base)
        candidates = [tag["src"] for tag in tags.scripts
                      if ("blazor.webassembly" in tag["src"] if name == "student" else tag.get("type") == "module")]
        if len(candidates) != 1:
            raise RuntimeError(f"{name} entry point has no unique application bootstrap")
        script_url = urljoin(base, candidates[0])
        if urlsplit(script_url).netloc != urlsplit(origin).netloc:
            raise RuntimeError(f"{name} bootstrap must be served by the gateway")
        with urlopen(script_url, timeout=15) as asset:
            sample = asset.read(8192).lstrip()
            if (asset.headers.get_content_type() not in {"text/javascript", "application/javascript"}
                    or sample.startswith(b"<") or not any(word in sample for word in (b"function", b"const ", b"=>"))):
                raise RuntimeError(f"{name} bootstrap did not serve JavaScript")
        print(f"PASS  GET {path} and {urlsplit(script_url).path} -> HTML and JavaScript")


class Session:
    def __init__(self, origin):
        self.origin = origin
        self.cookies = CookieJar()
        self.client = build_opener(HTTPCookieProcessor(self.cookies))

    def request(self, path, data=None, method="GET", status=200):
        headers = {}
        if method != "GET":
            headers["RequestVerificationToken"] = self.request("/api/auth/csrf")["requestToken"]
        if data is not None:
            headers["Content-Type"] = "application/json"
        request = Request(self.origin + path, method=method, headers=headers,
                          data=json.dumps(data).encode() if data is not None else None)
        try:
            with self.client.open(request, timeout=20) as response:
                if response.status != status:
                    raise RuntimeError(f"Expected HTTP {status}, received {response.status}")
                body = response.read()
        except HTTPError as exc:
            # Never print the invitation/share URL, account data or cookies to CI logs.
            raise RuntimeError(f"Expected HTTP {status}, received {exc.code} during {method}") from None
        return json.loads(body) if body else None


def totp(key):
    key = key.replace(" ", "").upper()
    secret = base64.b32decode(key + "=" * (-len(key) % 8))
    digest = hmac.new(secret, struct.pack(">Q", int(time.time()) // 30), hashlib.sha1).digest()
    pos = digest[-1] & 15
    return f"{(struct.unpack_from('>I', digest, pos)[0] & 0x7fffffff) % 1000000:06}"


def teacher_session(origin):
    credentials = {"email": os.environ["BOOTSTRAP_ADMIN_EMAIL"], "password": os.environ["BOOTSTRAP_ADMIN_PASSWORD"]}
    teacher = Session(origin)
    step = teacher.request("/api/auth/sign-in", credentials, "POST")["nextStep"]
    if step == "authenticatorSetup":
        key = teacher.request("/api/auth/authenticator/setup")["sharedKey"]
        # Generating an authenticator key changes Identity's security stamp. Reauthenticate.
        teacher = Session(origin)
        teacher.request("/api/auth/sign-in", credentials, "POST")
        teacher.request("/api/auth/authenticator/confirm", {"code": totp(key)}, "POST")
        teacher = Session(origin)
        step = teacher.request("/api/auth/sign-in", credentials, "POST")["nextStep"]
    else:
        key = os.environ.get("SYNAPSE_SMOKE_TOTP_KEY")
    if step != "twoFactor" or not key:
        raise RuntimeError("Use a fresh isolated database or supply its enrolled SYNAPSE_SMOKE_TOTP_KEY")
    teacher.request("/api/auth/two-factor/verify", {"code": totp(key)}, "POST")
    return teacher


def main(origin):
    if urlsplit(origin).hostname not in {"localhost", "127.0.0.1", "::1"}:
        raise ValueError("Use a disposable stack on loopback; the scenario enrolls its bootstrap administrator")
    check_frontends(origin)
    teacher = teacher_session(origin)
    print("PASS  Teacher session established through MFA")
    definition = {"title": "Echo smoke", "tests": [
        {"name": "public", "input": "7", "expectedOutput": "7"},
        {"name": "private", "input": "13", "expectedOutput": "13", "hidden": True}]}
    level = teacher.request("/api/teacher/levels", {"definition": definition}, "POST", 201)
    version = level["currentVersionId"]
    case = teacher.request("/api/teacher/cases", {
        "caseType": "orderedLevels", "title": "Evaluation smoke", "description": "CI",
        "sections": [{"items": [{"kind": "level", "levelVersionId": version}]}]
    }, "POST", 201)
    case_route = "/api/teacher/cases/" + case["id"]
    teacher.request(case_route + "/publish", method="POST")
    share = teacher.request(case_route + "/share-link", method="POST")
    student_route = "/api/student/cases/" + share["token"]
    print("PASS  Level published with one public and one hidden test")
    student = Session(origin)
    student.request(student_route + "/participants", {"displayName": "Smoke student"}, "POST", 201)
    attempt = student.request(student_route + "/attempts", method="POST", status=201)
    evaluate = student_route + "/attempts/" + attempt["attemptId"] + "/levels/" + version + "/evaluate"
    left, right = str(uuid.uuid4()), str(uuid.uuid4())
    program = {"nodes": [{"id": left, "kind": "Input"}, {"id": right, "kind": "Output"}],
               "connections": [{"fromNodeId": left, "toNodeId": right}]}
    operation = str(uuid.uuid4())
    incorrect = {
        "nodes": [*program["nodes"], {"id": operation, "kind": "Operation", "config": "+ 1"}],
        "connections": [{"fromNodeId": left, "toNodeId": operation}, {"fromNodeId": operation, "toNodeId": right}]}
    failed = student.request(evaluate, incorrect, "POST")
    if failed["passed"] or failed["attemptCompleted"] or failed["publicTestResults"][0]["actual"] != "8":
        raise RuntimeError("Incorrect solution unexpectedly passed or returned a wrong diagnostic")
    print("PASS  Incorrect solution -> 200; expected = 7; actual = 8; attempt remains open")
    result = student.request(evaluate, program, "POST")
    public = result["publicTestResults"]
    if not result["passed"] or not result["attemptCompleted"] or len(public) != 1 or public[0]["actual"] != "7":
        raise RuntimeError("Unexpected public evaluation result")
    print("PASS  POST evaluate -> 200; output = 7; public results = 1; hidden result omitted")
    current = student.request(student_route + "/attempts/current")
    if current["attemptId"] != attempt["attemptId"] or current["status"] != "Completed" or current["completedLevelCount"] != 1:
        raise RuntimeError("Student progress was not persisted")
    report = teacher.request(case_route + "/report")
    if len(report["participants"]) != 1 or report["participants"][0]["bestProgress"] != 1:
        raise RuntimeError("Teacher report does not reflect completed attempt")
    print("PASS  GET current -> Completed; PostgreSQL-backed teacher report -> 1 completed level")

    return teacher, case["id"]


if __name__ == "__main__":
    main(sys.argv[1].rstrip("/"))
