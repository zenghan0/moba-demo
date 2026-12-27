# moba demo

用 Unity 做的单人 MOBA 小游戏：选一个英雄，和电脑一对一，沿着 Z 字形的兵线推掉对方基地。出于兴趣和学习编程而做。

## 怎么玩

不想装 Unity 的话，在 Releases 里下载 `moba demo.zip`，解压后双击 `moba demo.exe`（64 位 Windows 10 或 11）。zip 里有更详细的操作说明。

- **目标：** 按顺序拆掉防御塔、召唤水晶、基地
- **英雄：** 骑士、弓手、法师
- **地图：** 苍翠森林、霜痕冰川、暗影孤岛
- **其他玩法：** 野怪增益、基地商店、神秘商店和佣兵、侧路的符文开关、守水晶和基地的守护者

| 按键 | 作用 |
|---|---|
| 鼠标右键 | 移动、攻击 |
| Q W E R | 技能 |
| A / S | 攻击移动 / 停下 |
| B / D | 回城 / 传送 |
| Y / 空格 | 锁定镜头 / 镜头回到英雄 |
| Esc | 菜单和音乐音量 |

## 用 Unity 打开

1. 安装 Unity **6000.6.3f1**，用的是 URP 渲染管线。
2. 在 Unity Hub 里添加这个文件夹。第一次打开要导入素材，会比较久。
3. 打开 `Assets/Scenes/LaneDemo.unity`，按播放。
4. 菜单“打包 / 2 生成 exe”可以生成 Windows 程序。

代码在 `Assets` 下，`Assets/Editor` 里是搭地图、界面和打包用的菜单工具。

## 素材来源

| 素材 | 作者 | 许可 |
|---|---|---|
| KayKit Adventurers、Medieval、Skeletons 模型 | [Kay Lousberg](https://www.kaylousberg.com) | CC0 |
| [The Field Of Dreams](https://opengameart.org/content/the-field-of-dreams)（选人界面） | pauliuw | CC0 |
| [Medieval: The Bard's Tale](https://opengameart.org/content/medieval-the-bards-tale)（苍翠森林） | RandomMind | CC0 |
| [Icy Realm](https://opengameart.org/content/icy-realm-seven-and-eight)（霜痕冰川） | cynicmusic（The Cynic Project / pixelsphere.org） | CC0 |
| [Mysterious Ambience](https://opengameart.org/content/mysterious-ambience-song21)（暗影孤岛） | cynicmusic（The Cynic Project / pixelsphere.org） | CC0 |

自制学习项目，和任何商业游戏的官方无关。
