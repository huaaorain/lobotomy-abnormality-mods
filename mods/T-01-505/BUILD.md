# 构建「我们来了」

在本目录下运行 PowerShell。需要 .NET SDK、PowerShell 的 Compress-Archive 命令，以及自行安装的《脑叶公司》和 BaseMod 5.x。编译器使用游戏附带的 .NET Framework 与 Unity 引用，生成能由其 Mono 运行时加载的 DLL。

## 编译并打包

将 `LOBOTOMY_MANAGED` 环境变量设为已安装 BaseMod 的游戏目录下 `LobotomyCorp_Data/Managed` 的实际位置。

~~~powershell
$gameManaged = $env:LOBOTOMY_MANAGED
.\tools\build.ps1 -ManagedDirectory $gameManaged -Version 0.1.0 -OutputDirectoryName out-release-0.1.0 -Package
~~~

游戏和 BaseMod 的引用位于不同目录时，将 `LOBOTOMY_BASE_ASSEMBLY` 设为 BaseMod 版 `Assembly-CSharp.dll` 的位置，将 `LOBOTOMY_HARMONY` 设为对应 `0Harmony.dll` 的位置。

~~~powershell
.\tools\build.ps1 -ManagedDirectory $env:LOBOTOMY_MANAGED -BaseAssembly $env:LOBOTOMY_BASE_ASSEMBLY -HarmonyAssembly $env:LOBOTOMY_HARMONY -Version 0.1.0 -OutputDirectoryName out-release-0.1.0 -Package
~~~

版本号仅用于已上传的正式发行。每次准备发行时，将 `-Version` 设为本次发行号；默认值为 `0.1.0`。本地调试构建不计入发行历史。发行包外部文件名使用 `PVZZombie-<版本号>.zip`，版本号不写入包内说明。

脚本默认查找本机 .NET SDK 自带的 Roslyn。需要锁定编译器版本时，可用 `-CscDll` 指定相应 SDK 的 `Roslyn/bincore/csc.dll`。编译选项为 C# 5、AnyCPU 和优化编译。

脚本将 src/Shared 与 src/PVZZombie 中的代码编译为 `PVZZombie.dll`，并把结果与 runtime/PVZZombie 中的贴图、动画、配置和本地化资源组合到 `out/PVZZombie`。加上 `-Package` 会在 `out` 中生成版本化 ZIP，压缩包顶层目录为 `PVZZombie`。

## 登记正式发行

只有在对应 GitHub Release 已上传完整 ZIP 后，才将版本加入异想体发行历史。从仓库根目录执行，并把日期替换为该 Release 的实际发布日期。

~~~powershell
python -X utf8 scripts/mod_packages.py T-01-505 --version 0.1.0 --write --tag T-01-505-v0.1.0 --date YYYY-MM-DD
~~~

该命令只检查指定的正式版本包，不会扫描或计入早期本地构建 ZIP。

## 安装本地构建

退出游戏，将 out/PVZZombie 整个文件夹放入 LobotomyCorp_Data/BaseMods。已有旧版本时，将旧版本完整移至 BaseMods 以外，再放入新版本，以免同时注册两个相同的异想体。
