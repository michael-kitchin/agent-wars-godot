"""Checks that every picture that the documents name exists, and that the shot manifest is sound."""

from __future__ import annotations

import re
import unittest
from pathlib import Path
from urllib.parse import unquote

from tools.doc_shots.manifest import load_manifest
from tools.repo_paths import REPOSITORY_ROOT

MEDIA = REPOSITORY_ROOT / "doc" / "media"
RAW_PREFIX = "https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/"
IMAGE = re.compile(r"!\[[^\]]*\]\(\s*<?([^)\s>]+)>?[^)]*\)|<img[^>]+src=\"([^\"]+)\"")


def documents() -> list[Path]:
    """The README and every Markdown file under doc."""
    return [REPOSITORY_ROOT / "README.md", *sorted((REPOSITORY_ROOT / "doc").rglob("*.md"))]


def named_pictures(document: Path) -> list[str]:
    """The files in doc/media that the document names, from relative and absolute links."""
    return pictures_in(document.read_text(encoding="utf-8"), document.parent) if document.is_file() else []


def pictures_in(text: str, folder: Path) -> list[str]:
    """The files in doc/media that Markdown text names, with relative links read from the given folder."""
    names = []
    for match in IMAGE.finditer(text):
        target = unquote(match.group(1) or match.group(2))
        if target.startswith(RAW_PREFIX):
            names.append(target[len(RAW_PREFIX):])
        elif not target.startswith(("http://", "https://", "data:")):
            resolved = (folder / target).resolve()
            if MEDIA in resolved.parents:
                names.append(resolved.name)
    return names


class DocMediaTests(unittest.TestCase):
    """The pictures of the documents."""

    def test_every_picture_that_a_document_names_exists(self) -> None:
        missing = [f"{document.name}: {name}" for document in documents() for name in named_pictures(document) if not (MEDIA / name).is_file()]
        self.assertEqual(missing, [])

    def test_every_picture_in_the_media_folder_is_named_by_a_document(self) -> None:
        named = {name for document in documents() for name in named_pictures(document)}
        unused = sorted(path.name for path in MEDIA.glob("*.png") if path.name not in named)
        self.assertEqual(unused, [])

    def test_the_shot_manifest_is_valid(self) -> None:
        shots = load_manifest()
        self.assertEqual(len({shot.file for shot in shots}), len(shots))

    def test_the_link_reader_finds_relative_and_absolute_links_and_ignores_other_pictures(self) -> None:
        text = (
            f"![a](media/one.png) ![b]({RAW_PREFIX}two.png) <img src=\"media/three.png\" alt=\"c\">\n"
            "![d](https://example.com/x.png) ![e](../other/four.png) [link](media/five.png)"
        )
        self.assertEqual(pictures_in(text, REPOSITORY_ROOT / "doc"), ["one.png", "two.png", "three.png"])


if __name__ == "__main__":
    unittest.main()
