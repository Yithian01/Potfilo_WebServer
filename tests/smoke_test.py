from contextlib import closing
import datetime
import json
import os
from pathlib import Path
import socket
import sqlite3
import struct
import subprocess
import tempfile
import time
import urllib.error
import urllib.request

PROJECT = Path(__file__).resolve().parents[1]
WEB = PROJECT / "Potfilo.Web"


def free_port():
    with socket.socket() as listener:
        listener.bind(("127.0.0.1", 0))
        return listener.getsockname()[1]


def request(base, path, method="GET", payload=None):
    body = None if payload is None else json.dumps(payload).encode()
    req = urllib.request.Request(base + path, data=body, method=method,
                                 headers={"Content-Type": "application/json"})
    try:
        response = urllib.request.urlopen(req, timeout=2)
    except urllib.error.HTTPError as error:
        response = error
    with response:
        return response.status, response.headers.get_content_type(), response.read()


def main():
    http, tcp = free_port(), free_port()
    while tcp == http:
        tcp = free_port()
    base = f"http://127.0.0.1:{http}"

    with tempfile.TemporaryDirectory() as temp:
        database = Path(temp) / "test-game-results.db"
        env = dict(os.environ, ASPNETCORE_ENVIRONMENT="Development", DatabasePath=str(database),
                   GameTcp__Port=str(tcp))
        binary = WEB / "bin/Debug/net8.0/Potfilo.Web.dll"

        def start():
            process = subprocess.Popen(["dotnet", str(binary), "--urls", base],
                                       cwd=WEB, env=env, stdout=subprocess.DEVNULL)
            for _ in range(60):
                if process.poll() is not None:
                    raise RuntimeError(f"Server stopped with code {process.returncode}")
                try:
                    if request(base, "/api/v1/health/live")[0] == 200:
                        return process
                except OSError:
                    time.sleep(0.1)
            process.terminate()
            process.wait(timeout=10)
            raise TimeoutError("HTTP health endpoint did not become ready")

        def check(path, expected, method="GET", payload=None, status=200):
            actual, _, body = request(base, path, method, payload)
            assert actual == status, (path, actual, body)
            value = json.loads(body)
            assert value == expected, (path, value, expected)

        path = "/api/Ranking"
        timestamp = "2026-12-02T14:00:00+09:00"
        record = {"id": 999, "userId": 7, "userName": "Arin", "userEmail": "arin@example.com",
                  "score": 30, "date": timestamp}
        server = start()
        try:
            status, content_type, home = request(base, "/")
            assert (status, content_type) == (200, "text/html")
            assert b'href="/login/"' in home and b'href="/signup/"' in home
            status, content_type, html = request(base, "/api/Values")
            assert (status, content_type) == (200, "text/html") and b"Test1" in html and b"red" in html
            assert request(base, "/swagger/v1/swagger.json")[0] == 200
            assert request(base, "/swagger/index.html")[0] == 200
            weather = json.loads(request(base, "/WeatherForecast")[2])
            today = datetime.date.today()
            assert [day["date"] for day in weather] == [
                (today + datetime.timedelta(days=offset)).isoformat() for offset in range(1, 6)]
            assert all(day["temperatureF"] == 32 + int(day["temperatureC"] / 0.5556) for day in weather)
            check(path, [])
            check(path + "/999", None)
            assert request(base, path, "POST", {"score": 9})[0] == 422
            assert request(base, path, "POST", dict(record, userEmail=None))[0] == 422
            for score in (10, 30, 20):
                check(path, True, "POST", dict(record, score=score))
            rows = json.loads(request(base, path)[2])
            assert [row["score"] for row in rows] == [30, 20, 10]
            assert 999 not in [row["id"] for row in rows]
            first = min(row["id"] for row in rows)
            check(path, True, "PUT", dict(record, userName="Do not replace", score=50))
            check(path, False, "PUT", dict(record, userId=99))
            updated = dict(record, id=first, score=50)
            check(f"{path}/{first}", updated)
            assert [row["score"] for row in json.loads(request(base, path)[2])] == [50, 30, 20]

            frame = struct.pack(">I", 4) + b"ping"
            pong = struct.pack(">I", 4) + b"pong"
            with socket.create_connection(("127.0.0.1", tcp), 2) as first_room, \
                 socket.create_connection(("127.0.0.1", tcp), 2) as second_room, \
                 first_room.makefile("rb") as first_stream, second_room.makefile("rb") as second_stream:
                first_room.sendall(frame[:2])
                second_room.sendall(frame)
                assert second_stream.read(len(pong)) == pong
                first_room.sendall(frame[2:] + frame)
                assert first_stream.read(len(pong) * 2) == pong * 2
        finally:
            server.terminate()
            server.wait(timeout=10)

        server = start()
        try:
            check(f"{path}/{first}", updated)
            with closing(sqlite3.connect(database)) as db, db:
                db.execute("""CREATE TRIGGER reject_test_score BEFORE UPDATE ON GameResults
                              WHEN NEW.Score = 999
                              BEGIN SELECT RAISE(ABORT, 'test write failure'); END""")
            status, _, body = request(base, path, "PUT", dict(record, score=999))
            assert status == 500 and b"test write failure" not in body
            check(f"{path}/{first}", updated)
            check(f"{path}/{first}", True, "DELETE")
            check(f"{path}/{first}", False, "DELETE")
            check(f"{path}/{first}", None)
        finally:
            server.terminate()
            server.wait(timeout=10)

    print("Smoke test passed: HTTP examples, Swagger, ranking CRUD, restart, rollback, and concurrent TCP.")


if __name__ == "__main__":
    main()
