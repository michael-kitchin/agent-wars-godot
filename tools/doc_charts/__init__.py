"""Draws the README's time and token charts from the effort CSV files.

Purpose: Turns ``doc/data/effort-*.csv`` into five PNG charts in ``doc/media``.
When to use: Run ``python -m tools.doc_charts`` after ``python -m tools.effort_stats`` has made the numbers again.
Expected outcome: Five 2000 px wide PNG files. ``shaping`` needs no matplotlib, and ``plotting`` does.
Exceptions: ``ChartError`` when a data file is missing or lacks a column.
"""
