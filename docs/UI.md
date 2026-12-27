# MitCue's interface

MitCue's windows follow the author's design system, the **Unified UI spec**: one set of spacings, text styles, colours
and components for everything. The spec is written for web pages. This page says how `src/MitCue/UI/Kit` draws it with
ImGui, and what MitCue adds where the spec has no answer. How the windows behave is in [PLUGIN.md](PLUGIN.md).

- [The kit](#the-kit)
- [Tokens](#tokens)
- [How the windows use the spec](#how-the-windows-use-the-spec)
- [What MitCue adds](#what-mitcue-adds)
- [Rules for changes](#rules-for-changes)

## The kit

| File | What is in it |
|---|---|
| `Tokens.cs` | Spacing, radii, sizes, window classes and the two palettes. No ImGui |
| `UiFonts.cs` | The text styles and their fonts |
| `Icons.cs` | The spec's outline icons, drawn as lines from their SVG paths |
| `Ui.cs` | Theme (pushed in `PreDraw`, popped in `PostDraw`), scaling, layout, text and the Escape key |
| `Ui.Controls.cs` | Buttons, links, switches, checkboxes, fields, menus and sliders |
| `Ui.Blocks.cs` | Cards, statuses, banners, tabs, steps, navigation, pages and dialogs |
| `Ui.Tables.cs` | Table header and rows |

A window never uses ImGui's own widgets or colours, only `plugin.Ui`. These come from ImGui itself, coloured by the theme:
the title bar, the scroll bars, the text boxes behind `Input` and `TextArea`, the number field, and the box in which a
slider's number is typed.

Dalamud draws its title-bar menu (pin, click-through, opacity) after a window's own content, still inside the theme and
with ImGui's widgets. So a window ends its `Draw` with `Ui.EndTheme`, which gives those widgets edges and distances.

`Ui.S(pixels)` turns the spec's pixels into screen pixels with Dalamud's global scale. ImGui's item spacing is 0 in
MitCue's windows, so every distance is a `Gap`, a `Row` gap or a component's own padding, and comes from `Space`.

## Tokens

| Token | Values |
|---|---|
| Spacing | 4, 8, 12, 16, 24, 32, 48, 64 |
| Radius | 4 checkboxes and tracks, 8 controls and banners, 16 cards, dialogs and windows; statuses are fully round |
| Controls | 44 high; 32 in tables and toolbars |
| Widths | 1280 page content, 640 forms and running text, 480 dialogs |

| Text style | Size / line | Weight | Used for |
|---|---|---|---|
| Title1 | 28 / 36 | 600 | The page's title |
| Title2 | 22 / 28 | 600 | Section and dialog titles |
| Headline | 17 / 24 | 600 | Card titles |
| Body | 17 / 24 | 400 | Running text, field text |
| Label | 15 / 20 | 600 | Buttons, field labels, table headers, the overlay's action names |
| Subhead | 15 / 20 | 400 | Table cells, supporting text |
| Caption | 13 / 20 | 400 | Hints, errors, statuses |
| CaptionStrong | 13 / 20 | 600 | The name of the page you are on, in the rail and the bottom bar |

The font is Segoe UI, read from the player's Windows fonts folder. Dalamud's Noto Sans fills in Japanese, and replaces
Segoe UI where it is missing (Wine, macOS). Titles, headlines and CaptionStrong are only built with Latin characters,
which keeps the font texture small, so they never show names from a sheet or the game.

**Colours.** `Palette.Light` and `Palette.Dark` are the spec's two themes. MitCue picks the one that fits the player's
Dalamud style: light when that style's window background is light. The overlay always has the dark one when its
background opacity is below 0.5. Text has a contrast of at least 4.5:1 and the edges of controls 3:1; `UiKitTests`
checks both. A state is never shown by colour alone: each has a word or an icon.

**Window classes** go by the window's own width at 100% scale, as the spec's go by the page's:

| Class | From | Margin | Settings navigation | Layout |
|---|---|---|---|---|
| Compact | | 16 | Bar at the bottom | One column |
| Medium | 600 | 24 | Rail, 80 wide | One column |
| Expanded | 840 | 32 | Rail | Section title beside its fields (4 and 8 columns), two panes in the review |
| Large | 1200 | 32 | Sidebar, 256 wide | The same |

## How the windows use the spec

| Window | Pattern |
|---|---|
| Settings: General, Overlay | FormPage. Changes apply at once, so there is no Save button |
| Settings: Plans | ListPage: the active plans as a table, all plans as a list, then the share-code form |
| Settings: Debug | A page with a row of buttons and the report |
| Import: Source, Options, Save | FormPage. The breadcrumb shows the four steps; the main action is in a bar at the bottom |
| Import: Review | DetailPage: the entries as a table (8 columns), and the form of the selected one (4), with 32 high controls and 16 between fields so that it needs little scrolling. In a narrow or low window they stand below each other, and choosing an entry scrolls to its form |
| Overlay | One card. The player's row to press now is filled with the accent, with the text colour of a filled button; ends and warnings are statuses |

Each view has at most one filled button. Destructive actions ask first in a dialog whose title is the question, whose
buttons repeat the verb. Escape cancels it, and leaves the window open. With a controller, the safe answer is the one
chosen at first. Status messages from the plugin are banners with a tone:
neutral, information, success, warning or danger.

## What MitCue adds

The spec has no component for these, so they are built from its tokens:

- **Slider:** the spec's progress track (8 high) with a round 20 handle, the label and value above it. Ctrl+click types a
  number.
- **Number field:** a field that is dragged sideways or typed into, for the seconds in the review.
- **Menu:** a select's list is a card with options as high as the select (44 or 32), a check on the chosen one and group
  names. The mechanic and action menus have a search field. Menus may hold checkboxes when several options can be on.
- **Tooltip:** a small card. It repeats a text that did not fit, names an icon button, says why a button is off, or gives
  details that are not needed to go on: what a field does (behind an "i" icon), a plan's source and columns, a mechanic's
  other names, an entry's problems. Nothing the player must know stands only there.
- **Action bar:** the main action of a step, always visible under the scrolling page.
- **Overlay size and opacity:** the overlay is drawn at the player's scale (fonts are built at that size, not stretched) and
  its background fades with the opacity setting; its texts and statuses do not.
- **Focus:** a text field in use has the spec's 2 pixel accent outline. Other controls show the ring when the player
  goes through them with a controller; Dalamud leaves ImGui's keyboard navigation off, and Tab goes from one field or
  slider to the next.

Not possible in ImGui: text the player can select anywhere (the debug report has a button that copies it), screen readers,
and system settings such as forced colours. Dalamud's reduced motion setting is followed.

## Rules for changes

- Distances, colours and text sizes come from `Tokens.cs` and `UiFonts.cs`. Only what belongs to one layout is a number in a
  window: a table's column widths, the height of a text box.
- A new component goes into the kit, not into a window, once a second place needs it.
- Texts from sheets, plans or the game use `Body`, `Label`, `Subhead` or `Caption`.
- Give a long text a width: `TextAt` shortens it with "…" and shows the whole text on hover.
- Check a changed page at 100% and 150% scale, in a small window, and with a light Dalamud style (`/xlsettings` > Look & Feel).
