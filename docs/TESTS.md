# Tests

What was run on 29 December 2026, on one Linux computer (AMD graphics, Chrome). What was not run is at the end.

## New game to credits, on its own

The autopilot plays by the same rules as everybody else: same prices, same heat, same snow. In the fast runs the truck slides along walls and does not get stuck. In the honest runs it is the real truck, and "helped" counts how often the test had to lift it out, which a player does with "Radio for a tow".

| Build | Truck | Game time | Errors | Roads | Places | Thaws | Helped |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Linux 1.0.1, release | fast | 0:21:08 | 0 | 166 of 173 | 102 of 111 | 4 | 0 |
| Browser 1.0.1, release | fast | 0:20:55 | 0 | 166 of 173 | 102 of 111 | 4 | 0 |
| Linux 1.0.1, development player | the real one | 2:15:24 | 0 | 166 of 173 | 102 of 111 | 4 | 8 |
| Linux 1.0.1, development player, again | the real one | 2:19:41 | 0 | 167 of 173 | 102 of 111 | 4 | 3, and 2 tows |

- Seven roads and nine places are left over in every run. They are optional, and nothing here tested them.
- One honest run of an earlier 1.0.1 never finished. Spoon Mere had thawed, and the autopilot tried to drive straight across the water to the avalanche. The truck does stop at the shore, as it should. The autopilot now goes round.

## The browser game, played with every kind of input

Before the release, from a local server. 0 console errors in every one of them.

| Input | Window | Pictures a second | Result |
| --- | --- | --- | --- |
| Keyboard | 1440 x 900 | 60 | Enter starts, W and S plough and back up |
| Mouse | 1366 x 768 | 59 | drives; after a reload the money and the cleared snow were still there |
| Gamepad (simulated) | 1280 x 720 | 59 | starts, drives, hints name the stick |
| Touch (emulated), upright | 360 x 800 | 58 | thumb stick works, radio is clear of the truck |
| Touch (emulated), on its side | 844 x 390 | 56 | thumb stick works; the stick can cover part of the job card |

After the release, on the live page: the autopilot reached the credits in 0:20:56 with 0 errors at 56 pictures a second. Mouse with a reload, the simulated gamepad and both phone sizes were played again: 59 to 60 pictures a second, 0 console errors. The website was opened at 360, 768, 1440 and 2560 pixels wide: 0 errors, and all 19 links work.

## Balance

`docs/BALANCE.md` has the bot and the numbers. With the 1.0.1 rules: careful 2:39:38, sloppy 1:40:59, idle 3:11:01. All three reach the ending.

## People who had never seen it

- **A fresh player with only the live page** (an AI agent, not a person) understood the verb at once and wanted the next blade. It took 105 seconds to open the first road and thought others would give up before that. That road is now quicker, the arrow points at the strip that was missed, and roads in one street are numbered.
- **Three hostile art reviews** (also AI agents): 6.5, then 6.8, then 7.0 out of 10. The worst faults of the last one were fixed afterwards: the blower that threw a glass pipe, sheets that cut holes in the powder, cut walls in steps. No fourth review was held, so there is no score for the released version.

## The twelve techniques

Each has a pair of pictures in `docs/graphics`, on and off, taken from the development player of this version. Every pair differs, by 1.8 to 10.7 percent of the picture.

## Downloads

- All four files and `SHA256SUMS.txt` were made by `tools/release.sh`, and every zip was tested after packing.
- After the release all four were downloaded again and matched their checksums. The downloaded Linux zip was unpacked and played to the credits by the autopilot, 0 errors.
- macOS: Apple silicon, signed ad hoc. Android: signed (v2), 64-bit, aligned for 16 KB pages.
- Repository, downloads and website were searched for home folders, email addresses, keys and tokens: clean, apart from the authors named inside Unity's own libraries.

## Saves

Run with the development player, on 1.0.0. The save code has not changed since.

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

## The phone half of the web build

Rebuilt after 1.0.1; the release files did not change. The phone half used to keep four of its six packed textures in the computers' format (DXT5), which a phone has to unpack to four bytes a pixel.

| | Before | Now |
| --- | --- | --- |
| Textures in ASTC, phone half | 2 of 6 (the two arrays) | 6 of 6 |
| Packed textures held while playing, phone half | 4.74 MB ASTC and 2.00 MB DXT5 | 5.63 MB ASTC |
| Phone pack, compressed / unpacked | 45.49 / 58.84 MB | 44.82 / 58.13 MB |
| Desktop pack, compressed / unpacked | 50.56 / 64.25 MB | 50.54 / 64.23 MB |

- The desktop half has DXT5 back on all six, its unpacked contents match the old ones in a sampled comparison, and posed pictures differ by no more than the falling snow.
- The graphics chip here cannot read ASTC. The phone half was looked at through the Radeon driver's own unpacking (`vk_require_astc=true`) and through SwiftShader, not on a phone.
- With `vk_require_astc=true` distant walls and trees get pink specks. That is the driver: it spoils the 8 x 8 level of texture arrays. SwiftShader and Unity's own unpacking of the same file show none.

## Not tested

- Windows and macOS: the files were checked, but the game was never started there.
- Android: signed, 64-bit and aligned for 16 KB pages, but never installed on a phone.
- Touch was tested as emulation in Chrome, not on a real phone. No other browser was tried.
- The gamepad was a simulated one.
- No person has played it from start to finish. Three hours of play were only ever done by the autopilot and the balance bot.
- The seven optional roads and nine optional places.
