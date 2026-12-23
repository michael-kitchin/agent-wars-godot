"""Check a download on a machine that has nothing of the game installed.

Run it as ``python -m tools.clean_machine linux --download <archive or export folder>`` or with ``windows``. The Linux
check runs in a Docker container made from a plain Ubuntu image, and the Windows check runs on this machine with a
scratch profile and no .NET on the path. See ``tools.clean_machine.common`` for the shared pieces.
"""
