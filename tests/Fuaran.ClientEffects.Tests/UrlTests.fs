module Fuaran.ClientEffects.Tests.UrlTests

open Expecto
open Fuaran.ClientEffects

let private local = UrlClassification.SafeLocal
let private refused scheme = UrlClassification.RefusedScheme scheme

let private remote scheme authority =
    UrlClassification.SafeRemote(Some scheme, Some authority)

/// A network-path reference: no scheme of its own, so the document's scheme applies, and an authority.
let private networkPath authority =
    UrlClassification.SafeRemote(None, Some authority)

/// One vector: what it shows, the input, and its classification under the navigation and the download policy.
type private Vector = {
    Name: string
    Input: string
    Navigation: UrlClassification
    Download: UrlClassification
}

let private both name input expected = {
    Name = name
    Input = input
    Navigation = expected
    Download = expected
}

/// Executable and exfiltrating schemes, however a browser would still read them as that scheme.
let private refusedSchemes = [
    both "javascript:" "javascript:alert(1)" (refused "javascript")
    both "a mixed-case scheme" "JavaScript:alert(1)" (refused "javascript")
    both "an upper-case scheme" "JAVASCRIPT:alert(1)" (refused "javascript")
    both "a leading C0 control" "\u0001javascript:alert(1)" (refused "javascript")
    both "leading NUL, unit separator and spaces" " \u0000\u001f javascript:alert(1)" (refused "javascript")
    both "trailing C0 controls and spaces" "javascript:alert(1)\u0000 \u001f" (refused "javascript")
    both "a tab inside the scheme" "java\tscript:alert(1)" (refused "javascript")
    both "a line feed inside the scheme" "java\nscript:alert(1)" (refused "javascript")
    both "a carriage return inside the scheme" "java\rscript:alert(1)" (refused "javascript")
    both "tabs and newlines throughout the scheme" "\tj\ta\nv\ra\r\nscript\t:alert(1)" (refused "javascript")
    both "data:" "data:text/html,<script>alert(1)</script>" (refused "data")
    both "an upper-case data: with base64" "DATA:text/html;base64,PHNjcmlwdD4=" (refused "data")
    both "vbscript:" "vbscript:msgbox(1)" (refused "vbscript")
    both "blob:" "blob:https://example.org/0b9e2d0c" (refused "blob")
    both "a tab inside blob:" "bl\tob:https://example.org/0b9e2d0c" (refused "blob")
    both "file:, which no policy allows" "file:///etc/passwd" (refused "file")
    both "a scheme with digits and punctuation" "x-a.b+1:payload" (refused "x-a.b+1")
    both "a host and port with no scheme reads as a scheme" "localhost:8080/x" (refused "localhost")
]

/// Absolute URLs whose scheme the policy allows, and every network-path reference.
let private remotes = [
    both "https:" "https://example.org/path?q=1#h" (remote "https" "example.org")
    both "http:" "http://example.org" (remote "http" "example.org")
    both
        "an upper-case scheme, the authority as written"
        "HTTPS://Example.org:8443/x"
        (remote "https" "Example.org:8443")
    both
        "userinfo is part of the authority"
        "https://trusted.example@evil.example/x"
        (remote "https" "trusted.example@evil.example")
    both "surrounding spaces and a trailing newline" "  https://example.org/\n" (remote "https" "example.org")
    both "a tab inside the authority" "https://exa\tmple.org/" (remote "https" "example.org")
    both "backslashes after a special scheme" "https:\\\\evil.example\\x" (remote "https" "evil.example")
    both "no slashes after a special scheme" "https:evil.example/x" (remote "https" "evil.example")
    both "an authority ended by a query" "https://example.org?q" (remote "https" "example.org")
    both "an empty authority, as written" "https:///" (remote "https" "")
    both "a protocol-relative reference" "//evil.example/path" (networkPath "evil.example")
    both "three slashes" "///evil.example/path" (networkPath "evil.example")
    both "two backslashes" "\\\\evil.example/path" (networkPath "evil.example")
    both "a slash then a backslash" "/\\evil.example/path" (networkPath "evil.example")
    both "a backslash then a slash" "\\/evil.example/path" (networkPath "evil.example")
    both "a tab between the slashes" "/\t/evil.example" (networkPath "evil.example")
    both "a leading space" " //evil.example" (networkPath "evil.example")
    both "an authority ended by a fragment" "//evil.example#x" (networkPath "evil.example")
    {
        Name = "mailto:, which navigation allows and download refuses"
        Input = "mailto:someone@example.org?subject=hi"
        Navigation = UrlClassification.SafeRemote(Some "mailto", None)
        Download = refused "mailto"
    }
    {
        Name = "mailto: written with an authority"
        Input = "MAILTO://example.org/x"
        Navigation = UrlClassification.SafeRemote(Some "mailto", Some "example.org")
        Download = refused "mailto"
    }
]

/// References a browser resolves against the current document, on its origin. The percent-encoded and embedded-control
/// forms are here because a URL parser never decodes a scheme and stops reading one at the first code point a scheme
/// cannot hold, so a browser resolves each of them as a relative path, never as `javascript:`.
let private locals = [
    both "a path-absolute reference" "/path" local
    both "a dot-relative path" "./path" local
    both "a parent-relative path" "../path" local
    both "a bare relative path" "path/to/file.csv" local
    both "a query only" "?query=1" local
    both "a fragment only" "#hash" local
    both "the empty reference" "" local
    both "spaces and controls only" " \t\u0000 " local
    both "a single backslash is a path" "\\path" local
    both "a colon after a slash" "/path:with:colons" local
    both "a scheme after a dot segment" "./javascript:alert(1)" local
    both "a percent-encoded scheme letter" "java%73cript:alert(1)" local
    both "a percent-encoded first letter" "%6Aavascript:alert(1)" local
    both "a percent-encoded colon" "javascript%3Aalert(1)" local
    both "an embedded C0 control other than tab or newline" "java\u0001script:alert(1)" local
    both "a no-break space is not stripped" "\u00a0javascript:alert(1)" local
    both "a digit cannot start a scheme" "1javascript:alert(1)" local
]

let private vectorTests (group: string) (vectors: Vector list) =
    testList group [
        for v in vectors do
            test v.Name {
                Expect.equal (Url.classifyNavigation v.Input) v.Navigation $"navigation of %A{v.Input}"
                Expect.equal (Url.classifyDownload v.Input) v.Download $"download of %A{v.Input}"
            }
    ]

[<Tests>]
let tests =
    testList "Fuaran.ClientEffects.Url" [
        vectorTests "refused schemes" refusedSchemes
        vectorTests "remote destinations" remotes
        vectorTests "local references" locals
        test "the download policy is the navigation policy without mailto:" {
            for v in refusedSchemes @ remotes @ locals do
                match Url.classifyNavigation v.Input with
                | UrlClassification.SafeRemote(Some "mailto", _) ->
                    Expect.equal (Url.classifyDownload v.Input) (refused "mailto") v.Name
                | navigation -> Expect.equal (Url.classifyDownload v.Input) navigation v.Name
        }
    ]
