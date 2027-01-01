# Beat Saber Casino

A walk-in casino behind you in the Beat Saber menu. For PC Beat Saber **1.40.8**.

**[Download the latest version](https://github.com/iakuo/Beat-Saber-Casino/releases/latest)**

https://github.com/user-attachments/assets/8c710b17-81ba-48f0-9370-806a45d975ef

[Download the trailer in full quality](media/trailer.mp4?raw=true) (1080p60, 44 MB)

## Photos

![The door behind you in the menu](media/door.jpg)

| <img src="media/hall.jpg" alt="The casino hall"> | <img src="media/friends.jpg" alt="Players at the Bloq Bar"> |
| --- | --- |
| <img src="media/blackjack.jpg" alt="Blackjack"> | <img src="media/roulette.jpg" alt="Roulette"> |
| <img src="media/slots.jpg" alt="Slot machines"> | <img src="media/wheel_plinko.jpg" alt="Big Six wheel and plinko"> |
| <img src="media/bloqamole.jpg" alt="Bloq-A-Mole"> | <img src="media/avatar.jpg" alt="The dressing corner"> |
| <img src="media/derby.jpg" alt="Saber Derby"> | <img src="media/bar.jpg" alt="The Bloq Bar"> |
| <img src="media/hall_high.jpg" alt="The hall from above"> | <img src="media/coinrain.jpg" alt="Coin rain and party lights"> |

## Install

1. You need BSIPA, BeatSaberMarkupLanguage and SiraUtil (all in Mod Assistant / BSManager / Encore).
2. Download the zip from the [latest release](https://github.com/iakuo/Beat-Saber-Casino/releases/latest) and copy its `Plugins` folder into your Beat Saber folder.
3. Start the game and turn around.

To remove it, delete `Plugins/BeatGamesCasino.dll`. Your balance is in `UserData/BeatGamesCasino.wallet`.
That file is encrypted and signed: if it is edited, the mod ignores it and uses the last good backup.
Versions before 1.0.7 used a plain `.json` wallet, which is no longer read.

## Controls

| Do this | With |
| --- | --- |
| Go in or out | Point at the door and pull the trigger |
| Walk / turn | Left stick / right stick |
| Run | Press the left stick in (with Auto run on, pressing it walks) |
| Press buttons, place bets | Point and pull the trigger |
| Pick up and throw chips, dice, notes | Hold the trigger on them, let go to throw |

**Without a headset** (the game started with `fpfc`): F8 goes in and out, the mouse looks around, WASD or the arrow keys walk and Shift runs. Left click presses buttons and picks things up, let go to throw. Right click or E daps whoever is in front of you. In Bloq-A-Mole, hold left click and swipe along the arrows; Space swaps the color of your saber. 1 to 9 are emotes that others can see: wave, clap, point, cheer, dance, floss, shrug, facepalm and bow. Esc or P opens the pause menu.
A crosshair shows where you point and gets a gold ring on things you can click. It and the view bobbing each have a switch under DESKTOP in the pause menu.

**Your own avatar:** without a headset you see your Beat Saber avatar when you look down. In VR you can turn that on under GRAPHICS in the pause menu, it is off by default.

## Bloqs

Bloqs are the casino's currency (called Notes before 1.2.0; your balance carries over).

- 10,000 Bloqs arrive once per calendar day.
- Clearing a map pays 1 Bloq for every good cut, times your combo multiplier: 2x from a combo of 25, 4x from 75, 8x from 200. 8x is the most.
- Every miss, bad cut or bomb costs 10 Bloqs and drops you back to 1x. A sloppy clear can cost you Bloqs.
- Failing a map costs 100 Bloqs. You never go below zero. A wallet has no limit, and big amounts are shown short, like 2.5B or 10T. One bet can be up to 999,999,999,999,999.
- Modifiers that make a map easier pay less, and they stack:
  No Arrows and Zen Mode pay nothing; No Fail costs nothing unless you run out of energy, then the map pays nothing; Slower Song 50%; No Walls 75%; No Bombs 75%.
  Faster Song pays 125% and Super Fast Song 150%. Other harder modifiers pay the normal amount.
- Playing with at least one other person, in a game lobby or a Multiplayer+ room, pays 5% more. It is decided when the map starts.
- Quitting, restarting, practice mode and replays change nothing.
- With Counters+ installed, the "Casino Bloqs" counter shows what the map will pay, your multiplier and misses, and what each
  modifier adds or takes. Its color can be your left hand, right hand, white, gold or custom. If you fail, it drops to -100.

## Games

Blackjack, roulette, baccarat, craps, casino hold'em, three card poker, hi-lo, sic bo, three kinds of slot machine,
video poker, keno, Note Sweeper (mines, with a 24 bomb mode that pays x50), Crash, Big Six wheel, plinko, a derby, coin toss, three cups, dice duel and Bloq-A-Mole. There is also a note toss.

**Bloq-A-Mole:** 20 notes pop out of nine holes. Slice each one along its arrow with the saber of its color before it drops. Every note hides a prize from x0.07 to x5.00 of your bet,
and what you slice adds up. You start at x0.50, and about 5 good cuts win your bet back. A perfect round pays at least x2.00, x2.69 on average. Four bombs pop up too: slice one and the round ends with your whole bet lost.

**Crash and the party rocket** start at x0.50 and never blow before x1.00, which takes 2.5 seconds. You can cash out at any moment: below x1.00 you get part of your bet back.

**Play together** (the back left corner). The first to bet starts the round and others join before the countdown ends.
- **Winner takes all:** everyone adds to the pot, and the wheel picks one player to take it. The more you put in, the bigger your slice. 2 to 8 players.
- **Note race:** same stake for everyone, and the first note home takes the pot. 2 to 8 players.
- **Party rocket:** everyone rides one rocket and jumps off before it blows. The house pays, so you can also ride alone.

The pot games have no house edge, and drinks and happy hour don't count in them. If the player who started a round leaves before it begins, all bets come back.

Bets go as high as your balance. MAX bets everything you can.

Every game except Bloq-A-Mole and the two pot games has a house edge, as in a real casino. The slots pay back about 94 to 95% over time.

## The Bloq Bar

| Drink | Price | Lasts | Good | Bad |
| --- | --- | --- | --- | --- |
| 2X Luck | 5,000,000 | 10 games | Every game is played twice and you keep the better result | |
| High Roller | 2,500,000 | 8 games | Winnings +50% | Losing costs 20% extra |
| Safety Fizz | 1,000,000 | 10 games | 25% of lost bets back | Winnings -10% |
| Bomb Shot | 1,000 | 3 games | Winnings x3 | You get the worse of two results |
| Note Rush | 5,000 | 10 games | Move 50% faster | Winnings -5% |
| Black Coffee | 1,000 | | Ends every drink | Good ones too |

Buy the same drink again, or several at once, and it lasts longer: three 2X Lucks give you 30 games. The effect itself stays the same.
Different drinks add up, and good and bad luck cancel out. Luck does not affect craps, where you throw the dice yourself.

## Your avatar

In the dressing corner by the entrance you can change your Beat Saber avatar: hair, glasses, beard, eyes, mouth, gloves, clothes, skin and colors. SAVE writes it to the game, so it is your avatar everywhere.
WEAR THE GOLD TIE SUIT puts a black suit with a shiny gold tie on you. Only casino visitors see it, and your saved avatar stays as it is.

## While you play maps

Outside the casino nothing of the mod runs except the count of the Bloqs you earn (and the Counters+ counter, if you use it). The hall is built when you first walk in, and networking, voice chat and boards sleep until you are inside.
So outside the casino you are not shown as a visitor and your balance is not shared.

## Restroom

Through the door on the right hand wall, near the bar. The mirror shows your own Beat Saber avatar, if you made one. The party items on the counter bend your view for 45 seconds and each has a small drawback, like walking slower.
They can cause motion sickness: you get a warning first, SOBER UP ends them, and "Party item view effects" turns the view part off. They never touch your Bloqs.

People say there is more than one secret in the casino.

## Daily limit

Set it in the mod settings or on the info desk. Once you have bet that much in a day, betting locks until tomorrow.
Lowering it counts right away. After you have started gambling, raising it or turning it off waits until tomorrow.

## Settings

Press your pause button inside the casino for a menu with every setting. They are also in the game's mod settings, and some are on the info desk: walk-in animation (off gives a quick fade), drain spin (off fades too),
snap or smooth turning, smooth turning speed, comfort vignette, walking speed, ambience and effects volume,
seeing other players, and the open casino lobby (mod settings and the Most Bloqs board).
In the mod settings only: Beat Saber avatars, Discord status (needs bsrpc or DiscordCore) and the counter options.

**Graphics:** shadows, deeper lighting, volumetric light beams, fog and Beat Saber extras each have their own switch under GRAPHICS. They all start off, because they cost performance.

**Music:** the casino plays songs from the maps you have installed. Under MUSIC you can turn it off, set the volume, shuffle, pause and skip. Your menu music is only
muted while casino music plays, and comes back when you leave. Only you hear your songs.

**Counters+ counter:** "Casino Bloqs" can be moved to any layer, flat ones too.

The casino's red and blue follow your note colors when you override the default colors in the game's color settings.

## Multiplayer

Everyone needs the casino mod. Players without it are unaffected.

**Same version only:** you only meet players on the same version of the mod (1.11.0 to 1.11.3 can meet each other). Each version has its own open lobbies and lobby list, and in the game's own
lobbies and Multiplayer+ rooms, other versions don't see each other in the casino. 1.6.0 also can't meet anything older. If someone is missing, compare versions first.

| Where you meet | Avatars, names, Bloqs | Each other's games |
| --- | --- | --- |
| Open casino lobby | Yes | Yes |
| The game's own multiplayer lobbies | Yes | Yes |
| Multiplayer+ rooms that share movement | Yes | No, use the open lobby for that |

**Open casino lobby:** on by default. To stay out of it, press "Leave open lobby" on the Most Bloqs board just inside the door, or turn it off in the mod settings.
You join whenever you are in the casino and leave when you walk out, with no maps to play together. Up to 10 people per lobby.
It is public: anyone with the mod can join, and they see your Steam name, avatar and Bloqs. It uses Steam's relays, so
IP addresses are not shared. People you have blocked on Steam are left out. It needs the Steam version of the game.

**Lobby browser:** the Casino Lobbies board by the entrance lists every open lobby and how full it is. Press JOIN to go there, or OPEN MY OWN.
If you pick nothing, you land in the busiest lobby with room. New lobbies are named after your Steam name, so others can see that in the list.

**Play maps together:** press the button on the Casino Lobbies board. You walk out, a Multiplayer+ room opens, and everyone in your casino lobby gets
a card with JOIN and NOT NOW. Whoever joins walks out and enters your room. It needs the Multiplayer+ mod on both sides.

**Global leaderboard:** on from the first time you enter the casino. To leave, press "Leave global board" on the Richest In The World board, or turn it off in the mod settings. There is no server
and no account. Your game keeps the newest score of every player it has met or heard about, in `UserData/BeatGamesCasino.board`, and passes the list on
through the open lobbies. So the board fills up as people meet, and it can be out of date or incomplete. It shares your Steam name, Steam ID and Bloqs.
Leaving spreads a note that removes you. Entries older than 60 days drop out. Scores come from each player's own game, so a modified game could fake its own.
The top three wear gold, silver and bronze crowns in the open lobby, in place of the red one.

**Admins:** two casino admins, recognised by Steam ID, get an extra admin page in the pause menu. In the open lobby they can give Bloqs to
everyone, one player or themselves, take Bloqs from one player (never below zero), and start free drinks, happy hour (double winnings), coin rain (250 Bloqs a coin, 20,000 in all), low gravity, party lights and SPIN. A spun player whirls around for 6 seconds for everyone else, while their own view stays still. RESET BLOQS (press twice) sets everyone, one player or themselves back to 10,000 Bloqs. Resetting everyone drops a bomb into the hall, which everyone in the lobby sees and hears.

**Tables** seat four at once. Everyone has their own controls, bets and cards, and plays the house on their own.
Slots and other machines are for one player at a time, and others can watch. Only one slot machine can be on AUTO at a time: turning it on at another one stops the first.

Hit the note toss man with a note and he falls the way you threw it: harder throws knock him further. Then he gets back up. Everyone in the lobby sees it.

Players appear as their Beat Saber avatar if they made one. Things thrown in the lounge, note toss scores and note colors are shared too.

**Other players' panels:** you see the control panel of whoever is playing. A one-player machine is locked while someone uses it, until 8 seconds after their last press or 2 seconds after they walk away. At shared tables everyone has their own panel, and only yours can be pressed.

**Daps:** hit another player's hand with yours, fast enough, and you both get a clap, a burst of sparks in their saber colors and a controller buzz. People nearby see and hear it too.

**Voice chat** is off until you turn it on, in the mod settings or on the info desk. Pick your microphone and output device in the mod settings.
Voices come from where people stand and fade out by 16 m. Your microphone is only open while voice chat is on, you are inside the casino and
you are not muted, and it only sends while you speak. In the open lobby, strangers nearby can hear you. Mute anyone on the Most Bloqs board.
It works in the open casino lobby and the game's own lobbies, not in Multiplayer+ rooms.

**Most Bloqs** ranks everyone in your lobby.
Whoever has the most in your lobby wears a red crown.
Balances are reported by each player's own game, so the board is for fun and can't rule out cheating.

In Multiplayer+ rooms your balance is carried in the last digits of your own position (under a third of a millimetre), as
Multiplayer+ has no other way to pass it on. Members without the casino mod won't see you while you are inside.
Turn off "See other players" to share nothing anywhere.

## Credits

- Contributors: [iakuo](https://github.com/iakuo), [Darken6088](https://github.com/Darken6088)
- Casino ambience: ["Amsterdam casino"](https://commons.wikimedia.org/wiki/File:Amsterdam_casino_-_SoundCloud_-_Dirk-Jan_Hanegraaff.ogg)
  by Dirk-Jan Hanegraaff, [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/). Trimmed, looped and level-adjusted.
- Other ambience, all CC0 from OpenGameArt: ["Crickets Ambient Noise"](https://opengameart.org/content/crickets-ambient-noise-loopable) by Wolfgang_,
  ["wind whoosh loop"](https://opengameart.org/content/wind-whoosh-loop) by SketchMan3 and ["Loopable Dungeon Ambience"](https://opengameart.org/content/loopable-dungeon-ambience) by JaggedStone
- Slot machine coins, clunks and distant machines: ["WWS PokerMacine"](https://commons.wikimedia.org/wiki/File:WWS_PokerMacine.ogg) by Work With Sounds / Werstas,
  recorded by Sami Laaksonen, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Cut, cleaned and mixed with other sounds.
- Cards, chips, dice, doors, footsteps, coins: Kenney "Casino Audio" and "50 RPG Sound Effects" (CC0).
- Roulette spin and wheel clicks: made for this mod from the Kenney dice and chip sounds.
- Other machine sounds, models, textures and code were made for this mod.
- Trailer music: "$100 Bills" by Jaroslav Beck. It is only in the trailer, not in the mod.

## Licenses

Includes open source code, see THIRD-PARTY-LICENSES.txt.

## Building

Needs the .NET SDK and Beat Saber 1.40.8 with BSIPA, BSML and SiraUtil. No game files are in this repository:

    dotnet build BeatGamesCasino.csproj -c Release -p:BeatSaberDir="C:\path\to\Beat Saber"

The mod ends up in `build/plugin`. `build/bundle/casino` holds the shaders, sounds and textures, built from `unity/` with Unity 2022.3.22f1. `(cd tests && dotnet run -c Release)` runs the unit tests.

The key that seals wallets is not in this repository. Your own build uses the stand-in from `tools/Private.default.cs`, so it can't open a wallet made by the released mod, and the released mod can't open yours. Keep a copy of `UserData/BeatGamesCasino.wallet` before you try one.


**Made with AI and extensively tested to make sure there was no bugs and things worked as intended**
