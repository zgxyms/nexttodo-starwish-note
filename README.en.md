# Starwish Note

**Important: Windows desktop notes require an additional EXE desktop companion. Download StarwishNoteSetup.exe separately from the [latest GitHub Release](https://github.com/zgxyms/nexttodo-starwish-note/releases/latest). GitHub Actions builds it from the public source; the plugin package contains no EXE. Using notes inside NextTodo does not require the companion.**

Starwish Note is a starry-night-themed note plugin for daily notes, to-do lists, study plans and quick ideas, with cross-device synchronization, customizable appearance and independent Windows desktop notes.

[Download plugin.zip](https://github.com/zgxyms/nexttodo-starwish-note/releases/latest/download/plugin.zip) · [中文 README](README.md)

![Windows desktop notes](assets/screenshots/windows-desktop.webp)

## How to use

Install and enable Starwish Note under NextTodo Settings → Plugins, open its page, and choose New to create a note.

### Windows desktop notes

- Display multiple independent notes on the desktop at the same time.
- Move and resize each note freely.
- Snap to screen edges, automatically tuck away, fold and lock notes.
- Pin windows, access settings from the context menu and start automatically with Windows.
- Synchronize with NextTodo through its authorized official CLI.

### Mixed-content editing

- Combine text and checklists, with inline images inside content blocks.
- Customize fonts, text sizes, colors, alignment and formatting.
- Switch block types, drag to reorder, pin, duplicate, and archive text blocks.
- Adjust block heights together or individually.
- Autosave, undo and Markdown editing; preview rendered Markdown inside NextTodo.

### Appearance

- Built-in starry palettes including night blue, deep-space purple and nebula teal.
- Customize background color, opacity, blur, font, border, corner radius and shadow.
- Save appearance templates and set a default style.

### Note management

- Pin, archive, duplicate, trash and restore notes.
- Create labels with custom names and colors, directly from the note editor.
- Long-press cards in NextTodo to select and manage multiple notes.
- Sort by modified time, creation time or label color; pinned notes stay first.
- Search, filter by label and set reminders.

### Custom layouts

- Choose one, two, three or more columns inside NextTodo.
- Available columns depend on the device screen width; phones support three columns.
- Customize card heights and spacing.
- Layout preferences stay on the current device.

### Synchronization and backup

- Note content, embedded images, labels and shared appearance synchronize across devices.
- Desktop positions, window sizes and device-specific layouts remain local.
- Export or merge-import a JSON backup and check storage usage inside NextTodo.

### Install the Windows desktop companion

1. Install and enable Starwish Note in NextTodo.
2. Choose **Enable Windows** and then **Download Windows companion** at the top of the plugin page. NextTodo asks you to confirm opening the external link.
3. Download StarwishNoteSetup.exe from the Assets of the [latest GitHub Release](https://github.com/zgxyms/nexttodo-starwish-note/releases/latest) and run it.
4. Choose the installation directory and startup preference.
5. Install the official NextTodo CLI using the desktop App settings, and authorize it with read/write access through Agent setup.
6. In the companion connection settings, select the actual nexttodo.exe path and plugin ID. Community installation uses zgxyms/nexttodo-starwish-note; file installation uses file/starwish-note. Keep NextTodo running, save and connect, and confirm the account binding.

See the [repository's Windows sync guide](https://github.com/zgxyms/nexttodo-starwish-note#桌面同步教程) for detailed steps.

## Permissions

- Notifications (notify): used only to deliver note reminders on supported devices. The plugin manages its own note data.
- The optional Windows companion runs outside the plugin sandbox and calls the authorized official NextTodo CLI. **CLI read/write authorization can read and modify the user’s entire to-do data, not just notes.** The current companion uses that authorization only to call Starwish Note’s own actions, and does not read or manage API tokens. Grant it only if you need desktop sync and trust the companion.

## FAQ

**Are community and file installations the same?** They have separate plugin IDs and data. Export a JSON backup from the original plugin and import it into the community version when migrating. Keep the original data until the migration is verified; the desktop companion does not automatically change a bound account or plugin. Update incompatible older companions using StarwishNoteSetup.exe from the latest Release before using the community ID.

No additional program is needed on phones. A mobile system home-screen widget is not included.

Existing Starwish Note users can update the plugin without uninstalling or deleting their data. If you still use an older incompatible Windows companion, exit it and download and run StarwishNoteSetup.exe from the latest Release to upgrade it.

**Version: V1.0.1**

For Windows CLI troubleshooting and installation screenshots, see the [Chinese sync guide](README.md#桌面同步教程). Development: [DEVELOPMENT.md](DEVELOPMENT.md).
