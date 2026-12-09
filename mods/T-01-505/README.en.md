<p align="center"><img src="../../docs/assets/banner.svg" width="100%" alt="Three counter lights on a containment door, with a trail of mist leading into the hall."></p>
<h1 align="center">We are coming · T-01-505</h1>
<p align="center"><strong>Keep the zombie under observation before its zero-counter fog fills the corridor.</strong></p>
<p align="center">
  <img alt="T-01-505 release v0.1.0" src="https://img.shields.io/badge/release-0.1.0-C08A3E">
  <img alt="WAW" src="https://img.shields.io/badge/risk-WAW-806B53">
  <img alt="Windows" src="https://img.shields.io/badge/platform-Windows-546B60">
  <img alt="BaseMod 5.0" src="https://img.shields.io/badge/BaseMod-5.0-6A5649">
</p>
<p align="center"><a href="README.md">简体中文</a> · <a href="README.zh-TW.md">繁體中文</a> · <a href="README.en.md">English</a></p>
<p align="center"><a href="https://github.com/huaaorain/lobotomy-abnormality-mods/releases/download/T-01-505-v0.1.0/PVZZombie-0.1.0.zip"><strong>Download T-01-505 v0.1.0</strong></a> · <a href="#features">Abilities</a> · <a href="#preview">Gameplay</a> · <a href="#quick-start">Install</a> · <a href="#all-releases">Releases</a> · <a href="https://github.com/huaaorain/lobotomy-abnormality-mods/issues">Report an issue</a></p>

> [!TIP]
> T-01-505 is a WAW abnormality that changes its zombie appearance. Its independent release series starts at 0.1.0. Only complete uploaded versions count as releases.

<a id="problems"></a>

## 💡 Should containment start fresh each day?

Are you concerned that a form, health value, counter or fog state might carry into the next day? Each new workday and same-day retry resets the source to its regular form, full health and a counter of 3. Instinct work restores the counter, while other work types lower it.

## ✅ Daily containment outcomes

- ✅ Completing Instinct work raises the counter, up to 3.
- ✅ Each day starts with the source in its regular form at full health and a counter of 3.
- ✅ Fog, offspring, conversion timers and pursuit commands are cleared when the stage ends.

<a id="features"></a>

## ✨ Abnormality and E.G.O abilities

| Module | What happens in play |
| --- | --- |
| Work and counter | Instinct adds 1, Attachment subtracts 1, and Insight or Repression subtracts 2. Without Instinct work, the three countdown stages last 90, 60 and 45 seconds. |
| Form changes | Every 30 seconds, the zombie changes to a random form and its HP is recalculated by percentage. |
| Fog | At zero, fog moves through corridors toward personnel. Continuous contact converts living personnel after 10 seconds and corpses after 20. Leaving the fog clears contact time. Living personnel take 10 to 15 base WHITE damage per second. |
| Breach | After the fog converts three individuals, it dissipates and the source breaches. Suppression or stage end stops movement and clears remaining state. |
| E.G.O | The Rally Flag launches a brain when swung. Dave’s Pot grants +3 movement speed, +15 max HP and −10 max SP. |

<a id="preview"></a>

## 🖼️ Gameplay images

These gameplay captures show the E.G.O appearance and flag attack.

<p align="center"><img src="../../docs/assets/t-01-505-ego.png" alt="An agent wears Dave’s Pot and the regular zombie jacket"></p>

The agent wears both the Zombie Jacket and Dave’s Pot.

<p align="center"><img src="../../docs/assets/t-01-505-flag.png" alt="A pink brain projectile beside the Rally Flag during a swing"></p>

The flag bearer swings the Rally Flag and launches a pink brain toward the target.

<a id="quick-start"></a>

## 🚀 Install and contain it

### 1. Download the mod

Download the [T-01-505 v0.1.0 package](https://github.com/huaaorain/lobotomy-abnormality-mods/releases/download/T-01-505-v0.1.0/PVZZombie-0.1.0.zip).

### 2. Install the dependency and copy the files

Install BaseMod 5.0, exit the game and extract the complete `PVZZombie` folder into `LobotomyCorp_Data/BaseMods/`. Move the older version out first when upgrading to prevent duplicate loading.

> [!IMPORTANT]
> Confirm the DLL path is `BaseMods/PVZZombie/PVZZombie.dll`, with one `PVZZombie` folder between `BaseMods` and the DLL.

### 3. Confirm it in game

Restart the game. After drawing and containing T-01-505 during facility expansion, its containment counter should show 3. The dossier should show WAW and the name “We are coming”.

<a id="all-releases"></a>

## 📦 Releases of this mod

<!-- release-catalog:start -->

| Version | Release date | Package | Release notes | SHA-256 |
|---|---|---|---|---|
| 0.1.0 | 2026-12-09 | [PVZZombie-0.1.0.zip](https://github.com/huaaorain/lobotomy-abnormality-mods/releases/download/T-01-505-v0.1.0/PVZZombie-0.1.0.zip) | [Details](https://github.com/huaaorain/lobotomy-abnormality-mods/releases/tag/T-01-505-v0.1.0) | `1b4c346ddba82d74d1dc5a88be9f45fb77fc05122dea870c8a8f2cab2e541ce9` |

<!-- release-catalog:end -->

<a id="license"></a>

## 📄 License and assets

Original code in this repository uses [PolyForm Noncommercial 1.0.0](../../LICENSE). Game and third-party art remain the property of their respective owners. See [third-party notices](../../THIRD_PARTY.md).

<a id="star-history"></a>

## 📈 Star History

<p align="center">
<a href="https://www.star-history.com/huaaorain/lobotomy-abnormality-mods#history">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/chart?repos=huaaorain/lobotomy-abnormality-mods&amp;type=Date&amp;theme=dark">
    <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/chart?repos=huaaorain/lobotomy-abnormality-mods&amp;type=Date">
    <img alt="Repository Star History" src="https://api.star-history.com/chart?repos=huaaorain/lobotomy-abnormality-mods&amp;type=Date">
  </picture>
</a>
</p>
