# Naming Conventions

The contract for how projects, files, namespaces and symbols are named in the C# code of this repository. It adapts the reference's TypeScript contract, and keeps its role-suffix allowlist and its frozen names. When an identifier disagrees with this document, fix the identifier.

The check is `AgentWars.Guardrails.Tests`, which reads every `.cs` file of the `AgentWars.*` folders with Roslyn and fails on a violation. Run it with `dotnet test AgentWars.Guardrails.Tests`. It never skips a file for a real violation. The one exemption is `AgentWars.Host/Program.cs`, which has top-level statements, so it has no namespace and no type named after the file.

## Scope

In scope: the names of projects, folders, files, namespaces, types, members, parameters and locals in C#. Out of scope: Python (PEP 8, `snake_case`), generated code in `bin`, `obj` and `.godot`, and string values.

## Casing

| Kind | Convention | Example |
|---|---|---|
| Projects, folders and namespaces | PascalCase. The namespace is the folder path of the file, with dots | `AgentWars.Core.Combat` |
| Files | PascalCase, with a type of the same name in the file | `CombatResolution.cs` |
| Types, methods, local functions, properties, events, enum members, constants, static readonly fields, non-private fields | PascalCase | `SubmitOrders`, `MaxSeats` |
| Interfaces | `I` and a capital letter | `ITransport` |
| Parameters and local variables | camelCase | `seatId` |
| Positional parameters of a record | PascalCase, because they become properties | `LatLng(double Latitude, double Longitude)` |
| Private fields | `_camelCase` | `_turnNumber` |
| Methods that return a task | `Async` suffix, except tests and `Main` | `SaveAsync` |
| Godot scenes and the script on a scene's root | PascalCase, the same name | `MapView.tscn`, `MapView.cs` |
| Python files and functions | `snake_case` | `terrain_pack.py` |

A member marked `override`, and an explicit interface implementation, keeps the name of what it replaces, such as Godot's `_Ready` and `ToString`.

## Role Suffixes

Each suffix has one meaning. Do not add new ones.

| Suffix | Meaning |
|---|---|
| `Handler` | Orchestration that binds an action to engine calls |
| `Helpers` | Reusable helpers that do not own a domain concept |
| `Guards` | Validation, narrowing or gating that rejects invalid input |
| `Adapter` | Translation at a process or layer boundary |
| `Pipeline` | A sequenced multi-step flow with a defined start and end |
| `Core` | The coordinating type of a multi-file feature whose siblings are named after sub-responsibilities. Not a miscellaneous dump |

The suffixes `Utils`, `Impl`, `Manager`, `Service`, `Processor` and `Controller` are banned. Name a type after what it does or holds, such as `HostSession` or `CommanderPool`. When you drop `Impl` from a method and a public wrapper has the name already, give the inner method a distinct verb, such as `Read` or `Resolve`.

## Other Rules

- **Reference words.** Use the reference build's word for a game concept, so the two codebases can be searched side by side. Change the casing, not the word.
- **No numbers from plans.** An identifier never holds a plan, milestone or tool-group number, such as `Tool2Names` or `Phase3`. Name it after its job.
- **No map layer numbers.** Say strategic or tactical, never `Res1` or `Res4`. The frozen SQL prefixes `res_s_` and `res_t_` keep their form.
- **Approved abbreviations.** `h3`, `db`, `ai`, `llm`, `ui`. Do not invent others such as `cfg`.
- **Short names.** Prefer the shorter name when both mean the same. Do not strip the word that tells tactical from strategic. A name is wrong when a new developer who searches for the concept cannot find it.
- **Placeholders.** Do not use `foo`, `temp`, `data2` or a name that repeats its own meaning.

## What the Check Covers

The check covers the casing table for C#, the `Async` suffix, the namespace, the file name, the banned suffixes, any number after `Tool`, `Milestone`, `Phase` or `Step`, and the map layer numbers `Res1` and `Res4`.

The numbers count only where the word starts the name or begins with a capital, so `scores1` passes.

The check does not cover role suffixes outside the allowlist, reference words, abbreviations, short names, placeholders, frozen strings, type parameters, or the names of scenes and Python code. A reviewer checks those.

## Frozen Names

An identifier may be renamed. A string value may not. When a C# property maps to a frozen name, give the property a C# name and set the frozen name explicitly, for example with `[JsonPropertyName("max_tokens")]`.

| Kind | Examples |
|---|---|
| LLM tool names | `plan_route`, `check_distance`, `assess_unit`, `memory_read`, `set_build_queue` |
| Standing-order and envelope action strings | `defend`, `march`, `pursue`, `patrol`, `hold_fire`, `assign_order`, `cancel_order` |
| Prompt section headings | Strings that the prompt tests assert |
| SQL tables and columns | `turn_number`, and the `res_s_` and `res_t_` prefixes |
| Stored keys and values of the match file | `game_config` keys such as `victory_rule`, and the enum texts in `StoredText` |
| OpenRouter fields and headers | `max_tokens`, `tool_calls`, `response_format`, `HTTP-Referer` |
| Persisted JSON keys and generated pack names | Saved games, `data/generated/` JSON, `terrain_res1_naming.json` |
| Godot names | Signal names, exported property names that a scene stores, and members that Godot calls by name |

## Reviewer Checklist

- [ ] The casing matches the table for the kind of name.
- [ ] A role suffix is on the allowlist and fits its meaning.
- [ ] No banned suffix, and no number from a plan.
- [ ] A frozen string value is not being changed.
- [ ] The name is short without losing a distinguishing word.
- [ ] The file holds a type of its own name, and the namespace matches the folder.
