#r "../_lib/Fornax.Core.dll"
#load "layout.fsx"

open Html


let generate' (ctx: SiteContents) (page: string) =
    let post =
        ctx.TryGetValues<Postloader.Post>()
        |> Option.defaultValue Seq.empty
        |> Seq.find (fun n -> n.file = page)

    Layout.layout
        ctx
        post.title
        [
            Layout.banner ctx
            div
                [ Class "container" ]
                [
                    section [ Class "articles" ] [ div [ Class "column is-10 is-offset-1" ] [ Layout.postLayout post ] ]
                ]
        ]

let generate (ctx: SiteContents) (projectRoot: string) (page: string) = generate' ctx page |> Layout.render ctx
