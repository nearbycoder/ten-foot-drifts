# Tests

What was run on 29 December 2026, on Linux (OpenGL, AMD graphics), with the development player. No real save was touched: the save tests ran in a temporary folder.

## New game to credits, on its own

The autopilot plays by the same rules as everybody else: same prices, same heat, same snow. Where it had help, the table says so.

| Run | Truck | Game time | Real time | Errors | Roads | Places | Thaws | Freed |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `-autofast 64 -autoquit 1` | simplified, slides along walls | 0:21:13 | 26 s | 0 | 166 of 173 | 102 of 111 | 4 | 0 |
| `-auto 64 -autoquit 1` | the real one | 3:00:01 | 174 s | 0 | 166 of 173 | 102 of 111 | 4 | 12 |

Both reached `AUTO DONE`, after the machine was given the form.

- "Freed" is how often the autopilot was stuck and was put right by the test, which a player cannot do. In the honest run that was 12 times, and once more it gave up on Moira's car at 74 % and the test cleared the rest. So this run proves that the game can be finished without an error. It does not prove that a real truck never gets stuck.
- The seven roads and nine places left over are optional. They were not tested here.
- Both runs used current C# put into a slightly older player. The fast one is the final code; the honest one ran before two last changes to the light and snow in the machine room. At `-auto 16` the same honest run should take about eleven minutes; that is worked out, not timed.
- Not run: the web build with `?auto=8`, Windows, macOS, Android.

## Saves

`16 of 16`. No exception in any of them.

| Case | What happened |
| --- | --- |
| New game, drive, quit | saved |
| Load it again | same money and place |
| File cut off half way | last good copy |
| File full of rubbish | last good copy |
| Empty file | last good copy |
| File gone, copy still there | last good copy |
| One flipped byte | last good copy |
| File and copy both ruined | new game, damaged file kept as `.bad` |
| Snow data cut in half | money kept, open roads still open |
| Version 0, most keys missing | what is there is used |
| From a later version | new game, file kept as `.newer` |
| Clock went back five days | nothing lost, nothing gained |
| Away for nine hours | £5,001 became £36,110 |
| Away for a week | £46,473, the twelve hour limit |
| Saved in 1970 | nothing breaks |
| Killed while playing | at most twelve seconds lost |

These found one real fault: time away never paid, because the save never recorded when it was made. Fixed.

## The big moments

Looked at as pictures from the development player, not as a film with sound.

| Moment | State |
| --- | --- |
| Village thaw, pass thaw, avalanche | good |
| City thaw | restaged: the snow sinks past the statue and the shops, then the camera rises over the square |
| Lake thaw | good; the truck used to end up standing on water. It now goes to the shore, but that has not been looked at again |
| Picking up the Notice | the sheet is held up to the camera; a lamp post stands behind it |
| The machine | it no longer snows indoors, and its lamp is half as bright: the dials were burnt out |
| Snow standing still, then the sky clearing | good |
| Drive home, lanterns, credits signs, parking | good, no camera inside anything in the pictures taken |
| Credits card | good; a money message can peep out behind its top edge |
| One more day | the button is there; what follows was not looked at |

