# 纸艺 UI/UX、三端交互与剪纸台 / 百校选校形式化建模规格书

> **文档编号**：`OC-MODEL-08`
> **对齐代码基线**：`dev` 分支 `84cb0d01`（5 所高校 · 12 校区，`ServiceCatalogZh.json` `schema = 3, revision = 10`；含 `00affc3f` 分组选校升级）
> **核心引用源码**：`unity/Assets/Paper.cs` · `unity/Assets/Stationery.cs` · `unity/Assets/Envelope.cs` · `unity/Assets/FoldingDesk.cs` · `unity/Assets/FrontCover.cs` · `unity/Assets/ReadingBreak.cs` · `unity/Assets/Flyleaf/Opening.cs` · `unity/Assets/Flyleaf/Resources/FlyleafZh.json` · `unity/Assets/Community/ReaderCard.cs` · `unity/Assets/Community/ServicePicker.cs` · `unity/Assets/Community/CampusServices.cs` · `unity/Assets/Community/Wardrobe.cs` · `unity/Assets/Community/PocketMap.cs` · `unity/Assets/Community/Touch/TouchDeck.cs` · `unity/Assets/Community/Touch/TouchFrame.cs` · `unity/Assets/Community/Touch/TouchPad.cs` · `unity/Assets/Community/Touch/TouchEntry.cs` · `unity/Assets/Exploration/ExploreJournal.cs` · `unity/Assets/Campuses/CampusStampBook.cs` · `unity/Assets/Tandem/TandemGui.cs` · `unity/Assets/Tandem/TandemDriver.cs` · `unity/Assets/LibraryTour/LibraryKeys.cs`
> **跨模型强绑定**：`01-cat-parametric-and-cv-model.md`（`CatPaperRecipe` 与离线 CV）· `03-narrative-dag-and-save-model.md`（一校三笺、白卡/米笺不交和类型与五域存档）· `04-coop-sync-and-camera-model.md`（无语音 6-bit 压印提示与 10s 合屏快门）· `05-zero-backend-codec-and-safety-model.md`（`OC-POST-v1` / `OC-CAT-v1` 短码、明信片 `OPM-v1` 打孔点阵与 `L0~L5` 降级）· `06-campus-ecosystem-schema-and-audit-model.md`（`<Scene>Life.json` 八大微生态插槽）· `07-cross-model-invariant-and-seam-audit.md`（`38-bit CatVisualCore` 与 `160-bit OC-CAT-v1` 统一裁决）

---

## 一、文具视觉语法、`1280×720` 逻辑画布与 `PaperViewport.Safe` 响应式几何模型

### 1.1 真实 IMGUI 文具绘制原语与双轨色板体系

现有客户端并非通用游戏菜单，而是由两套共享 `1280×720` 排版网格的轻量 IMGUI 文具渲染层构成：
1. **书信装帧轨（`Letter` 偏类家族）**：定义于 `unity/Assets/Paper.cs`、`unity/Assets/Stationery.cs`、`unity/Assets/Envelope.cs`、`unity/Assets/FoldingDesk.cs`、`unity/Assets/Flyleaf/Opening.cs` 与 `unity/Assets/Community/ReaderCard.cs`，服务于封面、借阅证、设置、双人大厅与剧情书页；
2. **手账探索轨（`ExploreJournal` 工具类）**：定义于 `unity/Assets/Exploration/ExploreJournal.cs`，服务于 `ServicePicker.cs`、`Wardrobe.cs`、`PocketMap.cs`、`CampusStampBook.cs` 与 `TouchPad.cs`。

后续新增的「折纸校猫剪纸台」「百校选校书架」及四大轻玩法覆盖层，**必须 100% 复用下列既定文具原语与纸墨色板，严禁引入现代圆角毛玻璃模态弹窗、霓虹渐变或无纸纹扁平白盒**。

#### 表 1-1：既有 IMGUI 文具原语统一映射表

| 文具原语 | 工程源码出处 | 几何与材质渲染机制 | 允许承载的界面语义 |
| :--- | :--- | :--- | :--- |
| **`Flyleaf`** | `Stationery.cs:32`, `ReaderCard.cs:37,91`, `ServicePicker.cs:17,226` | 全页衬纸底图 `Stationery/Flyleaf`（如 `Rect(73,45,1134,639)` 或 `Rect(167,35,946,645)`），覆盖于 `Dim(0.45~0.60)` 藏青幕布之上 | 全屏主书页（借阅证、折纸猫谱、选校书架、排版台） |
| **`CardStock` / `Card`** | `FoldingDesk.cs:12-19`, `ReaderCard.cs:102`, `ServicePicker.cs:16` | `Card()` 按宽高比自动分派 `Slip`（$w > 4.91h$）/ `CardStock`（$w > 1.97h$）/ `Petition`，三层叠印：底影 `(+3,+5,"71422b",.78)` + 纸芯 `(+1,+2,"e4b16c")` + 面纸 `col` | 伙伴卡片、校区折页项、展签、八音盒插槽卡 |
| **`TapeStrip`** | `ReaderCard.cs:38`, `FrontCover.cs:142,183`, `TandemGui.cs:33` | 半透明和纸胶带 `Stationery/TapeStrip`，可经 `AtAngle(centre, 4.4°)` 倾斜黏贴在书页上沿 | 页眉固定签、隐私安心纸签角贴、临时告示贴条 |
| **`Flag` / `Button`** | `Stationery.cs:57-72`, `ExploreJournal.cs:147-156` | `Flag()` 按宽度自动切换 `Band`（$w > 185$）或 `Stub`，悬停/选中投 `(+2,+3)` `Buckram` 影；`ExploreJournal.Button()` 按压下沉 `rect.y += 2` 且选中左侧画 `4 lu` 金条 `Gold` | 主次操作按钮、抽屉页签、拨片开关 |
| **`BookType` / `Face`** | `Opening.cs:101-107`, `Stationery.cs:43-53`, `ExploreJournal.cs:139-145` | `BookType()` 临时切用题签手写/书名体 `titleHand`；`Face()` 使用 `Paper.CampusFont`（macOS 优先 `PingFang SC`，其余平台绑定 `Type/NotoSansCJKsc-Regular`）且强制 `richText = false` | 页眉主标题、说明文字、活字排版正文 |
| **`Stroke` / `Fill`** | `Envelope.cs:13,16`, `ExploreJournal.cs:128-137` | `Stroke(a, b, w, c)` 先在纸面局部坐标旋转 `Atan2(dy, dx)` 再画实线，避免非均匀缩放畸变；`Fill()` 画水平/竖直分隔压线与下划线 | 压金分割线、硫酸纸矢量速写线、输入框焦线、进度条 |
| **`Tab` / `Dot` / `Crop`** | `ExploreJournal.cs:110-127`, `PocketMap.cs:54-84` | `Tab()` 带 `(+2,+3)` 暖棕投影；`Dot()` 用抗锯齿程序化圆贴图 `Diameter=48` 画邮戳点与摇杆圆；`Crop()` 用 `GUI.DrawTextureWithTexCoords` 局部裁切图集或 `RenderTexture` | 小地图窗、纸印图集、打孔纸带孔洞、3D 预览窗 |
| **`Hit` / `TouchEntry`** | `Stationery.cs:55`, `TouchDeck.cs:281-290`, `TouchEntry.cs:13-61` | 桌面走 `GUI.Button` 或 `ExploreJournal.Hit`（按下与抬起均落在同矩形内才触发）；触屏经 `TouchDeck.Button` 逆变换 `GUI.matrix.inverse` 验签；文本输入在移动端由 `TouchEntry` 顶部 `Rect(212,42,856,94)` 镜像条防软键盘遮挡 | 全端统一点击与防遮挡文本输入 |

#### 表 1-2：核心文具色板与 WCAG 2.1 对比度精确验算表

基于 `Paper.cs:5`、`Stationery.cs:9`、`Opening.cs:133` 与 `ExploreJournal.cs:9-14` 的精确十六进制色值，由相对亮度公式 $L = 0.2126 R_{\text{lin}} + 0.7152 G_{\text{lin}} + 0.0722 B_{\text{lin}}$ 与对比度 $CR = \frac{L_{\max} + 0.05}{L_{\min} + 0.05}$ 实算校验：

| 语义角色 | 源码常量 | Hex 色值 | 典型配对（前景 / 背景） | 实测对比度 | WCAG 等级与使用铁律 |
| :--- | :--- | :---: | :--- | :---: | :--- |
| **宣纸米白底** | `Paper.Cream` / `PaperWhite` | `#FFFBED` | 背景基准纸面 | — | 全站默认文具米笺与衬纸底色 |
| **史实档案白** | `ArchivalWhite`（新增） | `#FAFBFD` | `#173451` / `#FAFBFD` | **12.32 : 1** | **AAA**；校史馆史实白卡专用，色温显著冷于 `#FFFBED` |
| **书院藏青** | `Paper.Blue` / `Navy` | `#173451` | `#173451` / `#FFFBED` | **12.31 : 1** | **AAA**；主标题、史实正文、焦点按钮反色底 |
| **松烟墨色** | `Paper.Ink` | `#392536` | `#392536` / `#FFFBED` | **13.59 : 1** | **AAA**；正文长段落、输入字段文本 |
| **黛青油绿** | `Stationery.Petrol` / `Teal` | `#226369` | `#226369` / `#FFFBED` | **6.63 : 1** | **AA+ / AAA-Large**；副标题、墨水盂、出处链接提示 |
| **朱砂莓红** | `Stationery.Berry` / `Seal` | `#AF3326` | `#AF3326` / `#FFFBED` | **6.10 : 1** | **AA**；主行动印章、朱火折、原创故事水印、错误告警 |
| **装帧褐布** | `Stationery.Buckram` | `#864C34` | `#864C34` / `#FFFBED` | **6.55 : 1** | **AA+**；注释、次级说明、投影与未盖印章底字 |
| **压金黄铜** | `Opening.BrassInk` | `#BC8936` | `#BC8936` / `#FFFBED` | **2.99 : 1** | **仅限非文本装饰**（分割线/折痕框/徽章描边），**严禁用于正文文本** |
| **亮金焦点条** | `Paper.Gold` | `#FFD246` | `#FFD246` / `#173451` | **8.84 : 1** | **AAA**；藏青底快捷键提示、选中态左侧 `4 lu` 竖标 |
| **暖麦底卡** | `Stationery.Ghost` / `Wheat` | `#F6E5C2` / `#F6DCAB` | `#173451` / `#F6E5C2` | **10.27 : 1** | **AAA**；未选中卡片与抽屉底纸（配 `#AF3326` 亦达 `5.09:1` AA） |

---

### 1.2 `1280×720` 逻辑画布与 `PaperViewport.Safe` 响应式几何模型

精确对齐 `unity/Assets/Community/Touch/TouchFrame.cs:30-47` 的 `PaperViewport` 实现。设物理屏幕分辨率为 $(W_{\text{scr}}, H_{\text{scr}}) \in \mathbb{N}^2$，Unity 底层安全区（左下原点、$+Y$ 向上）为 $\text{safeArea} = (r_x, r_y, r_w, r_h)$，逻辑基准画布为 $(W_0, H_0) = (1280, 720)$（单位记为逻辑像素 $\text{lu}$）。

#### 1. 安全区 Y 轴翻转、各向同性缩放与拓展边界公式

1. **IMGUI 坐标系安全区矩形（左上原点、$+Y$ 向下）**：
   $$R_{\text{safe}} = \begin{cases}
   \bigl(r_x,\; H_{\text{scr}} - (r_y + r_h),\; r_w,\; r_h\bigr), & r_w > 0 \land r_h > 0 \\
   \bigl(0,\; 0,\; W_{\text{scr}},\; H_{\text{scr}}\bigr), & \text{otherwise}
   \end{cases}$$

2. **保比例无裁切缩放因子 $s$ 与居中原点偏置 $\mathbf{o} = (o_x, o_y)^\top$**：
   $$s = \max\!\left(0.01,\; \min\!\left(\frac{R_{\text{safe}}.w}{1280},\; \frac{R_{\text{safe}}.h}{720}\right)\right)$$
   $$\mathbf{o} = \begin{pmatrix} R_{\text{safe}}.x + \dfrac{R_{\text{safe}}.w - 1280 s}{2} \\[6pt] R_{\text{safe}}.y + \dfrac{R_{\text{safe}}.h - 720 s}{2} \end{pmatrix}, \qquad \mathbf{M}_{\text{gui}} = \begin{bmatrix} s & 0 & 0 & o_x \\ 0 & s & 0 & o_y \\ 0 & 0 & 1 & 0 \\ 0 & 0 & 0 & 1 \end{bmatrix}$$

3. **安全区在逻辑空间中的延展边界 `PaperViewport.Edges`**（定义异形屏出血区）：
   令水平/竖直冗余安全带宽度分别为 $\Delta_x = R_{\text{safe}}.w - 1280 s \ge 0$、$\Delta_y = R_{\text{safe}}.h - 720 s \ge 0$，则：
   $$R_{\text{edges}} = \left[-\frac{\Delta_x}{2s},\;\; 1280 + \frac{\Delta_x}{2s}\right] \times \left[-\frac{\Delta_y}{2s},\;\; 720 + \frac{\Delta_y}{2s}\right]$$
   - **书页主内容域（Content Safe Frame）** 强制约束于 $[0, 1280] \times [0, 720]$ 之内（留边 $\ge 24\text{ lu}$），确保任何纵横比下主画面完整可见、零裁切；
   - **HUD 与触控盘锚定域（Edge-Anchored Overlay Frame）**（如 `TouchPad`、`SketchViewfinder` 硫酸纸框、双人边缘压印徽章）锚定于 $R_{\text{edges}}$ 并施加边衬 $m_{\text{edge}} = 22\text{ lu}$，自动贴靠安全区四角而不漂浮在超宽屏中央；
   - **背景暗幕 `Dim()`** 覆盖全物理屏 $\bigl[-\frac{o_x}{s}, \frac{W_{\text{scr}} - o_x}{s}\bigr] \times \bigl[-\frac{o_y}{s}, \frac{H_{\text{scr}} - o_y}{s}\bigr]$（对应 `ExploreJournal.cs:116` 与 `Stationery.cs:39`），确保刘海/圆角外缘无漏缝。

