"""Measure the frame times of the map while model calls and saves run beside it.

Run it as ``python -m tools.measure_busy_map``. It starts a small model server
from the Python standard library on a free loopback port, then runs the Godot
client with ``measure=<file> busy=<server address>`` for each map. The client
sends model calls to the server and saves a match file while its camera moves.
The script reads the JSON that the client wrote and fails when a frame was too
slow, or when a view had no finished call or save, or any failure.

The server runs outside the client's process, so its own work cannot pause the
client, and no server ships with the game. The client needs a window. It needs
``GODOT_PATH`` unless ``--program`` names an exported client.
"""

from __future__ import annotations

import argparse
import json
import os
import subprocess
import sys
import tempfile
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from typing import Any, Final

from tools.check_scene import CLIENT_DIR, find_problems

DEFAULT_MAPS: Final[str] = "global,western_europe"
WORST_FRAME_LIMIT_MS: Final[float] = 100.0
MAP_TIME_LIMIT_SECONDS: Final[int] = 300
REPLY_CHARACTERS: Final[int] = 64_000
REPLY_PIECES: Final[int] = 40
PIECE_PAUSE_SECONDS: Final[float] = 0.05
VIEW_NAMES: Final[tuple[str, ...]] = ("wide", "middle", "close", "closest")


