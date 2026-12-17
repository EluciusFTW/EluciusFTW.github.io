---
layout: post
title: Terminal UIs in F# with SpectreTuff and Elmish
author: EluciusFTW
published: 2026-12-18
tags: fsharp, advent, tui, elmish
---

_This post is part of the [F# Advent Calendar 2026](https://sergeytihon.com/2026/10/25/f-advent-calendar-in-english-2026/)._

**Contents**

- [Intro](#intro)
- [Spectre.Tui](#spectre.tui)
  - [The terminal](#the-terminal)
  - [The renderer](#the-renderer)
  - [Widgets](#widgets)
- [SpectreTuff - Spectre.Tui for F#](#spectretuff-spectre.tui-for-f)
  - [SpectreTuff](#spectretuff)
  - [SpectreTuff.Elmish](#spectretuff.elmish)
  - [SpectreTuff.Elmish starter template](#spectretuff.elmish-starter-template)
- [Showcases](#showcases)
  - [Tuff-Edit](#tuff-edit)
  - [Tuigames](#tuigames)
- [Wrapping up](#wrapping-up)

## Intro

Some of you might know or have heard of [SpectreCoff](https://github.com/EluciusFTW/SpectreCoff), my opinionated F# wrapper around the awesome [Spectre.Console](https://github.com/spectreconsole/spectre.console) library. I've been working on it for the last few years and occasionally posting about it. None of this would exist without _Spectre.Console_. I am very grateful for this beautiful library and all the hard work that has gone into it over the years by the maintainers.

When [Spectre.Tui](https://github.com/spectreconsole/spectre.tui) was announced and shared with the world, I was very excited. As a terminal guy, TUIs are my happy place (looking at you, [lazygit](https://github.com/jesseduffield/lazygit)). I knew immediately that I'd have to write a wrapper for _Spectre.Tui_ as well, and so I did. That's what I want to talk about today: [SpectreTuff](https://github.com/EluciusFTW/SpectreTuff)!

<!--more-->

When describing the wrappers, I often use the word _opinionated_. My goal is not to simply wrap the C# invocations into F# function calls (nothing wrong with that!), but rather, I view it as an exercise in API design. I want to create the most usable, readable and expressive API that I can think of. Obviously, that means many tough decisions, compromises and sacrifices have to be made. Not every feature or configuration option of the underlying library is exposed. But I think that is OK, since for those cases, the underlying library can always be directly invoked by the consumer as well. That's the beauty of F#/C# interop!

::: callout
_Spectre.Tui_ (and hence SpectreTuff) is still in early stages. The API might change a lot.
:::

## _Spectre.Tui_

Before we get to SpectreTuff, let's have a brief look at the underlying library. We will keep our description very brief and refer you to the [source](https://github.com/spectreconsole/spectre.tui) for more details.

_Spectre.Tui_ has three main components: the _terminal_, the _renderer_ and the _widgets_.

### The terminal

The main abstraction is the `ITerminal` interface. Among other things, it can clear the screen, report its size, move to a position, write a single `Cell` (a symbol plus a style), and flush.
There is no text, no layout and no `WriteLine`. Output is buffered and written in one go on `Flush`, so a frame never shows up half-drawn. You create an instance suitable for your current operating system and actual terminal by calling the static method `Terminal.Create()`.

### The renderer

From the terminal, you construct a `Renderer`. You draw by passing it a callback, `renderer.Draw(fun context frameInfo -> ...)`, which renders the _whole_ screen. The renderer keeps two buffers: one with what is currently on screen, and one into which the callback draws the next frame. After the callback, it compares the two and writes only the changed cells to the terminal, then flushes and swaps the buffers. So you can treat every frame as drawn from scratch, while the terminal only receives the difference. The renderer also checks the terminal size on every draw and resizes its buffers if needed, and it can optionally be capped to a target frame rate (`SetTargetFps`), in which case calls that come too early are skipped.

The callback receives a `RenderContext`, which is the actual canvas: a grid of cells you can write strings, symbols and colors into.
Here is a complete program, using _Spectre.Tui_ directly from F#, that draws a horizontal line across the whole terminal, followed by a greeting and exiting instructions. Note that `Style` and `Color` come from `Spectre.Console` (more precisely, the `Spectre.Console.Ansi` package that _Spectre.Tui_ depends on), hence the extra `open`:

```fsharp
open System
open Spectre.Console
open Spectre.Tui

[<EntryPoint>]
let main _ =
  use terminal = Terminal.Create()
  let renderer = Renderer terminal

  renderer.Draw(fun ctx _ ->
    for x in 0 .. ctx.Viewport.Width - 1 do
      ctx.SetSymbol(x, 0, '─')

    ctx.SetString(2, 2, "Hello, Spectre.Tui!", Style(Color.Yellow, Color.Blue)) |> ignore
    ctx.SetString(2, 4, "Press any key to exit") |> ignore)

  Console.ReadKey true |> ignore
  0
```

### Widgets

A widget is an abstraction that packages drawing code into a reusable piece:

```csharp
public interface IWidget
{
    void Render(RenderContext context);
}
```

Extension methods on `RenderContext` let you draw a widget into any sub-rectangle of the viewport: `context.Render(widget, area)`.
A widget never needs to know where on the screen it ends up, which is what makes widgets composable. Let's look at a simple example from _Spectre.Tui_, the `BoxWidget`, which lets you draw any widget inside a box with a defined border, title and style:

```csharp
public sealed class BoxWidget(Style? style = null) : IWidget
{
    public IWidget? Inner { get; set; }
    // ... Properties for styling, title, etc.

    void IWidget.Render(RenderContext context)
    {
        // Code for drawing the border, titles, etc.
        if (Inner != null)
        {
            // Using the viewport, we construct the 'inner area' and draw the Inner widget there.
            context.Render(Inner, context.Viewport.Inflate(-1, -1));
        }
    }
}
```

_Spectre.Tui_ ships with plenty of widgets: paragraphs, boxes, lists, tables, text boxes, progress bars, sparklines, spinners, scroll views, popups and a help bar.

Placing widgets inside rectangles was already covered earlier. But _Spectre.Tui_ also provides a way to organize the whole screen, using `Layout`. It's not a widget and never draws anything to the screen; rather, it is a tree of named areas, split into rows or columns with fixed sizes or ratios. Using those names as reference, you can place widgets into these predefined slots on the screen. We'll see examples of that below when we describe our API around layouts.

There is also a separate `Spectre.Tui.App` package with its own application model (input loop, screens, focus, background jobs).
SpectreTuff doesn't use it. We will introduce our own application model in [SpectreTuff.Elmish](#spectretuff.elmish).

## SpectreTuff - _Spectre.Tui_ for F#

Let's now switch gears and finally get to SpectreTuff.

The repository contains two separate packages: the base library, which wraps _Spectre.Tui_ for F#, and SpectreTuff.Elmish, our application model.

Additionally, we provide a starter template for a new app using the Elmish model in a separate repository, which we describe briefly at the end of this section. It is also the easiest way to get a working project file: the packages may need a newer `FSharp.Core` than the one your SDK references implicitly, in which case the app fails to start. Setting `<DisableImplicitFSharpCoreReference>true</DisableImplicitFSharpCoreReference>` in your project, as the template does, solves that.

### SpectreTuff

Of the three concepts above, SpectreTuff mostly concerns itself with the widgets: it gives you a new API for creating and composing them. The renderer and terminal need no translation, as they are each created in one line:

```fsharp
open Spectre.Tui

// Inside a function, as above
use terminal = Terminal.Create()
let renderer = Renderer terminal
```

However, _Spectre.Tui_'s widgets are classes with mutable properties. Handling those from F# directly feels unnatural, so instead, in SpectreTuff we provide plain functions with pipeable builder patterns around the properties.

SpectreTuff covers most of the _Spectre.Tui_ widgets. The main constructor functions are all available from `SpectreTuff.Widgets`, whereas the builder and utility functions for a widget type live in a module of their own that requires qualified access, usually named after the widget (the one for lists is called `ListWidget`, to keep it apart from F#'s own `List`). This allows us to use similar and familiar naming of functions across all modules. As an example, this is how we get a box with a paragraph inside of it using SpectreTuff:

```fsharp
// The `paragraph` function creates a Paragraph
let greeting = paragraph "Hello, SpectreTuff!"

// The `box` function creates a BoxWidget
let greetingsBox =
  box (fromColor Color.Green)
  |> Box.withTitle "SpectreTuff"
  |> Box.withInnerWidget greeting
```

Around the widgets, SpectreTuff adds a few modules of its own:

- `Look`: an immutable record of color, background and decorations that replaces Spectre's `Style`. You build it up with functions like `fromColor`, `withBackgroundColor` and `withDecorations`, and `toStyle` converts it for _Spectre.Tui_.
- `Layout`: functions like `splitHorizontally` and `splitVertically` to divide the screen into named areas, which you then look up by name with `getPort`. Both are shorthands for `split`, which takes the direction as a union type (`Horizontal` or `Vertical`).
- `View`: rectangle utility functions like `center` and `padWith`. Beyond these thin wrappers, `getInner` gives you the area inside a box's border, and `intersectAll` and `boundingBoxOf` combine whole lists of rectangles.
- `Keymap`: a single list of key bindings that drives both input handling and the help bar, so a key and its description can't drift apart. We'll meet it again below.
  - Keys are a union type: `CharKey`, `SpecialKey` or `CtrlKey`.
  - Each binding computes its description and message from the current model, so it can change its label or disable itself depending on state.
  - `KeyBinding.handleKey` turns a `ConsoleKeyInfo` into your message, without needing the `Spectre.Tui.App` input loop, and `KeyBinding.toKeyMap` feeds the same list into the help widget.
  - `KeyBinding.orKey` adds an alternative key to a binding, and the help bar shows both as one entry, like `[Enter/Esc]`. For dialogs that spell out their choices, `KeyBinding.helpEntries` lists the enabled keys with their descriptions.
- Additional widgets:
  - `focusableBox` is a box whose border color shows its focus state (`Unfocused`, `Focused` or `Capturing`) and whose title is numbered, like `[1] Log`.
  - `ListItem` and `TabItem` turn a plain string into an item for lists and tabs. With _Spectre.Tui_ alone, you implement `IListWidgetItem` or `ITabWidgetItem` yourself.

The `Layout` module deserves a closer look. In this post, we will do so by example:

```fsharp
open System
open Spectre.Console
open Spectre.Tui
open SpectreTuff.Look
open SpectreTuff.Layout
open SpectreTuff.Widgets

let screenLayout =
  layout "root"
  |> splitHorizontally [|
    layout "header" |> withFixedSize (Some 3)
    layout "body"
    |> splitVertically [| layout "sidebar" |> withRatio 1; layout "main" |> withRatio 3 |]
  |]

let panel title (text: string) =
  box (fromColor Color.Green)
  |> Box.withTitle title
  |> Box.withInnerWidget (paragraph text)

[<EntryPoint>]
let main _ =
  use terminal = Terminal.Create()
  let renderer = Renderer terminal

  renderer.Draw(fun ctx _ ->
    let area = getPort ctx.Viewport screenLayout
    ctx.Render(panel "Header" "Press any key to exit", area "header")
    ctx.Render(panel "Sidebar" "Files", area "sidebar")
    ctx.Render(panel "Main" "Content", area "main"))

  Console.ReadKey true |> ignore
  0
```

In a terminal of 60 by 12 characters, this draws:

```text
╭Header────────────────────────────────────────────────────╮
│Press any key to exit                                     │
╰──────────────────────────────────────────────────────────╯
╭Sidebar──────╮╭Main───────────────────────────────────────╮
│Files        ││Content                                    │
│             ││                                           │
│             ││                                           │
│             ││                                           │
│             ││                                           │
│             ││                                           │
│             ││                                           │
╰─────────────╯╰───────────────────────────────────────────╯
```

Since the areas are computed from the viewport on every draw, an app that keeps redrawing handles a resized terminal for free: the header keeps its three rows, and the sidebar and main area share whatever width there is.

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

### SpectreTuff.Elmish

[Elmish](https://github.com/elmish/elmish) is the F# implementation of the Elm architecture. A quick refresher on its building blocks:

- **Model**: the complete, immutable state of the application.
- **Msg**: a discriminated union of everything that can happen.
- **init**: the initial model.
- **update**: takes a message and the current model, and returns the next model. It is a pure function; side effects are returned as _commands_ (`Cmd`), which Elmish runs and which may dispatch further messages.
- **view**: turns the model into UI. It also receives a `dispatch` function for UIs that raise events themselves, like buttons in a browser.
- **Subscriptions**: events from the outside world, like timers, turned into messages.

The Elmish runtime ties these together in a loop: a message comes in, `update` computes the new model, `view` renders it, and so on.

This architecture fits TUIs very well. The renderer requires the whole frame on every draw. _Spectre.Tui_'s double buffer already does the diffing similarly to what a browser does with a virtual DOM, so `view` can rebuild everything from the model on each update and not worry about what changed. Every input, whether a key press, a tick or the result of background work, becomes a message that goes through one pure `update` function.

The second package, [`EluciusFTW.SpectreTuff.Elmish`](https://www.nuget.org/packages/EluciusFTW.SpectreTuff.Elmish), plugs _Spectre.Tui_ into that loop as the UI.
The view function now needs to return an `IWidget`. Here is the key counter again, reusing `screen` from above:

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
- It hooks into Elmish so that model changes are drawn through `view`. A burst of messages costs only a single frame.
- It runs all updates and drawing on a single thread, fed by a queue, since subscriptions dispatch from thread-pool threads and neither Elmish's dispatch nor the terminal is thread-safe.
- It blocks until `update` returns `TuiCmd.exit` (or the app is ended by Ctrl+C, SIGTERM or Elmish's `Program.withTermination`), then restores the terminal.

Key presses come in through the built-in `Subscriptions.keys`, and `Subscriptions.tick` gives you a timer for anything that moves on its own, like a clock or a game loop.

#### Modularity: composing apps from parts

The Elm architecture is fractal: a component has exactly the same shape as an app. It is a module with its own `Model`, `Msg`, `update` and `view`. A parent keeps the child's model in its own, wraps the child's messages in one of its own cases, delegates to the child's `update`, and puts the child's widget somewhere in its layout. This mirrors the widget composition from _Spectre.Tui_: just as a widget doesn't know where on the screen it ends up, a component doesn't know which app it lives in.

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

  box look |> Box.withTitle title |> Box.withInnerWidget (textBox $"Count: {model.Count}")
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
      |> Option.orElseWith (fun () ->
        Counter.handleKey key (focusedCounter model)
        |> Option.map (fun m -> CounterMsg(model.Focus, m)))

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
          help [ KeyBinding.toKeyMap bindings model; Counter.keyMap (focusedCounter model) ] |> Help.leftAligned,
          port "help"
        ) }
```

A few things to note:

- **Keys go to the focused component only.** The app handles its own keys first, and passes everything else to the focused counter's `handleKey`. The counter never sees the terminal, and the app never needs to know what `+` means to a counter.
- **The same component is used twice.** The two counters share no state; the `Side` in `CounterMsg` routes each message to the right one.
- **The help bar is derived from the model.** It combines the app's bindings with those of the focused counter, so it would change with the focus if the two components had different bindings. With `KeyBinding.dynamic`, a binding can even disable itself depending on the model, and it then disappears from the help bar too.
- **Layout and components are separate.** The layout names the areas, and `view` decides which component goes where.

After pressing `+` twice, it looks like this:

```text
╭Left────────────────────────╮╭Right───────────────────────╮
│Count: 2                    ││Count: 0                    │
│                            ││                            │
│                            ││                            │
│                            ││                            │
│                            ││                            │
│                            ││                            │
│                            ││                            │
│                            ││                            │
│                            ││                            │
╰────────────────────────────╯╰────────────────────────────╯
[Tab]:switch  [Q]:quit  [+]:increment  [-]:decrement
```

### SpectreTuff.Elmish starter template

Getting started with a SpectreTuff.Elmish app could not be easier - just open the [starter template](https://github.com/EluciusFTW/SpectreTuff.Elmish.Starter) and click _Use this template_ on GitHub.

## Showcases

In this section we want to demonstrate that SpectreTuff can be used to build more complex apps than the toy counter examples above.

::: callout
At this stage I want to mention that AI has _helped_ in writing this post as well as in creating SpectreTuff.
By helped, though, I mean that it was my sparring partner. I am responsible for every word written, and for every line of code committed to SpectreCoff and SpectreTuff.

The showcases below, however, written with SpectreTuff.Elmish, are _entirely AI generated_.
They are fun demonstrations of what SpectreTuff can do, not serious projects.
:::

### Tuff-Edit

Tuff-Edit is a small sample app that lives right in the [SpectreTuff repository](https://github.com/EluciusFTW/SpectreTuff/tree/main/src/tuff-edit). It is a text editor with a file tree on the side, some vim bindings (of course there is a normal and an insert mode, and of course `:wq` works!) and a popup listing all the keys. At about 1,100 lines of F# it is small enough to read in one sitting, but big enough to show how an app is composed from parts: every pane has its own view, and the key bindings listed in the keymap popup are the same ones that drive the input handling, so the two can't drift apart.

![tuff-edit with a file tree on the left and Program.fs open in the editor pane on the right, with line numbers, the cursor on line 16 and a status bar at the bottom.](/images/tui-apps-with-spectretuff-and-elmish/tuff-edit.png)

![tuff-edit's key overview, a popup listing the key bindings grouped by editor, file tree, insert mode, commands and keys that work anywhere.](/images/tui-apps-with-spectretuff-and-elmish/tuff-edit-keymap.png)

### Tuigames

[Tuigames](https://github.com/EluciusFTW/tuigames) is a collection of small single-player terminal games behind one menu: tuisweeper (Minesweeper) and tui48 (2048).

The interesting part is not the games themselves, but how they are put together. Each game is an Elmish component with the usual `Model`, `Msg`, `init`, `update` and `view` (plus `subscriptions` and a `keyMap`), and tuisweeper and tui48 are each published as their own NuGet package: [EluciusFTW.Tuisweeper](https://www.nuget.org/packages/EluciusFTW.Tuisweeper) and [EluciusFTW.Tui48](https://www.nuget.org/packages/EluciusFTW.Tui48).

The tuigames app itself is just a thin host: a menu that shows whichever game you pick in full-screen. And since the games are packages, any other SpectreTuff.Elmish app can embed them the same way, for example as a pop-up game. That's the composability of the Elmish model at work: a whole app becomes just another component!

::: image-row
![tuisweeper on the Intermediate board after a lost game, with the mines revealed and the key hints in the footer.](/images/tui-apps-with-spectretuff-and-elmish/tuisweeper.png)
![tui48 on a 4x4 board with no moves left, showing the score, the best score and colored tiles.](/images/tui-apps-with-spectretuff-and-elmish/tui48.png)
:::

## Wrapping up

We've gone from a raw terminal and a double-buffered renderer, through composable widgets and an F#-flavoured API, to a full Elmish application loop, and finally to apps assembled from components that can be published and embedded in other apps.

This is where the two opinions meet: an opinionated wrapper underneath, and an opinionated architecture on top. There is one way to draw, one way to hold state, and one way to change it, and the decisions that are left are about your app.

_Spectre.Tui_ is still young, so expect SpectreTuff to move along with it. Additionally, we plan to add more _opinionated features_, for example:

- built-in styles, theming and other convenience features introduced in SpectreCoff
- more pre-composed widgets that are useful for building UIs

A big thank you to the Spectre maintainers for _Spectre.Console_ and _Spectre.Tui_, and to Sergey Tihon for organising the F# Advent Calendar once again. Happy holidays!
