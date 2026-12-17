#r "../_lib/Fornax.Core.dll"
#if !FORNAX
#load "../loaders/postloader.fsx"
#load "../loaders/pageloader.fsx"
#load "../loaders/globalloader.fsx"
#endif

open Html

let injectWebsocketCode (webpage: string) =
    let websocketScript =
        """
        <script type="text/javascript">
          var wsUri = "ws://localhost:8080/websocket";
      function init()
      {
        websocket = new WebSocket(wsUri);
        websocket.onclose = function(evt) { onClose(evt) };
      }
      function onClose(evt)
      {
        console.log('closing');
        websocket.close();
        document.location.reload();
      }
      window.addEventListener("load", init, false);
      </script>
        """

    let head = "<head>"
    let index = webpage.IndexOf head
    webpage.Insert((index + head.Length + 1), websocketScript)

let layout (ctx: SiteContents) active bodyCnt =
    let pages = ctx.TryGetValues<Pageloader.Page>() |> Option.defaultValue Seq.empty
    let siteInfo = ctx.TryGetValue<Globalloader.SiteInfo>()
    let ttl = siteInfo |> Option.map (fun si -> si.title) |> Option.defaultValue ""

    let menuEntries =
        pages
        |> Seq.map (fun p ->
            let cls =
                if p.title = active then
                    "navbar-item is-active"
                else
                    "navbar-item"

            a [ Class cls; Href p.link ] [ !!p.title ])
        |> Seq.toList

    let socialLink label href icon =
        a
            [
                Class "navbar-item social-link"
                Href href
                Rel "me"
                HtmlProperties.Custom("aria-label", label)
                HtmlProperties.Custom("title", label)
            ]
            [ icon ]

    let socialLinks =
        [
            socialLink "GitHub" "https://github.com/EluciusFTW" (i [ Class "fa fa-github" ] [])
            socialLink
                "Bluesky"
                "https://bsky.app/profile/eluciusftw.bsky.social"
                !!"""<svg class="bluesky-icon" viewBox="0 0 24 24" aria-hidden="true"><path fill="currentColor" d="M5.202 2.857C7.954 4.922 10.913 9.11 12 11.358c1.087-2.247 4.046-6.436 6.798-8.501C20.783 1.366 24 .213 24 3.883c0 .733-.42 6.156-.667 7.037-.856 3.061-3.978 3.842-6.755 3.37 4.854.826 6.089 3.562 3.422 6.299-5.065 5.196-7.28-1.304-7.847-2.97-.104-.305-.152-.448-.153-.327 0-.121-.05.022-.153.327-.568 1.666-2.782 8.166-7.847 2.97-2.667-2.737-1.432-5.473 3.422-6.3-2.777.473-5.899-.308-6.755-3.369C.42 10.04 0 4.616 0 3.883c0-3.67 3.217-2.517 5.202-1.026"/></svg>"""
        ]

    html
        []
        [
            head
                []
                [
                    meta [ CharSet "utf-8" ]
                    meta [ Name "viewport"; Content "width=device-width, initial-scale=1" ]
                    title [] [ !!ttl ]
                    link [ Rel "icon"; Type "image/png"; Sizes "32x32"; Href "/images/favicon.png" ]
                    link
                        [
                            Rel "stylesheet"
                            Href "https://maxcdn.bootstrapcdn.com/font-awesome/4.7.0/css/font-awesome.min.css"
                        ]
                    link [ Rel "stylesheet"; Href "https://fonts.googleapis.com/css?family=Open+Sans" ]
                    link [ Rel "stylesheet"; Href "https://unpkg.com/bulma@0.8.0/css/bulma.min.css" ]
                    link
                        [
                            Rel "stylesheet"
                            Href
                                "https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.11.1/styles/atom-one-dark.min.css"
                        ]
                    link [ Rel "stylesheet"; Type "text/css"; Href "/style/style.css" ]
                    script
                        [
                            Src "https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.11.1/highlight.min.js"
                        ]
                        []
                    script
                        [
                            Src "https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.11.1/languages/fsharp.min.js"
                        ]
                        []
                    script [] [ !!"hljs.highlightAll();" ]

                ]
            body
                []
                [
                    nav
                        [ Class "navbar" ]
                        [
                            div
                                [ Class "container" ]
                                [
                                    div
                                        [ Class "navbar-brand" ]
                                        [
                                            a [ Class "navbar-item brand-text"; Href "/about.html" ] [ !!ttl ]
                                            span
                                                [
                                                    Class "navbar-burger burger"
                                                    HtmlProperties.Custom("data-target", "navbarMenu")
                                                ]
                                                [ span [] []; span [] []; span [] [] ]
                                        ]
                                    div
                                        [ Id "navbarMenu"; Class "navbar-menu" ]
                                        [
                                            div [ Class "navbar-start" ] menuEntries
                                            div [ Class "navbar-end" ] socialLinks
                                        ]
                                ]
                        ]
                    yield! bodyCnt
                ]
        ]

let render (ctx: SiteContents) cnt =
    let disableLiveRefresh =
        ctx.TryGetValue<Postloader.PostConfig>()
        |> Option.map (fun n -> n.disableLiveRefresh)
        |> Option.defaultValue false

    cnt
    |> HtmlElement.ToString
    |> fun n -> if disableLiveRefresh then n else injectWebsocketCode n

/// The banner shown at the top of every page.
let banner (ctx: SiteContents) =
    let description, subtitle =
        ctx.TryGetValue<Globalloader.SiteInfo>()
        |> Option.map (fun si -> si.description, si.subtitle)
        |> Option.defaultValue ("", "")

    section
        [ Class "hero is-info is-medium is-bold" ]
        [
            div
                [ Class "hero-body" ]
                [
                    div
                        [ Class "container has-text-centered" ]
                        [
                            h1 [ Class "title" ] [ !!description ]
                            p [ Class "banner-subtitle" ] [ !!subtitle ]
                        ]
                ]
        ]

let published (post: Postloader.Post) =
    post.published
    |> Option.defaultValue System.DateTime.Now
    |> fun n -> n.ToString("yyyy-MM-dd")

let postLayout (post: Postloader.Post) =
    div
        [ Class "card article" ]
        [
            div
                [ Class "card-content" ]
                [
                    div
                        [ Class "media-content has-text-centered" ]
                        [
                            p
                                [ Class "title article-title" ]
                                [
                                    a [ Href post.link ] [ !!post.title ]
                                    match post.draft with
                                    | true -> span [ Class "tag is-warning draft-tag" ] [ !!"Draft" ]
                                    | false -> ()
                                ]
                            p
                                [ Class "subtitle is-6 article-subtitle" ]
                                [
                                    a [ Href "#" ] [ !!(defaultArg post.author "") ]
                                    !!(sprintf "on %s" (published post))
                                ]
                        ]
                    div [ Class "content article-body" ] [ !!post.content ]
                ]
        ]

/// A compact entry for the post list: title, date and status, the whole card being the link.
let postCard (post: Postloader.Post) =
    let status =
        match post.draft with
        | true -> span [ Class "status-tag is-draft" ] [ !!"Draft" ]
        | false -> span [ Class "status-tag is-published" ] [ !!"Published" ]

    a
        [ Class "card post-card"; Href post.link ]
        [
            div
                [ Class "card-content post-card-content" ]
                [
                    p [ Class "post-card-title" ] [ !!post.title ]
                    div [ Class "post-card-meta" ] [ span [ Class "post-card-date" ] [ !!(published post) ]; status ]
                ]
        ]