def make_reply_body(characters: int = REPLY_CHARACTERS) -> bytes:
    """
    Why this exists:
        Build the one reply that the fake server gives to every chat call.
    When to use:
        Once for each server.
    What to expect:
        A JSON object of about ``characters`` characters in the shape of an OpenRouter chat reply.
    """
    sentence = "Seat two advances along the coast road and holds the river crossing. "
    content = (sentence * (characters // len(sentence) + 1))[:characters]
    reply = {"provider": "Fake", "choices": [{"message": {"content": content}, "finish_reason": "stop"}]}
    return json.dumps(reply).encode("utf-8")


class ModelServer:
    """A model server on a free loopback port that answers slowly, in pieces."""

    def __init__(self, pause_seconds: float = PIECE_PAUSE_SECONDS, pieces: int = REPLY_PIECES) -> None:
        """
        Why this exists:
            Give the client a model call that takes about two seconds and arrives in pieces, as a real one does.
        When to use:
            Before the client starts.
        What to expect:
            A server that listens on 127.0.0.1, port chosen by the system, once ``start`` is called.
        """
        self.pause_seconds = pause_seconds
        self.pieces = pieces
        self.body = make_reply_body()
        self.requests = 0
        self._lock = threading.Lock()
        server = self

        class Handler(BaseHTTPRequestHandler):
            """Answers one request."""

            protocol_version = "HTTP/1.1"

            def log_message(self, format: str, *args: Any) -> None:  # noqa: A002
                """Keeps the console free of one line for each request."""

            def handle(self) -> None:
                """Ends quietly when the client closes or aborts a connection, as it does at the end of a run."""
                try:
                    super().handle()
                except ConnectionError:
                    return

            def do_GET(self) -> None:  # noqa: N802
                """Answers the model list with no models."""
                data = b'{"data":[]}'
                self.send_response(200)
                self.send_header("Content-Type", "application/json")
                self.send_header("Content-Length", str(len(data)))
                self.end_headers()
                self.wfile.write(data)

            def do_POST(self) -> None:  # noqa: N802
                """Reads the request and sends the reply in pieces."""
                length = int(self.headers.get("Content-Length", "0"))
                remaining = length
                while remaining > 0:
                    chunk = self.rfile.read(min(remaining, 65536))
                    if not chunk:
                        return
                    remaining -= len(chunk)
                with server._lock:
                    server.requests += 1
                self.send_response(200)
                self.send_header("Content-Type", "application/json")
                self.send_header("Content-Length", str(len(server.body)))
                self.end_headers()
                size = -(-len(server.body) // server.pieces)
                try:
                    for start in range(0, len(server.body), size):
                        self.wfile.write(server.body[start : start + size])
                        self.wfile.flush()
                        time.sleep(server.pause_seconds)
                except (BrokenPipeError, ConnectionResetError, ConnectionAbortedError):
                    return

        self._http = ThreadingHTTPServer(("127.0.0.1", 0), Handler)
        self._http.daemon_threads = True
        self._thread = threading.Thread(target=self._http.serve_forever, daemon=True)

    @property
    def address(self) -> str:
        """The address to give the client, with the port that the system chose."""
        return f"http://127.0.0.1:{self._http.server_address[1]}/"

    def start(self) -> None:
        """Starts answering requests on a thread of this process."""
        self._thread.start()

    def stop(self) -> None:
        """Stops the server and waits for its thread. It touches no other process."""
        self._http.shutdown()
        self._http.server_close()
        self._thread.join(timeout=10)


def find_verdict_problems(result: dict[str, Any], limit_ms: float = WORST_FRAME_LIMIT_MS) -> list[str]:
    """
    Why this exists:
        Decide from the client's JSON whether the map stayed smooth under load.
    When to use:
        After a run, for each map.
    What to expect:
        A list of reasons, empty when every view had a worst frame at or under the limit and at least one finished call and save, with no failure.
    """
    refusal = result.get("refusal")
    if refusal:
        return [f"Refused: {refusal}"]
    views = result.get("views") or {}
    problems = [f"No view named {name} was measured" for name in VIEW_NAMES if name not in views]
    for name, view in views.items():
        worst = view.get("worst_ms")
        if not isinstance(worst, (int, float)) or worst > limit_ms:
            problems.append(f"The {name} view had a worst frame of {worst} ms, over {limit_ms:g} ms")
        busy = view.get("busy")
        if not isinstance(busy, dict):
            problems.append(f"The {name} view has no counts of the load")
            continue
        if busy.get("calls", 0) < 1:
            problems.append(f"The {name} view had no finished call")
        if busy.get("saves", 0) < 1:
            problems.append(f"The {name} view had no finished save")
        if busy.get("failures", 0) != 0:
            problems.append(f"The {name} view had {busy.get('failures')} failed calls or saves")
    return problems


def describe_views(map_id: str, result: dict[str, Any]) -> list[str]:
    """
    Why this exists:
        Print one line for each view, so a person can see the numbers behind the verdict.
    When to use:
        After a run, for each map.
    What to expect:
        One line per measured view, in the order of the views.
    """
    lines = [f"{map_id} graphics card: {result.get('graphics_card', 'unknown')}"]
    for name, view in (result.get("views") or {}).items():
        busy = view.get("busy") or {}
        lines.append(
            f"{map_id} {name}: average {view.get('average_ms', 0):.2f} ms, p99 {view.get('p99_ms', 0):.2f} ms, "
            f"worst {view.get('worst_ms', 0):.2f} ms, {busy.get('calls', 0)} calls, {busy.get('saves', 0)} saves, {busy.get('failures', 0)} failures"
        )
    return lines


def build_command(program: str | None, godot_path: str | None, map_id: str, file: Path, address: str) -> list[str]:
    """
    Why this exists:
        Make the one command that runs the client for a map, from the editor's program or an exported one.
    When to use:
        Before each run.
    What to expect:
        The program, then the project when it is Godot itself, then ``--`` and the options.
    """
    options = ["--", f"map={map_id}", f"measure={file}", f"busy={address}"]
    if program is not None:
        return [program, *options]
    assert godot_path is not None
    return [godot_path, "--path", str(CLIENT_DIR), *options]


def run_map(command: list[str], file: Path) -> tuple[dict[str, Any] | None, list[str]]:
    """
    Why this exists:
        Run the client for one map and collect what it wrote.
    When to use:
        Once for each map.
    What to expect:
        The parsed JSON or None, and the problems found in the output, the exit code and the time.
    """
    try:
        completed = subprocess.run(
            command,
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="replace",
            timeout=MAP_TIME_LIMIT_SECONDS,
            check=False,
        )
    except OSError as error:
        return None, [f"Could not start the client: {error}"]
    except subprocess.TimeoutExpired:
        # subprocess.run has already killed the process that it started.
        return None, [f"The client did not end within {MAP_TIME_LIMIT_SECONDS} seconds"]
    output = completed.stdout + "\n" + completed.stderr
    problems = [problem for problem in find_problems(output) if not problem.startswith("Missing line:")]
    if completed.returncode != 0:
        problems.append(f"The client exited with code {completed.returncode}")
    if not file.exists():
        problems.append("The client wrote no JSON")
        return None, problems + [output[-2000:]]
    return json.loads(file.read_text(encoding="utf-8")), problems


def main(argv: list[str] | None = None) -> int:
    """Run every map and return 0 when all of them pass."""
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")  # type: ignore[attr-defined]
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--program", help="an exported client to run instead of the project")
    parser.add_argument("--maps", default=DEFAULT_MAPS, help="comma-separated map IDs")
    args = parser.parse_args(argv)
    godot_path = os.environ.get("GODOT_PATH")
    program = str(Path(args.program).resolve()) if args.program else None
    if args.program is None and not godot_path:
        print("GODOT_PATH is not set. Point it at the Godot console program, or pass --program.")
        return 1
    failed = False
    server = ModelServer()
    server.start()
    try:
        with tempfile.TemporaryDirectory(prefix="agentwars-busy-") as folder:
            for map_id in [part.strip() for part in args.maps.split(",") if part.strip()]:
                file = Path(folder) / f"{map_id}.json"
                result, problems = run_map(build_command(program, godot_path, map_id, file, server.address), file)
                if result is not None:
                    for line in describe_views(map_id, result):
                        print(line)
                    problems += find_verdict_problems(result)
                for problem in problems:
                    print(f"{map_id}: {problem}")
                failed = failed or bool(problems)
    finally:
        server.stop()
    print("BUSY MAP CHECK FAILED" if failed else "Busy map check passed.")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
