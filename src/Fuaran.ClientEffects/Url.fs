namespace Fuaran.ClientEffects

// ============================================================================
//  The URL classifier for the two arms that send a client somewhere: the
//  route of `Navigate` and the url of `Download`. It answers where a browser
//  would go, read the way the browser's own URL parser (the WHATWG URL
//  Standard) reads it, so a performer and a host that both ask get one answer.
//
//  It is written by hand over the string: no `System.Uri`, no trimming, no
//  culture, no regular expression. Each of those reads a URL differently on
//  .NET and in JavaScript, and this file is compiled for both. What it uses
//  is character indexing and comparisons of UTF-16 code units, which mean the
//  same thing on each.
// ============================================================================

/// Where a URL would take a client, and whether the policy for its use allows it.
[<RequireQualifiedAccess>]
type UrlClassification =
    /// A reference the browser resolves against the current document, staying on its origin: a path (`/a`, `./a`,
    /// `a`, `\a`), a query only (`?q`), a fragment only (`#h`), or the empty reference.
    | SafeLocal
    /// A destination on another origin, by a scheme the policy allows. `scheme` is the URL's scheme, lower-cased, or
    /// `None` for a network-path reference (`//host/path`), which takes the document's scheme. `authority` is the
    /// authority exactly as the parser delimits it (userinfo, host and port, as written, possibly empty), or `None`
    /// when the URL has none (`mailto:a@b`). It is not a normalised host: compare hosts only after parsing it.
    | SafeRemote of scheme: string option * authority: string option
    /// A URL whose scheme the policy does not allow, named lower-cased. Every scheme is refused unless the policy
    /// names it, so `javascript`, `data`, `vbscript`, `blob` and `file` are refused by both policies.
    | RefusedScheme of scheme: string

/// Classifying the URL a `Navigate` or `Download` effect names, before a client acts on it.
[<RequireQualifiedAccess>]
module Url =

    /// The schemes a navigation may use.
    let private navigationSchemes = [ "http"; "https"; "mailto" ]

    /// The schemes a download may use: a download fetches a resource, which a `mailto:` URL is not.
    let private downloadSchemes = [ "http"; "https" ]

    /// The schemes this classifier knows to be special in the standard's sense: `\` separates like `/`, and
    /// any run of slashes after the scheme introduces the authority.
    let private specialSchemes = [ "http"; "https" ]

    /// A C0 control or space, U+0000 to U+0020: stripped from both ends of the input.
    let private isC0ControlOrSpace (c: char) = c <= ' '

    /// An ASCII tab or newline, U+0009, U+000A or U+000D: removed from anywhere in the input.
    let private isTabOrNewline (c: char) = c = '\t' || c = '\n' || c = '\r'

    let private isAsciiAlpha (c: char) =
        (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')

    /// A code point a scheme may hold after its first: ASCII alphanumeric, `+`, `-` or `.`.
    let private isSchemeCodePoint (c: char) =
        isAsciiAlpha c || (c >= '0' && c <= '9') || c = '+' || c = '-' || c = '.'

    /// A path separator; `\` is one under a special scheme, and under the document's scheme for a relative
    /// reference, which is classified as if the document's scheme is special (it is `http` or `https`).
    let private isSlash (special: bool) (c: char) = c = '/' || (special && c = '\\')

    /// The input as the parser reads it: C0 controls and spaces stripped from both ends, then every tab and
    /// newline removed. No other code point is removed, and nothing is percent-decoded.
    let private strip (url: string) : string =
        let mutable first = 0
        let mutable last = url.Length - 1

        while first <= last && isC0ControlOrSpace url.[first] do
            first <- first + 1

        while last >= first && isC0ControlOrSpace url.[last] do
            last <- last - 1

        url.Substring(first, last - first + 1) |> String.filter (isTabOrNewline >> not)

    /// The scheme, lower-cased, and the index just past its colon; `None` for a relative reference. A scheme starts
    /// with an ASCII letter and runs over scheme code points to a colon. Any other code point before the colon
    /// (`%`, `/`, a control, a non-ASCII letter) means there is no scheme, and the parser reads the whole input as a
    /// relative reference.
    let private scheme (s: string) : (string * int) option =
        if s.Length = 0 || not (isAsciiAlpha s.[0]) then
            None
        else
            let mutable i = 1

            while i < s.Length && isSchemeCodePoint s.[i] do
                i <- i + 1

            if i < s.Length && s.[i] = ':' then
                Some(s.Substring(0, i).ToLowerInvariant(), i + 1)
            else
                None

    /// The index of the first code point from `start` that is not a separator.
    let private skipSlashes (special: bool) (s: string) (start: int) : int =
        let mutable i = start

        while i < s.Length && isSlash special s.[i] do
            i <- i + 1

        i

    /// The authority from `start` to the first separator, `?` or `#`, or the end.
    let private authorityFrom (special: bool) (s: string) (start: int) : string =
        let mutable i = start

        while i < s.Length && not (isSlash special s.[i] || s.[i] = '?' || s.[i] = '#') do
            i <- i + 1

        s.Substring(start, i - start)

    let private classify (allowed: string list) (url: string) : UrlClassification =
        let s = strip url

        match scheme s with
        | Some(name, _) when not (List.contains name allowed) -> UrlClassification.RefusedScheme name
        | Some(name, rest) when List.contains name specialSchemes ->
            // Every slash after a special scheme, of either kind and however many (none included), precedes the
            // authority. Absolute, so remote, whatever the document's own scheme.
            UrlClassification.SafeRemote(Some name, Some(authorityFrom true s (skipSlashes true s rest)))
        | Some(name, rest) ->
            let authority =
                if rest + 1 < s.Length && s.[rest] = '/' && s.[rest + 1] = '/' then
                    Some(authorityFrom false s (rest + 2))
                else
                    None

            UrlClassification.SafeRemote(Some name, authority)
        | None ->
            // A relative reference that opens with two or more separators is a network-path reference: the rest of
            // the run is skipped and an authority follows, on whatever host it names.
            let run = skipSlashes true s 0

            if run >= 2 then
                UrlClassification.SafeRemote(None, Some(authorityFrom true s run))
            else
                UrlClassification.SafeLocal

    /// Classify the route of a `Navigate` effect. The policy allows `http`, `https` and `mailto`.
    let classifyNavigation (url: string) : UrlClassification = classify navigationSchemes url

    /// Classify the url of a `Download` effect. The policy allows `http` and `https`.
    let classifyDownload (url: string) : UrlClassification = classify downloadSchemes url
