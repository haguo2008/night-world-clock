# 夜航世界钟 · Night World Clock

一款离线运行的 Windows 屏保和单文件网页时钟。主钟跟随电脑的本地时间，下方显示三个城市的时间和相对日期。默认城市为伦敦、纽约和东京，可从 37 个城市中另选。

[下载可运行版](https://github.com/haguo2008/night-world-clock/releases/latest) · [Windows 源码](NightClock.cs) · [网页源码](index.html) · [MIT 许可](LICENSE)

![夜航世界钟 Windows 版，黑底上显示本地时间、日期和伦敦、纽约、东京的时间](docs/preview.png)

## 快速使用

从 Releases 下载 `NightWorldClock-v1.0.0.zip`，解压后任选一个版本。GitHub 自动生成的 Source code 压缩包只含源码。

| | Windows 屏保 | 离线网页 |
| --- | --- | --- |
| 启动 | 双击 `夜航世界钟.scr` 预览 | 用浏览器打开 `夜航世界钟.html` |
| 选城市和亮度 | 右键文件，选择「配置」 | 移动鼠标或轻触屏幕，使用工具栏 |
| 退出 | 移动鼠标、点击或按任意键 | 退出全屏或关闭标签页 |
| 额外功能 | 主屏显示时钟，副屏保持黑色 | 一键全黑，点击或按键恢复 |

### 自动启动 Windows 屏保

1. 将解压出的 `.scr` 放在固定目录。右键选择「安装」，有些系统需先点「显示更多选项」。
2. 在「屏幕保护程序设置」中选中夜航世界钟，设置等待时间并点击「应用」。需要离开电脑后锁屏时，可勾选「在恢复时显示登录屏幕」。
3. 停用时，在同一窗口改选「无」或其他屏保，应用后再移除文件。可参考[微软的设置说明](https://support.microsoft.com/zh-cn/windows/experience/configure-a-screen-saver-in-windows)。

Windows 版使用 .NET Framework 4.8 和 WPF，无需浏览器。发布的 `.scr` 是未签名的可执行文件。可将以下结果与同一 Release 的 `SHA256SUMS.txt` 对照，或自行从源码编译。

```powershell
Get-FileHash -Algorithm SHA256 .\NightWorldClock-v1.0.0.zip
```

## 夜间显示

- 每分钟对时一次，每 5 分钟小幅移动时钟。亮度有 100%、78%、55%、35% 四档，仅影响时钟内容。Windows 默认 78%，网页默认 100%。
- 使用系统或浏览器时区数据处理夏令时和跨日。日间图标对应当地 06:00 至 18:00 之间的时段，未计算实际日出日落。
- 网页在后台、设置页或全黑时暂停时钟刷新。两个版本都不会阻止系统关屏或睡眠。长时间离开时，建议保留自动关屏。
- 无需联网。Windows 偏好保存在 `%LOCALAPPDATA%\NightWorldClock\settings.txt`，网页使用浏览器本地存储，两者分别保存。项目没有打包字体文件。

## 编译与测试

在装有 .NET Framework 4.8 的 64 位 Windows 上，从仓库根目录运行 PowerShell。编译使用系统自带的 C# 编译器，无需安装 NuGet 包。

```powershell
.\build.ps1
.\build.ps1 -Test
```

生成文件为 `dist\夜航世界钟.scr`。加上 `-Test` 会重新编译并测试城市换算、夏令时、跨年、城市交换、设置窗口、嵌入预览和退出行为。窗口测试需要图形桌面，会短暂打开并关闭测试窗口。

网页版直接打开仓库内的 `index.html` 即可。以下命令仅用于运行可选的浏览器测试，需要 Node.js 和 npm。

```sh
npm install --no-save --package-lock=false playwright
npx playwright install chromium
node tests/web.cjs
```

测试覆盖 5 种视口、时区切换、偏好保存、全屏、全黑及恢复。截图保存在 `dist/`。移动端采用模拟视口，未做手机真机测试或整机功耗测量。
