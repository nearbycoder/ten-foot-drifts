# Balance
`tools/balance/run.sh [careful|sloppy|idle|all|map|test] [-v] [Name=value ...]` plays the whole game without a window: the real `Rules`, the real `County`, the real `SnowField`. It drives like a lorry (turning circle, speed limit from the depth under the blade, getting cold, trips to the depot), buys from the wall, chooses who joins, posts the form and drives home. About five seconds a player. It fails if the ending is not reached, if there is ever nothing new to buy, find or open for four minutes, if a number is not a number, if the careful player is outside 2.5 to 4 hours, or if a line on the radio is over 150 characters. Any number can be tried without editing: `engine=60 engine.g=1.9 Heavy.2=20 SpringPush=4`. `SEED=3` and `PICKS=abab` (who joins at each thaw) vary the run.

## Three players
| | Careful | Sloppy | Idle |
| --- | --- | --- | --- |
| Credits | 2:39:38 | 1:40:59 | 3:11:01 |
| First thing affordable | 32 s | 44 s | 122 s |
| Reaches the lake, pass, city, mountain | 0:10:15, 1:12:58, 1:41:03, 1:59:01 | 0:08:53, 0:48:09, 1:12:35, 1:20:45 | 0:19:00, 1:21:32, 2:09:01, 2:25:23 |
| Springs | 1:00:49, 1:33:53, 1:55:33, 2:25:02 | 0:41:46, 1:04:59, 1:16:45, 1:34:00 | 1:08:55, 1:52:39, 2:18:39, 2:57:38 |
| Longest wait with nothing new | 123 s | 88 s | 233 s |
| Mystery heard | 25 of 25 | 25 of 25 | 25 of 25 |
| Bought | 133 in 64 visits | 105 in 41 visits | 115 in 57 visits |
| Towed | 0 | 2 | 0 |
| Earned per act (share that came by itself) | £757 (35 %), £105k (65 %), £777k (57 %), £1.60m (58 %), £14.5m (34 %) | £715 (30 %), £48,684 (61 %), £504k (48 %), £763k (35 %), £6.29m (22 %) | £1,054 (49 %), £83,371 (75 %), £910k (69 %), £1.10m (53 %), £9.29m (35 %) |

These are the numbers of 1.0.1, one seed. The two waits over 150 seconds belong to the idle player, late in the city.

The careful player clears 97 % of every place before its spring, the sloppy one stops at the 60 % that is needed and overshoots corners, the idle one parks somewhere warm for 75 seconds out of every 200. Six seeds each, before 1.0.1 made finishing a road kinder: careful 2:34 to 2:43, sloppy 1:46 to 1:54, all passing. A person also reads, looks and gets lost, so expect longer; nobody has been timed yet.

## The rules behind the numbers
- **The first minute.** The first £12 come 2.2 times as fast, so the purse moves at once (the real game showed £9 after three seconds of driving). The first thing to want is the big yellow blade at £38: it is seen on the lorry straight away. Everything else on the first wall costs £45 to £60, so the second trip has a choice.
- **A square metre** is worth 12p in the village, times the region (1, 2.6, 7, 19, 50), times 2.2 for every spring, more when deep. A finished road pays 80 % of its worth again.
- **Traffic** has its own table (3, 5, 9, 19, 50), richer at the start: the first roads have to be heard in the purse. About a third of the money comes by itself in the village and two thirds later. Ploughing is always worth more than waiting: the idle player needs longer.
- **Heavy snow** grows by region (0.74, 3.1, 45, 400, 1150 against the push of the lorry). Two things answer it: tune-ups (engine 27 % a level) and springs (3.8 times the push each).
- **A thaw takes the money and half of every tune-up, and gives more than it takes.** It used to take all tune-ups, and the bot showed the next place crawling at half to a fifth of the speed it had before: a punishment for the best moment in the game. Now the lorry comes out of the first trip to the depot at about the speed she had, and earns 1.5 to 2 times as much for every second.
- **Tune-ups cost ten times as much after every spring**, bolt-on parts never go up. The whip-round after a thaw is 70 seconds of income: enough for a proper first visit.
- **The mystery is told by the road, not by the clock.** Each region has its lines, and they come out as its main road opens and its people are dug out. All 25 are heard before the machine, however fast you drive. (On a timer, the careful player heard ten of them and never found out who wrote the letter.)

## After a thaw
Metres per second in the next place's usual snow, and pounds for each second of ploughing, before the thaw and after the first visit to the depot (about 40 seconds later with the scene, 60 the first time):

- **careful**: 7.3 m/s £39/s -> 8.0 m/s £80/s; 6.0 m/s £399/s -> 6.7 m/s £721/s; 2.6 m/s £1,165/s -> 2.7 m/s £1,923/s; 3.3 m/s £9,890/s -> 4.3 m/s £20,822/s
- **sloppy**: 5.7 m/s £24/s -> 7.4 m/s £69/s; 4.4 m/s £263/s -> 6.2 m/s £588/s; 1.7 m/s £636/s -> 2.5 m/s £1,623/s; 2.6 m/s £6,367/s -> 3.8 m/s £18,083/s
- **idle**: 6.7 m/s £35/s -> 7.4 m/s £69/s; 6.0 m/s £399/s -> 6.3 m/s £676/s; 2.4 m/s £969/s -> 2.7 m/s £1,737/s; 2.6 m/s £6,367/s -> 3.8 m/s £18,083/s

## Is everything worth buying?
Each part was taken off the wall in turn and the careful and sloppy players played again, three times each, just before the last tuning. Minutes longer without it. Chance alone moves these by four or five minutes, so only the first group is proof:

- Clear: wing_r +23, engine +16, gearbox +15, wing_l +15, heater +9, blade_2 +7, rotary +6.
- Likely: blade_v +3, beet +2, edge +2, chains +2.

Everything else is lost in the noise, so the bot does not prove its worth. **Some need hands** the bot does not have (`boost`, `flame`, `probe`, `aerial`): people buy them for what they do. **Some pay money** (`roadfund`, `bunting`, `grit`, `gritbins`, `market`, `bus`, the drivers): time here is limited by ground more than by pounds, so the rest make up for one that is missing. **Two were weak for their price** and were strengthened after this was measured: ballast now pushes 12 % a level (was 8), and a taller board is also wider. The drivers (three times the pay) and the Snow Exchange (three quarters more) were strengthened just before it.

Who joins you: swapping one person of a pair moved the end by seven minutes at most (measured before the last tuning). The Skating Club used to pay for ice that had just melted; now it adds half again to all traffic.
