---
layout: post
title: Terminal UIs in F# with SpectreTuff and Elmish
author: EluciusFTW
published: 2026-12-18
tags: fsharp, advent, tui, elmish
draft: true
---

_This post is part of the [F# Advent Calendar 2026](https://sergeytihon.com/fsadvent/)._

Some of you might know or have heard of [SpectreCoff](https://github.com/EluciusFTW/SpectreCoff), my opinionated F# wrapper around the awesome [Spectre.Console](https://github.com/spectreconsole/spectre.console) library. I've been working on the last few years and occasionally posting about it. None of this would exist without Spectre.Console. I am very grateful for this beautiful library and all the hard work that has gone into it over the years by the maintainers.

When [Spectre.Tui](https://github.com/spectreconsole/spectre.tui) was announced and shared with the world, I was very excited. As a terminal guy (pun intended), TUIs are my happy-place (looking at you, [lazygit](https://github.com/jesseduffield/lazygit)). I knew immediately that I'd have to write a wrapper for _Spectre.Tui_ as well, and so I did. That's what I want to talk about today: [SpectreTuff](https://github.com/EluciusFTW/SpectreTuff)!

<!--more-->

When describing the wrappers, I often use the word _opinionated_. My goal is not to simply wrap the C# invocations into F# function calls (nothing wrong with that!), but rather, I view it as an excercise in api design. I want to create the most usable, readable and expressive api that I can think of. Obviously, that means many tough decisions, compromises and sacrifices have to be made. Not every feature or configuration option of the underlying library is exposed. But I think that is ok, since for those cases, the underlying library can always be directly invoked by the consumer as well. That's the beauty of F#/C# interop!

Note that _Spectre.Tui_ (and hence SpectreTuff) is still in early stages. The api might change a lot.

## Disclaimer on AI usage

At this stage I want to state that AI has been used to help in writing this post as well as the library. By helped, though, I mean used as a sparring partner. I am responsible for every word written, and for every line of code commited to SpectreCoff and SpectreTuff. However, exceptions are the examples below. I will show off tuisweeper (a minesweeper clone) and tui48 (a clone of 2048) written in SpectreTuff/Elmish which both are competely AI generated - because I am not interested in them per se, they are merely fun proofs of the capability of SpectreTuff.

## Building TUIs in .NET

<!-- Short landscape, not a comparison: what is possible in .NET today and where Spectre.Tui fits. A paragraph or two at most. Which libraries to name is still open. -->

## Elmish in five minutes

<!-- Refresher: Model, Msg, update, view; commands and subscriptions as far as needed later. Tiny example. -->

## Why Elmish and TUIs belong together

<!-- Thesis section. A TUI redraws from state, which is what view : Model -> UI does; key presses map to messages; one place for state in a full-screen app. Callback: Elmish is itself an opinionated architecture. Open question: how Spectre.Tui actually renders. -->

## Hello, SpectreTuff

<!-- Smallest complete app (starter template / README example), to show how little ceremony it takes. -->

## Modularity: composing apps from parts

<!-- Child components with their own Model/Msg/update/view, message mapping, widget composition, Keymap. Architecture diagram(s). -->

## Showcase

<!-- Larger app(s) proving the point: tuigames (games as embeddable widgets/NuGet packages), maybe tuiedit, tuigether. -->

## Getting started

<!-- SpectreTuff.Elmish.Starter template, NuGet packages, what to try first. -->

## Wrapping up

<!-- Recap, what's next, thanks to the Spectre authors. Close the opinionated-libraries loop. -->
