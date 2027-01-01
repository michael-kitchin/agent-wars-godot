"""Draws the five charts with matplotlib.

Purpose: Turns shaped series into 2000 px wide PNG files in the look of the reference's charts: paired horizontal bars, plain background, two colors, labels at the bar ends and no title inside the picture.
When to use: Call ``draw_all`` once. It needs matplotlib, which the pull request checks do not install.
Expected outcome: ``hours-and-tokens-by-stage.png``, ``hours-and-tokens-by-domain.png``, ``hours-and-tokens-by-milestone.png``, ``tokens-by-kind-and-model.png`` and ``milestone-timeline.png``.
Exceptions: ``ChartError`` for bad data, ``ImportError`` when matplotlib is missing.
"""

from __future__ import annotations

from datetime import datetime, timedelta
from pathlib import Path
from typing import Final

import matplotlib

matplotlib.use("Agg")
import matplotlib.dates as mdates  # noqa: E402
import matplotlib.pyplot as plt  # noqa: E402
from matplotlib.patches import Patch  # noqa: E402

from tools.doc_charts import shaping  # noqa: E402
from tools.doc_charts.shaping import Share  # noqa: E402

DPI: Final[int] = 200
WIDTH_INCHES: Final[int] = 10
"""Ten inches at 200 dpi make 2000 pixels."""

HOURS_COLOR: Final[str] = "#2878D6"
TOKENS_COLOR: Final[str] = "#EC6836"
PLANNING_COLOR: Final[str] = "#9CC3F0"
BACKGROUND: Final[str] = "#FCFBFA"
TEXT: Final[str] = "#1F1E1D"
MUTED: Final[str] = "#5E5D5A"
GRID: Final[str] = "#E4E2DE"
KIND_COLORS: Final[tuple[str, ...]] = ("#2878D6", "#EC6836", "#2E9E6B", "#8A5CC2")
MODEL_COLORS: Final[tuple[str, ...]] = ("#2878D6", "#EC6836", "#2E9E6B", "#8A5CC2", "#C9A227", "#D1507E", "#3AA6B9")


LEGEND_ROW_INCHES: Final[float] = 0.2


def short_tokens(tokens: int) -> str:
    """Writes a token count as ``1.2B``, ``345M`` or ``12K``."""
    if tokens >= 1_000_000_000:
        return f"{tokens / 1e9:.2f}B"
    return f"{tokens / 1e6:.0f}M" if tokens >= 1_000_000 else f"{tokens / 1e3:.0f}K"


def _figure(height: float, columns: int = 1):
    """A figure of the chart width with the plain background."""
    fig, axes = plt.subplots(1, columns, figsize=(WIDTH_INCHES, height), facecolor=BACKGROUND, squeeze=False)
    for ax in axes[0]:
        ax.set_facecolor(BACKGROUND)
        for side in ("top", "right"):
            ax.spines[side].set_visible(False)
        ax.spines["left"].set_color(GRID)
        ax.spines["bottom"].set_color(GRID)
        ax.tick_params(colors=MUTED, labelsize=8)
    return fig, list(axes[0])


def _save(fig, path: Path) -> None:
    """Saves at 200 dpi with no cropping, so the width stays 2000 px."""
    fig.savefig(path, dpi=DPI, facecolor=BACKGROUND)
    plt.close(fig)


