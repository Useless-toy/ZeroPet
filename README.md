# 零号桌宠 · ZeroPet

把《异环》的零接到 Windows 桌面。她会抬手等你击掌，追着星星跑，也会在你专注时安静读书。

**[下载 Windows 便携版 ↓](https://github.com/Useless-toy/ZeroPet/releases/latest/download/ZeroPet-Windows-x64.zip)**　·　[9 张 GIF 表情包](https://github.com/Useless-toy/ZeroPet/releases/latest/download/ZeroPet-Stickers.zip)　·　[版本记录](https://github.com/Useless-toy/ZeroPet/releases)　·　[使用说明](docs/manual.txt)

适用于 Windows 10 / 11 x64。运行环境已打包，解压后双击 **零号桌宠.exe** 即可。

![零的三套动态外观，原始服装、奶油粉围巾和金梅瑞雪](docs/images/outfits.png)

## 第一次见面

1. 下载上方的 **Windows 便携版**。如果从 [发布页](https://github.com/Useless-toy/ZeroPet/releases/latest) 进入，在 **Assets** 中选择 `ZeroPet-Windows-x64.zip`。GitHub 的 `Source code` 和 `Code → Download ZIP` 提供开发用源码。
2. 右键压缩包，选择「全部解压」。在解压后的文件夹里双击 `零号桌宠.exe`，稍等几秒，零就会出现在主屏幕右下角。
3. 趁零挥手时点一下她的掌心。错过了也没关系，右键选择「挥手 · 击掌」就能再来一次。

<p align="center">
  <img src="docs/images/hello.gif" width="29%" alt="穿着原始服装的零抬手击掌">
  <img src="docs/images/tea.gif" width="29%" alt="围着奶油粉围巾的零捧起热茶">
  <img src="docs/images/star.gif" width="29%" alt="穿着金梅瑞雪的零捧着星星许愿">
</p>

| 想做什么 | 试试看 |
| --- | --- |
| 和零打个招呼 | 轻点呆毛，摸摸头，或在她捧着热茶时点杯子。 |
| 换个位置 | 按住左键拖动，用滚轮调整大小。双击零打开面板，右键打开快捷菜单。 |
| 抛一颗星星 | 按鼠标中键，或在右键菜单选「抛颗星星」。星星弹起时还能抓住再甩出去。 |
| 玩一局 | 游戏室有星雨接力、默契翻牌和石头剪刀布。星雨接力每局 30 秒，切换窗口会自动暂停。 |
| 换装、做表情 | 在「衣橱与相册」搭配服装和饰品，选一个动作、加上文字，导出透明 PNG 或循环 GIF。 |
| 专心做事 | 在「日常陪伴」输入 `专注25`、`待办 整理照片` 或 `10分钟后提醒我喝水`，回车发送。 |

<details>
<summary>看看日常陪伴面板和衣橱</summary>

![日常陪伴面板，包含互动、状态和本地口令](docs/images/companion.png)

![衣橱与相册，包含三套服装、配饰和自定义立绘](docs/images/wardrobe.png)

</details>

## 常见问题

**找不到零，或者打开了鼠标穿透？** 双击任务栏通知区域的零头像，或再次运行程序。关掉面板后桌宠会留在桌面，完全退出请右键选择「退出零号桌宠」。

**需要联网吗？** 桌宠和口令均可离线使用。口令由本机规则解析，中文朗读使用 Windows 本地音色。待办、提醒和互动记录保存在 `%LOCALAPPDATA%\ZeroPet`。请在程序运行、电脑处于唤醒状态时使用即时提醒。

**升级如何保留记录？** 先退出旧版，备份上述存档目录，将新版解压到新文件夹再启动。移动程序后，请重新设置登录自启和快捷方式。卸载前先关闭登录自启，退出后删除程序文件夹即可。存档会保留在本机。

**如何核对下载？** 当前程序未做代码签名。请从本项目的发布页下载，在压缩包所在目录打开 PowerShell，运行下方命令，将结果与同一版本的 [SHA256SUMS.txt](https://github.com/Useless-toy/ZeroPet/releases/latest/download/SHA256SUMS.txt) 对照。

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath .\ZeroPet-Windows-x64.zip
```

## 源码与反馈

- [构建与测试](docs/build.md) · [C# / WPF 源码](src) · [运行素材](src/Assets) · [运行库许可](notices)
- [反馈问题](https://github.com/Useless-toy/ZeroPet/issues)时请附版本号、Windows 版本和复现步骤。截图请遮住私人信息，存档、待办和提醒内容请保留在本机。

零号桌宠是《异环》非官方同人作品。角色与原作相关权益归各自权利人所有。仓库提供桌宠源码和运行所需的适配素材。`notices` 中的许可适用于对应的第三方组件。
