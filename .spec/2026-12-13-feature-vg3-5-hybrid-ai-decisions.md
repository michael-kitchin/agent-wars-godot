# Decisions: Milestone G3.5, The Hybrid AI, in doc/devleopment-plan-godot-v2.md

| Stage | Source | Decision | Reason |
|-------|--------|----------|--------|
| Write the plan | User | The uncommitted points under "To Settle in G3.5" in the development plan are part of this branch and get committed here. | User choice |
| Write the plan | User | The two-character hex codes come from exact copies of `HexCodes.cs` and `HexCodesTests.cs` on the playable-map branch, which owns them, and this branch does not change them. | User choice |
| Write the plan | User | The whole milestone is built on this one branch and reviewed as one pull request, in about five groups of work that each build and pass alone. | User choice |
| Write the plan | User | The `propaganda` reply field, its storage, and the `Broadcasts` and `Side Records` briefing sections are ported now, while messages, the talk round, stances and agreements stay with the commander messages milestone. | User choice |
| Write the plan | User | The console host gets options for each AI seat's model, reasoning effort, provider order and doctrine, the key comes only from an environment variable, and a match with no model named keeps the scripted commanders. | User choice |
| Write the plan | User | Both consultation modes are ported, with event-driven as the default and an option for every-turn. | User choice |
| Write the plan | User | Agents may read the prompts and replies of the two recorded matches from copies on this machine for a comparison that is never committed, and only operation facts (units, ships, hexes, turns) join the committed extracts. | User choice |
| Write the plan | User | No real model call is made while building, and trying the feature may play one short regional match only if the user has set up the limited key and named an inexpensive model by then. | User choice |
| Write the plan | User | The reference's `hybrid-ai.md`, `ai-tools.md` and strategic prompt documents are ported and rewritten for the C# code, the tactical battle and message documents wait for their milestones, and the two maps of the TypeScript source are dropped. | User choice |
| Write the plan | User | An AI commander may not dismiss a mercenary ship that carries units, as in the reference, and this is listed as a known difference between human and AI seats to revisit after the port. | User choice |
| Write the plan | User | When an AI gives one unit two orders of the same kind, the last one counts, boardings included. | User choice |
| Write the plan | User | The prompts keep the reference's wording about battles while battles are off. | User choice |
| Write the plan | User | Showing AI consultations in the client stays with the playable-map branch. | User choice |
| Write the plan | User | The chat panel with a plain end-of-match screen becomes milestone G4.6, and the short visual pass before the preview becomes milestone G7.4. | The user wants every piece of planned work to have a milestone ID. |
