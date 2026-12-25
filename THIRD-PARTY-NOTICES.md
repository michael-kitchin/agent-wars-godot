# Third-Party Notices

This file lists the third-party software that ships with Agent Wars (Godot port), and the datasets behind the map packs in `data/generated/`. Source code written for this project is under the MIT license in `LICENSE`.

The software part starts with the first shipped package and grows as dependencies are added. The test packages and development tools do not ship, and [doc/licensing-and-data-v1.md](doc/licensing-and-data-v1.md) lists them.

EarthEnv consensus land cover is CC BY-NC 4.0. That term prevents commercial use of anything that carries the packs.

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

## pocketken.H3

`AgentWars.Core` references the `pocketken.H3` 4.5.0.1 package, a C# port of Uber's H3 library: <https://github.com/pocketken/H3.net>. It is licensed under the Apache License 2.0, with the text of its `LICENSE` file below. `AgentWars.Core/Geometry` also adapts the disk order and the straight line algorithms of Uber's H3 C library, with changes. That library is Apache-2.0 too, and its copyright line is the one in the license text.

```text
                                 Apache License
                           Version 2.0, January 2004
                        http://www.apache.org/licenses/

   TERMS AND CONDITIONS FOR USE, REPRODUCTION, AND DISTRIBUTION

   1. Definitions.

      "License" shall mean the terms and conditions for use, reproduction,
      and distribution as defined by Sections 1 through 9 of this document.

      "Licensor" shall mean the copyright owner or entity authorized by
      the copyright owner that is granting the License.

      "Legal Entity" shall mean the union of the acting entity and all
      other entities that control, are controlled by, or are under common
      control with that entity. For the purposes of this definition,
      "control" means (i) the power, direct or indirect, to cause the
      direction or management of such entity, whether by contract or
      otherwise, or (ii) ownership of fifty percent (50%) or more of the
      outstanding shares, or (iii) beneficial ownership of such entity.

      "You" (or "Your") shall mean an individual or Legal Entity
      exercising permissions granted by this License.

      "Source" form shall mean the preferred form for making modifications,
      including but not limited to software source code, documentation
      source, and configuration files.

      "Object" form shall mean any form resulting from mechanical
      transformation or translation of a Source form, including but
      not limited to compiled object code, generated documentation,
      and conversions to other media types.

      "Work" shall mean the work of authorship, whether in Source or
      Object form, made available under the License, as indicated by a
      copyright notice that is included in or attached to the work
      (an example is provided in the Appendix below).

      "Derivative Works" shall mean any work, whether in Source or Object
      form, that is based on (or derived from) the Work and for which the
      editorial revisions, annotations, elaborations, or other modifications
      represent, as a whole, an original work of authorship. For the purposes
      of this License, Derivative Works shall not include works that remain
      separable from, or merely link (or bind by name) to the interfaces of,
      the Work and Derivative Works thereof.

      "Contribution" shall mean any work of authorship, including
      the original version of the Work and any modifications or additions
      to that Work or Derivative Works thereof, that is intentionally
      submitted to Licensor for inclusion in the Work by the copyright owner
      or by an individual or Legal Entity authorized to submit on behalf of
      the copyright owner. For the purposes of this definition, "submitted"
      means any form of electronic, verbal, or written communication sent
      to the Licensor or its representatives, including but not limited to
      communication on electronic mailing lists, source code control systems,
      and issue tracking systems that are managed by, or on behalf of, the
      Licensor for the purpose of discussing and improving the Work, but
      excluding communication that is conspicuously marked or otherwise
      designated in writing by the copyright owner as "Not a Contribution."

      "Contributor" shall mean Licensor and any individual or Legal Entity
      on behalf of whom a Contribution has been received by Licensor and
      subsequently incorporated within the Work.

   2. Grant of Copyright License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      copyright license to reproduce, prepare Derivative Works of,
      publicly display, publicly perform, sublicense, and distribute the
      Work and such Derivative Works in Source or Object form.

   3. Grant of Patent License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      (except as stated in this section) patent license to make, have made,
      use, offer to sell, sell, import, and otherwise transfer the Work,
      where such license applies only to those patent claims licensable
      by such Contributor that are necessarily infringed by their
      Contribution(s) alone or by combination of their Contribution(s)
      with the Work to which such Contribution(s) was submitted. If You
      institute patent litigation against any entity (including a
      cross-claim or counterclaim in a lawsuit) alleging that the Work
      or a Contribution incorporated within the Work constitutes direct
      or contributory patent infringement, then any patent licenses
      granted to You under this License for that Work shall terminate
      as of the date such litigation is filed.

   4. Redistribution. You may reproduce and distribute copies of the
      Work or Derivative Works thereof in any medium, with or without
      modifications, and in Source or Object form, provided that You
      meet the following conditions:

      (a) You must give any other recipients of the Work or
          Derivative Works a copy of this License; and

      (b) You must cause any modified files to carry prominent notices
          stating that You changed the files; and

      (c) You must retain, in the Source form of any Derivative Works
          that You distribute, all copyright, patent, trademark, and
          attribution notices from the Source form of the Work,
          excluding those notices that do not pertain to any part of
          the Derivative Works; and

      (d) If the Work includes a "NOTICE" text file as part of its
          distribution, then any Derivative Works that You distribute must
          include a readable copy of the attribution notices contained
          within such NOTICE file, excluding those notices that do not
          pertain to any part of the Derivative Works, in at least one
          of the following places: within a NOTICE text file distributed
          as part of the Derivative Works; within the Source form or
          documentation, if provided along with the Derivative Works; or,
          within a display generated by the Derivative Works, if and
          wherever such third-party notices normally appear. The contents
          of the NOTICE file are for informational purposes only and
          do not modify the License. You may add Your own attribution
          notices within Derivative Works that You distribute, alongside
          or as an addendum to the NOTICE text from the Work, provided
          that such additional attribution notices cannot be construed
          as modifying the License.

      You may add Your own copyright statement to Your modifications and
      may provide additional or different license terms and conditions
      for use, reproduction, or distribution of Your modifications, or
      for any such Derivative Works as a whole, provided Your use,
      reproduction, and distribution of the Work otherwise complies with
      the conditions stated in this License.

   5. Submission of Contributions. Unless You explicitly state otherwise,
      any Contribution intentionally submitted for inclusion in the Work
      by You to the Licensor shall be under the terms and conditions of
      this License, without any additional terms or conditions.
      Notwithstanding the above, nothing herein shall supersede or modify
      the terms of any separate license agreement you may have executed
      with Licensor regarding such Contributions.

   6. Trademarks. This License does not grant permission to use the trade
      names, trademarks, service marks, or product names of the Licensor,
      except as required for reasonable and customary use in describing the
      origin of the Work and reproducing the content of the NOTICE file.

   7. Disclaimer of Warranty. Unless required by applicable law or
      agreed to in writing, Licensor provides the Work (and each
      Contributor provides its Contributions) on an "AS IS" BASIS,
      WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or
      implied, including, without limitation, any warranties or conditions
      of TITLE, NON-INFRINGEMENT, MERCHANTABILITY, or FITNESS FOR A
      PARTICULAR PURPOSE. You are solely responsible for determining the
      appropriateness of using or redistributing the Work and assume any
      risks associated with Your exercise of permissions under this License.

   8. Limitation of Liability. In no event and under no legal theory,
      whether in tort (including negligence), contract, or otherwise,
      unless required by applicable law (such as deliberate and grossly
      negligent acts) or agreed to in writing, shall any Contributor be
      liable to You for damages, including any direct, indirect, special,
      incidental, or consequential damages of any character arising as a
      result of this License or out of the use or inability to use the
      Work (including but not limited to damages for loss of goodwill,
      work stoppage, computer failure or malfunction, or any and all
      other commercial damages or losses), even if such Contributor
      has been advised of the possibility of such damages.

   9. Accepting Warranty or Additional Liability. While redistributing
      the Work or Derivative Works thereof, You may choose to offer,
      and charge a fee for, acceptance of support, warranty, indemnity,
      or other liability obligations and/or rights consistent with this
      License. However, in accepting such obligations, You may act only
      on Your own behalf and on Your sole responsibility, not on behalf
      of any other Contributor, and only if You agree to indemnify,
      defend, and hold each Contributor harmless for any liability
      incurred by, or claims asserted against, such Contributor by reason
      of your accepting any such warranty or additional liability.

   END OF TERMS AND CONDITIONS

   APPENDIX: How to apply the Apache License to your work.

      To apply the Apache License to your work, attach the following
      boilerplate notice, with the fields enclosed by brackets "[]"
      replaced with your own identifying information. (Don't include
      the brackets!)  The text should be enclosed in the appropriate
      comment syntax for the file format. We also recommend that a
      file or class name and description of purpose be included on the
      same "printed page" as the copyright notice for easier
      identification within third-party archives.

   Copyright 2017 Uber Technologies, Inc.

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
```

