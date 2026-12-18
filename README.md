# Kero Canvas

A Windows desktop client for Canvas LMS with separate school and personal sessions. The dashboard is in Simplified Chinese.

Kero Canvas 可以同时打开 AACC 学校账号和一个个人 Canvas 账号。两个窗口各自保留登录状态，首页按账号显示课程、当前成绩和待办作业。

![Kero Canvas 首页，截图使用示例数据](preview.png)

## 开始使用

1. 在 Windows 10 或 11 x64 上准备好 .NET Framework 4.8 和 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。
2. [下载 Windows x64 便携版](https://github.com/Jkeroromk/Kero-Canvas/releases/latest/download/Kero-Canvas-win-x64.zip)，完整解压后双击 `Kero Canvas.exe`。请保留同目录的 DLL 文件。
3. 选择「AACC 学校」登录，或点「个人 Canvas」并填写自己信任的 Canvas 课程网址。应用只保存网址的域名。登录前请核对地址栏中的域名。
4. 首次登录后点击「同步课程」。点击课程卡片进入课程页面，也可以通过「全部课程」查看完整列表。

关闭窗口会最小化到系统托盘。右键托盘图标可退出对应窗口。退出后网站可能仍保留登录状态。在共用电脑上请先点击「清除登录」，两个窗口需要分别操作。

课程下方的「校园资源与社群」可折叠。应用按课程代码和名称识别咨询、辅导和社群入口。尚未出分的课程仍可显示在「我的课程」。

点击课程卡片即可在 Kero 内查看作业、成绩、学习模块和公告。作业日历按本地时间整理待办，收件箱可阅读会话。文字摘要会省略图片、附件和部分格式。请通过原文入口核对要求、提交作业、参加测验或回复消息。课程列表和作业最多显示前 100 项，公告和收件箱最多显示前 50 项。

## 自动发布

PR 合并到 main 后，[Windows Release](https://github.com/Jkeroromk/Kero-Canvas/actions/workflows/release.yml) 会测试、编译并发布 Windows x64 ZIP 和 SHA256SUMS.txt。版本号采用 `v0.1.<工作流运行序号>`，可能跳号。直接推送和未合并的 PR 不会自动发布。需要手动发布时可在 Actions 中对 main 运行此工作流。

### 应用内更新

每次启动或从托盘重新打开时，应用会在后台向 GitHub 查询本仓库最新的正式 Release。查询不发送 Canvas 登录信息。你也可以从首页底部或托盘菜单选择「检查更新」。离线时自动检查会静默跳过。

有新版时，先保存两个窗口中正在编辑的内容，再确认更新。应用会下载 Windows x64 ZIP，核对 GitHub 提供的 SHA-256、文件清单和程序版本，然后替换程序文件，重新打开之前运行的窗口。账号目录不参与替换。安装目录必须可写，请保持文件名为 `Kero Canvas.exe`。校验用于检查下载完整性，程序本身未签名。

v0.1.3 及更早版本没有更新器，首次升级需要下载并解压新版。自行构建时可设置 `$env:TAG = 'v0.1.4'` 来指定版本号，默认开发版本为 v0.0.0。

## 从源码构建

在项目根目录打开 PowerShell。构建脚本使用 Windows 的 .NET Framework C# 编译器，首次运行会从 NuGet 下载指定版本的 WebView2 SDK 并校验 SHA-256。

```powershell
.\build.ps1
& ".\dist\Kero Canvas.exe"
```

如已安装 Node.js 20 或更高版本，运行 `node test.cjs` 可用模拟数据测试同步逻辑，无需学校账号。使用 `--test` 或 `--test --personal` 启动程序可在独立测试目录生成首页截图和测试结果。

## 数据与限制

- 使用 WebView2 在本机打开学校或个人网站。会话数据保存在 `%LOCALAPPDATA%\KeroCanvas` 下的独立浏览器目录。请勿分享该目录或在公开 Issue 中提供真实学号、成绩、登录链接或浏览器数据。
- 身份验证和登录有效期由学校与网站控制。应用不会绕过 MFA。更改个人网址会保留旧网站的浏览器数据，换账号前可先清除登录。
- 首页从当前 Canvas 站点读取个人资料、活跃课程和带有作业信息的待办。每个列表只读取第一页，每页最多 100 条。部分学校可能限制访问，成绩及截止日期请以 Canvas 原页面为准。
- 当前为预览版。已使用模拟数据测试，尚未验证真实双账号同步。此项目独立开发，与 AACC、Instructure 或 Microsoft 没有隶属关系。

## 许可

项目源码采用 [MIT 许可证](LICENSE)。Microsoft WebView2 组件适用其自身许可。构建脚本会把 SDK 的 LICENSE.txt 和 NOTICE.txt 复制到 dist，请在分发二进制包时一并保留。