4. **触点逆投影映射 `PaperViewport.Local`**（输入坐标 $\mathbf{p}_{\text{scr}}$ 为左下原点）：
   $$\mathbf{p}_{\text{local}} = \frac{1}{s}\left(\begin{pmatrix} p_{\text{scr}, x} \\ H_{\text{scr}} - p_{\text{scr}, y} \end{pmatrix} - \mathbf{o}\right)$$

#### 2. 移动端最小物理触控热区（$\ge 44 \times 44\text{ pt}$）下界与热区膨胀算子

设目标设备的逻辑点像素倍率为 $\rho_{\text{pt}}$（iOS `@2x`/`@3x`；Android 近似为 $\text{Screen.dpi}/160$，桌面端取 $1.0$）。任一逻辑矩形 $R_L = (x, y, w_L, h_L)$ 在物理屏幕上对应的逻辑点尺寸为：
$$(w_{\text{pt}}, h_{\text{pt}}) = \left(\frac{w_L \cdot s}{\rho_{\text{pt}}},\; \frac{h_L \cdot s}{\rho_{\text{pt}}}\right)$$

要严格满足 Apple HIG 与 WCAG 2.5.5 / Material 的 $\ge 44 \times 44\text{ pt}$ 最小触控热区硬约束，逻辑尺寸下界必须满足：
$$\min(w_L, h_L) \ge L_{44} \triangleq \frac{44\,\rho_{\text{pt}}}{s}$$

#### 表 1-3：七类典型三端屏幕 `PaperViewport` 实算几何矩阵

| 终端与屏幕形态 | 物理分辨率 $(W\times H)$ | 典型安全区 `Safe` (px) | $\rho_{\text{pt}}$ | 缩放因子 $s$ | 逻辑边界 $R_{\text{edges}}$ ($\text{lu}$) | $44\text{ pt}$ 对应逻辑尺寸 $L_{44}$ | 响应式布局策略 |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| **桌面 16:9 (1080p)** | $1920\times 1080$ | $1920\times 1080$ | $1.0$ | $1.5000$ | $[0, 1280]\times[0, 720]$ | $29.3\text{ lu}$ | 标准 `1280×720` 全满屏 |
| **桌面 16:10 (1440p)** | $2560\times 1600$ | $2560\times 1600$ | $1.0$ | $2.0000$ | $[0, 1280]\times[-40.0, 760.0]$ | $22.0\text{ lu}$ | 上下各 $40\text{ lu}$ 留白，暗幕满屏 |
| **带鱼屏 21:9 (UWQHD)** | $3440\times 1440$ | $3440\times 1440$ | $1.0$ | $2.0000$ | $[-220.0, 1500.0]\times[0, 720]$ | $22.0\text{ lu}$ | 主页居中，HUD 可贴 $R_{\text{edges}}$ |
| **平板 4:3 (iPad Air)** | $2360\times 1640$ | $2360\times 1600$ | $2.0$ | $1.8438$ | $[0, 1280]\times[-73.9, 793.9]$ | $47.7\text{ lu}$ | 标准行高 $\ge 51\text{ lu}$ 天然全达标 |
| **刘海/灵动岛手机 (iPhone 15 横屏)** | $2556\times 1179$ | $2202\times 1116$ | $3.0$ | $1.5500$ | $[-70.3, 1350.3]\times[0, 720]$ | **$85.2\text{ lu}$** | 激活 `CompactTouch` 热区膨胀与大行距 |
| **紧凑小屏手机 (iPhone SE 横屏)** | $1334\times 750$ | $1334\times 750$ | $2.0$ | $1.0417$ | $[-0.3, 1280.3]\times[0, 720]$ | **$84.5\text{ lu}$** | 激活 `CompactTouch`（同上） |
| **超长屏 Android (20:9 横屏)** | $2400\times 1080$ | $2240\times 1040$ | $3.0$ | $1.4444$ | $[-135.4, 1415.4]\times[0, 720]$ | **$91.4\text{ lu}$** | 激活 `CompactTouch`，摇杆与主钮外推 |

> **关键量化发现（对齐既有 `TouchPad.cs` 审计）**：
> 在紧凑横屏手机上，$44\text{ pt}$ 等价于 **$84.5 \sim 91.4\text{ lu}$**。现有 `TouchPad.cs:23,143` 的圆钮 `Coin`（直径 `88 lu` + `5 lu` 碰撞半径容差 = `98 lu`）完全达标；但既有 `Tile`（高 `57 lu`）与 `ServicePicker` 列表项（高 `51 lu`、步距 `62 lu`）在小屏手机上仅合 `26~29 pt`。为此建立**双层热区保障定理**：
> 1. **非密集控件（独立按钮/页签）施加无损热区膨胀算子 $\mathcal{H}_{\text{touch}}$**：保持优雅文具视觉矩形 $R_{\text{vis}}$ 不变，触控点击判定矩形自动向外扩张至：
>    $$R_{\text{hit}} = \operatorname{Expand}\!\left(R_{\text{vis}},\; \Delta_x = \frac{\max(0, L_{44} - w)}{2},\; \Delta_y = \frac{\max(0, L_{44} - h)}{2}\right) \cap V_{\text{voronoi}}(R_{\text{vis}})$$
>    其中 $V_{\text{voronoi}}$ 表示相邻按钮间的 Voronoi 中垂线裁剪，保证热区零重叠冲突；
> 2. **密集列表与抽屉（`TouchDeck.Enabled && L_{44} > 64\text{ lu}` 时自动激活 `CompactTouch` 排版档位）**：
>    - 选校书架与活字抽屉行高由桌面 `51~56 lu` 自动切换为 **`76 lu`（步距 `84 lu`，加 `4 lu` 上下 slop 达 `84 lu` $\approx 43.4\sim 44\text{ pt}$）**，同步收缩单屏可见行数 $K_{\text{desktop}} = 6 \to K_{\text{mobile}} = 4$ 并保持虚拟化滑动；
>    - 剪纸台 16 色色块由 `8×2` 桌面网格自动折页为 `4×2`（两页，每色块 `92×86 lu`），杜绝小屏误触。

---

### 1.3 “UI 即书桌文具” 审美律与 “IMGUI 只渲染不计算” 单向视图架构

#### 1. 五条“零现代弹窗感”硬审美律（Stationery Aesthetic Axioms）
- **AX-UI-01（纸质承载律）**：所有前景界面必须落在一张具象文具载体上——`Flyleaf` 衬纸、`CardStock` 卡片、硫酸纸取景框、牛皮纸借书卡或压痕票根；严禁纯黑/纯灰半透圆角浮窗。
- **AX-UI-02（墨色印章反馈律）**：状态反馈使用印泥着色、左侧 `4 lu` 压金条、偏移投影与按压下沉 `2 lu`，不使用脉冲霓虹光圈、现代加载旋转菊花（改用纸带展开水平进度条 `ServicePicker.cs:274`）或红点数字气泡。
- **AX-UI-03（拟物声画同源律）**：每次翻页、落印、选色、退回触发 `PaperAction(turnLeaf / crease / slipDrop / imprint)`，无现代电子提示音。
- **AX-UI-04（数字克制律）**：情感化微玩法（如《岁月重影》对齐度、八音盒氛围混音）禁止向玩家暴露冰冷的 `87.3%` 数值，以压金微光、折痕回弹与纸声代替；仅在客观资源管理场景（包体 `MiB`、纸印 `14/20`、史实核验日期 `2026-04-12`）使用精确数字。
- **AX-UI-05（单向分层铁律 — IMGUI 只渲染不计算）**：Unity IMGUI 的 `OnGUI()` 每帧触发 `Layout`、`Repaint` 及多次输入事件（典型 `2~4` 次/帧）。因此严禁在任何 `Draw()` / `OnGUI()` 中执行领域计算、磁盘 I/O、内存分配或 3D 状态写入！

#### 2. 单向视图状态机架构边界（Unidirectional View-Model Boundary）

```mermaid
flowchart LR
    subgraph InputLayer["Update() 阶段 1 · 统一输入采集"]
        KBD["Keyboard / Mouse"]
        PAD["Gamepad.current"]
        TCH["TouchDeck 虚拟键鼠\n(DefaultExecutionOrder -22500)"]
        UNIFY["PaperInputFrame\n(统一导航/确认/翻页/摇杆指令)"]
        KBD --> UNIFY
        PAD --> UNIFY
        TCH --> UNIFY
    end

    subgraph LogicLayer["Update() 阶段 2 · 纯状态归约与后台作业"]
        FSM["UI Controller & State Reducer\n(焦点环 / 选校筛选 / 剪纸配方校验)"]
        JOBS["后台/按需计算服务\n• 离线 CV 256x256 提色\n• RS(20,16) / OPM-v1 编解码\n• RenderTexture 脏帧渲染\n• 拼音虚拟切片预计算"]
        SNAP["Immutable UiFrameSnapshot\n(预分配定长结构体 / 字符串零拼接)"]
        FSM <--> JOBS
        FSM --> SNAP
    end

    subgraph ViewLayer["OnGUI() 阶段 3 · 纯投影文具渲染 (0 B GC)"]
        CMD["UiClickQueue\n(仅写回命中控件 ID 至下帧 Update)"]
        DRAW["ExploreJournal / Stationery\n只读投影 UiFrameSnapshot\n严禁 I/O · 严禁 LINQ · 严禁计算"]
        SNAP --> DRAW
        DRAW -.->|"Hit(rect) 仅投递 CommandId"| CMD
        CMD -.->|"下一 Update 消费"| FSM
    end
```

**`OnGUI()` 绝对禁止清单（写入 `CommunityAudit` 静态代码审查规则）**：
1. 禁止调用 `Resources.Load` / `File.Exists` / `JsonUtility` / `PlayerPrefs`（所有纹理与文案须在 `Awake` / 构造函数预载，复用 `Stationery.scraps` 字典）；
2. 禁止执行离线 CV 聚类、$\Delta E_{00}$ 量化、Reed-Solomon 编解码或 `OPM-v1` 图像识别；
3. 禁止执行 `schools.FindIndex` / 拼音正则搜索 / 列表全量排序（须在 `Update()` 变更筛选词时一次性重算 `VisibleSlice`）；
4. 禁止在 `OnGUI()` 内创建 `new GUIStyle`、`new List` 或高频字符串拼接（动态计数串按脏标记缓存为预格式化字符串，保证稳态 `0 B/frame` GC）；
5. 禁止直接修改 3D `Transform` / `MaterialPropertyBlock` / `AudioSource`（所有 `Hit()` 仅入队轻量 `UiCommand` 结构体，由同帧或次帧 `Update()` 统一消费并标记 `previewDirty`）；
6. 禁止调用 `Camera.Render()`（`Atelier` 3D 预览窗 `RenderTexture` 渲染严格置于 `LateUpdate()` 脏帧门控内执行）。

---

## 二、核心界面 1：「折纸校猫剪纸台（Origami Cat Atelier）」完整交互状态机与坐标线框

### 2.1 从借阅证翻页进入与三路入口隐私协议

基于 `unity/Assets/Community/ReaderCard.cs`（`CoverPage.Identity`，绘制于 `Flyleaf(167, 35, 946, 645)`），在借阅证右上书耳处新增一枚可翻折的书签耳 **`「折纸猫谱 · 认领校猫」`**（`Rect(988, 72, 148, 46)`，快捷键 `Tab` 组切页或手柄 `RB`），翻页后进入 `CoverPage.CatFolio`（折纸猫谱主页），呈三路入口卡：

1. **路径 A：`从照片折出本校小猫`（Photo-to-Origami）**：
   - **前置强制门控 — 本地照片隐私安心纸签（`PrivacyAssuranceSlip`）**：在调用系统原生文件选择器（Desktop `OpenFilePanel` / Mobile 原生相册 Sheet / WebGL `<input type="file" accept="image/*">`）**之前**，必须先由和纸胶带黏贴出一张独立的「隐私安心纸签」（`CardStock(260, 152, 760, 416)`），清晰陈述四条技术承诺：
     1. 选中的照片**仅在客户端易失内存中缩放为 $256\times 256$ 色块矩阵**，自动剥离全部 EXIF（拍摄地点、设备型号、时间）；
     2. **零磁盘原图落盘、零联网上传**（游戏无图床服务器）；
     3. 仅提取 6 层离散折纸剪纸编号（`38-bit CatVisualCore`）送入剪纸台，背景建筑与人物会被完全忽略；
     4. 若涉及校内敏感区域或他人入镜，仍建议优先拍近景猫咪或直接手拼。
   - 玩家点击主印章 **`「明白，从本机选一张小猫照片」`** 后方唤起系统选图；提取耗时 `< 18 ms`（异步分帧执行，若原图尺寸过大或解码失败，平滑回退至默认 `WarmGinger` 剪纸台，绝不报错崩退）。
   - 提取完成后依据 `MODEL-01` §3.5.1 的分槽置信度 $C_m \in [0, 1]$ 自动反馈：高确信槽位（$C_m \ge 0.72$）直接锁定；待确认槽位（$0.40 \le C_m < 0.72$）在对应抽屉耳亮起柔和 `BrassInk` 折痕标并将 Top-2/Top-3 候选项置顶；低置信度槽位（$C_m < 0.40$）中 `earSwitch` 强制回退 `IntactFoldedEar`（绝不误剪耳），`keepsake` 保持 `None`。
