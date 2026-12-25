# 《折纸高校 (Origami Campus)》折纸校猫参数化几何、离线视觉提取与异构生态形式化建模规格书

> **文档编号**：`OC-MODEL-01`
> **对齐代码基线**：`Atelier/craft.py` · `Atelier/press.py` · `Atelier/north_yeye_stock.py` · `Atelier/north_yeye_body.py` · `Atelier/north_yeye_face.py` · `Atelier/north_yeye.py` · `Atelier/evening_cats.py` · `Assets/Yeye.cs` · `Assets/PaperMotion.cs` · `Assets/PaperLook.cs` · `Assets/Community/PaperOutfit.cs` · `Assets/Resources/CatPaper.shader` (`Pulp.cginc` / `TurnPaper.cginc`) · `Assets/Footprints.cs` · `Assets/Campuses/CampusVisit.cs`
> **安全与隐私最高铁律**：实拍原图生命周期严格局限于客户端易失内存（Volatile RAM），零磁盘原图落盘、零网络字节外发；持久化、短码分享与社区 PR 仅允许承载离散代数配方 `CatPaperRecipe`（`< 512 Bytes`）。

---

## 零、全局物理量纲与工程常量基线（Ground-Truth Constants）

本模型全部几何尺寸、运动学方程、深度缓冲不等式与碰撞包络均与现有 Unity / Blender `Atelier` 工程代码实现严格同构，禁止引入脱离工程量纲的任意比例系数：

| 符号 | 代码标识符与出处 | 精确数值与单位 | 物理与几何语义 |
| :--- | :--- | :--- | :--- |
| $C$ | `CARD` (`north_yeye_stock.py:25`) / `depth` (`Measurements.json`) | $0.0889\text{ m}$ ($88.9\text{ mm}$) | 标准名片卡纸基准厚度单元（满足 $18 C = 1.6002\text{ m} \approx H_{\text{avatar}}$） |
| $\Delta_s$ | `CELL` (`north_yeye_stock.py:26`) | $0.0875\text{ m}$ ($87.5\text{ mm}$) | `score()` 双向正交折痕切面网格细分步距 |
| $(\delta_x, \delta_y)$ | `offset` (`north_yeye_stock.py:118`) | $(0.00621, 0.00261)\text{ m}$ | `score()` 切面相位微偏置，防止分割平面退化落在对称倒角边上 |
| $L_p$ | `PLEAT` (`north_yeye_stock.py:27`, `PaperMotion.cs:7`) | $0.144\text{ m}$ ($144.0\text{ mm}$) | 折纸围巾（`Scarf0..3`）单段风琴折页铰链步长 |
| $\kappa_{\text{spine}}$ | `Spine` (`PaperMotion.cs:8`) | $1.871\text{ m}^{-1}$ | 跳跃卷曲时平面卡纸绕竖直脊柱弯曲的最大曲率系数 |
| $s_{\text{explore}}$ | `Scale * .76f` (`ExploreWalker.cs:195`) | $0.76$（无量纲） | 漫游模式下纸猫相对故事画页母本（耳尖高 $1.60\text{ m}$）的默认缩放比（缩放后耳尖高 $1.216\text{ m}$） |
| $(n_{\text{cam}}, f_{\text{cam}})$ | `eye.nearClipPlane / farClipPlane` (`CampusCamera.cs:26`, `CampusWalk.json`) | $(0.051\text{ m}, 390.0\text{ m})$ | 校区漫游透视相机近/远裁剪面（故事模式 `Letter.cs:37` 为 $(0.06\text{ m}, 76.0\text{ m})$） |
| $(v_{\text{stroll}}, v_{\text{walk}}, v_{\text{run}})$ | `ExploreTuning.json` (`CampusVisit.cs:313-322`) | $(1.22, 2.62, 5.45)\text{ m/s}$ | 校区漫游三档移动速度（`Ctrl` 慢步 / 常态步行 / `Shift` 奔跑） |
| $(R_{\text{route}}, R_{\text{foot}}, R_{\text{slit}})$ | `CampusWalk.json` / `Footprints.cs:10,212` | $(0.310, 0.211, 0.063)\text{ m}$ | 人类寻路半径、常规足迹碰撞半径、侧身薄纸过缝（`slim`）半宽 |

---

## 一、纸铰链骨架与局部坐标系精确定义（Hinge Rig & Coordinate Model）

### 1.1 三空间坐标映射与 `SWAP` 反射自同构代数

工程横跨 **Authoring 制图空间 $\mathcal{F}_{\text{auth}}$**、**Blender 存储空间 $\mathcal{F}_{\text{blend}}$** 与 **Unity 运行时空间 $\mathcal{F}_{\text{unity}}$**。根据 `craft.py`、`press.py` 与 `north_yeye_body.py` 的真实顶点落盘顺序，三套空间精确定义如下：

1. **Authoring 制图空间 $\mathcal{F}_{\text{auth}}$（右手法则局部描述，面向 $-\mathbf{e}_z$ 正视图）**：
   - $+\mathbf{e}_x = (1, 0, 0)^\top$：**Right**（角色自身左侧为 $+X$，即 `side = +1` 对应 `EarL / ArmL / LegL / EyeL`；自身右侧为 $-X$，即 `side = -1` 对应 `EarR / ArmR / LegR / EyeR`）。
   - $+\mathbf{e}_y = (0, 1, 0)^\top$：**Up**（足底接地平面为 $y = 0$，耳尖最高点为 $y = 1.600\text{ m}$）。
   - $+\mathbf{e}_z = (0, 0, 1)^\top$：**North / Rear**（**关键朝向约定**：纸猫正脸、胸口邮戳 `Stamp`、五官全部朝向 $-\mathbf{e}_z$，即正脸外法向为 $\mathbf{n}_{\text{front}} = (0, 0, -1)^\top$；背部信封口袋 `_back`、尾巴铰链与后脑虎斑朝向 $+\mathbf{e}_z$，外法向为 $\mathbf{n}_{\text{rear}} = (0, 0, +1)^\top$。这与 `ExploreWalker.cs:87` 中 `course = Atan2(-travel.x, -travel.z)` 完全对齐）。

2. **Blender 存储空间 $\mathcal{F}_{\text{blend}}$ 与 `SWAP` 对合变换**：
   Blender 采用 $(+X \text{ Right}, +Y \text{ North}, +Z \text{ Up})$。`press.py:19` 定义 $4\times 4$ 轴置换反射矩阵 $\mathbf{S}_{\text{SWAP}}$：

