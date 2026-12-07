"""Verifica una instancia aislada de BREACH con cuentas ficticias."""
import argparse
import base64
import hashlib
import hmac
import html as html_entities
import http.cookiejar
import json
import re
import secrets
import sqlite3
import ssl
import struct
import time
import urllib.error
import urllib.parse
import urllib.request


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("origin")
    parser.add_argument("database")
    parser.add_argument("--dev-insecure", action="store_true", help="Solo para la instancia de localhost con un certificado de prueba.")
    args = parser.parse_args()
    if args.dev_insecure and urllib.parse.urlsplit(args.origin).hostname != "localhost":
        parser.error("--dev-insecure requiere localhost")
    tls = ssl._create_unverified_context() if args.dev_insecure else ssl.create_default_context()
    browser = urllib.request.build_opener(
        urllib.request.HTTPSHandler(context=tls),
        urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()),
    )

    def request(path, *, form=None, body=None, expected=200):
        headers = {}
        data = None
        if form is not None:
            data = urllib.parse.urlencode(form).encode()
            headers = {"Content-Type": "application/x-www-form-urlencoded"}
        if body is not None:
            data = json.dumps(body).encode()
            headers = {"Content-Type": "application/json"}
        try:
            response = browser.open(urllib.request.Request(args.origin + path, data=data, headers=headers), timeout=10)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            content = response.read().decode()
            assert response.status == expected, (path, response.status, expected)
            return html_entities.unescape(content)

    def flow_start():
        return json.loads(request("/device/start", body={}))

    def poll(flow, expected=200, proof=None):
        return request("/device/poll", body={"flow": flow["flow"], "proof": proof or flow["proof"]}, expected=expected)

    def token(html):
        return re.search(r'name="__RequestVerificationToken" value="([^"]+)"', html).group(1)

    def local(flow, alias, password, mode="login", pin=None):
        html = request("/access?flow=" + flow["flow"])
        return request("/local", form={
            "flow": flow["flow"], "pin": flow["pin"] if pin is None else pin, "alias": alias,
            "password": password, "mode": mode, "__RequestVerificationToken": token(html),
        })

    def factor(flow, html, code):
        return request("/factor", form={
            "flow": flow["flow"], "code": code, "__RequestVerificationToken": token(html),
        })

    password = "demo-" + secrets.token_hex(16)
    alias = "qa_" + secrets.token_hex(4)
    first = flow_start()
    assert json.loads(poll(first)) == {"ready": False, "alias": None}
    poll(first, 404, "Z" * 43)
    request("/local", form={"flow": first["flow"]}, expected=400)
    assert "no coincide" in local(first, alias, password, "register", pin="incorrecto")
    enrollment = local(first, alias, password, "register")
    seed = re.search(r"<code>([A-Z2-7]{32})</code>", enrollment).group(1)
    assert "Código incorrecto" in factor(first, enrollment, "00000")
    assert not json.loads(poll(first))["ready"]
    key = base64.b32decode(seed)
    step = int(time.time()) // 30
    digest = hmac.new(key, struct.pack(">Q", step), hashlib.sha1).digest()
    offset = digest[-1] & 15
    value = struct.unpack(">I", digest[offset:offset + 4])[0] & 0x7fffffff
    code = f"{value % 1_000_000:06d}"
    assert "Identidad verificada" in factor(first, enrollment, code)
    assert json.loads(poll(first)) == {"ready": True, "alias": alias}
    poll(first, 404)

    second = flow_start()
    prompt = local(second, alias, password)
    assert "<code>" not in prompt
    assert "ya utilizado" in factor(second, prompt, code)
    assert not json.loads(poll(second))["ready"]

    other_alias = alias + "_other"
    other = flow_start()
    assert "<code>" in local(other, other_alias, password, "register")
    locked = flow_start()
    for _ in range(5):
        assert "No se pudo iniciar sesión" in local(locked, alias, "invalida-" + secrets.token_hex(12))
    assert "No se pudo iniciar sesión" in local(locked, alias, password)

    with sqlite3.connect(args.database) as db:
        rows = db.execute(
            'SELECT "PasswordHash", "TotpSecret", "LockoutEnd" FROM "AspNetUsers" WHERE "Alias" IN (?, ?) ORDER BY "Alias"',
            (alias, other_alias),
        ).fetchall()
    assert len(rows) == 2 and rows[0][0] != rows[1][0]
    for password_hash, encrypted, _ in rows:
        header = base64.b64decode(password_hash)
        assert header[0] == 1 and struct.unpack(">I", header[5:9])[0] == 210_000
        assert password not in password_hash and encrypted is not None and key not in encrypted
    assert rows[0][2] is not None
    print("PASS: registro, antifalsificación, enlace, TOTP obligatorio, antirreuso, bloqueo y almacenamiento.")


if __name__ == "__main__":
    main()
