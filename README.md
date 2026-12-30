# Mutant Solitaire

A solitaire RPG for Android. Play cards one rank higher or lower,
build chains, gather energy, and use skills to defeat your enemies.

Your heroes are mutants. So are the everyday people who annoy them:
the queue-jumper, the landlord, the traffic officer.

<img src="docs/gameplay.gif" width="300" alt="A whole fight against the Queue Jumper, a giraffe who cries when you win">

This is a playable prototype with a working title: 2 heroes, 2 elements, 5 enemies, 18 skills, 6 items, a shop, in English and Turkish. Built with Unity 6.7 and C#.

## How it plays

- **The enemy's cards are the board.** Clear them to win the fight. Win five fights in a row to win the run.
- **Cards generate energy.** Each card provides one of four energy types: sword, staff, potion or mask. Skills consume this energy.
- **Long chains charge elemental abilities.** Every fourth card adds a charge, up to three. The player decides when to use them.
- **Drawing a card is the price.** It ends the chain, and the enemy plays a card from its own deck.
- **Between fights** there is a shop with skills and items, for this run only.

## What testing changed

I first tried the rules as a small web page on a phone. Since then, I have tested every playable build on my phone before merging it. Here are some design decisions informed by that testing.

| Before | Now | Why |
|---|---|---|
| The element activated automatically in the middle of a chain | It is a button that stores up to three charges | Chains are never interrupted, and the player chooses between saving charges and using them now |
| Speech bubbles described the enemy's actions | The enemy draws from its own deck and reveals its card | Both sides play with cards, and every enemy action appears in the same place |
| A locked column was only a penalty | A key appears on another column and opens the lock | The player can respond to the lock. Only one column is locked at a time |
| Energy had no limit | Each type is capped at 10, displayed as current/capacity (e.g. 7/10) | Saving energy for one big turn made the hardest moments too easy |
| The rogue's card swap was final | It can be undone until the next card is taken or drawn | Players can try an idea without being punished for it |
| Healing used a heart icon | It uses a smiling flask | The heart also represented health, so one icon had two meanings |
| Electricity changed cards to match the current card | The changed cards form a sequence | Simulated runs showed that three charges were far too weak: after one card was taken, the others no longer matched |

One thing stayed the same: the enemy's next card is hidden. I tested both versions, and not knowing was more fun.

## How it is made

The short version. The long one is in [How it works](docs/how-it-works.md).

- **The rules know nothing about Unity.** They are plain C#, so a bot can play thousands of runs in a few seconds and report the win rate of every hero.
- **The rules are always ahead of the screen.** A command changes the fight at once and leaves a list of events. The screen has its own copy of the fight and moves on one event at a time, so animations can never break a rule.
- **All original artwork and sound effects are generated with code.** Small scripts draw the game's visuals as vectors and generate sounds from formulas. No purchased artwork or recorded sound effects.
- **Screens are built in code, not in the editor.** The tests can open the screens and verify that the text fits in both languages.

Three files to start with:

1. [Fight.cs](Game/Assets/_Project/Code/Core/Fight.cs): the rules of a fight
2. [ShownFight.cs](Game/Assets/_Project/Code/Core/ShownFight.cs): the copy that the player sees
3. [Director.cs](Game/Assets/_Project/Code/Runtime/Table/Director.cs): turns events into movement

## Performance

Tested on a Redmi Note 8 Pro (2019), in an Android development build. A bot played whole runs for 20 minutes, with random taps in the menus. [How it was measured](docs/how-it-works.md#how-it-was-measured).

- 60.0 FPS on average. 9 of 71,960 frames took longer than 25 ms: one in a fight (33 ms) and eight in menus, most of them while changing the language (about 100 ms).
- 28 draw calls in the largest fight (42 cards), at most 30 in any frame.
- 0 B managed allocations during card-taking operations (`GC Allocated In Frame`), except when the element gains a charge: the call to Android's vibration then allocates 644 B inside Unity. Two of 726 cards had another cause, 678 B together.
- 42 ms audio output latency, as reported by Android for the game's audio track (`dumpsys media.audio_flinger`). It was 130 ms before the output rate matched the phone's 48 kHz. The time from touch to sound is longer and was not measured.

## Run the project

1. Open the `Game` folder with Unity `6000.7.0f1` and its Android Build Support module.
2. Open `Assets/_Project/Scenes/Game.unity`.
3. Press Play to start the game.

Tests are available in the Test Runner under EditMode.

The generated artwork and sound assets are already included.
To regenerate them, run `npm install` and `npm run export`
inside `tools/art` or `tools/sound`.

## AI-assisted development

I use Claude Code as an AI development assistant for most of the research, implementation, documentation and test development. I own the game design and technical decisions, direct the development process, review proposed changes and validate the results through testing on real devices.

## License

Copyright © 2026 Muhammed Can Yalçın. All rights reserved.

This is not an open-source project. The source code and original game content are public for portfolio review only. No license is granted to use, modify or redistribute them, beyond the rights that [GitHub's Terms of Service](https://docs.github.com/en/site-policy/github-terms/github-terms-of-service) give to other GitHub users, such as viewing and forking this repository on GitHub.

Third-party files keep their own licenses:

- The font [Baloo 2](https://github.com/EkType/Baloo2) and the font assets generated from it, in `Game/Assets/_Project/Fonts`: Copyright 2019 The Baloo 2 Project Authors, [SIL Open Font License 1.1](Game/Assets/_Project/Fonts/OFL.txt).
- The TextMesh Pro files in `Game/Assets/TextMesh Pro`: Copyright Unity Technologies, [Unity Companion License](Game/Assets/TextMesh%20Pro/LICENSE.md).
