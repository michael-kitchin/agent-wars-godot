"""Command line of the chart tool. Run ``python -m tools.doc_charts --data doc/data --output doc/media``."""

from __future__ import annotations

import argparse
import sys
from pathlib import Path


def main(argv: list[str] | None = None) -> int:
    """Draws the charts and prints the file names."""
    parser = argparse.ArgumentParser(prog="python -m tools.doc_charts", description=__doc__)
    parser.add_argument("--data", type=Path, required=True, help="the folder of the effort CSV files")
    parser.add_argument("--output", type=Path, required=True, help="the folder for the PNG files")
    args = parser.parse_args(argv)
    from tools.doc_charts.shaping import ChartError

    try:
        from tools.doc_charts.plotting import draw_all

        for name in draw_all(args.data, args.output):
            print(name)
    except ChartError as error:
        print(f"doc_charts: {error}", file=sys.stderr)
        return 1
    except ImportError:
        print("doc_charts: matplotlib is not installed. Run python -m pip install -r tools/doc_charts/requirements.txt -c tools/pipeline-constraints.txt", file=sys.stderr)
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main())
