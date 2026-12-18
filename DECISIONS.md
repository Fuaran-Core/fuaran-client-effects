# Decisions

The design decisions of `Fuaran.ClientEffects`, newest last. Each records what was decided, what was considered, and
why. A later decision that changes one says so and names it; an entry is never rewritten.

## D1 — The library holds the vocabulary, its discriminator and both halves of its codec (2026-11-20, fuaran-core#718)

**Decided.** The client effect type `ClientEffect`, its discriminator (`ClientEffect.kind`), its encoder
(`ClientEffect.encode`, `encodeList`) and its decoder (`ClientEffect.decode`, with `ClientEffectRefusal` and its three
`RefusalClass` cases) are declared here, once. They were declared in the UI language's server-driven package (the type,
the discriminator and the encoder) and in the UI tier's adapter for the program client placement (the decoder). Those
declarations are deleted when the UI language takes this package, which waits for this package's first release.

**The decoder is part of the codec.** The encoder alone cannot be held to the program specification's corpus: half of
its vectors are reject vectors, and a round-trip vector is certified by decoding it and re-encoding the result. The
rules the reject vectors pin (a closed set of eight arms, every member declared, non-empty names, a closed target set,
a closed encoding set) are the vocabulary's rules, so they belong with it. The refusal classes are spelled as the
specification spells them (`RefusalClass.id`), and a host that reports its own refusal type maps the three classes onto
it.

**Dependencies.** FSharp.Core and `Fuaran.Core.Wire`, and nothing else. The decoder reads Core's `JVal`, the value
Core's reader produces, which is the JSON value the program specification's hosts already decode from; a decoder over
text would need a JSON reader of its own. Parsing the text, and the limits a host applies while it does, stay the
host's: `decode` takes a parsed value. The encoder writes its own bytes with its own string writer, as before, because
those bytes are the corpus's and are not Core's canonical rendering.

**Fable-clean.** The source ships under `fable/` in the package, as the server-driven package shipped it, and the gate
compiles it with Fable. It is written to compile with nullness checking on, so it compiles under a consumer's
properties either way.

## D2 — The type moves outright; the server-driven package keeps no alias (2026-11-20, fuaran-core#718)

**Decided.** The type, its arms and its module live in the namespace `Fuaran.ClientEffects`. `Fuaran.UI.ServerDriven`
does not keep an alias for a minor version: when it takes this package, its declaration is deleted and every user
opens `Fuaran.ClientEffects`.

**Considered: an alias for one minor.** A type abbreviation `type ClientEffect = Fuaran.ClientEffects.ClientEffect`
in the old namespace. Rejected for three reasons. It would carry only part of the old surface: an abbreviation does not
bring the arms into scope for an unqualified pattern or constructor, and the `ClientEffect` module (the discriminator
and the encoder) would need a second, forwarding module, so a user would still edit code, only less of it. The UI
language's packages are on a 0.x line, and the change that takes this package is breaking already. And an alias is a
removal some later change has to remember, which is debt by construction. A user's migration is one `open` per file,
and at each site that builds a `Navigate` effect from a tree action, the target mapping of D3.

## D3 — The library declares the navigation target, and the UI language keeps its own (2026-11-20, fuaran-core#718)

**Decided.** `NavigateTarget` (`Self`, `Blank`) is declared here, beside the effect that carries it. The UI language's
tree vocabulary keeps its own generated `NavigateTarget`, the target of its `Navigate` action, and its lowering from
that action to this effect maps one onto the other with a total match. The tree language does not take this package.

**Considered: the target moves, and the tree language takes this package.** One declaration of a two-case enum is the
appeal. It does not hold, for a reason of where each declaration comes from. The tree language's `NavigateTarget` is
generated, with its codec, from that language's interface description, which is the one source of truth for the tree
document on every host language it generates for, and that description has no way to name a type declared in a .NET
package. Moving it would need either an import mechanism in the interface description (a change to a generic library
for one enum) or a hand-written exception to the generated layer. And it would make the tree language, which no longer
needs any effect vocabulary, depend on one.

**Why two declarations are right here.** They are the members of two documents with two owners: the tree document's
`Navigate` action and the client-effect document's `Navigate` effect. Each has its own specification and its own
corpus, and the two agree on the wire (`Self` omitted, `Blank` written) because each corpus pins it, not because the
types are shared. The mapping is a total match in the one place that lowers an action to an effect, so a third target
added to the tree language is a compile error at the mapping until this vocabulary decides whether it has one too.

## D4 — `Focus` and `ReadFileBody` keep their node address (2026-11-20, fuaran-core#718)

**Decided.** Both arms keep `nodeId: string`, and the wire is unchanged.

**The concern.** An id ties an effect to a tree: a performer must resolve it against something.

**Why it stays.** The id is an opaque address that the performing client resolves; this vocabulary does not say what it
addresses. A server-driven client resolves it against the tree it was sent, and a client-side runtime resolves it
against the elements it rendered, or against the keys its view gave them. Every client that can focus something or read
a selected file has some address for it, so the field is not a tree in disguise. Replacing it with a structured address
(an element reference, a selector) would either reach into the performer's world, which is not this vocabulary's, or
admit a selector language as untrusted wire input. The non-empty rule stands: an empty address names nothing.

## D5 — `Confirm` keeps its token (2026-11-20, fuaran-core#718)

**Decided.** `Confirm` keeps `token: string`, required and non-empty, and the wire is unchanged.

**The concern.** A client-side runtime routes a confirmation's answer back to whoever asked through its own replies, so
off the wire the token carries nothing that runtime needs.

