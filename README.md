# CriticalImpulse

CriticalImpulse is a single-player strategy duel about bluffing with limited information. You and Professor Volt share a generator of hidden cells. You can see how many critical and stable cells remain, then use that information to decide what to claim, where to aim, or whether to spend a token to challenge Volt's claim.

**Beta 0.2.0 · Windows x64 · Unity 6000.6.2f1 · C#**

![Duel screen showing the generator, stabilizers, and the player's available actions](docs/images/duel.png)

[Match results screenshot](docs/images/results.png) · [Правила и запуск на русском](docs/README.md) · [Third-party notices](docs/THIRD_PARTY.md)

## Play the beta

1. Install **Unity 6000.6.2f1** through Unity Hub.
2. In Unity Hub, add the repository folder as a project. Open `Assets/Scenes/Main.unity` and press **Play**.
3. Choose a Volt difficulty and click **«Начать эксперимент»** to start. Open **«Протокол»** to choose which devices are available to both sides.

The interface is in Russian. On your turn, declare a stable or critical cell, select a target, and click **«Импульс»**. On Volt's turn, choose **«Довериться»** to trust the claim or **«Измерить»** to spend a measurement token. A measured bluff cancels the impulse and penalizes the claimant. Win by destroying Volt's stabilizer.

Ten devices change the available information or the outcome of a turn. An oscilloscope reveals the current cell, a phase key moves it to the back of the queue, and a Faraday cage absorbs one segment of critical damage. Volt has three rule-based difficulty levels. The results screen tracks bluffs, measurements, damage, and devices used.

## Code tour

- The [domain assembly](Assets/Scripts/Domain/CriticalImpulse.Domain.asmdef) compiles without Unity engine references. The [match engine](Assets/Scripts/Domain/Match/MatchEngine.cs) owns the turn phases and the [cell generator](Assets/Scripts/Domain/Match/ImpulseGenerator.cs) owns the hidden queue. A seeded random source makes the same action sequence reproducible.
- [Device catalog](Assets/Scripts/Domain/Modules/ModuleCatalog.cs) defines each device's phase, effect, and availability rules. [Volt strategies](Assets/Scripts/Domain/Opponents) implement a shared opponent interface at three difficulty levels.
- [Game controller](Assets/Scripts/Presentation/Flow/GameController.cs) routes Unity input through the engine's public actions. [Duel playback](Assets/Scripts/Presentation/Effects/DuelPlayback.cs) translates each resolution into UI updates, sound, and arc animation.

## Validate and build

[GameValidation](Assets/Editor/GameValidation.cs) checks the rules, device interactions, opponent policies, and imported assets. It simulates 300 seeded matches per difficulty and compares the action-by-action state of 16 matches per difficulty to reference traces.

To run validation and build a Windows player, close the project in Unity and run `ReleaseBuild.ValidateAndBuild` in batch mode. The [PowerShell command](docs/README.md#сборка-для-windows) writes its log to `Logs/beta-build.log` and the player to `Build/CriticalImpulse.exe`. Look for `GAME_VALIDATION_PASS` and `RELEASE_BUILD_PASS` in the log.