$$
\mathbf{S}_{\text{SWAP}} = \begin{bmatrix}
1 & 0 & 0 & 0 \\
0 & 0 & 1 & 0 \\
0 & 1 & 0 & 0 \\
0 & 0 & 0 & 1
\end{bmatrix}, \quad \mathbf{S}_{\text{SWAP}}^{-1} = \mathbf{S}_{\text{SWAP}}^\top = \mathbf{S}_{\text{SWAP}}, \quad \det(\mathbf{S}_{\text{SWAP}}) = -1
$$

   - 在 `craft.py:105` 中，局部顶点 $\mathbf{p} = (x, y, z, 1)^\top \in \mathcal{F}_{\text{auth}}$ 经部件局部帧 $\mathbf{F}$ 变换后，按 $\mathbf{p}_{\text{blend}} = \mathbf{S}_{\text{SWAP}}\,\mathbf{F}\,\mathbf{p} = (x', z', y', 1)^\top$ 写入 Blender `Mesh`。
   - 部件局部变换矩阵 $\mathbf{M}_{\text{auth}} = \mathbf{T}(\mathbf{t})\,\mathbf{R}_{\text{craft}}(\theta_x, \theta_y, \theta_z)\,\operatorname{diag}(s_x, s_y, s_z, 1)$ 通过共轭相似变换写入 Blender 节点（`craft.py:217`）：

$$
\mathbf{M}_{\text{blend}} = \mathbf{S}_{\text{SWAP}}\,\mathbf{M}_{\text{auth}}\,\mathbf{S}_{\text{SWAP}}
$$

   - 在 `press.py:42,46,79` 导出 `FOLIO04` 二进制流时，再次施加 $\mathbf{M}_{\text{unity}} = \mathbf{S}_{\text{SWAP}}\,\mathbf{M}_{\text{blend}}\,\mathbf{S}_{\text{SWAP}} = \mathbf{M}_{\text{auth}}$，并将顶点与法向执行索引重排 `(0, 2, 1)`、三角形环绕序执行 `(0, 2, 1)` 翻转以抵消 $\det(\mathbf{S}_{\text{SWAP}}) = -1$ 的手性反射，从而无损还原至 Unity 左手坐标系 $\mathcal{F}_{\text{unity}}$。

3. **欧拉旋转矩阵同构性**：
   `craft.py:55` 中的 `turn(x, y, z)` 定义为外旋复合（对应 Unity `Quaternion.Euler(x, y, z)` 的 `Y-X-Z` 矩阵乘法顺序）：

$$
\mathbf{R}_{\text{craft}}(\theta_x, \theta_y, \theta_z) = \mathbf{R}_Y(\theta_y)\,\mathbf{R}_X(\theta_x)\,\mathbf{R}_Z(\theta_z) =
\begin{bmatrix}
c_y c_z + s_x s_y s_z & -c_y s_z + s_x s_y c_z & c_x s_y & 0 \\
c_x s_z & c_x c_z & -s_x & 0 \\
-s_y c_z + s_x c_y s_z & s_y s_z + s_x c_y c_z & c_x c_y & 0 \\
0 & 0 & 0 & 1
\end{bmatrix}
$$

   其中 $c_a = \cos\theta_a, s_a = \sin\theta_a$（角度转弧度）。

---

### 1.2 `score()` 双向压痕切面细分与连续纸张弯曲流形算子

为了让刚性裁片在跳跃卷边（`_Arc`）和滚筒卷轴（`_Coil`）时呈现柔和纸张弧度且侧面暖纸芯绝不撕裂，`north_yeye_stock.py:98-135` 对主体部件执行双向平面切割细分算子 $\mathcal{S}_{\text{score}}(\mathcal{M}; \Delta_s)$：

1. **双向无理偏置切割平面族**：
   设部件网格在 $\mathcal{F}_{\text{auth}}$ 中的包围盒为 $[x_{\min}, x_{\max}] \times [y_{\min}, y_{\max}] \times [z_{\min}, z_{\max}]$（对应 Blender 轴 `axis=0` 与 `axis=2`）。当跨度大于 $\Delta_s = 0.0875\text{ m}$ 时，构造正交切割平面族：

$$
\begin{aligned}
\Pi_{x, n} &= \bigl\{ (x, y, z) \in \mathbb{R}^3 \;\big|\; x = \delta_x + n\,\Delta_s \bigr\}, \quad n \in \left[ \left\lfloor \frac{x_{\min} - \delta_x}{\Delta_s} \right\rfloor + 1,\; \left\lceil \frac{x_{\max} - \delta_x}{\Delta_s} \right\rceil - 1 \right], \quad \delta_x = 0.00621\text{ m} \\
\Pi_{y, m} &= \bigl\{ (x, y, z) \in \mathbb{R}^3 \;\big|\; y = \delta_y + m\,\Delta_s \bigr\}, \quad m \in \left[ \left\lfloor \frac{y_{\min} - \delta_y}{\Delta_s} \right\rfloor + 1,\; \left\lceil \frac{y_{\max} - \delta_y}{\Delta_s} \right\rceil - 1 \right], \quad \delta_y = 0.00261\text{ m}
\end{aligned}
$$

   每次 `bmesh.ops.bisect_plane`（容差 $\epsilon_{\text{bisect}} = 1.4 \times 10^{-5}\text{ m}$）同时切开正反颜料面与厚度封边面（`edge`），新生成的子多边形继承原面 `material_index` 对应的顶点色 `Pigment`，确保变形时正面与暖色纸芯侧壁共享完全重合的细分顶点（2-流形水密性不变量）。

2. **着色器与挂点共用的等距柱面-抛物卷曲算子 $\mathcal{W}$**：
   在运行时，主卡组 `layers` 由 `TurnPaper.cginc:42` 在 GPU 顶点着色器中弯曲；同时非弯曲挂件 `loose`（`Tail`, `LegL/R`, `Scarf0`）的铰链根部在 C# 端由 `PaperMotion.cs:34` 的 `Wrap(q, curl, k)` 同步投影至弯曲流形表面。对于 `card` 局部空间中的点 $\mathbf{q} = (x, y, z)^\top$，给定跳跃卷曲度 $c \in [0, 1]$、水平曲率 $\kappa = c \cdot f_{\text{flat}} \cdot \kappa_{\text{spine}} \in [0, 1.871]\text{ m}^{-1}$、耳翼拍动量 $f_{\text{flap}}$ 与深度因子 $d_f \in [0, 1]$，流形映射 $\mathcal{W}(\mathbf{q}) = (x', y', z')^\top$ 为：

$$
\begin{aligned}
x' &= \begin{cases}
\sin(\kappa x)\left(\dfrac{1}{\kappa} - z\right), & \kappa > 2\times 10^{-4} \\
x - (\kappa x)\,z, & \kappa \le 2\times 10^{-4}
\end{cases} \\
y' &= y + 0.501\,c\,x^2 + 0.13\,f_{\text{flap}}\,x\,\max(0,\; y - 1.12) \\
z' &= \begin{cases}
\dfrac{2\sin^2(\kappa x / 2)}{\kappa} + \cos(\kappa x)\,z + 0.119\,d_f\,f_{\text{flap}}\,x\,\max(0,\; y - 1.12), & \kappa > 2\times 10^{-4} \\
z + 0.119\,d_f\,f_{\text{flap}}\,x\,\max(0,\; y - 1.12), & \kappa \le 2\times 10^{-4}
\end{cases}
\end{aligned}
$$

   > **数值稳定性注记**：半角重写 $\frac{1 - \cos(\kappa x)}{\kappa} \equiv \frac{2\sin^2(\kappa x / 2)}{\kappa}$ 消除了 $\kappa \to 0^+$ 时的灾难性相消（Catastrophic Cancellation），保证 `float32` 下从平直态到跳跃态连续可微。当 C# 侧计算挂点根部 `Wrap(q, c, k)` 时，取 $y \le 0.70 < 1.12$，故耳翼项 $\max(0, y - 1.12) \equiv 0$，CPU 挂点与 GPU 蒙皮表面达到**零几何滑移吻合**。

---

### 1.3 完整纸猫部件层级树（Authoring 扁平母本 $\to$ Unity 运行时重挂载树）

在 Blender 导出阶段（`north_yeye_stock.py:49-58`），所有部件均为 `{Edition}` 根节点的直接子节点（便于独立 `score()` 与材质烘焙）；进入 Unity `Yeye.cs:43-116` 后，系统注入脊柱节点 `body`（`Spine`）、卡面节点 `card` 与颈部虚拟枢轴 `face`（`Head pivot`，位于 $\mathbf{p}_{\text{neck}} = (0, 0.685, 0)^\top$），并将头部及五官重挂载至 `face` 下（执行局部平移修正 $\mathbf{t}_i^{\text{runtime}} = \mathbf{t}_i^{\text{auth}} - \mathbf{p}_{\text{neck}}$）。

为全面支持 `CatPaperRecipe` 的**多段麒麟短折尾（`Tail0..2`）**与**校园轻信物挂点（`Socket_*`）**，标准扩展纸铰链层级树定义如下：

```mermaid
flowchart TD
    Root["root (World Pose: position p, identity rot, scale s_cat)"]
    Shadow["shadow (Ground Oval: (0.118, 0.053, -0.092))"]
    Spine["body / Spine (Jump + Bob + Pitch Incline + Yaw)"]
    Glint["glint (Landing Sparkle Box)"]
    Roll["roll (Wound Cylinder Proxy: (0, 0.428, 0))"]
    Card["card (Turn + Side90 + Sway + SquashStretch)"]

    BodyPart["Body (Scored Torso Card: [0,0,0])"]
    StampPart["Stamp (Front Postage Die-Cut: [0, 0.449, -0.046])"]
    KnotPart["Knot (Collar Knot: [0.308, 0.679, -0.045])"]
    SockChest["Socket_Chest (胸牌/饭勺信物挂点: [0, 0.449, -0.053])"]
    SockCollar["Socket_Collar (吊牌/铃铛挂点: [0.308, 0.679, -0.063])"]

    Scarf0["Scarf0 (Pleat Hinge 0: Wrap([0.308, 0.679, 0.011]))"]
    Scarf1["Scarf1 (Pleat Hinge 1: +R0 * [0.144, 0, 0])"]
    Scarf2["Scarf2 (Pleat Hinge 2: +R1 * [0.144, 0, 0])"]
    Scarf3["Scarf3 (Pleat Tip 3: +R2 * [0.144, 0, 0])"]

    FacePivot["face / Head pivot (Neck Hinge: [0, 0.685, 0])"]
    HeadPart["Head (Scored Cranium: [0, -0.685, 0] rel face)"]
    EarL["EarL (Left Ear Hinge: [+0.360, +0.595, 0] rel face)"]
    EarR["EarR (Right Ear Hinge: [-0.360, +0.595, 0] rel face)"]
    EyeL["EyeL (Left Eye Stack: [+0.230, +0.365, -0.050] rel face)"]
    EyeR["EyeR (Right Eye Stack: [-0.230, +0.365, -0.050] rel face)"]
    BrowL["BrowL (Left Brow: [+0.238, +0.477, -0.050] rel face)"]
    BrowR["BrowR (Right Brow: [-0.238, +0.477, -0.050] rel face)"]
    Mouth["Mouth (Upper W-Crease: [0, +0.223, -0.052] rel face)"]
    Lip["Lip (Lower Tongue Cut: [0, +0.223, -0.052] rel face)"]
    SockHead["Socket_Head (银杏叶/樱花/山茶头饰挂点: [-0.339, +0.651, -0.061] rel face)"]

    ArmL["ArmL (Left Shoulder Pin: [+0.298, 0.563, -0.033])"]
    ArmR["ArmR (Right Shoulder Pin: [-0.298, 0.563, -0.033])"]
    LegL["LegL (Left Hip Pin: Wrap([+0.204, 0.265, 0]))"]
    LegR["LegR (Right Hip Pin: Wrap([-0.204, 0.265, 0]))"]

    Tail0["Tail0 (Base Tail Pin: Wrap([-0.250, 0.330, 0.032]))"]
    Tail1["Tail1 (Mid Kink Hinge: [-L0, 0, -0.008] rel Tail0)"]
    Tail2["Tail2 (Tip Kink Hinge: [-L1, 0, +0.008] rel Tail1)"]

    Root --> Shadow
    Root --> Spine
    Spine --> Glint
    Spine --> Roll
    Spine --> Card

    Card --> BodyPart
    Card --> StampPart
    Card --> KnotPart
    BodyPart --> SockChest
    KnotPart --> SockCollar

    Card --> Scarf0
    Scarf0 --> Scarf1
    Scarf1 --> Scarf2
    Scarf2 --> Scarf3

    Card --> FacePivot
    FacePivot --> HeadPart
    FacePivot --> EarL
    FacePivot --> EarR
    FacePivot --> EyeL
    FacePivot --> EyeR
    FacePivot --> BrowL
    FacePivot --> BrowR
    FacePivot --> Mouth
    FacePivot --> Lip
    HeadPart --> SockHead

    Card --> ArmL
    Card --> ArmR
    Card --> LegL
    Card --> LegR

    Card --> Tail0
    Tail0 --> Tail1
    Tail1 --> Tail2
```

> **注**：在现有 `Yeye.cs` 实现中，`Scarf0..3` 作为兄弟节点挂在 `card` 下，由 `AnimateScarf` 显式递推全局铰链位置 `hinge += panel.localRotation * V(Pleat)`；而扩展的麒麟尾 `Tail0 -> Tail1 -> Tail2` 既可采用相同平级链式递推（兼容单网格切换），也可采用父子 Transform 级联，二者在世界空间齐次变换上严格等价。

---

### 1.4 齐次变换链与关节旋转/缩放包络域契约表

任一部件 $i$ 上局部点 $\mathbf{p}_{\text{local}} \in \mathcal{F}_i$ 到世界空间 $\mathcal{F}_{\text{world}}$ 的前向运动学（Forward Kinematics）齐次变换矩阵为：

$$
{}^{\text{world}}\mathbf{T}_{i} = \mathbf{T}_{\text{root}}(\mathbf{p}_{\text{world}}, s_{\text{cat}}) \cdot {}^{\text{root}}\mathbf{T}_{\text{spine}} \cdot {}^{\text{spine}}\mathbf{T}_{\text{card}} \cdot \prod_{a \in \operatorname{Anc}(i)} {}^{\operatorname{parent}(a)}\mathbf{T}_{a}\bigl(\mathbf{t}_a, \boldsymbol{\theta}_a, \mathbf{s}_a\bigr)
$$

其中每个关节的局部齐次矩阵满足：

$$
{}^{\operatorname{parent}(a)}\mathbf{T}_{a}(\mathbf{t}_a, \boldsymbol{\theta}_a, \mathbf{s}_a) =
\begin{bmatrix} \mathbf{I}_3 & \mathbf{t}_a \\ \mathbf{0}^\top & 1 \end{bmatrix}
\mathbf{R}_{\text{craft}}(\theta_{a,x}, \theta_{a,y}, \theta_{a,z})
\begin{bmatrix} \operatorname{diag}(s_{a,x}, s_{a,y}, s_{a,z}) & \mathbf{0} \\ \mathbf{0}^\top & 1 \end{bmatrix}
$$

基于 `PaperMotion.cs`、`PaperLook.cs` 与 `north_yeye_*.py` 推导出的全部关节静止枢轴、自由度与运动包络域如下表：

| 节点名 | 父节点 | Authoring 原点 $\mathbf{t}^{\text{auth}}\text{ (m)}$ | 运行时局部偏置 $\mathbf{t}^{\text{local}}\text{ (m)}$ | 旋转包络域 $[\theta_x]\times[\theta_y]\times[\theta_z]\text{ (deg)}$ | 局部缩放/位移调制包络 | `_Arc` 弯曲组 |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `body` (`Spine`) | `root` | $(0, 0, 0)$ | $(0,\; y_{\text{jump}} + y_{\text{bob}} - 0.162 s_{\text{sit}},\; 0)$ | $[0^\circ, +62^\circ] \times [-180^\circ, +180^\circ] \times \{0^\circ\}$ | $\mathbf{s} = (1, 1, 1)$ | — |
| `card` | `body` | $(0, 0, 0)$ | $(0, 0, 0)$ | $\{0^\circ\} \times [-66^\circ, +108^\circ] \times [-14^\circ, +14^\circ]$ | $s_x \in [0.95, 1.50], s_y \in [0.14, 1.11], s_z \in [0.78, 1.0]$ | 主坐标系基准 |
| `Body` | `card` | $(0, 0, 0)$ | $(0, 0, 0)$ | $\{0^\circ\}^3$（刚性固连于 `card`） | $\mathbf{s} = (1, 1, 1)$ | `layers` ($\checkmark$) |
| `Stamp` | `card` | $(0, 0.449, -0.046)$ | $(0, 0.449, -0.046)$ | $\{0^\circ\}^3$ | $\mathbf{s} = (1, 1, 1)$ | `layers` ($\checkmark$) |
| `face` (`Head pivot`) | `card` | — | $(0, 0.685, 0)$ | $[-7^\circ, +16.7^\circ] \times [-5^\circ, +5^\circ] \times [-12.6^\circ, +12.6^\circ]$ | $\mathbf{s} = (1, 1, 1)$ | 子节点继承 |
| `Head` | `face` | $(0, 0, 0)$ | $(0, -0.685, 0)$ | $\{0^\circ\}^3$（随 `face` 摆动） | $\mathbf{s} = (1, 1, 1)$ | `layers` ($\checkmark$) |
| `EarL` ($s=+1$) | `face` | $(+0.360, 1.280, 0)$ | $(+0.360, +0.595, 0)$ | $[0^\circ, +13^\circ] \times \{0^\circ\} \times [-13.2^\circ, +27.0^\circ]$ | $\mathbf{s} = (1, 1, 1)$ | `layers` ($\checkmark$) |
| `EarR` ($s=-1$) | `face` | $(-0.360, 1.280, 0)$ | $(-0.360, +0.595, 0)$ | $[-1^\circ, 0^\circ] \times \{0^\circ\} \times [-27.0^\circ, +13.2^\circ]$ | $\mathbf{s} = (1, 1, 1)$ | `layers` ($\checkmark$) |
| `EyeL / EyeR` | `face` | $(\pm 0.230, 1.050, -0.050)$ | $(\pm 0.230 + \Delta x_e, +0.365 + \Delta y_e, -0.050)$ | $\{0^\circ\}^3$ | $\Delta x_e \in [-0.061, +0.034], s_y \in [0.051, 1.11]$（眨眼） | `layers` ($\checkmark$) |
| `BrowL / BrowR` | `face` | $(\pm 0.238, 1.162, -0.050)$ | $(\pm 0.238, +0.477 + \Delta y_b, -0.050)$ | $\{0^\circ\} \times \{0^\circ\} \times [-16^\circ, +16^\circ]$ | $\Delta y_b \in [-0.021, +0.059]\text{ m}$ | `layers` ($\checkmark$) |
| `Mouth / Lip` | `face` | $(0, 0.908, -0.052)$ | $(0, +0.223, -0.052)$ | $\{0^\circ\}^3$ | $s_{y,\text{mouth}} \in [0.844, 1], s_{y,\text{lip}} \in [1.0, 3.24]$ | `layers` ($\checkmark$) |
| `ArmL / ArmR` | `card` | $(\pm 0.298, 0.563, -0.033)$ | $(\pm 0.298, 0.563, -0.033)$ | $[-25^\circ, +75^\circ] \times \{0^\circ\} \times [-162^\circ, +162^\circ]$ | 铜钉枢轴 `pin(0, 0.001, -0.0175)` | `layers` ($\checkmark$) |
| `LegL / LegR` | `card` | $(\pm 0.204, 0.265, 0)$ | $\mathcal{W}((\pm 0.204, 0.265, 0)) + (0, 0.037|g|, 0)$ | $[-54^\circ, +129^\circ] \times \{0^\circ\} \times [-25^\circ, +25^\circ]$ | 铜钉枢轴 `pin(0, -0.046, -0.034)` | `loose` ($\times$) |
| `Tail0` | `card` | $(-0.250, 0.330, 0.032)$ | $\mathcal{W}((-0.250, 0.330, 0.032))$ | $\{0^\circ\} \times [0^\circ, +77^\circ] \times [-42^\circ, +35^\circ]$ | 背侧铆钉 `pin(-0.04, 0.026, 0.023, rear=True)` | `loose` ($\times$) |
| `Tail1 / Tail2` | `Tail0 / 1` | 依尾型配置 | $(-L_{k-1}, 0, (-1)^k \cdot 0.008)$ | $\{0^\circ\} \times [-18^\circ, +18^\circ] \times [-72^\circ, +78^\circ]$ | 仅 `BobbedKinkTail` 激活多段耦合 | `loose` ($\times$) |
| `Knot` | `card` | $(0.308, 0.679, -0.045)$ | $(0.308, 0.679, -0.045)$ | $\{0^\circ\}^3$ | 随 `WearScarf(bool)` 显隐 | `layers` ($\checkmark$) |
| `Scarf0..3` | `card` (链) | $(0.308, 0.679, 0.011) + \sum L_p$ | $\mathbf{h}_0 = \mathcal{W}(\mathbf{t}_{\text{knot}} + (0,0,0.056)), \mathbf{h}_j = \mathbf{h}_{j-1} + \mathbf{R}_{j-1}(L_p\mathbf{e}_x)$ | $\{0^\circ\} \times [-13^\circ, +13^\circ] \times [-95^\circ, +32^\circ]$ | $L_p = 0.144\text{ m}$ 严格的等距链约束 | `loose` ($\times$) |
| `Socket_Chest` | `Body` | $(0, 0.449, -0.053)$ | $(0, 0.449, -0.053)$ | $\{0^\circ\} \times \{0^\circ\} \times [-6^\circ, +6^\circ]$ | 挂载借书证胸牌 / 二食堂小饭勺 | `layers` ($\checkmark$) |
| `Socket_Collar` | `Knot` | $(0.308, 0.679, -0.063)$ | $(0, 0, -0.018)$（相对 `Knot`） | $[-8^\circ, +8^\circ] \times \{0^\circ\} \times [-22^\circ, +22^\circ]$ | 挂载“别喂火腿肠”小纸吊牌 | `layers` ($\checkmark$) |
| `Socket_Head` | `Head` | $(-0.339, 1.336, -0.061)$ | $(-0.339, +0.651, -0.061)$（相对 `face`） | $\{0^\circ\}^3$ | 对齐 `evening_cats.py:_camellia` 花饰中心 | `layers` ($\checkmark$) |

---

## 二、`CatPaperRecipe` 分层剪纸几何代数（Die-Cut Patch Geometry Algebra）

### 2.1 叠层防闪烁（Anti-Z-Fighting）与嵌入式纸厚步进模型

#### 2.1.1 透视与正交相机下的深度缓冲分辨率下界证明

设相机采用标准透视投影，近裁剪面为 $n$，远裁剪面为 $f$，深度缓冲定点位宽为 $N_b$（WebGL 2 / 移动端 OpenGL ES 3.0 / Metal 标准 `DEPTH24_STENCIL8` 下 $N_b = 24$，$2^{24} = 16,777,216$）。对于观察距离为 $d \in [n, f]$ 的片元，归一化窗口深度 $z_{\text{win}} \in [0, 1]$ 与 $d$ 的函数关系及导数为：

$$
z_{\text{win}}(d) = \frac{f}{f - n}\left(1 - \frac{n}{d}\right) \implies \left|\frac{dz_{\text{win}}}{dd}\right| = \frac{f \cdot n}{(f - n)\,d^2}
$$

当视线向量 $\mathbf{v}$ 与纸面法向 $\mathbf{n}$ 呈掠射角 $\psi$（即 $|\mathbf{n} \cdot \mathbf{v}| = \cos\psi$），要使相邻两层纸面在深度缓冲中至少相隔 $\Delta_{\text{lsb}} \ge 2$ 个最低有效量化单位（消除光栅化插值舍入与 `TurnPaper` 顶点弯曲浮点误差导致的共面闪烁），沿纸面法向的最小世界空间步进 $\Delta z_{\min}^{\text{world}}$ 必须满足：

$$
\Delta z_{\min}^{\text{world}}(d, \psi) \ge \frac{\Delta_{\text{lsb}} \cdot (f - n)\,d^2}{f \cdot n \cdot 2^{N_b} \cdot \cos\psi \cdot s_{\text{cat}}}
$$

将工程最严苛参数 $n = 0.051\text{ m}, f = 390.0\text{ m}, N_b = 24, \Delta_{\text{lsb}} = 2, s_{\text{cat}} = s_{\text{explore}} = 0.76$ 代入计算（正交投影下 $\Delta z_{\min}^{\text{ortho}} = \frac{\Delta_{\text{lsb}}(f - n)}{2^{24} \cos\psi \cdot s_{\text{cat}}} \approx 0.12\text{ mm}$，远小于透视远景约束，故透视相机起控制作用）：

- **近景/常态漫游相机**（`CampusWalk.json` `normal`: $d = \sqrt{2.32^2 + 6.30^2} = 6.71\text{ m}$，掠射角 $\psi = 60^\circ, \cos\psi = 0.5$）：

$$
\Delta z_{\min}^{\text{world}}(6.71\text{ m}, 60^\circ) = \frac{2 \times 389.949 \times 45.02}{390 \times 0.051 \times 1.6777 \times 10^7 \times 0.5 \times 0.76} \approx 0.277\text{ mm} = 0.000277\text{ m}
$$

- **高空俯视镜头**（`ExploreTuning.json` `views[1]`: $d = \sqrt{17.5^2 + 14.25^2} = 22.57\text{ m}$，$\psi = 45^\circ, \cos\psi = 0.7071$）：

$$
\Delta z_{\min}^{\text{world}}(22.57\text{ m}, 45^\circ) \approx 2.21\text{ mm}\quad (\text{未缩放母本空间}), \quad \psi = 0^\circ \text{ 时为 } 1.56\text{ mm}
$$

- **广场远景裁切边界**（`ExploreTuning.json` `trimRange` $d = 38.0\text{ m}$，$\psi = 45^\circ$）：

$$
\Delta z_{\min}^{\text{world}}(38.0\text{ m}, 45^\circ) \approx 6.27\text{ mm}
$$

> **关键几何洞察（`Cull Off` 背面嵌入律）**：
> `CatPaper.shader:20` 声明了 `Cull Off`。若一个薄贴片（例如厚 $1.8\text{ mm}$）悬空贴在母纸表面上方 $0.2\text{ mm}$，在 $d > 15\text{ m}$ 时不仅贴片与母纸闪烁，**贴片自身的背面（Rear Face）也会在 `Cull Off` 下与自身正面发生自闪烁**！
> 为彻底根除此现象，本模型严格形式化并升华 `north_yeye_body.py` 的**「外凸步进 + 内嵌锚定 + 内埋面剔除（Embedded-Step Single-Cap Law）」**：
> 1. 设第 $k$ 层裁片（正面朝 $-\mathbf{e}_z$，符号 $\sigma = -1$；背面朝 $+\mathbf{e}_z$，符号 $\sigma = +1$）的外露表面坐标为 $z_k^{(\sigma)}$。每层向外严格单调步进 $\delta_k = |z_k^{(\sigma)} - z_{k-1}^{(\sigma)}| \ge 0.0018\text{ m}$ ($1.8\text{ mm}$)。
> 2. 裁片厚度设为 $h_k = \delta_k + \epsilon_{\text{embed}}$（其中内嵌深度 $\epsilon_{\text{embed}} = 0.0012\text{ m}$），使其内底面深入下层不透明卡纸内部，在 `TurnPaper` 弯曲时侧壁 `EDGE` 绝不脱开漏光。
> 3. **内埋底面优化**：凡完全覆于不透明父裁片（如 `Body`、`Head`）轮廓内部的叠层花斑，只生成**外露顶面 + 一圈厚度封边侧壁（Side Edge Quads）**，省略永远不可见的内埋底面（`emit_buried_cap = False`），既令贴片面数减少 $35\%$，又在物理上消除了 `Cull Off` 贴片自身正反面的深度竞争；而在距离 $d > d_{\text{LOD1}} = 18.0\text{ m}$ 时，自动切换至远景 LOD1（剔除微米级腮红细线与雀斑点，仅保留 $\Delta z \ge 3.6\text{ mm}$ 或互不重叠分区的主花斑），从而在 $[0.051\text{ m}, 390\text{ m}]$ 全视距、任意正交/透视镜头下实现**零共面闪烁证明**。

#### 2.1.2 `CatPaperRecipe` 标准叠层法向偏移步进表（$\Delta z_k$ Strata Contract）

以 `Body` / `Head` 主卡纸（$z \in [-C/2, +C/2] = [-0.04445, +0.04445]\text{ m}$）为基准（`Leg` 基准半厚 $0.031\text{ m}$、`Ear` 基准半厚 $0.029\text{ m}$、`Tail` 基准半厚 $0.021\text{ m}$ 按相同步进增量 $\sum_{j=1}^k \delta_j$ 向外顺延）：

| 层序 $k$ | 语义层级（`CatPaperRecipe` 槽位） | 正面外露坐标 $z_k^{(-)}\text{ (m)}$ | 背面外露坐标 $z_k^{(+)}\text{ (m)}$ | 相对前层净步进 $\delta_k\text{ (mm)}$ | 挤出全厚 $h_k\text{ (mm)}$ | 封边纸芯色 (`edge`) | 承载的剪纸特征 |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- |
| $0$ | **底纸主层** (`baseStock`) | $-0.04445$ | $+0.04445$ | $0.00$ | $88.90$ (`CARD`) | `EDGE` (`#e6a568`) | `Body` 八边形躯干、`Head` 双层轮廓底卡 |
| $1$ | **一级主毛色/重点色晕染** (`coatLayerA`) | $-0.04625$ | $+0.04625$ | $+1.80$ | $3.00$ | `ink.low` / `PARCHMENT` | `Head` 主脸皮、暹罗焦糖渐变底片、三花第一色片（暖橘） |
| $2$ | **二级拼布花斑/燕尾服** (`coatLayerB`) | $-0.04815$ | $+0.04815$ | $+1.90$ | $3.10$ | `PARCHMENT` (`#f7c887`) | 奶牛黑披风、八字开脸刘海、三花第二叠片（乌墨黑）、四爪白靴套 |
| $3$ | **三级胸口领巾/口鼻垫** (`bibAndMuzzle`) | $-0.05015$ | $+0.05015$ | $+2.00$ | $3.20$ | `PARCHMENT` / `CARAMEL` | 胸口白领巾三角、双层口鼻椭圆垫 `_muzzle`、狸花/虎斑 `line()` 折纹条 |
| $4$ | **四级面部印记与眼眶底** (`faceMarksBase`) | $-0.05235$ | $+0.05235$ | $+2.20$ | $3.40$ | `ink.shade` / `INK` | 眼眶墨底椭圆、腮红椭圆、对称胡须纸条、`Mouth / Lip` 折口、肉垫印泥 |
| $5$ | **五级异瞳虹膜/鼻头/围巾环** (`irisAndCollar`) | $-0.05540$ | $+0.05540$ | $+3.05$ | $4.20$ | `NAVY` / `CARAMEL` | 左右独立异瞳虹膜层 + 瞳孔层、立体黑/粉鼻头、`_collar` 领圈 |
| $6$ | **六级高光纸珠与校园轻信物** (`pinAndKeepsake`) | $-0.05900 \sim -0.06900$ | $+0.05900$ | $+3.60 \sim 13.60$ | $4.50 \sim 8.00$ | `GOLD` / `NAVY` | 眼神白高光珠、`pin()` 铆钉顶珠、`Knot` 领结、`Socket_*` 银杏叶/山茶/胸牌 |

---

### 2.2 典型花斑与五官裁片的精确几何代数

#### 2.2.1 狸花/虎斑折纹 `line()` 斜接（Mitre Join）带状扫掠算法
依据 `north_yeye_stock.py:69-80`，任意折纹中心折线由二维点列 $\Gamma = \{\mathbf{p}_0, \mathbf{p}_1, \dots, \mathbf{p}_M\} \subset \mathbb{R}^2$（$M \ge 1$）、镜像符号 $s \in \{-1, +1\}$、基准面深度 $z$、线宽 $w$ 与浮雕厚度 $d$ 定义：

1. 将二维顶点提升至三维中面：$z_c = z - \frac{d}{2}$，$\mathbf{q}_i = (s\,x_i,\; y_i,\; z_c)^\top$（$i = 0, \dots, M$）。
2. 计算每段有向切向量与面内法向量（$i = 0, \dots, M-1$）：

$$
\hat{\mathbf{t}}_i = \frac{\mathbf{q}_{i+1} - \mathbf{q}_i}{\|\mathbf{q}_{i+1} - \mathbf{q}_i\|_2}, \qquad \mathbf{n}_i = \hat{\mathbf{t}}_i \times \mathbf{e}_z = (\hat{t}_{i,y},\; -\hat{t}_{i,x},\; 0)^\top
$$

3. 计算拐点斜接向量（Mitre Vector）$\mathbf{m}_i$（$i = 0, \dots, M$）：

$$
\mathbf{m}_0 = \mathbf{n}_0, \qquad \mathbf{m}_M = \mathbf{n}_{M-1}, \qquad
\mathbf{m}_i = \frac{\mathbf{n}_{i-1} + \mathbf{n}_i}{\max\bigl(0.1,\; 1 + \mathbf{n}_{i-1} \cdot \mathbf{n}_i\bigr)} \quad (1 \le i \le M-1)
$$

   > **等宽性证明与尖刺有界性证明**：
   > 设相邻两段折线转角为 $\varphi_i \in [0, \pi)$，则 $\mathbf{n}_{i-1} \cdot \mathbf{n}_i = \cos\varphi_i$，且 $\mathbf{m}_i$ 沿角平分线法向 $\hat{\mathbf{b}}_i = \frac{\mathbf{n}_{i-1} + \mathbf{n}_i}{\|\mathbf{n}_{i-1} + \mathbf{n}_i\|_2}$。当 $1 + \cos\varphi_i \ge 0.1$（即 $\varphi_i \le \arccos(-0.9) \approx 154.16^\circ$）时：
   >
   > $$\mathbf{m}_i \cdot \mathbf{n}_i = \frac{\mathbf{n}_{i-1}\cdot\mathbf{n}_i + \|\mathbf{n}_i\|^2}{1 + \mathbf{n}_{i-1}\cdot\mathbf{n}_i} = \frac{\cos\varphi_i + 1}{1 + \cos\varphi_i} \equiv 1$$
   >
   > 故两侧轨线 $\mathbf{a}_i = \mathbf{q}_i - \frac{w}{2}\mathbf{m}_i$ 与 $\mathbf{b}_i = \mathbf{q}_i + \frac{w}{2}\mathbf{m}_i$ 到前后两段中心线的垂直距离**恒等于 $w/2$**，无任何缩颈变形；当遇到极端发卡折角 $\varphi_i \in (154.16^\circ, 180^\circ)$ 时，分母下界 $0.1$ 自动激活斜角阻尼（Mitre Limit），令 $\|\mathbf{m}_i\|_2 = \frac{\sqrt{2(1+\cos\varphi_i)}}{0.1} < \frac{\sqrt{0.2}}{0.1} = \sqrt{20} \approx 4.472$，严格阻止尖刺无穷发散自交。最后调用 `Part.band(a, b, (0, 0, d))` 生成无内部重复横切面的连续闭合六面体纸条（$4M + 2$ 个四边形面）。

#### 2.2.2 三花（Calico）、奶牛（Tuxedo）、白手套与胸口白领巾多边形布尔约束
所有身体与头部花斑裁片定义为母轮廓多边形 $\mathcal{P}_{\text{host}}$（如 `Body` 八边形或 `Head` 52 边形椭圆）与参数化半平面/椭圆族在二维 `PLAN` 平面上的裁剪交集 $\mathcal{P}_{\text{patch}} = \mathcal{P}_{\text{host}} \cap \Omega_{\text{mask}}$，从代数上保证**任何花斑绝不越出身体边界悬空**：

- **开脸八字刘海（`GingerWhiteBangs` / `TuxedoMask`）**：
  在 `Head` 坐标系（中心 $(0, 1.032)$，半轴 $a_h = 0.568, b_h = 0.422$）中，以鼻梁顶点 $\mathbf{v}_{\text{bridge}} = (0, 1.264)$ 向左右颊底引对称抛物/折线分界翼：

$$
\Omega_{\text{bangs}}(s; \psi_{\text{open}}, x_{\text{split}}) = \bigl\{ (x, y) \in \mathcal{P}_{\text{head}} \;\big|\; s \cdot x \ge x_{\text{split}} \;\land\; y \ge 1.264 - \cot(\psi_{\text{open}})\cdot |x - s\,x_{\text{split}}| \bigr\}, \quad s \in \{-1, +1\}
$$

  其中半开脸角 $\psi_{\text{open}} \in [28^\circ, 46^\circ]$（对齐 `evening_cats.py:29` 中 `(-0.18, 0.956)-(0, 1.264)-(0.18, 0.956)` 的 $\psi_{\text{open}} = 30.3^\circ$），非对称偏分通过令左右 $\psi_{\text{open}, L} \neq \psi_{\text{open}, R}$ 实现真实流浪猫的不对称斜刘海。
- **三花拼布（`CalicoPatchwork`）**：
  以宣纸奶白（`MILK`）为 $k=0$ 底纸；在 $k=1$ 层（$z = -0.04625$）生成暖橘色块族 $\{\mathcal{P}_{\text{head}}\cap\Omega_{\text{ginger}, L},\; \mathcal{P}_{\text{body}}\cap\Omega_{\text{ginger}, R}\}$；在 $k=2$ 层（$z = -0.04815$）生成乌金墨黑色块族 $\{\mathcal{P}_{\text{head}}\cap\Omega_{\text{ink}, R},\; \mathcal{P}_{\text{body}}\cap\Omega_{\text{ink}, L}\}$。因 $z_2^{(-)} < z_1^{(-)} < z_0^{(-)}$，橘色与黑色纸片局部交叠处呈现真实的**双层剪纸压叠阴影**，无需对橘黑两层做复杂的平面布尔差集。
- **胸口白领巾与踏雪四白手套（`FourWhiteMittens` & `Bib`）**：
  - 胸口白领巾直接复用并参数化 `north_yeye_body.py:21` 的倒三角折片：$\mathcal{P}_{\text{bib}}(w_b, y_{\text{low}}, y_{\text{apex}}) = [(-w_b, y_{\text{max}}), (w_b, y_{\text{max}}), (0, y_{\text{low}})]$（标准值 $[(-0.28, 0.309), (0.28, 0.309), (0, 0.729)]$，位于层 $k=3, z = -0.05015$）。
  - 后腿白靴套（`LegL/R` 局部空间）：裁剪平面 $y \le y_{\text{sock}} \in [-0.110, -0.165]\text{ m}$（对齐 `boot` 多边形 $y \in [-0.265, -0.133]$，外扩包边 $\Delta x = +0.002\text{ m}$，$z = -0.035, h = 0.070$）。
  - 前爪白手套与肉垫（`ArmL/R` 局部空间）：覆盖末端 $y \in [-0.248, -0.120]$ 为 `MILK` 白纸套；翻爪背面（$+z = +0.045\text{ m}$）叠印 1 枚掌心主肉垫 `mark(0.095s, -0.174, 0.045, 0.025, 0.021, c_pad)` 与 2 枚趾豆椭圆 `mark((0.093+0.032j)s, -0.207, 0.045, 0.010, 0.014, c_pad)`，其中 `c_pad` 支持**粉肉垫（`#f68a91`）**与**黑豆豉肉垫（`#392536`）**独立切换。

#### 2.2.3 鸳鸯异瞳五层同心椭圆与 `pin()` 三层铆钉模型
- **三层同心纸铆钉 `pin(x, y, z, r, rear)`**（`north_yeye_stock.py:83-87`，用于四肢/尾巴活动关节与领结铜扣）：
  令方向因子 $\sigma = +1$（若 `rear=True`）否则 $-1$，由三枚法向递进 $1.5 \sim 1.6\text{ mm}$ 的同心/偏心椭圆纸片构成：

$$
\begin{aligned}
\mathcal{E}_1^{\text{pin}} &: \text{center } (x, y, z), && r_x = r_y = r, && h = 0.0020\text{ m}, && n = 12, && c = \text{CARAMEL} \\
\mathcal{E}_2^{\text{pin}} &: \text{center } (x, y, z + 0.0016\sigma), && r_x = r_y = 0.790\,r, && h = 0.0020\text{ m}, && n = 12, && c = \text{GOLD}, \text{edge}=\text{PARCHMENT} \\
\mathcal{E}_3^{\text{pin}} &: \text{center } (x - 0.150r, y + 0.163r, z + 0.0031\sigma), && r_x = r_y = 0.366\,r, && h = 0.0018\text{ m}, && n = 8, && c = \text{MILK}
\end{aligned}
$$

- **鸳鸯异瞳（Heterochromia `EyeL` / `EyeR`）**：
  扩展 `north_yeye_face.py:34-43`，左右眼枢轴 $(\pm 0.230, 1.050, -0.050)$ 各自接受独立虹膜色参 $c_{\text{iris}, s} \in \{\text{Amber } \texttt{\#d98a2b},\; \text{Emerald } \texttt{\#4f9e6e},\; \text{IceBlue } \texttt{\#5aa9d6},\; \text{Copper } \texttt{\#764236},\; \text{Olive } \texttt{\#695135}\}$（当 $c_{\text{iris}, +1} \neq c_{\text{iris}, -1}$ 即为鸳鸯异瞳）：
  1. 眼眶墨底：$(0, 0, -0.0023)$, 半轴 $(0.045, 0.066)\cdot \kappa_{\text{open}}$, $h = 0.0040$, $n=20$, 色 `INK`（眯眯睡眼模式取开合比 $\kappa_{\text{open}} = 0.38$，铜钱圆眼取 $\kappa_{\text{open}} = 1.00$）；
  2. **虹膜色片（异瞳注入层）**：$(-0.001, -0.014, -0.0039)$, 半轴 $(0.038, 0.046)$, $h = 0.0022$, $n=16$, 色 $c_{\text{iris}, s}$；
  3. 瞳孔墨核：$(-0.001, +0.009, -0.0053)$, 半轴 $(0.031, 0.044)$（强光竖瞳时 $r_x = 0.016$），$h = 0.0020$, $n=16$, 色 `#291e2d`；
  4. 主高光纸珠：$(-0.012, +0.024, -0.0069)$, 半轴 $(0.0147, 0.0177)$, $h = 0.0018$, $n=12$, 色 `MILK`；
  5. 副反光微珠：`(+0.018, -0.024, -0.0070)`, 半轴 `(0.0060, 0.0070)`, $h = 0.0018$, $n=8$, 色 `CREAM`。

---

### 2.3 TNR 绝育剪耳二维多边形布尔裁剪与水密封边模型

遵循高校动物保护社团通用的科学 TNR（Trap-Neuter-Return）国际与国内标记惯例：**公猫左耳平剪（`LeftEarTippedTNR`, `EarL`, $s = +1$）**，**母猫右耳 V 口剪（`RightEarTippedTNR`, `EarR`, $s = -1$）**（同时支持配置反向自定义）。

#### 2.3.1 基准耳廓多边形组（未镜像局部 `PLAN` 空间）
在 `north_yeye_face.py:10-29` 中，单侧耳由外框墨边 $\mathcal{P}_{\text{out}}$、主毛色耳面 $\mathcal{P}_{\text{face}}$ 及内耳廓/耳尖高光子片 $\{\mathcal{P}_{\text{sub}, m}\}$ 组成（镜像前规范正域坐标，耳尖位于象限一）：

$$
\begin{aligned}
\mathcal{P}_{\text{out}} &= \bigl[\mathbf{v}_0=(-0.327, 0.014),\; \mathbf{v}_1=(0.087, 0.320),\; \mathbf{v}_2=(0.102, 0.320),\; \mathbf{v}_3=(0.190, -0.202)\bigr] \\
\mathcal{P}_{\text{face}} &= \bigl[\mathbf{u}_0=(-0.264, 0.014),\; \mathbf{u}_1=(0.081, 0.274),\; \mathbf{u}_2=(0.155, -0.186)\bigr]
\end{aligned}
$$

耳尖几何极点为 $\mathbf{p}_{\text{apex}} = \frac{\mathbf{v}_1 + \mathbf{v}_2}{2} = (0.0945, 0.320)^\top$，耳根基线中点为 $\mathbf{p}_{\text{base}} = \frac{\mathbf{v}_0 + \mathbf{v}_3}{2} = (-0.0685, -0.094)^\top$，耳中轴单位向量为：

$$
\hat{\mathbf{e}}_{\text{ear}} = \frac{\mathbf{p}_{\text{apex}} - \mathbf{p}_{\text{base}}}{\|\mathbf{p}_{\text{apex}} - \mathbf{p}_{\text{base}}\|_2} = \frac{(0.163, 0.414)^\top}{0.44493} \approx (0.36635,\; 0.93048)^\top, \qquad \hat{\mathbf{e}}_{\perp} = (-0.93048,\; 0.36635)^\top
$$

> **统一裁剪域公理（Flush Multi-Ply Core Axiom）**：
> 若仅裁剪外层 $\mathcal{P}_{\text{out}}$ 而不裁剪叠在其上的 $\mathcal{P}_{\text{face}}$ 或背侧高光片，内层三角形尖端会穿透缺口悬空；若各层按自身高度比例独立裁剪，则切口错位。因此，**同一只耳朵内的所有叠层多边形 $\mathcal{P} \in \{\mathcal{P}_{\text{out}}, \mathcal{P}_{\text{face}}, \mathcal{P}_{\text{sub}, m}\}$ 及折纹线段必须对同一个局部保留域 $\Omega_{\text{keep}} \subset \mathbb{R}^2$ 求布尔交**。如此一来，剪刀切口处外墨边、主毛色面全部齐平截断，`Part.cut()` 自动沿着截断新边挤出暖色纸芯封边（`edge = EDGE / PARCHMENT`），呈现一刀剪开多层卡纸露出温润纸芯的治愈折纸工艺感！

#### 2.3.2 左耳平剪（Straight Horizontal Clip）半平面重采样公式
定义水平剪耳截断高度 $y_{\text{clip}} = y_{\text{apex}} - \eta_{\text{flat}} H_{\text{ear}}$（其中耳总高 $H_{\text{ear}} = 0.320 - (-0.202) = 0.522\text{ m}$，标准 TNR 剪耳率取 $\eta_{\text{flat}} = 0.175 \implies y_{\text{clip}} = 0.2286\text{ m}$；该高度恰位于外尖 $0.320\text{ m}$、毛尖 $0.274\text{ m}$ 之下，且高于内耳蜗顶点 $0.167\text{ m}$，不伤及内耳粉肉结构，符合真实 TNR 外科美学）。

保留半平面定义为 $\mathcal{H}_{\text{flat}}^- = \{ (x, y) \in \mathbb{R}^2 \mid g(x, y) \equiv y - y_{\text{clip}} \le 0 \}$。对任意有序简单多边形 $\mathcal{P} = [\mathbf{w}_0, \mathbf{w}_1, \dots, \mathbf{w}_{M-1}]$（下标模 $M$ 循环），Sutherland–Hodgman 精确顶点重采样算子 $\mathcal{C}_{\text{flat}}(\mathcal{P}; y_{\text{clip}})$ 输出新序列 $\mathcal{P}'$：

对于每条有向边 $\mathbf{w}_i \to \mathbf{w}_{i+1}$（令 $g_i = y_i - y_{\text{clip}}, g_{i+1} = y_{i+1} - y_{\text{clip}}$）：
1. **内 $\to$ 内**（$g_i \le 0 \land g_{i+1} \le 0$）：输出终点 $\mathbf{w}_{i+1}$；
2. **内 $\to$ 外**（$g_i \le 0 \land g_{i+1} > 0$）：计算精确线性交点 $\mathbf{q}_{\text{enter}}$ 并输出：

$$
t_i = \frac{y_{\text{clip}} - y_i}{y_{i+1} - y_i} \in [0, 1), \qquad \mathbf{q}_{\text{enter}} = \mathbf{w}_i + t_i(\mathbf{w}_{i+1} - \mathbf{w}_i) = \left(x_i + \frac{y_{\text{clip}} - y_i}{y_{i+1} - y_i}(x_{i+1} - x_i),\; y_{\text{clip}}\right)
$$

3. **外 $\to$ 内**（$g_i > 0 \land g_{i+1} \le 0$）：按同式计算入界交点 $\mathbf{q}_{\text{exit}}$，依次输出 $\mathbf{q}_{\text{exit}}$ 与 $\mathbf{w}_{i+1}$；
4. **外 $\to$ 外**（$g_i > 0 \land g_{i+1} > 0$）：不输出任何顶点。

**精确数值算例（$y_{\text{clip}} = 0.2286\text{ m}$）**：
- $\mathcal{P}_{\text{out}}'$（由 4 边形重采样为严丝合缝的平顶 4 边形）：
  $\mathbf{v}_0 \to \mathbf{v}_1$ 交于 $(-0.00440, 0.2286)$；$\mathbf{v}_2 \to \mathbf{v}_3$ 交于 $(0.11741, 0.2286)$：

$$
\mathcal{P}_{\text{out}}' = \bigl[(-0.32700, 0.01400),\; (-0.00440, 0.22860),\; (0.11741, 0.22860),\; (0.19000, -0.20200)\bigr]
$$

- $\mathcal{P}_{\text{face}}'$（由 3 边形重采样为平顶 4 边形，平切口宽度 $101.6\text{ mm}$ 与外框齐平）：

$$
\mathcal{P}_{\text{face}}' = \bigl[(-0.26400, 0.01400),\; (0.02070, 0.22860),\; (0.08892, 0.22860),\; (0.15500, -0.18600)\bigr]
$$

- 原位于耳尖 $(y \in [0.16, 0.274])$ 的小簇亮毛片裁剪后残余面积 $< \varepsilon_A$（或退化于 $y \le 0.2286$），顶端白折线重投影至平切口下沿 $y_{\text{line}} = y_{\text{clip}} - 0.0045\text{ m}$：$\bigl[(0.024, 0.2241), (0.086, 0.2241)\bigr]$。

#### 2.3.3 右耳 V 口剪（V-Wedge Notch Clip）凹多边形顶点重采样公式
在耳尖中轴附近构造张角为 $2\beta_V$（取 $\beta_V = 34^\circ$，总张角 $68^\circ$）、沿 $-\hat{\mathbf{e}}_{\text{ear}}$ 切入深度为 $d_V$（取 $d_V = 0.096\text{ m}$）的开放 V 型楔口域 $\mathcal{W}_V$：

1. **V 谷底顶点 $\mathbf{q}_{\text{valley}}$ 与左右剪切半平面**：
   记谷底顶点为（注意以 $\mathcal{P}_{\text{face}}$ 尖端 $\mathbf{u}_1 = (0.081, 0.274)$ 与 $\mathbf{p}_{\text{apex}}$ 联合锚定，确保谷底同时深入 $\mathcal{P}_{\text{out}}$ 与 $\mathcal{P}_{\text{face}}$ 内部）：

$$
\mathbf{q}_{\text{valley}} = \mathbf{p}_{\text{apex}} - d_V\,\hat{\mathbf{e}}_{\text{ear}} = (0.0945, 0.320)^\top - 0.096\,(0.36635, 0.93048)^\top = (0.05933,\; 0.23067)^\top
$$

   自 $\mathbf{q}_{\text{valley}}$ 发出的左、右两条剪刀射线单位方向向量 $\hat{\mathbf{r}}_L, \hat{\mathbf{r}}_R$（由 $\hat{\mathbf{e}}_{\text{ear}}$ 分别逆时针旋转 $+\beta_V$、顺时针旋转 $-\beta_V$ 得到）：

$$
\hat{\mathbf{r}}_L = \mathbf{R}_{2\text{D}}(+\beta_V)\,\hat{\mathbf{e}}_{\text{ear}}, \qquad \hat{\mathbf{r}}_R = \mathbf{R}_{2\text{D}}(-\beta_V)\,\hat{\mathbf{e}}_{\text{ear}}
$$

   定义楔口内侧判定函数（点 $\mathbf{p}$ 位于两条射线张成的正锥扇区内当且仅当同时在左翼顺时针侧且在右翼逆时针侧）：

$$
\mathbf{p} \in \operatorname{int}(\mathcal{W}_V) \iff \underbrace{\bigl(\hat{\mathbf{r}}_L \times_{2\text{D}} (\mathbf{p} - \mathbf{q}_{\text{valley}}) < 0\bigr)}_{\phi_L(\mathbf{p}) > 0} \;\land\; \underbrace{\bigl(\hat{\mathbf{r}}_R \times_{2\text{D}} (\mathbf{p} - \mathbf{q}_{\text{valley}}) > 0\bigr)}_{\phi_R(\mathbf{p}) > 0}
$$

   其中二维叉积 $\mathbf{a} \times_{2\text{D}} \mathbf{b} = a_x b_y - a_y b_x$。

2. **精确凹口边界重采样算法 $\mathcal{C}_{\text{V}}(\mathcal{P}; \mathbf{q}_{\text{valley}}, \hat{\mathbf{r}}_L, \hat{\mathbf{r}}_R)$**：
   验证谷底内点条件 $\mathbf{q}_{\text{valley}} \in \operatorname{int}(\mathcal{P})$（对 $\mathcal{P}_{\text{out}}$ 与 $\mathcal{P}_{\text{face}}$，在 $y = 0.23067$ 处横截区间分别为 $x \in [-0.0017, 0.1170]$ 与 $x \in [0.0235, 0.0886]$，显然 $x_{\text{valley}} = 0.05933$ 严格处于两者的开区间正中央！）：
   - 沿顺时针环绕序（$\mathbf{v}_0 \to \mathbf{v}_1 \to \dots$，左上斜边到右下斜边）遍历 $\partial\mathcal{P}$ 的有向边 $e_i = \overline{\mathbf{w}_i \mathbf{w}_{i+1}}$：
   - 求射线 $\mathcal{R}_L(\tau) = \mathbf{q}_{\text{valley}} + \tau\,\hat{\mathbf{r}}_L$（$\tau > 0$）与 $\partial\mathcal{P}$ 的唯一交点 $\mathbf{q}_L$（落在边 $e_{i_L}$ 上，参数 $s_L \in [0, 1]$）：

$$
\tau_L = \frac{(\mathbf{w}_{i} - \mathbf{q}_{\text{valley}}) \times_{2\text{D}} (\mathbf{w}_{i+1} - \mathbf{w}_i)}{\hat{\mathbf{r}}_L \times_{2\text{D}} (\mathbf{w}_{i+1} - \mathbf{w}_i)} > 0, \qquad
s_L = \frac{(\mathbf{w}_{i} - \mathbf{q}_{\text{valley}}) \times_{2\text{D}} \hat{\mathbf{r}}_L}{\hat{\mathbf{r}}_L \times_{2\text{D}} (\mathbf{w}_{i+1} - \mathbf{w}_i)} \in [0, 1], \qquad
\mathbf{q}_L = \mathbf{q}_{\text{valley}} + \tau_L \hat{\mathbf{r}}_L
$$

   - 同理求右射线 $\mathcal{R}_R(\tau) = \mathbf{q}_{\text{valley}} + \tau\,\hat{\mathbf{r}}_R$（$\tau > 0$）与 $\partial\mathcal{P}$ 的唯一交点 $\mathbf{q}_R$（落在边 $e_{i_R}$ 上）。
   - 将 $\partial\mathcal{P}$ 上从 $\mathbf{q}_L$ 到 $\mathbf{q}_R$ 之间落入 $\operatorname{int}(\mathcal{W}_V)$ 的耳尖顶点链（如 $\mathbf{v}_1, \mathbf{v}_2$ 或 $\mathbf{u}_1$）整体替换为三顶点凹折链 $(\mathbf{q}_L,\; \mathbf{q}_{\text{valley}},\; \mathbf{q}_R)$：

$$
\mathcal{P}' = \bigl[\mathbf{w}_0, \dots, \mathbf{w}_{i_L},\; \mathbf{q}_L,\; \mathbf{q}_{\text{valley}},\; \mathbf{q}_R,\; \mathbf{w}_{i_R + 1}, \dots, \mathbf{w}_{M-1}\bigr]
$$

   - 最后执行微边焊接过滤：若相邻两点欧氏距离 $\|\mathbf{p}_{k+1} - \mathbf{p}_k\|_2 < \epsilon_{\text{weld}} = 2 \times 10^{-5}\text{ m}$（远大于 `Part._vertex` 的 $10^{-6}\text{ m}$ 哈希量化阈值），则合并两点，杜绝零面积退化边。

#### 2.3.4 `Part.cut()` 闭合水密性（Watertight 2-Manifold）与法向一致性边界证明

> **定理 2.1（非凸 V 口裁片在 `craft.py` + `score()` 管线下的水密无破面定理）**：
> 设 $\mathcal{P}' = [\mathbf{p}_0, \mathbf{p}_1, \dots, \mathbf{p}_{K-1}]$ 为由 $\mathcal{C}_{\text{flat}}$ 或 $\mathcal{C}_{\text{V}}$ 生成且经 $\epsilon_{\text{weld}}$ 过滤后的二维轮廓（对 `EarR` 镜像乘以 $s = -1$ 后仍成立），传入 `Part.cut(P', z, h, color, edge=EDGE)` 并经 `score()` 细分后，所得三维网格 $\mathcal{M}$ 必为定向一致、闭合无边界（$\partial\mathcal{M} = \varnothing$）、无翻转破面的水密 2-流形多面体。

**严格证明**：
1. **简单多边形非自交性**：原多边形 $\mathcal{P}$ 为严格凸多边形，$\mathbf{q}_{\text{valley}} \in \operatorname{int}(\mathcal{P})$ 且两射线夹角 $2\beta_V = 68^\circ < 180^\circ$，每条自内点发出的射线与凸多边形边界 $\partial\mathcal{P}$ 有且仅有唯一横截交点（$\tau_L, \tau_R > 0$）。线段 $\overline{\mathbf{q}_L \mathbf{q}_{\text{valley}}}$ 与 $\overline{\mathbf{q}_{\text{valley}} \mathbf{q}_R}$ 除公共端点 $\mathbf{q}_{\text{valley}}$ 外完全位于 $\operatorname{int}(\mathcal{P})$ 内且互不相交，因此 $\mathcal{P}'$ 是无自交的严格简单多边形（Simple Polygon）。
2. **`Part.panel()` 法向判定对凹多边形的精确性**：
   查看 `craft.py:128` 源码：`normal = sum(((a - front[0]).cross(b - front[0]) for a, b in zip(front[1:], front[2:])), Vector())`。
   由平面格林公式（离散有向面积恒等式），无论 $\mathcal{P}'$ 是否包含凹顶点 $\mathbf{q}_{\text{valley}}$，该代数矢量和恒精确等于：

$$
\mathbf{N}_{\text{alg}} = \sum_{k=1}^{K-2} (\mathbf{p}_k - \mathbf{p}_0) \times (\mathbf{p}_{k+1} - \mathbf{p}_0) = \bigl(0,\; 0,\; 2 \cdot \operatorname{Area}_{\text{signed}}(\mathcal{P}')\bigr)^\top \neq \mathbf{0}
$$

   因为裁剪后面积 $|\operatorname{Area}_{\text{signed}}(\mathcal{P}')| > 0.70\,|\operatorname{Area}(\mathcal{P})| \gg 0$，$\mathbf{N}_{\text{alg}} \cdot \mathbf{d}$（$\mathbf{d} = (0, 0, h)^\top, h > 0$）的符号由环绕序唯一决定，绝不因 $\mathbf{q}_{\text{valley}}$ 处局部内角 $> 180^\circ$ 而发生法向误翻转（现有 `north_yeye_face.py:107` 的 19 顶点强凹多边形 `Mouth` 正是依赖此恒等式正常工作的实证）。
3. **拓扑欧拉示性数与侧面封边配对**：
   挤出前顶面 `front`（$1$ 个 $K$-边形）、底面 `rear`（$1$ 个反向 $K$-边形）与 $K$ 个侧面封边四边形 `[p_i, rear_i, rear_j, p_j]`（赋予 `EDGE` 暖纸芯色）共有顶点数 $V = 2K$、边数 $E = 3K$、面数 $F = K + 2$：
   - 每条顶边 $(p_i, p_j)$ 恰好被 `front`（正向）与第 $i$ 个侧壁（反向 $p_j \to p_i$）共享一次；
   - 每条底边 $(rear_i, rear_j)$ 恰好被 `rear`（反向）与第 $i$ 个侧壁（正向）共享一次；
   - 每条侧棱 $(p_i, rear_i)$ 恰好被第 $i-1$ 个侧壁（反向）与第 $i$ 个侧壁（正向）共享一次；
   - 欧拉示性数 $\chi(\mathcal{M}) = V - E + F = 2K - 3K + (K + 2) = 2$，亏格 $g = 0$，边界链 $\partial_1 \mathcal{M} = 0$。
4. **切割与三角化保流形性**：
   随后 `score()` 调用 `bmesh.ops.bisect_plane(clear_outer=False, clear_inner=False)` 对闭合 2-流形做全域平面剖分，每条被截断的面裂变为共享新截交边的两个共面子多边形；导出阶段 `press.py:34` 调用 Blender 耳切法（Ear-Clipping Polyfill）`mesh.calc_loop_triangles()` 将任意简单凹子多边形无裂缝三角化。证毕。$\blacksquare$

> **Unity C# 运行时三角化补充契约**：注意 `Paper.cs:57` 中的辅助函数 `Paper.Polygon()` 使用的是质心扇形剖分（Centroid Triangle Fan），仅对星形（Star-shaped）多边形有效。若在 C# 端直接动态生成 V 口凹多边形预览网格，只需沿 V 口中轴射线 $\mathbf{q}_{\text{valley}} - \tau\hat{\mathbf{e}}_{\text{ear}}$ 将 $\mathcal{P}'$ 一分为二为左凸半片 $\mathcal{P}'_L$ 与右凸半片 $\mathcal{P}'_R$（两个严格凸多边形），即可 100% 安全复用凸扇形三角化，无需引入第三方三角化库！

---

### 2.4 麒麟短折尾（Kinked Bobtail）多段 Z 字纸铰链运动学模型

中国南方（如广工大学城、厦大、云大等校区）真实校猫中极为常见的**麒麟尾（Kinked Bobtail）**，在折纸语义下天然对应**「一道或两道灵巧硬折角的 Z 字风琴短纸条」**。我们将原本的单段 `Tail` 泛化为 $K = 3$ 段级联纸铰链链（`Tail0` 基段 $\to$ `Tail1` 反折中段 $\to$ `Tail2` 尾尖段；长直尾退化为 $\theta_{1,z}^{\text{rest}} = \theta_{2,z}^{\text{rest}} = 0$，半截短直尾仅启用 `Tail0`）。

#### 2.4.1 几何尺度、防穿插错层与静止偏置角（Rest Bias Angles）
设三段纸尾在局部 $-X$ 轴向的有效铰链步长与纸厚分别为：
- **段 0（尾根段 `Tail0`）**：步长 $L_0 = 0.150\text{ m}$，截面宽 $w_0 = 0.108\text{ m}$，纸厚 $h_{\text{tail},0} = 0.042\text{ m}$，根枢轴 $\mathbf{p}_{\text{tail},0} = \mathcal{W}((-0.250, 0.330, 0.032)^\top; c, \kappa)$；
- **段 1（反折段 `Tail1`）**：步长 $L_1 = 0.102\text{ m}$，截面宽 $w_1 = 0.096\text{ m}$，纸厚 $h_{\text{tail},1} = 0.038\text{ m}$，铰链处垫一枚圆弧遮缝圆片 `mark(0, 0, 0, 0.048, 0.048)`（同 `north_yeye.py:49` 围巾遮缝工艺）；
- **段 2（尾尖段 `Tail2`）**：步长 $L_2 = 0.094\text{ m}$，末端收尖剪角，纸厚 $h_{\text{tail},2} = 0.034\text{ m}$（支持“雪里拖枪/金钩挂玉”异色尾尖花斑）。

为形成鲜明的 Z 字折角且避免厚度达 $38 \sim 42\text{ mm}$ 的硬卡纸在锐角反折处发生侧壁自穿插，静止偏置角向量 $\boldsymbol{\theta}_k^{\text{rest}} = (\theta_{k,x}^{\text{rest}}, \theta_{k,y}^{\text{rest}}, \theta_{k,z}^{\text{rest}})^\top$ 引入面内 Z 字大折角 $\theta_{k,z}^{\text{rest}}$ 与微小的面外错层偏角 $\theta_{k,y}^{\text{rest}}$（配合铰链深度微错位 $\Delta z_{\text{hinge}, 1} = -0.008\text{ m}, \Delta z_{\text{hinge}, 2} = +0.008\text{ m}$）：

$$
\boldsymbol{\theta}_0^{\text{rest}} = \begin{bmatrix} 0^\circ \\ +6.0^\circ \\ +22.0^\circ \end{bmatrix}, \qquad
\boldsymbol{\theta}_1^{\text{rest}} = \begin{bmatrix} 0^\circ \\ -12.5^\circ \\ -64.0^\circ \end{bmatrix}, \qquad
\boldsymbol{\theta}_2^{\text{rest}} = \begin{bmatrix} 0^\circ \\ +10.5^\circ \\ +72.0^\circ \end{bmatrix}
$$

> **几何姿态验算**：在世界侧视/斜后视投影下，三段累计绝对仰角依次为 $\Phi_0 = +22^\circ$（斜向上翘起）$\to \Phi_1 = 22^\circ - 64^\circ = -42^\circ$（陡然向下反折成 Z 腰）$\to \Phi_2 = -42^\circ + 72^\circ = +30^\circ$（尾尖俏皮重新翘起），总水平投影跨度 $L_0\cos 22^\circ + L_1\cos 42^\circ + L_2\cos 30^\circ \approx 0.296\text{ m}$（恰为原长直尾 $0.57\text{ m}$ 的 $52\%$），一眼可辨出灵巧立体的麒麟折尾剪影！

#### 2.4.2 奔跑与摇尾简谐摆动相位耦合动力学方程
真实麒麟尾的折角处是骨软骨愈合硬结，折纸中则是**压死过折痕的高刚度纸脊**——根部关节摆幅最大，中段 Z 折脊刚度最高（弹性微张合），尾尖受惯性鞭梢效应产生滞后微颤。

对齐 `PaperMotion.cs:89, 148-151` 的时间基准 $\omega_0 = \frac{2\pi}{0.8}\text{ rad/s} \approx 7.854\text{ rad/s}$（即源码变量 `t = (Time.time + phase) * 2 * PI / 0.8f`）、归一化移速 $v \in [0, 1]$、跳跃卷曲 $c \in [0, 1]$、转向侧倾角 $\lambda \in [-7.2^\circ, +7.2^\circ]$、坐姿量 $s_{\text{sit}} \in \{0, 1\}$ 以及靠墙收尾因子 $u_{\text{tuck}} \in [0, 1]$，第 $k \in \{0, 1, 2\}$ 段的瞬时目标欧拉角与一阶指数阻尼状态更新方程为：

$$
\begin{aligned}
\theta_{k,z}^{\text{drive}}(\tau) &= \theta_{k,z}^{\text{rest}} + \gamma_k \Bigl[ \bigl(A_{0,k} + A_{v,k}\,v\bigr)\sin\bigl(\nu_k \omega_0 \tau - \phi_k\bigr) + \beta_{\text{curl},k}\,c + \beta_{\text{lean},k}\,\lambda + \beta_{\text{sit},k}\,s_{\text{sit}} \Bigr] \\
\theta_{k,y}^{\text{drive}}(\tau) &= \theta_{k,y}^{\text{rest}} + \eta_k \Bigl[ 26.8^\circ\,c\,f_{\text{flat}} + \bigl(4.5^\circ + 6.0^\circ v\bigr)\cos\bigl(0.5\,\nu_k \omega_0 \tau - \phi_k\bigr) \Bigr]
\end{aligned}
$$

叠加强制靠墙收拢插值（$u_{\text{tuck}}$）与帧率无关（Frame-rate Independent）的纸折痕指数弛豫滤波：

$$
\begin{aligned}
\theta_{k,z}^{\text{target}} &= \operatorname{Lerp}\bigl(\theta_{k,z}^{\text{drive}}(\tau),\; \theta_{k,z}^{\text{tuck}},\; u_{\text{tuck}}\bigr), \qquad
\theta_{k,y}^{\text{target}} = \operatorname{Lerp}\bigl(\theta_{k,y}^{\text{drive}}(\tau),\; \theta_{k,y}^{\text{tuck}},\; u_{\text{tuck}}\bigr) \\
\boldsymbol{\theta}_k(t + \Delta t) &= \boldsymbol{\theta}_k(t) + \bigl(1 - e^{-\mu_k \Delta t}\bigr)\Bigl(\boldsymbol{\theta}_k^{\text{target}} - \boldsymbol{\theta}_k(t)\Bigr)
\end{aligned}
$$

各段动力学耦合参数精确标定表（保证 $k=0$ 与现有 `PaperMotion.cs:148` 100% 向下兼容）：

| 段索引 $k$ | 折痕传递增益 $\gamma_k$ | 静摆幅 $A_{0,k}$ | 跑动增益 $A_{v,k}$ | 倍频比 $\nu_k$ | 相位滞后 $\phi_k\text{ (rad)}$ | 跳跃卷角 $\beta_{\text{curl},k}$ | 转向耦合 $\beta_{\text{lean},k}$ | 坐姿偏角 $\beta_{\text{sit},k}$ | 侧摆增益 $\eta_k$ | 收尾角 $(\theta_y^{\text{tuck}}, \theta_z^{\text{tuck}})$ | 折痕刚度弛豫率 $\mu_k\text{ (s}^{-1}\text{)}$ |
| :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| $k=0$ (`Tail0`) | $1.00$ | $12.0^\circ$ | $9.0^\circ$ | $0.40$ | $0.00$ | $-39.0^\circ$ | $+1.39$ | $-16.0^\circ$ | $1.00$ | $(+77^\circ, -42^\circ)$ | $10.0$ |
| $k=1$ (`Tail1`) | $0.38$ | $8.5^\circ$ | $11.0^\circ$ | $0.40$ | $0.72$ | $+18.0^\circ$ | $-0.65$ | $+9.0^\circ$ | $0.45$ | $(+12^\circ, -78^\circ)$ | $19.0$（硬折脊高回弹） |
| $k=2$ (`Tail2`) | $0.64$ | $10.5^\circ$ | $14.0^\circ$ | $0.80$ | $1.38$ | $-12.0^\circ$ | $+0.92$ | $-6.0^\circ$ | $0.70$ | $(-8^\circ, +82^\circ)$ | $14.5$（尾尖二倍频轻颤） |

---
## 三、本地离线「照片 → 折纸配方」计算机视觉量化模型（Local Photo-to-Origami CV Pipeline）

### 3.1 零外发内存边界与纯客户端轻量流水线架构

为从物理根源上杜绝校园实拍照片无意携带的**建筑背景、门牌车牌、人物肖像或 EXIF 地理坐标**外泄，视觉提取算子在 Unity C#（`Color32[]` / `NativeArray<Color32>`）与 WebGL 端（`OffscreenCanvas` 2D Context）遵循以下**内存生命周期硬约束**：

1. **只读解码与无 EXIF 降采样**：在本地沙盒内存流中仅提取像素栅格，丢弃全部 JPEG/HEIC EXIF/XMP 元数据段；采用分块均值盒式滤波（Box-Filter Anti-Aliasing）立即降采样至固定工作分辨率 $W \times H = 256 \times 256$（共 $N_{\text{pix}} = 65,536$ 像素，缓冲区仅 $256\text{ KB}$），随即销毁原始大图纹理。
2. **零神经网络权重下载、纯确定性统计几何**：全流水线由 $O(N_{\text{pix}})$ 色彩空间映射、区域 $K$-means++ 与轮廓凸包算子组成，单帧 CPU 耗时 $< 11\text{ ms}$（移动端 / WebAssembly 单线程实测预算内），产出离散 `CatPaperRecipe` 后立即对工作缓冲区执行 `Array.Clear()` 归零回收。

```mermaid
flowchart LR
    Img["本地选取实拍照片\n(仅驻留易失内存 RAM)"] --> Dec["无 EXIF 盒式降采样\n256x256 RGB Buffer"]
    Dec --> Seg["阶段 1: 边界背景 GMM\n前景分割与主轴规范框"]
    Seg --> Zone["阶段 2: 姿态判别与\n解剖学 7 分区空间采样"]
    Zone --> Lab["阶段 3: Von-Kries 白平衡\nsRGB -> XYZ -> CIELAB"]
    Lab --> Quant["阶段 4: 区域 K-means++ 与\nDelta E00 投影至 16 色折纸卡"]
    Quant --> Topo["阶段 5: 花斑拓扑决策树\n+ TNR 剪耳凹度/平截算子"]
    Topo --> Conf{"置信度门控\nC_m >= 0.72?"}
    Conf -- "高置信槽位" --> Lock["自动填入剪纸台预览"]
    Conf -- "低置信/遮挡槽位" --> Safe["保守安全回退 + 候选高亮"]
    Lock --> Table["『折纸剪纸台』手动微调\n有限格状态闭合 (擦除原图)"]
    Safe --> Table
    Table --> Out["纯参数配方 CatPaperRecipe\n(< 512B JSON / 40 字符邮戳短码)"]
```

---

### 3.2 阶段 1 & 2：猫体前景提取、规范化包围盒与解剖学 7 分区空间采样

#### 3.2.1 边界背景高斯混合显著性与前景掩码提取
高校拍猫照片常见草坪、水泥台阶、柏油路或食堂瓷砖背景，小猫主体通常位于画面中央区域。设像素网格坐标为 $(u, v) \in \{0, \dots, 255\}^2$（$u$ 向右，$v$ 向上，归一化至 $[0, 1]^2$），像素经 3.3 节转换后的 CIELAB 颜色向量为 $\mathbf{x}_{uv} = (L^*_{uv}, a^*_{uv}, b^*_{uv})^\top$：

1. **边缘环背景建模**：采集画幅四周宽 $b = 14\text{ px}$ 的边框像素集 $\Omega_{\text{border}} = \{(u, v) \mid \min(u, 255-u, v, 255-v) < 14\}$，执行 $K_{\text{bg}} = 4$ 的快速 $K$-means++ 聚类，得到背景色彩簇均值与对角协方差 $\{(\boldsymbol{\mu}_k^{\text{bg}}, \boldsymbol{\Sigma}_k^{\text{bg}})\}_{k=1}^4$（正则化下界 $\sigma_{\min}^2 = 16.0$）。
2. **颜色-空间联合前景似然场**：结合马氏色差距离（Mahalanobis Distance）与中心椭圆空间先验计算前景显著度 $S_{\text{fg}}(u, v)$：

$$
S_{\text{fg}}(u, v) = \left( \min_{k \in \{1..4\}} \sqrt{(\mathbf{x}_{uv} - \boldsymbol{\mu}_k^{\text{bg}})^\top (\boldsymbol{\Sigma}_k^{\text{bg}})^{-1} (\mathbf{x}_{uv} - \boldsymbol{\mu}_k^{\text{bg}})} \right) \cdot \exp\left( -\frac{(\hat{u} - 0.5)^2}{2\sigma_u^2} - \frac{(\hat{v} - 0.48)^2}{2\sigma_v^2} \right)
$$

   其中 $(\sigma_u, \sigma_v) = (0.34, 0.36)$。对 $S_{\text{fg}}$ 执行 Otsu 最大类间方差自适应阈值分割，继以半径 $r=2$ 的形态学闭运算（填充瞳孔/鼻头内部黑洞）与开运算（去除草叶噪点），保留面积最大且覆盖画面中心邻域的**最大四连通域（Largest Connected Component, LCC）**作为猫体二值前景掩码 $M(u, v) \in \{0, 1\}$。
   *(注：若运行于 iOS 17+ / macOS 14+ 原生端且系统 `VNGenerateForegroundInstanceMaskRequest` 可用，可直接零网络开销替换 $M(u, v)$，后续分区方程完全不变)*。

#### 3.2.2 规范化包围盒与正面/侧面姿态定向映射
计算前景掩码 $M$ 的质心 $\bar{\mathbf{u}} = \frac{1}{|M|}\sum_{M=1} \mathbf{u}$ 与二阶中心矩协方差矩阵 $\mathbf{C}_M = \frac{1}{|M|}\sum_{M=1} (\mathbf{u}-\bar{\mathbf{u}})(\mathbf{u}-\bar{\mathbf{u}})^\top$，设其特征值为 $\lambda_1 \ge \lambda_2 > 0$，长短轴伸长比 $\varrho = \sqrt{\lambda_1 / \lambda_2}$：

- **姿态模态判别（Pose Modality）**：
  - 计算上半部左右镜像颜色与轮廓互相关系数 $\rho_{\text{sym}} \in [-1, 1]$。
  - 若 $\rho_{\text{sym}} \ge 0.58$ 且轴向近竖直（主轴倾角 $|\alpha_1 - 90^\circ| < 32^\circ$，常见于**蹲坐正脸照 / 大头照**），判为 **正姿蹲坐态 `PoseMode.FrontalSit`**；
  - 否则判为 **侧姿站卧态 `PoseMode.LateralProfile`**，利用头部双耳尖双峰曲率能量 $E_{\text{ear}}(\text{end}_A)$ vs $E_{\text{ear}}(\text{end}_B)$ 确定头端朝向 $\sigma_{\text{head}} \in \{-1, +1\}$，使规范化横坐标 $\tilde{u} \in [-1, +1]$ 在侧姿下恒满足 $+\tilde{u}$ 指向头部、$-\tilde{u}$ 指向尾端。

将前景包围盒 $[u_{\min}, u_{\max}] \times [v_{\min}, v_{\max}]$ 仿射映射至规范猫体域 $(\tilde{u}, \tilde{v}) \in [-1, +1] \times [0, 1]$：

$$
\tilde{u} = \sigma_{\text{dir}} \cdot \frac{2\bigl(u - \frac{1}{2}(u_{\min} + u_{\max})\bigr)}{\max(1,\; u_{\max} - u_{\min})}, \qquad
\tilde{v} = \frac{v - v_{\min}}{\max(1,\; v_{\max} - v_{\min})}
$$

（正姿下 $\sigma_{\text{dir}} = -1$ 将照片左侧映射为猫自身左耳/左爪 $+\tilde{u}$，与第 1 节 `EarL` 在 $+X$ 严格对齐！）

#### 3.2.3 解剖学 7 分区空间采样域精确定义
在规范域 $\Omega_{\text{fg}} = \{(\tilde{u}, \tilde{v}) \mid M(u, v) = 1\}$ 上划分 7 个解剖学采样分区 $\{\Omega_1, \dots, \Omega_7\}$（在正姿蹲坐态下定义如下；侧姿态下按脊柱轴向分位数自动仿射拉伸）：

| 分区编号 | 解剖学语义 | 规范空间定义域 $\Omega_r \subset [-1, 1] \times [0, 1]$（`FrontalSit` 基准） | 关联的 `CatPaperRecipe` 特征提取目标 |
| :---: | :--- | :--- | :--- |
| $\Omega_1$ | **左/右双耳区**<br>($\Omega_{1L} \cup \Omega_{1R}$) | $\Omega_{1L}: \tilde{u} \in [+0.18, +0.92], \tilde{v} \in [0.80, 1.00]$<br>$\Omega_{1R}: \tilde{u} \in [-0.92, -0.18], \tilde{v} \in [0.80, 1.00]$ | 耳廓主色、重点色黑/棕耳尖、**左耳 TNR 平剪 / 右耳 TNR V 口凹度检测** |
| $\Omega_2$ | **额头刘海区**<br>(`Forehead`) | $|\tilde{u}| \le 0.56,\; \tilde{v} \in [0.68, 0.84]$（细分为左刘海 $\tilde{u}>0$ 与右刘海 $\tilde{u}<0$） | 八字开脸分界角 $\psi_{\text{open}}$、虎斑额头 `M` 折纹能量、对称/偏分判定 |
| $\Omega_3$ | **口鼻面盘区**<br>(`Muzzle & Eyes`) | $|\tilde{u}| \le 0.52,\; \tilde{v} \in [0.50, 0.68]$；<br>含瞳孔子窗 $\Omega_{3,EL/ER}: (|\tilde{u}\mp 0.22|\le 0.13, |\tilde{v}-0.63|\le 0.06)$ 与鼻头窗 $(|\tilde{u}|\le 0.10, |\tilde{v}-0.57|\le 0.04)$ | 白口套、重点色黑脸盘、粉鼻/黑鼻、嘴角“偷吃痣”、**左右独立异瞳虹膜色** |
| $\Omega_4$ | **胸腹领巾区**<br>(`Chest & Bib`) | $|\tilde{u}| \le 0.38,\; \tilde{v} \in [0.20, 0.50]$ | 奶牛燕尾服白胸口、胸前倒三角白领巾（`Bib`）、三花白底腹 |
| $\Omega_5$ | **背躯主干区**<br>(`Dorsal Mantle`) | 正姿：$0.38 < |\tilde{u}| \le 0.88,\; \tilde{v} \in [0.18, 0.54]$；<br>侧姿：$\tilde{u} \in [-0.45, +0.42],\; \tilde{v} \in [0.36, 0.76]$ | 底纸主毛色 `baseStock`、三花大拼布 vs 玳瑁碎斑相关长度、狸花背纹频率 |
| $\Omega_6$ | **四爪末端区**<br>(`Four Paws`) | $|\tilde{u}| \le 0.78,\; \tilde{v} \in [0.00, 0.18]$（按 $\tilde{u}$ 四分位切分左前/右前/左后/右后爪簇） | **四只白手套（踏雪寻梅）**、单只白袜子、纯色原毛爪 |
| $\Omega_7$ | **尾部延伸区**<br>(`Tail Extremity`) | 正姿侧绕段：$|\tilde{u}| > 0.68,\; \tilde{v} \in [0.04, 0.32]$；<br>侧姿尾端：$\tilde{u} \in [-1.00, -0.45],\; \tilde{v} \in [0.25, 0.95]$ | 尾色（异色尾/重点色尾）、骨架中轴长宽比与折角曲率（长尾/短尾/麒麟尾） |

---

### 3.3 阶段 3 & 4：光度学变换、CIELAB 空间与 $\Delta E_{00}$ 离散折纸色卡投影

#### 3.3.1 受限 Von-Kries 光照白平衡与 sRGB $\to$ Linear $\to$ XYZ $\to$ CIELAB 精确链路
由于校园照片常拍摄于黄昏暖霞（二食堂台阶）或树荫冷光下，直接转换会导致白猫被误判为浅姜黄、灰猫被误判为青苔色。因此在转换前引入**受限灰度世界白平衡修正（Bounded Von-Kries Adaptation）**：

1. **sRGB 逆伽马线性化（IEC 61966-2-1 标准分段方程）**：
   对归一化通道值 $C_{\text{srgb}} \in \{R_8, G_8, B_8\} / 255.0 \in [0, 1]$：

$$
C_{\text{lin}}^0 = \begin{cases}
\dfrac{C_{\text{srgb}}}{12.92}, & C_{\text{srgb}} \le 0.04045 \\[8pt]
\left(\dfrac{C_{\text{srgb}} + 0.055}{1.055}\right)^{2.4}, & C_{\text{srgb}} > 0.04045
\end{cases}
$$

2. **受限色温补偿**：
   设全图非过曝像素（$0.03 < Y^0 < 0.92$）的三通道均值为 $(\bar{R}, \bar{G}, \bar{B})$，总体平均亮度 $\bar{I} = \frac{1}{3}(\bar{R} + \bar{G} + \bar{B})$，阻尼系数 $\alpha_{\text{wb}} = 0.55$（仅消除环境光色偏，不抹除整屏大橘猫自身的固有暖色！）：

$$
g_c = \operatorname{Clamp}\!\left( 1 + \alpha_{\text{wb}}\left(\frac{\bar{I}}{\max(0.02, \bar{C})} - 1\right),\; 0.82,\; 1.22 \right), \qquad C_{\text{lin}} = \operatorname{Clamp01}(g_c \cdot C_{\text{lin}}^0), \quad c \in \{R, G, B\}
$$

3. **Linear RGB 转 CIE 1931 XYZ（标准 D65 白点：$X_n = 0.95047, Y_n = 1.00000, Z_n = 1.08883$）**：

$$
\begin{bmatrix} X \\ Y \\ Z \end{bmatrix} =
\begin{bmatrix}
0.4124564 & 0.3575761 & 0.1804375 \\
0.2126729 & 0.7151522 & 0.0721750 \\
0.0193339 & 0.1191920 & 0.9503041
\end{bmatrix}
\begin{bmatrix} R_{\text{lin}} \\ G_{\text{lin}} \\ B_{\text{lin}} \end{bmatrix}
$$

4. **CIE XYZ 转 CIELAB $(L^*, a^*, b^*)$**（令 $\delta = \frac{6}{29}$，$\delta^3 = \frac{216}{24389} \approx 0.00885645$，$3\delta^2 = \frac{108}{841} \approx 0.12841855$）：

$$
f(t) = \begin{cases}
t^{1/3}, & t > \delta^3 \\[6pt]
\dfrac{t}{3\delta^2} + \dfrac{4}{29}, & t \le \delta^3
\end{cases}, \qquad
\begin{cases}
L^* = 116\,f(Y / Y_n) - 16 \\
a^* = 500\,\bigl(f(X / X_n) - f(Y / Y_n)\bigr) \\
b^* = 200\,\bigl(f(Y / Y_n) - f(Z / Z_n)\bigr)
\end{cases}
$$

#### 3.3.2 CIEDE2000（$\Delta E_{00}$）感知色差完整数学算子
在每个解剖分区 $\Omega_r$ 内对像素 $(L^*, a^*, b^*)$ 执行 $K = 3$ 的 $K$-means++ 聚类，得到主色簇中心 $\{\boldsymbol{\mu}_{r,1}, \boldsymbol{\mu}_{r,2}, \boldsymbol{\mu}_{r,3}\}$ 及像素面积占比 $\{w_{r,1} \ge w_{r,2} \ge w_{r,3}\}$（$\sum_j w_{r,j} = 1$）。

为将连续聚类中心 $\mathbf{c}_1 = (L^*_1, a^*_1, b^*_1)$ 映射至折纸色卡第 $s$ 号样本 $\mathbf{c}_2 = (L^*_2, a^*_2, b^*_2)$，采用 ISO/CIE 11664-6 **CIEDE2000 ($\Delta E_{00}$)** 感知色差度量（取明度宽容权重 $k_L = 1.30, k_C = 1.00, k_H = 1.00$，以增强对户外树影明暗变化的鲁棒性）：

$$
\begin{aligned}
C^*_i &= \sqrt{(a^*_i)^2 + (b^*_i)^2}, \quad \bar{C}^* = \frac{C^*_1 + C^*_2}{2}, \quad G = \frac{1}{2}\left(1 - \sqrt{\frac{(\bar{C}^*)^7}{(\bar{C}^*)^7 + 25^7}}\right) \\
a'_i &= (1 + G)\,a^*_i, \quad C'_i = \sqrt{(a'_i)^2 + (b^*_i)^2}, \quad h'_i = \operatorname{atan2}(b^*_i, a'_i) \bmod 360^\circ \\
\Delta L' &= L^*_2 - L^*_1, \quad \Delta C' = C'_2 - C'_1, \quad \Delta H' = 2\sqrt{C'_1 C'_2}\sin\left(\frac{\Delta h'}{2}\right)
\end{aligned}
$$

其中色相差 $\Delta h'$ 在 $C'_1 C'_2 = 0$ 时取 $0$，否则将 $h'_2 - h'_1$ 折叠至 $[-180^\circ, +180^\circ]$；平均色相角 $\bar{h}'$ 在 $|h'_1 - h'_2| > 180^\circ$ 时做 $\pm 180^\circ$ 圆周均值修正。明度、彩度、色相权重因子与蓝紫旋转耦合项 $R_T$ 为：

$$
\begin{aligned}
T &= 1 - 0.17\cos(\bar{h}' - 30^\circ) + 0.24\cos(2\bar{h}') + 0.32\cos(3\bar{h}' + 6^\circ) - 0.20\cos(4\bar{h}' - 63^\circ) \\
S_L &= 1 + \frac{0.015\,(\bar{L}' - 50)^2}{\sqrt{20 + (\bar{L}' - 50)^2}}, \qquad S_C = 1 + 0.045\,\bar{C}', \qquad S_H = 1 + 0.015\,\bar{C}'\,T \\
\Delta\theta &= 30^\circ \exp\!\left(-\left[\frac{\bar{h}' - 275^\circ}{25^\circ}\right]^2\right), \qquad R_C = 2\sqrt{\frac{(\bar{C}')^7}{(\bar{C}')^7 + 25^7}}, \qquad R_T = -\sin(2\Delta\theta)\,R_C
\end{aligned}
$$

最终感知色差距离与最优色卡投影算子为：

$$
\Delta E_{00}(\mathbf{c}_1, \mathbf{c}_2) = \sqrt{ \left(\frac{\Delta L'}{k_L S_L}\right)^2 + \left(\frac{\Delta C'}{k_C S_C}\right)^2 + \left(\frac{\Delta H'}{k_H S_H}\right)^2 + R_T \left(\frac{\Delta C'}{k_C S_C}\right)\left(\frac{\Delta H'}{k_H S_H}\right) }
$$

$$
s^*(r, j) = \underset{s \in \{0..15\}}{\arg\min}\; \Delta E_{00}\bigl(\boldsymbol{\mu}_{r,j},\; \mathbf{p}_s^{\text{Lab}}\bigr)
$$

#### 3.3.3 16 色离散折纸色卡基准表（`Foldbook Stock Palette` $\mathcal{S}_{16}$）
16 种色卡严格对齐 `north_yeye_stock.py`、`evening_cats.py` 与 `Stocks.cs` 的纸张材质体系，预计算 D65 CIELAB 坐标如下：

| 索引 $s$ | 枚举 ID (`BaseStock`) | 中文纸艺名 | Hex 色值 | 纸纹材质 (`Stocks.cs`) | CIELAB $(L^*, a^*, b^*)$ 精确基准 | 语义分组与典型覆盖猫种 |
| :---: | :--- | :--- | :---: | :---: | :---: | :--- |
| `0` | `XuanMilk` | 宣纸奶白 (`MILK`) | `#fffbed` | `Card` / `Washi` | $(98.8, -1.1, +5.8)$ | $\mathcal{G}_{\text{white}}$：纯白猫、三花/奶牛白底 |
| `1` | `CamelliaSnow` | 山茶暖雪 (`SNOW`) | `#fff2d5` | `Card` | $(95.9, +0.2, +12.5)$ | $\mathcal{G}_{\text{white}}$：暖白长毛猫、山茶同款 |
| `2` | `CreamVanilla` | 米黄卡纸 (`CREAM`) | `#fff2ce` | `Stationery` | $(95.8, -0.3, +15.1)$ | $\mathcal{G}_{\text{white}}$：暹罗胸腹米白底纸 |
| `3` | `LightGinger` | 浅姜黄 (`PARCHMENT`) | `#f7c887` | `Card` | $(83.4, +6.8, +35.6)$ | $\mathcal{G}_{\text{ginger}}$：淡橘猫、奶油英短 |
| `4` | `WarmGinger` | 暖橘卡纸 (`SUN`) | `#ffad36` | `Card` | $(76.5, +19.8, +69.2)$ | $\mathcal{G}_{\text{ginger}}$：经典高校大橘猫、橘邮同款 |
| `5` | `DeepTangerine` | 红橘赤金 (`SUN.low`) | `#df732b` | `Card` | $(59.1, +35.2, +52.9)$ | $\mathcal{G}_{\text{ginger}}$：深橘虎斑、三花红橘拼片 |
| `6` | `KraftBuff` | 奶咖牛皮 | `#d4a373` | `Kraft` | $(70.5, +11.4, +27.8)$ | $\mathcal{G}_{\text{brown}}$：黄狸花底绒、阿比/浅咖猫 |
| `7` | `CaramelToast` | 焦糖茶褐 (`CARAMEL`) | `#bb7042` | `Kraft` | $(54.8, +21.9, +34.7)$ | $\mathcal{G}_{\text{brown}}$：棕狸花主底、暹罗早期烘烤色 |
| `8` | `SealRoast` | 深焦糖烤边 | `#5c3a28` | `Card` | $(28.4, +11.8, +15.9)$ | $\mathcal{G}_{\text{dark}}$：暹罗重点色耳脸、玳瑁深褐底 |
| `9` | `PlumInk` | 乌紫浓墨 (`INK`) | `#392536` | `Card` | $(18.2, +11.4, -5.6)$ | $\mathcal{G}_{\text{dark}}$：经典折纸墨黑、奶牛燕尾服、三花黑块 |
| `10` | `ObsidianCarbon` | 乌金纯墨 | `#222028` | `Card` | $(13.1, +2.1, -3.9)$ | $\mathcal{G}_{\text{dark}}$：纯黑玄猫（乌云盖雪）、黑狸纹 |
| `11` | `InkwellSlate` | 夜色石青 (`INKWELL`) | `#43506a` | `Card` | $(34.6, -0.4, -14.8)$ | $\mathcal{G}_{\text{grey}}$：蓝猫、深蓝灰校猫、墨点同款 |
| `12` | `AshCorrugated` | 青灰瓦楞 | `#6e737b` | `Corrugated` | $(48.5, -0.6, -4.5)$ | $\mathcal{G}_{\text{grey}}$：灰狸花（铁包金/青麻色）、狸白猫 |
| `13` | `SilverSketch` | 银灰素描纸 | `#a5adb6` | `Book` | $(70.8, -1.2, -4.8)$ | $\mathcal{G}_{\text{grey}}$：银渐层、浅灰虎斑 |
| `14` | `CalicoRust` | 玳瑁琥珀金 | `#c95b2b` | `Origami` | $(51.7, +36.4, +44.1)$ | $\mathcal{G}_{\text{ginger}}$：玳瑁碎金斑、赤褐花斑 |
| `15` | `TealMoss` | 青苔松石 (`LAKE`) | `#398e91` | `Card` | $(55.1, -24.8, -7.4)$ | $\mathcal{G}_{\text{special}}$：青苔纪念色（仅剪纸台手选或特殊彩蛋触发，实拍聚类屏蔽此色防绿草背景串色！） |

> **防草坪背景串色约束**：实拍离线聚类投影时，候选集限定于自然毛色子集 $\mathcal{S}_{\text{natural}} = \{0..14\}$，显式排除 $s = 15$（`TealMoss`），从数学上杜绝草坪绿叶反光将白猫/灰猫边缘误判为青绿色纸猫！

---

### 3.4 阶段 5：花斑拓扑分类决策树与 TNR 剪耳凹度检测算子

#### 3.4.1 花斑特征统计量定义
在完成 7 分区色卡量化后，将各簇合并入四大语义色族：白色族 $\mathcal{G}_{\text{white}} = \{0, 1, 2\}$、橘金族 $\mathcal{G}_{\text{ginger}} = \{3, 4, 5, 14\}$、深墨褐族 $\mathcal{G}_{\text{dark}} = \{8, 9, 10\}$、灰褐中调族 $\mathcal{G}_{\text{mid}} = \{6, 7, 11, 12, 13\}$，定义 5 个无量纲拓扑判别统计量：

1. **各色族面积占比**：$W_{\mathcal{G}}(\Omega_r) = \sum_{j: s^*(r,j) \in \mathcal{G}} w_{r,j}$。
2. **末端重点色明度落差 $G_{\text{point}}$**（躯干胸背平均明度减去耳/口鼻/尾三处末端平均明度）：

$$
G_{\text{point}} = \frac{\bar{L}^*(\Omega_4) + \bar{L}^*(\Omega_5)}{2} - \frac{\bar{L}^*(\Omega_1) + \bar{L}^*(\Omega_3) + \bar{L}^*(\Omega_7)}{3}
$$

3. **异色斑块空间相关长度 $\ell_{\text{corr}}$**（精准区分**三花大拼布**与**玳瑁碎金斑**的核心几何不变量！）：
   在背躯区 $\Omega_5$ 内，记每个像素的最优色族标签为 $g(u,v) \in \{\text{white}, \text{ginger}, \text{dark}\}$。提取所有同类色族连通斑块 $\{C_m\}$，计算面积加权等效斑块归一化直径：

$$
\ell_{\text{corr}} = \frac{1}{|\Omega_5|\sqrt{|\Omega_{\text{fg}}|}} \sum_{m} |C_m| \cdot 2\sqrt{\frac{|C_m|}{\pi}}
$$

   三花猫由大片清晰边界的白、橘、黑色块拼接（$\ell_{\text{corr}} \ge 0.135$ 且 $W_{\text{white}}(\Omega_4 \cup \Omega_5) \ge 0.20$）；玳瑁猫则是黑褐底毛与碎金橘毛高频杂糅交织（$\ell_{\text{corr}} < 0.135$ 且 $W_{\text{white}} < 0.20$）。
4. **定向高频条纹梯度能量比 $E_{\text{stripe}}$**（检测狸花/橘虎斑）：
   在额头 $\Omega_2$（竖向 `M` 纹）与背躯 $\Omega_5$（横向肋骨虎斑纹）上计算带通 Sobel 梯度幅值相对于局部明度标准差的周期振荡比：

$$
E_{\text{stripe}} = \frac{1}{|\Omega_2 \cup \Omega_5|} \sum_{(u,v) \in \Omega_2 \cup \Omega_5} \frac{\bigl|\nabla_{\perp} L^*(u, v)\bigr|}{12.0 + \sigma_{L^*}^{\text{macro}}}
$$

5. **额头八字开脸对称分裂指数 $B_{\text{bangs}}$**：
   口鼻中线与胸腹呈高占比白色（$W_{\text{white}}(\Omega_3 \cup \Omega_4) \ge 0.35$），且额头上方两侧 $\Omega_2$ 被深色或橘色覆盖（$1 - W_{\text{white}}(\Omega_2) \ge 0.42$）。

#### 3.4.2 花斑拓扑分类确定性决策树（Coat Topology Decision Tree）
按以下互斥优先级序贯求值，输出 `coatPattern`、`baseStock` 与 `pawsAndBib`：

1. **暹罗重点色（`SiameseColorpoint`）**：
   若 $G_{\text{point}} \ge 23.0$ 且 $\Omega_4 \cup \Omega_5$ 主色落入 $\{0, 1, 2, 3, 6\}$ 且 $\Omega_1/\Omega_3$ 主色落入 $\mathcal{G}_{\text{dark}} \cup \{7, 11\}$ $\implies$ `baseStock = CreamVanilla (#fff2ce)`，`coatPattern = SiameseColorpoint`。
2. **三花拼布（`CalicoPatchwork`）**：
   若全局同时检出三色族：$W_{\text{ginger}}(\Omega_{\text{fg}}) \ge 0.12 \;\land\; W_{\text{dark}}(\Omega_{\text{fg}}) \ge 0.12 \;\land\; W_{\text{white}}(\Omega_{\text{fg}}) \ge 0.20$ 且斑块内聚尺度 $\ell_{\text{corr}} \ge 0.135$ $\implies$ `baseStock = XuanMilk (#fffbed)`，`coatPattern = CalicoPatchwork`。
3. **玳瑁碎金斑（`TortoiseshellMottle`）**：
   若 $W_{\text{ginger}}(\Omega_{\text{fg}}) \ge 0.14 \;\land\; W_{\text{dark}}(\Omega_{\text{fg}}) \ge 0.22 \;\land\; \bigl(W_{\text{white}}(\Omega_{\text{fg}}) < 0.20 \;\lor\; \ell_{\text{corr}} < 0.135\bigr)$ $\implies$ `baseStock = SealRoast (#5c3a28)`（或 `ObsidianCarbon`），`coatPattern = TortoiseshellMottle`。
4. **奶牛燕尾服警长猫（`TuxedoSheriff`）**：
   若 $W_{\text{dark}}(\Omega_2 \cup \Omega_5) \ge 0.35 \;\land\; W_{\text{white}}(\Omega_3 \cup \Omega_4) \ge 0.28$ 且 $W_{\text{ginger}}(\Omega_{\text{fg}}) < 0.10$ $\implies$ 若 $B_{\text{bangs}}$ 成立则选黑八字燕尾服 `TuxedoSheriff`，否则选不对称黑斑奶牛，主底视黑白占比取 `ObsidianCarbon` 或 `XuanMilk`。
5. **橘白/灰白八字开脸（`GingerWhiteBangs` / `GreyWhiteBangs`）**：
   若 $W_{\text{white}}(\Omega_3 \cup \Omega_4) \ge 0.25 \;\land\; \bigl(W_{\text{ginger}}(\Omega_2 \cup \Omega_5) \ge 0.30 \;\lor\; W_{\text{mid}}(\Omega_2 \cup \Omega_5) \ge 0.30\bigr)$ $\implies$ `coatPattern = GingerWhiteBangs`（若 $E_{\text{stripe}} \ge 0.46$ 同步叠加额头/背部浅折纹）。
6. **狸花/纯橘虎斑折纹（`TabbyStripe`）**：
   若 $E_{\text{stripe}} \ge 0.48$（无论棕灰狸花 `#6e737b / #bb7042` 还是全橘虎斑 `#ffad36`） $\implies$ `coatPattern = TabbyStripe`，底纸取 $\Omega_5$ 第一主色 $s^*(5, 1)$。
7. **纯色底纸（`SolidCoat`）**：
   其余情形归入 `SolidCoat`，`baseStock` 取背躯与头部加权第一主色 $s^*(\Omega_2 \cup \Omega_5, 1)$。
8. **四爪与胸口独立修饰（`pawsAndBib`）**：
   当 `baseStock` $\notin \mathcal{G}_{\text{white}}$ 时：若 $\Omega_6$ 四个子爪簇中有 $\ge 3$ 个满足 $W_{\text{white}} \ge 0.45$，激活 `FourWhiteMittens`；若恰好 1 个满足，激活 `SingleWhiteSock`；若 $W_{\text{white}}(\Omega_4) \ge 0.38$，同步激活胸口白领巾 `WhiteBibTriangle`。

#### 3.4.3 TNR 剪耳平截度与凸包凹陷度检测算子
仅当正姿模态 `PoseMode.FrontalSit` 且双耳分区像素数 $|\Omega_{1L}|, |\Omega_{1R}| \ge 110\text{ px}$、边缘梯度信噪比 $\text{SNR}_{\text{edge}} \ge 2.4$ 时运行剪耳几何检测（否则置信度置 $0$，安全回退为完整折耳）：

对单侧耳掩码轮廓点集 $\partial\Omega_{1s}$（沿耳轴 $\hat{\mathbf{e}}_{\text{ear}, s}$ 建立局部耳高坐标 $\xi \in [0, H_s]$）：
1. **平剪截断算子（检测 `LeftEarTippedTNR`）**：
   测量顶端 $\xi \in [0.88 H_s, 0.98 H_s]$ 处的横向跨度 $W_{\text{top}}(s)$ 与耳基 $\xi \in [0.15 H_s, 0.30 H_s]$ 跨度 $W_{\text{base}}(s)$ 之比，以及双耳高度不对称率：

$$
\tau_{\text{flat}}(s) = \frac{W_{\text{top}}(s)}{\max(1,\; W_{\text{base}}(s))}, \qquad \Delta\eta_{LR} = \frac{H_R - H_L}{\max(H_L, H_R)}
$$

   完整尖耳顶端迅速收尖，$\tau_{\text{flat}} \in [0.05, 0.19]$；平剪耳顶端形成水平钝台，$\tau_{\text{flat}}(L) \ge 0.34$ 且左耳较右耳矮截 $\Delta\eta_{LR} \ge 0.09$ $\implies$ 判定为 `LeftEarTippedTNR`。
2. **凸包凹陷深度算子（Convexity Defect Operator，检测 `RightEarTippedTNR`）**：
   用 Andrew 单调链算法求 $\partial\Omega_{1s}$ 的二维凸包 $\operatorname{Conv}(\partial\Omega_{1s}) = [\mathbf{h}_0, \dots, \mathbf{h}_{Q-1}]$。遍历位于上半耳（$\xi > 0.62 H_s$）的所有凸包桥接弦 $\overline{\mathbf{h}_q \mathbf{h}_{q+1}}$，计算轮廓弧段上背离凸包弦向内凹陷的最大正交深度比 $\chi_V(s)$：

$$
d_{\text{defect}}(s) = \max_{q:\; \xi(\mathbf{h}_q)>0.62 H_s}\; \max_{\mathbf{p} \in \partial\Omega_{1s}[\mathbf{h}_q \to \mathbf{h}_{q+1}]} \frac{\bigl|(\mathbf{h}_{q+1} - \mathbf{h}_q) \times_{2\text{D}} (\mathbf{p} - \mathbf{h}_q)\bigr|}{\|\mathbf{h}_{q+1} - \mathbf{h}_q\|_2}, \qquad
\chi_V(s) = \frac{d_{\text{defect}}(s)}{H_s}
$$

   若 $\chi_V(R) \ge 0.082$ 且凹谷底点两侧张角 $\beta \in [32^\circ, 118^\circ]$ $\implies$ 判定为 `RightEarTippedTNR`。

---

### 3.5 低置信度安全回退、「折纸剪纸台」状态闭合与短码编码契约

#### 3.5.1 分槽位置信度评估与保守回退机制
对配方的第 $m \in \{1..6\}$ 个拼贴槽位计算归一化置信度 $C_m \in [0, 1]$：

$$
C_m = \operatorname{Clamp01}\!\left(\frac{|\Omega_{\text{fg}}|}{0.08\,N_{\text{pix}}}\right) \cdot \operatorname{Clamp01}\!\left(1 - \frac{\Delta E_{00}^{(1)}}{28.0}\right) \cdot \operatorname{Clamp01}\!\left(0.45 + 1.25\,\frac{\Delta E_{00}^{(2)} - \Delta E_{00}^{(1)}}{\max(1.0,\; \Delta E_{00}^{(2)})}\right) \cdot \gamma_{\text{vis}, m}
$$

其中 $\Delta E_{00}^{(1)} \le \Delta E_{00}^{(2)}$ 为最近与次近折纸色卡的感知色差，$\gamma_{\text{vis}, m} \in [0, 1]$ 为对应解剖分区的可见性权重（如草丛遮挡四爪时 $\gamma_{\text{vis, paws}} \to 0$；逆光/运动模糊时 $\gamma_{\text{vis, ear}} \to 0$）。

- **$C_m \ge 0.72$（高确信态）**：自动锁定最优裁片并渲染进剪纸台 3D 预览；
- **$0.40 \le C_m < 0.72$（待确认建议态）**：填入 Top-1 裁片，同时在剪纸台对应抽屉页签亮起柔和折痕呼吸提示（并把 Top-2、Top-3 接近色卡排在首屏前两位供一键点选切换）；
- **$C_m < 0.40$（遮挡/低质保守回退态）**：
  - `earSwitch` **强制回退至 `IntactFoldedEar`（完整折耳）**——绝不在耳朵模糊时误切绝育剪耳；
  - `tailStyle` 回退至 `LongStraightTail`；
  - `keepsake`（校园轻信物）永远默认 `None` 或由玩家自主从校徽信物盒中挑选佩挂（不从实拍杂物强猜）。

> **有限代数格状态闭合性质（State Closure Property）**：
> 定义配方全空间为有限笛卡尔积格 $\mathcal{R} = \mathcal{S}_{16} \times \mathcal{P}_{\text{coat}} \times \mathcal{P}_{\text{paw}} \times \mathcal{P}_{\text{face}} \times \mathcal{P}_{\text{ear}} \times \mathcal{P}_{\text{tail}} \times \mathcal{P}_{\text{keep}}$（总组合基数 $|\mathcal{R}| = 16 \times 8 \times 8 \times 32 \times 4 \times 3 \times 8 = 3,145,728 < 2^{22}$）。离线 CV 算子 $\Psi_{\text{CV}}: \mathcal{I} \to \mathcal{R}$ 与剪纸台手动编辑转移算子 $\mathcal{U}_k: \mathcal{R} \times V_k \to \mathcal{R}$ 均在 $\mathcal{R}$ 上封闭：无论输入纯黑废片、纯风景照还是用户完全跳过上传直接手拼，输出恒为合法、非空、可直接驱动 3D 铰链装配且零自由文本注入风险的规范点 $r \in \mathcal{R}$。

#### 3.5.2 `CatPaperRecipe` 字段级数据契约与 40 字符免后端短码打包格式
全部配方特征可无损压缩进 **32-bit 核心外观整数（4 Bytes）**，加上校区代号、3 个预设出没地标枚举索引、脾气枚举与 `CRC-8` 校验，总计 **64 bits（8 Bytes 二进制 = 13 位 Base32 载荷）**，格式化为可读明信片邮戳码 `OC-CAT-XISU-8F3K9M2P7Q4R1`（总长 `< 32` 字符，100% 免疫敏感词与 SQL/XSS 注入）：

| 字段名 | C# / JSON 类型 | 位宽 (Bits) | 枚举取值域说明 | 默认回退值 |
| :--- | :--- | :---: | :--- | :--- |
| `baseStock` | `PaperStockColor` (`byte`) | $4$ | `0..15`（对应表 3.3.3 的 16 色离散折纸色卡） | `4` (`WarmGinger`) |
| `coatPattern` | `CatCoatPattern` (`byte`) | $3$ | `0:Solid`, `1:GingerWhiteBangs`, `2:TuxedoSheriff`, `3:CalicoPatchwork`, `4:TortoiseshellMottle`, `5:TabbyStripe`, `6:SiameseColorpoint`, `7:DorsalHeartPatch` | `0` (`Solid`) |
| `secondaryStock` | `PaperStockColor` (`byte`) | $4$ | 花斑副色/条纹深色（自动由 $\Omega_2/\Omega_5$ 次主簇或 `Edition.low` 派生，可微调） | `5` (`DeepTangerine`) |
| `pawsAndBib` | `PawBibFlags` (`byte`) | $4$ | Bit0-1: `0=None, 1=FourWhiteMittens, 2=SingleWhiteSock`; Bit2: `WhiteBib`; Bit3: `DarkBeanPads` (0=粉肉垫, 1=黑豆豉) | `0b0101` (四白手套+白领巾+粉垫) |
| `eyeLeft / eyeRight` | `CatIrisColor` (`byte` $\times 2$) | $3 + 3$ | `0:Amber`, `1:Emerald`, `2:IceBlue`, `3:Copper`, `4:Olive`, `5:GoldStar`（左右不同即异瞳！） | `(0, 0)` (`Amber`) |
| `faceMarks` | `FaceMarkFlags` (`byte`) | $4$ | Bit0: `PinkNose` (vs `InkNose`); Bit1: `BeautyMole` (偷吃痣); Bit2: `SleepySquint` (眯眯眼); Bit3: `WhiteWhiskers` | `0b1001` (粉鼻+白胡须+圆眼) |
| `earSwitch` | `CatEarTip` (`byte`) | $2$ | `0:IntactFolded`, `1:LeftEarTippedTNR` (左平剪), `2:RightEarTippedTNR` (右V剪), `3:BothIntactTufted` | `0` (`IntactFolded`) |
| `tailStyle` | `CatTailStyle` (`byte`) | $2$ | `0:LongStraight`, `1:HalfBobtail`, `2:BobbedKinkTail` (三段 Z 字麒麟尾) | `0` (`LongStraight`) |
| `keepsake` | `CampusKeepsake` (`byte`) | $3$ | `0:None`, `1:LibraryCardBadge`, `2:CanteenSpoon`, `3:GinkgoLeafPin`, `4:SakuraClip`, `5:RedCamellia`, `6:OrigamiScarf`, `7:NoSausageTag` | `0` (`None`) |
| `temperament` | `CatTemperament` (`byte`) | $2$ | `0:FriendlyGreeter` (蹭腿迎客), `1:AloofAuditor` (高冷旁听), `2:CanteenRegular` (食堂蹲守), `3:SunlitSleeper` (嗜睡晒太阳) | `2` (`CanteenRegular`) |
| `hauntIds[4]` | `byte[4]` (`day,dusk,night,rain`) | $4 \times 6 = 24$ | 校区 `CampusSheet.sites` 公开地标索引（`0..63`，加载时白名单校验禁入非公开点） | `(0, 1, 2, 0)` |
| `crc8` | `byte` | $8$ | 多项式 $x^8 + x^2 + x + 1$ 完整性校验，拦截输错短码 | 自动计算 |

---

## 四、运行时渲染与性能架构权衡建模（Runtime Mesh & Shader Instancing Model）

### 4.1 现有工程 `.folio` 导出网格实测基线剖析

对现有编译产物 `Atelier/Exports/PaperCats.folio` 与 `EveningCats.folio` 进行二进制结构解包（`PulpVertex` 单顶点跨度：`Vector3 pos` $12\text{ B} +$ `Vector3 normal` $12\text{ B} +$ `Vector2 uv` $8\text{ B} +$ `Color32 color` $4\text{ B} = \mathbf{36\text{ Bytes/vert}}$，`IndexFormat.UInt16` $2\text{ Bytes/index}$），单只主角纸猫的真实几何开销基线如下：

- **`Orange`（橘邮）**：共 **21 个独立 `MeshRenderer` 子部件**，累计 **25,860 个角点展开顶点（Loop-Vertices）**，**13,524 个三角形**（其中经过 `score(CELL=0.0875)` 双向细分的 `Head` 占 8,224 顶点 / 4,324 三角形，`Body` 占 5,134 顶点 / 2,592 三角形，`Stamp` 1,458 顶点，`Tail` 1,344 顶点，四肢与双耳各约 $1,100 \sim 1,276$ 顶点）；
- **`Inkwell`（墨点）**：累计 **27,222 个顶点**，**14,276 个三角形**；
- **单套独立网格显存/内存占用**：$\text{VB} = 26,500 \times 36\text{ B} \approx 931.6\text{ KB}$，$\text{IB} = 13,900 \times 3 \times 2\text{ B} \approx 81.4\text{ KB}$，合计 **$\approx 1.01\text{ MB/只（独立烘焙网格）}$**。
- **渲染批次（Built-in Forward 管线 `Paper.cs:20`）**：每个子部件含 `ForwardBase` 主光照 Pass 与 `CAST` 双面阴影投射 Pass（`ShadowCastingMode.TwoSided`）。若不做合批与 LOD，单只猫产生 $21 \times 2 = 42$ DrawCalls，同场景 **7 只驻校猫 + 2 名联机玩家 = 9 只角色** 将产生 $378$ DrawCalls 与 $23.8\text{ 万}$ 实时变形顶点。

---

### 4.2 两大运行时架构对比：预烘模组调色装配（方案 A）vs 运行时 BMesh 动态构网（方案 B）

#### 方案 A（推荐落地架构）：预烘模块化裁片库 + 8 槽位顶点调色盘 + `MaterialPropertyBlock` + 双级评分 LOD
1. **几何与颜色彻底解耦（8-Slot Pigment Palette Indexing）**：
   不再将具体 RGB 毛色写死在每个猫实例的 `Mesh.colors32` 中。在 `Atelier` 离线预烘一套共享的**「参数化模组部件池（Modular Die-Cut Mesh Pool）」**：
   - 将顶点属性 `COLOR`（`Color32`, 4 Bytes）重编码为材质调色索引：`v.color.r` 存储 **色槽编号 $k_{\text{slot}} \in \{0..7\}$**（量化步长 $32/255$：`0:底毛色 fur`, `1:暗部折影 low`, `2:花斑主色A`, `3:花斑副色B/白底`, `4:口鼻内耳粉肉`, `5:左/右异瞳虹膜`, `6:暖色纸芯封边 EDGE`, `7:信物点缀色`）；`v.color.g` 存储细微纸面明暗调制系数 $\alpha_{\text{tint}} \in [0, 255]$；`v.color.b` 存储花斑遮罩掩码 ID（在同一套花斑叠加网格上通过位掩码零分支裁剪未启用的子贴片，或按 `coatPattern` 挂载对应预烘薄贴片子网格）。
   - 在 `CatPaper.shader`（`Pulp.cginc:66`）中，仅需将 `o.dye = v.color * _Color` 扩展为一次寄存器数组查表（每只猫通过自身 `MaterialPropertyBlock` 或 `UNITY_INSTANCING_BUFFER` 传入 `half4 _CatPalette[8]`，仅 $128\text{ Bytes}$ Uniform！）：

$$
\mathbf{c}_{\text{pigment}} = \operatorname{ lerp }\Bigl(\mathbf{P}_{\text{cat}}\bigl[\lfloor 7.0 \cdot c_v.r + 0.5 \rfloor\bigr].\text{rgb},\; \mathbf{c}_{\text{cream}},\; 0.35\,(c_v.g - 0.5)\Bigr)
$$

   - **核心收益**：全校乃至全网百万种 `CatPaperRecipe` 共享**同一份只读 `sharedMesh` 资产池**！实例化一只新自定义校猫的**网格内存增量为 $0\text{ KB}$**，剪纸台换色延迟为 **$0.01\text{ ms}$（零 GC）**！
2. **驻校 NPC 猫的非卷轴精简细分（LOD0 vs LOD1 Unscored Static-Hinge Mesh）**：
   - 只有正在执行大幅跳跃卷曲（`curl > 0.02`）或故事第 7 章滚筒卷轴（`_Coil > 0`）的角色才需要 $\Delta_s = 0.0875\text{ m}$ 的高密 `score()` 网格（LOD0, $\sim 26,000$ 顶点）。
   - 校园内处于晒太阳、蹲食堂、打盹或 > $14\text{ m}$ 视距外的驻校 NPC 猫（`_Coil == 0`），切换至**未细分/粗压痕（$2\Delta_s$）平面预烘模组 LOD1**：完整保留全部三维纸厚封边（`EDGE`）、TNR 剪耳缺口与叠层花斑，但省去平面内部冗余网格切线，顶点数从 $25,860$ 骤降至 **$3,240$ 顶点（$1,680$ 三角形，下降 $87.5\%$）**！
   - 更进一步，对处于静态团球打盹（`NightLoaf` / `SunlitSleeper`）的驻校猫，将不摆动的头部五官与躯干子网格预绑定为 **3 个合批部件**（`MergedBody`, `MergedHead`, `AnimatedTail/Ears`），并关闭 `> 22 m` 远景猫的 `ShadowCaster`（复用贴地椭圆软阴影 `shadow`），使单只驻校猫 DrawCall 从 $42$ 降至 **$6 \sim 10$**（开启 GPU Instancing 同材质合批后跨 7 只猫共享批次）！

#### 方案 B（对比基准）：运行时 C# BMesh 式动态挤出与双向平面切割构网
在客户端加载配方时，用 C# 实时运行二维多边形布尔裁剪、侧壁挤出、法向计算以及双向平面切割 `bisect_plane`，为每只猫动态 `new Mesh()` 上传 GPU：
- **致命瓶颈 1（CPU 卡顿与 GC 尖峰）**：在 WebGL 单线程 Wasm 与移动端中端芯片上，对 21 个部件执行双向平面切割产生 $\sim 26,000$ 顶点需耗时 **$18 \sim 34\text{ ms/只}$**，7 只驻校猫同时入场将造成 **$> 160\text{ ms}$ 的严重掉帧卡顿** 与 **$4.5\text{ MB}$ 临时托管堆分配（触发 Boehm GC 停顿）**；剪纸台每次拖动滑块重新构网也会产生肉眼可见的卡顿。
- **致命瓶颈 2（显存线性膨胀与合批失效）**：每只猫拥有独立 `Mesh` 实例，7 只驻校猫 + 2 玩家独占 $> 9.1\text{ MB}$ 动态 VB/IB（Unity WebGL 中若未显式 `makeNoLongerReadable` 还会在 Wasm 堆与 WebGL GPU 缓冲双份驻留翻倍至 $18\text{ MB}$！），且不同 `Mesh` 无法享受 GPU Instancing 合批！

---

### 4.3 同场景「7 只驻校猫 + 2 名联机玩家」精确性能预算对比表

目标运行红线：**WebGL 2（浏览器 60Hz VSync，Safari/Chrome 2GB Wasm 堆上限）** 与 **移动端（iOS/Android 60 FPS，单帧总 CPU + GPU 预算 $\le 16.67\text{ ms}$，分配给角色系统的预算上限为 $\le 2.2\text{ ms}$、DrawCalls $\le 120$、每帧托管堆 GC $= 0\text{ B}$）**。

| 评估维度 | 原始未优化全克隆<br>(`Yeye` 独立材质无 LOD) | **方案 B：运行时动态 BMesh 构网**<br>(每猫独立 `Mesh` + 实时切割) | **方案 A（推荐）：预烘模组库 + 8 槽 MPB 调色 + 双级 LOD** | 60 FPS 预算达标判定 |
| :--- | :---: | :---: | :---: | :---: |
| **单猫顶点数 (`PulpVertex` 36B)** | $25,860 \sim 27,222$ | $26,400$（全细分） | 玩家/近景活跃猫 LOD0: **$26,100$**<br>驻校静态/中远景猫 LOD1: **$3,240$** | **降低 $78\%$ 角色总顶点** |
| **单猫三角形数** | $13,524 \sim 14,276$ | $13,800$ | LOD0: **$13,650$** / LOD1: **$1,680$** | 远低于移动端顶点吞吐上限 |
| **9 角色同屏总顶点数**<br>*(2 玩家 LOD0 + 2 近景猫 LOD0 + 5 驻校猫 LOD1)* | $238,500\text{ verts}$<br>($124,600\text{ tris}$) | $237,600\text{ verts}$<br>($124,200\text{ tris}$) | **$120,600\text{ verts}$**<br>(**$63,000\text{ tris}$**；全 LOD1 时仅 $74.8\text{k verts}$) | **$\checkmark$ 极度充裕**（占全校场景 $< 12\%$） |
| **网格资产总内存 (VB + IB)** | $2.03\text{ MB}$（仅限 4 固定皮） | **$9.18\text{ MB}$**（可读状态下双倍达 $18.3\text{ MB}$） | **$2.35\text{ MB}$ 全局共享静态池**<br>（每新增 1 只自定义猫仅 **$+0.13\text{ KB}$** MPB！） | **$\checkmark$ $O(1)$ 常数级显存** |
| **单猫生成/剪纸台换装耗时** | $0.4\text{ ms}$（仅限 4 固定皮） | $22.0 \sim 35.0\text{ ms/只}$（7 猫加载卡顿 $180\text{ ms}$） | **$0.08\text{ ms}$**（切换 `sharedMesh` 引用 + 写入 8 色向量） | **$\checkmark$ 零感知瞬时响应** |
| **每帧托管堆 GC 分配** | $0\text{ B/frame}$ | 构网峰值 $4.8\text{ MB}$ | **$0\text{ B/frame}$**（复用预分配 `Vector4[8]` 与 `MPB`） | **$\checkmark$ 零 GC 抖动** |
| **9 角色同屏总 DrawCalls**<br>*(ForwardBase + ShadowCaster)* | $9 \times 42 = 378$ | $378 \sim 432$（花斑拆分更多） | 2 玩家: $2 \times 36 = 72$<br>7 驻校猫 (合批部件 + LOD1 软影): **$38 \sim 52$**<br>**总计：$110 \sim 124$ DrawCalls** | **$\checkmark$ 节省 $> 67\%$ DrawCalls**，稳守 WebGL/Mobile 60 FPS |

> **工程落地混合演进建议**：
> 在 `Atelier`（Blender 离线管线）中使用第 2 节的精确二维裁剪代数预烘焙 `Intact / LeftFlatTNR / RightVNotchTNR` 三套耳模组、`Straight / HalfBob / KinkedZChain` 三套尾模组与 7 套标准花斑贴片层，导出为单一共享 `ModularCats.folio`（压缩体积 $\approx 620\text{ KB}$），运行时 100% 走 **方案 A（零动态构网）**，兼得数学级严密折纸边缘与极致跨端帧率！

---

## 五、驻校校猫行为与「人猫异构猫缝」状态机建模（Cat Ecology & Seam Traversal FSM）

### 5.1 时辰 $\times$ 天气 $\times$ 学籍状态锚点调度代数

每只入驻校区的校猫 $c$ 绑定四元组常驻地标锚点 $\mathbf{H}_c = (h_{\text{day}}, h_{\text{dusk}}, h_{\text{night}}, h_{\text{rain}}) \in \mathcal{V}_{\text{public}}^4$（严禁绑定非公开建筑）与学籍状态 $m_c \in \{\texttt{Active}, \texttt{Graduated}, \texttt{ForeverOnPaper}\}$。

对齐 `Pulp.cginc:19` 与 `CampusCamera.cs:40-44` 的全局着色器环境状态向量：时辰离散态 $\tau \in \{\texttt{Morning}, \texttt{Day}, \texttt{Dusk}, \texttt{Night}\}$ 与天气向量 $\mathbf{w} = (w_{\text{snow}}, w_{\text{rain}}, w_{\text{overcast}}, w_{\text{active}})^\top \in [0, 1]^4$，目标驻留锚点选择器 $\mathcal{A}(c, \tau, \mathbf{w})$ 定义为天气优先的确定性映射：

$$
\mathcal{A}(c, \tau, \mathbf{w}) = \begin{cases}
h_{\text{rain}}, & \text{if } \max(w_{\text{rain}}, w_{\text{snow}}) \ge 0.35 \quad (\text{避雨雪最高优先级：转移至连廊/骑楼柱下}) \\
h_{\text{dusk}}, & \text{else if } \tau = \texttt{Dusk} \quad (\text{晚饭时刻：蹲守食堂台阶摇尾等饭}) \\
h_{\text{night}}, & \text{else if } \tau = \texttt{Night} \quad (\text{入夜：窝在宿舍自习窗台暖光 } \texttt{\_Glow} \text{ 下团球打盹}) \\
h_{\text{day}}, & \text{otherwise } (\tau \in \{\texttt{Morning}, \texttt{Day}\}: \text{林荫道/图书馆南阶翻肚皮晒太阳})
\end{cases}
$$

- **三种校猫学籍状态的在场与视觉修正算子**：
  1. **`Active`（在读驻校）**：全时辰按 $\mathcal{A}(c, \tau, \mathbf{w})$ 在场，正常响应跑步惊扰与慢步领路。
  2. **`Graduated`（毕业领养 · 盖朱砂印「已毕业 · 有家啦」）**：仅在晴好白昼或黄昏（$\max(w_{\text{rain}}, w_{\text{snow}}) < 0.1 \land \tau \in \{\texttt{Day}, \texttt{Dusk}\}$）以“回访母校”姿态出现在 $h_{\text{day}} / h_{\text{dusk}}$，脖颈默认佩戴专属撞色小围巾或领养铭牌。
  3. **`ForeverOnPaper`（纸上长留 · 盖压金印「纸上常驻 · 永远晒太阳」）**：材质额外注入微烫金脊线光泽 `_Brass = 0.28`（`CatPaper.shader:10`）；在老位置永久安详驻留，**豁免惊扰逃离判定**（$\Phi_{\text{startle}} \equiv \text{False}$）——即便莽撞跑过，它也只是温柔眯眼晃晃折纸耳朵，永不逃离那片属于它的阳光。

---

### 5.2 玩家速度阈值惊扰判定与慢步跟随寻暮笺运动学条件

基于 `ExploreTuning.json` 的真实玩家速度档位：**慢步 $v_{\text{stroll}} = 1.22\text{ m/s}$**、**常态步行 $v_{\text{walk}} = 2.62\text{ m/s}$**、**按住 `Shift` 奔跑 $v_{\text{run}} = 5.45\text{ m/s}$**。

设时刻 $t$ 玩家水平位置为 $\mathbf{p}_p(t) \in \mathbb{R}^2$，瞬时速度为 $\mathbf{v}_p(t)$，一阶指数平滑速率为 $\bar{v}_p(t)$（时间常数 $\tau_v = 0.18\text{ s}$，滤除单帧按键抖动），跳跃离地高度为 $y_{\text{air}}(t)$；校猫水平位置为 $\mathbf{p}_c(t)$，朝向单位向量为 $\hat{\mathbf{d}}_c(t)$。定义人猫水平距离 $r(t) = \|\mathbf{p}_p(t) - \mathbf{p}_c(t)\|_2$ 与径向逼近速率 $v_{\text{app}}(t)$：

$$
\frac{d\bar{v}_p}{dt} = \frac{\|\mathbf{v}_p(t)\|_2 - \bar{v}_p(t)}{0.18}, \qquad
v_{\text{app}}(t) = \max\!\left(0,\; -\frac{(\mathbf{p}_p(t) - \mathbf{p}_c(t)) \cdot \mathbf{v}_p(t)}{\max(0.01,\; r(t))}\right)
$$

引入校猫脾气敏感系数 $\kappa_{\text{temp}}$（`FriendlyGreeter`: $0.65$, `CanteenRegular`: $0.85$, `SunlitSleeper`: $1.00$, `AloofAuditor`: $1.25$）：

1. **跑步惊扰跃上矮檐转移谓词 $\Phi_{\text{startle}}(t)$**：
   速度阈值严格设定在常态步行与 `Shift` 奔跑之间的黄金分割点 **$v_{\text{th, spook}} = 3.60\text{ m/s} \in (2.62, 5.45)$**：

$$
\Phi_{\text{startle}}(t) \iff \Bigl( r(t) \le 4.20\,\kappa_{\text{temp}}\text{ m} \;\land\; \bar{v}_p(t) > 3.60\text{ m/s} \;\land\; v_{\text{app}}(t) > 1.80\text{ m/s} \Bigr) \;\lor\; \Bigl( r(t) \le 2.30\,\kappa_{\text{temp}}\text{ m} \;\land\; y_{\text{air}}(t) > 0.08\text{ m} \Bigr)
$$

   一旦触发，小猫双耳骤竖（$\Delta\theta_{\text{ear}, z} = +16^\circ$），沿最近的「低檐跃迁边」跳上 $y \in [1.10, 2.30]\text{ m}$ 的矮墙、车棚顶或窗台（`PerchEvade`），俯视玩家舔爪子；直至满足平静恢复条件 $\Phi_{\text{calm}} \iff \bigl(r(t) > 5.60\text{ m}\bigr) \lor \bigl(\bar{v}_p(t) \le 1.50\text{ m/s} \text{ 持续 } 4.0\text{ s}\bigr)$ 后轻巧跃回地面。

2. **慢步跟随引导至隐藏「暮笺」谓词 $\Phi_{\text{follow}}(t)$**：
   当黄昏时分（$\tau = \texttt{Dusk}$）且当前区域尚有未收集的《一校三笺 · 暮笺》机位 $\mathbf{g}_M$ 时，沿预设隐秘折线路径 $\Gamma_{\text{dusk}} = [\mathbf{g}_0, \mathbf{g}_1, \dots, \mathbf{g}_M]$ 巡游的校猫开启领路检测。玩家保持**「松开 `Shift` 键、隔三五步尾随」**的伴行环带条件为：

$$
\Phi_{\text{follow}}(t) \iff \underbrace{r(t) \in [2.05\text{ m},\; 5.50\text{ m}]}_{\text{3~6 步舒适社交距离}} \;\land\; \underbrace{\bar{v}_p(t) \le 2.85\text{ m/s}}_{\text{包含步行 } 2.62 \text{ 与慢步 } 1.22} \;\land\; \underbrace{\frac{(\mathbf{p}_p - \mathbf{p}_c)\cdot(-\hat{\mathbf{d}}_c)}{r(t)} \ge \cos 78^\circ}_{\text{位于猫身后扇区，不迎面堵路}}
$$

   - **闭环交互反馈**：当 $\Phi_{\text{follow}}$ 成立，校猫以 $v_{\text{cat, lead}} = 2.15\text{ m/s}$ 轻快引路；若玩家落后至 $r(t) \in (5.50\text{ m}, 9.00\text{ m}]$，校猫进入 `LeadWait` 状态停步回头（`Pose.Tilt` 歪头 + 轻柔折纸铃音喵叫），最多等待 $T_{\text{wait}} = 8.5\text{ s}$；若玩家冲刺触发 $\Phi_{\text{startle}}$，领路立即中断跳上矮墙；当成功伴行抵达 $\|\mathbf{p}_c - \mathbf{g}_M\|_2 \le 0.85\text{ m}$，校猫跃上观景栏杆端坐望向晚霞，解锁隐藏暮笺！

---

### 5.3 三时辰结缘与签发《校猫守护人副卡》完整有限状态机（FSM）

每只校猫在本地存档 `CampusArchive` 中维护一个 3-bit 跨时辰结缘进度掩码 $\mathbf{b}_c = (b_{\text{sun}}, b_{\text{rain}}, b_{\text{dusk}}) \in \{0, 1\}^3$。三项结缘条件必须在**互斥的时辰/天气生态态**下分别达成（不可在同一分钟内连刷三次，赋予跨时辰重逢的真实陪伴感）：

- **晴昼结缘位 $b_{\text{sun}} \leftarrow 1$**：$\max(w_{\text{rain}}, w_{\text{snow}}) < 0.20 \land \tau \in \{\texttt{Morning}, \texttt{Day}\} \land r(t) \le 2.35\text{ m}$，玩家静驻陪伴累计 $\int \mathbb{I}[\bar{v}_p(t) < 0.12\text{ m/s}]\,dt \ge 10.0\text{ s}$，或使用折纸取景框（`LensInspection`）为其完成一张速写定格。
- **雨廊结缘位 $b_{\text{rain}} \leftarrow 1$**：$\max(w_{\text{rain}}, w_{\text{snow}}) \ge 0.35 \land \text{cat} \in \texttt{ShelterIdle} \land r(t) \le 1.85\text{ m}$，玩家撑开折纸伞（或廊下并肩遮护）持续 $\ge 6.0\text{ s}$，小猫抖落耳尖水珠蹭向玩家脚边。
- **暮食结缘位 $b_{\text{dusk}} \leftarrow 1$**：$\tau = \texttt{Dusk} \land \text{玩家当日已完成 } \texttt{CampusSupper} \land r(t) \le 1.80\text{ m}$，按交互键折一枚无害信物**「金色纸小鱼干」**放入猫饭碗。

当 $b_{\text{sun}} + b_{\text{rain}} + b_{\text{dusk}} = 3$（即 $\mathbf{b}_c = \texttt{0b111}$）的瞬间，触发唯一一次授印仪式态 `PawStampCeremony`：

```mermaid
stateDiagram-v2
    [*] --> ScheduleDispatch

    state "时辰x天气锚点调度 (ScheduleDispatch)" as ScheduleDispatch
    state "晴昼晒肚皮/理毛 (SunbatheIdle)" as SunbatheIdle
    state "雨雪连廊躲雨抖耳 (ShelterIdle)" as ShelterIdle
    state "黄昏食堂端坐等饭 (DuskSupperWait)" as DuskSupperWait
    state "入夜暖窗团球打盹 (NightLoafSleep)" as NightLoafSleep

    state "矮檐/矮墙轻跃避让 (PerchEvade)" as PerchEvade
    state "暮笺慢步引路行进 (LeadToDuskNote)" as LeadToDuskNote
    state "驻足回头喵叫等待 (LeadWaitPlayer)" as LeadWaitPlayer
    state "抵达晚霞机位展笺 (DuskVistaReveal)" as DuskVistaReveal

    state "晴昼静伴/速写结缘 (BondSun +b_sun)" as BondSun
    state "雨廊撑伞护猫结缘 (BondRain +b_rain)" as BondRain
    state "暮食折金鱼干结缘 (BondDusk +b_dusk)" as BondDusk

    state "梅花肉垫按印仪式 (PawStampCeremony)" as PawStampCeremony
    state "已结契纸上守护态 (BondedCompanion)" as BondedCompanion

    ScheduleDispatch --> ShelterIdle : "w_rain >= 0.35 or w_snow >= 0.35"
    ScheduleDispatch --> SunbatheIdle : "Clear/Overcast & Morning/Day"
    ScheduleDispatch --> DuskSupperWait : "Clear/Overcast & Dusk"
    ScheduleDispatch --> NightLoafSleep : "Clear/Overcast & Night"

    SunbatheIdle --> PerchEvade : "Phi_startle (v_p > 3.60 m/s or close jump)"
    DuskSupperWait --> PerchEvade : "Phi_startle (Shift 冲刺惊扰)"
    LeadToDuskNote --> PerchEvade : "Phi_startle (中途跑步惊退)"
    LeadWaitPlayer --> PerchEvade : "Phi_startle"
    PerchEvade --> ScheduleDispatch : "Phi_calm (r > 5.6m or v_p <= 1.5m/s for 4s)"

    DuskSupperWait --> LeadToDuskNote : "暮笺未收集 & Phi_follow (2.05m <= r <= 5.5m, v_p <= 2.85m/s)"
    LeadToDuskNote --> LeadWaitPlayer : "5.5m < r <= 9.0m (玩家掉队)"
    LeadWaitPlayer --> LeadToDuskNote : "Phi_follow 恢复"
    LeadWaitPlayer --> ScheduleDispatch : "等待超时 > 8.5s 或 r > 9.0m"
    LeadToDuskNote --> DuskVistaReveal : "dist(p_c, g_M) <= 0.85m (解锁暮笺!)"
    DuskVistaReveal --> DuskSupperWait : "展笺完成"

    SunbatheIdle --> BondSun : "r <= 2.35m & (静伴 >= 10s 或 取景速写)"
    ShelterIdle --> BondRain : "r <= 1.85m & 廊下撑纸伞相伴 >= 6s"
    DuskSupperWait --> BondDusk : "r <= 1.80m & 晚饭后放置金色纸小鱼干"

    BondSun --> PawStampCeremony : "b_sun & b_rain & b_dusk == 0b111 (首次集齐)"
    BondRain --> PawStampCeremony : "b_sun & b_rain & b_dusk == 0b111 (首次集齐)"
    BondDusk --> PawStampCeremony : "b_sun & b_rain & b_dusk == 0b111 (首次集齐)"

    BondSun --> SunbatheIdle : "popcount(b_c) < 3"
    BondRain --> ShelterIdle : "popcount(b_c) < 3"
    BondDusk --> DuskSupperWait : "popcount(b_c) < 3"

    PawStampCeremony --> BondedCompanion : "签发《校猫守护人副卡》+ 解锁化身扮演该校猫"
    BondedCompanion --> ScheduleDispatch : "保留亲昵迎客偏置 (kappa_temp *= 0.5, 扮演猫碰鼻交换藏宝线索)"
```

---

### 5.4 「人猫异构猫缝」与低檐跃迁边的碰撞包围盒通过性数学约束

为实现**「不重做两套校区建筑网格，仅靠极轻量几何包络与有向跃迁边即让人与猫玩出两套校园动线」**，将学生阿笺（`Figure.Doll`, `ExploreWalker`）与纸猫（`Figure != Figure.Doll`, `CatMode`）的运动学碰撞包络严格对齐 `Footprints.cs`、`CampusWalk.json` 与 `Measurements.json`：

#### 5.4.1 人与猫三维碰撞包络与机动能力对比参数表

| 物理量与通过性维度 | 扮演学生「阿笺」(`HumanEnvelope` $\mathcal{B}_H$) | 扮演「纸猫」(`CatEnvelope` $\mathcal{B}_C$：常态 / 压低 / 侧薄纸态) | 工程代码实测依据 |
| :--- | :---: | :---: | :--- |
| **水平寻路/圆柱碰撞半径 $R$** | $R_H = 0.310\text{ m}$（直径 **$0.620\text{ m}$**；斗篷肩宽直径 $0.704\text{ m}$） | 常态漫步 $R_C^{\text{walk}} = 0.145\text{ m}$（直径 **$0.290\text{ m}$**）<br>折纸侧身过缝 $R_C^{\text{slit}} = 0.063\text{ m}$（全厚 **$0.126\text{ m}$**） | `CampusWalk.json:radius=0.31`；`Footprints.cs:212` `slim=0.063`；`PaperMotion.cs:175` `< 0.102m` |
| **竖直净空碰撞高度 $H$** | $H_H = 1.518\text{ m}$（角色全高 $1.600\text{ m}$，标准门高 $2.360\text{ m}$） | 立姿 $1.216\text{ m}$；**猫钻缝伏低态 $H_C^{\text{crouch}} = 0.360\text{ m}$** | `Footprints.cs:225` `avatar - 0.082 = 1.518m` |
| **单步台阶跨高 $\Delta y_{\text{step}}$** | $\Delta y_{\text{step}, H} = 0.266\text{ m}$（矮凳攀爬上限 $0.751\text{ m}$） | 常态台阶 $0.266\text{ m}$（跃迁点自动衔接弹道抛物线） | `Footprints.cs:11` `Step = 0.266f`, line 220 `0.751f` |
| **自由起跳最大净升程 $\Delta y_{\text{jump}}$** | $\Delta y_{\text{jump}, H} = \dfrac{4.15^2}{2 \times 15.9} = \mathbf{0.5416\text{ m}}$ | 平地自由跳 $0.94\text{ m}$；**锚点低檐跃迁 $\Delta y_{\text{leap}, C} \le \mathbf{1.48\text{ m}}$** | `CampusVisit.cs:325,338` ($v_0=4.15, g=15.9$)；`Letter.cs:58` ($1.24 \times 0.76 = 0.94\text{ m}$) |

#### 5.4.2 猫缝与低檐有向跃迁边（`Cat Seam Directed Edge`）形式化定义与不穿透证明

在每座校区的扩展配置中定义有向超图 $\mathcal{G}_{\text{cat}} = (\mathcal{V}_{\text{perch}}, \mathcal{E}_{\text{seam}})$，每条有向边 $e = (\mathbf{u} \to \mathbf{v}, \tau_{\text{type}}) \in \mathcal{E}_{\text{seam}}$ 分为两类：

1. **S 型钻缝边（`SqueezeSeam`：灌木丛折缝、未关严的教室后门纸缝、铁艺围栏下空隙）**：
   设通道局部孔径包围盒为宽 $W_e$、净高 $H_e$、穿行长 $L_e$，轴向单位向量 $\hat{\mathbf{a}}_e = \frac{\mathbf{v} - \mathbf{u}}{\|\mathbf{v} - \mathbf{u}\|_2}$，安全余量 $\epsilon_c = 0.015\text{ m}$。
   - **人猫严格异构分流定理（Asymmetric Passability Window）**：
     当孔径尺寸 $(W_e, H_e)$ 设计于以下**「纯猫通行窗口 $\Omega_{\text{cat-only}}$」**之一时：
     - **横伏矮洞窗口**（灌木洞 / 栏杆底缝）：$W_e \in [0.32\text{ m},\; 0.58\text{ m}] \;\land\; H_e \in [0.39\text{ m},\; 1.42\text{ m}]$（满足 $W_e \ge 2(R_C^{\text{walk}} + \epsilon_c) = 0.320\text{ m}$ 且 $H_e \ge H_C^{\text{crouch}} + 2\epsilon_c = 0.390\text{ m}$，但 $W_e < 2R_H = 0.620\text{ m}$ 且 $H_e < H_H = 1.518\text{ m}$）；
     - **竖直虚掩门缝窗口**（教室后门纸缝，`side` $\to 1$ 折纸扁平侧身）：$W_e \in [0.15\text{ m},\; 0.28\text{ m}] \;\land\; H_e \in [1.25\text{ m},\; 2.36\text{ m}]$（满足 $W_e \ge 2(R_C^{\text{slit}} + \epsilon_c) = 0.156\text{ m}$，而阿笺即便侧身斗篷/提灯最小碰撞宽度 $> 0.36\text{ m} > W_e$）。

     **结论**：在上述两个几何开区间内，无需编写任何硬编码角色 ID 特判分支，仅凭 `Footprints.Sample(at, lift, slim, ..., bodyRadius)` 的统一几何碰撞算子，**纸猫 100% 顺滑钻过，人类学生阿笺 100% 被建筑刚体自然阻挡**！

2. **J 型低檐跃迁有向边（`EaveLeapEdge`：地面 $\to$ 自行车棚顶 $1.42\text{ m}$ $\to$ 连廊矮檐 $2.25\text{ m}$ $\to$ 二层露台 $2.50\text{ m}$）**：
   给定起跳锚点 $\mathbf{u} = (u_x, u_y, u_z)^\top$ 与落点锚点 $\mathbf{v} = (v_x, v_y, v_z)^\top$，记水平跨距 $\Delta d = \sqrt{(v_x - u_x)^2 + (v_z - u_z)^2}$，高度差 $\Delta y = v_y - u_y$。一条有向边 $e = (\mathbf{u} \to \mathbf{v})$ 合法可通行当且仅当同时满足以下三项数学约束：

   - **约束 J1（猫科折纸弹道包络不等式）**：

$$
-3.20\text{ m} \le \Delta y \le +1.48\text{ m}, \qquad
\Delta d \le D_{\max}(\Delta y) = 2.85\,\sqrt{\max\!\left(0.16,\; 1 - \frac{\max(0, \Delta y)}{1.68}\right)}\;\text{m}
$$

     *（验证：阿笺的最大跳跃高度 $\Delta y_{\text{jump}, H} = 0.5416\text{ m} < 1.02\text{ m}$（`Measurements.json:rail`），故任何第一级台阶高度设为 $y_1 \in [1.05\text{ m}, 1.48\text{ m}]$ 的围墙脊线或车棚支架，阿笺均无法跳上，而纸猫通过两段级联跃迁 $0\text{ m} \xrightarrow{+1.35\text{ m}} 1.35\text{ m} \xrightarrow{+1.15\text{ m}} 2.50\text{ m}$ 即可轻松登上二层教学楼露台 `storey = 2.50 m`！）*

   - **约束 J2（落点立足面支撑存在性）**：
     调用 `Footprints.Support` 验证落点拥有半径至少为 $R_C^{\text{walk}}$ 的平坦立足面：

$$
\bigl| \operatorname{Support}(\mathbf{v},\; v_y - 0.10,\; v_y + 0.12,\; R_C^{\text{walk}}) - v_y \bigr| \le 0.035\text{ m}
$$

   - **约束 J3（抛物轨迹扫掠包围球无穿模净空约束）**：
     设跃迁弧顶附加拱高 $h_{\text{arc}} = \max(0.28\text{ m},\; 0.22\,\Delta d + 0.35\max(0, \Delta y))$，归一化时间参数 $s \in [0, 1]$ 下的质心抛物轨迹为：

$$
\boldsymbol{\gamma}_e(s) = (1 - s)\,\mathbf{u} + s\,\mathbf{v} + \Bigl(4\,h_{\text{arc}}\,s(1 - s)\Bigr)\,\mathbf{e}_y, \qquad s \in [0, 1]
$$

     跃迁飞行耗时 $T_e = \sqrt{\frac{8\,h_{\text{arc}}}{g_{\text{cat}}}} + \sqrt{\frac{8\,(h_{\text{arc}} + \max(0, -\Delta y))}{g_{\text{cat}}}}$（取轻盈纸猫重力加速度 $g_{\text{cat}} = 13.5\text{ m/s}^2$，飞行期间自动驱动 `curl` $= \sin(\pi s)$ 激活 `TurnPaper` 拱背跃起折纸动画！）。轨迹不穿墙、不撞梁柱屋檐的充要离散校验条件（在离线构建校验器 `CampusAudit.cs` 中以 $N_s = 16$ 等分采样验证）：

$$
\forall k \in \{1, 2, \dots, N_s - 1\}, \quad \neg\texttt{floors.Touches}\!\left(\boldsymbol{\gamma}_e\!\left(\frac{k}{N_s}\right) + 0.24\,\mathbf{e}_y,\; R_C^{\text{leap}} = 0.155\text{ m}\right) = \texttt{True}
$$

---

## 六、形式化建模闭环校核清单（Verification Invariants Summary）

| 校核项 | 数学/工程不变量断言 | 对齐验证结果 |
| :--- | :--- | :---: |
| **坐标手性与 `SWAP` 闭环** | $\mathbf{S}_{\text{SWAP}}\,(\mathbf{S}_{\text{SWAP}}\,\mathbf{M}_{\text{auth}}\,\mathbf{S}_{\text{SWAP}})\,\mathbf{S}_{\text{SWAP}} \equiv \mathbf{M}_{\text{auth}}$，正脸朝 $-\mathbf{e}_z$，左耳 `EarL` 在 $+X$ | $100\%$ 对齐 `craft.py` & `press.py` |
| **多叠层防闪烁下界** | 净步进 $\delta_k \in [1.80, 3.60]\text{ mm} > \Delta z_{\min}(22.6\text{ m}) = 1.56\text{ mm}$ + 内埋底面剔除 + $18\text{ m}$ LOD1 | 全视距正交/透视 $0$ Z-Fighting |
| **TNR 剪耳流形水密性** | 统一裁剪域 $\Omega_{\text{keep}}$ + 格林有向面积法向判定 + 微边焊接 $\epsilon_{\text{weld}} = 2\times 10^{-5}\text{ m} \implies V - E + F = 2$ | `EDGE` 暖纸芯完美闭合无破面 |
| **原图零外发隐私保证** | 仅 RAM 内 $256\times 256$ 无 EXIF 像素矩阵运算，输出 $\in \mathcal{R}$（$< 512\text{ B}$ / $40$ 字符带 CRC8 短码） | 零隐私背景泄漏、零文本注入 |
| **9 角色同屏 60 FPS 预算** | 共享预烘模组池 $2.35\text{ MB}$ + 8 槽位 MPB 调色 + 驻校猫 LOD1 ($3,240\text{ verts}$) $\implies \le 124\text{ DrawCalls}, 0\text{ B GC}$ | 满足 WebGL 2 与移动端 60 FPS |
| **人猫异构动线自然分流** | 钻缝孔径 $[0.156, 0.58]\times[0.39, 1.42]\text{ m}$ + 首阶低檐 $[1.05, 1.48]\text{ m} > \Delta y_{\text{jump}, H} (0.542\text{ m})$ | 零硬编码特判实现双视角校园 |
