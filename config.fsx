#r "_lib/Fornax.Core.dll"

open Config
open System
open System.IO

/// GitHub Actions sets CI=true; drafts are only rendered locally.
let isCi = Environment.GetEnvironmentVariable "CI" |> String.IsNullOrEmpty |> not

let isPublishable (content: string) =
    match isCi with
    | true -> content.Contains "draft: true" |> not
    | false -> true

let postPredicate (projectRoot: string, page: string) =
    match Path.GetExtension page with
    | ".md" ->
        let content = File.ReadAllText(Path.Combine(projectRoot, page))

        page.Replace('\\', '/').StartsWith "posts/"
        && content.Contains "layout: post"
        && isPublishable content
    | _ -> false

let excludedPathParts =
    [
        "_public"
        "_bin"
        "_lib"
        "_data"
        "_settings"
        ".git"
        ".github"
        ".config"
        ".ionide"
        "dotnet-tools.json"
        "README.md"
    ]

let staticPredicate (_: string, page: string) =
    let excludedExtension = [ ".fsx"; ".md" ] |> List.contains (Path.GetExtension page)
    let excludedPath = excludedPathParts |> List.exists page.Contains
    not (excludedExtension || excludedPath)

let config =
    {
        Generators =
            [
                {
                    Script = "post.fsx"
                    Trigger = OnFilePredicate postPredicate
                    OutputFile = ChangeExtension "html"
                }
                {
                    Script = "staticfile.fsx"
                    Trigger = OnFilePredicate staticPredicate
                    OutputFile = SameFileName
                }
                {
                    Script = "index.fsx"
                    Trigger = Once
                    OutputFile = MultipleFiles id
                }
                {
                    Script = "about.fsx"
                    Trigger = Once
                    OutputFile = NewFileName "about.html"
                }
            ]
    }
