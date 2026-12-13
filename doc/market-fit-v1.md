# Market Fit

*Version 1.0, December 2026. Adapted for the Godot port from the reference build's market research (dated March 2026). Not a shipping-status document.*

Agent Wars is free and will stay free, so "market fit" here means who the game is for, what it offers them that nothing else does, and how to tell whether the port serves them better than the Electron build. Commercial questions are covered only where a constraint limits them.

The March 2026 research is the base. Its market numbers are dated and are not repeated here. Claims below that may have changed since March are marked for re-checking.

---

## What the March 2026 Research Found

- **AI opponents are strategy gaming's largest unsolved problem.** Players across Paradox titles, Civilization and the hex wargame niche complain about scripted AI that cheats with bonuses instead of thinking.
- **No commercial strategy game used an LLM as its main opponent** as of March 2026. **Re-check:** several Steam listings now advertise LLM-driven opponents. Survey them before making any "first" claim in public.
- **Hex wargames are a small, loyal niche.** Unity of Command II, Strategic Command and Hex of Steel show that small teams and solo developers can succeed there.
- **WEGO is niche but respected,** and its planning phase suits AI reasoning.
- **Solo indie success follows community:** Discord, niche YouTubers and wargaming subreddits.
- **Free and open source can coexist with a paid convenience build** (the Dwarf Fortress model). For Agent Wars this is blocked by the EarthEnv non-commercial term ([licensing-and-data-v1.md](licensing-and-data-v1.md)).

---

## Who the Port Is For

| Audience | What they want | What the port must deliver |
|---|---|---|
| Strategy wargamers frustrated by scripted AI | Opponents that seem to think, on a believable map | The same AI as the reference, no weaker; a map at least as readable |
| Small groups of friends | One long match together, AI filling the empty seats | Networked play that is easy to host, with acceptable waits |
| Viewers of AI-versus-AI matches (YouTube, talks) | A watchable match between models they know | Observe mode, replay, charts, and a map that reads well on video |
| Developers and technical leaders | Evidence of how agentic development handles a large port | Measured results and a public repository |

The fourth audience is the reason the project exists: it is a learning and demonstration vehicle for its author. The first three are the reason the port must be a better game, not only a different codebase.

---

## What the Port Changes About Fit

### Multiplayer Widens the Audience

The Electron build serves one person at a time. Multiplayer serves a group, and AI commanders solve the usual problem of small-group strategy games: not enough players to fill a map. A match of two friends plus two AI commanders is a product no other game offers.

**The risk:** grand strategy matches are long. People must be willing to schedule one. Two or three people have said they will play one (December 12, 2026). Whether they finish it is tested in G6.

### A Better Map Is a Hypothesis, Not a Given

The research found that the web is strong at dense data UI and weak at spectacle, and Godot is the reverse. The port trades some UI ease for presentation. That trade pays off only if players and viewers find the new map clearly better. The visual pass ends with that comparison, and visual work stops if it fails.

### The Engine Choice Changes the First-Mover Story

The March research noted that no notable wargame had shipped on Electron, a narrative opening. The port gives that up. Godot is a well-trodden path for indie games. The story becomes the method: a large application ported by agents, checked against the original.

---

## Comparables

| Game | Why it matters to Agent Wars |
|---|---|
| Axis & Allies (and TripleA) | The core feel: few unit types, simple economics, geography first |
| Diplomacy | Talk, agreements and betrayal between sides; LLM research uses it heavily |
| Hearts of Iron IV | The audience's reference for grand strategy, and for frustration with its AI |
| Unity of Command II, Strategic Command | Proof that clear, focused hex wargames earn loyal audiences |
| Hex of Steel | A solo developer's hex wargame with cross-platform multiplayer |
| Dominions 6 | WEGO with deep engagement and long multiplayer matches between friends |
| Total War campaign maps | The visual reference for a tilted, stylized strategic map |

---

## Constraints on Fit

- **Free forever.** A free Steam build follows the full GitHub release. No monetization is planned. The Windows and macOS builds are signed.
- **Bring your own key.** Anyone who hosts or plays against AI commanders needs an OpenRouter account. A match with only human players needs none. The reference README puts a typical match with an inexpensive model at under a dollar; the host pays for every AI side in a networked match.
- **Non-commercial data.** The terrain's land-cover source forbids commercial use of the application as distributed.
- **Desktop only.** Godot's C# export does not target the web as of this writing.

---

## How We Will Know It Fits

| Signal | Measured at |
|---|---|
| Playtesters who knew the Electron build finish a full single-player match and find every function they used | End of G4 |
| Two or three people say, before networking is built, that they will schedule a networked match | Met December 12, 2026 |
| Three people finish a networked match with AI commanders | End of G6 |
| The same players, and viewers of a recorded match, prefer the Godot map | End of G7 |
| Three people outside the project install and play on two platforms | End of G8 |

---

## Re-Check Before Public Claims

- Whether any commercial game now ships LLM opponents, and how they work.
- Current player numbers for the comparables, if quoted.
- Whether Godot's C# export has gained web support.
- What Steam requires a game to disclose about AI-generated content, before the Steam page is written.
