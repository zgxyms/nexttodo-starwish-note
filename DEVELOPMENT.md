# 源码与构建

插件面向 NextTodo API 1.8，Windows 助手使用 C# / WPF（Windows x64）。构建环境需要 Windows .NET Framework、Python 3 和 Node.js。

在仓库根目录打开 PowerShell：

```powershell
powershell -ExecutionPolicy Bypass -File desktop/build.ps1
python build_plugin.py
powershell -ExecutionPolicy Bypass -File tests/run.ps1
```

构建得到 dist/plugin.zip，Windows 安装程序已嵌入其中。自动测试使用隔离的模拟数据，不依赖个人账号或现有便签数据库。

