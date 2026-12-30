# How it works

For developers who want to know how the prototype is built and why. The game itself is described in the [README](../README.md).

## The parts

```mermaid
flowchart LR
    Core["Game.Core<br>rules, no Unity"]
    Balance["Game.Balance<br>bot and win rates"] --> Core
    Runtime["Game.Runtime<br>screens, animation, sound"] --> Core
    DevTools["Game.DevTools<br>panel and measuring"] --> Runtime
```

Each part is an assembly of its own, so the compiler keeps the arrows in one direction. `Game.Core` is compiled without any reference to Unity. `Game.DevTools` only exists in development builds, and a test checks that no other build contains it.

## From a tap to the screen

1. **A tap becomes a command**, for example `fight.Take(column)`. A command checks itself: it changes the fight at once, or it returns false and changes nothing.
2. **The fight writes down what happened** as an ordered list of small events: card taken, energy gained, charge gained.
3. **The screen has its own copy**, `ShownFight`. It applies one event at a time and knows nothing that has not been shown yet.
4. **`Director` turns events into movement.** An effect starts at its source and flies to its target. The number on the heart changes when the hit lands, not before.

The rules never wait for an animation, and an animation can never change a result. The price is a second copy of the state, which could drift away from the first. So a test plays 2,000 random fights and compares both after every command.

Taking cards skips the waiting line. Every card has one correct place and glides there, so a fast player is never held up. Only the enemy's turn, skills and the element are played step by step.

## Balance with a bot

The bot uses the same commands as a player. It has a careful and a careless way to play, because a change can help one and hurt the other.

- `Game > Balance Report` in the editor plays 4,000 runs for each hero, element and way to play.
- A test plays 2,000 runs each and fails when a win rate moves by more than 3 points. These rates are not goals. The test only says "this change moved the balance", which is easy to miss.
- All random numbers of the rules come from a small generator with a seed, because `System.Random` does not promise the same numbers on every device. So the same seed and the same commands always give the same fight.

The bot does not replace players. It cannot tell what is fun, and the heroes are far apart at the moment: the careless bot wins 83% with the rogue and electricity, and 6% with the warrior and poison. That will be balanced with the answers of the first testers.

## Pictures and sounds from code

`tools/art` draws every picture as SVG with the same outline and the same few colours, and writes PNG files. `tools/sound` adds up tones and noise and writes WAV files. Unity only sees the finished files.

This keeps the style the same everywhere and shows every change of a drawing in the history. It also has a limit: it suits flat, simple figures, not painted art.

## Screens from code

There is one scene with a camera and an entry point. Every screen is built in code from sprites and text, on a stage that is 350 units wide on every phone.

- **For it:** a test can open any screen without starting the game. That is how all texts are checked in both languages and on different screen sizes. Changes are readable in a review.
- **Against it:** nothing can be moved with the mouse in the editor. For a team with artists I would use prefabs.

Texts stand side by side, `In("Fight!", "Dövüş!")`, so a missing translation does not compile. The numbers in them come from the rules.

## Performance

The goal is 60 frames per second on a phone from 2019 and 0 B of managed allocations while cards are taken. These problems were found by measuring on phones:

| Problem | Cause | Solution |
|---|---|---|
| The first speech bubble took 25 ms and 44 KB in the middle of a fight | The first long text creates its mesh | A long text is laid out once at the start |
| Android reported 130 ms of output latency for the game's audio | The game put out sound at another rate than the phone uses, so Android took a slower way | 48 kHz like the phone, now 42 ms. This is the delay of the output, not the time from touch to sound |
| On a 120 Hz screen one frame in ten came early or late | Unity times 60 frames in software | The game asks Android for a 60 Hz screen |

All pictures of cards and signs are in two atlases and share one material. That is why the largest fight needs only 28 draw calls. With Unity's default lit material, an early version of the fight needed 262 instead of 19.

### How it was measured

One Redmi Note 8 Pro with Android 11, connected by USB, with an IL2CPP development build. Development builds are slower than release builds, so the game that players get should not do worse.

A bot in the developer tools played whole runs for 20 minutes. In a fight it gives a command every 0.25 seconds, as soon as the last one has been shown. In the menus it taps at random. It chooses its commands without allocating memory and writes its results only at the end, because both would be measured too. It gives its commands directly, so reading the touch is not part of the numbers. Every fight starts with sound and vibration switched on.

| Value | Result | Method |
|---|---|---|
| Frame rate | 60.0 FPS, between 59.8 and 60.0 in each minute | Frames divided by time. The first 3 seconds do not count |
| Late frames | 9 of 71,960: one in a fight, eight in menus | `Time.unscaledDeltaTime` above 25 ms. Each one is stored with its time, its memory and what the game was doing. Six of them came from changing the language and one from opening the licences |
| Draw calls | 28 in the largest fight, at most 30 anywhere | The highest value of Unity's `Draw Calls Count` counter. Once it showed 0 and then 60, which is two frames counted as one. The largest fight was measured for 10 seconds, the other value comes from the 20 minutes of whole runs |
| Managed allocations while taking cards | 0 B in 632 of 726 frames | `GC Allocated In Frame` for each frame in which a card was taken. 92 of the others are calls to the vibration of Android with 644 B each, all inside Unity. Two more frames had 678 B together, one of them the first card. The vibration then runs on a thread of Android, and what it allocates there is not part of these numbers |
| Garbage collections | 9 in 20 minutes | `GC.CollectionCount`. Changing the language builds all screens anew and allocates about 4 MB, and opening the licences 3 MB. That is most of the garbage |
| Memory of the process | 427 MB after 20 minutes, no leak found | `adb shell dumpsys meminfo` after the run, because each reading makes one late frame. In a second session it was read every 5 seconds while the language was changed by hand: the first 5 changes added 17 MB, the next 15 only 4 MB, and opening the licences 5 times 3 MB |
| Audio output latency | 42 ms | The value Android gives for the game's audio track in `adb shell dumpsys media.audio_flinger`. The time from touch to sound was not measured |

Not measured: battery use and heat. The phone was charging over USB, which changes both.

## Tests

More than 640 tests run in the editor without starting the game. Some look for things that break silently:

- random commands with every skill against every enemy, where no rule may break
- project settings, for example that only development builds contain the developer panel
- every text in both languages, whether it fits into its box and has the numbers of the rules

What tests cannot answer is checked by hand on the phone: whether a turn is easy to follow, whether a sound fits, and whether the thumb hits the right thing.

## Known limits

- A run is not saved when the app is closed. Only the settings, the last choice, the longest runs and the hints that are already known are.
- The heroes are not balanced yet.
- Only tested on Android.