2. **路径 B：`手拼剪纸台`（Manual Atelier）**：直接以空米白/暖橘初态或“克隆本校任一已结缘校猫为模板”进入 6 层剪纸台。
3. **路径 C：`输入 OC-CAT 校友短码接猫`（Zero-Backend Import）**：
   - 支持两种零后端投递方式并列于同一张接猫卡片：
     - **粘贴 / 输入 32 位 `OC-CAT-...` 短码**（通过 `TouchEntry` 防遮挡输入条 + 一键粘贴按钮；词法层自动剥离 `-`/空格、`I/L→1`、`O→0`，经 `MODEL-05` `RS(20,16)` 自动修复 $\le 2$ 字节笔误并做内层 `CRC-16-CCITT` 验签）；
     - **导入《折纸校猫认领明信片》PNG**（客户端本地扫描底部票根 `OPM-v1` $8\times 24$ 亮度通道打孔点阵，译码瞬间同步奏响 `1.5 s` 八音盒和弦，若画质低于 `SNR 13.1 dB` 则温和引导手输底部短码）。
   - 译码输出严格遵循 `MODEL-05` §4.2 的 `L0~L5` 降级真值表：`L0` 直接安家并点亮 4 处地标；`L1`（目标校区未装包）与 `L2`（远方未知新高校）**照常 100% 预览并即刻解锁跨校扮演**，驻校挂入待安装队列；`L5`（校验失败）零落盘并提示「认领卡折痕模糊，请核对短码」。

### 2.2 「折纸校猫剪纸台」完整交互状态机（`stateDiagram-v2`）

```mermaid
stateDiagram-v2
    [*] --> IdentityCard : 借阅证 (CoverPage.Identity)
    IdentityCard --> CatFolioHome : 点击右上书耳「折纸猫谱」或手柄 RB
    CatFolioHome --> IdentityCard : Esc / 返回借阅证

    state CatFolioHome {
        [*] --> RosterGrid
        RosterGrid --> EntryChoice : 点击「+ 折一只本校小猫 / 接猫」
    }

    EntryChoice --> PrivacyAssuranceSlip : 入口 1 · 从照片折出本校小猫
    EntryChoice --> AtelierWorkbench : 入口 2 · 手拼剪纸台 (初始配方)
    EntryChoice --> ImportCodeSheet : 入口 3 · 输入 OC-CAT 短码 / 读明信片

    PrivacyAssuranceSlip --> EntryChoice : 取消 / Esc (零文件访问)
    PrivacyAssuranceSlip --> LocalCvExtracting : 确认安心纸签 → 系统原生选图
    LocalCvExtracting --> AtelierWorkbench : RAM 256x256 提色完成 → 立即释放原图缓冲
    LocalCvExtracting --> AtelierWorkbench : 选图取消或低质 → 安全回退默认暖橘配方

    ImportCodeSheet --> EntryChoice : 取消 / Esc
    ImportCodeSheet --> ImportPreviewCard : RS(20,16)+CRC16 通过 (L0/L1/L2/L3/L4)
    ImportCodeSheet --> ImportCodeSheet : L5 校验失败 → 温和提示「折痕模糊」(零落盘)
    ImportPreviewCard --> CatFolioHome : 确认「接进猫谱」→ 写入原始 160b 帧至 User/cat_roster.json

    state AtelierWorkbench {
        [*] --> Tab1_BaseStock
        Tab1_BaseStock --> Tab2_CoatPattern : 切抽屉 2 / RB
        Tab2_CoatPattern --> Tab3_PawsBib : 切抽屉 3 (自动触发前爪翻面预览)
        Tab3_PawsBib --> Tab4_FaceEyes : 切抽屉 4 (支持左右异瞳解耦)
        Tab4_FaceEyes --> Tab5_EarTail : 切抽屉 5 (切尾巴自动转 135 deg 背侧)
        Tab5_EarTail --> Tab6_Keepsake : 切抽屉 6 (校园轻信物限 1 件)
        Tab6_Keepsake --> Tab1_BaseStock : 循环回抽屉 1
    }

    AtelierWorkbench --> CatFolioHome : Esc (若有未保存改动弹文具折页二次确认)
    AtelierWorkbench --> SettlementSheet : 下一步 · 选定常驻校区与四时辰窝点

    state SettlementSheet {
        [*] --> PickCampusAndHaunts
        PickCampusAndHaunts --> PickTemperamentAndName : 校验 4 个 public siteId 均在公开白名单
        PickTemperamentAndName --> PickCampusAndHaunts : 返回调整窝点
    }

    SettlementSheet --> AtelierWorkbench : 上一步 · 返回微调剪纸
    SettlementSheet --> PostcardPressPreview : 印制《折纸校猫认领明信片》

    state PostcardPressPreview {
        [*] --> RenderingCard
        RenderingCard --> CardReady : 生成 1600x1000 PNG + OPM-v1 点阵 + 32位 OC-CAT 短码
        CardReady --> CardReady : 保存 PNG / 复制 OC-CAT 短码 / 切换设为当前化身
    }

    PostcardPressPreview --> SettlementSheet : 返回修改昵称或窝点
    PostcardPressPreview --> CatFolioHome : 完成安家 → 原子写盘 User/cat_roster.json + Maps/Explore/Mascots
```

---

### 2.3 低开销按需 `RenderTexture` 3D 实时旋转预览窗设计

剪纸台左栏提供真实的 3D 纸猫立体预览（含 `CatPaper.shader` 的 `_Grain` 纤维质感、叠层纸厚阴影、TNR 暖纸芯切口与麒麟尾折角），但必须严守移动端与 WebGL 2.0 帧率红线：

1. **隔离预览舞台（`AtelierPreviewStage`）**：
   - 在世界原点外安全偏移 $\mathbf{p}_{\text{stage}} = (0, -240, 0)\text{ m}$ 放置单个 `ModularCat` 实例（复用 `MODEL-01` 方案 A 共享只读 `sharedMesh` 池，网格内存增量 $0\text{ KB}$），挂载独立 Layer `PreviewCat`，使用单盏柔和主方向光 + 暖米背景色 `#F6E5C2`（无实时级联阴影，仅保留贴地椭圆软影 `shadow`）。
   - 预览相机采用正交等效近景透视（$\text{FOV} = 28^\circ$，距猫心 $d = 3.25\text{ m}$，看向 $(0, 0.78, 0)$），彻底消除透视畸变，便于玩家精细对比花斑与异瞳。
2. **分辨率分档与脏帧按需渲染（Dirty-Driven RT）**：
   - 桌面 / 高端平板：`RenderTexture` 为 `512×512`（`ARGB32`，`16-bit depth`，`MSAA 2x`，显存仅 `1.5 MB`）；
   - 低内存移动端（对齐 `Paper.cs:17` `systemMemorySize < 3500`）：降为 `384×384`（`MSAA 0x`，显存 `0.85 MB`）；
   - **渲染门控条件**：`previewCam.enabled = false` 始终关闭自动每帧渲染，仅在 `LateUpdate()` 满足下列布尔条件之一时调用一次 `previewCam.Render()`：
     $$\text{NeedRender} \iff \text{recipeDirty} \;\lor\; |\dot{\theta}_{\text{yaw}}| > 0.05^\circ/\text{s} \;\lor\; \text{posePreviewTimer} > 0 \;\lor\; \text{rtRecreated}$$
     稳态静止阅读抽屉时 **GPU 开销为 `0.00 ms`**；每次换色/换斑仅更新 `MaterialPropertyBlock` 里的 `half4 _CatPalette[8]` 与对应子部件 `sharedMesh` 引用，**单次刷新耗时 `< 0.08 ms`、`0 B` GC**。
3. **上下文联动自动转台与四态姿态校验**：
   - 拖拽左栏（或 `Q/E`、手柄 `R-Stick`）可 $360^\circ$ 旋转转台（阻尼时间常数 $\tau = 0.08\text{ s}$；`lowMotion` 开启时按 $45^\circ$ 离散步进无惯性滑行）；
   - **智能抽屉视角联锁**：切至「抽屉 3 · 爪垫」时自动触发一次短暂前爪轻抬姿态（清晰露出粉肉垫/黑豆豉）；切至「抽屉 5 · 尾巴」时平滑旋转至 $\theta_{\text{yaw}} = 135^\circ$ 背侧 $3/4$ 视图；切回「抽屉 4 · 面部异瞳」时平滑回正至 $\theta_{\text{yaw}} = 0^\circ$ 正脸特写；
   - 转台底栏提供 4 枚姿态检视钮：**`常坐`** / **`翻爪看肉垫`** / **`跳跃卷折`**（触发 `TurnPaper` `_Arc` 弯曲验收）/ **`看背尾`**。

---

### 2.4 「折纸校猫剪纸台」`1280×720` ASCII 线框图与精确坐标矩阵

#### 主工作台界面（`AtelierWorkbench` · `1280×720` 逻辑画布）

```text
+---------------------------------------------------------------------------------------------------+ (0,0)
|  Dim(#173451, 0.53)                                                                               |
|   +-------------------------------------------------------------------------------------------+   | (48,32)
|   | Flyleaf (48,32, 1184,656)               [==== TapeStrip (530,32,220,38) ====]             |   |
|   | [Marks/Cat] 折纸校猫剪纸台 · 6层拼贴                 [进度: ①剪纸 -> ②安家 -> ③印卡]  [× 返回]|   | y=54..104
|   | ------------------------------------ BrassInk (92,110,1096,2) --------------------------- |   | y=110
|   |                                                                                           |   |
|   |  +---------------------------------+   +-----------------------------------------------+  |   |
|   |  | CardStock 3D 预览框 (92,126)     |   | 6层剪纸抽屉页签耳 (516,126, 672,48)            |  |   |
|   |  |  W=404, H=404 (RenderTexture)   |   | [1底纸][2花斑][3爪胸][4五官][5耳尾][6信物]     |  |   |
|   |  |                                 |   +-----------------------------------------------+  |   |
|   |  |       /\___/\    (拖拽/QE旋转)   |   | 抽屉内容区 CardStock (516,182, 672,396)        |  |   |
|   |  |      (  o   o )  <-- 实时3D猫   |   |                                               |  |   |
|   |  |       (  =^=  )                 |   |  [当前层标题 + CV置信度安心提示条 (如有)]       |  |   |
|   |  |        /  |  \                  |   |                                               |  |   |
|   |  |  [< 左转 45°]      [右转 45° >] |   |  +------+ +------+ +------+ +------+          |  |   |
|   |  +---------------------------------+   |  | 选项1 | | 选项2 | | 选项3 | | 选项4 |          |  |   |
|   |  +---------------------------------+   |  +------+ +------+ +------+ +------+          |  |   |
|   |  | 姿态检验条 (92,538, 404,40)      |   |  +------+ +------+ +------+ +------+          |  |   |
|   |  | [常坐] [翻爪] [跃卷] [看背尾]    |   |  | 选项5 | | 选项6 | | 选项7 | | 选项8 |          |  |   |
|   |  +---------------------------------+   |  +------+ +------+ +------+ +------+          |  |   |
|   |                                        |  [二级子参数行: 如四爪白袜独立开关/左右瞳色分选] |  |   |
|   |                                        +-----------------------------------------------+  |   |
|   |  ------------------------------------ BrassInk (92,592,1096,2) -------------------------- |   | y=592
|   |  [返回重选入口]   [随机灵感]  [配方摘要: 暖橘·八字开脸·左耳TNR·麒麟尾]   [下一步：安家与起名 >] |   | y=608..658
|   +-------------------------------------------------------------------------------------------+   | (1232,688)
+---------------------------------------------------------------------------------------------------+ (1280,720)
```

#### 表 2-1：`AtelierWorkbench` `1280×720` 精确矩形坐标与 `38-bit CatVisualCore` 绑定表

