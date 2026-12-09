<h1 align="center">📚 Lobotomy Corporation Mod Collection</h1>
<p align="center">Who do you want behind the next containment door? Pick a resident from the catalog, or meet the one that sends fog into the corridors.</p>
<p align="center"><a href="README.md">简体中文</a> · <a href="README.zh-TW.md">繁體中文</a> · <strong>English</strong></p>

<p align="center"><strong>📑 Contents</strong><br><a href="#utility-mods">🧰 Utility Mods</a>　·　<a href="#abnormality-mods">🧬 Abnormality Mods</a></p>

<a id="utility-mods"></a>

## 🧰 Utility Mods

### 🗃️ Abnormality Picker

You’ve just installed an abnormality and want to see it in containment. What if none of the three doors offers it? Once the extraction animation finishes, open the catalog in the upper right to choose from the current draw pool.

#### 🔎 Pick an abnormality from the catalog

- ✅ **Filter the catalog.** Switch between native and modded abnormalities and search by name, code, risk level or source. Installed mods appear once they enter the active draw pool.
- ✅ **Pin a dossier.** Hover to preview a card, or click to keep its details open on the left. A green marker identifies residents already in your facility.
- ✅ **Make your pick.** Double-click the same card to submit your extraction. Close the catalog to return to the original three candidates.

<p align="center"><img src="docs/assets/picker-catalog.png" width="800" alt="The native catalog has 1.76 MHz selected on the right, with its portrait and extraction text pinned on the left."><br><em>The gold marker and the left-hand dossier belong to the same card. Here, it’s 1.76 MHz.</em></p>

#### 🚪 Give a room a new resident

- ✅ **Choose a room.** Select a card, open the replacement action, then look up the room by department and current occupant.
- ✅ **Confirm the swap.** Check the names of both residents before confirming. You can still make your regular extraction afterwards.

<p align="center"><img src="docs/assets/picker-replacement.png" width="460" alt="The confirmation asks whether to move Blood Shoes into Scorched Girl’s room in Malkuth’s department."><br><em>Blood Shoes is about to take Scorched Girl’s room. You can still go back and pick another room.</em></p>

[Download Abnormality Picker 0.1.6](https://github.com/huaaorain/AbnormalityPicker/releases/download/v0.1.6/AbnormalityPicker-0.1.6.zip) · [Installation and version history](https://github.com/huaaorain/AbnormalityPicker/blob/main/README.en.md) · [Utility mod index](functional-mods/README.en.md)

<a id="abnormality-mods"></a>

## 🧬 Abnormality Mods

### 🧟 T-01-505 · We are coming

> It just wants to get back to its lawn.

#### 📖 Containment dossier

In a windowless building on the edge of town, workers carry empty boxes from the first floor to the third and back again. When someone asks why, the supervisor points outside. A line of graduates, diplomas in hand, is waiting for a job.

This **WAW** abnormality brings that queue into the facility. On your first inspection, an ordinary zombie in a striped tie stands behind the door. Come back half a minute later and it might be wearing a bucket or a football helmet. You may recognize the outfits from *Plants vs. Zombies*. The containment door has been shut the whole time.

<p align="center"><img src="docs/assets/t-01-505-forms.png" width="740" alt="Four in-game forms of T-01-505, from left to right: regular Zombie, Conehead, Buckethead and Football Zombie."><br><em>Four faces from the same cell. When the form changes, its remaining health carries over as a percentage.</em></p>

#### 🌫️ What happens when the counter reaches zero?

- ✅ **Changing forms.** Most forms last 30 seconds. A change preserves the zombie’s remaining health as a percentage.
- ✅ **Keeping it contained.** Completing Instinct work raises the Qliphoth Counter by one, up to three. If the fog is already out, finishing Instinct work in time will disperse it.
- ✅ **Infection.** Fog follows the corridors toward the nearest reachable agent or clerk and deals ongoing WHITE damage to living personnel. Turning a living person takes 10 seconds of continuous contact. A corpse takes 20 seconds. Leaving the fog resets the timer.
- ✅ **Breach.** Each conversion doubles the fog’s radius. On the third conversion, the fog clears and the containment door opens.

#### 🚩 E.G.O Weapon · Rally Flag

- ✅ **Rally Flag.** There’s a brain painted on the flag. Each swing sends a pink brain flying at the target for 12–18 base RED damage on impact.

<p align="center"><img src="docs/assets/t-01-505-flag.png" width="680" alt="An employee swings the red flag in a corridor as a pink brain flies toward its target."></p>

#### 🛡️ E.G.O Suit and Gift

- ✅ **Zombie Jacket.** The cuffs are fraying, but the striped tie is neatly knotted. Incoming RED damage falls to 0.5× and PALE damage rises to 1.8×.
- ✅ **Dave’s Pot.** Worn upside down with the handle in the air. Grants +3 Movement Speed and +15 Max HP at the cost of 10 Max SP.

<p align="center"><img src="docs/assets/t-01-505-ego.png" width="460" alt="The employee in the middle wears the brown jacket, striped tie and an upturned cooking pot."><br><em>The pot covers the hair, and the tie still shows beneath it. The suit and gift can be worn together.</em></p>

[Download We are coming 0.1.0](https://github.com/huaaorain/lobotomy-abnormality-mods/releases/download/T-01-505-v0.1.0/PVZZombie-0.1.0.zip) · [Dossier, installation and version history](mods/T-01-505/README.en.md) · [Abnormality index](abnormality-mods/README.en.md)
