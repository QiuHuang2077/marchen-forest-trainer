# 第三方组件说明

本项目自身的源代码采用 MIT License。

构建出的单文件修改器在运行时会释放以下第三方运行时组件到用户本地临时目录：

- Harmony（`0Harmony.dll`）
- MonoMod.RuntimeDetour（`MonoMod.RuntimeDetour.dll`）
- MonoMod.Utils（`MonoMod.Utils.dll`）
- Mono.Cecil 及其辅助程序集（`Mono.Cecil*.dll`）

这些文件不包含在本仓库中。`scripts/build.ps1` 会从本机已安装的 BepInEx 5.x 目录（通常为游戏目录下的 `BepInEx/core/`）复制它们用于打包。

各组件版权与许可证归其原作者所有，使用和再分发时请遵守对应上游项目的许可证。本项目不包含《Märchen Forest》的游戏代码、资源或存档，也不分发游戏本体。