| 控件 ID | 文具原语 | 逻辑矩形 `Rect(x, y, w, h)` | 绑定域 / `MODEL-07` 接缝 1 位段 | 三端交互与 `CompactTouch` 适配 |
| :--- | :--- | :---: | :--- | :--- |
| `AT_SHEET` | `Flyleaf` | `(48, 32, 1184, 656)` | 全页容器 | 内边距 $\ge 44\text{ lu}$，居中于 `PaperViewport` |
| `AT_TAPE` | `TapeStrip` | `(530, 32, 220, 38)` | 装饰胶带 | 顶沿居中，不拦截点击 |
| `AT_TITLE` | `BookType` + `Marks/Cat` | `(92, 54, 420, 48)` | 主标题 | 字号 `30`，`Blue` `#173451` |
| `AT_STEPS` | `Face` + 3 枚 `Dot` | `(540, 60, 460, 36)` | 步骤指示 `①剪纸 ②安家 ③印卡` | 当前步 `Berry` + 下划金线，点击可回退已走步骤 |
| `AT_CLOSE` | `Flag("Stub")` | `(1038, 56, 150, 44)` | 返回猫谱 | `Esc` / 手柄 `B`；`CompactTouch` 热区向上右扩至 `86 lu` |
| `AT_PREVIEW` | `CardStock` + `Crop(RT)` | `(92, 126, 404, 404)` | 3D 实时预览窗（`512×512` RT） | 左键/单指拖拽水平旋转；左/右下角内置 `44×44` 离散旋转耳钮 |
| `AT_POSES` | 4 × `Button` | `(92 + 103i, 538, 95, 40)` ($i=0..3$) | `常坐 / 翻爪 / 跃卷 / 看背尾` | 手柄 `Y` 循环切换；触屏下热区高扩至 `56 lu`（底边贴 `y=590`） |
| `AT_TABS` | 6 × `Flag("Stub")` | `(516 + 113i, 126, 107, 48)` ($i=0..5$) | 6 层剪纸抽屉切页 | 键盘 `1..6` 或手柄 `LB/RB` 循环；选中底端 `4 lu` `Berry` 印条 |
| `AT_DRAWER` | `CardStock` (`Ghost`) | `(516, 182, 672, 396)` | 抽屉主面板 | 内部严格承载 6 层离散参数（零自由文本框） |
| — 层 1 `底纸` | 16 色块网格 | 桌面 `4×4` (`152×72`) / 手机 `4×2×2页` (`152×148`) | `baseStock (4b)` (`0..15`) | 每色块带纸纹缩略 + 中文色名 + 形状编码；CV 建议标亮金角 |
| — 层 2 `花斑` | 12 拓扑格 + 8 副色圆盘 | 上 `4×3` (`152×64`) + 下 `8` 枚 (`74×56`) | `coatPattern (4b)` + `secondaryStock (3b)` | 选 `Solid (0)` 时副色行自动锁定置灰并归零 `000`（对齐 `MODEL-05`） |
| — 层 3 `爪胸` | 4 爪独立开关 + 4 领巾 + 2 肉垫 | 上 `4×1` 爪位图 + 中 `4×1` 领巾 + 下 `2×1` 肉垫 | `pawMask (4b)` + `chestBib (2b)` + `pawPadInk (1b)` | 切换肉垫色自动触发 `翻爪` 姿态 `1.6 s` |
| — 层 4 `五官` | 左/右虹膜 + 异瞳锁 + 4 眼型 + 鼻/记号 | 4 水平分段卡，每行高 `78 lu` | `eyeL(2b)+eyeR(2b)+eyeShape(2b)+nose(1b)+mark(2b)` | 默认开启「双眼同色」，拨开「鸳鸯异瞳」独立选左右圆纸珠色 |
| — 层 5 `耳尾` | 5 耳廓卡（含 TNR 科普注）+ 6 尾型卡 | 上 `5×1` (`122×128`) + 下 `3×2` (`204×78`) | `earSwitch (3b)` + `tailStyle (3b)` | 选左平剪/右V口显示温柔 TNR 科普小签；选尾自动转至 $135^\circ$ 背侧 |
| — 层 6 `信物` | 25 格翻页信物盒（每页 8 件，含「无」） | `4×2` (`152×136`) + 页码翻页条 | `keepsake (5b)` (`0..24`, 限 1 件) | 标注挂点图标（头饰/胸口/领结），即时装配至 `Socket_*` |
| `AT_BACK` | `Button` | `(92, 608, 172, 50)` | 返回重选入口 | 仅当改动过配方时弹文具折页二次确认 |
| `AT_RAND` | `Button` | `(276, 608, 148, 50)` | 随机灵感剪纸 | 在有效笛卡尔积内均匀抽样（`TealMoss` 除外），支持 `Z` 撤销 1 步 |
| `AT_SUMMARY` | `Face` (`Petrol`) | `(436, 612, 484, 42)` | 实时中文配方摘要 | 预格式化缓存字符串，零每帧分配 |
| `AT_NEXT` | `Flag("Band", Berry)` | `(932, 606, 256, 54)` | 下一步：安家与起名 | `Enter`（焦点不在抽屉格时）或手柄 `Start` 直达 |

#### 步骤 ②「安家与双词根起名 (`SettlementSheet`)」与步骤 ③「明信片印制 (`PostcardPressPreview`)」布局规格

| 界面阶段 | 左栏 `Rect(92, 126, 404, 452)` | 右栏 `Rect(516, 126, 672, 452)` | 安全与零后端不变量 |
| :--- | :--- | :--- | :--- |
| **② 安家与起名**<br>`SettlementSheet` | 3D 校猫静态半身定妆照 + **学籍印章选择器**（`在读驻校` / `毕业领养·朱砂印` / `纸上长留·压金印`）+ **4 种脾气卡**（`蹭腿迎客` / `高冷旁听` / `食堂蹲守` / `嗜睡晒太阳`） | • **常驻校区选择器**（复用选校数据，未装包标「客座待入驻」）<br>• **四时辰公共窝点 4 槽**（`昼 / 暮 / 夜 / 雨`，仅列出本校公开 `CampusSheet.sites` 白名单，雨天槽默认优先置顶连廊/门廊）<br>• **安全双词根起名器**：左侧前缀滚轮 `V_pre (128)` × 右侧主词根滚轮 `V_stem (128)`（`BlockedNickBitmap` 冲突组合自动置灰跳过）+ 底部折叠「仅本机可见备注 `localRemark`」（附朱砂签：`绝不写入短码`） | 物理隔离 `localRemark` 与 `OC-CAT-v1` 编码器；四窝点 100% 落在宏观公开地标，满足 `MODEL-05` 定理 5.2 |
| **③ 明信片印制**<br>`PostcardPressPreview` | 居中扩大画幅：`Rect(140, 124, 680, 425)` 等比展示 **`1600×1000`《折纸校猫认领明信片》**（上方立体猫照+校名+昵称+窝点，底部 `200 px` 压痕撕线票根嵌 `OPM-v1` $8\times 24$ 打孔点阵 + 压金 QR v3-Q + 32 位 `OC-CAT-...`） | 右栏操作区 `Rect(844, 124, 344, 425)`：<br>• `一键存为高清明信片 PNG`（写至 `Imported/Postcards/` 或系统分享面板）<br>• `复制 32 位校友接猫短码`（剪贴板 + 文具印章回执 `已复制`）<br>• 拨片：`即刻作为当前化身扮演` / `在校区中激活巡游`（受 `MODEL-07` 同屏自定义猫上限 `2` 槽位约束提示）<br>• 主钮：`完成安家，收入折纸猫谱` | 原始 `160-bit` 规范化帧原子落盘 `User/cat_roster.json`，并同步注册本校 `Maps/Explore/<scope>/Foldbook.Mascots.<Scene>.1.json` |

---

### 2.5 三端无死角焦点环拓扑（Focus Ring Topology）

为确保桌面键盘、手柄与触屏在「折纸校猫剪纸台」中**任意状态均可 100% 闭环操作且零焦点陷阱**，将 `AtelierWorkbench` 抽象为 4 个有序焦点区（Zone）构成的有向强连通环图：

```mermaid
flowchart LR
    Z0["Zone 0 · 抽屉页签耳\n(Tab 0..5)\nLB/RB 全局随时切换"]
    Z1["Zone 1 · 当前抽屉选项格\n(Grid r x c + 子开关行)\n方向键/左摇杆网格移动"]
    Z2["Zone 2 · 3D 预览与姿态条\n(转台旋转 + 4 姿态钮)\nQ/E 或右摇杆无需夺焦点即可转猫"]
    Z3["Zone 3 · 底栏行动条\n(返回 / 随机灵感 / 下一步)\nEnter 确认 · Esc 回退"]

    Z0 -->|"Down / Enter"| Z1
    Z1 -->|"Up (首行越界)"| Z0
    Z1 -->|"Down (末行越界)"| Z3
    Z1 -->|"Left (首列越界)"| Z2
    Z2 -->|"Right (末列越界)"| Z1
    Z2 -->|"Down"| Z3
    Z3 -->|"Up"| Z1
    Z3 -->|"Left (首项越界)"| Z2
    Z0 -.->|"Tab 顺序环"| Z1
    Z1 -.->|"Tab 顺序环"| Z3
    Z3 -.->|"Tab 顺序环"| Z2
    Z2 -.->|"Tab 顺序环"| Z0
```

**无死角焦点可达性断言**：
1. 任意时刻仅存在唯一高对比度焦点标（藏青反色 + 左侧 `4 lu` 亮金条 + 纸影偏移）；
2. 转台旋转（键盘 `Q/E`、手柄 `R-Stick`、鼠标左拖预览窗）作为**非抢占并行通道**，玩家无需离开抽屉格即可一边选毛色/尾巴一边旋转 3D 纸猫；
3. 键盘 `Esc` / 手柄 `B` 永远遵循确定性逐级退栈：`子参数聚焦 → 抽屉首页 → 未保存确认折页 → 猫谱主页 → 借阅证`。

---

## 三、核心界面 2：从 12 校区平滑扩展至 100+ 校区的「书签索引分组选校书架（Scalable School Picker）」

### 3.1 `00affc3f` 现役选校架构实证诊断（`84cb0d01` 5 校 · 12 校区基线）

对当前 `dev` 分支（`84cb0d01`）真实源码 `unity/Assets/Community/ServicePicker.cs`（`00affc3f` 分组选校升级）与 `unity/Assets/Community/CampusServices.cs`、`unity/Assets/Community/Resources/ServiceCatalogZh.json`（`schema = 3, revision = 10`）进行定量扩展性审计：

| 维度 | 现役代码基线（5 所高校 · 12 校区） | 扩展至 30 ~ 100+ 高校 / 150+ 校区时的瓶颈 | 形式化升级方案 |
| :--- | :--- | :--- | :--- |
| **目录容量硬上限** | `CampusServices.cs:125` 校验 `c.services.Length is <1 or >32`，增量合入也在 `entries.Count == 32` 截断 | 达到 33 个校区时 `Parse()` 直接抛出 `InvalidDataException` | 升至 `schema = 4`（完全兼容读取 `schema = 3`），上限放宽至 **`512` 校区 / `256` 高校** |
| **大区维度** | `s.region is <0 or >1`（仅 `国内高校` / `海外高校` 2 项），当前 12 校区全挤在 `region == 0` | 百校全部堆在单一大区下，首屏无空间归属感 | 保留 `region ∈ {0, 1}` 向后兼容，新增可选字段 **`geoZone ∈ {0..6}`**（`华东/华南/西南/西北/华北东北/港澳台/海外`，缺省按 `region` 映射） |
| **分页与导航复杂度** | `ServicePicker.cs:26` `const int PageSize = 4`，翻页靠 `MoreSchools` 单向「下一页」循环 | 100 所高校需点 25 次「下一页」，按键查找耗时 $O(N)$，首屏无法感知全貌 | 升级为 **大区纸签栏 + 校名侧边拼音索引耳 + 虚拟化滑动视口 + 即时首字母筛选**，定位任一高校降至 **$\le 3$ 次操作** |
| **校区进度信息密度** | 仅展示高校名、校区名、包体 `MiB` 与简要高亮 | 百校规模下玩家难以一眼分辨哪些学校已下载、盖了几枚纸印、三笺书签是否已弹起、驻了几只校猫 | 在校区二级折页卡片中内嵌 **4 枚轻量文具微徽章**（包态印 / 纸印比 / 三笺书签 / 校猫爪数），全部由只读摘要缓存 $O(1)$ 读取 |

---

### 3.2 「书签索引分组选校书架」四区联动布局（`1280×720`）

保留 `ServicePicker.cs` 既有的三页状态机结构（`Page.Catalog → Page.Begin → Page.Setup`），将首屏 `Page.Catalog` 升级为**「顶部大区纸签栏 + 左侧校名索引耳与高校虚拟列表 + 中栏校区二级折页卡 + 右栏校区卷宗详卡」**四区联动书架，首屏始终清爽克制：

```text
+---------------------------------------------------------------------------------------------------+ (0,0)
|  +---------------------------------------------------------------------------------------------+  | (48,36)
|  | Flyleaf (48,36, 1184,648)                                                                   |  |
|  |  切换高校 · 书签选校书架 (84,62)                  [探索模式]  晚归同学 / 橘邮  [🔍 / 搜索筛选] |  | y=62..102
|  |  ---------------------------- BrassInk (84,108,1112,2) -----------------------------------  |  | y=108
|  |  大区纸签栏: [全部 12] [华东 3] [华南 5] [西南 2] [西北 2] [华北 0] [海外 0]   [★ 仅看已装]  |  | y=118..156
|  |                                                                                             |  |
|  |  索引耳  高校书脊列表 (虚拟化 V=6)       校区二级折页卡片 (选中校)  | 校区详情卷宗 (772,172) |  |
|  |  (84)    (132,172, 276,374)             (424,172, 326,374)        |                        |  |
|  |  +----+  +---------------------------+  +----------------------+  |  [Places/Art 148x148]  |  |
|  |  |A-F |  |▌浙江工商大学          3校 |  |▌下沙校区    [随书附赠]|  |  长安校区               |  |
|  |  +----+  +---------------------------+  |  印 18/20  🔖● ● ● 🐾4|  |  多语种图书馆/樱花/明德湖|  |
|  |  |G-L |  | 广东工业大学          4校 |  +----------------------+  |                        |  |
|  |  +----+  +---------------------------+  | 教工路校区  [随书附赠]|  |  穿教学连廊看樱花与银杏， |  |
|  |  |M-S |  | 华南理工大学          1校 |  |  印 09/20  🔖● ○ ● 🐾2|  |  泛舟明德湖，远眺终南山。 |  |
|  |  +----+  +---------------------------+  +----------------------+  |                        |  |
|  |  |T-Z |  | 西安外国语大学        2校 |  | 桐庐校区    [随书附赠]|  |  已安装 / 18.4 MiB      |  |
|  |  +----+  +---------------------------+  |  印 04/20  🔖○ ○ ○ 🐾1|  |  [移除本机包，保留存档]   |  |
|  |  | ★  |  | 云南大学              2校 |  +----------------------+  |                        |  |
|  |  +----+  |  (滚动条滑块 6px 压金细轨) |  (超4校区同享虚拟滚动轨)  |  [展开进度条 / 提示文案] |  |
|  |          +---------------------------+  +----------------------+  |                        |  |
|  |  ---------------------------- Rule (84,562,1112,2) ---------------------------------------  |  | y=562
|  |  [返回模式 (84,578,162,50)]    [引导: 左右切高校/校区 · 上下选择 · / 拼音首字母直达]   [选择校区 (928,578,268,50)]
|  +---------------------------------------------------------------------------------------------+  | (1232,684)
+---------------------------------------------------------------------------------------------------+ (1280,720)
```

#### 表 3-1：`Scalable School Picker` (`Page.Catalog`) `1280×720` 精确矩形坐标表