def paired_bars(shares: list[Share], path: Path, label_size: float = 9, row_height: float = 0.55, names: list[str] | None = None, left: float = 0.2) -> None:
    """Draws hours and tokens as paired horizontal bars, each a share of its own total."""
    count = len(shares)
    fig, (ax,) = _figure(row_height * count + 1.3)
    total_hours = sum(s.hours for s in shares)
    total_tokens = sum(s.tokens for s in shares)
    for index, share in enumerate(shares):
        ax.barh(index - 0.19, share.hours_share, height=0.34, color=HOURS_COLOR)
        ax.barh(index + 0.19, share.token_share, height=0.34, color=TOKENS_COLOR)
        if share.hours > 0:
            text = f"{share.hours_share:.0f}% · {share.hours:.0f} h" if share.hours >= 10 else f"{share.hours_share:.1f}% · {share.hours:.1f} h"
            ax.text(share.hours_share + 0.4, index - 0.19, text, va="center", fontsize=label_size - 1, color=TEXT)
        ax.text(share.token_share + 0.4, index + 0.19, f"{share.token_share:.0f}% · {short_tokens(share.tokens)}" if share.token_share >= 10 else f"{share.token_share:.1f}% · {short_tokens(share.tokens)}", va="center", fontsize=label_size - 1, color=TEXT)
    ax.set_yticks(range(count), names or [s.name for s in shares], fontsize=label_size, color=TEXT)
    ax.set_ylim(count - 0.5, -0.5)
    top = max(max(s.hours_share, s.token_share) for s in shares)
    ax.set_xlim(0, top * 1.28)
    ax.xaxis.set_major_formatter(lambda value, _: f"{value:.0f}%")
    ax.grid(axis="x", color=GRID, linewidth=0.8)
    ax.set_axisbelow(True)
    ax.legend(
        handles=[Patch(color=HOURS_COLOR, label=f"Counted time (share of {total_hours:.0f} h)"), Patch(color=TOKENS_COLOR, label=f"Claude Code tokens (share of {total_tokens / 1e9:.2f}B)")],
        loc="lower center", bbox_to_anchor=(0.5, 1.0), ncol=2, frameon=False, fontsize=9, labelcolor=TEXT,
    )
    fig.subplots_adjust(left=left, right=0.97, top=1 - 0.5 / (row_height * count + 1.3), bottom=0.6 / (row_height * count + 1.3))
    _save(fig, path)


def milestone_bars(shares: list[Share], titles: dict[str, str], path: Path) -> None:
    """The per-milestone chart: one pair of bars for each row, in merge order."""
    names = [s.name if s.name == shaping.UNATTRIBUTED else f"{s.name}  {titles.get(s.name, '')}".rstrip() for s in shares]
    paired_bars(shares, path, label_size=7.5, row_height=0.3, names=names, left=0.3)


