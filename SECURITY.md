# Security

Agent Wars is a personal research and development project with one maintainer. There's no bug bounty and no response-time commitment, but security reports are welcome and will be read.

## Reporting a Vulnerability

Report privately through GitHub: on the repository's **Security** tab, choose **Report a vulnerability**. Include the version, your operating system, and the steps that show the problem. Please don't post details anywhere public before a fix is released.

Only the latest release is supported. Fixes ship in a new release rather than as patches to older ones.

## What the Game Does With Your OpenRouter Key

- On Windows, the game saves one key, the first AI side's, when a match starts from the new-game screen or when you change that side's settings during a match. It's encrypted for your Windows account and kept in `commander-key.bin` in the game's user folder (`%APPDATA%\Godot\app_userdata\Agent Wars`). To delete it, clear that side's key and start a match, or close the game and delete the file. Keys typed for other sides aren't saved.
- On Linux and macOS, keys stay in memory only and are gone when you close the game.
- The host program reads keys only from the environment variables `AGENT_WARS_OPENROUTER_KEY` and `AGENT_WARS_STAND_IN_KEY`.
- A key is sent only to OpenRouter (`openrouter.ai`), in the `Authorization` header of chat and model-list requests. The one exception is the `models=` launch option, made for tests, which sends those requests to a server on your own computer instead.
- Those same requests also send `HTTP-Referer: https://github.com/michael-kitchin/agent-wars` (the Electron game's address), `X-OpenRouter-Title: Agent Wars`, and `X-OpenRouter-Categories: game`. They don't send `X-OpenRouter-App-Visibility`, so OpenRouter treats the app as public.
- A key is never written to a log or a match file, and never sent to the other players of a network game.

## Network Play

- A hosted game accepts connections from its own computer only, until you open it to players or tell the host program to listen on the network.
- Every connection is encrypted with TLS, and no option turns that off. The host makes a new certificate for each run, and no outside authority vouches for it.
- With a password set, the host and the player each prove that they know it, and the proof is tied to the certificate, so a computer between them can't pose as the host. It could still collect one proof and test guesses against it, so use a long password that you use nowhere else.
- Without a password, anyone who can reach the host can join, and a new player can't check that they reached the right host.
- The password is never sent. The host program and the launch options read it only from the environment variable `AGENT_WARS_MATCH_PASSWORD`, and a dedicated host refuses a settings file that holds a password or a key.
- The host checks every request, and sends each player only what their side may see.

## Files You Might Share

- A match file holds what every side did and said. With full detail turned on, it also holds every prompt sent to a model and every reply.
- Logs hold no keys, and the game doesn't write messages, prompts, or replies to them. When a model call fails, the log keeps the error text that OpenRouter or the provider sent back, so read it before you share it.

## Downloads

The builds are unsigned side-load builds. Compare a download against `SHA256SUMS.txt` on the release page before you run it.
