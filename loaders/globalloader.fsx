#r "../_lib/Fornax.Core.dll"

type SiteInfo =
    {
        title: string
        description: string
        subtitle: string
        postPageSize: int
    }

let loader (_: string) (siteContent: SiteContents) =
    siteContent.Add
        {
            title = "EluciusFTW"
            description = "Hurry, Coward!"
            subtitle = "Musings in functional programming, type theory and category theory"
            postPageSize = 5
        }

    siteContent
