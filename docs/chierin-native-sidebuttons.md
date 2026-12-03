# DeskBox 原生鼠标侧键

本分支基于官方 `v1.6.2`（`e7d35931`）。在 **设置 → 窗口与交互 → 全局快捷键 → 预设** 中选择 `Mouse 4` 或 `Mouse 5` 并保存。

在 **设置 → 搜索 → 搜索快捷键 → 预设** 中也可以选择 `Mouse 4` 或 `Mouse 5`。格子显隐和搜索需使用不同的按键。

DeskBox 直接接收已绑定侧键的 Windows 鼠标事件，用于切换格子显隐或打开搜索。应用会接管该按键的前进或后退功能。可以在对应的设置页切回键盘快捷键。

## 合并官方更新

首次检出时，添加官方远端并跟踪自定义分支。

```powershell
git clone https://github.com/Chierin/DeskBox.git
Set-Location DeskBox
git remote add upstream https://github.com/Tianyu199509/DeskBox.git
git switch --track origin/native-sidebuttons-1.6.2
```

后续请在工作区干净时更新并合并官方 `main`。

```powershell
git switch native-sidebuttons-1.6.2
git fetch upstream main
git merge upstream/main
```

如果官方也修改了全局快捷键，按 Git 提示合并冲突，检查侧键预设、钩子的注册和释放，以及原有键盘快捷键。测试通过后将分支推回自己的 fork。

```powershell
git push origin native-sidebuttons-1.6.2
```

## 从源码重新构建

安装 `global.json` 指定的 .NET SDK，并准备官方 README 列出的 Windows App SDK、C++ 和 Rust 构建工具。合并新版后以合并结果中的依赖版本为准。

```powershell
dotnet restore .\DeskBox.sln --locked-mode -p:Platform=x64 -p:RuntimeIdentifier=win-x64
dotnet build .\src\DeskBox\DeskBox.csproj --no-restore -c Release -p:Platform=x64 -p:RuntimeIdentifier=win-x64
dotnet test .\tests\DeskBox.Tests\DeskBox.Tests.csproj --no-restore -c Release -p:Platform=x64 -p:RuntimeIdentifier=win-x64 --filter 'FullyQualifiedName~MouseSideButtonHotkeyTests|FullyQualifiedName~GlobalHotkeyGestureTests|FullyQualifiedName~GlobalHotkeySafetyContractTests|FullyQualifiedName~HotkeyRecordingSessionTests'
```
