<p align="center"><img src="../../docs/assets/banner.svg" width="100%" alt="收容室門上的三格計數燈亮著，一縷薄霧穿過走廊。"></p>
<h1 align="center">我們來了 · T-01-505</h1>
<p align="center"><strong>派人照看收容室裡的殭屍，別讓計數歸零後的薄霧佔領走廊。</strong></p>
<p align="center">
  <img alt="T-01-505 release v0.1.0" src="https://img.shields.io/badge/release-0.1.0-C08A3E">
  <img alt="WAW" src="https://img.shields.io/badge/risk-WAW-806B53">
  <img alt="Windows" src="https://img.shields.io/badge/platform-Windows-546B60">
  <img alt="BaseMod 5.0" src="https://img.shields.io/badge/BaseMod-5.0-6A5649">
</p>
<p align="center"><a href="README.md">简体中文</a> · <a href="README.zh-TW.md">繁體中文</a> · <a href="README.en.md">English</a></p>
<p align="center"><a href="https://github.com/huaaorain/lobotomy-abnormality-mods/releases/download/T-01-505-v0.1.0/PVZZombie-0.1.0.zip"><strong>下載 T-01-505 v0.1.0</strong></a> · <a href="#features">能力</a> · <a href="#preview">遊戲畫面</a> · <a href="#quick-start">安裝</a> · <a href="#all-releases">版本</a> · <a href="https://github.com/huaaorain/lobotomy-abnormality-mods/issues">回報問題</a></p>

> [!TIP]
> T-01-505 是一隻 WAW 級異想體，會變換殭屍形象。獨立發行版本從 0.1.0 開始，正式上傳的完整版本才計入發行歷史。

<a id="problems"></a>

## 💡 每天開始時，收容狀態是否需要重新開始？

你是否擔心一天結束後的形態、生命值、計數或迷霧狀態會帶入下一天？每個新工作日及當日重試都會讓源頭回到普通形態、滿生命和計數 3。本能工作會使計數回升，其他工作則會使計數下降。

## ✅ 每日收容結果

- ✅ 完成本能工作可增加計數，最多回到 3。
- ✅ 每日開始時，源頭以普通形態、滿生命和計數 3 重新開始。
- ✅ 迷霧、子體、轉化計時與追擊命令會在階段結束時清理。

<a id="features"></a>

## ✨ 異想體與 E.G.O 能力

| 模組 | 遊戲中的表現 |
| --- | --- |
| 工作與計數機制 | 本能工作加 1，溝通減 1，洞察或壓迫減 2。無人進行本能工作時，三個衰減階段分別為 90、60、45 秒。 |
| 殭屍形態變化 | 每隔 30 秒隨機切換殭屍形態，並按生命百分比換算生命值。 |
| 迷霧感染機制 | 計數歸零後沿通道靠近人員。活人連續接觸 10 秒、屍體連續接觸 20 秒會被轉化。離開迷霧會清空接觸計時。活人每秒受到 10 至 15 點基礎白色傷害。 |
| 源頭出逃條件 | 迷霧累計轉化三名個體後消散，源頭出逃。被鎮壓或階段結束時會停止移動並清理殘留狀態。 |
| E.G.O | 進攻旗揮舞時發射大腦。戴夫的鍋提供移動速度 +3、生命上限 +15、精神上限 −10。 |

<a id="preview"></a>

## 🖼️ 遊戲畫面

以下遊戲截圖展示 E.G.O 外觀和旗幟攻擊。

<p align="center"><img src="../../docs/assets/t-01-505-ego.png" alt="員工佩戴戴夫的鍋並穿著普通殭屍夾克"></p>

員工同時穿著普通殭屍夾克並佩戴戴夫的鍋。

<p align="center"><img src="../../docs/assets/t-01-505-flag.png" alt="進攻旗揮出時，走廊裡出現粉紅色的大腦彈體"></p>

旗手揮動進攻旗，粉紅色大腦飛向目標。

<a id="quick-start"></a>

## 🚀 安裝與第一次收容

### 1. 下載 Mod

下載 [T-01-505 v0.1.0 安裝包](https://github.com/huaaorain/lobotomy-abnormality-mods/releases/download/T-01-505-v0.1.0/PVZZombie-0.1.0.zip)。

### 2. 安裝前置 Mod 並複製檔案

安裝 BaseMod 5.0，退出遊戲並解壓整個 `PVZZombie` 資料夾至 `LobotomyCorp_Data/BaseMods/`。升級時先移走舊版，避免重複載入。

> [!IMPORTANT]
> 確認檔案位於 `BaseMods/PVZZombie/PVZZombie.dll`，中間只有一層 `PVZZombie` 資料夾。

### 3. 進入遊戲確認

重新啟動遊戲。在設施擴建時抽到 T-01-505 並完成收容後，收容室計數器應顯示 3。圖鑑顯示 WAW 級別和名稱「我們來了」。

<a id="all-releases"></a>

## 📦 本 Mod 發行版本

<!-- release-catalog:start -->

| 版本 | 發布日期 | 安裝包 | 發行說明 | SHA-256 |
|---|---|---|---|---|
| 0.1.0 | 2026-12-09 | [PVZZombie-0.1.0.zip](https://github.com/huaaorain/lobotomy-abnormality-mods/releases/download/T-01-505-v0.1.0/PVZZombie-0.1.0.zip) | [查看](https://github.com/huaaorain/lobotomy-abnormality-mods/releases/tag/T-01-505-v0.1.0) | `1b4c346ddba82d74d1dc5a88be9f45fb77fc05122dea870c8a8f2cab2e541ce9` |

<!-- release-catalog:end -->

<a id="license"></a>

## 📄 授權與素材

本倉庫自有程式碼使用 [PolyForm Noncommercial 1.0.0](../../LICENSE)。遊戲及第三方美術素材的權利歸各自權利人，詳見[第三方說明](../../THIRD_PARTY.md)。

<a id="star-history"></a>

## 📈 Star 趨勢

<p align="center">
<a href="https://www.star-history.com/huaaorain/lobotomy-abnormality-mods#history">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/chart?repos=huaaorain/lobotomy-abnormality-mods&amp;type=Date&amp;theme=dark">
    <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/chart?repos=huaaorain/lobotomy-abnormality-mods&amp;type=Date">
    <img alt="專案在 GitHub 上的 Star 趨勢" src="https://api.star-history.com/chart?repos=huaaorain/lobotomy-abnormality-mods&amp;type=Date">
  </picture>
</a>
</p>