## Microsoft.Data.Sqlite

`AgentWars.Core` references the `Microsoft.Data.Sqlite` 10.0.16 package, the ADO.NET provider that writes the match files. The package's `nuspec` names the MIT license and gives the copyright line "© Microsoft Corporation. All rights reserved.". The package carries no license file, so the text below is the standard MIT license with that line.

```text
Copyright © Microsoft Corporation. All rights reserved.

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

## System.Security.Cryptography.ProtectedData

`AgentWars.Host` references the `System.Security.Cryptography.ProtectedData` 10.0.16 package, the Windows data protection calls that keep a model key encrypted for the Windows user. The package's `nuspec` names the MIT license and gives the copyright line "© Microsoft Corporation. All rights reserved.". Copyright and license text are those of the `Microsoft.Data.Sqlite` section above.

## Microsoft.Data.Sqlite.Core

`Microsoft.Data.Sqlite` depends on `Microsoft.Data.Sqlite.Core` 10.0.16, the provider's code, which ships with the core. It has the same license and copyright line as `Microsoft.Data.Sqlite` above: MIT, with the copyright line "© Microsoft Corporation. All rights reserved.". Copyright and license text are those of the previous section.

## SQLitePCLRaw.bundle_e_sqlite3

`Microsoft.Data.Sqlite` depends on the `SQLitePCLRaw.bundle_e_sqlite3` 2.1.14 package, which bundles SQLite for each platform. Its `nuspec` names the Apache License 2.0 and gives the copyright line: Copyright 2014-2024 SourceGear, LLC. The license text is the Apache License 2.0 under the `pocketken.H3` section above.

## SQLitePCLRaw.core

`SQLitePCLRaw.core` 2.1.14 is the raw binding layer under the provider. Its `nuspec` names the Apache License 2.0 and gives the copyright line: Copyright 2014-2024 SourceGear, LLC. The license text is the Apache License 2.0 under the `pocketken.H3` section above.

## SQLitePCLRaw.lib.e_sqlite3

`SQLitePCLRaw.lib.e_sqlite3` 2.1.14 holds the compiled SQLite library for each platform. Its `nuspec` names the Apache License 2.0 and gives the copyright line: Copyright 2014-2024 SourceGear, LLC. The license text is the Apache License 2.0 under the `pocketken.H3` section above. SQLite itself is in the public domain: <https://www.sqlite.org/copyright.html>.

## SQLitePCLRaw.provider.e_sqlite3

`SQLitePCLRaw.provider.e_sqlite3` 2.1.14 connects the binding layer to the bundled SQLite library. Its `nuspec` names the Apache License 2.0 and gives the copyright line: Copyright 2014-2024 SourceGear, LLC. The license text is the Apache License 2.0 under the `pocketken.H3` section above.

## NetTopologySuite

`pocketken.H3` depends on `NetTopologySuite` 2.6.0, so it ships with the core. The core does not call its polygon functions. The presentation project references it directly and calls its union, polygonizer and triangulator to build the unit symbols' meshes. The package's copyright line is: Copyright © 2006 - 2025 NetTopologySuite - Team, Diego Guidi, John Diss (www.newgrove.com), Felix Obermaier (www.ivv-aachen.de), Todd Jackson, Joe Amenta. It is licensed under the BSD 3-Clause license. The text below is `License.md` at tag `v2.6.0` of <https://github.com/NetTopologySuite/NetTopologySuite>, which also states the licensing of the JTS Topology Suite that NTS derives from.

```text
# NTS - .NET Topology Suite Licensing
May 1st, 2018

