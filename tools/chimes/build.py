"""Builds the two chime sounds of the client with the standard library alone.

Usage: python -m tools.chimes.build [--check]

Without options it writes ready.wav and match_over.wav into AgentWars.Godot/Assets/Sounds.
With --check it builds them again in memory and exits with 1 when a committed file differs
by more than one step in any sample, because math.sin can differ in its last bit between systems.
"""
import argparse
import io
import math
import struct
import sys
import wave
from pathlib import Path
from tools.repo_paths import REPOSITORY_ROOT

RATE = 44100
PEAK = 0.45
OUTPUT = REPOSITORY_ROOT / "AgentWars.Godot" / "Assets" / "Sounds"
SINGLE_SECONDS = 0.6
GAP_SECONDS = 0.18
FOURTH = 4.0 / 3.0
BASE_HZ = 660.0


def tone(frequency: float, seconds: float) -> list[float]:
    """One soft tone: a sine with a quieter overtone, a short attack and an exponential fade."""
    count = int(RATE * seconds)
    attack = int(RATE * 0.01)
    samples = []
    for index in range(count):
        time = index / RATE
        wave_value = math.sin(2 * math.pi * frequency * time) + 0.25 * math.sin(2 * math.pi * 2 * frequency * time)
        envelope = math.exp(-time * 6.0) * min(1.0, index / attack)
        samples.append(wave_value / 1.25 * envelope)
    return samples


def mix(parts: list[tuple[float, list[float]]]) -> bytes:
    """Lays tones at their start times in seconds and returns 16-bit little-endian mono samples."""
    total = max(int(RATE * start) + len(samples) for start, samples in parts)
    buffer = [0.0] * total
    for start, samples in parts:
        offset = int(RATE * start)
        for index, value in enumerate(samples):
            buffer[offset + index] += value
    return b"".join(struct.pack("<h", round(max(-1.0, min(1.0, value * PEAK)) * 32767)) for value in buffer)


def build() -> dict[str, bytes]:
    """Returns the sample data of each file by name."""
    first = tone(BASE_HZ, SINGLE_SECONDS)
    second = tone(BASE_HZ * FOURTH, SINGLE_SECONDS)
    return {
        "ready.wav": mix([(0.0, first)]),
        "match_over.wav": mix([(0.0, first), (SINGLE_SECONDS * 0.5 + GAP_SECONDS, second)]),
    }


def to_wav(frames: bytes) -> bytes:
    """Wraps the samples in a WAV file."""
    buffer = io.BytesIO()
    with wave.open(buffer, "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(frames)
    return buffer.getvalue()


def read_frames(path: Path) -> bytes:
    """Reads the samples of a WAV file."""
    with wave.open(str(path), "rb") as file:
        return file.readframes(file.getnframes())


def same_within_one_step(left: bytes, right: bytes) -> bool:
    """True when both sample strings have the same length and no sample differs by more than one."""
    if len(left) != len(right):
        return False
    count = len(left) // 2
    first = struct.unpack(f"<{count}h", left)
    second = struct.unpack(f"<{count}h", right)
    return all(abs(a - b) <= 1 for a, b in zip(first, second))


def main(arguments: list[str]) -> int:
    """Writes the files, or with --check compares them."""
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--check", action="store_true", help="compare the committed files with a fresh build")
    options = parser.parse_args(arguments)
    built = build()
    if options.check:
        failed = False
        for name, frames in built.items():
            path = OUTPUT / name
            if not path.exists() or not same_within_one_step(frames, read_frames(path)):
                print(f"{name} differs from a fresh build")
                failed = True
        return 1 if failed else 0
    OUTPUT.mkdir(parents=True, exist_ok=True)
    for name, frames in built.items():
        (OUTPUT / name).write_bytes(to_wav(frames))
        print(f"wrote {name}")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
