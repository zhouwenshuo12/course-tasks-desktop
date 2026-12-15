# 课程任务与桌面提醒

在 Windows 和 Android 汇总学习通、课堂派的课程待办；Windows 用户还可以启用大肥鱼桌面宠物提醒，点击宠物查看未完成任务。

> 同仓库的独立桌宠项目 [小白龙露米 Lumi 1.3](Lumi/README.md) 已公开发布。[下载 Windows 版、Android 版或独立源码包](https://github.com/zhouwenshuo12/course-tasks-desktop/releases/tag/lumi-v1.3)。

## 功能

- 汇总课程任务、查看截止时间，支持搜索、筛选与本地标记完成。
- Windows 端提供桌面小组件、后台同步、系统托盘与外观设置。
- Android 端提供任务列表和桌面小组件。
- Windows 的大肥鱼提醒：点击宠物显示待办数量和最紧急的三项；无待办时保留原有余额提示。

## Windows：从源码构建

需要 Windows 10/11、Microsoft Edge、Node.js 22 或更高版本。PowerShell 中执行：

```powershell
powershell -ExecutionPolicy Bypass -File .\windows\desktop\Build.ps1
.\windows\CourseTaskPanel.exe
```

在面板中点击“Edge 登录”，完成学习通和课堂派认证后刷新。详细使用方法见 [Windows 指南](windows/README.md)。

## 启用大肥鱼提醒

需安装 DeepSeek Harness 桌面端及大肥鱼插件（已验证 1.0.7），并具备 Python 3.11+ 和 PySide6。确认课程面板已经同步后运行：

```powershell
cd integrations\dafeiyu
node install.mjs --dry-run
node install.mjs --install-deps
```

完全退出并重开 DeepSeek Harness 后点击大肥鱼。卸载运行 `node uninstall.mjs`，可先加 `--dry-run` 查看；插件更新后可能需要重新安装。该功能使用本机插件，不包含或重新分发宠物图片素材。补丁与插件 1.0.7 的代码结构绑定，其他版本可能无法应用。

## Android 构建

使用 JDK、Android SDK 的 build-tools 和 android.jar，向 `Build-Android.ps1` 传入 `-Jdk`、`-BuildTools`、`-AndroidJar`、`-BuildDirectory` 和 `-Apk` 路径。Android 端不包含大肥鱼交互。

## 数据与隐私

Windows 登录会话、任务缓存和 Edge 资料保存在 `%LOCALAPPDATA%\CourseTaskPanel`，不会放入仓库。大肥鱼功能仅读取本地任务与完成状态，不读取登录会话；任务刷新仍由面板负责。

## 目录与测试

- `windows/`：Windows 面板及采集源码
- `android/`：Android 应用源码
- `integrations/dafeiyu/`：大肥鱼安装、卸载与测试
- `docs/`：界面示例

大肥鱼安装器测试：`cd integrations/dafeiyu; npm test`。测试需要本地原始插件文件作为夹具，或指定 `CT_FIXTURE_HELPER` 与 `CT_FIXTURE_HELPER_PROCESS`。

## 许可

项目采用 MIT 许可，详见 [LICENSE](LICENSE)；相关第三方许可见 [licenses](licenses/)。
