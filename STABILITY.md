# Stability

The version record of `Fuaran.ClientEffects`. Every package of this repository ships at the one `<Version>` in
`Directory.Build.props`. Newest first.

## How a change moves the version

The wire form is the program specification's `client-effect` document, pinned by its corpus. The public surface is
`ClientEffect`, `NavigateTarget`, `RefusalClass`, `ClientEffectRefusal`, `UrlClassification` and the `ClientEffect`,
`RefusalClass` and `Url` modules.

The URL classifier's policy is part of its contract: a scheme added to a policy's allow-list, or a reading of an input
that changes its class, changes what a client lets through, and moves the minor version while this repository is on
0.x.

- **A new arm** widens a closed vocabulary: every exhaustive match over `ClientEffect` breaks, and a decoder that
  refuses unknown arms refuses the new one. It is breaking, arrives with a new format version of the specification's
  document and its corpus, and moves the minor version while this repository is on 0.x.
- **A change to an existing arm's bytes** is a wire change: breaking, at a new format version.
- **A new refusal detail, or a new function beside the existing ones,** is additive.
- **A packaging correction** (the package's layout or metadata, with the public surface and the wire unchanged) moves
  the patch version: a released version names one package, so even this cannot ride it.

A draft slot (untagged, unpublished) carries an additive change without moving its number; a change of a higher class
than the slot already holds advances it.

## 0.2.0 — released 2026-12-18 as `v0.2.0`

Additive: the wire form, the eight arms and the dependencies are 0.1.1's.

- `Url.classifyNavigation` and `Url.classifyDownload`, and `UrlClassification` (`SafeLocal`, `SafeRemote(scheme,
  authority)`, `RefusedScheme scheme`): the URL a `Navigate` or `Download` effect names, classified as a browser's URL
  parser reads it (fuaran-core#853, DECISIONS D8). C0 controls and spaces are stripped from the ends and tabs and
  newlines from anywhere before the scheme is read; nothing is percent-decoded; the schemes are an allow-list
  (navigation `http`, `https`, `mailto`; download `http`, `https`); and two or more leading slashes or backslashes
  are a network-path reference, so remote.
- The `Navigate` and `Download` arms' documentation names the classifier.

Dependencies: FSharp.Core 10.1.300, Fuaran.Core.Wire 0.44.1, unchanged.

## 0.1.1 — released 2026-12-08 as `v0.1.1`

A packaging correction; the public surface, the wire form and the dependencies are 0.1.0's.

- The Fable sources are packed as `fable/<name>`. 0.1.0 was packed on Linux from `PackagePath="fable\"`, where the
  backslash is not a separator, and its entries are `fable//ClientEffect.fs` and `fable//Fuaran.ClientEffects.fsproj`
  rather than files in a `fable/` folder. The path is now written with a forward slash (DECISIONS D7).
- The gate packs the library and the suite checks the packed entry names: the project file and every source under
  `fable/`, and no entry with a backslash or a doubled slash.

## 0.1.0 — released 2026-11-21 as `v0.1.0`

The first version, cut by fuaran-core#718. It holds:

- `ClientEffect`, the eight arms: `WriteToClipboard`, `Navigate`, `PushState`, `Focus`, `Download`, `ReadFileBody`,
  `Print`, `Confirm`. The shape, the arm names and the field names are those the UI language's server-driven package
  declared, so its users migrate with an `open` (DECISIONS D2).
- `NavigateTarget` (`Self`, `Blank`), the target the `Navigate` arm carries (D3).
- `ClientEffect.kind`, the discriminator; `ClientEffect.encode` and `encodeList`, the encoder, writing the bytes the
  server-driven package wrote; `ClientEffect.decode`, the decoder over Core's `JVal`, with `ClientEffectRefusal` and
  `RefusalClass` (`missing-member`, `undeclared-member`, `unknown-effect-arm`) and `ClientEffect.readEncodings` (D1).
- The wire form is the specification's `client-effect` document at its current format version, unchanged: every
  round-trip vector of its corpus re-encodes byte-identically and every reject vector is refused for its class.

Dependencies: FSharp.Core 10.1.300, Fuaran.Core.Wire 0.44.1.

Released 2026-11-21 as `v0.1.0`, published to nuget.org through Trusted Publishing by `publish-packages.yml`.
