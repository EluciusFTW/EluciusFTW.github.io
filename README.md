# EluciusFTW.github.io

My blog, built with [Fornax](https://github.com/ionide/Fornax) (an F# static site generator) and published to
GitHub Pages at <https://eluciusftw.github.io>.

## Writing

Posts are Markdown files in `posts/` with a front matter header:

```markdown
---
layout: post
title: My post
author: EluciusFTW
published: 2026-12-24
tags: fsharp, tui
draft: true
---
The post, in Markdown.
```

- The Posts page lists each post as a card with its title, date and status (Draft or Published).
- `draft: true` posts are shown locally (marked as drafts) but are skipped when the site is built in CI. Remove
  the line to publish.
- Code blocks with a language (```` ```fsharp ````) are highlighted with highlight.js.

## Local preview

```sh
dotnet tool restore
dotnet fornax watch   # serves on http://localhost:8080 with live reload
```

`dotnet fornax build` writes the site to `_public/`.

## Deployment

Every push to `main` builds the site with the workflow in `.github/workflows/deploy.yml` and deploys it to
GitHub Pages. In the repo settings, *Pages → Build and deployment → Source* must be set to **GitHub Actions**.

## Formatting

The F# scripts are formatted with Fantomas: `dotnet fantomas config.fsx loaders generators`.
