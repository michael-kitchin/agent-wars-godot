# Third-Party Notices

This file lists the third-party software that ships with Agent Wars (Godot port). It starts with the first shipped package and grows as dependencies are added. The test packages and development tools do not ship, and [doc/licensing-and-data-v1.md](doc/licensing-and-data-v1.md) lists them.

## GodotSharp

The Godot client references the `GodotSharp` 4.7.2 package, the C# bindings to the Godot engine. It is licensed under the MIT license, with the text and copyright lines of `LICENSE.txt` at Godot's `4.7.2-stable` tag.

```text
Copyright (c) 2014-present Godot Engine contributors (see AUTHORS.md).
Copyright (c) 2007-2014 Juan Linietsky, Ariel Manzur.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## Still Required in a Release

A release must also carry the engine's own `COPYRIGHT.txt` for the exact version used, which lists the components bundled in the engine under their own terms, and the .NET runtime's third-party notices. [doc/licensing-and-data-v1.md](doc/licensing-and-data-v1.md) says what a release must carry.