def kinds_and_models(kinds: dict[str, dict[str, int]], models: dict[str, dict[str, int]], path: Path) -> None:
    """For each stage, one stacked bar of the four token kinds and one of the models."""
    stages = list(kinds)
    model_names = sorted({m for stack in models.values() for m in stack}, key=lambda m: -sum(s.get(m, 0) for s in models.values()))
    # Two legend rows fit the margin below the axes. Each further row of the longer legend, at two columns, gets its own room.
    extra = LEGEND_ROW_INCHES * max(0, (max(len(shaping.KIND_COLUMNS), len(model_names)) + 1) // 2 - 2)
    height = 0.6 * len(stages) + 1.9 + extra
    fig, (left, right) = _figure(height, 2)
    _stack(left, stages, kinds, [c for c, _ in shaping.KIND_COLUMNS], dict(shaping.KIND_COLUMNS), KIND_COLORS)
    _stack(right, stages, models, model_names, {m: m for m in model_names}, MODEL_COLORS)
    left.set_yticks(range(len(stages)), stages, fontsize=9, color=TEXT)
    right.set_yticks([])
    left.set_title("By kind of token", fontsize=10, color=TEXT, loc="left")
    right.set_title("By model", fontsize=10, color=TEXT, loc="left")
    fig.subplots_adjust(left=0.17, right=0.97, top=1 - 0.7 / height, bottom=(0.9 + extra) / height, wspace=0.08)
    _save(fig, path)


def _stack(ax, stages: list[str], data: dict[str, dict[str, int]], series: list[str], names: dict[str, str], colors: tuple[str, ...]) -> None:
    """Draws horizontal stacked bars in billions of tokens, with the total at each end."""
    left = [0.0] * len(stages)
    for position, name in enumerate(series):
        values = [data[stage].get(name, 0) / 1e9 for stage in stages]
        ax.barh(range(len(stages)), values, left=left, height=0.6, color=colors[position % len(colors)], label=names[name])
        left = [a + b for a, b in zip(left, values)]
    for index, total in enumerate(left):
        ax.text(total + max(left) * 0.01, index, f"{total:.2f}B", va="center", fontsize=8, color=TEXT)
    ax.set_ylim(len(stages) - 0.5, -0.5)
    ax.set_xlim(0, max(left) * 1.18)
    ax.xaxis.set_major_formatter(lambda value, _: f"{value:.1f}B")
    ax.grid(axis="x", color=GRID, linewidth=0.8)
    ax.set_axisbelow(True)
    ax.legend(loc="upper center", bbox_to_anchor=(0.5, -0.08), ncol=2, frameon=False, fontsize=8, labelcolor=TEXT)


def timeline(segments: list[shaping.Segment], labels: list[str], path: Path) -> None:
    """One lane for each row on a shared time axis. Planning is light, build is dark, idle time is empty."""
    lane = {label: index for index, label in enumerate(labels)}
    fig, (ax,) = _figure(0.2 * len(labels) + 1.4)
    minimum = timedelta(minutes=20)
    for segment in segments:
        start = segment.start.replace(tzinfo=None)
        end = max(segment.end.replace(tzinfo=None), start + minimum)
        color = PLANNING_COLOR if segment.kind == "planning" else HOURS_COLOR
        ax.barh(lane[segment.label], mdates.date2num(end) - mdates.date2num(start), left=mdates.date2num(start), height=0.7, color=color)
    ax.set_yticks(range(len(labels)), labels, fontsize=6.5, color=TEXT)
    ax.set_ylim(len(labels) - 0.5, -0.5)
    ax.xaxis_date()
    ax.xaxis.set_major_locator(mdates.DayLocator())
    ax.xaxis.set_major_formatter(mdates.DateFormatter("%b %d"))
    ax.set_xlabel(f"Local time ({shaping.LOCAL_LABEL})", fontsize=8, color=MUTED)
    ax.grid(axis="x", color=GRID, linewidth=0.8)
    ax.set_axisbelow(True)
    ax.legend(handles=[Patch(color=PLANNING_COLOR, label="Planning"), Patch(color=HOURS_COLOR, label="Build")], loc="lower center", bbox_to_anchor=(0.5, 1.0), ncol=2, frameon=False, fontsize=9, labelcolor=TEXT)
    height = 0.2 * len(labels) + 1.4
    fig.subplots_adjust(left=0.1, right=0.98, top=1 - 0.5 / height, bottom=0.7 / height)
    _save(fig, path)


def draw_all(data: Path, output: Path) -> list[str]:
    """Draws every chart from the effort files in ``data`` into ``output``. Returns the file names."""
    milestones = shaping.read_table(data, "effort-by-milestone.csv", ("label", "stage", "domain", "hours", "total_tokens"))
    models = shaping.read_table(data, "effort-by-model.csv", ("label", "model", "total_tokens"))
    activity = shaping.read_table(data, "effort-activity.csv", ("label", "start_utc", "end_utc", "kind"))
    output.mkdir(parents=True, exist_ok=True)
    titles = {row["label"]: row["title"] for row in milestones}
    paired_bars(shaping.group_shares(milestones, "stage", shaping.STAGE_ORDER), output / "hours-and-tokens-by-stage.png")
    paired_bars(shaping.group_shares(milestones, "domain", shaping.DOMAIN_ORDER), output / "hours-and-tokens-by-domain.png")
    milestone_bars(shaping.milestone_shares(milestones), titles, output / "hours-and-tokens-by-milestone.png")
    kinds_and_models(shaping.kind_stacks(milestones, shaping.STAGE_ORDER), shaping.model_stacks(milestones, models, shaping.STAGE_ORDER), output / "tokens-by-kind-and-model.png")
    timeline(shaping.timeline_segments(activity), [row["label"] for row in milestones if row["label"] != shaping.UNATTRIBUTED], output / "milestone-timeline.png")
    return ["hours-and-tokens-by-stage.png", "hours-and-tokens-by-domain.png", "hours-and-tokens-by-milestone.png", "tokens-by-kind-and-model.png", "milestone-timeline.png"]
