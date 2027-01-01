<a id="top"></a>

<div align="center">
  <img src="assets/logo.png" width="112" alt="折纸高校标志">
  <h1>折纸高校 · Origami Campus</h1>
  <p><a href="README.md">English</a> · <strong>简体中文</strong> · <a href="README.zh-TW.md">繁體中文</a> · <a href="README.ja.md">日本語</a> · <a href="README.ko.md">한국어</a> · <a href="README.es.md">Español</a></p>
  <p><strong>把一所高校折到纸上，再走进这本立体书。</strong></p>
  <p>
    <a href="LICENSE"><img src="https://img.shields.io/badge/License-PolyForm%20Noncommercial%201.0.0-173451?style=flat-square" alt="许可证：PolyForm Noncommercial 1.0.0"></a>
    <img src="https://img.shields.io/badge/Unity-6000.7.1f1-226369?style=flat-square&logo=unity&logoColor=white" alt="Unity 6000.7.1f1">
    <img src="https://img.shields.io/badge/%E6%A0%A1%E5%8C%BA-7%20%E6%89%80%E9%AB%98%E6%A0%A1%20%C2%B7%2016%20%E4%B8%AA%E6%A0%A1%E5%8C%BA-AF3326?style=flat-square" alt="7 所高校 · 16 个校区">
    <a href="https://sangcodex.github.io/OpenUniGames/"><img src="https://img.shields.io/badge/WebGL-%E5%9C%A8%E7%BA%BF%E8%AF%95%E7%8E%A9-BC8936?style=flat-square" alt="WebGL 在线试玩"></a>
    <a href="https://github.com/sangcodex/OpenUniGames/stargazers"><img src="https://img.shields.io/github/stars/sangcodex/OpenUniGames?style=flat-square&color=864C34" alt="GitHub Stars"></a>
  </p>
  <p>
    <a href="https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1"><strong>下载 Mac 试玩版 · Apple Silicon</strong></a> ·
    <a href="https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/KiteClub.mp4">风筝社 55 秒实机</a> ·
    <a href="https://sangcodex.github.io/OpenUniGames/"><strong>在线试玩</strong></a> ·
    <a href="https://sangcodex.github.io/OrigamiCampusSite/"><strong>官方网站</strong></a> ·
    <a href="assets/demo/campus-tour.mp4?raw=true"><strong>看 30 秒实机短片</strong></a> ·
    <a href="https://www.bilibili.com/video/BV1cTUDzJEkX/">哔哩哔哩</a> ·
    <a href="https://youtu.be/s-3h1FhwT3I">YouTube</a>
  </p>
  <p>
    <a href="#快速开始">快速开始</a> ·
    <a href="#玩法亮点">玩法亮点</a> ·
    <a href="#已收录校园">已收录校园</a> ·
    <a href="#内容安全说明">安全说明</a> ·
    <a href="#参与共创">参与共创</a> ·
    <a href="#本地运行与构建">本地运行</a> ·
    <a href="#路线图">路线图</a> ·
    <a href="#常见问题">常见问题</a>
  </p>
  <p>
    <a href="assets/demo/campus-tour.mp4?raw=true"><img src="assets/demo/unfold.gif" width="736" alt="纸页摊开，飞翔门、教学楼、湖面和树木沿折痕立起。点击观看五校区实机短片"></a>
  </p>
  <p><em>晚风来信 · Unity 开发版实录</em><br>7 所高校 · 16 个校区 · 单人探索与双人合作</p>
</div>

还记得从教室走到食堂的那条路吗？下课铃一响，楼下就有人喊你。你说「先去吧」，走到校门口才发现，朋友还在等。

《折纸高校》是我出于个人爱好发起的非官方开源游戏项目。我想把这些日常折进一本立体书，和各地的同学、校友以及喜欢游戏的朋友一起玩，也一起创作。