**Why it stays.** On the wire it is the only thing that says which confirmation an answer belongs to, when one gesture
raises two of them; a server-driven exchange has no other channel. Dropping it from the wire would be a breaking change
to the specification's document, and making it optional would make the wire document's meaning depend on which kind of
client reads it. An in-process performer reads the token as an opaque label and may ignore it, and a runtime that has
no use for it supplies any non-empty label it likes. One shape serves both, and the wire stays at its format version.

## D6 — The gate holds the codec to the specification's corpus by an embedded, digest-pinned copy (2026-11-20, fuaran-core#718)

**Decided.** The tests embed the specification's `client-effect` family (every vector's id, refusal class and bytes)
and hold each copy to the SHA-256 the specification's manifest records, so an edited copy fails. Setting
`FUARAN_PROGRAM_SPEC_CORPUS` to a checkout's `wire-fixtures` directory adds a check that the copy is exactly the live
manifest's family; unset, that check is reported as skipped, never as passed.

**Considered: reading the corpus from a checkout in every run.** It would make the gate depend on a second repository's
checkout being present beside this one, at an unstated version. The digests make the copy as good as the files; the live
check is the drift probe, run when the specification moves.

## D7 — The Fable source folder is packed with a forward slash, and the gate checks the packed names (2026-12-08)

**Decided.** `Directory.Build.props` writes the Fable source folder as `PackagePath="fable/"`. The gate packs the
library into `artifacts/pack` and the suite reads the package's entry names: the project file and every source of the
library are `fable/<name>`, and no entry name contains a backslash or a doubled slash. The correction ships at 0.1.1.

**The defect.** 0.1.0 was packed by the publish workflow on a Linux runner from `PackagePath="fable\"`. A backslash is
not a path separator there, and the published entries are `fable//ClientEffect.fs` and
`fable//Fuaran.ClientEffects.fsproj`; a Fable consumer looks for the project file and sources inside `fable/`.

**The limit of the check.** Packing on Windows normalises the backslash, so on Windows the check holds the layout but
cannot see a return to the backslash form; it fails on that form where the package is packed on Linux, and it fails
against the published 0.1.0 package. **Considered: changing the publish workflow to run the check.** It needs no change
for the fix to hold, so it is not part of this decision.

## D8 — One URL classifier for the navigation and download arms, read as the browser reads it (2026-12-18, fuaran-core#853)

**Decided.** `Url.classifyNavigation` and `Url.classifyDownload` classify the string a `Navigate` or `Download` effect
names as `SafeLocal`, `SafeRemote(scheme, authority)` or `RefusedScheme scheme`. They live here, beside the arms they
serve, so every client that performs those effects, and every host that checks them before sending, answers the same
question the same way. The wire is unchanged: a route or url is still any string, and the classification is the
performer's check, not a decoder refusal.

**The reading is the WHATWG URL Standard's, as far as the scheme and the authority.** A classifier that reads a URL
differently from the browser that will follow it is a bypass. So, in the standard's order:

1. C0 controls and spaces (U+0000 to U+0020) are stripped from both ends, and ASCII tab, line feed and carriage return
   are removed from anywhere. `\u0001javascript:` and `java\tscript:` are `javascript:` to a browser. No other code
   point is removed: a no-break space or an embedded U+0001 is kept, and a browser reads either as part of a relative
   path.
2. A scheme starts with an ASCII letter and runs over ASCII letters, digits, `+`, `-` and `.` to a colon, and is
   compared lower-cased. Any other code point before the colon means there is no scheme. In particular nothing is
   percent-decoded, since the parser never decodes a scheme: `java%73cript:alert(1)` is a relative path to a browser,
   and is `SafeLocal` here.
3. Without a scheme, a reference that opens with two or more separators is a network-path reference, remote, with its
   authority after the run. Under an `http` or `https` document a backslash separates like a slash, so `\\host`,
   `/\host` and `\/host` reach `host` exactly as `//host` does; a classifier that knew only `//` would call them local.
4. With `http` or `https`, every separator after the colon precedes the authority (`https:\\host`, `https:host`), and
   the authority runs to the next separator, `?` or `#`.

**The schemes are an allow-list per use.** Navigation: `http`, `https`, `mailto`. Download: `http`, `https`, since a
download fetches a resource and `mailto:` names none. Everything else is refused by name, so a scheme nobody thought
about is refused rather than followed; `javascript`, `data`, `vbscript`, `blob` and `file` are the cases the tests
name. **Considered: a deny-list of known-dangerous schemes.** Rejected: it fails open on the next one. **Considered:
allowing `data:` for downloads**, a common way to hand a client generated content. Rejected for now: a `data:` URL
from a server is content the server could have served at an `https` URL it controls, and admitting it would admit
`data:text/html` too, unless the classifier also judged media types, which is a second policy. Adding a scheme later is
a minor version (STABILITY).

**What `SafeRemote` carries.** The scheme, lower-cased, or `None` for a network-path reference, which takes the
document's scheme; and the authority as the parser delimits it, as written, userinfo included (`None` for `mailto:a@b`,
which has none). It is deliberately not a normalised host: host parsing (IDNA, IPv4 forms, percent-decoding) is a much
larger part of the standard, and a consumer that compares hosts parses the authority first. An absolute `http` or
`https` URL is remote whatever the document's own scheme, although `https:x` on an `https` page resolves on that page's
origin: the classifier does not know the document, and remote is the cautious answer.

**No `System.Uri`, no trimming, no culture, no regular expression.** Each reads a URL differently on .NET and in
JavaScript, and this source is compiled for both. `String.Trim` strips Unicode white space a browser keeps, and a
culture-sensitive `StartsWith` on .NET ignores control characters, so `"\u0001javascript:x".StartsWith "javascript:"`
is true there and false in JavaScript. The classifier indexes the string and compares UTF-16 code units, which mean the
same thing on both. The gate compiles it with Fable; its vectors run on .NET.
