#r "../_lib/Fornax.Core.dll"
#load "layout.fsx"

open Html

let about =
    """
    <h3>Hi there 👋</h3>
    <p>I'm Guy, and I love writing code.</p>
    <p>I'm an enterprise developer (hopefully not an EDFH) by day, working mainly with C# and TypeScript, and an open source enthusiast by night, lately adding a lot of F# to the mix!</p>
    <p>Before transitioning to software development I was a physicist and mathematician. After a few years of learning the ropes, I have lately come full circle and am delightfully discovering the deep connections between type theory, category theory and logic. Those explorations have led me to functional programming. Naturally, I'm not scared of the monad, hehe.</p>
    <p>I love using the command line, and hence, lots of my projects turn out to be CLI-related. I especially like to solve goofy things with them, like <a href="https://github.com/EluciusFTW/wordle-assistant">wordles</a>, <a href="https://github.com/EluciusFTW/countle-solver">countles</a> or write <a href="https://github.com/EluciusFTW/CardGames">poker simulations</a>.</p>
    <hr>
    <p>However, the projects I am currently most excited about are:</p>
    <ul>
      <li><a href="https://github.com/EluciusFTW/SpectreTuff"><strong>SpectreTuff</strong></a> - <em>Spectre.Tui for FSharp</em>. A thin, opinionated wrapper around <a href="https://github.com/spectreconsole/spectre.tui">Spectre.Tui</a>.</li>
      <li><a href="https://github.com/EluciusFTW/SpectreCoff"><strong>SpectreCoff</strong></a> - <em>Spectre Console for FSharp</em>. A thin, opinionated wrapper around <a href="https://github.com/spectreconsole/spectre.console">Spectre Console</a>.</li>
    </ul>
    <p>If you want to use the Spectre.Console.CLI in your F# console application, you can use my <a href="https://github.com/EluciusFTW/fsharp-spectre-console-template">starter template</a> to get started quickly.</p>
    <p>I also created and maintain the website of my pool billiards club, <em>Billardfabrik Leipzig e.V.</em>, including a module for our bi-weekly tourney series and leaderboard. If you're looking for a solution for your club, feel free to grab (parts of) it:</p>
    <ul>
      <li><a href="https://github.com/EluciusFTW/billardfabrik-web"><strong>GitHub</strong></a></li>
      <li><a href="https://www.billardfabrik-leipzig.de/"><strong>Actual Website</strong></a></li>
    </ul>
    <hr>
    <p>You can find me on Bluesky as <a href="https://bsky.app/profile/eluciusftw.bsky.social">@eluciusftw</a>. Also, I'm team #dropthedot 😁</p>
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