> [!CAUTION]
> **禁止提交涉密或敏感院系信息，海内外高校一律禁止。** 请守住底线，不要搞得我们没有游戏玩；拿不准能否公开的内容一律不要提交。[查看说明](#内容安全说明)

## 快速开始

| 想做什么 | 从这里进入 |
| --- | --- |
| **风筝社与纸蛙** | [下载 Apple Silicon Mac 试玩版](https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1)。完整解压，保留应用同级的 `CampusPacks/` 文件夹。采用本地临时签名，未经 Apple 公证。 |
| 浏览器试玩 | [打开网页版](https://sangcodex.github.io/OpenUniGames/)，探索 7 所高校的 16 个校区。体验两项新玩法请使用 Mac 试玩版或 Unity 工程。 |
| 访问官网 | 打开[折纸高校官网](https://sangcodex.github.io/OrigamiCampusSite/)，查看项目介绍、在线试玩与版本下载。 |
| 先看实机 | [30 秒五校区短片](assets/demo/campus-tour.mp4?raw=true)为 Unity 开发版无声实录（720p，约 8.7 MiB）。顶部的哔哩哔哩和 YouTube 链接展示早期众创版。 |
| 玩开发版或参与开发 | 用 Unity **6000.7.1f1** 打开 [`unity/`](unity)，运行 [`Cover` 场景](unity/Assets/Scenes/Cover.unity)，体验全部 16 个校区与双人合作。见[本地运行与构建](#本地运行与构建)。 |

## 玩法亮点

### 风筝社

报到那天，你只带了一支笔。同桌把一张纸撕了一半给你。八页折完，你会知道另一半去了哪里。

**第一分钟可以这样玩。** 在 [Mac 试玩版](https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1) 或 Unity 工程里进入任一校区的**探索模式**。步行时按 **0** 或点小地图下的**风筝社**。按 **2**，再按 **D** 向右折。等邮戳合上，按 **F** 沿着印章走过的路剪一只鸢。选个颜色，在白点上划一笔，按**回车**带回校园。

<p align="center">
  <a href="https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/KiteClub.mp4"><img src="assets/demo/kite-club.gif" width="576" alt="用风筝圈住一封信，翻折纸页，剪出花纹，最后在校门口带着三只纸燕跑圈。"></a>
</p>

| 书页 | 试着这样玩 |
| --- | --- |
| **1 · 圈风收信** | 拖动或用 **WASD** 飞行。晚霞里一圈收两封信，阵雨里把乌云留在圈外。按住**空格**收线换位置，按 **R** 换阵风。 |
| **2 · 对折寄印** | 轻扫纸面、点纸边箭头或用 **WASD** 折纸。湿墨一起翻过去，对准同形虚框就会干。**Z** 撤销，**H** 提示，**[ ]** 翻页。 |
| **3 · 剪一只鸢** | 一刀开四朵花。**C** 换色，**X** 换剪口，**Z** 撤销整笔。放飞和拍照时，可以透过自己剪的孔看到风景。点**收起随行风筝**就能收线。 |

三页随时可玩。按 **P** 歇一会，按 **Esc** 回到原地。牵着风筝在空地上跑个圈，方的也行。等纸燕飞起来，站进圈里跳一下。每个校区藏着一句不同的回忆。回到校园后，按 **P** 打开相机，按**空格**拍照。

[下载 55 秒实机录像](https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/KiteClub.mp4) · [看校门合照](docs/playtest/kite-club/swifts.png) · [试玩记录与逐帧输入](docs/playtest/kite-club.md) · [参与玩法共创](https://github.com/sangcodex/OpenUniGames/issues/48)

### 等我一跳

选择**浙江工商大学 → 下沙校区**。新档从封面按 **1 → 1 → 回车** 就能走到斑马线旁。看看脚边那只小青蛙。

轻点**空格**照常跳。一直按到落地，脚下会折出一只纸蛙。用 **WASD** 或方向键瞄准，看纸花指向哪里。松手弹起，落地前再按住就能连跳。

停下来等一等。慢半拍的小红蛙带着纸条的另一半。到了镜湖，站在木桥南端偏西的岸边，向北瞄准。看到纸荷叶就能过湖。碰到荷叶时，试试按住反方向。

<p align="center">
  <a href="https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/OneHopBehind.mp4"><img src="docs/playtest/paper-hop/lotus.png" width="576" alt="荷叶小满和两只纸蛙一起在下沙校门口跳起，照片来自游戏相机。"></a>
</p>

[下载 32 秒实机录像](https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/OneHopBehind.mp4) · [纸蛙试玩记录](docs/playtest/paper-hop.md)

### 探索模式：一条路，从白天走到亮灯

在借阅证上从 **11 位可玩角色**中选一位伙伴：除了学生**阿笺**和四只纸猫（**橘邮**、**青苔**、**山茶**、**墨点**），还新增了**醒狮阿柑、观星鹿、荷叶小满、邮差狐、快门熊猫、飞行阿翼**六位纸艺同学。走过草丛时，纸叶会顺着脚步折下去，再慢慢弹回来。

| 浙工商大 · 教工路 | 云南大学 · 呈贡 |
| :---: | :---: |
| ![橘邮提灯经过教工路校区，两侧教学楼的窗户在夜里亮起](assets/demo/day-night.gif) | ![墨点跟着山茶跑过云南大学北门，穿过落花去赴晚饭之约](assets/demo/cats.gif) |
| 按 **N** 循环六种动态天空（白天 / 晚霞 / 蓝调 / 夜晚 / 极光 / 晨曦） | 按 **B** 跟着猫去吃晚饭 |

其中 15 个校区各有两道可选的晚饭。等金色折痕对准红印，按 **E** 盖上饭盒，看看这次收到了谁的回信。

<details>
<summary><strong>探索按键、纸上出行与四季邮路</strong></summary>

- **移动与视角**：**WASD** 移动，**Shift** 跑步，**空格** 跳跃。右键环视，滚轮缩放，**V** 切换正交俯视、斜俯视和近身 3D 视角。
- **第一人称**　在探索模式中按 **C** 进入第一人称，乘坐交通工具时可自由环视。再按 **C** 或 **V** 返回原镜头，再按 **V** 切换镜头。滚轮缩放，中键复位，**[** 和 **]** 调整鼠标灵敏度，也可在暂停菜单中调整。
- **地图、纸印、多层校园与取景册**：**M** 打开地图，**E** 互动或收纸印。在来访校区用 **F** 进出建筑，打开地图后按 **P** 翻阅纸印簿。在支持多层室内的华工与广财四校区，按 **L** 或 **Page Up / Page Down** 沿楼梯上下楼，按 **K** 查看校园活动、**Q** 读海报与寻迹互动，广财双校区按 **O** 打开昼夜取景册，沿途还藏有 **20 个纸艺互动彩蛋**（见[彩蛋说明](unity/Atelier/CampusEggs.zh.md)）。
- **换装与出行**：**U** 换装备，**G** 换校区，**T** 选出行方式，可步行、御剑、跳伞，或乘纸鹤、纸飞机和纸船。
- **四季邮路**：在下沙出发页按 **L** 进入四季邮路，折起十一座桥，收集四季邮票，与探索进度分开保存。

</details>

### 双人模式：末班车前

毕业照上有三个人的笔迹，画面里却只有两个人。还有一个人，当时站在镜头后面。

在浙江工商大学下沙校区，两个人从飞翔门出发，分头找回信件、交换暗号、放飞纸飞机，一起赶赴迟到的晚饭。四章共八站，最后点的菜会改变寄往云南大学的那封信。

<p align="center">
  <img src="assets/demo/glider.gif" width="520" alt="双人分屏实录。左侧寻光人操纵纸飞机穿越金环，右侧折风人赶到镜湖栈道接信">
</p>
<p align="center"><em>左边送风、穿环，右边赶往镜湖接信。要是风停了，就喊同伴再搭把手。</em></p>

**共用一副键盘**时，在双人模式选择《末班车前》，进入大厅按 **C**。左右两边各选好角色，分别按 **E** 和 **回车** 准备。看完一封信，两人一起翻页。

<details>
<summary><strong>双人按键、局域网联机与其他路线</strong></summary>

| 动作 | 左侧 · 寻光人 | 右侧 · 折风人 |
| --- | --- | --- |
| 移动 | `W` `A` `S` `D` | 方向键 |
| 互动、换图案、翻页 | `E` | `Enter` |
| 使用道具 | 按住 `Q` | 按住 `/` |
| 开始或停止引路 | `F` | `.`（句点键） |
| 跳跃 | `Space` | 右 `Ctrl` |
| 旋转镜头 | `R` / `T` | `[` / `]` |

按 **V** 切换视角，**Esc** 暂停。放纸飞机时，寻光人按住 **Q** 送风并用 **A / D** 控制方向，折风人按 **回车** 放飞，再到镜湖接信。

- **局域网联机**：需要两个同版本客户端。房主按 **H** 开房、按 **C** 复制邀请，同伴粘贴后按 **J** 加入。各用自己的 `WASD`、`E`、`Q`、`F`，由房主保存共同章节。只和信任的同伴分享邀请。
- **更多双人路线**：下沙还包含四章火水合作解谜《灯火来信》，以及局域网修桥划船寄信的《折桥同行》。

</details>

### 3D 软胶角色、校园拍照、社团小屋与 DIY 工坊

- **29 款全 3D 软胶角色、校园小动物与道具**：收录正统**奶娃**家族与校园小动物、互动道具，支持 **7 种动态表情（`Z`）**与 **6 种整活动作（`X`）**。
- **3D 校园拍照（`P`）与 100% 本地真人合影（`C`）**：支持 **3D 立牌**与**明信片画中画**两种合影构图，内置 **4 种色彩滤镜（`F`）**与 **4 款四角印章贴纸**；游戏内本地**相册（`L`）**支持一键装裱挂上社团小屋照片墙。
- **全 3D 社团小屋（`J`）**：拥有**北墙三框画廊照片墙**与自由家具布置，支持**局域网串门合拍**，实时**快捷聊天头顶气泡**在拍照模式中完整保留，并通过 `DiyPeerSyncService` 实现**局域网 DIY 资产自动 P2P 同步**。
- **本地 DIY 3D 工坊（`K`）**：支持直接导入本地 `.glb` / `.vrm` 角色模型、饰品与道具。

## 已收录校园

[Mac 试玩版](https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1)、Unity 工程和[线上网页版](https://sangcodex.github.io/OpenUniGames/)都已收录 **7 所高校、16 个校区**。当前分支 `web/` 目录里的静态导出仍有 15 个校区。

<details>
<summary><strong>展开查看全部 16 个校区与手册</strong></summary>

| 高校与校区 | 交付方式 | 特色场景 | 规模与模式 | 手册 |
| --- | --- | --- | --- | --- |
| 浙江工商大学 · 下沙 | 内置 | 飞翔门、玻璃金字塔、镜湖、花钟、图书馆 | 探索 / 双人 / 四季邮路 | 主舞台 |
| 浙江工商大学 · 教工路 | 内置 | 西区图书馆、博物馆、园林、天桥与东区 | 探索 | 内置 |
| 浙江工商大学 · 桐庐（杭州商学院） | 内置 | 可名湖、青春广场、教学组团与书院宿舍 | 探索 | 内置 |
| 广东工业大学 · 大学城 | 校区包 | 创新大道、团结湖、「工大魔方」、板球场 | 60 地点 / 14 室内 / 20 纸印 · 探索 | [GdutDxc.md](unity/Atelier/GdutDxc.md) |
| 广东工业大学 · 龙洞 | 校区包 | 芒果校道、圆广、教学大楼门洞、洞平湖栈道与绿头鸭 | 69 地点 / 17 室内 / 20 纸印 · 探索 | [GdutLongdong.md](unity/Atelier/GdutLongdong.md) |
| 广东工业大学 · 揭阳 | 校区包 | 北门框景、临湖书阶、环形图书馆、蓝色跑道 | 67 地点 / 19 室内 / 20 纸印 · 探索 | [GdutJieyang.md](unity/Atelier/GdutJieyang.md) |
| 广东工业大学 · 东风路 | 校区包 | 七号楼、工业设计展馆与纸风轮、环市东路花桥 | 63 地点 / 18 室内 / 20 纸印 · 探索 | [GdutDongfeng.md](unity/Atelier/GdutDongfeng.md) |
| 云南大学 · 呈贡 | 校区包 | 龙门道、泽湖黑天鹅、云山花田、钟楼、天文台 | 83 地点 / 22 室内 / 20 纸印 · 探索 | [YnuChenggong.md](unity/Atelier/YnuChenggong.md) |
| 云南大学 · 东陆 | 校区包 | 九五台阶、会泽院、至公堂、钟楼、银杏道纸松鼠 | 71 地点 / 23 室内 / 20 纸印 · 探索 | [YnuDonglu.md](unity/Atelier/YnuDonglu.md) |
| 华南理工大学 · 广州国际 | 校区包 | 棕榈中轴、E3 玻璃中庭图书馆、D3 圆窗、D1 屋顶花园、智核、长廊桥 | 63 地点 / 20 室内 / 78 层 / 20 纸印 · 探索 | [ScutGzic.md](unity/Atelier/ScutGzic.md) |
| 华南理工大学 · 大学城 | 校区包 | 文雅广场喷泉、八层图书馆、音乐厅、仁厚里、琴湖与生活区天桥 | 70 地点 / 23 室内 / 95 层 / 20 纸印 · 探索 | [ScutDxc.md](unity/Atelier/ScutDxc.md) |
| 广东财经大学 · 广州 | 校区包 | 南门红墙、钟楼、侨心桥、图书馆、正心广场 | 50 地点 / 22 室内 / 96 层 / 20 纸印 · 探索 | [GdufeGz.md](unity/Atelier/GdufeGz.md) |
| 广东财经大学 · 佛山 | 校区包 | 东门白拱、涟湖双桥、临湖图书馆、同心楼、有为书院 | 50 地点 / 21 室内 / 71 层 / 20 纸印 · 探索 | [GdufeFs.md](unity/Atelier/GdufeFs.md) |
| 西安外国语大学 · 长安 | 校区包 | 校务钟楼、多语种图书馆、教学连廊、世界之窗地球仪、樱花银杏、明德湖与终南山 | 62 地点 / 16 室内 / 20 纸印 · 探索 | [XisuChangan.md](unity/Atelier/XisuChangan.md) |
| 西安外国语大学 · 雁塔 | 校区包 | 1952 老教学楼钟塔、法国梧桐大道、汉学院、雁影荷塘、老礼堂与大雁塔远景 | 48 地点 / 14 室内 / 20 纸印 · 探索 | [XisuYanta.md](unity/Atelier/XisuYanta.md) |
| 北方工业大学 · 石景山 | Unity 校区包 | 古松园、毓秀园月亮门、博远桥 | 80 地点 / 39 纸印 · 探索 | [Ncut.md](unity/Atelier/Ncut.md) |

</details>

## 内容安全说明

- **严禁涉密与敏感院系信息（海内外一律禁止）**：无论国内还是海外高校，严禁提交任何涉密信息、内部资料或敏感院系信息（涵盖代码、图文、模型、分支、提交历史、Issue、PR 及附件）。大家只是想开开心心一起玩游戏，**请守住安全底线，不要搞得我们没有游戏玩。**
- **公开合法与审慎原则**：仅使用可公开传播的合法素材，遵守当地法律法规与校方规定，尊重隐私、肖像权与著作权。**拿不准能否公开时，直接不要提交**，也不要把原件上传供审核。维护者可直接要求修改、拒绝合并或移除违规内容。
- **非官方与艺术化声明**：本项目为个人非官方爱好作品，不代表任何高校立场；校名仅用于场景识别，不使用未授权校徽；场景为折纸艺术化表达，不用于现实测绘或导航。
- **高校及权利人反馈**：如发现内容失实、不宜公开或涉及侵权，请发邮件至 [aixiasang@163.com](mailto:aixiasang@163.com)，说明涉及的校区、页面或场景及处理诉求（**请勿附带敏感原件**），我们会及时核实并修正、替换或移除。

## 参与共创

你可以认领一整座校区，也可以从一只纸猫、一枚纸印、一处公共地标、修复问题或补充翻译开始。海内外高校与创作者均欢迎参与。

1. **遵守安全底线**：推送至自己的 Fork 前，先确认内容符合上方的[内容安全说明](#内容安全说明)。
2. **基于 `dev` 开发**：Fork 仓库，同步最新 `dev` 并创建分支（如 `campus/your-university` 或 `fix/topic`）。
3. **遵循纸艺规范**：新校区独立成页，保留纸底、折痕、纸厚与可编辑模型，按[制作手册](unity/Atelier/Delivery.md)接入并完成本地测试。
4. **向 `dev` 提交 PR**：提交前再次同步 `dev`，向 **`dev`** 发起 PR，说明改动、公开参考来源与验证结果。请勿直接向 `main` 提交或推送。

<details>
<summary><strong>仓库结构与分支约定</strong></summary>

| 路径 / 分支 | 说明 |
| --- | --- |
| [`unity/`](unity) | Unity 6000.7.1f1 工程与 `Atelier/` 美术配乐源管线。 |
| [`web/`](web) | v0.5.0 Unity `6000.7.1f1` WebGL 静态导出（基础包 + 12 个按需 `CampusPacks/`）。 |
| [`prompts/`](prompts/README.zh.md) | 多 Agent 协作提示词（[总控流程](prompts/controller)与各校示例）。 |
| [`assets/`](assets) | 标志、校区预览与实机演示素材。 |
| `main` / `dev` / `web` / `ideas` | `main` 存稳定版；**PR 请提至 `dev`**；`web` 发布网页试玩；[`ideas`](https://github.com/sangcodex/OpenUniGames/tree/ideas/ideas) 放设计与维护笔记。 |

</details>

## 本地运行与构建

<details>
<summary><strong>启动网页试玩（无需 Unity）</strong></summary>

[`web/`](web/README.zh.md) 为纯静态导出，保留 `Build/`、`CampusPacks/`、`StreamingAssets/`、`Flight.jpg` 与 `index.html` 的相对路径即可。使用支持 WebGL 2 与 WebAssembly 的桌面浏览器：

```sh
cd web
python3 -m http.server 8000
```

打开 <http://localhost:8000/>，或用桌面版 Chrome 直接打开 [`web/index.html`](web/index.html)。

</details>

<details>
<summary><strong>打开 Unity 工程、安装校区包与构建</strong></summary>

- 用 Unity **6000.7.1f1** 打开 [`unity/`](unity)，从 [`Cover.unity`](unity/Assets/Scenes/Cover.unity) 启动；编辑器也可直接打开 [`GdutDxc.unity`](unity/Assets/Scenes/GdutDxc.unity) 或 [`YnuChenggong.unity`](unity/Assets/Scenes/YnuChenggong.unity)。
- 通过编辑器的 **Foldbook** 菜单构建。桌面端内置浙工商大三校区。广工、云大、华工、广财、西外与北方工业大学可通过同级 `CampusPacks/` 离线安装，或设置 `CAMPUS_PACK_URL` 指向匹配的 HTTPS 目录。移除校区包会保留本地足迹、纸印与回信。
- 命令行自检与 macOS 构建（在 `unity/` 下执行，Windows 请切至 Windows x64 并改用 `Bind.PrintWindows`）：

```sh
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod CampusAudit.Check
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Letter.CheckCommunity -foldprofile "OCCheck$(date +%s)"
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod TandemDriver.CheckLetters -foldprofile "OCCheckDuo$(date +%s)"
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Bind.Print -buildOutput "$PWD/Build/Evening/OrigamiCampus.app"
```

更多打包、Blender 角色母版（[阿笺](unity/Atelier/Models/Student.blend)、[纸猫](unity/Atelier/Models/PaperCats.blend)、[晚风猫](unity/Atelier/Models/EveningCats.blend)）与验证细节见 [`unity/Atelier/Delivery.md`](unity/Atelier/Delivery.md)。

</details>

## 路线图

- [x] 全部 16 个校区的风筝社、八页折印故事、随行剪纸风筝与下沙纸蛙连跳
- [x] 十六座可探索纸艺校园（七所高校）、多层室内探索、二十项纸艺互动彩蛋、晚饭回信与下沙四季邮路
- [x] 29 款全 3D 软胶模型（奶娃家族、校园小动物与道具）、3D 校园拍照与 100% 本地真人合影、全 3D 社团小屋（局域网串门与 P2P DIY 同步）及本地 DIY 3D 工坊
- [x] 双人同屏与局域网合作（《末班车前》《灯火来信》《折桥同行》）
- [x] 可插拔校区包与可编辑 Blender 角色/建筑母版
- [ ] 发布多平台校区包官方 HTTPS 源，并更新网页试玩导出
- [ ] 扩展云南大学双人续章与有校方公开史料及授权的校史馆专题
- [ ] 持续接纳合规的海内外高校社区 PR

## 常见问题

<details>
<summary><strong>网页版和 Unity 开发版有什么区别？</strong></summary>

[线上试玩](https://sangcodex.github.io/OpenUniGames/)由 [web 分支](https://github.com/sangcodex/OpenUniGames/tree/web)发布，内置 3 个校区，另有 13 个按需加载的校区包，已包含北方工业大学。当前分支的[静态导出](web/README.zh.md)仍有 12 个校区包。风筝社、下沙纸蛙和局域网双人合作请使用 [Mac 试玩版](https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1)或运行 [Unity 工程](unity)。

</details>

<details>
<summary><strong>存档存在哪里？卸载校区包会丢进度吗？</strong></summary>

网页版存在浏览器本地数据中（避免无痕窗口或清缓存）；桌面版按校区独立保存在本机，卸载校区包只会清理资源缓存，足迹、纸印与回信均会保留。

</details>

<details>
<summary><strong>可以二次创作、录播或商用吗？</strong></summary>

本项目采用 **PolyForm Noncommercial 1.0.0** 并附加 **Claude 限制**。非商业性质的游玩、学习、研究与创作分享在许可范围内；商业使用需另行获得权利人书面授权；Claude、Anthropic 及代表其行事的个人或系统不得使用本作品。详见 [`LICENSE`](LICENSE)。

</details>

## 许可、合作与致谢

- **开源许可**：遵循 **PolyForm Noncommercial 1.0.0** 并附加 Claude 限制，全文见 [`LICENSE`](LICENSE)。
- **合作联系**：欢迎就高校文化展示、校庆定制、赞助与发行等事宜联系 [aixiasang@163.com](mailto:aixiasang@163.com)。
- **致谢**：感谢 [@ZedingZhang](https://github.com/ZedingZhang)（广东工业大学四校区、云南大学两校区、3D 角色体系重构与面部表情/搪胶着色/步态坐姿/DIY 人物导入管线）、[@Bozheng-Li](https://github.com/Bozheng-Li)（华南理工大学两校区、广东财经大学两校区、六种动态天空、第一人称环视、六位纸艺同学与四校区二十个纸艺彩蛋）及所有[社区伙伴](https://github.com/sangcodex/OpenUniGames/graphs/contributors)的共创，以及 [`xikhar/papercraft`](https://github.com/xikhar/papercraft) 提供的纸艺灵感。

## 写在最后

多年以后，我或许已经记不起那门课考了几分，却还记得图书馆窗外的晚霞，食堂里熟悉的味道，还有毕业那天没说完的话。

我想把它们折进一本书里。等你再翻开这一页，校门口那只猫还在，朋友也给你留了座。

<p align="center">
  <img src="unity/Assets/Studio/Resources/Stationery/EveningPostcard.png" width="560" alt="四只纸猫围着提灯吃晚饭，身后是湖面和飞翔门"><br>
  <em>游戏内晚饭明信片 · AI 辅助绘制。餐食、人物与书信均为游戏创作。</em>
</p>

**让每一所大学，都有属于自己的一页。**

—— 夏桑

<p align="right"><a href="#top">回到顶部 ↑</a></p>
