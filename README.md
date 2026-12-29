# 星愿便签 · Starwish Note

**Windows 桌面布局需要额外安装 EXE 桌面助手。Windows 助手与插件包分离，请从 [GitHub Release](https://github.com/zgxyms/nexttodo-starwish-note/releases/latest) 单独下载 StarwishNoteSetup.exe；由 GitHub Actions 从公开源码构建。仅在 NextTodo 内使用便签不需要安装 EXE。**

星愿便签是为 [NextTodo](https://github.com/JunieXD/NextTodo) 制作的跨设备便签插件，支持独立 Windows 桌面便签、混合编辑、个性化外观、标签、归档与回收站。

**当前正式版：V1.0.1**

[下载 plugin.zip](https://github.com/zgxyms/nexttodo-starwish-note/releases/latest/download/plugin.zip) · [English](README.en.md) · [更新记录](CHANGELOG.md)

## 效果展示

### Windows 桌面独立便签

![两张独立显示且已同步的桌面便签](assets/screenshots/windows-desktop.webp)

### Windows 便签管理器

![Windows 便签管理器，同步完成](assets/screenshots/windows-manager.webp)

### NextTodo 插件界面

![NextTodo 便签多列布局](assets/screenshots/nexttodo-notes.webp)

## 主要功能

### 一、Windows 桌面便签

- 支持多张便签同时独立显示在桌面。
- 自由拖动位置、调整窗口大小。
- 支持贴边吸附、自动收纳、窗口折叠及锁定。
- 支持窗口置顶、右键设置和开机自启。
- 桌面端与 NextTodo 内的便签通过已授权的官方 CLI 双向同步。

### 二、混合内容编辑

- 支持文字与清单混合排版。
- 支持在内容块中自由插入图片。
- 支持字体、字号、颜色、对齐及文字样式调整。
- 支持内容块类型切换、拖动排序、置顶、复制及文字块归档。
- 支持统一调整内容块高度，也可单独调整。
- 支持自动保存、撤销及 Markdown 编辑；NextTodo 内提供 Markdown 渲染预览。

### 三、个性化外观

- 内置星夜蓝、深空紫、星云青等星空配色。
- 自定义背景颜色、透明度、模糊度、字体、边框、圆角与阴影。
- 支持保存外观模板，并设置默认便签样式。

### 四、便签管理

- 支持便签置顶、归档、复制及回收站恢复。
- 支持自定义标签名称与颜色。
- 可在便签内部直接新建标签。
- 在 NextTodo 内长按便签进入多选模式，支持批量管理。
- 支持按修改时间、创建时间及标签颜色排序。
- 支持搜索、标签筛选和便签提醒。

### 五、自定义布局

- NextTodo 内支持单列、双列、三列及更多列布局。
- 根据设备屏幕宽度确定可用列数，手机同样支持三列显示。
- 自由调整便签卡片高度与间距。
- 布局设置独立保存在各设备，不影响其他设备的显示效果。

### 六、数据同步与备份

- 便签内容、图片、标签、通用外观等数据支持跨设备同步。
- 桌面位置、窗口大小及设备专属布局仅保存在本地。
- NextTodo 内支持 JSON 备份导入、导出及存储用量查询。

## 安装插件

1. 从本仓库下载 [plugin.zip](https://github.com/zgxyms/nexttodo-starwish-note/releases/latest/download/plugin.zip)，**无需解压**。
2. 在 NextTodo 的插件管理中选择从文件安装，选中下载的 plugin.zip。
3. 启用星愿便签，打开插件页面即可使用。

手机端使用以上步骤即可，不安装 Windows 助手，也不提供手机系统桌面小组件。

<a id="桌面同步教程"></a>

## Windows 桌面布局与同步教程

### 1. 安装 Windows 桌面助手

在插件首页右上角点击「启用 Windows」，再点击「下载 Windows 助手」。NextTodo 会请你确认打开外部链接。也可以直接访问 [最新 Release](https://github.com/zgxyms/nexttodo-starwish-note/releases/latest)，在 Assets 中下载 StarwishNoteSetup.exe。plugin.zip 不包含 EXE。

双击运行该安装向导，选择安装目录及是否开机自启。安装完成后打开星愿便签管理器。桌面便签可先在本地使用；如果要与 NextTodo 双向同步，继续完成下面的设置。

### 2. 安装并确认官方 NextTodo CLI

在 Windows 版 NextTodo 的设置中找到「命令行」，点击「安装」。官方桌面 App 随附同版本 CLI，通常位于 NextTodo 安装目录的 bin/nexttodo.exe。不要把星愿便签助手的 EXE 当作 CLI。

重新打开 PowerShell，执行：

```powershell
nexttodo --version
(Get-Command nexttodo.exe).Source
```

第二条命令显示实际 CLI 完整路径，稍后填写到管理器的连接设置。若找不到命令，可在 NextTodo 安装目录的 bin 文件夹中检查 nexttodo.exe，并在连接设置中手动选择。CLI 应与 NextTodo 客户端或所连接的服务端版本匹配。

### 3. 授权 CLI（读写权限）

**权限提示：CLI 读写授权能读写你在 NextTodo 中的整个待办数据，而不只是星愿便签。Windows 助手独立于插件沙箱运行；当前助手只使用此授权调用星愿便签自身的动作，不调用其他待办读写命令。只有需要桌面同步且信任该助手时才授权。**

在 NextTodo 中进入「设置 → Agent 接入」，选择**读写权限**，生成并复制接入指令。使用你自己的服务器地址和接入码，按官方指令完成终端登录。接入码具有时效及一次性限制，请勿公开。

本机模式的 PowerShell 示例（请填写实际接入码）：

```powershell
nexttodo login --url local --code "<接入码>" --name "Starwish Note"
```

服务器模式示例（请替换实际服务器地址和接入码）：

```powershell
nexttodo login --url "<服务器地址>" --code "<接入码>" --name "Starwish Note"
```

已在同一个 Windows 用户下用正确账号完成读写授权的 CLI，不需要重复授权。若命令找不到，用前一步查到的完整路径并在 PowerShell 中通过 & 调用。不要把令牌、公用账号链接或个人接入码提交到仓库。

### 4. 配置星愿便签管理器

1. 保持 NextTodo 正常运行，登录目标账号，确认星愿便签已启用且应用未锁定。
2. 在 Windows 星愿便签管理器中点击「连接设置」。
3. 「官方 NextTodo CLI 路径」填写实际 nexttodo.exe 路径，也可通过「选择 nexttodo.exe」定位。
4. 「插件 ID」填写实际安装的星愿便签 ID。**从社区插件库安装时使用 zgxyms/nexttodo-starwish-note；从 plugin.zip 文件安装时使用 file/starwish-note。** 可用 nexttodo plugins 查询实际 ID。
5. 点击「保存并连接」。首次连接会提示绑定当前 CLI 授权的账号；确认正确账号后同意。
6. 点击「立即同步」，确认管理器底部提示「同步完成」，本机待同步条数降为 0。

![同步成功的管理器](assets/screenshots/windows-manager.webp)

连接设置成功后，在助手运行且同步已启用时，会自动尝试同步（约每 30 秒）。在任一端新建或修改测试便签，即可检查双向同步效果。桌面窗口的位置、尺寸与设备专属布局不会同步，以适配不同设备。

### 5. 同步失败时如何排查

- **CLI 请求失败 / 退出码 1**：确认官方 CLI 路径和版本正确、已完成读写授权，并且 NextTodo 已运行、未锁定且插件已启用。
- **插件 ID 不匹配**：从社区安装使用 zgxyms/nexttodo-starwish-note，从文件安装使用 file/starwish-note；以 nexttodo plugins 显示的实际 ID 为准。
- **参数 schema 不匹配**：插件与 Windows 助手需要使用兼容版本。退出旧助手，再从最新 Release 下载安装向导覆盖升级，保留原数据。
- **首次连接或账号发生变化**：必须确认 CLI 对应正确的 NextTodo 账号；助手会阻止账号不一致的同步，以免混合数据。
- **仍无法同步**：可在 PowerShell 运行以下只读诊断命令，检查插件动作是否可正常调用。命令输出可能包含你的便签数据，请勿公开完整输出。

```powershell
nexttodo --json plugin-run zgxyms/nexttodo-starwish-note notes_pull '{}'
# 文件安装时，将上面的插件 ID 替换为 file/starwish-note
```

同步暂停时，本地未同步修改仍保留。无需卸载插件或删除本地数据库来排查。

## 更新与数据安全

V1.0.1 将 Windows 助手与插件包分开发布，保留原插件 ID、便签数据格式与同步协议。已安装的兼容 Windows 助手无需重新安装；需要安装或更新助手时，从最新 Release 下载 StarwishNoteSetup.exe。社区版插件按 NextTodo 的更新机制更新。

**迁移提醒：** 文件版和社区版是不同插件的数据空间，不会自动合并。要迁移请先在文件版导出 JSON 备份，在社区版合并导入，确认完成后再处理旧版。已绑定旧插件 ID 的 Windows 助手会拒绝自动跨数据空间同步；如需继续使用原文件版，可以保持其 ID 和原数据不变。

- NextTodo 内容、标签、通用外观等使用现有的跨设备同步机制。
- Windows 本地数据保存在当前用户的本地应用数据目录下的 StarwishNote 文件夹。
- Windows 助手通过已授权的官方 CLI 仅调用星愿便签的动作，不读取或管理 NextTodo 的 API 令牌。CLI 读写授权的实际范围是整个待办数据。
- 建议升级前通过插件的「管理」菜单导出 JSON 备份。

源码构建说明见 [DEVELOPMENT.md](DEVELOPMENT.md)。

## 反馈

如遇到问题，欢迎通过本仓库的 [Issues](https://github.com/zgxyms/nexttodo-starwish-note/issues) 反馈。建议说明 NextTodo、插件和 Windows 助手版本、设备平台、报错信息与复现步骤。请勿上传私人便签、授权令牌或接入码。
