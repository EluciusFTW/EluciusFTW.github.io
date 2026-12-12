#r "../_lib/Fornax.Core.dll"

type SiteInfo =
    {
        title: string
        description: string
        postPageSize: int
    }

let loader (_: string) (siteContent: SiteContents) =
    siteContent.Add
        {
            title = "EluciusFTW"
            description = "F#, terminals, and other things I build"
            postPageSize = 5
        }

    siteContent
