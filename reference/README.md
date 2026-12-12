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

## `recordings/`

Full-detail match recordings go here. There are none yet. The matches are played by following the reference's [doc/reference-matches.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/reference-matches.md), and each one is checked with `npm run recording:coverage` before it is copied in. The format is in [doc/match-recording.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/match-recording.md).

A full-detail recording holds every prompt and reply of its commanders. Read it before you commit it.

Both links work only after version 3.10.3 is published and tagged.
