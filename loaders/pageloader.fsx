#r "../_lib/Fornax.Core.dll"

type Page = { title: string; link: string }

let loader (_: string) (siteContent: SiteContents) =
    siteContent.Add { title = "Posts"; link = "/" }

    siteContent
