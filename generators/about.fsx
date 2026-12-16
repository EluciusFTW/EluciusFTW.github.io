#r "../_lib/Fornax.Core.dll"
#load "layout.fsx"

open Html

let about =
    """
    <p>Hi, I'm EluciusFTW. I write F# and enjoy building tools and games that live in the terminal.</p>
    <p>Things I work on:</p>
    <ul>
      <li><a href="https://github.com/EluciusFTW/SpectreTuff">SpectreTuff</a>: a thin, opinionated F# wrapper around Spectre.Tui, with Elmish support</li>
      <li><a href="https://github.com/EluciusFTW/SpectreTuff.Elmish.Starter">SpectreTuff.Elmish Starter</a>: a template for your own Elmish TUI app</li>
      <li><a href="https://github.com/EluciusFTW/tuigames">tuigames</a>: a collection of games for the terminal</li>
    </ul>
    <p>Find me on <a href="https://github.com/EluciusFTW">GitHub</a>.</p>
    """

let generate' (ctx: SiteContents) (_: string) =
    let siteInfo = ctx.TryGetValue<Globalloader.SiteInfo>()

    let desc =
        siteInfo |> Option.map (fun si -> si.description) |> Option.defaultValue ""


    Layout.layout
        ctx
        "About"
        [
            section
                [ Class "hero is-info is-medium is-bold" ]
                [
                    div
                        [ Class "hero-body" ]
                        [
                            div [ Class "container has-text-centered" ] [ h1 [ Class "title" ] [ !!desc ] ]
                        ]
                ]
            div
                [ Class "container" ]
                [
                    section
                        [ Class "articles" ]
                        [
                            div
                                [ Class "column is-10 is-offset-1" ]
                                [
                                    div
                                        [ Class "card article" ]
                                        [
                                            div
                                                [ Class "card-content" ]
                                                [ div [ Class "content article-body" ] [ !!about ] ]
                                        ]
                                ]
                        ]
                ]
        ]

let generate (ctx: SiteContents) (projectRoot: string) (page: string) = generate' ctx page |> Layout.render ctx