| 区域 / 控件 | 逻辑矩形 `Rect(x, y, w, h)` | 设计细节与微徽章规格 |
| :--- | :---: | :--- |
| **大区纸签栏** `GeoTabs[0..6]` | `(84 + 124i, 118, 118, 38)` ($i=0..6$) | 依次：`全部`、`华东`、`华南`、`西南`、`西北`、`华北东北`、`海外`；空大区以 `Dull` 轻淡显示但保留位置稳定；选中态底部 `3 lu` `Seal` 印线 |
| **已安装滤片** `InstalledToggle` | `(968, 118, 110, 38)` | 文具别针开关：一键仅看本机随书/已下载校区（离线旅行极速切校） |
| **拼音搜索框** `SearchTrigger` | `(1086, 118, 110, 38)`（展开时向左滑至 `(796, 118, 400, 38)`） | 桌面按 `/` 或点击直输；移动端走 `TouchEntry` 顶部镜像条；空串时显示 `🔍 搜校名` |
| **校名侧边索引耳** `AlphaEars[0..4]` | `(84, 172 + 74i, 40, 68)` ($i=0..4$) | 竖排装帧纸耳：`A-F`、`G-L`、`M-S`、`T-Z`、`★常去`；点击或手柄 `LT/RT` 一键将高校虚拟列表锚定至该首字母段首项 |
| **高校虚拟列表** `SchoolViewport` | `(132, 172, 276, 374)` | 桌面单行高 `56 lu`、步距 `62 lu`（可见 $V=6$ 行）；`CompactTouch` 行高 `78 lu`、步距 `86 lu`（可见 $V=4$ 行）；右侧 `6 lu` `BrassInk` 细滚动轨；选中项左侧 `5 lu` `Seal` 竖印 + 右端小数字标校区数（如 `4校`） |
| **校区二级折页卡** `CampusViewport` | `(424, 172, 326, 374)` | 每张折页卡片高 `86 lu`、步距 `94 lu`（可见 $V=4$ 张，超 4 校区启虚拟滚动；右上角带 $10\times 10\text{ lu}$ 折纸三角折角纹）：<br>• **顶行**：校区名（`Navy/PaperWhite` `19px`）+ 右侧包态胶囊（`随书附赠` / `已安装` / `离线安装` / `可下载`）；<br>• **底行微徽章轨（3 枚横向并列，零拥挤）**：<br>  ① **纸印进度**：小印章图标 + `14/20`（收齐改 `BrassInk` 压金）；<br>  ② **一校三笺立体书签**：3 枚小圆点（晨/暮/夜：`●` 已得 `○` 未得），三枚收齐时左侧立起 `16×16` 立体折叠书签剪影；<br>  ③ **本校校猫数**：小猫爪印 + `官方数`（若有玩家自建入驻加 `+n`，如 `🐾 3+1`） |
| **竖向分隔线** | `(762, 176, 2, 370)` | `ExploreJournal.Rule` `#E8D7BC` |
| **右栏详情卷宗** `DetailPane` | `(776, 172, 420, 374)` | 右上 `Stationery/Places/<art>` `(1048, 176, 148, 148)`；左侧校区全名 `26px`、3 处 `highlights`（`Teal`）、`description`（`Ink` 自动两行折行）、包体 `MiB` 与二步确认 `移除本机包` 按钮（保留 `ServicePicker.cs:162-167` 双击确认保护） |
| **底栏控制与进度轨** | `Back (84, 578, 162, 50)` · `Fallback (388, 578, 360, 50)` · `Confirm (928, 578, 268, 50)` | 下载安装时在 `(84, 550, 1112, 7)` 渲染 `Fawn` 底 + `Teal` 展开进度条，保持与 `ServicePicker.cs:274-276` 完全一致 |

---

### 3.3 列表虚拟化与离线拼音 / 首字母筛选纯状态契约

为保证 100+ 高校（150+ 校区）在 WebGL 2 与低端手机上零卡顿、零 `OnGUI()` 字符串分配，并避免引入数兆第三方汉字转拼音运行时词典，定义离线静态索引 + 纯函数查询状态机：

#### 1. 静态目录增量元数据（`ServiceCatalogZh.json` `schema = 4` 可选字段）
在 `CampusServices.Service` 上追加两个**纯可选、构建期自动生成**的只读字段（读取旧 `schema = 3` 目录时自动退回缺省值，零破坏兼容）：
- `geoZone`（`int`，`0..6`）：由 `CampusAudit` 在打包期校验（`1=华东, 2=华南, 3=西南, 4=西北, 5=华北东北, 6=海外`，`0` 保留给查询态「全部」；旧版 `schema = 3` 缺省时 `region == 1` 映至 `6`，`region == 0` 按 `schoolId` 内置表回退）；
- `searchKey`（`string`，纯小写 ASCII，长度 $\le 48$）：构建期由构建脚本一次性生成 `"<schoolId>|<initials>|<fullPinyin>"`（例：浙江工商大学 $\to$ `"zjs|zjgsdx|zhejianggonshangdaxue"`；西安外国语大学 $\to$ `"xisu|xawgydx|xianwaiguoyudaxue"`；华南理工大学 $\to$ `"scut|hnlgdx|huananligongdaxue"`），**客户端运行时 0 KB 拼音词典体积、0 ms 汉字转拼开销**！

#### 2. 纯函数筛选与虚拟化切片契约（`SchoolPickerQuery` $\to$ `SchoolPickerViewSlice`）

```text
Input Query (仅在用户输入变化时于 Update() 重新求值，脏标记 dirtyFilter):
  struct SchoolPickerQuery {
      CampusMode mode;          // Explore / Duo / Story
      int geoZone;              // 0=全部, 1..6=大区
      bool installedOnly;       // 仅看随书/已安装
      string rawQuery;          // 已裁剪并转小写的查询串 (长度 <= 24)
      int activeSchoolIndex;    // 当前过滤后高校列表下标
      int activeCampusIndex;    // 当前高校下校区下标
      float schoolScrollY;      // 像素级逻辑滚动偏移 >= 0
      float campusScrollY;
  }

Pure Filter Predicate Match(schoolGroup g, query q):
  1. (q.geoZone == 0 || g.geoZone == q.geoZone)
  2. (!q.installedOnly || g.hasAnyInstalledCampus)
  3. (q.rawQuery.Length == 0 ||
      g.school.Contains(q.rawQuery) ||
      g.searchKey.Contains(q.rawQuery) ||
      any campus c in g: c.campus.Contains(q.rawQuery) || c.id.Contains(q.rawQuery))
  排序权值 Score(g, q):
    精确匹配 schoolId / 首字母前缀 (权重 100)
    > 校名/全拼包含 (权重 60)
    > 校区名包含 (权重 30)
    次序平局按 (已安装优先, 首字母升序, 目录原序) 稳定排序。
```

#### 3. 虚拟化窗口恒定渲染复杂度与键盘自动跟焦不变量
设过滤后可见高校总数为 $M \in [0, 256]$，单行步距为 $P_s$（桌面 `62 lu`，手机 `86 lu`），视口高度为 $H_v = 374\text{ lu}$：
- 内容总高 $H_{\text{total}} = \max(H_v,\; M \cdot P_s)$，合法滚动偏移域 $y_{\text{scroll}} \in [0,\; H_{\text{total}} - H_v]$；
- 本帧实际送入 `OnGUI()` 绘制的连续切片下标区间为：
  $$i_{\text{first}} = \left\lfloor \frac{y_{\text{scroll}}}{P_s} \right\rfloor, \qquad i_{\text{last}} = \min\!\left(M - 1,\; \left\lceil \frac{y_{\text{scroll}} + H_v}{P_s} \right\rceil\right)$$
  绘制项数恒满足 $i_{\text{last}} - i_{\text{first}} + 1 \le \lceil 374 / 62 \rceil + 1 = \mathbf{8}$ 项（$O(1)$ 常数级 DrawCalls，无论高校数增至 100 还是 500 均恒定不变！）；
- **键盘/手柄焦点自动入框不变量（Auto-Scroll-Into-View Invariant）**：每当方向键或索引耳改变 `activeSchoolIndex` $= k$，令行顶 $y_{\text{top}} = k P_s$、行底 $y_{\text{bot}} = (k + 1) P_s$，立即更新目标滚动值：
  $$y_{\text{scroll}}^{\text{target}} = \begin{cases} y_{\text{top}}, & y_{\text{top}} < y_{\text{scroll}} \\ y_{\text{bot}} - H_v, & y_{\text{bot}} > y_{\text{scroll}} + H_v \\ y_{\text{scroll}}, & \text{otherwise} \end{cases}$$
  （常规态用 `SmoothDamp` 平滑跟随；`lowMotion == true` 时直接一步跳转 `y_scroll = y_scroll_target`）。
- **只读微徽章缓存 `CampusBadgeCache`**：仅在进入 `ServicePicker` 或卸载/安装完成时一次性扫描各校 `Maps/Explore/<scope>/` 摘要（单次总耗时 `< 2 ms`，每校缓存 `stampCount / stampTotal / slipsMask(3b) / popupUnfolded / officialCats / localCats` 结构体与预格式化字符串），`OnGUI()` 零文件 I/O、零内存分配！

---

## 四、核心界面 3：四大新轻玩法文具覆盖层（Stationery Overlays）交互建模

以下四大覆盖层全部严格遵守第 1.3 节「单向视图边界」与 `MODEL-03 / 04 / 05 / 06` 的数据契约，且各自拥有独立的可插拔入口与无障碍退化规范。

---

### 4.1 「打孔纸带八音盒（`MusicBoxOverlay`）」

对齐 `MODEL-06` §1.3（6）`soundStrips[]` 与 `unity/Assets/Campuses/VisitSound.cs` 的 `22050 Hz` 程序化单声道合成架构。入口位于借阅证夹页 **`「校园八音盒」`** 及探索模式右上口袋旁迷你挂签。

#### 1. 三轨叠纸槽位与声学推子契约
- **1 旋律槽 (`Slot 0: Melody`)** + **2 环境声槽 (`Slot 1..2: Ambient A / B`)**：
  - 玩家从已拾取的本校专属纸带 + 通用校园纸带中任选装入，空槽显示淡压痕虚线「点击放入纸带」；
  - 同一 `stripId` 不允许在 `Ambient A` 与 `Ambient B` 重复装入（自动高亮已装槽位并提示更换）。
- **滚轮摇把与播放相位同步**：
  - **自动慢放模式（默认，适合自习挂机白噪音）**：相位 $\phi(t) = \bigl(\phi_0 + t / T_{\text{loop}}\bigr) \bmod 1$ 匀速驱动，屏幕上三根半透明打孔卡纸带从右向左缓缓滑过右侧铜制音梳（Comb Teeth）；当某个孔位经过音梳线 $x = x_{\text{comb}}$ 时，对应音齿微颤 $2\text{ lu}$ 并浮起一点淡金色音符尘（`lowMotion` 下关闭纸带滚动与抖动，仅以静态铜针游标指示播放进度）；
  - **手动摇把模式（仪式触感）**：玩家按住右侧铜摇把圆盘做圆周拖拽、或按住方向键右 / 手柄 `RT` 摇动，曲速按角速度 $\omega \in [0.4\times, 1.4\times]$ 实时调制八音盒音梳拨动频率，松手后平稳减速静止。
- **平滑音量推子与单轨静音拔针**：
  - 每轨配置一枚**「静音小铜针（Mute Pin）」**（按下弹出，图标在实心声波与划斜线静音印间切换，不单靠颜色）与一根**对数感知音量推子** $u \in [0, 1]$：
    $$G_{\text{linear}}(u) = \begin{cases} 0, & u \le 0.01 \lor \text{muted} \\ 10^{\frac{-40(1 - u)}{20}} = 10^{-2(1 - u)}, & u > 0.01 \end{cases}$$
    （对应 $-40\text{ dB} \sim 0\text{ dB}$ 线性人耳响度感知，推子平滑时间常数 $\tau_{\text{gain}} = 45\text{ ms}$ 防止咔嗒爆音）。
- **桌面自习挂机折叠模式（`MiniCornerSlip`）**：点击右上「折成书角签」后，全页收拢为贴靠 `PaperViewport.Edges` 左下角的 `264×46 lu` 纸带书角签（显示当前旋律名 + 播放/暂停 + 展开键），不遮挡 3D 纸景散步。

#### 表 4-1：`MusicBoxOverlay` `1280×720` 精确坐标表

| 控件区域 | 逻辑矩形 `Rect(x, y, w, h)` | 交互与功能说明 |
| :--- | :---: | :--- |
| **主衬纸框** `MB_SHEET` | `(136, 72, 1008, 576)` | `Flyleaf` + 左上 `Marks/MusicBox` + 右上 `[折成书角签]` `(868, 96, 134, 42)` & `[关闭]` `(1012, 96, 94, 42)` |
| **音梳与三轨打孔纸带视窗** `MB_TAPE_VIEW` | `(176, 162, 688, 224)` | 3 条高 `64 lu` 纸带槽（`y = 172, 242, 312`）：左端槽位印章 + 中段打孔点阵（`Dot` 绘圆孔，`MIDI` 映射纵坐标）+ 右端 `x = 816` 铜音梳竖轨；每轨下方紧接静音铜针 `(180)` 与音量推子 `(224..480)` |
| **右侧铜摇把与播放控制** `MB_CRANK` | `(884, 162, 220, 224)` | 中心 `(994, 246)` 半径 `64 lu` 圆形摇把盘（拖拽/按住右向摇动）+ 下方 `[自动慢放 / 手动摇把]` 切换钮 `(894, 336, 200, 44)` |
| **纸带收藏匣抽屉** `MB_LIBRARY` | `(176, 404, 928, 208)` | 顶部筛选耳 `[旋律纸带]` / `[环境声纸带]` + 4 列卡片网格（每卡显示曲名、来源校区印、授权标、装入/取出状态；未拾取纸带显示灰色轮廓与地标线索） |

---

