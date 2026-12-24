"""Makes the pictures of the README and the how-to-play guide by running the Godot client.

Purpose: For each entry of ``shots.json`` it makes the inputs in a scratch folder, runs the client with scratch profile folders and the ``docshot=`` launch option, crops the saved window with the rectangle that the client wrote, and writes the PNG into ``doc/media``.
When to use: Run ``python -m tools.doc_shots --scratch <folder outside the repository>`` to make every picture again, or ``--only <file>`` for some.
Expected outcome: PNG files of the sizes the manifest names. A wrong size, a Godot error or a missing picture fails the run and names the shot.
Exceptions: ``ShotError`` names the shot and the reason, never a path under a profile.
"""
