# Balance
`tools/balance/run.sh [careful|sloppy|idle|all|map|test] [-v] [Name=value ...]` plays the whole game without a window: the real `Rules`, the real `County`, the real `SnowField`. It drives like a lorry (turning circle, speed limit from the depth under the blade, getting cold, trips to the depot), buys from the wall, chooses who joins, posts the form and drives home. About five seconds a player. It fails if the ending is not reached, if there is ever nothing new to buy, find or open for four minutes, if a number is not a number, if the careful player is outside 2.5 to 4 hours, or if a line on the radio is over 150 characters. Any number can be tried without editing: `engine=60 engine.g=1.9 Heavy.2=20 SpringPush=4`. `SEED=3` and `PICKS=abab` (who joins at each thaw) vary the run.

## Three players
@@TABLE@@

The careful player clears 97 % of every place before its spring, the sloppy one stops at the 60 % that is needed and overshoots corners, the idle one parks somewhere warm for 75 seconds out of every 200. A person also reads, looks and gets lost: add a quarter.

## The rules behind the numbers
- **The first minute.** The first £12 come 2.2 times as fast, so the purse moves in the first second. The first thing to want is the big yellow blade at £40: it is seen on the lorry straight away. Everything else on the first wall costs £45 to £60, so the second trip has a choice.
- **A square metre** is worth 12p in the village, times the region (1, 2.6, 7, 19, 50), times 2.2 for every spring, more when deep. A finished road pays 80 % of its worth again.
- **Traffic** has its own table (3, 5, 9, 19, 50), richer at the start: the first roads have to be heard in the purse. About a third of the money comes by itself in the village and two thirds later. Ploughing is always worth more than waiting: the idle player needs longer.
- **Heavy snow** grows by region (0.62, 2.3, 34, 260, 1700 against the push of the lorry). Two things answer it: tune-ups (engine 27 % a level) and springs (3.8 times the push each).
- **A thaw takes the money and half of every tune-up, and gives more than it takes.** It used to take all tune-ups, and the bot showed the next place crawling at a quarter of the speed it had before: a punishment for the best moment in the game. Now the lorry comes out of the first trip to the depot as fast or faster, on snow that pays about twice as much.
- **Tune-ups cost 7 times as much after every spring**, bolt-on parts never go up. The whip-round after a thaw is 80 seconds of income: enough for a proper first visit.
- **The mystery is told by the road, not by the clock.** Each region has its lines, and they come out as its main road opens and its people are dug out. All 25 are heard before the machine, however fast you drive. (On a timer, the careful player heard ten of them and never found out who wrote the letter.)

## After a thaw
Metres per second in the next place's usual snow, and pounds for each second of ploughing, before the thaw and after the first visit to the depot:

@@THAW@@

## Is everything worth buying?
Each part was taken off the wall in turn and the careful and sloppy players played again, four times each. Minutes longer without it (runs differ by about two minutes on their own):

@@WORTH@@

Who joins you: every pair ends within ten minutes of its other half.
