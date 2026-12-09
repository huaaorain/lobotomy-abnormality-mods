<p align="center"><img src="../../docs/assets/banner.svg" width="100%" alt="收容室门上的三格计数灯亮着，一缕薄雾穿过走廊。"></p>
<h1 align="center">我们来了 · T-01-505</h1>
<p align="center"><strong>派人照看收容室里的僵尸，别让计数归零后的薄雾占领走廊。</strong></p>
<p align="center">
  <img alt="T-01-505 release v0.1.0" src="https://img.shields.io/badge/release-0.1.0-C08A3E">
  <img alt="WAW" src="https://img.shields.io/badge/risk-WAW-806B53">
  <img alt="Windows" src="https://img.shields.io/badge/platform-Windows-546B60">
  <img alt="BaseMod 5.0" src="https://img.shields.io/badge/BaseMod-5.0-6A5649">
</p>
<p align="center"><a href="README.md">简体中文</a> · <a href="README.zh-TW.md">繁體中文</a> · <a href="README.en.md">English</a></p>
<p align="center"><a href="https://github.com/huaaorain/lobotomy-abnormality-mods/releases/download/T-01-505-v0.1.0/PVZZombie-0.1.0.zip"><strong>下载 T-01-505 v0.1.0</strong></a> · <a href="#features">能力</a> · <a href="#preview">游戏画面</a> · <a href="#quick-start">安装</a> · <a href="#all-releases">版本</a> · <a href="https://github.com/huaaorain/lobotomy-abnormality-mods/issues">反馈</a></p>

> [!TIP]
> T-01-505 是一只 WAW 级异想体，会变换僵尸形象。独立发行版本从 0.1.0 开始，正式上传的完整版本才计入发行历史。

<a id="problems"></a>

## 💡 每天开始时，收容状态是否需要重新开始？

你是否担心一天结束后的形态、生命值、计数或迷雾状态会带入下一天？每个新工作日以及当日重试都会让源头回到普通形态、满生命和计数 3。本能工作会使计数回升，其他工作则会使计数下降。

## ✅ 每日收容结果

- ✅ 完成本能工作可增加计数，最多回到 3。
- ✅ 每日开始时，源头以普通形态、满生命和计数 3 重新开始。
- ✅ 雾、子体、转化计时与追击命令会在阶段结束时清理。

<a id="features"></a>

## ✨ 异想体与 E.G.O 能力

| 模块 | 游戏中的表现 |
| --- | --- |
| 工作与计数机制 | 本能工作加 1，沟通减 1，洞察或压迫减 2。无人进行本能工作时，三个衰减阶段分别为 90、60、45 秒。 |
| 僵尸形态变化 | 每隔 30 秒随机切换僵尸形态，并按生命百分比换算生命值。 |
| 迷雾感染机制 | 计数归零后沿通道靠近人员。活人连续接触 10 秒、尸体连续接触 20 秒会被转化。离开迷雾会清空接触计时。活人每秒受到 10 至 15 点基础白色伤害。 |
| 源头出逃条件 | 迷雾累计转化三名个体后消散，源头出逃。被镇压或阶段结束时会停止移动并清理残留状态。 |
| E.G.O | 进攻旗挥舞时发射大脑。戴夫的锅提供移动速度 +3、生命上限 +15、精神上限 −10。 |

<a id="preview"></a>

## 🖼️ 游戏画面

以下游戏截图展示 E.G.O 外观和旗帜攻击。

<p align="center"><img src="../../docs/assets/t-01-505-ego.png" alt="员工佩戴戴夫的锅并穿着普通僵尸夹克"></p>

员工同时穿着普通僵尸夹克并佩戴戴夫的锅。

<p align="center"><img src="../../docs/assets/t-01-505-flag.png" alt="进攻旗挥出时，走廊里出现粉红色的大脑弹体"></p>

旗手挥动进攻旗，粉红色大脑飞向目标。

<a id="quick-start"></a>

## 🚀 安装与第一次收容

### 1. 下载 Mod

下载 [T-01-505 v0.1.0 安装包](https://github.com/huaaorain/lobotomy-abnormality-mods/releases/download/T-01-505-v0.1.0/PVZZombie-0.1.0.zip)。

### 2. 安装前置 Mod 并复制文件

安装 BaseMod 5.0，退出游戏并解压整个 `PVZZombie` 文件夹至 `LobotomyCorp_Data/BaseMods/`。升级时先移走旧版，避免重复加载。

> [!IMPORTANT]
> 确认文件位于 `BaseMods/PVZZombie/PVZZombie.dll`，中间只有一层 `PVZZombie` 文件夹。

### 3. 进入游戏确认

重新启动游戏。在设施扩建时抽到 T-01-505 并完成收容后，收容室计数器应显示 3。图鉴显示 WAW 级别和名称「我们来了」。

<a id="all-releases"></a>

## 📦 本 Mod 发行版本

<!-- release-catalog:start -->

| 版本 | 发布日期 | 安装包 | 发布说明 | SHA-256 |
|---|---|---|---|---|
| 0.1.0 | 2026-12-09 | [PVZZombie-0.1.0.zip](https://github.com/huaaorain/lobotomy-abnormality-mods/releases/download/T-01-505-v0.1.0/PVZZombie-0.1.0.zip) | [查看](https://github.com/huaaorain/lobotomy-abnormality-mods/releases/tag/T-01-505-v0.1.0) | `1b4c346ddba82d74d1dc5a88be9f45fb77fc05122dea870c8a8f2cab2e541ce9` |

<!-- release-catalog:end -->

<a id="license"></a>

## 📄 许可证与素材

本仓库自有代码使用 [PolyForm Noncommercial 1.0.0](../../LICENSE)。游戏及第三方美术素材的权利归各自权利人，详见[第三方说明](../../THIRD_PARTY.md)。

<a id="star-history"></a>

## 📈 Star 趋势

<p align="center">
<a href="https://www.star-history.com/huaaorain/lobotomy-abnormality-mods#history">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/chart?repos=huaaorain/lobotomy-abnormality-mods&amp;type=Date&amp;theme=dark">
    <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/chart?repos=huaaorain/lobotomy-abnormality-mods&amp;type=Date">
    <img alt="项目在 GitHub 上的 Star 趋势" src="https://api.star-history.com/chart?repos=huaaorain/lobotomy-abnormality-mods&amp;type=Date">
  </picture>
</a>
</p>
