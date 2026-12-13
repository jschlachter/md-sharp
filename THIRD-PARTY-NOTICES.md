# Third-party notices

The mdsharp release binary is built from the md-sharp source code, which is released under the MIT License (see
[LICENSE](LICENSE)), and includes the third-party software listed below. Each component keeps its own copyright and
license. The full license texts follow the list.

## Components

| Component | Version | Use in mdsharp | License | Copyright |
|---|---|---|---|---|
| [.NET runtime and libraries](https://github.com/dotnet/runtime) | 11.0 | Native AOT runtime and base libraries compiled into the binary | MIT | Copyright (c) .NET Foundation and Contributors |
| [Microsoft.Extensions.ObjectPool](https://github.com/dotnet/dotnet) | 11.0.0 | Dependency of HtmlSanitizer | MIT | Copyright (c) .NET Foundation and Contributors |
| [Markdig](https://github.com/xoofx/markdig) | 1.6.0 | Markdown parsing and HTML rendering | BSD-2-Clause | Copyright (c) 2016-2026, Alexandre Mutel |
| [Mermaider](https://github.com/nullean/mermaider) | 0.19.0 | Mermaid diagrams to SVG | MIT | Copyright (c) 2025 Nullean |
| [Sugiyama](https://github.com/nullean/mermaider) | 0.19.0 | Graph layout for Mermaider; includes code ported from [dagre](https://github.com/dagrejs/dagre) | MIT | Copyright (c) 2025 Nullean; dagre: Copyright (c) 2012-2014 Chris Pettitt |
| [TextMateSharp](https://github.com/danipen/TextMateSharp) | 3.0.1 | Syntax highlighting engine | MIT | Copyright (c) 2021 Daniel Peñalba |
| [TextMateSharp.Grammars](https://github.com/danipen/TextMateSharp) | 3.0.1 | Bundled TextMate grammars and VS Code themes (see the grammar audit below) | MIT, plus each grammar's own license | Copyright (c) 2021 Daniel Peñalba |
| [GregsEx](https://github.com/sebastienros/gregsex) | 0.5.7 | Dependency of TextMateSharp; includes FastExpressionCompiler source and tables generated from Oniguruma | MIT | Copyright (c) 2026 Sébastien Ros; FastExpressionCompiler: Copyright (c) 2016-2026 Maksim Volkau |
| [Onigwrap](https://github.com/aikawayataro/Onigwrap) | 1.0.11 | Native regex wrapper for TextMateSharp | MIT | Copyright (c) 2024 Aikawa Yataro; Copyright (c) 2015 Fluent Solutions |
| [StaticLink.libonigwrap](https://www.nuget.org/packages/StaticLink.libonigwrap) | 1.0.11.3 | Statically linked Onigwrap and Oniguruma for Native AOT | MIT AND BSD-2-Clause | See Onigwrap and Oniguruma |
| [Oniguruma](https://github.com/kkos/oniguruma) | 6.9 | Regular expression library, statically linked | BSD-2-Clause | Copyright (c) 2002-2021 K.Kosako |
| [HtmlSanitizer](https://github.com/mganss/HtmlSanitizer) | 11.0.88 | Sanitizing authored raw HTML | MIT | Copyright (c) 2013-2016 Michael Ganss and HtmlSanitizer contributors |
| [AngleSharp](https://github.com/AngleSharp/AngleSharp) | 1.11.1 | HTML parsing for HtmlSanitizer | MIT | Copyright (c) 2013 - 2026 AngleSharp |
| [AngleSharp.Css](https://github.com/AngleSharp/AngleSharp.Css) | 1.6.0 | CSS parsing for HtmlSanitizer | MIT | Copyright (c) 2013 - 2026 AngleSharp |
| [Catppuccin for VS Code](https://github.com/catppuccin/vscode) | 3.18.1 | Latte and Mocha highlighting themes (`catppuccin-latte.json`, `catppuccin-mocha.json`) and the palette used in the page CSS | MIT | Copyright (c) 2021 Catppuccin |

The .NET runtime includes further third-party components; their notices are in
[dotnet/runtime THIRD-PARTY-NOTICES.TXT](https://github.com/dotnet/runtime/blob/main/THIRD-PARTY-NOTICES.TXT).

## TextMate grammar license audit

PROJECT.md requires the bundled TextMate grammars to be audited before the first release, and any grammar whose license
is incompatible with redistribution in an MIT-licensed binary to be excluded.

**Method.** TextMateSharp.Grammars 3.0.1 embeds 51 grammar folders taken from VS Code's built-in language extensions.
Each folder carries the upstream `cgmanifest.json` that VS Code uses to record a grammar's source and license. Every
manifest was read from the embedded resources of the exact package version that mdsharp links (2026-12-12). The
remaining 21 resource folders are VS Code color themes (Dark+, Light+, Monokai, Solarized and others), which come
from the MIT-licensed [microsoft/vscode](https://github.com/microsoft/vscode) repository
(Copyright (c) 2015 - present Microsoft Corporation). mdsharp does not use those themes, but they are in the binary.

**Result.** Every grammar is under a permissive license that allows redistribution in binary form inside an MIT
project, as long as these notices are included:

- MIT: most grammars.
- BSD-3-Clause: the Dart grammar.
- Apache-2.0: the Dockerfile grammar (from moby) and the Typst grammar (from tinymist). The Apache License 2.0 is
  included below, with the attribution from moby's NOTICE file.
- TextMate Bundle License: a permissive grant ("Permission to copy, use, modify, sell and distribute this software is
  granted"), text below.

**No grammar is excluded.** The full list of upstream grammar sources and their licenses:

| Folder | Upstream source | License | Decision |
|---|---|---|---|
| asciidoc | [mattneub/AsciiDoc-TextMate-2.tmbundle](https://github.com/mattneub/AsciiDoc-TextMate-2.tmbundle) | MIT | Included |
| bat | [mmims/language-batchfile](https://github.com/mmims/language-batchfile) | MIT | Included |
| clojure | [atom/language-clojure](https://github.com/atom/language-clojure) | MIT | Included |
| coffeescript | [atom/language-coffee-script](https://github.com/atom/language-coffee-script) | MIT | Included |
| cpp | [jeff-hykin/better-cpp-syntax](https://github.com/jeff-hykin/better-cpp-syntax) | MIT | Included |
| cpp | [jeff-hykin/better-c-syntax](https://github.com/jeff-hykin/better-c-syntax) | MIT | Included |
| cpp | [textmate/c.tmbundle](https://github.com/textmate/c.tmbundle) | TextMate Bundle License | Included |
| cpp | [NVIDIA/cuda-cpp-grammar](https://github.com/NVIDIA/cuda-cpp-grammar) | MIT | Included |
| csharp | [dotnet/csharp-tmLanguage](https://github.com/dotnet/csharp-tmLanguage) | MIT | Included |
| css | [microsoft/vscode-css](https://github.com/microsoft/vscode-css) | MIT | Included |
| dart | [dart-lang/dart-syntax-highlight](https://github.com/dart-lang/dart-syntax-highlight) | BSD-3-Clause | Included |
| diff | [textmate/diff.tmbundle](https://github.com/textmate/diff.tmbundle) | TextMate Bundle License | Included |
| docker | [language-docker](https://github.com/moby/moby) | Apache-2.0 | Included |
| fsharp | [ionide/ionide-fsgrammar](https://github.com/ionide/ionide-fsgrammar) | MIT | Included |
| git | [textmate/git.tmbundle](https://github.com/textmate/git.tmbundle) | MIT | Included |
| git | [textmate/diff.tmbundle](https://github.com/textmate/diff.tmbundle) | TextMate Bundle License | Included |
| go | [better-go-syntax](https://github.com/jeff-hykin/better-go-syntax/ ) | MIT | Included |
| groovy | [textmate/groovy.tmbundle](https://github.com/textmate/groovy.tmbundle) | TextMate Bundle License | Included |
| handlebars | [daaain/Handlebars](https://github.com/daaain/Handlebars) | MIT | Included |
| hlsl | [shaders-tmLanguage](https://github.com/tgjones/shaders-tmLanguage) | MIT | Included |
| html | [textmate/html.tmbundle](https://github.com/textmate/html.tmbundle) | TextMate Bundle License | Included |
| ini | [textmate/ini.tmbundle](https://github.com/textmate/ini.tmbundle) | TextMate Bundle License | Included |
| java | [atom/language-java](https://github.com/atom/language-java) | MIT | Included |
| javascript | [microsoft/TypeScript-TmLanguage](https://github.com/microsoft/TypeScript-TmLanguage) | MIT | Included |
| javascript | [textmate/javascript.tmbundle](https://github.com/textmate/javascript.tmbundle) | TextMate Bundle License | Included |
| json | [microsoft/vscode-JSON.tmLanguage](https://github.com/microsoft/vscode-JSON.tmLanguage) | MIT | Included |
| julia | [JuliaEditorSupport/atom-language-julia](https://github.com/JuliaEditorSupport/atom-language-julia) | MIT | Included |
| latex | [jlelong/vscode-latex-basics](https://github.com/jlelong/vscode-latex-basics) | MIT | Included |
| less | [language-less](https://github.com/atom/language-less) | MIT | Included |
| log | [vscode-logfile-highlighter](https://github.com/emilast/vscode-logfile-highlighter) | MIT | Included |
| lua | [sumneko/lua.tmbundle](https://github.com/sumneko/lua.tmbundle) | TextMate Bundle License | Included |
| make | [fadeevab/make.tmbundle](https://github.com/fadeevab/make.tmbundle) | TextMate Bundle License | Included |
| markdownbasics | [textmate/markdown.tmbundle](https://github.com/textmate/markdown.tmbundle) | TextMate Bundle License | Included |
| markdownbasics | [microsoft/vscode-markdown-tm-grammar](https://github.com/microsoft/vscode-markdown-tm-grammar) | MIT | Included |
| markdownmath | [James-Yu/LaTeX-Workshop](https://github.com/James-Yu/LaTeX-Workshop) | MIT | Included |
| objectivec | [jeff-hykin/cpp-textmate-grammar](https://github.com/jeff-hykin/cpp-textmate-grammar) | MIT | Included |
| pascal | [AnsonYeung/vscode-pascal-language-basics](https://github.com/AnsonYeung/vscode-pascal-language-basics) | MIT | Included |
| perl | [textmate/perl.tmbundle](https://github.com/textmate/perl.tmbundle) | TextMate Bundle License | Included |
| php | [language-php](https://github.com/atom/language-php) | MIT | Included |
| powershell | [PowerShell/EditorSyntax](https://github.com/PowerShell/EditorSyntax) | MIT | Included |
| pug | [davidrios/pug-tmbundle](https://github.com/davidrios/pug-tmbundle) | MIT | Included |
| python | [MagicStack/MagicPython](https://github.com/MagicStack/MagicPython) | MIT | Included |
| r | [Ikuyadeu/vscode-R](https://github.com/Ikuyadeu/vscode-R) | MIT | Included |
| razor | [demyte/language-cshtml](https://github.com/demyte/language-cshtml) | MIT | Included |
| ruby | [textmate/ruby.tmbundle](https://github.com/textmate/ruby.tmbundle) | TextMate Bundle License | Included |
| rust | [rust-syntax](https://github.com/dustypomerleau/rust-syntax) | MIT | Included |
| scss | [atom/language-sass](https://github.com/atom/language-sass) | MIT | Included |
| shaderlab | [shaders-tmLanguage](https://github.com/tgjones/shaders-tmLanguage) | MIT | Included |
| shellscript | [atom/language-shellscript](https://github.com/atom/language-shellscript) | MIT | Included |
| sql | [microsoft/vscode-mssql](https://github.com/microsoft/vscode-mssql) | MIT | Included |
| swift | [vscode-swift](https://github.com/owensd/vscode-swift) | MIT | Included |
| swift | [freebroccolo/atom-language-swift](https://github.com/freebroccolo/atom-language-swift) | MIT | Included |
| typescriptbasics | [TypeScript-TmLanguage](https://github.com/microsoft/TypeScript-TmLanguage) | MIT | Included |
| typst | [Myriad-Dreamin/tinymist](https://github.com/Myriad-Dreamin/tinymist) | Apache-2.0 | Included |
| vb | [textmate/asp.vb.net.tmbundle](https://github.com/textmate/asp.vb.net.tmbundle) | TextMate Bundle License | Included |
| x86asm | [Universal-Assembly-Syntax-Highlighting](https://github.com/haxo-games/Universal-Assembly-Syntax-Highlighting) | MIT | Included |
| xml | [atom/language-xml](https://github.com/atom/language-xml) | MIT | Included |
| yaml | [textmate/yaml.tmbundle](https://github.com/textmate/yaml.tmbundle) | TextMate Bundle License | Included |

## License texts

### MIT License

Applies to the .NET runtime and libraries, Microsoft.Extensions.ObjectPool, Mermaider, Sugiyama, dagre, TextMateSharp,
TextMateSharp.Grammars, the MIT-licensed grammars and the VS Code themes, GregsEx, FastExpressionCompiler, Onigwrap,
HtmlSanitizer, AngleSharp, AngleSharp.Css, and Catppuccin for VS Code. Each is used under the copyright notice listed
for it above, and the MIT-licensed grammars under the copyright of their upstream authors.

```text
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

### BSD 2-Clause License: Markdig

```text
Copyright (c) 2016-2026, Alexandre Mutel
All rights reserved.

Redistribution and use in source and binary forms, with or without modification
, are permitted provided that the following conditions are met:

1. Redistributions of source code must retain the above copyright notice, this 
   list of conditions and the following disclaimer.

2. Redistributions in binary form must reproduce the above copyright notice, 
   this list of conditions and the following disclaimer in the documentation 
   and/or other materials provided with the distribution.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS" AND 
ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED 
WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE 
DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE
FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL 
DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR 
SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER 
CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY,
OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE 
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
```

### BSD 2-Clause License: Oniguruma

```text
Oniguruma LICENSE
-----------------

Copyright (c) 2002-2021  K.Kosako  <kkosako0@gmail.com>
All rights reserved.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions
are met:
1. Redistributions of source code must retain the above copyright
   notice, this list of conditions and the following disclaimer.
2. Redistributions in binary form must reproduce the above copyright
   notice, this list of conditions and the following disclaimer in the
   documentation and/or other materials provided with the distribution.

THIS SOFTWARE IS PROVIDED BY THE AUTHOR AND CONTRIBUTORS ``AS IS'' AND
ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE
ARE DISCLAIMED.  IN NO EVENT SHALL THE AUTHOR OR CONTRIBUTORS BE LIABLE
FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL
DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS
OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION)
HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT
LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY
OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF
SUCH DAMAGE.
```

### BSD 3-Clause License: Dart grammar

```text
Copyright 2020, the Dart project authors.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are
met:

    * Redistributions of source code must retain the above copyright
    notice, this list of conditions and the following disclaimer.
    * Redistributions in binary form must reproduce the above
    copyright notice, this list of conditions and the following
    disclaimer in the documentation and/or other materials provided
    with the distribution.
    * Neither the name of Google LLC nor the names of its
    contributors may be used to endorse or promote products derived
    from this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS
"AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR
A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT
OWNER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL,
SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT
LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
(INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
```

### TextMate Bundle License

Applies to the grammars listed above with this license (C, Diff, Git, Groovy, HTML, INI, JavaScript, Lua, Makefile,
Markdown basics, Perl, Ruby, VB.NET and YAML), each Copyright (c) its project authors.

```text
Permission to copy, use, modify, sell and distribute this
software is granted. This software is provided "as is" without
express or implied warranty, and with no claim as to its
suitability for any purpose.
```

### Apache License 2.0: Dockerfile and Typst grammars

Attribution from the moby NOTICE file, for the Dockerfile grammar:

```text
Docker
Copyright 2012-2017 Docker, Inc.

This product includes software developed at Docker, Inc. (https://www.docker.com).
```

The Typst grammar comes from tinymist, Copyright Myriad-Dreamin and tinymist contributors, which has no NOTICE file.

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

   Copyright [yyyy] [name of copyright owner]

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