### 4.2 「硫酸纸折纸取景框《岁月重影》（`SketchViewfinderOverlay`）」

对齐 `MODEL-06` §1.3（4）`sketchViews[]` 与 `MODEL-04` §3.2 10 秒合屏自拍快门。在探索或双人《周末串门》模式下按取景框键（或借阅证中选中一张已拾取的硫酸纸速写）进入全屏半透明取景态。

#### 1. 硫酸纸叠加层与「零冰冷百分比」压金微光对齐反馈函数
- **视觉层叠**：主相机 3D 纸景照常渲染，其上叠加贴合 `PaperViewport.Edges` 内缩 `28 lu` 的半透明暖白硫酸纸窗 `TracingSheet`（四角压切 L 形取景卡纸框，边缘轻微暗角 `alpha = 0.22`，画面中心按 `SketchStroke[]` 归一化坐标 $[0, 1]^2$ 通过 `ExploreJournal.Stroke` 光栅化深铅笔灰 `#392536` `alpha = 0.72` 速写轮廓线）。
- **严格禁止显示数字百分比（贯彻 AX-UI-04）**：后台 `Update()` 每帧计算连续综合吻合度 $A \in [0, 1]$：
  $$A = w_p \cdot \operatorname{SmoothStep}\!\left(1.4\,r_{\text{tol}},\; 0.35\,r_{\text{tol}},\; \|\mathbf{p}_{\text{cam}} - \mathbf{p}^*\|_{xz}\right) \cdot \operatorname{SmoothStep}\!\left(1.5\,\theta_{\text{tol}},\; 0.30\,\theta_{\text{tol}},\; \angle(\hat{\mathbf{d}}_{\text{cam}}, \hat{\mathbf{d}}^*)\right) \cdot \frac{n_{\text{vis}}}{N_{\text{target}}}$$
  其中 $r_{\text{tol}} = \text{posTolerance}$（默认 `2.8 m`）、$\theta_{\text{tol}} = \text{angleTolerance}$（默认 `14.0°`）、$n_{\text{vis}}/N_{\text{target}}$ 为 `targetSites` 落入视锥比例。将 $A$ 单调映射为**四段纸艺感官反馈**（零数字）：
  1. $A \in [0, 0.35)$：铅笔线呈静谧素描灰，四周折框无光；
  2. $A \in [0.35, 0.75)$：取景框四角 L 形折耳浮现柔和 `BrassInk` 暗金边晕，圆环压金光弧沿四边顺时针舒展至长度 $A \cdot L_{\text{peri}}$；
  3. $A \in [0.75, 0.92)$：压金微光转为温润 `Gold` `#FFD246`，同时触发极轻的纸页共鸣风铃泛音（提示玩家“就在这附近，微调镜头即可重影”）；
  4. $A \ge 0.92$（宽松治愈锁定态）：四角卡纸折耳轻轻向内收拢 `4 lu` 发出“咔嗒”合槽音，硫酸纸轮廓线镀上一层亮金描边，快门钮转为朱砂红 `Berry` 提示「按下定格重影」（若推荐时辰/天气未匹配如 `timeMask == "Dusk"`，右上角小天时纸签温和闪烁提示“按 `N` 换个天时试试”，但不硬锁快门——允许随时先拍普通速写，吻合天时则盖特制「重影成画」压金印！）。
  - **`lowMotion` 降级**：禁用光晕呼吸闪烁与折耳弹性跳动，改为静态亮度与线宽（`2 lu → 4 lu`）加四角实心金菱形角标。

#### 2. `5 秒 / 10 秒` 发条倒计时自拍 UI 与成画仪式
- **发条拨盘**：取景框右侧提供三档机械发条拨片：**`即拍 (0s)`** / **`5 秒发条`** / **`10 秒发条`**（双人《周末串门》或云大呈贡石墩自拍自动默认切至 `10 秒发条`，与 `MODEL-04` §3.2 合屏同伦参数 $\alpha(t)$ 严格同步）。
- **倒计时纸艺表现**：按下快门启动发条后，界面退出冻结允许玩家跑进画面摆姿势，顶部中央垂下一枚机械钟表发条卡 `Rect(540, 26, 200, 62)`，随 `tick` 滴答声逐秒翻转折纸数字牌（`10 → 9 → ... → 1`），最后 3 秒伴随 `MODEL-04` 无语音节拍涟漪印；归零瞬间发出折纸翻页快门声，黑白硫酸纸线在 `0.45 s` 内染上 3D 实景水彩色（`lowMotion` 为 `0.15 s` 淡入），盖上当日日期邮戳进入明信片收存预览。

#### 表 4-2：`SketchViewfinderOverlay` 锚定坐标表（基于 `PaperViewport.Edges`）

| 控件元素 | 逻辑矩形定位（相对 `E = PaperViewport.Edges`） | 交互与快捷输入 |
| :--- | :---: | :--- |
| **硫酸纸取景窗** | `(E.x + 28, E.y + 24, E.w - 56, E.h - 48)` | 四角 `42×42 lu` 压金 L 折耳 + 实时 `SketchStroke[]` 矢量叠加 |
| **左上速写签切换** | `(E.x + 42, E.y + 38, 286, 48)` | 显示当前速写标题（如《明德湖晚霞》），`[<]` / `[>]` 或 `LB/RB` 切换本校已拾速写 |
| **右上天时快捷签** | `(E.xMax - 270, E.y + 38, 228, 48)` | 显示当前昼夜/推荐天时图标，按 `N` 或点击一键切昼夜 |
| **右下发条拨片 + 快门印** | 发条 `(E.xMax - 122, E.yMax - 236, 86, 118)`<br>快门圆印中心 `(E.xMax - 79, E.yMax - 76)`，半径 `46 lu` | `0s / 5s / 10s` 三档发条选择；快门 `Space / E / 手柄 A / 点按`，重影达标时由 `Navy` 转 `Berry` |
| **左下退出与硫酸纸显隐** | `[收起取景框]` `(E.x + 42, E.yMax - 92, 146, 50)`<br>`[淡隐轮廓]` `(E.x + 198, E.yMax - 92, 132, 50)` | `Esc` 退出；按住 `Tab` 或点「淡隐轮廓」暂将硫酸纸透明度降至 `0.15` 便于观察实景 |

---

### 4.3 「活字排版台 `OC-POST-v1`（`MovableTypePressOverlay`）」

严格对齐 `MODEL-05` §2.2 的 `120-bit`（`15 Bytes` = `24` Crockford Base32 字符，含前缀 `OC-POST-` 共 **30 位有效易读字符**）零后端协议。**核心交互承诺：全程 100% 无需键盘打字**，彻底杜绝自由文本合规风险且极度适合手柄与移动端单手操作。

#### 1. 界面线框与四槽活字 + 三印落戳交互

```text
+---------------------------------------------------------------------------------------------------+
|  +---------------------------------------------------------------------------------------------+  | (48,32)
|  | Flyleaf (48,32, 1184,656)    [活字排版台 · 写信]  [纸鹤收件箱 · 同学录(6)]          [× 返回] |  | y=54..98
|  | ---------------------------- BrassInk (84,104,1112,2) ------------------------------------- |  |
|  |                                                                                             |  |
|  |  +----------------------------------------------------+  +-------------------------------+  |  |
|  |  | 活字信纸预览区 (84,120, 680,256)                    |  | 纸印贴纸抽屉 (784,120,412,440)|  |  |
|  |  |  句式骨架: [<] 模版 03 · 晚风寄语 [>]    [时辰/天气] |  |  已解锁本校纸印 (14/20)       |  |  |
|  |  |  +----------------------------------------------+  |  |  [贴纸槽目标: ①左上 ②落款 ③封口] |  |  |
|  |  |  | [印1:左上]                  [寄信伙伴剪影]    |  |  |  +----+ +----+ +----+ +----+  |  |  |
|  |  |  |  我在 【①地标: 明德湖畔】 的晚霞里，           |  |  |  | 印1 | | 印2 | | 印3 | | 印4 |  |  |  |
|  |  |  |  【②近况: 遇到晒肚皮的剪耳大橘】，             |  |  |  +----+ +----+ +----+ +----+  |  |  |
|  |  |  |  替你留了一份 【③风物: 油泼扯面】，            |  |  |  +----+ +----+ +----+ +----+  |  |  |
|  |  |  |  【④邀约: 周末来我们学校坐纸船吧！】           |  |  |  | 印5 | | 印6 | | 印7 | | 印8 |  |  |  |
|  |  |  |                          [印2:落款] [印3:封口]|  |  |  +----+ +----+ +----+ +----+  |  |  |
|  |  |  +----------------------------------------------+  |  |  (支持拖拽落印 或 点击选印->落槽)|  |  |
|  |  +----------------------------------------------------+  |  [< 上一页]  1/3  [下一页 >]   |  |  |
|  |  +----------------------------------------------------+  +-------------------------------+  |  |
|  |  | 4 槽活字铅块抽屉 (84,388, 680,172)                  |                                     |  |
|  |  | [①地标 slot_site] [②近况 moment] [③风物 flavor] [④邀约 wish]                             |  |
|  |  | [ 明德湖 ] [ 多语种图书馆 ] [ 樱花大道 ] [ 终南食府 ] [ 东门 ] ... (横向/分页铅字木格)    |  |
|  |  +----------------------------------------------------+                                     |  |
|  |  ---------------------------- BrassInk (84,576,1112,2) ------------------------------------ |  |
|  |  实时短码: OC-POST-9A4F72C1-B8E03K5M-W6P2Q7R9     [复制 30 位邮戳短码]  [印制明信片 PNG ✉]  |  | y=592..646
|  +---------------------------------------------------------------------------------------------+  |
+---------------------------------------------------------------------------------------------------+
```

#### 2. 四槽活字与三枚纸印的精确数据映射与无障碍双轨贴印
- **句式骨架（`tpl_id`, `4b`, `0..15`）与 4 强类型活字槽**：
  - 槽 1 `slot_site` (`8b`, `0..254` 本校公开 `sites[i]` 或 `255` 通用邮筒)；
  - 槽 2 `slot_moment` (`7b`, `0..127` 受审校园日常近况)；
  - 槽 3 `slot_flavor` (`6b`, `0..1` 优先置顶本校 `SupperZh` 双招牌菜，`2..7` 本校风物，`8..63` 全局风物)；
  - 槽 4 `slot_wish` (`6b`, `0..63` 温暖邀约结语)。
  - 点击信纸上任意加框词槽或底部抽屉页签即激活该槽，选定铅字块时播放清脆活字压印音 `imprint`，即时重算底部 30 位 `OC-POST-...` 短码（耗时 `< 0.05 ms`）。
- **3 枚纸印贴纸槽（`stamp_0..2`, 各 `5b`）双轨交互（拖拽 × 点选等价）**：
  - **轨 A（键鼠/触屏直觉拖拽）**：从右栏纸印抽屉拖出已收集纸印，信纸上 3 处固定印位（左上邮角 `stamp_0`、右下落款 `stamp_1`、信封封泥 `stamp_2`）亮起淡金虚框，拖入松手“啪”地盖印；
  - **轨 B（纯键盘/手柄/点击无障碍落印）**：在右栏顶部三选一目标槽位 `[①左上 / ②落款 / ③封口]`，再点选（或按 `Enter / A`）任一纸印即直接落印至对应槽位，再次点击已选纸印可撤印归零 (`0`)。**绝不把“必须拖拽”设为唯一交互通路！**
- **一键双模导出与收件箱拆信**：
  - **`复制 30 位邮戳短码`**：复制标准连字符格式 `OC-POST-XXXXXXXX-XXXXXXXX-XXXXXXXX`（剥离 `-` 后精确 30 个有效字母数字，含 24 位 Base32 载荷），按钮就地盖上 `Teal` 印回执「已复制到剪贴板」；
  - **`印制明信片 PNG`**：离线渲染 `1600×1000 px` 折纸明信片（正面为选定纸景/素描 + 活字排印正文 + 3 枚矢量纸印 + `sender_avatar` 剪影，底栏 $y \in [800, 1000)$ 嵌 `OPM-v1` $8\times 24$ 打孔点阵 + 压金 QR v3-Q + 等宽明文短码）；
  - **顶栏切页 `纸鹤收件箱 · 同学录`**：内置「粘贴短码拆信」与「选明信片图扫孔拆信」，严格按 `MODEL-05` §4.2 `L0~L5` 真值表渲染（未装包高校 `L2` 优雅呈现《远方来信 · 通用风物纪念邮票》，`L1` 附带一键跳转 `ServicePicker` 下载该校区包）。

---

### 4.4 「校史馆白卡 × 米笺双色展签（`ArchivalPlaqueOverlay`）」

严格对齐 `MODEL-03` §3（`ArchivalWhiteCard` $\sqcup$ `StoryCreamSlip` 不交和类型与纯史实过滤算子 $\mathcal{F}_{\text{archival}}$）及 `MODEL-06` §1.3（8）`archivalExhibits[]`。

#### 1. 三态展签视觉隔离硬规范（视觉一眼辨真伪，绝不混淆校史与虚构）

#### 表 4-3：校史馆「史实白卡 × 留白占页卡 × 故事米笺」三态视觉与交互规范