## Preamble
NTS is derivative work of __[JTS Topology Suite](https://github.com/locationtech/jts)__. You can read about the licensing for this project [below](#jts-topology-suite-licensing).


## Project License
>Copyright (C) 2005-2018 NetTopologySuite team
>
>Redistribution and use in source and binary forms, with or without modification, are permitted provided that the following conditions are met:
>
>1. Redistributions of source code must retain the above copyright notice, this list of conditions and the following disclaimer.
>
>2. Redistributions in binary form must reproduce the above copyright notice, this list of conditions and the following disclaimer in the documentation and/or other materials provided with the distribution.
>
>3. Neither the name of the copyright holder nor the names of its contributors may be used to endorse or promote products derived from this software without specific prior written permission.
>
>THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.

For more information please visit: https://github.com/NetTopologySuite/NetTopologySuite


## JTS Topology Suite licensing
As of version 1.15 __JTS Topology Suite__ is released using the following licenses:

>The Eclipse Foundation makes available all content in this project ("Content"). Unless otherwise indicated below, the Content is provided to you under the terms and conditions of either the [Eclipse Public License 1.0](https://www.eclipse.org/legal/epl-v10.html) ("EPL") or the [Eclipse Distribution License 1.0](http://www.eclipse.org/org/documents/edl-v10.php) (a BSD Style License).  For purposes of the EPL, "Program" will mean the Content.
>
>If you did not receive this Content directly from the Eclipse Foundation, the Content is being redistributed by another party ("Redistributor") and different terms and conditions may apply to your use of any object code in the Content. Check the Redistributor's license that was provided with the Content. If no such license exists, contact the Redistributor. Unless otherwise indicated below, the terms and conditions of the EPL still apply to any source code in the Content and such source code may be obtained at http://www.eclipse.org.

For more detailed information please visit https://github.com/locationtech/jts/blob/master/LICENSES.md.

## Third party content

### RTools.Util
`StreamTokenizer` and related classes are taken from __[RTools.Util - C# Library](https://www.codeproject.com/Articles/3143/RTools-Util-C-Library)__. The code was released to the public domain.

>Copyright (C) 2003 Ryan Seghers
This software is provided AS IS. No warranty is granted, 
neither expressed nor implied. USE THIS SOFTWARE AT YOUR OWN RISK.
NO REPRESENTATION OF MERCHANTABILITY or FITNESS FOR ANY 
PURPOSE is given.
License to use this software is limited by the following terms:
>1) This code may be used in any program, including programs developed
   for commercial purposes, provided that this notice is included verbatim.
Also, in return for using this code, please attempt to make your fixes and
updates available in some way, such as by sending your updates to the
author.

### High Speed Priority Queue for C#
`PriorityQueueNode` and `AlternativePriorityQueue` are derived from 
BlueRaja's __[High Speed Priority Queue for C#](https://github.com/BlueRaja/High-Speed-Priority-Queue-for-C-Sharp)__, released under MIT License (MIT)

>Copyright (c) 2013 Daniel "BlueRaja" Pflughoeft
>
>Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:
>
>The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.
>
>THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
THE SOFTWARE.
```

## GMTED2010

The match hillshade and the elevation packs of the 3D map are drawn from GMTED2010 elevation. That elevation is U.S. Geological Survey public-domain data. Land between 56 degrees S and 70 degrees S has no source heights and is filled from its neighbors in the elevation packs. Elevation: GMTED2010 courtesy of the U.S. Geological Survey.

https://www.usgs.gov/coastal-changes-and-impacts/gmted2010

## Natural Earth

Map names, coasts, lakes, urban areas, airports, and ports are derived from Natural Earth. So is the water mask of the elevation packs. The packs also hold coastlines, lake shores, national borders, state borders, and place names derived from the 1:10m ocean, lakes, geography marine polygons, admin 0 countries, admin 0 land boundaries, admin 1 states and provinces, admin 1 boundary lines, and geography regions. The road and rail packs hold roads and railways derived from the 1:10m roads and railroads, and the naming packs hold city names derived from the 1:10m populated places. All versions of Natural Earth raster and vector map data are in the public domain. No permission is needed to use Natural Earth. Crediting the authors is unnecessary.

The maintainers offer this citation for people who want one: Made with Natural Earth.

https://www.naturalearthdata.com/about/terms-of-use/

## EarthEnv Consensus Land Cover

EarthEnv Global 1-km Consensus Land Cover Version 1 by Tuanmu & Jetz is licensed under a Creative Commons Attribution-NonCommercial 4.0 International License.

https://www.earthenv.org/landcover

https://creativecommons.org/licenses/by-nc/4.0/

Agent Wars samples those rasters onto H3 cells and classifies the samples into terrain categories. That sampling and classification is a modification of the licensed data.

Cite: Tuanmu, M.-N. and W. Jetz. 2014. A global 1-km consensus land-cover product for biodiversity and ecosystem modelling. Global Ecology and Biogeography 23(9): 1031-1045. https://doi.org/10.1111/geb.12182

## EarthEnv Topography

The EarthEnv topography page (https://www.earthenv.org/topography) states no separate license. It says the layers are derived from global 250 m GMTED2010 and near-global 90 m SRTM4.1dev. The filenames used here are the `tri_*`, `slope_*`, and `elevation_*` GMTED grids named in `tools/terrain_pipeline/config.py`.

Amatulli, G., Domisch, S., Tuanmu, M.-N., Parmentier, B., Ranipeta, A., Malczyk, J., and Jetz, W. (2018) A suite of global, cross-scale topographic variables for environmental and biodiversity modeling. Scientific Data 5: 180040. https://doi.org/10.1038/sdata.2018.40

## CHELSA

Monthly weather in the generated packs is classified from CHELSA version 2.1 monthly mean temperature (`tas`) and precipitation (`pr`) for 1981-2010. Each hex uses the mean of a 10-arc-minute box around its centroid. The rasters are not shipped. The classification into mild, rain, snow, and heat is a modification of that data. The generated weather packs, `data/generated/terrain_res1_weather.json.zip` and each region's `terrain_res_s_weather.json.zip`, are tracked in this repository and hold the weather for the game.

CHELSA V2.1 is published under Creative Commons Zero 1.0 (CC0 1.0). https://creativecommons.org/publicdomain/zero/1.0/

https://www.chelsa-climate.org/datasets/chelsa_climatologies

https://doi.org/10.16904/envidat.228

Cite: Karger, D.N., Conrad, O., Böhner, J., Kawohl, T., Kreft, H., Soria-Auza, R.W., Zimmermann, N.E., Linder, H.P., Kessler, M. (2017). Climatologies at high resolution for the earth's land surface areas. Scientific Data 4: 170122. https://doi.org/10.1038/sdata.2017.122

Cite: Karger, D.N., Conrad, O., Böhner, J., Kawohl, T., Kreft, H., Soria-Auza, R.W., Zimmermann, N.E., Linder, H.P., Kessler, M. (2021). Climatologies at high resolution for the earth's land surface areas. EnviDat. https://doi.org/10.16904/envidat.228

## country-flags

The unit origin flags that the client draws are smaller pictures of country flags taken from hampusborgos/country-flags (https://github.com/hampusborgos/country-flags), pinned at commit `c09927e63705529bbf59ca6684cd9b23225dddad` and drawn from the SVG files that the reference build vendors. The port ships the pictures in `AgentWars.Godot/Assets/Flags/flags.png`, not the SVG files. The upstream repository has no LICENSE file. Its README states that the flags were taken from Wikimedia Commons and are not under copyright protection, because flags are in the public domain. It also notes that other restrictions on how a flag is used may still apply.

## iso3166-flags

The subdivision part of the same picture is drawn from the flag SVGs of iso3166-flags (https://github.com/amckenna41/iso3166-flags), as the reference build vendors them. The port ships smaller pictures drawn from those files, not the files themselves.

License: MIT

MIT License

Copyright (c) 2021 AJ McKenna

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

## Bootstrap Icons

The airplane glyph on hexes with an airport (`AgentWars.Godot/Assets/Infra/airplane.svg`) is the shape of the airplane-fill icon of Bootstrap Icons (https://github.com/twbs/icons), as the reference build embeds it in `terrainInfrastructureIconPaths.ts`. The reference's own notices do not list it.

License: MIT

Copyright (c) 2019-2024 The Bootstrap Authors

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

## Material Symbols

The anchor glyph on hexes with a seaport (`AgentWars.Godot/Assets/Infra/anchor.svg`) is the shape of the anchor icon of Material Symbols (https://github.com/google/material-design-icons), as the reference build embeds it.

License: Apache-2.0 (https://www.apache.org/licenses/LICENSE-2.0)

Copyright Google LLC. The icon is licensed under the Apache License, Version 2.0. Unless required by applicable law or agreed to in writing, it is distributed on an "AS IS" BASIS, without warranties or conditions of any kind. The license text is at the address above.

## Noto Sans

Place names and the splash screen's logo use Noto Sans, version 5.3.0 of the `@fontsource/noto-sans` package. The files are `AgentWars.Godot/Assets/Fonts/noto-sans-latin-400-normal.woff2`, `AgentWars.Godot/Assets/Fonts/noto-sans-latin-400-italic.woff2`, `AgentWars.Godot/Assets/Fonts/noto-sans-latin-600-normal.woff2`, `AgentWars.Godot/Assets/Fonts/noto-sans-latin-ext-400-normal.woff2`, `AgentWars.Godot/Assets/Fonts/noto-sans-latin-ext-400-italic.woff2`, `AgentWars.Godot/Assets/Fonts/noto-sans-latin-ext-600-normal.woff2`, copied unchanged from the reference build. Noto Serif, which the reference also ships, is not included. The license text is also in `AgentWars.Godot/Assets/Fonts/OFL.txt`.

Copyright 2022 The Noto Project Authors (https://github.com/notofonts/latin-greek-cyrillic) NotoSans-Italic[wdth,wght].ttf: Copyright 2022 The Noto Project Authors (https://github.com/notofonts/latin-greek-cyrillic)

This Font Software is licensed under the SIL Open Font License, Version 1.1.
This license is copied below, and is also available with a FAQ at:
http://scripts.sil.org/OFL

-----------------------------------------------------------
SIL OPEN FONT LICENSE Version 1.1 - 26 February 2007
-----------------------------------------------------------

PREAMBLE
The goals of the Open Font License (OFL) are to stimulate worldwide
development of collaborative font projects, to support the font creation
efforts of academic and linguistic communities, and to provide a free and
open framework in which fonts may be shared and improved in partnership
with others.

The OFL allows the licensed fonts to be used, studied, modified and
redistributed freely as long as they are not sold by themselves. The
fonts, including any derivative works, can be bundled, embedded,
redistributed and/or sold with any software provided that any reserved
names are not used by derivative works. The fonts and derivatives,
however, cannot be released under any other type of license. The
requirement for fonts to remain under this license does not apply
to any document created using the fonts or their derivatives.

DEFINITIONS
"Font Software" refers to the set of files released by the Copyright
Holder(s) under this license and clearly marked as such. This may
include source files, build scripts and documentation.

"Reserved Font Name" refers to any names specified as such after the
copyright statement(s).

"Original Version" refers to the collection of Font Software components as
distributed by the Copyright Holder(s).

"Modified Version" refers to any derivative made by adding to, deleting,
or substituting -- in part or in whole -- any of the components of the
Original Version, by changing formats or by porting the Font Software to a
new environment.

"Author" refers to any designer, engineer, programmer, technical
writer or other person who contributed to the Font Software.

PERMISSION & CONDITIONS
Permission is hereby granted, free of charge, to any person obtaining
a copy of the Font Software, to use, study, copy, merge, embed, modify,
redistribute, and sell modified and unmodified copies of the Font
Software, subject to the following conditions:

1) Neither the Font Software nor any of its individual components,
in Original or Modified Versions, may be sold by itself.

2) Original or Modified Versions of the Font Software may be bundled,
redistributed and/or sold with any software, provided that each copy
contains the above copyright notice and this license. These can be
included either as stand-alone text files, human-readable headers or
in the appropriate machine-readable metadata fields within text or
binary files as long as those fields can be easily viewed by the user.

3) No Modified Version of the Font Software may use the Reserved Font
Name(s) unless explicit written permission is granted by the corresponding
Copyright Holder. This restriction only applies to the primary font name as
presented to the users.

4) The name(s) of the Copyright Holder(s) or the Author(s) of the Font
Software shall not be used to promote, endorse or advertise any
Modified Version, except to acknowledge the contribution(s) of the
Copyright Holder(s) and the Author(s) or with their explicit written
permission.

5) The Font Software, modified or unmodified, in part or in whole,
must be distributed entirely under this license, and must not be
distributed under any other license. The requirement for fonts to
remain under this license does not apply to any document created
using the Font Software.

TERMINATION
This license becomes null and void if any of the above conditions are
not met.

DISCLAIMER
THE FONT SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO ANY WARRANTIES OF
MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT
OF COPYRIGHT, PATENT, TRADEMARK, OR OTHER RIGHT. IN NO EVENT SHALL THE
COPYRIGHT HOLDER BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY,
INCLUDING ANY GENERAL, SPECIAL, INDIRECT, INCIDENTAL, OR CONSEQUENTIAL
DAMAGES, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
FROM, OUT OF THE USE OR INABILITY TO USE THE FONT SOFTWARE OR FROM
OTHER DEALINGS IN THE FONT SOFTWARE.

## Data-generation tools

psycopg is LGPL-3.0-only. The terrain pipeline installs it as `psycopg[binary]`. The LGPL applies to that tool, not to Agent Wars, because the tool is not shipped. https://www.psycopg.org/ https://www.gnu.org/licenses/lgpl-3.0.html This package is used while generating data. It is not included in the application.

rasterio is BSD-3-Clause. https://github.com/rasterio/rasterio This package is used while generating data. It is not included in the application.

Python package h3 is Apache-2.0. https://github.com/uber/h3-py This package is used while generating data. It is not included in the application.

shapely is BSD-3-Clause. https://github.com/shapely/shapely This package is used while generating data. It is not included in the application.

fiona is BSD 3-Clause. https://github.com/Toblerity/Fiona This package is used while generating data. It is not included in the application.

pyproj is MIT. https://github.com/pyproj4/pyproj This package is used while generating data. It is not included in the application.

PostgreSQL is under the PostgreSQL License. https://www.postgresql.org/about/licence/ The terrain pipeline README requires it. It is not included in the application.

PostGIS is GPL-2.0-or-later. https://postgis.net/ The terrain pipeline README requires it. It is not included in the application.

The terrain pipeline README also names a PostgreSQL extension called h3. That extension is not the Python package h3 and not h3-js. This repository does not name the extension's distribution. It is not included in the application.

## The Engine's and the Runtime's Own Notices

Every export carries the folder `licenses/`. It holds the engine's own `COPYRIGHT.txt` and `LICENSE.txt` for the exact Godot version used, which list the components bundled in the engine under their own terms, and the .NET runtime's `THIRD-PARTY-NOTICES.TXT` and `LICENSE.TXT` for the exact runtime version shipped. [doc/licensing-and-data-v1.md](doc/licensing-and-data-v1.md) says what a release must carry.
