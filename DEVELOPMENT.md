# 源码与构建

插件面向 NextTodo API 1.8，Windows 助手使用 C# / WPF（Windows x64）。构建环境需要 Windows .NET Framework、Python 3 和 Node.js。

在仓库根目录打开 PowerShell：

```powershell
powershell -ExecutionPolicy Bypass -File desktop/build.ps1
python build_plugin.py
powershell -ExecutionPolicy Bypass -File tests/run.ps1
```

构建分别得到 dist/plugin.zip 与 dist/StarwishNoteSetup.exe。插件包不包含任何 EXE，且可以在没有 Windows 助手构建产物的情况下单独执行 python build_plugin.py。自动测试使用隔离的模拟数据，不依赖个人账号或现有便签数据库。

推送与 plugin/plugin.json 中 version 一致的 v 标签后，GitHub Actions 在 Windows runner 从该标签源码编译、打包并严格检查，将 plugin.zip 和 StarwishNoteSetup.exe 作为同一个 Release 的独立附件发布。请勿向仓库提交构建产物。

