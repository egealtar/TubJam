# Tub Jam

A puzzle game for phones and tablets, made with Unity 6000.0.62f1 (URP).

A bathtub is full of rubber ducks. Tap a duck with a free path to the front edge and it swims out onto the tray. Three ducks of one color clear. Empty the tub to win the level. Seven ducks on the tray without a match lose it.

![Screens of the game](Docs/screens.jpg)

- 30 levels with three obstacles (foam, buckets, ice), introduced one at a time
- Three helpers: undo, shuffle, and a net that takes three ducks of one color
- A lost level can be continued for coins

## Getting started

Open the folder with Unity 6000.0.62f1, load `Assets/Scenes/Game.unity` and press Play. The game is portrait only, for example 1080x2340 in the Game view.

## Structure

`GameController` creates a round, passes it to the views and handles the flow from the home screen to a level and its result. References are assigned in the inspector and systems report back through events. There are no singletons.

| Folder in `Assets/Scripts` | Content |
| --- | --- |
| `Rules` | Game logic: board, tray, matches, obstacles, helpers, solver |
| `Data` | ScriptableObjects: levels, colors, motions, prices, lessons |
| `Core` | Game flow, camera, helpers, hints, input |
| `Gameplay` | Views of a round: ducks, tray, buckets, tub, effects |
| `UI` | Home screen, HUD, popups, buttons |
| `Audio` | Sound, music and haptics, driven by events |
| `Save` | One JSON file with a backup |
| `Editor` | Level editor |

`Rules` is an assembly without Unity references. `Round.Tap` resolves a move completely and returns it, and the views animate the result afterwards. `BoardController.Refresh` compares the views with the round and plays the differences, so the game accepts taps while earlier animations are still running.

`ExitMap` finds all ducks with a free path in one breadth first search from the front edge. `Solver` is a depth first search with a visited set (Zobrist hashing). It verifies that every level can be won, picks the duck for a hint, and makes sure that a shuffled tub is still solvable.

## Level editor

`Tools > Level Editor`. "Check" runs the solver and a bot that makes mistakes, and shows whether the level can be won and how often the bot wins it.

## Tests

`Window > General > Test Runner`

- Edit Mode: rules, helpers and all levels.
- Play Mode: the real scene, driven through its buttons, including damaged save files and pausing the app. One test wins all 30 levels. Another one taps at random with two fingers and compares the screen with the rules whenever nothing moves.

## Assets

Models, textures, sounds, music and the font were made for this project.
