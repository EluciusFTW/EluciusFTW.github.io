#r "../_lib/Fornax.Core.dll"

type Page = { title: string; link: string }

let loader (_: string) (siteContent: SiteContents) =
    [
        { title = "Home"; link = "/" }
        {
            title = "About"
            link = "/about.html"
        }
    ]
    |> List.iter siteContent.Add

    siteContent
