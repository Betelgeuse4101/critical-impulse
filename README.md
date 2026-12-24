# CriticalImpulse

**A turn-based bluffing duel against Professor Volt.** A shared generator shows how many critical and stable cells remain. Their order is hidden. Every turn asks you to choose what to declare, where to aim, and whether a claim is worth challenging.

[Play from source](#play-from-source) · [Explore the code](#how-the-code-fits-together) · [Правила и запуск на русском](docs/README.md) · [Beta 0.2.0](https://github.com/Betelgeuse4101/critical-impulse/tree/v0.2.0-beta)

![CriticalImpulse duel with the shared cell generator, both stabilizers, and the player's action panel](docs/images/duel.png)

*Windows beta built with Unity 6000.6.2f1 and C#. The game interface is in Russian.*

## What happens in a duel

The first cycle holds **six cells**. Two are critical and four are stable. Declare the next cell's type, pick a target, and fire. When Volt makes a claim, trust it or spend a measurement token to check. A caught bluff cancels the impulse and penalizes the claimant. The duel ends when a stabilizer runs out of segments.

- **Ten devices** change the decisions available to both sides. The oscilloscope reveals the next cell, the phase key moves it to the back of the queue, and the Faraday cage absorbs one segment of critical damage.
- **Three rule-based Volt strategies** weigh the remaining cells, available devices, and risk differently. The experiment protocol lets you choose which devices can appear in the match.
- **A match summary** records cycles, bluffs, accurate measurements, hits taken, and devices used. [View an example](docs/images/results.png).

## Play from source

1. Install **Unity 6000.6.2f1** through Unity Hub.
2. Clone this repository and add its folder as a project in Unity Hub.
3. Open `Assets/Scenes/Main.unity` and press **Play**. Choose a difficulty and select **«Начать эксперимент»**.

To build a Windows x64 executable locally, follow the [PowerShell instructions](docs/README.md#сборка-для-windows).

## How the code fits together

Follow an impulse from click to screen. The [Unity controller](Assets/Scripts/Presentation/Flow/GameController.cs) sends the selected claim and target to the [match engine](Assets/Scripts/Domain/Match/MatchEngine.cs). The engine applies the rules and returns a [turn resolution](Assets/Scripts/Domain/Match/TurnResolution.cs). [Duel playback](Assets/Scripts/Presentation/Effects/DuelPlayback.cs) uses that result to animate the discharge and update the interface.

| Area | Where to start |
| --- | --- |
| Game rules | [`CriticalImpulse.Domain`](Assets/Scripts/Domain/CriticalImpulse.Domain.asmdef) compiles without Unity engine references. The [cell generator](Assets/Scripts/Domain/Match/ImpulseGenerator.cs) uses a seeded random source for repeatable test runs. |
| Devices | The [device catalog](Assets/Scripts/Domain/Modules/ModuleCatalog.cs) defines when each device is available and what it does. |
| Opponent | The [Volt strategies](Assets/Scripts/Domain/Opponents) implement a shared interface and select actions from the information available to Volt. |

## Verification

The beta passed **900 seeded duels** across its three difficulty levels and **48 action-by-action comparisons** against reference matches. The [validation runner](Assets/Editor/GameValidation.cs) also checks individual device interactions, opponent decisions, and imported assets.

The Windows build was played from protocol setup through a full duel, the match summary, a rematch, and the return to the main menu. The screenshots come from that build.

[Third-party components and notices](docs/THIRD_PARTY.md)
