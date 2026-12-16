---
layout: post
title: Terminal UIs in F# with SpectreTuff and Elmish
author: EluciusFTW
published: 2026-12-18
tags: fsharp, advent, tui, elmish
draft: true
---

_This post is part of the [F# Advent Calendar 2026](https://sergeytihon.com/fsadvent/)._

**Contents**

- [Intro](#intro)
  - [Disclaimer on AI usage](#disclaimer-on-ai-usage)
- [Building TUIs in .NET](#building-tuis-in.net)
- [SpectreTuff](#spectretuff)
  - [Spectre.Tui](#spectre.tui)
  - [SpectreTuff - Spectre.Tui for F#](#spectretuff-spectre.tui-for-f)
  - [SpectreTuff.Elmish](#spectretuff.elmish)
  - [SpectreTuff.Elmish starter template](#spectretuff.elmish-starter-template)
- [Showcases](#showcases)
- [Wrapping up](#wrapping-up)

## Intro

Some of you might know or have heard of [SpectreCoff](https://github.com/EluciusFTW/SpectreCoff), my opinionated F# wrapper around the awesome [Spectre.Console](https://github.com/spectreconsole/spectre.console) library. I've been working on for the last few years and occasionally posting about it. None of this would exist without Spectre.Console. I am very grateful for this beautiful library and all the hard work that has gone into it over the years by the maintainers.

When [Spectre.Tui](https://github.com/spectreconsole/spectre.tui) was announced and shared with the world, I was very excited. As a terminal guy (pun intended), TUIs are my happy place (looking at you, [lazygit](https://github.com/jesseduffield/lazygit)). I knew immediately that I'd have to write a wrapper for _Spectre.Tui_ as well, and so I did. That's what I want to talk about today: [SpectreTuff](https://github.com/EluciusFTW/SpectreTuff)!

<!--more-->

When describing the wrappers, I often use the word _opinionated_. My goal is not to simply wrap the C# invocations into F# function calls (nothing wrong with that!), but rather, I view it as an exercise in API design. I want to create the most usable, readable and expressive API that I can think of. Obviously, that means many tough decisions, compromises and sacrifices have to be made. Not every feature or configuration option of the underlying library is exposed. But I think that is OK, since for those cases, the underlying library can always be directly invoked by the consumer as well. That's the beauty of F#/C# interop!

Note that _Spectre.Tui_ (and hence SpectreTuff) is still in early stages. The API might change a lot.

### Disclaimer on AI usage

At this stage I want to state that AI has helped in writing this post as well as the library. By helped, though, I mean it was used as a sparring partner. I am responsible for every word written, and for every line of code committed to SpectreCoff and SpectreTuff. The exceptions are the two example games below, tuisweeper (a Minesweeper clone) and tui48 (a 2048 clone), written with SpectreTuff/Elmish: both were written entirely by AI. I'm not interested in them per se; they are just fun demonstrations of what SpectreTuff can do.

## Building TUIs in .NET

<!-- Short landscape, not a comparison: what is possible in .NET today and where Spectre.Tui fits. A paragraph or two at most. Which libraries to name is still open. -->

## SpectreTuff

In the following sections we describe the library. We begin by having a brief look at the underlying library _Spectre.Tui_.

### _Spectre.Tui_

We will keep our description very brief and refer you to the [source](https://github.com/spectreconsole/spectre.tui) for more details.

_Spectre.Tui_ has three main components: the _terminal_, the _renderer_ and the _widgets_.

![Widgets draw the next frame into the renderer's buffer. The renderer diffs it against what is on screen, and writes only the changed cells to the terminal.](/images/spectre-tui-rendering.svg)

#### The terminal

The main abstraction is the `ITerminal` interface. Among other things, it can clear the screen, report its size, move to a position, write a single `Cell` (a symbol plus a style), and flush.
There is no text, no layout and no `WriteLine`. Output is buffered and written in one go on `Flush`, so a frame never shows up half-drawn. You create an instance suitable for your current operating system and actual terminal by calling the static method `Terminal.Create()`.

#### The renderer

From the terminal, you construct a `Renderer`. You draw by passing it a callback, `renderer.Draw(fun context frameInfo -> ...)`, which renders the _whole_ screen. The renderer keeps two buffers: one with what is currently on screen, and one into which the callback draws the next frame. After the callback, it compares the two and writes only the changed cells to the terminal, then flushes and swaps the buffers. So you can treat every frame as drawn from scratch, while the terminal only receives the difference. The renderer also checks the terminal size on every draw and resizes its buffers if needed, and it can optionally be capped to a target frame rate (`SetTargetFps`), in which case calls that come too early are skipped.

The callback receives a `RenderContext`, which is the actual canvas: a grid of cells you can write strings, symbols and colors into.
Here is a complete program that draws a horizontal line across the whole terminal, followed by a greeting and exiting instructions. Note that `Style` and `Color` come from `Spectre.Console` (more precisely, the `Spectre.Console.Ansi` package that _Spectre.Tui_ depends on), hence the extra `open`:

```fsharp
open System
open Spectre.Console
open Spectre.Tui

use terminal = Terminal.Create()
let renderer = Renderer terminal

renderer.Draw(fun ctx _ ->
  for x in 0 .. ctx.Viewport.Width - 1 do
    ctx.SetSymbol(x, 0, '─')

  ctx.SetString(2, 2, "Hello, Spectre.Tui!", Style(Color.Yellow, Color.Blue)) |> ignore
  ctx.SetString(2, 4, "Press any key to exit") |> ignore)

Console.ReadKey true |> ignore
```

#### Widgets

A widget is an abstraction that packages drawing code into a reusable piece:

```csharp
public interface IWidget
{
    void Render(RenderContext context);
}
```

Extension methods on `RenderContext` let you draw a widget into any sub-rectangle of the viewport: `context.Render(widget, area)`.
A widget never needs to know where on the screen it ends up, which is what makes widgets composable. Let's look at a simple example from _Spectre.Tui_, the `BoxWidget`, which lets you draw any widget inside a box with a defined border, title and background:

```fsharp
public sealed class BoxWidget(Style? style = null) : IWidget
{
    public IWidget? Inner { get; set; }
    // ... Properties for styling, title, etc.

    void IWidget.Render(RenderContext context)
    {
        // Code for drawing the border, background, title, etc.
        if (Inner != null)
        {
            // Using the viewport, we construct the 'inner area' and draw the Inner widget there.
            context.Render(Inner, context.Viewport.Inflate(-1, -1));
        }
    }
}
```

_Spectre.Tui_ ships with plenty of widgets: paragraphs, boxes, lists, tables, text boxes, progress bars, sparklines, spinners, scroll views, popups, a help bar, and a `Layout` to split areas into rows and columns.

There is also a separate `Spectre.Tui.App` package with its own application model (input loop, screens, focus, background jobs).
SpectreTuff doesn't use it. We will introduce our own application model in [SpectreTuff.Elmish](<>).

### SpectreTuff - _Spectre.Tui_ for F#

Let's now switch gears, nay languages, and finally get to F# and _SpectreTuff_.

We covered these three concepts because SpectreTuff mostly gives you a new API for creating and composing _Spectre.Tui_'s widgets. The renderer and terminal need no translation, as they are each created in one line:

```fsharp
// sample create renderer, terminal.
```

However, _Spectre.Tui_'s widgets are classes with mutable properties. SpectreTuff turns them into functions with a pipeable builder pattern. Each underlying widget has its own module. The main constructor functions are all available from `SpectreTuff.Widgets`, however, utility functions for each widget type live in a module of the same name that requires qualified access. This allows us to use similar naming of functions in all modules.

```fsharp
let greeting = paragraph "Hello, SpectreTuff!"

// box: Look -> BoxWidget builds a BoxWidget
box (fromColor Color.Green)
|> Box.withTitle "SpectreTuff"
|> Box.withInnerWidget greeting
```

Around the widgets, SpectreTuff adds a few modules of its own:

- `Look`: a record of color, background and decorations that replaces Spectre's `Style`.
- `Layout`: functions like `splitHorizontally` and `splitVertically` to divide the screen into named areas.
- `View`: rectangle utility functions like `center` and `padWith`.
- `Keymap`: a single list of key bindings that drives both input handling and the help bar, so a key and its description can't drift apart. We'll meet it again below.

<!-- TODO: anything else you want to highlight as an "opinion" here? E.g. why Look instead of Style, FocusState for boxes. -->

Let's look at a complete example to end this section (still without the Elmish application model): A screen that counts your key presses.

```fsharp
open System
open Spectre.Console
open Spectre.Tui
open SpectreTuff.Look
open SpectreTuff.Widgets

// Custom widget defined on the fly
let greeting =
  { new IWidget with
      member _.Render ctx =
        ctx.SetString(2, 1, "Hello from a hand-written widget!", toStyle (fromColor Color.Yellow)) |> ignore }

// Main widget that embeds the custom widget in a box.
// It also writes the counter on the last row inside the box, just above its bottom border.
let screen count =
  { new IWidget with
      member _.Render ctx =
        let area = ctx.Viewport
        ctx.Render(box (fromColor Color.Green) |> Box.withTitle "SpectreTuff" |> Box.withInnerWidget greeting, area)
        ctx.SetString(2, area.Height - 2, $"Key presses: {count} (q to quit)") |> ignore }

// Delegates drawing to the renderer, then waits for a key press.
let rec loop (renderer: Renderer) count =
  renderer.Draw(fun ctx _ -> ctx.Render(screen count))

  match Console.ReadKey true with
  | key when key.KeyChar = 'q' -> ()
  | _ -> loop renderer (count + 1)

[<EntryPoint>]
let main _ =
  use terminal = Terminal.Create()
  loop (Renderer terminal) 0
  0
```

In this example we actually went a step further than drawing some widgets on the screen - we added interactivity and an application lifecycle.
We pass a piece of state (`count`) into a function that produces a view (`screen`), and add a loop that waits for a key, updates the state and draws again - in other words, we hand-rolled the model-update-view pattern.

This naturally leads us to the next section, where we will provide a proper Elmish application loop.
// ONLY UP TO HERE

### SpectreTuff.Elmish

[Elmish](https://github.com/elmish/elmish) is the F# implementation of the Elm architecture, which you may know from [Fable](https://fable.io/) or [Avalonia.FuncUI](https://github.com/fsprojects/Avalonia.FuncUI). A quick refresher on its building blocks:

- **Model**: the complete, immutable state of the application.
- **Msg**: a discriminated union of everything that can happen.
- **init**: the initial model.
- **update**: takes a message and the current model, and returns the next model. It is a pure function; side effects are returned as _commands_ (`Cmd`), which Elmish runs and which may dispatch further messages.
- **view**: turns the model into UI. It also receives a `dispatch` function for UIs that raise events themselves, like buttons in a browser.
- **Subscriptions**: events from the outside world, like timers, turned into messages.

The Elmish runtime ties these together in a loop: a message comes in, `update` computes the new model, `view` renders it, and so on.

The second package, [`EluciusFTW.SpectreTuff.Elmish`](https://www.nuget.org/packages/EluciusFTW.SpectreTuff.Elmish), plugs Spectre.Tui into that loop as the UI. A view simply returns an `IWidget`. Here is the key counter again, reusing `screen` from above:

```fsharp
open System
open Elmish
open SpectreTuff.Elmish

type Model = { Count: int }

type Msg = KeyPressed of ConsoleKeyInfo

let init () = { Count = 0 }, Cmd.none

let update msg model =
  match msg with
  | KeyPressed key when key.KeyChar = 'q' -> model, TuiCmd.exit
  | KeyPressed _ -> { model with Count = model.Count + 1 }, Cmd.none

let view model _dispatch = screen model.Count

Program.mkProgram init update view
|> Program.withSubscription (fun _ -> Subscriptions.keys KeyPressed)
|> Tui.run
```

The hand-written loop is gone. `Tui.run` does the plumbing:

- It creates the terminal and the renderer.
- It hooks into Elmish so that every new model is drawn through `view`.
- It serialises drawing, since subscriptions dispatch from thread-pool threads and the terminal is not thread-safe.
- It blocks until `update` returns `TuiCmd.exit`, then restores the terminal.

Key presses come in through `Subscriptions.keys`, and `Subscriptions.tick` gives you a timer for anything that moves on its own, like a clock or a game loop.

<!-- TODO: screenshot / GIF, or skip since it looks the same as above -->

#### Why Elmish and TUIs belong together

That was little code, but the fit goes deeper than saving a loop.

**The view is a function of the state, and the renderer wants the whole frame.** In the browser, re-rendering everything on every change is only affordable because of React's virtual DOM. Here, we get that for free: Spectre.Tui's double buffer _is_ the diff. `view` builds a fresh widget tree, the widgets fill the buffer, and only the changed cells reach the terminal. There is no extra layer, and nothing in our code has to remember what is currently on the screen.

**A terminal app is driven by events.** Key presses, ticks, results of background work: they all become messages and go through one `update`. There are no callbacks hidden in widgets, and no question of who handles which key: the update function decides, and you can read it top to bottom.

**Full-screen apps are full of state that cuts across the UI.** Which panel has focus, whether we're in insert or normal mode, whether a popup is open, which keys currently do something. In Elmish, all of that lives in one model, and every change to it is an explicit transition. Even the help bar is just derived from the model, so it is always in sync.

**It is testable.** `update` is a pure function from message and model to model, so the behaviour of the whole app can be tested without a terminal in sight.

And finally, coming back to the beginning: Elmish is an opinionated architecture itself. There is one way to hold state, and one way to change it. Put an opinionated wrapper underneath it, and you end up with very few decisions left to make, and those are about your app.

#### Modularity: composing apps from parts

The Elm architecture is fractal: a component has exactly the same shape as an app. It is a module with its own `Model`, `Msg`, `update` and `view`. A parent keeps the child's model in its own, wraps the child's messages in one of its own cases, delegates to the child's `update`, and puts the child's widget somewhere in its layout. This mirrors the widget composition from Spectre.Tui: just as a widget doesn't know where on the screen it ends up, a component doesn't know which app it lives in.

Here is a small counter component. It also defines its key bindings with `Keymap`, and exposes them both for handling keys and for the help bar:

```fsharp
module Counter

open Spectre.Console
open SpectreTuff.Look
open SpectreTuff.Keymap
open SpectreTuff.Widgets

type Model = { Count: int }

type Msg =
  | Increment
  | Decrement

let init () = { Count = 0 }

let private bindings: KeyBinding<Model, Msg> list = [
  KeyBinding.create '+' "increment" Increment
  KeyBinding.create '-' "decrement" Decrement
]

let handleKey = KeyBinding.handleKey bindings
let keyMap = KeyBinding.toKeyMap bindings

let update msg model =
  match msg with
  | Increment -> { model with Count = model.Count + 1 }
  | Decrement -> { model with Count = model.Count - 1 }

let view title focused model =
  let look =
    match focused with
    | true -> fromColor Color.Green
    | false -> fromColor Color.Grey

  box look |> withTitle title |> withInnerWidget (textBox $"Count: {model.Count}")
```

And an app that hosts two of them side by side, with `Tab` to switch focus:

```fsharp
type Side =
  | Left
  | Right

type Model = { Left: Counter.Model; Right: Counter.Model; Focus: Side }

type Msg =
  | KeyPressed of ConsoleKeyInfo
  | CounterMsg of Side * Counter.Msg
  | SwitchFocus
  | Quit

let bindings = [
  KeyBinding.createSpecial ConsoleKey.Tab "switch" SwitchFocus
  KeyBinding.create 'q' "quit" Quit
]

let focusedCounter model =
  match model.Focus with
  | Left -> model.Left
  | Right -> model.Right

let update msg model =
  match msg with
  | KeyPressed key ->
    let msg =
      KeyBinding.handleKey bindings key model
      |> Option.orElse (Counter.handleKey key (focusedCounter model) |> Option.map (fun m -> CounterMsg(model.Focus, m)))

    model, (msg |> Option.map Cmd.ofMsg |> Option.defaultValue Cmd.none)
  | CounterMsg(Left, msg) -> { model with Left = Counter.update msg model.Left }, Cmd.none
  | CounterMsg(Right, msg) -> { model with Right = Counter.update msg model.Right }, Cmd.none
  | SwitchFocus ->
    match model.Focus with
    | Left -> { model with Focus = Right }, Cmd.none
    | Right -> { model with Focus = Left }, Cmd.none
  | Quit -> model, TuiCmd.exit

let mainLayout =
  layout "main"
  |> splitHorizontally [|
    layout "counters" |> splitVertically [| layout "left"; layout "right" |]
    layout "help" |> withFixedSize (Some 1)
  |]

let view model _dispatch =
  { new IWidget with
      member _.Render ctx =
        let port = getPort ctx.Viewport mainLayout
        ctx.Render(Counter.view "Left" (model.Focus = Left) model.Left, port "left")
        ctx.Render(Counter.view "Right" (model.Focus = Right) model.Right, port "right")

        ctx.Render(
          help [ KeyBinding.toKeyMap bindings model; Counter.keyMap (focusedCounter model) ] |> leftAligned,
          port "help"
        ) }
```

A few things to note:

- **Keys go to the focused component only.** The app handles its own keys first, and passes everything else to the focused counter's `handleKey`. The counter never sees the terminal, and the app never needs to know what `+` means to a counter.
- **The same component is used twice.** The two counters share no state; the `Side` in `CounterMsg` routes each message to the right one.
- **The help bar is derived from the model.** It combines the app's bindings with those of the focused counter, so it changes as you move focus. With `KeyBinding.dynamic`, a binding can even disable itself depending on the model, and it then disappears from the help bar too.
- **Layout and components are separate.** The layout names the areas, and `view` decides which component goes where.

<!-- TODO: screenshot / GIF of the two counters -->

Our counter's `update` doesn't return commands. Components that do return them have them wrapped with `Cmd.map` in the parent, and subscriptions are forwarded with `Sub.map` in the same way. This is how far the pattern scales: in the showcases below, entire games are components of exactly this shape, published as NuGet packages and embeddable in any SpectreTuff.Elmish app.

### SpectreTuff.Elmish starter template

## Showcases

<!-- Larger app(s) proving the point: tuigames (games as embeddable widgets/NuGet packages), maybe tuiedit, tuigether. -->

## Wrapping up

<!-- Recap, what's next, thanks to the Spectre authors. Close the opinionated-libraries loop. -->
