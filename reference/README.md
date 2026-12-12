# Reference Data

Data exported from the reference build, the Electron game Agent Wars at tag `v3.10.3` of [michael-kitchin/agent-wars](https://github.com/michael-kitchin/agent-wars/tree/v3.10.3). The port is checked against it.

## `h3/`

The answers of the 18 h3-js functions that the reference's production code imports, one file per function: `<functionName>.jsonl.gz`. Each file is gzip-compressed JSON lines, one case per line.

- **Line format.** `{"args": [...], "result": ...}`. `args` are the arguments in call order, and `result` is what h3-js returned. A cell is a lowercase hexadecimal string. A coordinate is a `[lat, lng]` pair in degrees. A boundary is an array of such pairs.
- **Errors.** A call that throws is a case too: `{"args": [...], "errorCode": n}`, where `n` is the h3-js error code (1 is a failure with no more specific cause). A distant pair of cells in `gridPathCells`, `gridDistance`, and `cellToLocalIj` often fails, and the reference's fallback code depends on that, so the port must fail on the same inputs.
- **Comparing.** Compare coordinates with a small tolerance, because pocketken.H3 and h3-js can differ in the last digits. Compare cells, strings, booleans, and arrays exactly, including the order of an array.
- **Precision.** Numbers are written at full double precision.
- **Maps covered.** The global map at resolutions 1 and 4, Western Europe at its strategic and battle resolutions, and Eastern Asia at its strategic and battle resolutions, plus every pentagon at resolutions 1 to 6 and points near the poles and the 180 degree meridian. `latLngToCell` has more than 400 points.
- **`manifest.json`.** The h3-js version, the reference app version, and for each file its case count and the SHA-256 of its uncompressed text. A line-ending or sorting change shows up there.

To write the files again, run this in a copy of the reference repository at the tag, after `npm install` and `npm run generated:extract`:

```bash
npm run golden:h3 -- <path to this folder>/h3
```

The output has no timestamps and no random values, so two runs of the same version give the same manifest.

## `scenarios/`

The reference's loaded maps and new matches, exported by running its own engine under Node: `maps.jsonl.gz` has 24 cases (the global map and 23 regions) and `starts.jsonl.gz` has 35. Each file is gzip-compressed JSON lines, one case per line, with `{"args": [...], "result": ...}`. The files hold no model text and no personal data.

- **`maps`:** `args` is `[mapId]`. `result` has `profile` (names, resolutions, control share, rules, scaleranks), `homes` (`id`, `displayName`, sorted `hexes`), `hexes` (`[cell, terrainKind, role or null, urban cells, airports, seaports]`, sorted) and `features` (`count` and `sha256`). The hash covers one line for each tactical cell that is urban or has an airport or seaport, sorted by cell: `cell,terrainKind,isUrban,isAirport,isSeaport` and `\n`, with flags as 0 or 1. On the global map a home's ID is its name.
- **`starts`:** `args` is `[mapId, homeIds, kinds, seed]`. The seed of every start is 12345. `result` has `seats` (in seat order, with the drawn doctrine), `units` (in creation order, with the reference's column names) and `control` (`[cell, seatId]`, sorted). `human`, `opponent`, `opponent2` and `opponent3` are the reference's seat names. Match them to seats by their place in `seats`.
- **`manifest.json`.** The reference app version, and for each file its case count and the SHA-256 of its uncompressed text. Compare the hashes and not the `.gz` bytes, because another Node version can compress differently.

To write the files again, run `reference/scenarios/export-scenarios.cjs` in a compiled copy of the reference at the tag, with `node export-scenarios.cjs <output folder>`. The copy is made outside the reference clone and the clone is only read:

1. Extract `src`, `package.json` and the `tsconfig` files with `git archive v3.10.3`, copy `node_modules` without `electron`, and unzip the packs in `data/generated` beside them.
2. Replace the SQLite module with the release file `better-sqlite3-v12.8.0-node-v137-win32-x64.tar.gz` from the `v12.8.0` release of WiseLibs/better-sqlite3, after checking its SHA-256, `cf91c2200c721b717a0562ecb399f60575566c5507e72426c96fb85ad2dd3d57`. Unpack it with `tar --force-local`, because a Windows drive letter otherwise reads as a host name.
3. Compile with `tsc -p tsconfig.main.json`. It reports errors for the missing `electron` package and still writes the files.
4. Run the exporter in the compiled copy. It needs Node 24 on Windows x64, and takes about three minutes.

The output has no timestamps. Two runs give the same manifest.

## `recordings/`

Full-detail match recordings go here. There are none yet. The matches are played by following the reference's [doc/reference-matches.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/reference-matches.md), and each one is checked with `npm run recording:coverage` before it is copied in. The format is in [doc/match-recording.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/match-recording.md).

A full-detail recording holds every prompt and reply of its commanders. Read it before you commit it.
