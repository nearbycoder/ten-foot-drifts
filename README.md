# Ten Foot Drifts

It snowed for ninety days, and you have the only working snowplough.

![Maureen the snowplough bursting through a drift](press/card.jpg)

**[Play in the browser](https://nearbycoder.github.io/ten-foot-drifts/play/)** · [Website](https://nearbycoder.github.io/ten-foot-drifts/) · [Downloads](https://github.com/nearbycoder/ten-foot-drifts/releases/latest) for Windows, Mac (Apple silicon), Linux and Android

A 3D open-world incremental game with an ending. One whole county lies under the snow from the start: roads, car roofs, a phone box, a bandstand, a city. Drive, plough, and it comes back. Roads you open stay open, lights come on, people come out, and their traffic pays you. Then you bolt something bigger on the front.

## Controls

| | Keyboard and mouse | Gamepad | Touch |
| --- | --- | --- | --- |
| Drive and plough | WASD, arrows, or hold the mouse where you want to go | Left stick | Drag anywhere |
| Look round | Right mouse drag | Right stick | Two fingers |
| Run-up | Space (hold, let go) | A | Button |
| Flame bar | F | X | Button |
| Air horn | H | B | Button |
| Use, go into the depot | E | Y | Button |
| Flask of tea | T | D-pad up | Button |
| Map | M | Select | Button |
| Menu | Esc | Start | Button |

It saves by itself, on your own machine. Settings has export and import, text size, reduced motion, and a graphics lab where every effect can be switched off to see what it does.

## Building it

You need Unity 7000.0.0b2 with the Web, Android, Windows, Mac and Linux modules. On Linux:

```sh
tools/unity.sh Kit.EditorTools.Setup.Run     # pipelines, scene, import settings
tools/build.sh dev                           # quick Linux player
tools/build.sh all && tools/release.sh       # everything, packed
tools/balance/run.sh                         # the balance bot plays the whole game without a window
models/build.sh truck && tools/models.sh     # the bloodshot models
```

The rules of the game are plain C# without Unity in `unity/Assets/Core`. The picture is in `unity/Assets/Game` and `unity/Assets/Resources/Shaders`. Every model is written in Blood, in `models/`. Sound and music are written in Python, in `audio/`. `docs/DESIGN.md` says what it is all for.

MIT licence. Credits in [CREDITS.md](CREDITS.md).
