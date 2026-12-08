# 构建「我们来了」1.5.3

在本目录下运行 PowerShell。需要 .NET SDK、PowerShell 的 Compress-Archive 命令，以及自行安装的《脑叶公司》和 BaseMod 5.x。编译器使用游戏附带的 .NET Framework 与 Unity 引用，生成能由其 Mono 运行时加载的 DLL。

## 编译并打包

将 `LOBOTOMY_MANAGED` 环境变量设为已安装 BaseMod 的游戏目录下 `LobotomyCorp_Data/Managed` 的实际位置。

~~~powershell
$gameManaged = $env:LOBOTOMY_MANAGED
.\tools\build.ps1 -ManagedDirectory $gameManaged -Package
~~~

游戏和 BaseMod 的引用位于不同目录时，将 `LOBOTOMY_BASE_ASSEMBLY` 设为 BaseMod 版 `Assembly-CSharp.dll` 的位置，将 `LOBOTOMY_HARMONY` 设为对应 `0Harmony.dll` 的位置。

~~~powershell
.\tools\build.ps1 -ManagedDirectory $env:LOBOTOMY_MANAGED -BaseAssembly $env:LOBOTOMY_BASE_ASSEMBLY -HarmonyAssembly $env:LOBOTOMY_HARMONY -Package
~~~

构建脚本依次读取 src/Shared 与 src/PVZZombie 中的代码。runtime/PVZZombie 已包含游戏使用的贴图、动画、配置和本地化资源。脚本将它们复制至 out/PVZZombie，再将新编译的 PVZZombie.dll 放在同一目录下。加上 -Package 会额外生成 out/PVZZombie-1.5.3.zip，压缩包的顶层目录是 PVZZombie。

脚本默认查找本机 .NET SDK 自带的 Roslyn。需要锁定编译器版本时，可用 `-CscDll` 指定相应 SDK 的 `Roslyn/bincore/csc.dll`。编译选项为 C# 5、AnyCPU 和优化编译。

## 1.5.3 重建验证

本次使用 .NET SDK 11.0.100、游戏 Managed 程序集和 BaseMod 5.0 的 BaseMod/Harmony 程序集完成编译与打包。重建包包含 40 个文件。与工作发行包逐项比对后，配置、图片、动画和本地化资源一致。C# 源码相同，重建 DLL 的 SHA-256 与工作发行包不同，原因是构建脚本增加了 `/deterministic+`，生成的 MVID 也不同。两份中文 XML 的内容一致，仅换行格式不同。当前环境没有可用的 IL 对比工具，因此不据此声称 DLL 方法体逐字节相同。首发 Release 使用原始 1.5.3 ZIP，不以重建包替代。

## 安装本地构建

退出游戏，将 out/PVZZombie 整个文件夹放入 LobotomyCorp_Data/BaseMods。已有旧版本时，将旧版本完整移至 BaseMods 以外，再放入新版本，以免同时注册两个相同的异想体。
