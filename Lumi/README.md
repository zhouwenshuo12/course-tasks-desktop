<img align="right" src="Lumi/res/drawable/icon.png" alt="珍珠白配色的小白龙露米" width="112">

# 小白龙露米 Lumi 1.3 · 珍珠白版

露米是一只住在 Windows 桌面或 Android 悬浮窗里的小白龙。点一下和她互动，拖动可以换位置。散步、喝水、吃饼干和打盹都能离线体验。

[1.3 发布说明](https://github.com/zhouwenshuo12/course-tasks-desktop/releases/tag/lumi-v1.3) · [独立源码包](https://github.com/zhouwenshuo12/course-tasks-desktop/releases/download/lumi-v1.3/Lumi-Source-1.3.zip) · [MIT 许可证](../LICENSE) · [反馈问题](https://github.com/zhouwenshuo12/course-tasks-desktop/issues)

## 下载 1.3 公开测试版

| 平台 | 下载 | 第一次使用 |
| --- | --- | --- |
| Windows 10 / 11 | [Lumi-Windows-1.3.exe](https://github.com/zhouwenshuo12/course-tasks-desktop/releases/download/lumi-v1.3/Lumi-Windows-1.3.exe) | 需要 .NET Framework 4.8。退出旧版后打开程序，单击显示菜单，右键退出。 |
| Android 8 及以上 | [Lumi-Android-1.3.apk](https://github.com/zhouwenshuo12/course-tasks-desktop/releases/download/lumi-v1.3/Lumi-Android-1.3.apk) | 安装后允许显示在其他应用上层，开启悬浮桌宠。原地长按 0.9 秒关闭。 |

Windows 程序未签名。下载后可在文件所在目录运行 PowerShell 命令 `Get-FileHash .\Lumi-* -Algorithm SHA256`，与 [SHA-256 校验清单](https://github.com/zhouwenshuo12/course-tasks-desktop/releases/download/lumi-v1.3/SHA256SUMS.txt) 逐项比较。若校验值不同，请勿运行。

如果 GitHub 下载较慢，可以使用[夸克网盘备用链接](https://pan.quark.cn/s/0d55d07d0dd4)获取 EXE 和 APK。

构建与测试命令均从本说明文件所在的目录执行。

## 项目与状态

| 源文件 | 作用 |
| --- | --- |
| Lumi/Lumi.csproj、Lumi/Lumi.cs | Windows 工程、入口、透明窗口、帧序列、插值、额度卡片 |
| Lumi/Behaviour.cs | 状态调度、视线、鼠标输入、立绘映射 |
| Lumi/Tools.cs | 九项环形菜单、系统菜单、专注、问候、资源提醒、对话框 |
| Lumi/Quota.cs | 定位 Codex CLI、通过标准输入输出请求额度、解析周期 |
| Lumi/Chat.cs | Responses API、消息历史、用量与速率限制解析 |
| Lumi/Home.java、Lumi/FloatPet.java、Lumi/Companion.java | Android 主界面、悬浮服务、触摸和动作 |
| Lumi/AndroidManifest.xml、Lumi/res、Lumi/lumi.ico | 移动端权限、图标和 Windows 图标 |
| Lumi/assets | 原图和四张 3 × 2 透明图集 |
| win.sh、build.sh、check.sh | 跨平台构建环境脚本和离线测试入口 |
| test.cs、test-chat.cs、mock/codex.exe | 测试程序及模拟 CLI |
| README.md、SHA256SUMS | 使用说明及安装包校验值 |

Windows 的 Mode 管理四个状态。Rest 时呼吸、眨眼并根据指针方向切换视线。Act 播放短动作，完成后回到 Rest。Drag 优先中断旧动作，释放时限制在主屏工作区并回弹。Sleep 保持蜷睡，移动鼠标或点击唤醒。每次中断都会更新 generation，避免过时的回调打断新动作。气泡用独立序号管理。

鼠标离开桌宠且没有与其交互约 31～36 秒后，露米开始随机活动，之后间隔 18～31 秒。约 3 分钟后睡觉。窗口最小化时暂停待机调度。鼠标在桌宠外移动可唤醒睡眠，但平时不重置桌宠的空闲计时。

## 操作与运行

- 单击上方两侧龙角、头部、身体、下方两侧尾巴区域，按位置切换表情和文字，同时打开环形菜单。命中区域按比例近似划分。菜单包含摸头、喂食、喝水、散步、对话、专注、小睡、收起、设置。9 秒自动收起。最小化后点任务栏恢复。
- 第一次松开鼠标启动系统双击计时。第二次按下取消待处理单击，松开时眨单眼并查额度。拖动超过 5 个设备无关像素进入 Drag，避免触发单击。右键点击角色直接退出。点“•••”或环形菜单的“设置”可调整大小、透明度、置顶、提示音与自启。自启仅在用户选择时修改当前用户的 Windows 登录启动项，再点可撤销。移动 EXE 前先关闭自启。
- 专注为 25 分钟，再点专注或倒计时可取消。程序退出会取消计时。整点报时含晨间、午间、深夜问候。每 15 秒在本机检查 CPU、内存和电量，CPU 超过 90%、内存达到 90%、未接电且电量不超过 20% 时可触发提醒，冷却 20 分钟。静音只控制提醒音。
- 额度卡片需要官方 Codex CLI（https://developers.openai.com/codex/cli/）。安装后重启露米，点“•••”，选择“关联 ChatGPT · 官方 CLI 登录”，在官方页面完成登录。已登录可直接双击。CLI 路径需可从 PATH 或常见 npm 安装目录定位。可选每 10 分钟刷新。上次结果仅在当前进程内保留。
- Quota.Run 启动 codex app-server，调用 account/rateLimits/read。Quota.Format 优先读 rateLimitsByLimitId.codex，回退 rateLimits，计算剩余百分比并按本地时间显示重置时间。进度条对应首个返回周期。账号实际适用范围以 ChatGPT 设置中的用量为准。官方用量按钮打开 https://chatgpt.com/codex/settings/usage ，若链接跳转到主页，请进入设置 → 用量。
- API 对话单独计费。仅在自己的电脑上为运行进程配置 OPENAI_API_KEY，重启后单击 → 对话，回车发送，Esc 收起。默认 gpt-5-mini，可用 LUMI_MODEL 更换兼容 Responses API 的模型。发送内容包括当前消息及内存中的最近三轮对话，store 设为 false。程序不在本地保存聊天记录。不要在聊天框输入密钥或密码。
- API 使用情况来自上次对话响应的 usage.total_tokens 和可用的 x-ratelimit-remaining-requests / tokens 响应头，带时间戳。它们不表示账户资金余额。查询额度不会发送 API 聊天请求。可在 Chat.Parse、Quota.Format 适配新字段。
- Windows 源码在安装 .NET 桌面开发工作负载和 .NET Framework 4.8 开发包的 Visual Studio 2022 中打开 Lumi/Lumi.csproj，按 F5。也可在已配置的 Windows 环境运行 dotnet build Lumi/Lumi.csproj -c Release。

## 替换立绘

Windows 可在 EXE 旁建立 sprites 文件夹，按下表放入同名透明 PNG，重启加载。建议正方形 512 × 512 或更高分辨率，统一脚底、脸部和中心线。未提供的姿势继续使用内置图集。映射见 Behaviour.cs 的 STATE_IMAGES。

| 动作 | 文件名 |
| --- | --- |
| 休息与视线 | idle.png、blink.png、left.png、right.png |
| 互动 | drag.png、horn.png、happy.png、tail.png、wink.png |
| 休息动作 | yawn.png、stretch.png、sleep.png |
| 饮食 | cup.png、sip.png、cookie.png、chew.png |
| 步态播放顺序 | pause.png、knee.png、stride.png、heel.png、stand.png、step.png |

上表 22 个姿势均有内置资源。可继续绘制半闭眼、抬杯中间帧、翅膀收展、发梢摆动和嘴型，它们需要在代码里增加帧序列。当前采用逐帧立绘和插值，没有 Live2D 骨骼或配音。

## Android

打开应用，允许显示在其他应用上层后开启悬浮桌宠。原地长按悬浮角色 0.9 秒可关闭桌宠，拖动或多指触摸会取消本次长按。点通知可返回设置。角色上方不常驻标签，互动气泡显示约 2.4 秒，手记显示 6 秒。手机端有单击随机互动、双击查看额度、拖动与回弹、眨眼、随机待机和睡眠。主界面可直接触发喝水、散步和喂饼干。单击唤醒。部分系统会限制悬浮窗或后台运行。

双击默认用外部应用打开官方用量页，需登录对应账号。取消勾选后查看本机手动记录，未记录会回到应用。手记不联网、不自动更新。Android 版未包含桌面端环形菜单、CLI 登录、API 对话、番茄钟和电脑监控。更换图片需保持图集布局并重新构建。

## 从源码构建
在 Linux 下于解压目录运行命令。商用发布应使用自己的签名并完成设备测试。

- Windows 构建脚本 win.sh 使用 sdk/dotnet (.NET 8 Runtime)，sdk/tasks/netcore (Microsoft.Net.Compilers.Toolset 4.9.2)，sdk/build/.NETFramework/v4.8 (Microsoft.NETFramework.ReferenceAssemblies.net48 1.0.3)。将 NuGet 包解压到 sdk 后运行 bash win.sh。
- Android 构建脚本 build.sh 使用 Java 21、zip、sdk/ecj-3.38.0.jar、sdk/android-15（Android Build Tools 35.0.0）、sdk/android-35（Platform 35）。设置环境变量 PASS 作为自己的签名库密码后运行 bash build.sh。请自行保管生成的 signing.jks。自编译包与本测试包签名不同。
- test.cs 和 mock/codex.exe（Python 文本脚本）用于测试额度逻辑。用 .NET 8 编译 test.cs 和 Lumi/Quota.cs 为控制台程序，在 Linux 测试进程的 PATH 首位加入 mock 目录运行。模拟数据仅用于测试，未打入应用。

在上述 .NET 8 和 Roslyn 环境运行 bash check.sh 可执行两组离线测试。模拟 CLI 需要 Python 3。源码包不含 SDK、签名密钥或 API 密钥。