| 维度 | 史实白卡 (`ArchivalWhite` · `Verified`) | 留白考据占页卡 (`ArchivalWhite` · `Placeholder`) | 故事米笺 (`StoryCream`) |
| :--- | :--- | :--- | :--- |
| **纸面底色与主墨色** | 档案纯白 **`#FAFBFD`** + 书院藏青 **`#173451`**（对比度 `12.32:1` AAA） | 档案纯白 **`#FAFBFD`** + 装帧褐布 **`#864C34`**（对比度 `6.55:1` AA+） | 暖宣米黄 **`#FFFBED`** + 松烟墨 **`#392536`** / 朱砂 **`#AF3326`** |
| **剪纸边框纹理（CVD 冗余）** | **双线实框**（外 `2 lu` + 内 `1 lu` 藏青线）+ 左上切角装订孔 `CornerNotch` | **单线虚线折痕框**（`8 lu` 实 / `6 lu` 空）+ 中心压印空白折纸书徽 | **邮票锯齿齿孔边**（每 `12 lu` 半圆齿孔）+ 顶沿半透和纸 `TapeStrip` |
| **顶栏身份角标** | 左上藏青实底纪年章（如 `1952–2006`）+ 右上方形馆藏印 `「校史档案 · 已核验」` | 左上空心纪年框 `「考据留白」` + 右上菱形施工印 `「待补公开出处」` | 右上倾斜 `-6°` 朱砂圆章水印 **`「纸上书信 · 游戏原创故事」`** |
| **正文内容规则** | 客观公开校史（`15~180` 字，`richText = false`） | **强制无正文**，仅居中显示统一印文：`待考据留白 · 欢迎校友补充公开史料出处` | 青春书信 / 三笺 / 猫谱小记（无 `verifiedAt` 字段） |
| **底栏溯源条（严格互斥）** | 藏青细线分隔：<br>• 左侧：`出处：<sourceTitle>` + 授权摘要 `licenseNote`<br>• 右侧：**`复核 YYYY-MM-DD`** 独立角标 + **`[复制/核查公开出处 HTTPS]`** 按钮（点开前弹确认签显示完整只读域名，不静默跳外链） | 底栏显示 `placeholderReason` 温和说明（如 `等待馆方/公开校志复核`）与参与开源贡献指引摘要 | **严禁渲染任何 `出处` 或 `复核日期` 栏**；底栏仅显示故事归属章（如 `一校三笺 · 晨笺`） |
| **纯史实模式 $\chi_{\text{pure}}=1$** | **完整保留并置顶高亮** | **保留展柜槽位**（列表检索可进一步切 $\mathcal{F}_{\text{archival}}^+$ 隐藏留白） | **100% 隐藏（虚构零泄漏，满足 `MODEL-03` 算子性质）** |

#### 2. 一键「只看史实展签」切换拨片与坐标表
- **机械拨片定位**：常驻于校史馆 / 纪念楼室内 HUD 顶部中央 `Rect(468, 22, 344, 44)` 及借阅证展柜目录页眉 `Rect(686, 56, 316, 44)`，并绑定快捷键 **`H`** / 手柄 **`Select`** / 触屏点击；
- **视觉状态双编码**：
  - 关闭态（$\chi_{\text{pure}} = 0$，默认全览）：暖米底 + 左侧滑钮 + 文字 `全览：校史白卡 + 纸上故事`；
  - 开启态（$\chi_{\text{pure}} = 1$，纯史实导览）：档案纯白底 `#FAFBFD` + 藏青双实框 + 右侧藏青滑钮（带方形馆标）+ 文字 `纯史实模式 · 只看史实展签`。切换瞬间写入当前校区 `Foldbook.Archival.<Scene>.1.json` 视图偏好，绝不修改任何其他存档文件。
- **展签主卡片坐标**：居中浮于 `Flyleaf` 之上 `Rect(220, 112, 840, 496)`（标题区 `y=138..198`，正文区 `y=214..452`，溯源与复核角标底栏 `y=468..542`，关闭与上一件/下一件翻阅钮 `y=554..596`）。

---

## 五、三端输入统一抽象与无障碍（Accessibility）硬约束建模

### 5.1 四套输入源统一抽象层（`PaperInputFrame`）

所有菜单、剪纸台、选校书架与四大覆盖层不再直接轮询零散物理键，而是通过统一的逻辑动作通道 `PaperAction` 消费输入。下表精确对齐真实代码 `unity/Assets/Tandem/TandemDriver.cs:23-68`、`unity/Assets/LibraryTour/LibraryKeys.cs:28-51`、`unity/Assets/Flyleaf/Resources/FlyleafZh.json:47-70` 与 `unity/Assets/Community/Touch/TouchDeck.cs`、`TouchFrame.cs`：

#### 表 5-1：键鼠 × 同屏双人分键 × 手柄 × 移动端 `TouchDeck` 四端统一映射矩阵

| 逻辑动作 / 语义域 | 1. 单人键鼠（Desktop） | 2. 本地同屏双人分键（`ReadDesk` · `WASD+QEFC` vs `Arrows+/Enter.`） | 3. 游戏手柄（`Gamepad.current`） | 4. 移动端 `TouchDeck`（`TouchFrame`） |
| :--- | :--- | :--- | :--- | :--- |
| **移动 / 焦点四向导航** | `WASD` 或 `↑↓←→` | 左(朱火折): `WASD`<br>右(墨水盂): `↑↓←→` | `Left Stick` + `D-Pad`（死区 `0.18`） | 探索: 左半屏虚拟摇杆 (`local.x < 490`)<br>UI 界面: 直接点选 / 滑动列表 |
| **镜头环视 / 3D 预览旋转** | 右键拖拽 / 滚轮缩放；剪纸台左拖或 `Q / E` | 左(火): `R / T` 旋镜<br>右(水): `[ / ]` 旋镜；共用 `V` 切镜头 | `Right Stick` 环视 / 剪纸台旋猫；`R3` 回正 | 右半屏单指拖环视 / 双指捏合缩放 / 双击回正；剪纸台单指拖预览窗 |
| **主确认 / 互动 / 盖印 / 快门** | `E` / `Enter` / 鼠标左键 | 左(火): `E`（互动/压纸）<br>右(水): `Enter`（互动/压纸） | `Button South (A / ×)`（UI 确认）<br>`Button West (X / □)`（双人互动对齐 `TandemDriver:31`） | 主朱砂圆钮 `Coin(Key.E)` / 直接点按 `TouchDeck.Button` |
| **返回 / 取消 / 暂停** | `Esc`（选校中亦兼容 `G`） | 共用 `Esc` 暂停；大厅 `C` 同屏 / `H` 开房 / `J` 加入 | `Button East (B / ○)`（UI 返回）<br>`Start`（暂停菜单） | 左上角 `Tile(Key.Escape)` / 界面内「返回」钮 |
| **跳跃 / 奔跑** | `Space` 跳 / `Shift` 跑 / `Ctrl` 慢步 | 左(火): `Space` 跳<br>右(水): `Right Ctrl` 跳 | `Button South (A)` 跳 / `L3` 或 `LT` 跑 | `Coin(Key.Space)` 跳 / `Coin(Key.LeftShift)` 切走跑锁 |
| **道具 / 侧身过缝 / 姿态切** | `Q`（侧身/道具） | 左(火): `Q`（朱火折道具）<br>右(水): `/`（墨水盂道具） | `Right Trigger (RT)` 道具 / 剪纸台 `Y (North)` 切姿态 | `Coin(Key.Q)` |
| **引路会合 / 救援 / 压印发送** | `F` 会合进门 / `G` 牵手换校 | 左(火): `F` 引路，`G` 救援<br>右(水): `.`（句点）引路，`Right Shift` 救援 | `Button North (Y)` 会合 / `Button East (B)` 救援 / `RB` 长按呼压印轮 | `Coin(Key.F)` / `Coin(Key.G)` / 压印快捷圆盘 |
| **页签切换 / 抽屉 / 索引耳** | `Tab` / `1..6` / 鼠标点选 | 共享 `Tab` 略过对白 | `LB / RB` 切主抽屉页签（对齐 `LibraryKeys:31-32`）；`LT / RT` 切子页或索引耳 | 顶部/侧边直接点按页签耳（满足 $L_{44}$ 热区） |
| **探索快捷文具** | `U` 装备 · `G` 换校 · `M` 地图 · `P` 纸印 · `B` 晚饭 · `N` 昼夜 · `L` 邮路 · `H` 纯史实 | 局内禁开非同步全屏面板；`V` 切镜头视角 | `Select / View` 切笔记或纯史实模式；`D-Pad` 呼出文具轮 | `ExploreJournal` 顶栏 `Tool` 签 + `TouchPad` 上下文 `Tile` |
| **文本输入（ID/搜校/短码）** | 原生 `GUI.TextField` | 大厅邀请码 `V` 粘贴 | 唤起系统软键盘或优先免输入选词/索引耳 | `TouchEntry.Field` 顶部 `Rect(212,42,856,94)` 镜像条防横屏键盘遮挡 |

**`TouchPage` 枚举扩展契约（对齐 `unity/Assets/Community/Touch/TouchFrame.cs:5`）**：
在既有 12 态 `Menu..Tandem` 后追加 5 枚轻量模态（均保持 `Moving == false`，自动隐藏左摇杆与右环视区以免吞掉界面点击）：
- `TouchPage.Atelier`：仅保留 `TouchDeck.Button` 点击 + 预览窗单指旋转手势，屏蔽全局摇杆；
- `TouchPage.MusicBox`：屏蔽摇杆，开启摇把圆盘单指圆周拖拽与滑块拖动；
- `TouchPage.Viewfinder`：保留 `Sight == true`（允许单指微调相机视角与双指调焦）+ 左半屏慢步微移 + 右下大快门圆钮；
- `TouchPage.TypePress`：屏蔽摇杆，允许纸印抽屉拖拽落印与点击落印双轨并存；
- `TouchPage.Plaque`：仅留左右翻页耳与「只看史实展签」拨片。

---

### 5.2 减少动效（`FlyleafZh.motion` / `Foldbook.SlowPaper`）全界面降级矩阵

直接绑定既有持久化开关 `MotionKey = "Foldbook.SlowPaper"`（`FrontCover.cs:21`、`ReadingBreak.cs:14,47`、`Opening.cs:114-115`、`FoldingDesk.cs:29,33`）。当 `lowMotion == true` 时，**全端所有新旧 UI 必须同步执行确定性降级**：

#### 表 5-2：`lowMotion == true` 减少动效逐界面降级规则

| 界面 / 子系统 | 默认动效表现（`lowMotion == false`） | 减少动效降级表现（`lowMotion == true`） |
| :--- | :--- | :--- |
| **既有启动与折轮（参考基线）** | `Opening.cs` 2.32s 展书折页；`FoldingDesk.cs` 16px 抖动与阻尼转轮 | 跳过慢展直接定格（`shortFold`）；`shake` 振幅归零；转轮瞬间落至 `45 * ring` |
| **折纸校猫剪纸台** | 切抽屉自动平滑旋猫至 $135^\circ$、转台惯性滑行、CV 建议槽位呼吸脉冲 | 视角按 $45^\circ$ 瞬间切位无连续旋转；关闭转台拖拽惯性；呼吸脉冲改为静态实线金角标 |
| **百校选校书架** | 虚拟列表 `SmoothDamp` 惯性滚动、校区折页展开弹簧动效 | 滚动与自动跟焦改为 `0 ms` 瞬时步进；折页展开改为 `0.12 s` 纯透明度切换 |
| **打孔纸带八音盒** | 纸带持续横向滚动 + 铜音梳微颤 + 金色音符粒子飘升 | 纸带静止展示完整小节谱，以静态垂直铜游标步进移动；关闭音梳抖动与粒子 |
| **硫酸纸取景框《岁月重影》** | 四角折耳弹性收拢 + 呼吸微光 + `0.45 s` 染彩波纹扩散 | 改为静态线宽（`2 → 4 lu`）与亮度阶跃 + 四角实心金菱标；快门染彩改为 `0.15 s` 纯淡入 |
| **活字排版台 & 校史双色展签** | 活字块弹跳落槽、盖印缩放冲击（`CampusStampBook.cs:90` `130+24(1-u)^2`）、翻页 3D 透视收缩 | 取消缩放弹跳与 3D 翻页扭曲，改为直接落印呈现 + 柔和纸声反馈 |
| **双人边缘压印提示 & 车票票根** | 边缘涟漪扩散 + 侧袋滑入动画 | 徽章直接静态浮现并定时温和淡出（`6.5 s`），零闪烁与缩放位移 |

---

### 5.3 色觉障碍（CVD）三通道冗余视觉规范

面对红绿色盲（Protanopia / Deuteranopia，约占男性玩家 $8\%$）与蓝黄色盲（Tritanopia），确立硬禁令：**任何语义对立绝不单靠红（`#AF3326`）vs 绿/青（`#226369` / `#589357`）色相区分**，必须同时具备**「亮度/色相 + 剪纸边框几何纹理 + 独立形状图标」三通道冗余**：

| 语义对立组 | 通道 1：色值与对比度 | 通道 2：剪纸边框与纹理编码 | 通道 3：独立几何图标 / 文字 |
| :--- | :--- | :--- | :--- |
| **史实白卡 vs 故事米笺** | `#FAFBFD`+`#173451` (`12.32:1`) vs `#FFFBED`+`#AF3326` (`6.10:1`) | 双线藏青实框 + 左上切角装订孔 vs 邮票半圆齿孔边 + 顶沿胶带 | 方形馆藏印「校史已核验」vs 圆形斜印「游戏原创故事」 |
| **朱火折（玩家 1）vs 墨水盂（玩家 2）** | `#AF3326` 莓红 vs `#226369` 黛青 | 左侧实心粗折边 (`6 lu`) vs 左侧双细折边 (`2+2+2 lu`) | 尖角菱形火印 **`◆`** + 「火」字 vs 圆润水滴波纹印 **`●`** + 「水」字 |
| **选中焦点 vs 常态 vs 锁定/不可用** | 藏青底米白字 (`12.31:1`) vs 暖麦底墨字 (`10.55:1`) vs 褐灰 (`5.39:1`) | 选中左侧加 `4 lu` 实金条 + 偏移投影；锁定态为斜纹虚线框 | 选中带右侧指示三角 `▸`；锁定带剪纸锁形印 `🔒` + 文字「未拥有/未开放」 |
| **剪纸台 16 色毛色色卡** | 16 种差异化明度纸色 | 按色系附带极淡纸纤维方向标记（纯纸/横细纹/斜纹/微斑） | 每个色块下方固定标注 2~4 字中文色名（如「暖橘」「青苔」「乌墨」） |
| **取景框对齐未达标 vs 已达标** | 暗灰铅笔 vs 亮金高明度 | 细单框 (`2 lu`) 变为粗双框 (`4 lu`) | 四角由空心 L 折耳转为**实心四角菱形闭合卡扣** + 听觉和弦确认 |
| **设置项开 vs 关**（对齐 `ReadingBreak.cs:52-54`） | `Petrol` vs `Dull` | 焦点整行底纸切换 `Ghost` | 既有优秀范式延续：开为**实心猫爪印 `Paw`** + 「开」，关为**空心圆环 `○`** + 「关」 |

