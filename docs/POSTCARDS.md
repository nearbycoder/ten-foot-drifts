# Postcards
Camera poses that show the county at its best, for the site, the trailer and the graphics proofs. All were looked at in the real player (1280 x 720). Lines are ready for `tools/shot.sh`:

`NOBUILD=1 tools/shot.sh cards "play; hud off; wait 1; <state>; pose <x y z yaw pitch fov>; wait .5; shot name"`

The light follows the truck, so the state puts her in the right region first. **Frozen** = `at`, `mood`, `wait 1`. **Open** = `openregion r` before that. **Thawed** = `openregion r; thaw r` before that. (T) = good enough for a title or the top of the site.

## Little Mither: `at 300 113 90; mood 0; wait 1`
| Name | State | Pose |
| --- | --- | --- |
| Out of the depot (T) | frozen, after `drive 90 3` | `pose 262 23.6 116.5 -108 -2 50` |
| Maureen from behind, the first lane (T) | frozen, `at 241.5 112 90; drive 90 3; drive 80 3; follow` | the game's own camera |
| Depot Lane | open | `pose 275 25 111 74 3 60` |
| St Agnes over the green (T) | open | `pose 420 45 130 -60 18 55` |
| St Agnes, head on | frozen | `pose 372 28 150 90 -3 60` |
| The green in spring (T) | thawed | `pose 340 40 110 0 25 60` |
| St Agnes in spring | thawed | `pose 420 45 130 -60 22 60` |
| The school | frozen | `pose 446 27 208 0 0 60` |

## Spoon Mere: `at 600 303 90; mood 1; wait 1`
| Name | State | Pose |
| --- | --- | --- |
| The island and the viaduct (T) | frozen | `pose 560 17.5 350 40 2 50` |
| Skaters and the city beyond | open | `pose 603 16.5 326 -8 0 55` |
| The hot spring | frozen | `pose 780 31 436 -50 16 55` |
| Under the city: the viaduct | frozen | `pose 700 52 520 -55 5 60` |
| The mere with its floes (T) | thawed | `pose 600 22 306 -10 3 60` |
| The mere from above | thawed | `pose 520 30 440 130 12 60` |

## The Elbow: `at 330 705 90; mood 2; wait 1`
| Name | State | Pose |
| --- | --- | --- |
| The Hotel Elbow | frozen | `pose 236 109 684 2 0 60` |
| The 8.14, lit (T) | open | `pose 352 97 700 62 0 55` |
| The 8.14 under the crags | open 2 and thawed 2, `at 312 683 90` | `pose 370 108 684 -10 5 60` |
| Elbow Tunnel | open 2 and thawed 2, `at 312 683 90` | `pose 330 98 704 -70 -2 60` |
| Long shadows on the hairpins | frozen | `pose 420 95 650 -45 15 60` |
| The hairpins, green | thawed | `pose 200 130 480 20 30 60` |
| The chair lift | frozen | `pose 200 104 622 -28 -2 55` |

## Great Mither: `at 690 702 90; mood 3; wait 1`
| Name | State | Pose |
| --- | --- | --- |
| The clock over the snow (T) | frozen | `pose 666 74 704 62 -4 60` |
| Up to its chimneys | frozen | `pose 604 92 846 132 12 55` |
| Great Mither station, drowned | frozen | `pose 762 75 797 0 -5 60` |
| Everybody's lights on (T) | open | `pose 625 88 662 40 12 60` |
| The station again (T) | thawed | `pose 762 63 802 0 -8 65` |
| The square, tea and sympathy | thawed, `at 700 712 90` | `pose 690 62 715 60 -8 60` |
| The Regal | thawed | `pose 735 62.5 702 -100 -3 60` |
| Market Street and the clock | thawed | `pose 680 62 790 180 -3 60` |

The two station pictures make a before and after of the pack going down: the same building, nine metres apart.

## Mount Dither: `at 462 944 20; mood 4; wait 1`
| Name | State | Pose |
| --- | --- | --- |
| The weather station in the blizzard (T) | frozen | `pose 478 153 932 1 -4 55` |
| Nearly there | frozen | `pose 440 152 924 40 -1 55` |
| Do you have an appointment (T) | open | `pose 478 153 932 1 -4 55` |
| After the snow | thawed, `at 460 940 0` | `pose 480 154 936 0 -4 60` |
