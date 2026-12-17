#r "../_lib/Fornax.Core.dll"
#load "layout.fsx"

open Html

let about =
    """
    <h3>Hi there!</h3>
    <p>I'm Guy, and I love writing code.</p>
    <p>I'm an enterprise developer (hopefully not an EDFH) by day, working mainly with C# and TypeScript, and an open source enthusiast by night, lately adding a lot of F# to the mix!</p>
    <p>Before transitioning to software development I was a physicist and mathematician. After a few years of learning the ropes, I have lately come full circle and am delightfully discovering the deep connections between type theory, category theory and logic. Those explorations have led me to functional programming. Naturally, I'm not scared of the monad, hehe.</p>
    <hr>
    <p>The projects I am currently most excited about are:</p>
    <ul>
      <li><a href="https://github.com/EluciusFTW/SpectreTuff"><strong>SpectreTuff</strong></a> - <em>Spectre.Tui for FSharp</em>. A thin, opinionated wrapper around <a href="https://github.com/spectreconsole/spectre.tui">Spectre.Tui</a>.</li>
      <li><a href="https://github.com/EluciusFTW/SpectreCoff"><strong>SpectreCoff</strong></a> - <em>Spectre Console for FSharp</em>. A thin, opinionated wrapper around <a href="https://github.com/spectreconsole/spectre.console">Spectre Console</a>.</li>
    </ul>
    <p>I also created and maintain the website of my pool billiards club, <em>Billardfabrik Leipzig e.V.</em>, including a module for our bi-weekly tourney series and leaderboard. If you're looking for a solution for your club, feel free to grab (parts of) it:</p>
    <ul>
      <li><a href="https://github.com/EluciusFTW/billardfabrik-web"><strong>GitHub</strong></a></li>
      <li><a href="https://www.billardfabrik-leipzig.de/"><strong>Actual Website</strong></a></li>
    </ul>
    """

let generate' (ctx: SiteContents) (_: string) =
    Layout.layout
        ctx
        "About"
        [
            Layout.banner ctx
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
