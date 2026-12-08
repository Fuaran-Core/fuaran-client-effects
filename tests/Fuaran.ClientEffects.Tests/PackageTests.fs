module Fuaran.ClientEffects.Tests.PackageTests

open System
open System.IO
open System.IO.Compression
open Expecto

/// The repository root: the nearest ancestor of the test binary that holds the solution file.
let private repoRoot () : string =
    let rec up (dir: DirectoryInfo option) =
        match dir with
        | None -> failtest "no ancestor of the test binary holds Fuaran.ClientEffects.slnx"
        | Some d when File.Exists(Path.Combine(d.FullName, "Fuaran.ClientEffects.slnx")) -> d.FullName
        | Some d -> up (Option.ofObj d.Parent)

    up (Some(DirectoryInfo AppContext.BaseDirectory))

/// The entry names of a package exactly as the archive stores them.
let private entryNames (package: string) : string list =
    use zip = ZipFile.OpenRead package
    zip.Entries |> Seq.map (fun e -> e.FullName) |> List.ofSeq

/// The packed layout a Fable consumer reads: the project file and every source of the library under `fable/`, named
/// with a forward slash, and no entry name carrying a backslash or a doubled slash. A package packed on Linux from a
/// `PackagePath="fable\"` item names its sources `fable//ClientEffect.fs` (the backslash is not a separator there), which
/// these checks refuse. Packing on Windows normalises the backslash, so on Windows this guard holds the layout but
/// cannot see a regression to the backslash form; it goes red on that form only where the package is packed on Linux,
/// or when pointed at such a package.
let checkPackage (package: string) =
    let names = entryNames package

    for name in names do
        Expect.isFalse (name.Contains '\\') $"entry {name} contains no backslash"
        Expect.isFalse (name.Contains "//") $"entry {name} contains no doubled slash"

    let fable =
        names
        |> List.filter (fun n -> n.StartsWith("fable", StringComparison.OrdinalIgnoreCase))
        |> Set.ofList

    let sources =
        Directory.GetFiles(Path.Combine(repoRoot (), "src", "Fuaran.ClientEffects"), "*.fs")
        |> Array.map (fun f -> "fable/" + Path.GetFileName f)
        |> List.ofArray

    Expect.isNonEmpty sources "the library has sources"

    Expect.equal
        fable
        (Set.ofList ("fable/Fuaran.ClientEffects.fsproj" :: sources))
        "the fable/ entries are the project file and every source, each fable/<name>"

    Expect.contains names "README.md" "the readme sits at the package root"

let private skipped =
    "the Fable sources are packed under fable/ (set FUARAN_CLIENT_EFFECTS_PACKAGE; run.ps1 packs it)"

[<Tests>]
let tests =
    testList "the packed package" [
        match
            Environment.GetEnvironmentVariable "FUARAN_CLIENT_EFFECTS_PACKAGE"
            |> Option.ofObj
        with
        | None
        | Some "" -> ptest skipped { () }
        | Some package -> test "the Fable sources are packed under fable/" { checkPackage package }
    ]
