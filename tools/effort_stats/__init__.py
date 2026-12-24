"""Counts the time and the tokens of the port, by milestone, from numbers only.

Purpose: Reads saved pull request data and Claude Code transcripts, and writes small CSV files of hours and token counts for each milestone.
When to use: Run ``python -m tools.effort_stats`` when the README's time and token figures need to be made again.
Expected outcome: Four CSV files hold counts and times only. No path, message text or prompt reaches the output.
Exceptions: ``EffortError`` names the problem, a branch or a pull request, never a path.
"""
