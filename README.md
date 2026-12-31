# Tub Jam

A small puzzle game for phones and tablets, made with Unity 6000.0.62f1 and URP.

A bathtub is full of rubber ducks. Tap a duck that has a free way to the front edge: it swims out and hops into the tray. Three ducks of one color burst into bubbles. The level is won when every duck is gone, and lost when seven ducks sit in the tray without a trio.

![Screens of the game](Docs/screens.jpg)

- 30 levels. Foam, buckets and ice arrive one after the other, each with its own first level.
- Three helpers: undo the last tap, shuffle the ducks, or catch a whole trio with the net.
- A lost level can go on for a few coins, and the game goes on exactly where it was left.

## Open it

Open the folder with Unity 6000.0.62f1, load `Assets/Scenes/Game.unity` and press Play. Use a portrait size such as 1080x2340 in the Game view.

## How it is built

`GameController` creates the round, hands it to the views and leads from home to level to result. There are no singletons: every part gets what it needs in the inspector and reports back with events.

| Folder in `Assets/Scripts` | What it does |
| --- | --- |
| `Rules` | The whole game without Unity: board, tray, match, foam, ice, buckets, helpers, solver. |
| `Data` | ScriptableObjects: levels, colors, motions, prices, lessons. |
| `Core` | Game flow, camera, helpers, hints. |
| `Gameplay` | Shows a round: ducks, tray, buckets, tub, effects. |
| `UI` | Home, bar, popups, buttons. |
| `Audio` | Sounds, music and vibration, all driven by events. |
| `Save` | One JSON file with a backup. |
| `Editor` | The level editor. |

The rules decide everything at the moment of the tap. `Round.Tap` returns the move, and the views play it. After that `BoardController.Refresh` compares the screen with the rules and plays the differences, so a fast player can tap on while a trio still bursts.

`ExitMap` runs one flood fill from the front edge and so knows for all ducks at once which of them are free. `Solver` is a depth first search that remembers which sets of ducks it has tried. It proves that every level can be won, finds the duck for a hint, and makes sure that a shuffle leaves a tub that can still be won.

## Levels

`Tools > Level Editor` paints levels. The Check button says whether a level can be won and how often a careless player wins it.

## Tests

`Window > General > Test Runner`

- Edit Mode: the rules, the helpers and every level.
- Play Mode: the real scene, played through its buttons, with damaged save files and an app that is put away. One test wins all 30 levels, another one taps at random with two fingers, and as soon as nothing moves the screen has to match the rules.

## Art and sound

All models, pictures, sounds, music and the font were made for this game.