---

### 5.4 无语音双人边缘压印提示（`6-bit` $\Sigma_{\text{emboss}}$ 图标语义表）

完整承接 `MODEL-04` §1.3 的受限符号信道（`embossId ∈ [0..63]`，严格 `6 bits`、令牌桶深 $B = 2$、冷却 $\tau_{\text{cd}} = 0.85\text{ s}$、最大速率 $7.06\text{ bit/s}$、零自由文本安全）。所有压印徽章均为**高对比度单色深藏青/朱砂剪纸剪影**（内置米白描边以保证任意昼夜背景对比度 $\ge 7:1$），并同步支持 `Foldbook.Caption` 字幕短句（`showControls == true` 时在徽章下方附 4 字内中文标签）。

#### 表 5-3：`6-bit` $\Sigma_{\text{emboss}}$ 完整编码分段与视觉/听觉/字幕规范

| `embossId` 段（Hex / Dec） | 类别与投射位置 | 枚举内容与单色剪纸图标造型 | 附带字幕短句（`Caption`） | 专属拟物提示音 |
| :---: | :--- | :--- | :--- | :--- |
| `0x00` (`0`) | 空码（无新压印） | — | — | 无 |
| `0x01..0x08` (`1..8`) | **八向空间牵引**<br>椭圆边缘 $\mathbf{u}_{\text{margin}}(\varphi)$ | 折纸三角箭头（N / NE / E / SE / S / SW / W / NW，双层折叠尖角） | `往这边` / `北边` … | 轻清脆折纸弹指音 |
| `0x09..0x0C` (`9..12`) | **基础协同信号**<br>边缘 / 右上便签角 | `0x09`: 集合铜铃印<br>`0x0A`: 折角手掌停驻印<br>`0x0B`: 开心猫爪点赞印<br>`0x0C`: 感叹折角求助印 | `快来这里`<br>`等我一下`<br>`干得漂亮`<br>`帮我一把` | `0x09` 轻车铃；`0x0A` 轻敲木桌；`0x0B` 猫呼噜；`0x0C` 双折纸音 |
| `0x0D..0x10` (`13..16`) | **节拍协同压痕**<br>视口中下边缘 | `0x0D`: 左弧船桨涟漪印<br>`0x0E`: 右弧船桨涟漪印<br>`0x0F`: 快门 `3-2-1` 发条环印<br>`0x10`: 双手同压合印 | `左桨齐划`<br>`右桨齐划`<br>`准备看镜头`<br>`一起按住` | 水波拍桨音 / 机械发条三响 / 印章落纸音 |
| `0x11..0x14` (`17..20`) | **《周末串门》访客心愿邮戳**<br>右上角便签 $(0.88, 0.84)$ | `0x11`: 水波纸船邮戳（心愿一：想看湖划船）<br>`0x12`: 课桌粉笔邮戳（心愿二：想进教室同桌）<br>`0x13`: 双反相机高塔戳（心愿三：想拍地标合影）<br>`0x14`: 饭碗双筷邮戳（去食堂干饭） | `想去湖边`<br>`想坐教室`<br>`想拍合影`<br>`去吃晚饭` | 邮戳轻盖音（保持 `6.5 s` 随纤维淡出） |
| `0x15..0x1A` (`21..26`) | **云大呈贡专属拓印**<br>右上便签角 | `0x15..0x17`: 3 组花瓣星座折线图（白墨星点+连线）<br>`0x18`: 反光镜左转弧箭<br>`0x19`: 反光镜右转弧箭<br>`0x1A`: 障碍清除折角标 | `星轨甲/乙/丙`<br>`银箔左转`<br>`银箔右转`<br>`帮移纸障` | 玻璃风铃泛音 |
| `0x1B..0x22` (`27..34`) | **西外长安专属拓印**<br>右上便签角 | `0x1B..0x20`: 6 种剧场走位剪影印（站位 A~F）<br>`0x21`: 词盘外/中/内环拨动印<br>`0x22`: 油纸伞斜倾护雨印 | `走位 1..6`<br>`转一下词盘`<br>`靠近纸伞` | 木质舞台敲板 / 轻雨伞面音 |
| `0x23..0x2A` (`35..42`) | **广工大学城专属拓印**<br>边缘锚点 / 便签角 | `0x23..0x26`: 刀模折线 `1~4` 折起/放平双态标<br>`0x27`: “请踩此处承重印”高亮脚印涟漪<br>`0x28`: 球场传球方向弧箭<br>`0x29..0x2A`: 探照灯左/右扫光印 | `折起第 1..4 边`<br>`站稳承重印`<br>`传给我`<br>`光向左/右` | 折痕压线音 / 纸球轻弹音 |
| `0x2B..0x2F` (`43..47`) | **下沙主线与社区扩展保留** | `0x2B`: 牵手丝带印；`0x2C`: 换领道具标；`0x2D..0x2F`: 社区新校可声明槽位 | 依本地词库映射 | 纸鹤轻振音 |
| `0x30..0x3F` (`48..63`) | **协议前向保留位** | 解码器对高版本未知 ID 优雅降级渲染通用折纸提示印「同伴发来信号」 | `同伴呼唤` | 轻清脆折纸音 |

---

### 5.5 可自动化验证的无障碍与三端交互验收清单（Verification Checklist）

下列 14 条硬性验收条目可直接编入 `CommunityAudit` 静态测试与 `WorkshopProof` 无头 / PlayMode 自动化回归套件：

| 编号 | 验收维度 | 可验证的自动化 / 人工通过断言 | 绑定模块 |
| :---: | :--- | :--- | :--- |
| **`ACC-01`** | **文本对比度硬红线** | 全界面所有正文与标签配色对满足 WCAG 2.1 AA（$\ge 4.5:1$），大标题与核心印章 $\ge 6.0:1$；静态扫描确认 `BrassInk (#BC8936)` 仅出现在 `Stroke` / `Fill` / 图标描边，零处用于 `Face` / `Text` / `BookType` | `Stationery` / `ExploreJournal` |
| **`ACC-02`** | **物理触控热区下界** | 在 `iPhone SE (1334×750 @2x)`、`iPhone 15 (2556×1179 @3x)` 与 `20:9 Android (@3x)` 模拟分辨率下，经 $\mathcal{H}_{\text{touch}}$ 膨胀与 `CompactTouch` 排版后，所有可点控件实测物理点热区 $\ge 44 \times 44\text{ pt}$ 且相邻热区交集面积 $= 0$ | `PaperViewport` / `TouchDeck` |
| **`ACC-03`** | **刘海与安全区防遮挡** | 注入非对称 `Screen.safeArea`（左刘海 `59 pt` + 底 Home 条 `21 pt`）跑遍全部新界面，断言无任何主操作按钮、文本或短码越出 `PaperViewport.Safe` | `PaperViewport` / 全部新 UI |
| **`ACC-04`** | **软键盘零遮挡输入** | 移动端激活 `ReaderID`、`SearchSchool`、`ImportCode` 与 `LocalRemark` 输入框时，100% 路由至 `TouchEntry.Draw` 顶置镜像条 `Rect(212,42,856,94)` | `TouchEntry` |
| **`ACC-05`** | **无拖拽可完成全流程** | 纯键盘（无鼠标）与纯手柄（`Gamepad`）从借阅证进入剪纸台完成 6 层选配、安家、印卡，以及进入活字排版台完成 4 槽选词 + 3 枚纸印落印并导出，全程步数有界、零焦点死锁 | `Atelier` / `TypePress` |
| **`ACC-06`** | **`lowMotion` 零剧烈动效** | 置 `Foldbook.SlowPaper = 1` 后遍历全部新界面：屏幕震动振幅恒为 `0`，无连续高频闪烁（$> 3\text{ Hz}$），转台与列表切换瞬时到位，纸带静态游标替代滚动 | `ReadingBreak` / 全部新 UI |
| **`ACC-07`** | **CVD 灰度可读性验证** | 将所有新界面截图转为单色灰度（去饱和度）及 Protanopia / Deuteranopia 模拟滤镜后，仍可 100% 无歧义分辨：史实白卡 vs 故事米笺、朱火折 vs 墨水盂、选中 vs 未选 vs 锁定、16 色毛色名 | 全部新 UI |
| **`ACC-08`** | **无语音双人完备通关** | 关闭系统音频与麦克风，仅靠 `6-bit` $\Sigma_{\text{emboss}}$ 压印提示 + `Foldbook.Caption` 字幕，双人可无盲猜完成《周末串门》三心愿与四城非对称协作机制 | `TandemGui` / `Hand/4` |
| **`ACC-09`** | **本地照片隐私硬门控** | 在剪纸台点击「从照片折出本校小猫」后，未点确认 `PrivacyAssuranceSlip` 前严禁调用 OS 文件对话框；提取后立即释放原图数组，确认磁盘写入目录与网络外发字节数均为 **`0 B`** | `Atelier` / 离线 CV |
| **`ACC-10`** | **零自由文本跨端隔离** | 在剪纸台填写敏感词测试串至 `localRemark` 后导出 `OC-CAT-v1` 短码及明信片 PNG，解码还原结果严格仅含白名单双词根昵称，不含任何 `localRemark` 字节 | `Atelier` / `MODEL-05` 编解码 |
| **`ACC-11`** | **百校选校性能与虚拟化** | 注入 `128` 所高校 / `256` 个校区的压力测试 `ServiceCatalogZh.json`，在 `ServicePicker` 连续滚动与拼音筛选 300 帧：`OnGUI()` 单帧绘制高校项数恒 $\le 8$、每帧 GC 分配 $= 0\text{ B}$、单次筛选耗时 $< 1.0\text{ ms}$ | `ServicePicker` / `CampusServices` |
| **`ACC-12`** | **剪纸台 `RenderTexture` 空闲零开销** | 剪纸台静止无操作状态下连续 60 帧监控 `AtelierPreviewStage` 相机渲染调用次数，严格等于 **`0`**；切色一次触发 `1` 次渲染且托管堆增量 $= 0\text{ B}$ | `AtelierPreviewStage` |
| **`ACC-13`** | **取景框无冷冰数字铁律** | 对 `SketchViewfinderOverlay` 渲染文本流执行正则扫描，断言画面内不存在 `%` 符号或浮点对齐分数值，且吻合度 $A \in [0,1]$ 单调驱动压金光弧长度 | `SketchViewfinderOverlay` |
| **`ACC-14`** | **校史白卡纯史实零泄漏** | 开启「只看史实展签」（$\chi_{\text{pure}} = 1$）后遍历当前校区全部渲染节点与可交互热区，断言命中 `StoryCream` 或虚构对白对象数为 **`0`**，且关闭开关后原剧情状态零损恢复 | `ArchivalPlaqueOverlay` / `MODEL-03` |

---

## 六、跨模型接口闭环总核对表

| 接缝对象 | 本 UI/UX 模型（`MODEL-08`）约束 | 对齐的既有/兄弟模型 |
| :--- | :--- | :--- |
| **剪纸台 6 层抽屉 $\leftrightarrow$ 配方位段** | 抽屉 1~6 精确一对一编辑 `38-bit CatVisualCore`（`4+4+3+4+2+1+2+2+2+1+2+3+3+5 = 38b`），`Solid` 锁定副色 `000` | `MODEL-01` §3.5 · `MODEL-05` §2.3 · `MODEL-07` 接缝 1 |
| **剪纸台 3D 预览 $\leftrightarrow$ 预烘模组池** | 隔离舞台单实例 + `MaterialPropertyBlock` `_CatPalette[8]` + 脏帧 `RenderTexture` 渲染 | `MODEL-01` §4.2 方案 A · `MODEL-07` 接缝 2 |
| **百校选校微徽章 $\leftrightarrow$ 正交五域存档** | 启动进入选校页时一次性只读扫描 `Maps/Explore/<scope>/` 与 `User/cat_roster.json` 填充缓存，零跨校写入 | `MODEL-03` §4.1 · `MODEL-07` 接缝 5 |
| **活字排版台 & 认领卡 $\leftrightarrow$ 零后端编码** | `OC-POST-v1` 精确 30 位字符（`120b`）与 `OC-CAT-v1` 精确 32 位 Base32（`160b + RS(20,16)`）+ `1600×1000` PNG `OPM-v1` 打孔点阵 + `L0~L5` 无报错降级 | `MODEL-05` §2~§4 |
| **八音盒 / 硫酸纸取景框 / 校史展签 $\leftrightarrow$ `<Scene>Life.json`** | 当校区缺省 `Life.json` 时按幺元律 $\mathcal{L}_\varnothing$ 优雅退化：八音盒仅展通用纸带、隐藏该校速写与纯史实开关，绝不出现空卡片或报错 | `MODEL-06` §1.1, §1.3(4)(6)(8) · `MODEL-07` THM-10 |
| **发条自拍 & 6-bit 压印 $\leftrightarrow$ 双人协议** | 10 秒发条倒计时直连 `Folio/4` 的 `shutterRemain` 与合屏 $\alpha(t)$；压印轮盘编码严格落在 `embossId ∈ [0..63]` | `MODEL-04` §1.3, §1.4, §3.2 |
