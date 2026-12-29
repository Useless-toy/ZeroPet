# 从源码构建零号桌宠

想直接使用桌宠，请下载 [Windows x64 便携版](https://github.com/Useless-toy/ZeroPet/releases/latest/download/ZeroPet-Windows-x64.zip)。下面的步骤供本地开发和打包使用。

## 环境

- Windows 10 / 11 x64，使用有图形桌面的登录会话。
- .NET 8 SDK 和 PowerShell 7。首次构建可能需要联网还原 Windows 运行时包。
- 桌宠采用 C#、WPF 和 Windows Forms 托盘组件。图像、图标和主题随程序打包，普通用户无需单独安装 SDK。

## 生成便携包并运行测试

在仓库根目录打开 PowerShell 7，运行

```powershell
.\build.ps1 -Verify
```

每次构建都会在 `artifacts` 下新建一个带时间的目录。脚本会发布独立的 x64 单文件程序，复制使用说明和第三方许可，再用这个程序生成表情包。运行结束后，在本次目录的 `release` 子目录中可以找到三个文件。

| 文件 | 内容 |
| --- | --- |
| `ZeroPet-Windows-x64.zip` | 零号桌宠.exe、使用说明和运行库许可 |
| `ZeroPet-Stickers.zip` | 三套服装共 9 个透明循环 GIF，每个 384 × 420 像素、35 帧 |
| `SHA256SUMS.txt` | 上述两个压缩包的 SHA-256 校验值 |

`-Verify` 会重新解压主包，比较 EXE 的哈希值，并用 `--qa --full-game` 运行完整测试。测试包括三套服装的可点击区域、GIF 解码、窗口和托盘、提醒、存档恢复、暂停与继续、30 秒游戏结算。测试使用独立的 `test/checks/test-profile` 目录。通过后查看 `test/checks/report.txt`，程序遇到异常时查看 `test/checks/error.txt`。

只打包时可以省略 `-Verify`。提交代码或分发新版本前，请用完整测试检查最终压缩包。

## 开发时运行

```powershell
dotnet run --project .\src\ZeroPet.csproj
```

正常启动会读取本机 `%LOCALAPPDATA%\ZeroPet`。若已有实例运行，程序会找回它并打开面板。需要独立测试时，使用上面的 `-Verify` 命令。

| 位置 | 用途 |
| --- | --- |
| [Program.cs](../src/Program.cs) 和 [Profile.cs](../src/Profile.cs) | 启动、单实例、状态存储、口令和定时提醒 |
| [PetWindow.cs](../src/PetWindow.cs)、[Contact.cs](../src/Contact.cs)、[StarToy.cs](../src/StarToy.cs) | 桌面窗口、触摸区域和抛星星互动 |
| [Assets](../src/Assets)、[Sprites.cs](../src/Sprites.cs)、[Doll.cs](../src/Doll.cs) | 内置立绘图集、图层和姿势 |
| [Desk.cs](../src/Desk.cs)、[Games.cs](../src/Games.cs)、[Looks.cs](../src/Looks.cs) | 面板、游戏、换装和相册 |
| [MotionSticker.cs](../src/MotionSticker.cs) 和 [Export.cs](../src/Export.cs) | 透明 GIF 编码、字幕和图片导出 |
| [Verify.cs](../src/Verify.cs) | 独立测试和界面截图 |

## 发布前检查

运行库版本变更时，核对 [运行库许可](../notices) 与实际构建使用的组件。向 GitHub Release 上传 `release` 目录下的三个文件，沿用原文件名，以便首页的最新版链接继续生效。存档、测试目录、截图中的私人内容和本地开发路径请勿随包发布。

[返回项目首页](../README.md)
