# 《折纸高校 (Origami Campus)》立体书机关运动学与纸艺着色器物理形式化建模

> **文档定位**：`brainstorm` 纯文档分支 · 深度物理与渲染形式化规格（Model 02）  
> **对标基线**：`open-university-game/unity/Assets/` 实机源码（`Linkages.cs`、`Crease.cs`、`MovingPaper.cs`、`Relief.cs`、`Skiff.cs`、`ExplorePopups.cs`、`ExploreVoyage.cs`、`ExploreSeasons.cs`、`ExploreLights.cs`、`CatPaper.shader`、`Pulp.cginc`、`TurnPaper.cginc`、`ExploreWalkerLight.cginc`）与玩法动词库 `gameplay/papercraft-verbs.md`。  
> **核心哲学**：**材质即世界，物理无惩罚**——一切机关皆满足真实卡纸的等距不可拉伸（Isometric）与非自交（Non-Self-Intersection）几何约束；一切光学与微潮反馈皆在 Built-in `ForwardBase` 单通道与移动端低带宽预算（`< 3.5 GB RAM` / WebGL 60 FPS）内闭式求解，且在状态空间上严格证明零坠毁、零死锁。

---

## 零、实机代码基线审计与系统耦合总览

在引入新立体书交互动词之前，先对现有工程中已落地的折纸运动学与着色器管线提取形式化基线，确保所有新增模型与现有架构**零冲突、零破坏合批、完全向后兼容**。

### 0.1 既有代码基线关键不变量提取

| 子系统 | 真实源码载体 | 既有数学结构与硬约束 | 新增建模衔接点 |
| :--- | :--- | :--- | :--- |
| **离散单向联动折痕** | `Crease.cs` + `Linkages.cs` | 折角状态 $f_i \in \{-2,-1,0,1,2\}$，累积折角 $\Theta_i = \frac{\pi}{4}\sum_{m=0}^i f_m$，关节链 $\mathbf{q}_{i+1} = \mathbf{q}_i + L(\cos\Theta_i, \sin\Theta_i)^\top$；`Crease.Link` 单向驱动，通过 `CheckSolutions()` 穷举 $5^N$ 初态验证 $4N$ 步内收敛。 | 推广至连续单参数流形 $\mathcal{M}(\alpha, s)$，保持等距铰链容差 $\|\Delta\mathbf{p}\| < 10^{-3}\,\text{m}$。 |
| **手风琴褶与四杆立面** | `MovingPaper.cs` + `Relief.cs` | 体育馆屋顶 $20$ 折褶配 $16$ 根曲柄撑杆，静态几何可行性断言 $N_b L_b \ge \frac{1}{2} N_p B \cos 32^\circ$；科研楼 `Tower` 平行四杆曲柄保持楼板 `plates[k]` 水平，奇偶层山谷折交替防倾覆。 | 抽象为通用**平行盒折（Box-Fold）**与**V 型折（V-Fold）**二面角闭式算子 $\theta_{\text{riser}}(\alpha)$。 |
| **级联浮桥与风琴船帮** | `Skiff.cs` + `ExplorePopups.cs` | 24 块浮桥板按 `InverseLerp(0.73f*j/23, 0.73f*j/23+0.267f, reach)` 依次翻起；道具铰链带距离迟滞环（`near`/`far`）与三次超调回弹（`Rebound = 1.32f`）。 | 统一为**抽拉纸条（Pull-Tab）**空程槽级联传递函数 $g_k(s)$ 与棘轮卡槽二阶欠阻尼动力学。 |
| **弧面卷曲等距顶点变换** | `CatPaper.shader` + `TurnPaper.cginc` | 局部弧长 $x \mapsto \kappa x$，半角公式 $z_r = \frac{2\sin^2(\kappa x/2)}{\kappa}$ 消除 $\kappa \to 0$ 除零奇点；切向叉积 $\mathbf{n}' = \sum n_i (\partial_j \times \partial_k)$ 精确重构变形法线。 | 在同一顶点阶段叠加**节气纸转盘折痕前沿微凸波浪**与**页角折坡单参数旋转族**。 |
| **纸浆纹理、四季与提灯** | `Pulp.cginc` + `ExploreSeasons.cs` + `ExploreLights.cs` | 单 Pass `ForwardBase`（禁用 `ForwardAdd` 多光源）；`_MainTex.rgb` 生成纤维浮雕 `fiber`（`_MainTex.a` 闲置！）；全局 `_WalkSeason` 混合四季；琥珀提灯通过 `_WalkerLampEye` 驱动屏幕空间暖光。 | 原地升级 `_WalkSeason` 为**极坐标扇形 SDF 空间场**；复用 `_Transmit` + `_Grain` 构建**双层剪纸背光戏**与**水渍毛细边缘**。 |
| **折纸载具气动与空域保护** | `ExploreVoyage.cs` + `ExploreAirspace.cs` + `PassageTuning.json` | 纸鹤 $v_0 = 6.3\,\text{m/s}$，纸飞机 $v_0 = 18.5\,\text{m/s}$，最大爬升率 $\text{riser} = 14\,\text{m/s}$，最低净空保护 $y \ge h_{\text{roof}} + 1.12\,\text{m}$；`Sheltered(p)` 与 `CampusSheet.UnderDeck(p)` 判定室内与廊下。 | 耦合一阶含水度 ODE $w(t) \in [0,1]$，平滑调制升阻比与爬升率，严格保持安全高度下界。 |

### 0.2 统一计算与渲染数据流架构

```mermaid
flowchart LR
    subgraph CPU["CPU 轻量运动学与状态层 (每帧 < 4 us, 0 GC)"]
        K1["抽拉纸条连杆与二阶回弹 s(t)"]
        K2["节气纸转盘角位移 psi(t)"]
        K3["页角折坡旋转 R(u, phi) 与湿印泥 eta(t)"]
        K4["纸翼含水度 ODE w(t) 与连廊/蒸汽场"]
    end

    subgraph BUS["全局 Uniform 总线 (零额外材质实例)"]
        U1["Transform 骨骼链 & 动态小网格 (< 64 顶点)"]
        U2["_VolvelleCenter / _VolvelleAngles / _VolvelleTargetSeason"]
        U3["_WalkerLampWorld & _PaperMoisture"]
    end

    subgraph GPU["Built-in ForwardBase 单通道着色器 (CatPaper / Card / Pulp.cginc)"]
        V1["顶点阶段: TurnPaper + 转盘折痕微凸波浪 + 法线解析偏转"]
        F1["片元阶段: 极坐标扇形 SDF 四季色板混合 (复用 weave.b 撕边)"]
        F2["片元阶段: 双层剪纸 Beer-Lambert 次表面透射 (局部宏开关)"]
        F3["片元阶段: 纸翼毛细水渍边缘致暗与透光调制 (复用 weave.r)"]
    end

    K1 --> U1
    K1 --> K4
    K2 --> U2
    K3 --> U1
    K4 --> U3
    U1 --> V1
    U2 --> V1
    U2 --> F1
    U3 --> F2
    U3 --> F3
    V1 --> F1
```

---

## 一、刚性折纸与立体书连杆运动学模型（Pop-Up Book & Rigid-Origami Kinematics）

### 1.1 从离散 `Crease.Link` 可解性不变量到连续刚性折纸流形

在现有 `Crease.cs` 与 `Linkages.cs` 中，$N$ 段折纸桥的状态由离散网格向量 $\mathbf{f} = (f_0, \dots, f_{N-1})^\top \in \mathcal{S}_N = \{-2, -1, 0, 1, 2\}^N$ 描述，基数 $|\mathcal{S}_N| = 5^N$。当玩家选中折痕 $k = \text{selected}$ 并施加步进 $\delta \in \mathbb{Z}$ 时，`Preview(i, delta)` 定义了状态转移算子 $T_{k,\delta}: \mathcal{S}_N \to \mathcal{S}_N$：

$$
\Delta f_k = \operatorname{clamp}(f_k + \delta, -2, 2) - f_k, \qquad
(T_{k,\delta}\mathbf{f})_i = \begin{cases}
f_k + \Delta f_k, & i = k \\[4pt]
\operatorname{clamp}\bigl(f_i + \sigma_{k \to i}\,\Delta f_k,\; -2,\; 2\bigr), & (k \to i) \in \mathcal{E}_{\text{link}} \\[4pt]
f_i, & \text{其他}
\end{cases}
$$

其中 $\sigma_{k \to i} \in \{-1, +1\}$ 为联动符号（同向山谷联动或反向平行折联动），目标对齐判据 `Aligned()` 为累积折角匹配：

$$
\forall j \in \{0, \dots, N-1\},\quad A_j(\mathbf{f}) \triangleq \sum_{m=0}^{j} f_m = p_j \iff f_j^* = p_j - p_{j-1}\quad (p_{-1} \equiv 0)
$$

> [!IMPORTANT]
> **命题 1.1（单向前馈联动图的一致可解性定理，对应 `CheckSolutions()`）**  
> 若联动有向图 $\mathcal{G} = (\{0,\dots,N-1\}, \mathcal{E}_{\text{link}})$ 满足**严格前向拓扑序**（即对任意 $(d \to r) \in \mathcal{E}_{\text{link}}$ 恒有 $d < r$，对应源码注释 *"a later fold can always be fine-tuned on its own"*），且目标差分满足 $|p_j - p_{j-1}| \le 2$，则从任意初态 $\mathbf{f}^{(0)} \in \mathcal{S}_N$ 出发，按 `Hint()` 最小失配下标贪心策略驱动，必在至多 $4N$ 步内唯一收敛至 $\mathbf{f}^*$。  
> **证明**：设当前首个失配下标为 $j = \min\{m : A_m(\mathbf{f}) \neq p_m\}$，则对一切 $m < j$ 已有 $f_m = f_m^*$。对折痕 $j$ 施加单位步进 $\delta = \operatorname{sign}(p_j - A_j(\mathbf{f})) \in \{-1, +1\}$ 时，因 $(j \to r) \in \mathcal{E}_{\text{link}} \implies r > j$，前缀分量 $(f_0, \dots, f_{j-1})$ 严格不变；同时 $A_j = A_{j-1} + f_j = p_{j-1} + f_j$，目标值 $f_j^* = p_j - p_{j-1} \in [-2, 2]$，而 $f_j \in [-2, 2]$，故 $|f_j^* - f_j| \le 4$。因此至多 $4$ 次步进即可令 $f_j = f_j^*$ 且不再被后续下标 $j' > j$ 的操作扰动。由归纳法，总步数上界为 $\sum_{j=0}^{N-1} 4 = 4N$（恰对应 `Linkages.cs` 第 34 行 `n < 4 * fold.Length` 的紧上界）。$\blacksquare$

将上述离散单向铰链链推广至**连续立体书机构**：设整套机关由 $M$ 块刚性卡纸面片 $\{\mathcal{P}_m\}_{m=1}^M$ 与折痕铰链集 $\Gamma$ 构成。每块面片赋予刚体位姿 $\mathbf{T}_m(\alpha, s) = (\mathbf{R}_m, \mathbf{t}_m) \in \text{SE}(3)$，由两个广义坐标驱动：
1. **书页展开二面角** $\alpha \in (0, \pi]$（$\alpha \to 0^+$ 为合书压平态，$\alpha = \pi$ 为 $180^\circ$ 完全平摊态；或半开角 $\eta = \alpha/2 \in (0, \pi/2]$）；
2. **纸拉条归一化行程** $s = u / L_{\text{tab}} \in [0, 1]$。

所有面片变换必须同时满足两条物理硬约束：
- **纸面等距不可拉伸不变量（Isometric Invariant）**：面片内部第一基本形式 $\mathrm{I}_m = d\mathbf{X}^\top \mathbf{R}_m^\top \mathbf{R}_m d\mathbf{X} = d\mathbf{X}^\top d\mathbf{X}$ 恒定（对应 `Relief.cs` 中 `lossyScale == Vector3.one`），且相邻面片沿公共折痕边 $\mathbf{e}_{ij} \in \Gamma$ 满足逐点焊接连续：
  $$
  \forall \mathbf{X} \in \mathbf{e}_{ij},\quad \bigl\|\mathbf{T}_i(\mathbf{X}) - \mathbf{T}_j(\mathbf{X})\bigr\|_2 = 0 \quad (\text{数值审计阈值 } < 10^{-3}\,\text{m})
  $$
- **非自交与卡纸厚度避让不变量（Non-Self-Intersection Invariant）**：任意两块非邻接面片内部不相交 $\mathring{\mathcal{P}}_i \cap \mathring{\mathcal{P}}_j = \varnothing$，且所有活动折痕二面角严格处于开区间 $\theta_e \in (0, \pi)$（折叠压平极限 $\alpha \to 0^+$ 时引入卡纸层厚法向偏置 $k\epsilon_{\text{stock}}$，$\epsilon_{\text{stock}} = 0.014\,\text{m}$，对应 `ExplorePopups.Motion.PageGap`）。

---

### 1.2 平行折（Parallel Box-Fold / Parallelogram Riser）二面角闭式解

考虑脊线（书缝）沿 $\hat{\mathbf{e}}_z$ 轴的截面平面 $XY$（右书页 $\mathcal{P}_R$ 固定于 $+X$ 水平轴 $\mathbf{A} = (a, 0)^\top$，左书页 $\mathcal{P}_L$ 绕书缝原点 $\mathbf{O} = (0,0)^\top$ 展开二面角 $\alpha \in [0, \pi]$ 至铰链点 $\mathbf{B}(\alpha) = (b\cos\alpha, b\sin\alpha)^\top$，$a, b > 0$）。右侧立起面片（Riser）宽为 $c$，左侧支撑面片宽为 $d$，两者在山折脊点 $\mathbf{P}_{\text{crest}}(\alpha)$ 铰接，构成平面四杆闭环 $(\mathbf{O}, \mathbf{A}, \mathbf{P}_{\text{crest}}, \mathbf{B})$。

#### （1）通解推导与等距无撕裂判据

左右基座铰链间的弦矢量与弦长为：

$$
\mathbf{d}(\alpha) = \mathbf{B}(\alpha) - \mathbf{A} = \begin{pmatrix} b\cos\alpha - a \\ b\sin\alpha \end{pmatrix}, \qquad
\ell(\alpha) = \|\mathbf{d}(\alpha)\|_2 = \sqrt{a^2 + b^2 - 2ab\cos\alpha}
$$

弦矢量相对 $+X$ 右书页的仰角为 $\varphi(\alpha) = \operatorname{atan2}(b\sin\alpha,\; b\cos\alpha - a) \in [0, \pi]$。由刚性面片宽度 $c, d$ 不变，在 $\triangle(\mathbf{A}, \mathbf{P}_{\text{crest}}, \mathbf{B})$ 中应用余弦定理，选取向书页内侧上方弹起的**非穿模山折正分支**（$\det[\mathbf{A}-\mathbf{B}, \mathbf{P}_{\text{crest}}-\mathbf{B}] > 0$），得到右侧立起面片与右书页之间的内二面角 $\theta_{\text{riser}}(\alpha)$ 闭式解：

$$
\theta_{\text{riser}}(\alpha) = \varphi(\alpha) - \arccos\!\left(\frac{c^2 + \ell(\alpha)^2 - d^2}{2c\,\ell(\alpha)}\right)
= \operatorname{atan2}\!\bigl(b\sin\alpha,\; b\cos\alpha - a\bigr) - \arccos\!\left(\frac{a^2 + b^2 + c^2 - d^2 - 2ab\cos\alpha}{2c\sqrt{a^2 + b^2 - 2ab\cos\alpha}}\right)
$$

山折顶脊点坐标及顶脊内二面角 $\theta_{\text{crest}}(\alpha)$ 为：

$$
\mathbf{P}_{\text{crest}}(\alpha) = \begin{pmatrix} a + c\cos\theta_{\text{riser}}(\alpha) \\ c\sin\theta_{\text{riser}}(\alpha) \end{pmatrix}, \qquad
\theta_{\text{crest}}(\alpha) = \arccos\!\left(\frac{c^2 + d^2 - a^2 - b^2 + 2ab\cos\alpha}{2cd}\right)
$$

为保证立体书从完全合上（$\alpha = 0$）到完全平摊（$\alpha = \pi$）全程**可压平、不撕裂、不越过书脊穿模**，边长 $(a, b, c, d)$ 必须满足两组充要几何不变量：
1. **合书平折条件（Kawasaki-Justin 平行四杆平折律，$\alpha = 0$）**：
   $$
   a + c = b + d \quad (\text{向书口同侧平折，折叠峰坐标 } x_{\text{crest}}(0) = a + c = b + d > 0 \text{，绝不穿透书脊 } x=0)
   $$
2. **平摊无撕裂三角不等式（$\alpha = \pi$）**：
   $$
   \ell(\pi) = a + b \le c + d
   $$

#### （2）两类工程特例：平行四边形盒折 vs $180^\circ$ 毕达哥拉斯垂直立景折

- **特例 A（平行四边形立面折 / Parallelogram Box-Fold：$c = b,\; d = a$，对应 `Relief.cs` 科研楼水平楼板机构）**  
  将 $c = b, d = a$ 代入上式，有 $\frac{b^2 + \ell^2 - a^2}{2b\ell} = \frac{b - a\cos\alpha}{\ell(\alpha)}$，恰等于 $\mathbf{B}(\alpha)$ 与 $\mathbf{d}(\alpha)$ 夹角余弦，化简得恒等线性解：
  $$
  \theta_{\text{riser}}^{\text{para}}(\alpha) \equiv \alpha, \qquad \theta_{\text{crest}}^{\text{para}}(\alpha) \equiv \pi - \alpha \qquad \forall \alpha \in [0, \pi]
  $$
  此时 $\mathbf{P}_{\text{crest}}(\alpha) - \mathbf{A} = \mathbf{B}(\alpha)$（立柱严格平行于左翼页），顶盖板 $\mathbf{P}_{\text{crest}}(\alpha) - \mathbf{B}(\alpha) = \mathbf{A}$（楼板始终与右基座页保持严格水平平行！）。当配合 $90^\circ$ 折卡或内部限位拉条令有效开角停在 $\alpha = \pi/2$ 时，建筑立面精确垂直挺立（$\theta_{\text{riser}} = \pi/2$）。

- **特例 B（$180^\circ$ 平摊书页的 $90^\circ$ 垂直立景毕达哥拉斯折 / Pythagorean $180^\circ$-Spread Riser）**  
  若要求书页完全平摊（$\alpha = \pi$）时，左侧立景板在 $\mathbf{B}(\pi) = (-b, 0)$ 处**恰好呈 $90^\circ$ 垂直立起**，同时合书（$\alpha = 0$）时**100% 压平且不越过书脊**，联立 $a + c = b + d$ 与 $\alpha = \pi$ 时的勾股垂直条件 $c^2 = (a + b)^2 + d^2$，解得唯一有理解族（恰为 Euclid 勾股数生成公式）：
  $$
  \forall b > a > 0:\qquad d = \frac{2ab}{b - a}, \qquad c = \frac{a^2 + b^2}{b - a}
  $$
  例如取 $a = 1, b = 2$，则 $d = 4, c = 5$：合书时 $a+c = b+d = 6$ 完全平贴于书页内（仅需页宽 $W_{\text{page}} \ge 6$）；平摊 $\alpha = \pi$ 时跨距 $a+b = 3$，构成精确的 $3\text{-}4\text{-}5$ 直角立景三角，全程 $\alpha \in (0, \pi)$ 满足 $\sin\theta_{\text{riser}}(\alpha) > 0$，绝无穿模或死锁。

---

### 1.3 V 型折（Symmetric & Asymmetric V-Fold）球面三角二面角闭式解

V 型折（如纸船船首折、立体书飞鸟双翼、折纸山脉）本质上是顶点位于书脊 $\mathbf{O} = (0,0,0)^\top$ 的**四度球面折纸单顶点机构（4-Degree Spherical Origami Vertex）**。设书脊沿 $+\hat{\mathbf{e}}_z = (0,0,1)^\top$：
- 右、左书页上的谷折痕射线 $\mathcal{C}_R, \mathcal{C}_L$ 与书脊 $+\hat{\mathbf{e}}_z$ 的平面扇形角分别为 $\beta_1, \beta_2 \in (0, \pi/2)$；
- 右、左立起 V 翼面板（介于谷折痕与中央山折脊线 $\mathcal{C}_M$ 之间）的顶角分别为 $\gamma_1, \gamma_2 \in (0, \pi)$。

#### （1）非对称与对称 V 型折的精确闭式解

当书页展开二面角为 $\alpha \in [0, \pi]$ 时，以书页分角对称面为 $YZ$ 平面（$+Y$ 指向书页内侧上方），右、左谷折痕的单位方向矢量为：

$$
\hat{\mathbf{u}}_R(\alpha) = \begin{pmatrix} \sin\beta_1\sin\frac{\alpha}{2} \\ \sin\beta_1\cos\frac{\alpha}{2} \\ \cos\beta_1 \end{pmatrix}, \qquad
\hat{\mathbf{u}}_L(\alpha) = \begin{pmatrix} -\sin\beta_2\sin\frac{\alpha}{2} \\ \sin\beta_2\cos\frac{\alpha}{2} \\ \cos\beta_2 \end{pmatrix}
$$

两谷折痕射线之间的球面大圆角距 $\delta(\alpha) \in [0, \pi]$ 由球面余弦定理唯一给出：

$$
\cos\delta(\alpha) = \hat{\mathbf{u}}_R(\alpha) \cdot \hat{\mathbf{u}}_L(\alpha) = \cos\beta_1\cos\beta_2 + \sin\beta_1\sin\beta_2\cos\alpha
$$

由于两块 V 翼面板等距不可拉伸，$\mathcal{C}_M$ 的单位方向矢量 $\hat{\mathbf{u}}_M(\alpha)$ 到 $\hat{\mathbf{u}}_R, \hat{\mathbf{u}}_L$ 的球面角距恒为 $\gamma_1, \gamma_2$。在球面三角形 $\triangle_{\mathbb{S}^2}(\hat{\mathbf{u}}_R, \hat{\mathbf{u}}_M, \hat{\mathbf{u}}_L)$ 与 $\triangle_{\mathbb{S}^2}(\hat{\mathbf{e}}_z, \hat{\mathbf{u}}_R, \hat{\mathbf{u}}_L)$ 中直接解出全部二面角：

1. **中央山折脊二面角** $\theta_{\text{crest}}(\alpha) \in [0, \pi]$（两 V 翼面板内夹角）：
   $$
   \theta_{\text{crest}}(\alpha) = \arccos\!\left(\frac{\cos\delta(\alpha) - \cos\gamma_1\cos\gamma_2}{\sin\gamma_1\sin\gamma_2}\right)
   $$
2. **右翼立起二面角** $\theta_{\text{riser}, R}(\alpha) \in [0, \pi]$（右外侧基座页与右 V 翼面板内夹角；左翼交换下标 $1 \leftrightarrow 2$ 对称可得）：
   $$
   \theta_{\text{riser}, R}(\alpha) = \pi - \bigl(\varphi_{R,1}(\alpha) + \varphi_{R,2}(\alpha)\bigr)
   $$
   其中两个球面子角分别为：
   $$
   \varphi_{R,1}(\alpha) = \operatorname{atan2}\!\bigl(\sin\beta_2\sin\alpha,\; \cos\beta_2\sin\beta_1 - \sin\beta_2\cos\beta_1\cos\alpha\bigr), \qquad
   \varphi_{R,2}(\alpha) = \arccos\!\left(\frac{\cos\gamma_2 - \cos\gamma_1\cos\delta(\alpha)}{\sin\gamma_1\sin\delta(\alpha)}\right)
   $$
3. **对称 V 型折特例（$\beta_1 = \beta_2 = \beta,\; \gamma_1 = \gamma_2 = \gamma$）的脊线仰角显式解**：  
   此时中央山折脊恒处于对称面 $x = 0$ 内，$\hat{\mathbf{u}}_M(\alpha) = (0, \sin\vartheta_M(\alpha), \cos\vartheta_M(\alpha))^\top$。由 $\hat{\mathbf{u}}_R(\alpha) \cdot \hat{\mathbf{u}}_M(\alpha) = \cos\gamma$ 解出向书内弹起的山折正分支（$\vartheta_M$ 为脊线与书缝 $+\hat{\mathbf{e}}_z$ 夹角）：
   $$
   \vartheta_M(\alpha) = \operatorname{atan2}\!\left(\sin\beta\cos\frac{\alpha}{2},\; \cos\beta\right) + \arccos\!\left(\frac{\cos\gamma}{\sqrt{1 - \sin^2\beta\sin^2\frac{\alpha}{2}}}\right)
   $$
   当书页 $180^\circ$ 完全平摊（$\alpha = \pi$）时，脊线相对桌面的**立体弹起仰角**恰为 $\vartheta_M(\pi) = \arccos(\cos\gamma / \cos\beta)$：
   - 若 $\gamma = \beta$（单折线反折 V 翼）：$\vartheta_M(\pi) = 0$，$\theta_{\text{riser}}(\pi) = \pi$（平摊时完全展平贴合书页）；
   - 若 $\gamma = \frac{\pi}{2}$（直角裁切 V 翼）：$\vartheta_M(\pi) = \frac{\pi}{2}$，$\theta_{\text{riser}}(\pi) = \frac{\pi}{2}$（书页 $180^\circ$ 平摊时，中央山脊与两翼**严格 $90^\circ$ 垂直耸立于桌面**，且合书 $\alpha = 0$ 时 $\vartheta_M(0) = \beta + \frac{\pi}{2} \in (\frac{\pi}{2}, \pi)$，$\sin\vartheta_M(0) = \cos\beta > 0$，**100% 收纳于闭合书页内部而不突出书脊**）。

#### （2）等距与不穿模可行域充要条件

- **Kawasaki-Justin 球面平折条件（$\alpha = 0$ 可完全压平）**：$\gamma_1 - \beta_1 = \gamma_2 - \beta_2 \ge 0$；
- **全程无撕裂开合条件（$\forall \alpha \in [0, \pi]$ 实数解存在）**：$|\gamma_1 - \gamma_2| \le |\beta_1 - \beta_2|$ 且 $\beta_1 + \beta_2 \le \gamma_1 + \gamma_2 \le 2\pi - (\beta_1 + \beta_2)$；
- **严格非穿模手性条件**：对一切 $\alpha \in (0, \pi)$，定向混合积 $\det[\hat{\mathbf{u}}_R(\alpha), \hat{\mathbf{u}}_L(\alpha), \hat{\mathbf{u}}_M(\alpha)] > 0$ 且 $y_M(\alpha) > y_{\text{page}}(\alpha)$。

---

### 1.4 抽拉纸条（Pull-Tab）连杆映射、级联传递函数与棘轮回弹动力学

玩家捏住伸出页边的卡纸舌沿导槽方向拉动位移 $u \in [0, L_{\text{tab}}]$，定义归一化拉条行程 $s = u / L_{\text{tab}} \in [0, 1]$。

#### （1）平面滑块-曲柄顶升连杆与贝尔曲柄转向映射

1. **平面偏置滑块-曲柄顶升机构（Offset Slider-Crank Riser，驱动舞台布景 $0^\circ \to 90^\circ$ 立起与浅滩水波翻起）**  
   设布景立牌底边铰接于基座页原点 $O=(0,0)$，立牌背面距铰链半径 $r$ 处设曲柄销点 $C(\theta) = (r\cos\theta, r\sin\theta)$；拉条滑块销点在双层夹页导槽（下沉偏置 $\epsilon_h > 0$，取卡纸层厚 $\epsilon_h = 0.018\,\text{m}$）内水平滑动：$S(s) = (x_0 - s L_{\text{tab}}, -\epsilon_h)$，两者由刚性纸连杆（长 $\ell_c > r + \epsilon_h$）连接。由等距约束 $\|C(\theta) - S(s)\|_2 = \ell_c$，记 $x_{\text{tab}}(s) = x_0 - s L_{\text{tab}}$，$\varrho(s) = \sqrt{x_{\text{tab}}(s)^2 + \epsilon_h^2}$，解得立牌仰角闭式映射：
   $$
   \theta_{\text{crank}}(s) = \arccos\!\left(\frac{r^2 + \varrho(s)^2 - \ell_c^2}{2r\,\varrho(s)}\right) - \operatorname{atan2}\!\bigl(\epsilon_h,\; x_{\text{tab}}(s)\bigr)
   $$
   其中初始位置 $x_0 = \sqrt{(\ell_c + r)^2 - \epsilon_h^2} \approx \ell_c + r$（保证 $\theta_{\text{crank}}(0) \approx 0$），满行程 $L_{\text{tab}} = x_0 - \sqrt{\ell_c^2 - (r + \epsilon_h)^2}$（保证 $\theta_{\text{crank}}(1) = \frac{\pi}{2}$）。  
   **死点规避性质**：因层厚偏置 $\epsilon_h > 0$，$s = 0$ 处初始传动角 $\mu(0) = \arcsin(\epsilon_h / \ell_c) > 0$，导数 $\left.\frac{d\theta_{\text{crank}}}{ds}\right|_{s=0^+}$ 严格有限正定，彻底消除共线死点卡死。

2. **平面贝尔曲柄直角转向机构（Bell-Crank $90^\circ$ Redirector，驱动横向一排连廊遮阳棚展开）**  
   夹层内 L 型硬卡纸曲柄绕垂直纸铆钉 $P_{\text{rivet}}$ 转动，输入臂长 $r_{\text{in}}$、输出臂长 $r_{\text{out}}$（正交夹角 $\pi/2$）：
   $$
   \psi_{\text{bell}}(s) = \arcsin\!\left(\frac{s L_{\text{tab}} - u_c}{r_{\text{in}}}\right) + \arcsin\!\left(\frac{u_c}{r_{\text{in}}}\right), \qquad
   v_{\text{out}}(s) = r_{\text{out}}\Bigl(\sin\bigl(\psi_{\text{bell}}(s) + \psi_0\bigr) - \sin\psi_0\Bigr)
   $$
   将沿廊道边缘 $+X$ 方向的抽拉位移 $u$ 无损转化为垂直廊道 $+Z$ 方向的推杆行程 $v_{\text{out}}(s)$。

#### （2）长圆孔空程级联传递函数 $g_k(s)$（依次弹起序列）

真实立体书中“拉动一根纸条，多层景片像多米诺骨牌一样依次弹起”由**阶梯长圆孔空程槽（Slotted Lost-Motion Tabs）**实现：第 $k \in \{0, 1, \dots, K-1\}$ 个子单元的卡槽空程起点为 $s_k^{\text{on}}$，有效驱动窗口宽度为 $\Delta s_k \in (0, 1]$（满足 $s_k^{\text{on}} + \Delta s_k \le 1$）。定义归一化局部进度 $\xi_k(s)$ 与带纸张微弹性超调 $\kappa_k \in [0, 1.35]$ 的 $C^1$ 级联传递函数 $g_k(s)$：

$$
\xi_k(s) = \operatorname{clamp}\!\left(\frac{s - s_k^{\text{on}}}{\Delta s_k},\; 0,\; 1\right), \qquad H_3(\xi) = \xi^2(3 - 2\xi)
$$

$$
g_k(s) = H_3\bigl(\xi_k(s)\bigr) + \kappa_k\,\xi_k(s)^2\bigl(1 - \xi_k(s)\bigr)\sin\bigl(\pi \xi_k(s)\bigr)
$$

该函数严格满足：$g_k(0) = 0$，$g_k(1) = 1$，且在空程啮合点 $s = s_k^{\text{on}}$ 与满程止挡点 $s = s_k^{\text{on}} + \Delta s_k$ 处一阶导数 $g_k'(s) = 0$（零冲击跃度，与 `Skiff.cs` 浮桥及 `MovingPaper.cs` 褶顶延迟结构完全同构）：

| 应用场景 | 单元总数 $K$ | 空程相位 $s_k^{\text{on}}$ | 窗口 $\Delta s_k$ | 超调 $\kappa_k$ | 输出几何映射 |
| :--- | :---: | :---: | :---: | :---: | :--- |
| **浅滩水波浮桥托船** | $24$ | $0.73\,\frac{k}{23}$ | $0.27$ | $0.22$ | 第 $k$ 层水波仰角 $\theta_k(s) = 86^\circ(1 - g_k(s))$，浮力抬升 $y_{\text{skiff}}(s) = y_0 + \frac{\Delta y}{K}\sum_{k=0}^{23} g_k(s)$ |
| **连廊折纸遮阳棚阵列** | $10$ | $0.64\,\frac{k}{9}$ | $0.36$ | $0.38$ | 第 $k$ 跨遮阳篷展开角 $\theta_k(s) = 82^\circ g_k(s)$，同步扩展第五章避雨掩码 $\mathbb{I}_{\text{shelter}}(\mathbf{x}, s)$ |
| **戏剧舞台三层立体布景** | $3$（远山/云月/屏风） | $(0.00,\; 0.28,\; 0.56)$ | $0.44$ | $0.45$ | 滑块曲柄角 $\theta_k(s) = \theta_{\text{crank}}(g_k(s)) \in [0, \frac{\pi}{2}]$，依次从平躺 $90^\circ$ 立起 |

#### （3）卡槽棘轮吸附势能与松手 / 骨夹压实二阶欠阻尼动力学

纸拉条具有天然的**折痕记忆回复弹性**，而在导槽末端（如 $s_1^* = 0.5$ 半档卡口、$s_2^* = 1.0$ 满档锁舌卡口）裁有三角形纸耳棘轮卡槽（Detent Notch）。设拉条等效折算质量为 $m_{\text{eff}}$，固有角频率 $\omega_0 = \sqrt{k_{\text{fold}} / m_{\text{eff}}}$，阻尼比 $\zeta \in (0, 1)$（实机推荐 $\zeta = 0.52,\; \omega_0 = 18.0\,\text{rad/s}$），骨夹压实度（Bone Folder Burnish）为 $b_{\text{bone}} \in [0, 1]$。

构造总保守势能泛函 $U(s; b_{\text{bone}})$：

$$
U(s; b_{\text{bone}}) = \underbrace{\frac{1}{2} k_{\text{fold}}(1 - 0.75\,b_{\text{bone}})\bigl(s - b_{\text{bone}} s_{\text{lock}}\bigr)^2}_{\text{折痕弹性回复势 } U_{\text{crease}}}
\;-\; \underbrace{\sum_{m=1}^{M_d} V_m(1 + \beta_{\text{bone}} b_{\text{bone}})\exp\!\left(-\frac{(s - s_m^*)^2}{2\sigma_d^2}\right)}_{\text{纸耳卡槽高斯吸附势阱 } U_{\text{detent}}}
$$

对应的拉条二阶欠阻尼动力学方程为：

$$
\ddot{s}(t) + 2\zeta\omega_0\,\dot{s}(t) + \frac{1}{m_{\text{eff}}}\frac{\partial U\bigl(s(t); b_{\text{bone}}\bigr)}{\partial s} = \frac{F_{\text{pull}}(t)}{m_{\text{eff}}}, \qquad s(t) \in [0, 1]
$$

其中卡槽吸附力为：

$$
F_{\text{detent}}(s) = -\frac{\partial U_{\text{detent}}}{\partial s} = -\sum_{m=1}^{M_d} \frac{V_m(1 + \beta_{\text{bone}} b_{\text{bone}})(s - s_m^*)}{\sigma_d^2}\exp\!\left(-\frac{(s - s_m^*)^2}{2\sigma_d^2}\right)
$$

```mermaid
stateDiagram-v2
    [*] --> RestFlat: "初始平躺态 (s = 0)"
    RestFlat --> Pulling: "按住 E 沿箭头迈步抽拉"
    Pulling --> SnapBack: "半途松手 (s < s_crit)"
    SnapBack --> RestFlat: "二阶欠阻尼回弹收敛"
    Pulling --> DetentLocked: "越过卡槽势垒 (s >= s_crit)"
    DetentLocked --> Burnished: "骨夹抚平压实 (b_bone -> 1)"
    DetentLocked --> SnapBack: "反向轻推解锁"
```

- **吸附分岔阈值 $s_{\text{crit}}$**：在满档卡口 $s_{M_d}^* = 1$ 邻域，只要势阱深度满足 $V_{M_d} > \sqrt{e}\,k_{\text{fold}}\sigma_d$，总势能 $U(s; 0)$ 在 $s_{\text{crit}} \approx 1 - \sigma_d\sqrt{2\ln\!\bigl(\frac{V_{M_d}}{k_{\text{fold}}\sigma_d}\bigr)}$ 处存在鞍点势垒（典型参数 $\sigma_d = 0.06 \implies s_{\text{crit}} \approx 0.88$）：
  - **半途松手（$s(t_0) < s_{\text{crit}},\; b_{\text{bone}} = 0$）**：拉条落入左势阱，按阻尼振荡解析轨迹回弹至 $s_\infty = 0$（触碰 $s=0$ 纸槽底边时采用纸质非弹性恢复系数 $e_{\text{paper}} = 0.18$ 截断负向穿模）：
    $$
    s(t) = e^{-\zeta\omega_0(t-t_0)}\left[s_0\cos\bigl(\omega_d(t-t_0)\bigr) + \frac{v_0 + \zeta\omega_0 s_0}{\omega_d}\sin\bigl(\omega_d(t-t_0)\bigr)\right]_+, \quad \omega_d = \omega_0\sqrt{1-\zeta^2}
    $$
  - **越过卡口或骨夹压实（$s(t_0) \ge s_{\text{crit}}$ 或 $b_{\text{bone}} \to 1$）**：拉条以清脆的欠阻尼微颤（1~2 个周期、振幅 $< 0.015 L_{\text{tab}}$）吸附锁入卡槽极小值点 $s_{\text{lock}} \approx 1$，并触发 `rustle` 纸片卡入音效。

---

## 二、节气纸转盘（Seasonal Volvelle）空间场与着色器混合模型

在花钟、日晷或长安校区樱花—银杏交界广场嵌入一枚半径为 $r_{\text{dial}}$、影响半径为 $R$（如 $R = 40\,\text{m}$）的同心圆纸转盘。玩家推动转盘旋转角 $\psi \in [0, 2\pi)$，无需任何额外贴图或重烘焙网格，即可在同一张书页上实时呈现**“左半页春樱粉雪、右半页深秋鎏金，一步跨春秋”**。

### 2.1 极坐标扇形有向距离场（Exact Euclidean Polar Sector SDF）

设纸转盘中心世界坐标为 $\mathbf{c}_{\text{vol}} = (x_0, y_0, z_0)^\top$，局部改季影响半径为 $R > 0$。当玩家从起始基准方位角 $\psi_{\text{ref}}$ 拨动转盘角位移 $\psi \in (0, 2\pi)$ 时，扇形中轴角为 $\psi_{\text{mid}} = \psi_{\text{ref}} + \frac{\psi}{2}$，扇形半张角为 $\beta = \frac{\psi}{2} \in (0, \pi)$。

对校园内任意片元/顶点世界坐标 $\mathbf{x} = (x, y, z)^\top$，先将其平面偏移 $\mathbf{r} = (x - x_0, z - z_0)^\top$ 旋转并折叠至扇形对称半平面 $\tilde{\mathbf{q}} \in \mathbb{R} \times \mathbb{R}_{\ge 0}$：

$$
\begin{pmatrix} q_\parallel \\ q_\perp \end{pmatrix} = \begin{pmatrix} \cos\psi_{\text{mid}} & \sin\psi_{\text{mid}} \\ -\sin\psi_{\text{mid}} & \cos\psi_{\text{mid}} \end{pmatrix}\begin{pmatrix} x - x_0 \\ z - z_0 \end{pmatrix}, \qquad
\tilde{\mathbf{q}} = \begin{pmatrix} q_\parallel \\ |q_\perp| \end{pmatrix}
$$

令扇形边界折痕射线单位向量为 $\hat{\mathbf{e}}_\beta = (\cos\beta, \sin\beta)^\top$，外法向为 $\hat{\mathbf{n}}_\beta = (-\sin\beta, \cos\beta)^\top$。定义径向圆弧有向超出量 $d_{\text{arc}}$ 与折痕线段距离 $d_{\text{ray}}$：

$$
d_{\text{arc}}(\tilde{\mathbf{q}}) = \|\tilde{\mathbf{q}}\|_2 - R, \qquad
d_{\text{ray}}(\tilde{\mathbf{q}}) = \bigl\|\tilde{\mathbf{q}} - \operatorname{clamp}(\tilde{\mathbf{q}} \cdot \hat{\mathbf{e}}_\beta,\; 0,\; R)\,\hat{\mathbf{e}}_\beta\bigr\|_2
$$

> [!TIP]
> **定理 2.1（全张角无分支精确欧氏扇形 SDF）**  
> 对**任意**半张角 $\beta \in (0, \pi)$（同时涵盖 $\beta \le \frac{\pi}{2}$ 凸扇形与 $\beta > \frac{\pi}{2}$ 优角凹扇形！），极坐标扇形区域 $\Omega_{\text{sec}}(\psi) = \{\mathbf{x} : \|\mathbf{r}\|_2 \le R,\; |\operatorname{wrap}_\pi(\vartheta - \psi_{\text{mid}})| \le \beta\}$ 的精确二维欧氏有向距离场（内部为负，外部为正）由以下**零分支闭式**唯一给出：
> $$
> d_{\text{sector}}(\mathbf{x}; \psi) = \max\!\Bigl(d_{\text{arc}}(\tilde{\mathbf{q}}),\; \sigma_\beta(\tilde{\mathbf{q}})\,d_{\text{ray}}(\tilde{\mathbf{q}})\Bigr), \qquad
> \sigma_\beta(\tilde{\mathbf{q}}) = \begin{cases} +1, & |q_\perp|\cos\beta \ge q_\parallel\sin\beta \\ -1, & |q_\perp|\cos\beta < q_\parallel\sin\beta \end{cases}
> $$
> **证明要点**：记极角 $\phi_q = \operatorname{atan2}(|q_\perp|, q_\parallel) \in [0, \pi]$。因 $\phi_q, \beta \in (0, \pi)$，有 $\phi_q - \beta \in (-\pi, \pi)$，故 $\tilde{\mathbf{q}} \cdot \hat{\mathbf{n}}_\beta = \|\tilde{\mathbf{q}}\|_2 \sin(\phi_q - \beta)$ 的符号在全范围 $\beta \in (0, \pi)$ 内精确判定点位于角域外部（$\sigma_\beta = +1$）或内部（$\sigma_\beta = -1$）。当 $\sigma_\beta = -1$ 且 $d_{\text{arc}} < 0$ 时，$\max(d_{\text{arc}}, -d_{\text{ray}}) = -\min(|d_{\text{arc}}|, d_{\text{ray}})$ 给出到圆弧与折痕线段（含 $\beta > \frac{\pi}{2}$ 时圆心凹角顶点）的精确负距离；当 $\sigma_\beta = +1$ 时，由三角不等式 $\|\tilde{\mathbf{q}}\|_2 \le t_{\text{proj}} + d_{\text{ray}} \le R + d_{\text{ray}} \implies d_{\text{arc}} \le d_{\text{ray}}$，恒有 $\max(d_{\text{arc}}, +d_{\text{ray}}) = d_{\text{ray}}$。$\blacksquare$

同时，用于驱动折痕翻页立体波浪的**活动前沿折痕局部距离**（仅针对随转盘推进的那条活动边 $\psi_{\text{lead}} = \psi_{\text{ref}} + \psi$）为：

$$
d_{\text{lead}}(\mathbf{x}; \psi) = \bigl\|\mathbf{r} - \operatorname{clamp}(\mathbf{r}\cdot\hat{\mathbf{e}}_{\text{lead}},\; 0,\; R)\,\hat{\mathbf{e}}_{\text{lead}}\bigr\|_2, \qquad \hat{\mathbf{e}}_{\text{lead}} = (\cos\psi_{\text{lead}}, \sin\psi_{\text{lead}})^\top
$$

---

### 2.2 零额外纹理开销的折痕微凸波浪与四季色板混合方案

为彻底兼容现有 `Pulp.cginc`、`TurnPaper.cginc`、`Paper.Merge()` 静态合并网格与 `#pragma multi_compile_instancing`：

1. **CPU 预计算三角函数，GPU 零 `sin/cos` 开销**：  
   每帧在 C# 侧仅上传 3 个全局 `Vector4`（当转盘未激活或 $\psi = 0$ 时置 `_VolvelleCenter.w = 0`，GPU 端单周期一致分支跳过）：
   - `_VolvelleCenter` $= (x_0,\; z_0,\; R,\; A_{\text{ridge}})$（$A_{\text{ridge}}$ 为折痕掀起波浪高度，静止时 $0.055\,\text{m}$，拨动中按角速度 $|\dot{\psi}|$ 放大至 $0.14\,\text{m}$）；
   - `_VolvelleAngles` $= (\cos\psi_{\text{mid}},\; \sin\psi_{\text{mid}},\; \cos\beta,\; \sin\beta)$；
   - `_VolvelleLead` $= (\cos\psi_{\text{lead}},\; \sin\psi_{\text{lead}},\; \delta_{\text{edge}},\; \sigma_{\text{fold}}^{-2})$ 及目标节气权重 `_VolvelleSeason` $\in \Delta^3$。

2. **顶点阶段（`vert`）：折痕前沿掀起微凸波浪与解析法线偏转**：  
   在 `Pulp.cginc` 的 `vert(appdata_full v)` 完成 `TurnPaper` 变换并取得世界坐标 $\mathbf{x} = \text{o.world}$ 后，沿活动折痕前沿施加钟形纸拱抬升（中心铆钉 $\rho < \rho_{\text{hub}}$ 与外缘 $\rho > R$ 平滑归零，确保纸面边缘绝不撕裂悬空）：
   $$
   W_{\text{radial}}(\rho) = \operatorname{smoothstep}(0,\; \rho_{\text{hub}},\; \rho)\cdot \operatorname{smoothstep}(R,\; R - \delta_R,\; \rho), \qquad \rho = \|\mathbf{r}\|_2
   $$
   $$
   \Delta y_{\text{fold}}(\mathbf{x}) = A_{\text{ridge}}\,W_{\text{radial}}(\rho)\,\exp\!\left(-\frac{d_{\text{lead}}(\mathbf{x})^2}{2\sigma_{\text{fold}}^2}\right)
   $$
   令横向有向法距 $\xi_\perp = \mathbf{r} \cdot \hat{\mathbf{n}}_{\text{lead}}$（$\hat{\mathbf{n}}_{\text{lead}} = (-\sin\psi_{\text{lead}}, \cos\psi_{\text{lead}})^\top$），则在折痕有效段 $(0, R)$ 上水平梯度解析式为：
   $$
   \nabla_{xz}(\Delta y_{\text{fold}}) \approx -\frac{\xi_\perp}{\sigma_{\text{fold}}^2}\,\Delta y_{\text{fold}}\,\hat{\mathbf{n}}_{\text{lead}}
   \implies \hat{\mathbf{n}}_{\text{world}}' = \operatorname{normalize}\!\Bigl(\hat{\mathbf{n}}_{\text{world}} - \bigl(\partial_x \Delta y_{\text{fold}},\; 0,\; \partial_z \Delta y_{\text{fold}}\bigr)^\top\Bigr)
   $$
   偏转后的法线会自动在 `Pulp.cginc` 的阳光项 `tilt` 与压金折脊高光项 `_Brass` 上产生一道温润的立体纸折反光带！

3. **片元/顶点协同阶段：零额外贴图的毛边四季色板插值**：  
   - **毛边纸纤维过渡权重 $b_{\text{vol}}(\mathbf{x}, \mathbf{u})$**：在 `frag` 中直接复用 `Pulp.cginc` 第 101 行**已经采样好的** `weave.b`（`_MainTex` 蓝通道纤维起伏，与第 121 行前景撕纸窗采用同一零开销技巧），消除生硬几何圆弧边，呈现手工宣纸叠贴毛边：
     $$
     b_{\text{vol}}(\mathbf{x}, \mathbf{u}) = \operatorname{smoothstep}\!\Bigl(\delta_{\text{edge}},\; -\delta_{\text{edge}},\; d_{\text{sector}}(\mathbf{x}; \psi) + \alpha_{\text{tear}}\,\text{weave}_b(\mathbf{u})\Bigr) \in [0, 1]
     $$
     （典型参数 $\delta_{\text{edge}} = 0.22\,\text{m},\; \alpha_{\text{tear}} = 0.16\,\text{m}$）。
   - **局部四季单纯形权重场 $\mathbf{S}_{\text{local}}(\mathbf{x}, \mathbf{u}) \in \Delta^3$**：
     $$
     \mathbf{S}_{\text{local}}(\mathbf{x}, \mathbf{u}) = \bigl(1 - b_{\text{vol}}(\mathbf{x}, \mathbf{u})\bigr)\,\mathbf{S}_{\text{global}} + b_{\text{vol}}(\mathbf{x}, \mathbf{u})\,\mathbf{S}_{\text{volvelle}}, \qquad \sum_{m=1}^{4} S_{\text{local},m} \equiv 1
     $$
     其中 $\mathbf{S}_{\text{global}} = \text{\_WalkSeason}$，$\mathbf{S}_{\text{volvelle}} = \text{\_VolvelleSeason}$（如春樱 $(1,0,0,0)$、夏翠 $(0,1,0,0)$、秋金 $(0,0,1,0)$、冬雪 $(0,0,0,1)$）。
   - **树冠与地被统一无 `MaterialPropertyBlock` 四季着色公式**：  
     原本 `ExploreSeasons.cs` 对草坪 `Meadow` 和道路 `Road` 使用按 `Renderer` 绑定的 `MaterialPropertyBlock` 改写 `_Color`，导致合并后的大草坪网格无法在单网格内部拆出半春半秋。现将纸张底材类别 $k_{\text{stock}} \in \{0:\text{标准卡纸},\; 1:\text{草坪},\; 2:\text{道路},\; 3:\text{树冠}\}$ 编码进共享材质常量 `_StockKind`（仅属于 `Resources/Stocks/` 下那 4 个基础共享 `Material`，**不产生任何 `MaterialPropertyBlock`**！）：
     - 对树叶/花瓣（`_Wind > 0.9`）：在顶点/片元用 $\mathbf{S}_{\text{local}}$ 替代原 `_WalkSeason`：
       $$
       \mathbf{c}_{\text{foliage}}(\mathbf{x}) = S_{\text{local},x}\mathbf{c}_{\text{blossom}}(f) + S_{\text{local},y}\mathbf{c}_{\text{summer}}(f) + S_{\text{local},z}\mathbf{c}_{\text{amber}}(f) + S_{\text{local},w}\mathbf{c}_{\text{winter}}(f)
       $$
       其中明度因子 $f = \mathbf{c}_{\text{vert}} \cdot (0.34, 0.51, 0.15)^\top$，四色板与 `Pulp.cginc` 第 74–77 行逐字一致；
     - 对大面积低模静态合并草坪/道路（`Paper.Merge` 生成）：在 `frag` 中按 $\mathbf{S}_{\text{local}}(\mathbf{x}, \mathbf{u})$ 逐片元插值 `ExploreSeasons.cs` 四季底色矩阵 $\mathbf{M}_{\text{stock}} = [\mathbf{w}_{\text{spr}}, \mathbf{w}_{\text{sum}}, \mathbf{w}_{\text{aut}}, \mathbf{w}_{\text{win}}]$（并在 $S_{\text{local},w} > 0.5$ 时自动联动局部覆霜积雪项 `frost`）：
       $$
       \mathbf{c}_{\text{pigment}}(\mathbf{x}, \mathbf{u}) = \mathbf{c}_{\text{dye}} \odot \bigl(\mathbf{M}_{\text{stock}}\,\mathbf{S}_{\text{local}}(\mathbf{x}, \mathbf{u})\bigr) + \gamma_{\text{crease}}\,r_{\text{line}}(d_{\text{sector}})\,\mathbf{c}_{\text{brass}}
       $$
       其中 $r_{\text{line}}(d) = \exp(-d^2 / w_{\text{gold}}^2)$ 在交界折痕线上描出一缕极淡的烫金压痕微光，即使两颗大三角形拼成的 $80\,\text{m}$ 广场草坪也能在任意位置切出丝滑锐利的春秋分界线，且 **100% 保持静态合批与 GPU Instancing**！

---

## 三、页角折坡与未干印泥「对折拓印」仿射反射模型（Corner Fold & Wet-Ink Reflection）

### 3.1 任意折痕单参数三维旋转族 $\mathbf{R}(\hat{\mathbf{u}}, \phi)$ 与垂直纸墙折坡定理

#### （1）水平校园书页任意折痕的单参数旋转变换

设校园基准纸面位于水平面 $y = y_0$，折痕直线 $L(\mathbf{p}_0, \hat{\mathbf{u}})$ 过锚点 $\mathbf{p}_0 = (x_0, y_0, z_0)^\top$，单位方向向量 $\hat{\mathbf{u}} = (u_x, 0, u_z)^\top$（满足 $u_x^2 + u_z^2 = 1$）。定义纸面内指向活动折页半平面 $\Omega_{\text{flap}}$ 的正交单位法矢：

$$
\hat{\mathbf{n}}_\perp = \hat{\mathbf{e}}_y \times \hat{\mathbf{u}} = (u_z,\; 0,\; -u_x)^\top, \qquad
\Omega_{\text{flap}} = \bigl\{\mathbf{x} \in \Omega_{\text{sheet}} : (\mathbf{x} - \mathbf{p}_0) \cdot \hat{\mathbf{n}}_\perp > 0\bigr\}
$$

由于 $\hat{\mathbf{u}} \times \hat{\mathbf{n}}_\perp = +\hat{\mathbf{e}}_y$，根据右手定则，活动折页绕折痕轴 $+\hat{\mathbf{u}}$ 旋转折叠角 $\phi \in [0, \pi]$ 时，整个半平面沿 $+Y$ 上半空间掀起并扣向对侧（$\forall \phi \in (0, \pi),\; y'(\phi) > y_0$，绝不向下穿透桌面）。由 Rodrigues 公式，单参数正交旋转矩阵族 $\mathbf{R}(\hat{\mathbf{u}}, \phi) \in \text{SO}(3)$ 的显式形式为：

$$
\mathbf{R}(\hat{\mathbf{u}}, \phi) = \cos\phi\,\mathbf{I}_3 + (1 - \cos\phi)\hat{\mathbf{u}}\hat{\mathbf{u}}^\top + \sin\phi\,[\hat{\mathbf{u}}]_\times
= \begin{pmatrix}
\cos\phi + (1-\cos\phi)u_x^2 & -u_z\sin\phi & (1-\cos\phi)u_x u_z \\
u_z\sin\phi & \cos\phi & -u_x\sin\phi \\
(1-\cos\phi)u_x u_z & u_x\sin\phi & \cos\phi + (1-\cos\phi)u_z^2
\end{pmatrix}
$$

折页内任一点 $\mathbf{x} \in \Omega_{\text{flap}}$（含卡纸压叠厚度偏置 $\epsilon_{\text{stock}}\sin^2\frac{\phi}{2}\,\hat{\mathbf{e}}_y$）的三维仿射轨迹为：

$$
\mathcal{F}_\phi(\mathbf{x}) = \mathbf{p}_0 + \mathbf{R}(\hat{\mathbf{u}}, \phi)(\mathbf{x} - \mathbf{p}_0) + \epsilon_{\text{stock}}\sin^2\!\left(\frac{\phi}{2}\right)\hat{\mathbf{e}}_y, \qquad \phi \in [0, \pi]
$$

#### （2）页角折坡（Corner Dog-Ear Ramp）的刚性着地几何约束定理

针对 `papercraft-verbs.md` 中“垂直挡路的纸墙沿斜折痕倒伏成一道宽敞的三角斜坡，让人和纸猫走上屋顶”：设高度为 $H$ 的垂直挡墙位于平面 $z = 0$（下层地面 $y = 0, z \le 0$；上层露台 $y = H, z \ge 0$）。在墙面上自地面角点 $\mathbf{p}_0 = (0,0,0)^\top$ 向露台边缘点 $\mathbf{p}_2 = (H\cot\beta, H, 0)^\top$ 压出仰角为 $\beta \in (0, \pi/2)$ 的斜折痕轴 $\hat{\mathbf{w}} = (\cos\beta, \sin\beta, 0)^\top$，将左上直角墙耳顶点 $\mathbf{v}_1 = (0, H, 0)^\top$ 向前（$-Z$ 方向）折倒角 $\phi^*$ 直至贴合下层地面 $y = 0$。

> [!WARNING]
> **命题 3.1（垂直纸墙折坡的斜折角临界上界定理）**  
> 刚性墙耳顶点 $\mathbf{v}_1 = (0, H, 0)^\top$ 绕墙面斜折痕 $\hat{\mathbf{w}} = (\cos\beta, \sin\beta, 0)^\top$ 旋转后的高度为 $y(\phi) = H\bigl(\sin^2\beta + \cos^2\beta\cos\phi\bigr)$。要使墙耳尖端精确着地（$y(\phi^*) = 0$）并在墙前铺开具有正宽度 $W_{\text{apron}} > 0$ 的可通行三维三角斜坡，墙面折痕仰角 $\beta$ **必须严格小于 $45^\circ$**：
> $$
> \cos\phi^* = -\tan^2\beta \iff 0 < \beta < \frac{\pi}{4} = 45^\circ
> $$
> （若取 $\beta = 45^\circ$，则 $\phi^* = \pi$，墙耳将 $180^\circ$ 平贴回原墙面 $z=0$，前伸坡宽退化为 $0$！）  
> **工程最优甜点参数**：取 $\beta = 30^\circ$（$\tan^2\beta = \frac{1}{3}$），则着地锁定折叠角 $\phi^* = \arccos(-\frac{1}{3}) \approx 109.47^\circ$，落地点 $\mathbf{v}_1' = H\bigl(\frac{\sqrt{3}}{3}, 0, -\frac{\sqrt{6}}{3}\bigr)^\top$ 向前伸出宽敞坡口 $W_{\text{apron}} \approx 0.816 H$，形成坡面倾角 $\psi_{\text{slope}} = \arccos(\sqrt{2/3}) \approx 35.26^\circ$ 的等距无拉伸宽阔三角斜坡，完美满足阿笺与纸猫的无障碍步行爬坡阈值！

---

### 3.2 未干印泥湿度衰减、镜像反射变换与岸线合法性判定算子

#### （1）180° 对折 Householder 镜像反射与手性翻转

当水平活动折页完全扣合至对岸（$\phi = \pi$）时，$\cos\pi = -1, \sin\pi = 0$，三维旋转矩阵退化为 $\mathbf{R}(\hat{\mathbf{u}}, \pi) = 2\hat{\mathbf{u}}\hat{\mathbf{u}}^\top - \mathbf{I}_3$。对于水平纸面点 $\mathbf{x} = (x, y_0, z)^\top \in \Omega_{\text{flap}}$，因 $(\mathbf{x} - \mathbf{p}_0) \cdot \hat{\mathbf{e}}_y = 0$，其对折落点满足精确镜像反射公式：

$$
\mathbf{x}' = \mathbf{p}_0 + \bigl(2\hat{\mathbf{u}}\hat{\mathbf{u}}^\top - \mathbf{I}_3\bigr)(\mathbf{x} - \mathbf{p}_0)
$$

在校园水平面 $XZ$ 二维投影下，记 $\mathbf{H}_{\hat{\mathbf{u}}} \triangleq 2\hat{\mathbf{u}}_{xz}\hat{\mathbf{u}}_{xz}^\top - \mathbf{I}_2 \in \text{O}(2) \setminus \text{SO}(2)$（正交对称对合 Householder 反射矩阵，$\mathbf{H}_{\hat{\mathbf{u}}}^2 = \mathbf{I}_2,\; \det\mathbf{H}_{\hat{\mathbf{u}}} = -1$）：
- **位置镜像**：$\mathbf{x}_{xz}' = \mathbf{p}_{0,xz} + \mathbf{H}_{\hat{\mathbf{u}}}(\mathbf{x}_{xz} - \mathbf{p}_{0,xz})$；
- **印纹朝向与手性翻转**：设源印章局部切向基为 $\mathbf{E}_{\text{src}} = [\hat{\mathbf{t}}_1, \hat{\mathbf{t}}_2]$（方位角 $\theta_{\text{ink}}$，手性标记 $\chi_{\text{src}} \in \{+1, -1\}$，例如阳刻反字印章 $\chi_{\text{src}} = -1$），经三维翻转压印到对岸顶面后，法向 $\mathbf{R}(\hat{\mathbf{u}}, \pi)\hat{\mathbf{e}}_y = -\hat{\mathbf{e}}_y$ 面对面贴合，对岸接收到的拓印切向基为 $\mathbf{E}_{\text{dst}} = \mathbf{H}_{\hat{\mathbf{u}}}\mathbf{E}_{\text{src}}$，满足：
  $$
  \theta_{\text{ink}}' = \bigl(2\operatorname{atan2}(u_z, u_x) - \theta_{\text{ink}}\bigr) \bmod 2\pi, \qquad
  \chi_{\text{dst}} = \det(\mathbf{H}_{\hat{\mathbf{u}}})\,\chi_{\text{src}} = -\chi_{\text{src}}
  $$
  这意味着原本岸边**左右反刻的半枚朱砂诗印（$\chi_{\text{src}} = -1$）**，经隔水对折拓印后，在对岸空白纸框上恰翻转为**正向可读的朱砂真迹（$\chi_{\text{dst}} = +1$）**！

#### （2）印泥湿度指数衰减与踩踏压实传墨积分

设玩家在时刻 $t_0$ 于源纸页盖下朱砂印泥，印泥表面有效游离墨量湿度函数 $\eta(t)$ 服从一阶挥发/纸纤维吸收指数衰减：

$$
\eta(t) = \exp\!\left(-\frac{t - t_0}{\tau_{\text{ink}}(W_{\text{rain}})}\right) \in (0, 1], \qquad
\tau_{\text{ink}}(W_{\text{rain}}) = \tau_{\text{ink},0}\bigl(1 + 0.45\,W_{\text{rain}}\bigr)
$$

（晴天基准半干时间常数 $\tau_{\text{ink},0} = 30\,\text{s}$，雨雾潮湿天延长至 $43.5\,\text{s}$；随时可在印泥盒重盖刷新 $t_0 \leftarrow t$，零惩罚）。当玩家将折页扣平（$\phi \ge \pi - 0.05$）并站上折页踩踏压实（压力指示量 $P_{\text{step}}(t) \in \{0, 1\}$），对岸接收到的拓印朱砂浓度 $I_{\text{rub}}(t) \in [0, 1]$ 按接触传质微分方程累积：

$$
\frac{dI_{\text{rub}}}{dt} = \kappa_{\text{rub}}\,P_{\text{step}}(t)\,\mathbb{I}[\phi \ge \pi - 0.05]\cdot\max\!\bigl(0,\; \eta(t) - I_{\text{rub}}(t)\bigr)
$$

踩实 $\Delta t_{\text{press}} = 2.0\,\text{s}$（取 $\kappa_{\text{rub}} = 1.6\,\text{s}^{-1}$）时，传墨效率达 $1 - e^{-3.2} \approx 95.9\%$，即 $I_{\text{rub}} \approx 0.96\,\eta(t_{\text{fold}})$。只要 $I_{\text{rub}} \ge I_{\text{unlock}} = 0.32$（对应盖印后约 $34\,\text{s}$ 宽裕窗口），对岸机关即刻显影解锁。

#### （3）拓印落点合法性（水面 / 岸线容差）判定算子 $\mathcal{V}_{\text{rub}}$

紧密对接 `CampusSheet.cs` 中的水域多边形集 $\mathcal{W} = \{\Omega_w\}$（`Outline.Contains(at, inset)`）与地形高程函数 $h_{\text{ground}}(\mathbf{x})$（`Elevation(at)`），定义平面点 $\mathbf{z} \in \mathbb{R}^2$ 到所有水域岸线的有向岸距函数 $d_{\text{shore}}(\mathbf{z})$（落入水内为负，岸上陆地为正；栈桥甲板 `Pontoon` 视为合法陆地表面 $\Omega_{\text{deck}}$）：

$$
d_{\text{shore}}(\mathbf{z}) = \begin{cases}
+\infty, & \mathbf{z} \in \Omega_{\text{deck}} \\
\min_{w \in \mathcal{W}} \operatorname{dist}_{\pm}(\mathbf{z},\; \partial\Omega_w), & \mathbf{z} \notin \Omega_{\text{deck}}
\end{cases}
$$

对于半径为 $r_{\text{stamp}}$ 的印章图案圆盘 $B(\mathbf{x}, r_{\text{stamp}}) \subset \Omega_{\text{flap}}$，其镜像落点 $\mathbf{x}'$ 的**完整合法性判定算子** $\mathcal{V}_{\text{rub}}(\mathbf{x}') \in \{0, 1\}$ 定义为五重几何与拓扑约束的合取：

$$
\mathcal{V}_{\text{rub}}(\mathbf{x}') =
\underbrace{\mathbb{I}\!\bigl[(\mathbf{x} - \mathbf{p}_0)\cdot\hat{\mathbf{n}}_\perp \ge r_{\text{stamp}}\bigr]}_{\text{(1) 源印完整位于折痕活动侧}}
\cdot \underbrace{\mathbb{I}\!\bigl[\mathbf{x}_{xz}' \in \Omega_{\text{border}}(-r_{\text{stamp}})\bigr]}_{\text{(2) 落点不越出书页总裁切边界}}
\cdot \underbrace{\mathbb{I}\!\bigl[d_{\text{shore}}(\mathbf{x}_{xz}') \ge r_{\text{stamp}} - \varepsilon_{\text{lip}}\bigr]}_{\text{(3) 水面排斥与岸线纸唇容差}}
\cdot \underbrace{\mathbb{I}\!\bigl[|h_{\text{ground}}(\mathbf{x}') - y_0| \le \varepsilon_y\bigr]}_{\text{(4) 对岸纸面共面贴合容差}}
\cdot \underbrace{\mathbb{I}\!\bigl[I_{\text{rub}} \ge I_{\text{unlock}}\bigr]}_{\text{(5) 墨迹清晰度达标}}
$$

- **岸线容差参数设计**：区别于人物行走防落水安全边距（`ExploreFlightPlan.shore = 0.92m`），岸边渡口纸框往往紧贴水岸石埠印刷，因此取印章岸线纸唇容差 $\varepsilon_{\text{lip}} = 0.08\,\text{m}$、印章半径 $r_{\text{stamp}} = 0.24\,\text{m}$，即要求 $d_{\text{shore}}(\mathbf{x}_{xz}') \ge +0.16\,\text{m}$（对应调用 `!sheet.Wet(xPrime, -0.16f)`）：**中心落入水面（$d_{\text{shore}} < 0$）时因水波不吃墨判定失败并浮现涟漪提示，而紧靠岸线 $0.16\,\text{m}$ 以上的石埠码头纸框则精准吃墨显影**；共面高度容差取 $\varepsilon_y = 0.045\,\text{m}$。
- 若存在目标解锁纸框 $(\mathbf{c}_{\text{frame}}, \theta_{\text{frame}}, \chi_{\text{frame}})$，附加对齐判据 $\|\mathbf{x}_{xz}' - \mathbf{c}_{\text{frame}}\|_2 \le \delta_{\text{pos}}$（$0.38\,\text{m}$）、$|\operatorname{wrap}_\pi(\theta_{\text{ink}}' - \theta_{\text{frame}})| \le 18^\circ$ 且 $\chi_{\text{dst}} = \chi_{\text{frame}}$。

---

## 四、夜灯「双层剪纸背光戏」光学透射模型（Sandwich Cutout Transmittance Model）

### 4.1 物理结构与白天隐身 / 夜晚近距显影的双模态光路分析

审计现有工程可知：所有纸张材质均运行在 Built-in 管线单一 `ForwardBase` Pass 下（禁用 `ForwardAdd` 多点光源以保障移动端帧率），`Foldbook/Turning paper`（`Pulp.cginc`）已具备背光透射系数 `_Transmit`（默认 `0.04`）与纸纤维浮雕 `_Grain`（默认 `0.13`），且 `ExploreLights.cs` 已追踪玩家佩戴的**琥珀提灯**（`Gear.Lantern`）灯芯位置 `walker.LampPosition`。

“夹心剪纸墙（Sandwich Cutout Wall）”由三层微结构叠合而成：
1. **表层米卡纸** $\mathcal{S}_1$：厚度 $d_1$，含纸浆纤维密度起伏 $\text{fiber}(\mathbf{u}) \propto \text{\_Grain}$，单程光学厚度 $\tau_{\text{fiber}}(\mathbf{u})$；
2. **微空气夹层与镂空剪纸画** $\mathcal{S}_2$：距表层内退深度 $h_{\text{gap}}$（世界尺度等效 $0.03\text{--}0.06\,\text{m}$，产生真实立体视差），存有有向距离场镂空掩模 $d_{\text{cut}}(\mathbf{u}_{\text{inner}})$（镂空透光区 $M_{\text{cut}} \to 1$，深色剪影纸片区 $M_{\text{cut}} \to \epsilon_{\text{shadow}} \approx 0.08$）；
3. **高漫反射暖金衬底纸** $\mathcal{S}_3$（或双人舞台剧中的穿透式屏风空气背腔）：内反射率 $\rho_{\text{back}} \approx 0.85$。

```mermaid
flowchart TD
    subgraph DAY["白天 (_Evening = 0): 自然隐身"]
        D1["琥珀提灯未点亮 (I_lantern = 0)"]
        D2["强环境日光表层漫反射 L_front >> 夹层双程衰减 (< 1.5% Weber 阈值)"]
        D1 --> D3["表层仅呈现安静的普通米色卡纸纹理"]
        D2 --> D3
    end

    subgraph NIGHT["夜晚提灯走近 (_Evening -> 1, r < 3.6m): 柔和显影"]
        N1["模式 A 单人正照: 提灯暖光穿入表层 d1/mu_l -> 夹层剪纸镂空腔多次散射反射 -> 穿出表层 d1/mu_v"]
        N2["模式 B 双人背投: 同伴在屏风背面提灯 (mu_l < 0) -> 单程 Beer-Lambert 透射 + HG 前向散射锥"]
        N1 --> N3["夹层内浮现带宣纸纤维肌理与立体视差的暖琥珀剪影戏"]
        N2 --> N3
    end
```

---

### 4.2 简化 Beer-Lambert 次表面散射与视角对齐锥方程

设片元世界坐标为 $\mathbf{p}$，朝向相机的面片法线为 $\hat{\mathbf{n}} = \operatorname{sign}(\text{VFACE})\,\operatorname{normalize}(\mathbf{n})$，视线单位向量 $\hat{\mathbf{v}} = \operatorname{normalize}(\mathbf{E}_{\text{cam}} - \mathbf{p})$，琥珀提灯世界坐标与强度打包于全局向量 `_WalkerLampWorld` $= (\mathbf{L}_{\text{lantern}}^\top,\; I_{\text{lantern}})$，其中：

$$
I_{\text{lantern}}(\text{\_Evening}) = \mathbb{I}_{\text{HasLantern}} \cdot \operatorname{smoothstep}(0.20,\; 0.85,\; \text{\_Evening}) \cdot I_0
$$

（白天 `_Evening = 0` 时 $I_{\text{lantern}} \equiv 0$，着色器在第一行以单周期一致分支零开销退出，**从数学上保证白天 100% 隐身**）。

记灯距矢量 $\mathbf{d}_L = \mathbf{L}_{\text{lantern}} - \mathbf{p}$，距离 $r = \|\mathbf{d}_L\|_2$，光线单位向量 $\hat{\mathbf{l}} = \mathbf{d}_L / \max(r, 10^{-4})$，观测余弦 $\mu_v = \max(0.08, \hat{\mathbf{n}}\cdot\hat{\mathbf{v}})$，有符号入射余弦 $\tilde{\mu}_l = \hat{\mathbf{n}}\cdot\hat{\mathbf{l}} \in [-1, 1]$，$|\mu_l| = \max(0.08, |\tilde{\mu}_l|)$。

#### （1）耦合 `_Transmit` 与 `_Grain` 的纤维光学厚度 $\tau_{\text{fiber}}(\mathbf{u})$

将现有材质属性 `_Transmit` $\in (0, 1]$ 与 `Pulp.cginc` 已计算的纤维浮雕量 $\text{fiber}(\mathbf{u}) = (0.92\,\text{weave}_r + 1.45\,\text{weave}_g + 0.33\,\text{weave}_b)\cdot\text{\_Grain}$ 映射为局部纤维光学厚度：

$$
\tau_0(\text{\_Transmit}) = -\kappa_\tau \ln\!\bigl(\operatorname{clamp}(\text{\_Transmit},\; 0.02,\; 0.95)\bigr), \qquad
\tau_{\text{fiber}}(\mathbf{u}) = \max\!\Bigl(0.04,\; \tau_0(\text{\_Transmit}) + \gamma_{\text{grain}}\,\text{fiber}(\mathbf{u})\Bigr)
$$

（取 $\kappa_\tau = 0.42,\; \gamma_{\text{grain}} = 2.6$：纸浆纤维越厚密的棉絮处 $\text{fiber} > 0$，消光厚度 $\tau_{\text{fiber}}$ 越大，透射暖光中自然浮现手工云龙纸的纤维脉络！）。

单程背光透射（$\tilde{\mu}_l < 0$，双人舞台屏风背投）与正照夹腔往返次表面透射（$\tilde{\mu}_l > 0$，单人夜巡贴墙提灯）统一为连续 Beer-Lambert 衰减因子 $\mathcal{T}_{\text{BL}}$：

$$
\mathcal{T}_{\text{BL}}(\mathbf{u}, \tilde{\mu}_l, \mu_v) = \begin{cases}
\exp\!\left(-\tau_{\text{fiber}}(\mathbf{u})\left(\dfrac{0.65}{|\mu_l|} + \dfrac{0.55}{\mu_v}\right)\right), & \tilde{\mu}_l < 0 \quad (\text{背面透射}) \\[10pt]
\dfrac{\rho_{\text{back}}}{1 - \rho_{\text{cavity}}}\exp\!\left(-\tau_{\text{fiber}}(\mathbf{u})\left(\dfrac{1}{\mu_l} + \dfrac{1}{\mu_v}\right)\right), & \tilde{\mu}_l \ge 0 \quad (\text{正面穿透夹腔往返})
\end{cases}
$$

其中 $\frac{\rho_{\text{back}}}{1 - \rho_{\text{cavity}}} \approx 1.45$ 表征双层白卡纸空气夹层内的灯箱多次漫反射增益。

#### （2）切向空间视差偏移与单通道 SDF 次表面散射软边模糊

构建面片切向正交基 $(\hat{\mathbf{t}}, \hat{\mathbf{b}}, \hat{\mathbf{n}})$（对于轴对齐建筑墙面/窗格可直接由 `ddx(p.world)`、`ddy(p.world)` 或顶点切线零成本获得）。视线穿透表层散射介质投射到内层剪纸平面的**视差偏移 UV** 为：

$$
\mathbf{u}_{\text{inner}} = \mathbf{u}_{\text{cut}} - \frac{h_{\text{gap}}}{\eta_{\text{eff}}\,\mu_v}\begin{pmatrix} \hat{\mathbf{v}} \cdot \hat{\mathbf{t}} \\ \hat{\mathbf{v}} \cdot \hat{\mathbf{b}} \end{pmatrix}
$$

由于光线穿过表层米卡纸发生多重瑞利/米氏纤维散射，内层剪纸边缘在表层形成的点扩散函数（PSF）等效高斯模糊半径随斜视路径 $1/\mu_v$ 线性展宽：

$$
\sigma_{\text{blur}}(\mu_v) = \sigma_{\text{min}} + \frac{h_{\text{gap}}\tan\theta_{\text{diff}}}{\mu_v}
$$

利用单通道有向距离场（SDF）存储剪纸画 $d_{\text{cut}}(\mathbf{u}_{\text{inner}}) \in [-1, 1]$，**无需任何多采样高斯卷积核**，仅需 **1 次 `smoothstep`** 即可精确解析任意斜视角下的纸层散射柔化剪影：

$$
M_{\text{cut}}(\mathbf{u}_{\text{inner}}, \mu_v) = \operatorname{lerp}\!\Bigl(\epsilon_{\text{shadow}},\; 1.0,\; \operatorname{smoothstep}\!\bigl(-\sigma_{\text{blur}}(\mu_v),\; +\sigma_{\text{blur}}(\mu_v),\; d_{\text{cut}}(\mathbf{u}_{\text{inner}})\bigr)\Bigr)
$$

> [!NOTE]
> **零/极低采样技巧**：`Pulp.cginc` 第 101 行仅读取了 `_MainTex.rgb`，**`_MainTex.a` Alpha 通道在现有全部不透明纸材中完全闲置**！对于独立 UV 的花窗/灯箱面片，可直接将剪纸 SDF 烘焙至 `_MainTex.a` 实现**零新增纹理采样**；对于共享平铺纸纹的墙面，则通过 `#pragma shader_feature_local _SANDWICH_CUTOUT` 局部开启一张 $256 \times 256$ `R8` 单通道拼版 SDF 图集（整图仅 `64 KB` VRAM，未勾选该宏的 99% 校园材质保持 **0 条额外指令**）。

#### （3）距离—视角对齐锥函数 $C_{\text{cone}}$ 与最终片元合成

为塑造“提灯凑近到合适距离与正面角度时，墙内剪影才温柔浮现；离远或斜睨时重归白纸”的探索仪式感，定义距离衰减与双余弦对齐锥乘积：

$$
A_{\text{dist}}(r) = \frac{\operatorname{smoothstep}(R_{\max},\; R_{\text{near}},\; r)^2}{1 + k_r r^2}, \qquad (R_{\max} = 3.6\,\text{m},\; R_{\text{near}} = 0.95\,\text{m},\; k_r = 0.42\,\text{m}^{-2})
$$

$$
C_{\text{cone}}(\hat{\mathbf{n}}, \hat{\mathbf{v}}, \hat{\mathbf{l}}) = \underbrace{\operatorname{smoothstep}(\cos 62^\circ,\; \cos 22^\circ,\; \mu_v)}_{\text{观察者正视锥}} \cdot \begin{cases}
\dfrac{1 - g_f^2}{\bigl(1 + g_f^2 + 2g_f(\hat{\mathbf{l}}\cdot\hat{\mathbf{v}})\bigr)^{3/2}}, & \tilde{\mu}_l < 0 \;\;(g_f = 0.55) \\[10pt]
\operatorname{smoothstep}(\cos 68^\circ,\; \cos 25^\circ,\; \mu_l)\cdot\bigl(0.42 + 0.58\max(0, \hat{\mathbf{l}}\cdot\hat{\mathbf{v}})^3\bigr), & \tilde{\mu}_l \ge 0
\end{cases}
$$

最终叠加至 `Pulp.cginc` 片元颜色 `rgb`（位于第 185 行软高光肩部压缩 `shoulder = max(rgb - .9, 0)` **之前**，自动享受胶片级防过曝柔化！）的琥珀剪纸透射辐射亮度 $\Delta\mathbf{L}_{\text{sandwich}}$ 为：

$$
\Delta\mathbf{L}_{\text{sandwich}} = \frac{I_{\text{lantern}}(\text{\_Evening})}{1 + \beta_W Y_{\text{amb}}} \cdot \mathbf{c}_{\text{amber}} \cdot A_{\text{dist}}(r) \cdot C_{\text{cone}}(\hat{\mathbf{n}}, \hat{\mathbf{v}}, \hat{\mathbf{l}}) \cdot \mathcal{T}_{\text{BL}}(\mathbf{u}, \tilde{\mu}_l, \mu_v) \cdot M_{\text{cut}}(\mathbf{u}_{\text{inner}}, \mu_v)
$$

其中琥珀色温 $\mathbf{c}_{\text{amber}} = (1.00,\; 0.58,\; 0.16)^\top$（与 `ExploreWalkerLight.cginc` 第 19 行 `half3(1, .54, .135)` 色调无缝统一），环境明度抑制项 $Y_{\text{amb}} = \mathbf{L}_{\text{base}} \cdot (0.234, 0.610, 0.156)^\top$ 确保即使在夜间强路灯直射处也不会生硬死白。

---

## 五、纸张微潮与连廊/食堂蒸汽烘干动力学（Paper Moisture & Shelter Drying ODE）

### 5.1 纸翼含水度一阶常微分方程、连廊庇护掩码与食堂蒸汽羽流场

定义玩家纸衣与折纸载具（千纸鹤 `ExploreRide.Crane` / 航空信纸飞机 `ExploreRide.Plane`）的归一化含水度状态标量 $w(t) \in [0, 1]$（$w = 0$ 为清脆干爽态，$w \to 1$ 为微潮柔和上限）。

#### （1）多源建筑庇护空间掩码 $\mathbb{I}_{\text{shelter}}(\mathbf{x}, \mathbf{s}_{\text{tab}}) \in [0, 1]$

整合现有代码中的三类室内/廊下空间判定，并与第一章**抽拉纸条遮阳棚**动态耦合：
1. **室内门厅与场馆** $S_{\text{room}}(\mathbf{x})$：直接复用 `ExploreAirspace.Sheltered(x)`（`CampusSheet.Room(x, 0.26f) != null` 或 `site.RoomWeight(x) > 0.65f`）及 `Campus.InArena`；
2. **架空连廊与岭南骑楼多边形集** $\{\mathcal{Q}_m\}_{m=1}^{M_{\text{arc}}}$（涵盖 `CampusSheet.UnderDeck(x)`、西外长安 A–I 教学楼连廊、广工/华工骑楼廊道）：设第 $m$ 段廊道的水平有向边界距离为 $d_{\mathcal{Q}_m}(\mathbf{x}_{xz})$（内部为负），顶棚净高为 $y_{\text{soffit},m}$，考虑檐口斜雨内飘过渡带 $\delta_{\text{eave}} = 0.32\,\text{m}$：
   $$
   S_{\text{arcade}, m}(\mathbf{x}) = \mathbb{I}\!\bigl[y \le y_{\text{soffit},m}\bigr] \cdot \operatorname{smoothstep}\!\bigl(0,\; \delta_{\text{eave}},\; -d_{\mathcal{Q}_m}(\mathbf{x}_{xz})\bigr)
   $$
3. **抽拉纸条动态遮阳棚** $S_{\text{awning}, j, k}(\mathbf{x}) \cdot g_k(s_j)$：玩家拉出连廊纸拉条 $s_j \in [0, 1]$ 时，第 $k$ 跨折纸遮阳棚随传递函数 $g_k(s_j)$ 实时撑开新的避雨投影区。

合成总庇护度：

$$
\mathbb{I}_{\text{shelter}}(\mathbf{x}, \mathbf{s}_{\text{tab}}) = 1 - \bigl(1 - S_{\text{room}}(\mathbf{x})\bigr)\prod_{m=1}^{M_{\text{arc}}}\bigl(1 - S_{\text{arcade}, m}(\mathbf{x})\bigr)\prod_{j,k}\bigl(1 - g_k(s_j)\,S_{\text{awning}, j, k}(\mathbf{x})\bigr) \in [0, 1]
$$

#### （2）食堂窗口暖白蒸汽热羽流场 $Q_{\text{steam}}(\mathbf{x})$

对接 `ExploreLivingDining.cs` 第 77 行 `ServingHatch`（蒸笼包子与热汤窗口，高度 $y_j^{\text{hatch}} \approx 0.85\text{--}1.32\,\text{m}$，朝外法向 $\hat{\mathbf{f}}_j$），将每个食堂出餐窗建模为浮力抬升的各向异性高斯热羽流（核心位于窗外 $\mathbf{c}_j = \mathbf{x}_j^{\text{hatch}} + 0.55\hat{\mathbf{f}}_j$）：

$$
r_{\perp, j}^2(\mathbf{x}) = \bigl\|\mathbf{x}_{xz} - \mathbf{c}_{j,xz}\bigr\|_2^2, \qquad \Delta y_j = y - y_j^{\text{hatch}}, \qquad \sigma_r(\Delta y_j) = \sigma_{r,0} + \alpha_p\max(0, \Delta y_j)
$$

$$
Q_{\text{steam}}(\mathbf{x}) = k_{\text{steam}} \sum_{j \in \mathcal{H}_{\text{steam}}} \exp\!\left(-\frac{r_{\perp, j}^2(\mathbf{x})}{2\sigma_r(\Delta y_j)^2}\right)\exp\!\left(-\frac{(\Delta y_j - 0.35)^2}{2\sigma_y^2}\right)
$$

取参数 $\sigma_{r,0} = 1.45\,\text{m},\; \alpha_p = 0.28,\; \sigma_y = 1.10\,\text{m}$，峰值烘干速率常数 **$k_{\text{steam}} = 1.15\,\text{s}^{-1}$**。

#### （3）一阶含水度常微分方程与无条件稳定指数积分器

由 `_WalkWeather` 读取天气降水强度 $W_{\text{rain}}, W_{\text{snow}} \in [0, 1]$ 及薄雾指示量 $W_{\text{mist}} \in [0, 1]$，定义露天受潮输入率 $\Lambda_{\text{in}}(\mathbf{x}, t)$ 与综合烘干输出率 $\Lambda_{\text{out}}(\mathbf{x}, t)$：

$$
\Lambda_{\text{in}}(\mathbf{x}, t) = \bigl(k_{\text{rain}} W_{\text{rain}} + k_{\text{snow}} W_{\text{snow}} + k_{\text{mist}} W_{\text{mist}}\bigr)\cdot\bigl(1 + \alpha_{\text{air}}\mathbb{I}_{\text{Airborne}}\bigr)\cdot\bigl(1 - \mathbb{I}_{\text{shelter}}(\mathbf{x})\bigr)
$$

$$
\Lambda_{\text{out}}(\mathbf{x}, t) = k_{\text{dry},0}\Bigl(1 - 0.65\,W_{\text{rain}}\bigl(1 - \mathbb{I}_{\text{shelter}}(\mathbf{x})\bigr)\Bigr) + k_{\text{shelter}}\,\mathbb{I}_{\text{shelter}}(\mathbf{x}) + Q_{\text{steam}}(\mathbf{x})
$$

含水度 $w(t)$ 演化满足一阶线性非齐次常微分方程：

$$
\frac{dw(t)}{dt} = \Lambda_{\text{in}}\bigl(\mathbf{x}(t), t\bigr)\,\bigl(1 - w(t)\bigr) - \Lambda_{\text{out}}\bigl(\mathbf{x}(t), t\bigr)\,w(t)
$$

- **标定时间常数与体感验证**：
  - 取 $k_{\text{rain}} = 0.022\,\text{s}^{-1}$，$k_{\text{snow}} = 0.012\,\text{s}^{-1}$，$k_{\text{mist}} = 0.003\,\text{s}^{-1}$，$\alpha_{\text{air}} = 0.45$，$k_{\text{dry},0} = 0.015\,\text{s}^{-1}$，$k_{\text{shelter}} = 0.28\,\text{s}^{-1}$，$k_{\text{steam}} = 1.15\,\text{s}^{-1}$：
  - **雨天露天高空持续盘旋**：$\Lambda_{\text{in}} \approx 0.0319\,\text{s}^{-1}$，$\Lambda_{\text{out}} \approx 0.00525\,\text{s}^{-1}$，特征吸湿时间 $\tau_{\text{wet}} \approx 27\,\text{s}$，稳态上限 $w_{\text{eq}}^{\text{rain}} = \frac{\Lambda_{\text{in}}}{\Lambda_{\text{in}}+\Lambda_{\text{out}}} \approx 0.859 < 1$（飞满半分钟后纸翼边缘才悠然泛起一圈微潮水渍）；
  - **钻入架空连廊/骑楼漫步**：$\Lambda_{\text{in}} = 0$，$\Lambda_{\text{out}} = 0.015 + 0.28 = 0.295\,\text{s}^{-1}$，约 $8\text{--}10\,\text{s}$ 顺廊步行自然阴干；
  - **凑近食堂蒸汽窗口**：$\Lambda_{\text{out}} \approx 0.295 + 1.15 = 1.445\,\text{s}^{-1}$，驻足 **$3.0\,\text{s}$** 后残余含水度 $w(3) = w_0 e^{-1.445 \times 3} = 0.0131\,w_0$（**$3$ 秒内消散 $> 98.6\%$ 水渍**，触发纸衣“轻轻一抖”回复清脆折痕动画！）。
- **帧率无关精确指数更新步（Exact Exponential Step）**：  
  对任意帧步长 $\Delta t > 0$，令 $\Lambda_\Sigma = \Lambda_{\text{in}} + \Lambda_{\text{out}} > 0$，$w_{\text{eq}} = \Lambda_{\text{in}} / \Lambda_\Sigma \in [0, 1)$，C# 端单行更新：
  $$
  w(t + \Delta t) = w_{\text{eq}} + \bigl(w(t) - w_{\text{eq}}\bigr)\exp(-\Lambda_\Sigma \Delta t)
  $$
  因 $w(0) \in [0, 1]$ 且 $w_{\text{eq}} \in [0, 1)$，凸组合性质无条件保证 $\forall t \ge 0,\; w(t) \in [0, 1)$，绝无大步长数值爆炸。

---

### 5.2 气动参数与纸边水渍着色器的平滑映射及「零坠毁死锁」严格证明

#### （1）纸鹤 / 纸飞机气动响应曲线（紧扣 `PassageTuning.json` 实机基准）

采用 $C^1$ 平滑 Hermite 缓动核 $H_3(w) = w^2(3 - 2w)$（在初淋小雨 $w < 0.25$ 时 $H_3(w) < 0.156$，近乎零干扰；仅在久淋微潮 $w > 0.5$ 后温和显现）：

1. **有效升阻比 $(L/D)(w)$**：
   $$
   \left(\frac{L}{D}\right)(w) = \left(\frac{L}{D}\right)_0 \frac{1 - \alpha_L H_3(w)}{1 + \alpha_D H_3(w)}, \qquad (\alpha_L = 0.22,\; \alpha_D = 0.28 \implies \min_{w \in [0,1]} \frac{(L/D)(w)}{(L/D)_0} = 0.609)
   $$
2. **最大主动爬升率 $\dot{y}_{\max}(w)$ 与松手微沉率 $v_{\text{sink}}(w)$**（基准 `Plan.riser` $= 14.0\,\text{m/s}$）：
   $$
   \dot{y}_{\max}(w) = \text{Plan.riser}\cdot\bigl(1 - 0.40\,H_3(w)\bigr) \in [8.40,\; 14.0]\,\text{m/s}
   $$
   $$
   v_{\text{sink}}(w) = v_{\text{sink},\max}\cdot\operatorname{smoothstep}(0.42,\; 0.90,\; w) \in [0,\; 0.85]\,\text{m/s} \qquad (v_{\text{sink},\max} = 0.85\,\text{m/s})
   $$
3. **巡航速度 $v_{\max}(w)$ 与翼尖微垂姿态角 $\Delta\theta_{\text{droop}}(w)$**（基准纸鹤 `6.3 m/s`，纸飞机 `18.5 m/s`）：
   $$
   v_{\max, \text{mode}}(w) = \text{Plan.speed}[\text{mode}]\cdot\bigl(1 - 0.18\,H_3(w)\bigr), \qquad
   \Delta\theta_{\text{droop}}(w) = -8.5^\circ\,H_3(w)
   $$

#### （2）纸翼边缘毛细水渍着色器映射（零额外贴图）

湿润纸张因水（折射率 $1.33$）填充纤维空气隙（纤维素折射率 $1.53$），界面内散射减弱，表现为**纸色深一度且微透光**，并在毛细浸润前沿留下一道极细的水渍晕线（Tide-line）。对载具/纸衣网格，在构建期（`ExploreCarriers.Card`）将顶点到裁切外缘的归一化边距 $d_{\text{edge}} \in [0, 1]$ 写入 `v.texcoord.y`，片元阶段复用 `_MainTex.r`（`weave.r`）制造不规则毛细洇染前沿：

$$
r_{\text{wick}}(w, \mathbf{u}) = 0.38\,H_3(w) + 0.09\,w\,\text{weave}_r(\mathbf{u}), \qquad
m_{\text{stain}}(\mathbf{u}, w) = \operatorname{smoothstep}\!\bigl(r_{\text{wick}} + 0.06,\; r_{\text{wick}} - 0.06,\; d_{\text{edge}}\bigr)\cdot w
$$

$$
\mathbf{c}_{\text{pigment}}' = \mathbf{c}_{\text{pigment}} \odot \operatorname{lerp}\!\Bigl(\mathbf{1},\; (0.77,\; 0.80,\; 0.86)^\top,\; m_{\text{stain}}\Bigr) \cdot \Bigl(1 - 0.09\,w \cdot 4m_{\text{stain}}(1 - m_{\text{stain}})\Bigr)
$$

$$
\text{\_Transmit}' = \min\!\bigl(1,\; \text{\_Transmit} + 0.22\,m_{\text{stain}}\bigr), \qquad
\text{\_Roughness}' = \operatorname{lerp}(\text{\_Roughness},\; 0.45,\; m_{\text{stain}})
$$

#### （3）无坠毁与无死锁状态的严格形式化证明

> [!IMPORTANT]
> **定理 5.1（微潮飞行状态空间的零坠毁与零死锁不变性定理）**  
> 在上述气动映射与 `ExploreVoyage` 状态机耦合下，对任意校区地图 $\Omega_{\text{campus}}$、任意天气序列及任意初始状态 $(\mathbf{p}_0, w_0) \in \Omega_{\text{air}} \times [0, 1]$，系统不存在坠水、撞顶坠毁或无法脱困的死锁状态。  
> **严格证明**：
> 1. **净爬升裕度一致严格正定（无高度失速）**：对一切 $w \in [0, 1]$，当玩家按下爬升键（`lift = +1`）时，净垂直速度满足：
>    $$
>    \dot{y}_{\text{net}}^+(w) = \dot{y}_{\max}(w) - v_{\text{sink}}(w) \ge 8.40 - 0.85 = 7.55\,\text{m/s} > 0
>    $$
>    因此从最低起飞高度到达全图最高空域上限 `Plan.ceiling = 64 m` 所需时间恒不超过 $\frac{64}{7.55} \approx 8.48\,\text{s}$，任何晴天可越过的建筑天际线在暴雨满潮（$w = 1$）下依然 $100\%$ 可越过。
> 2. **硬净空悬浮气垫不变量（无被动迫降落水/卡屋顶）**：在 `ExploreVoyage.Sail()` 高度积分中，仅对**玩家主动下降输入**（`lift < 0`）保持原有触底转降落逻辑；对微潮松手缓降项 $v_{\text{sink}}(w)$（`lift == 0`），其下界被钳制在净空气垫高度 $y_{\text{cushion}}(\mathbf{p}, \psi)$ 之上：
>    $$
>    y_{\text{cushion}}(\mathbf{p}, \psi) = \text{sky.Highest}(\mathbf{p}, \psi, \text{Mode}) + \text{Plan.nearHeight} + 0.30\,\text{m} \quad (\text{nearHeight} = 1.12\,\text{m})
>    $$
>    故即使玩家在湖心上空或不可落脚的斜屋顶正上方松开键盘任由大雨淋湿至 $w \to w_{\text{eq}}^{\text{rain}}$，纸鹤/纸飞机也只会温柔滑翔至距水面/屋脊 $1.42\,\text{m}$ 的安全气垫高度平稳盘旋，**绝不会在非陆地区域触发非自愿迫降**。
> 3. **降落算子干地可达性闭环**：当玩家主动收起载具（或按 `lift < 0` 着陆）时，`ExploreVoyage.Approach()` 调用 `ExploreAirspace.Nearest(Position, out destination, ...)` 在半径 `Plan.cruise = 36 m` 内进行极坐标干地网格搜索（排斥所有 `Wet(p)` 水域与障碍），若当前正处宽阔湖心无邻近岸线则仅给出温和提示 `words.sheltered` 而保持平稳飞行，而巡航速度下界 $v_{\max}(w) \ge 0.82\,v_0 \ge 5.16\,\text{m/s}$ 保证玩家随时可在数秒内飞抵岸边安全收翼。
> 4. **读档恢复兼容性**：$w(t)$ 不改变 `ExploreVoyage.Resume()` 的空间包络判据 $y \ge \text{Highest} + 1.12\,\text{m}$，存档恢复后零异常回退。证毕。$\blacksquare$

---

## 六、C# / Shader 参数对照总表与性能开销证明

### 6.1 C# 宿主结构与 HLSL 着色器参数精确对照表

| 模块 | C# 宿主类 / 字段建议（遵循纯英文标识符规范） | HLSL 变量名（`Pulp.cginc` / `TurnPaper.cginc`） | 类型与分量语义 | 更新频率与绑定层级 | 合批 / Instancing 影响 |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **抽拉纸条连杆** | `PopUpPullTab.NormalizedStroke` ($s$), `Velocity` ($\dot{s}$), `BoneBurnish` ($b_{\text{bone}}$) | 驱动骨骼 `Transform` 链（无需新增 Shader 变量） | C# 标量 `float` $\in [0,1]$，驱动关节矩阵 | 仅活动拉条交互或欠阻尼收敛期内每帧更新；稳态休眠 `0` 开销 | 不触碰 `Material`，保持 GPU Instancing |
| **节气纸转盘** | `SeasonalVolvelle.CenterRadius` | `_VolvelleCenter` | `float4(x0, z0, R, ridgeAmp)`（$R=0$ 全局关闭） | 全局 `Shader.SetGlobalVector`（每帧 1 次） | **零破坏**：100% 保持 `Paper.Merge` 静态合批与 Instancing |
| **节气纸转盘** | `SeasonalVolvelle.SectorTrig` | `_VolvelleAngles` | `float4(cosMid, sinMid, cosBeta, sinBeta)` | 全局 `Shader.SetGlobalVector`（CPU 预计算 `sincos`） | **零破坏** |
| **节气纸转盘** | `SeasonalVolvelle.LeadAndSeason` | `_VolvelleLead`, `_VolvelleSeason` | `float4(cosLead, sinLead, edgeWidth, inv2Sigma2)`, `half4(spr, sum, aut, win)` | 全局 `Shader.SetGlobalVector` | **零破坏**（配合共享材质 `_StockKind` 消除旧草坪 MPB） |
| **页角折坡拓印** | `CornerFoldSheet.CreaseAnchor`, `CreaseAxis`, `FoldAngle`, `InkMoisture` | 折页子网格骨骼旋转 `Quaternion.AngleAxis`；印迹贴花 `_RubbingInk` | C# `Matrix4x4` / 单个印迹贴花 Quad `half4(r,g,b, I_rub)` | 折页动作期更新旋转；印迹完成后固化为静态贴花 Quad | 仅 1 个印迹 Quad 使用独立 `MaterialPropertyBlock` |
| **双层剪纸背光** | `ExploreLights.RefreshLantern()` 扩展世界坐标导出 | `_WalkerLampWorld` | `float4(wickX, wickY, wickZ, eveningIntensity)` | 全局 `Shader.SetGlobalVector`（每帧与 `_WalkerLampEye` 同步） | **零破坏** |
| **双层剪纸背光** | 夹心花窗/灯箱共享材质开关与参数 | `_SANDWICH_CUTOUT` (宏), `_CutoutGap` | `half4(h_gap, sigmaMin, invEta, shadowFloor)`；SDF 存于 `_MainTex.a` 或 `_CutoutSDF` | 静态材质常量（仅花窗/灯箱材质勾选该局部变体宏） | 同材质灯箱可静态合批；99% 普通纸材 0 变体膨胀 |
| **纸翼微潮烘干** | `PaperMoisture.Level` ($w$), `ShakePhase` | `_PaperMoisture` | `half4(w, H3_w, wickScale, shakeTime)` | 载具/纸衣共享材质或全局 `Shader.SetGlobalVector` | 仅作用于玩家自身纸衣与当前载具网格（0 场景开销） |

---

### 6.2 Built-in ForwardBase 渲染管线与移动端性能开销严格证明

以 `Paper.cs` 第 15 行定义的**最低移动端硬件基线**（内存 `< 3.5 GB` 移动设备 / WebGL 2.0 集显浏览器，`RenderingPath.Forward`，禁用 HDR，目标 `30–60 FPS`）进行定量预算审计：

1. **Pass 数量与 Draw Call 增量证明（$\Delta \text{Pass} = 0,\; \Delta \text{DrawCall} \le 2$）**
   - 全部五套视觉效果**100% 驻留于既有单通道 `ForwardBase` Pass**（严禁开启 `ForwardAdd` 逐像素点光源 Pass，避免场景几何体被多光源重复提交 $N_{\text{light}}$ 次）。
   - 节气纸转盘通过将四季底色矩阵下沉至共享材质 `_StockKind` + 全局 Uniform，不仅**新增 `0` 个 Draw Call**，反而能把现有 `ExploreSeasons` 中因 `MaterialPropertyBlock` 被打断合批的街道与绿化带重新纳入静态合批！
   - 对折拓印仅在盖印处生成 `1` 个静态朱砂贴花 Quad（`2` 三角形）；双层剪纸墙与建筑本体共享 `ForwardBase` 队列。

2. **纹理带宽与显存增量证明（$\Delta \text{VRAM} \le 64\,\text{KB}$，常规地表 $\Delta \text{TexTap} = 0$）**
   - **节气纸转盘**：复用 `Pulp.cginc` 第 101 行已读取寄存器的 `weave.b`，新增纹理采样次数 $= \mathbf{0}$，新增显存 $= \mathbf{0\,\text{B}}$。
   - **纸翼微潮水渍**：复用同一寄存器的 `weave.r` 与顶点 UV 边距，新增纹理采样次数 $= \mathbf{0}$，新增显存 $= \mathbf{0\,\text{B}}$。
   - **双层剪纸背光戏**：优先复用闲置通道 `_MainTex.a`（新增采样 $= \mathbf{0}$）；即使采用独立拼版 SDF 图集（$256 \times 256$ 单通道 `R8` 未压缩或 `BC4/EAC_R` 压缩），显存占用仅 **$16\text{--}64\,\text{KB}$**，且仅在夜晚（`_WalkerLampWorld.w > 0`）且片元属于花窗子网格（占屏幕像素面积 $< 2\%$）时触发 `1` 次 `R8` 采样，全屏等效带宽增量 $< 0.02\,\text{tap/pixel}$。

3. **GPU ALU 指令周期上界估算（SM 3.0 / Mali Valhall / Apple GPU）**
   - **未激活态（无转盘校区 / 白天无提灯）**：`_VolvelleCenter.w <= 0` 与 `_WalkerLampWorld.w <= 0` 均为全屏幕 **100% Warp/Wavefront 一致的 Uniform 动态分支（Uniform Branching）**，现代移动 GPU 标量单元仅耗时 **$1\text{--}2$ Cycles** 即整块跳过。
   - **激活态峰值开销**：
     - 节气纸转盘：CPU 已完成全部 `sincos`，顶点阶段仅 `1` 次 `length` + `1` 次 `exp` + `8` 次 MAD（约 `12` ALU Cycles）；片元阶段精确扇形 SDF 仅 `2` 次 `length` + `7` 次 MAD + `1` 次 `smoothstep`（约 `14` ALU Cycles），无任何超越三角函数。
     - 双层剪纸背光（仅 $< 2\%$ 屏幕像素执行）：`1` 次 `exp` + `3` 次 `smoothstep` + 点积归一化（约 `22` ALU Cycles）。
     - 在 $1920 \times 1080$ @ $60\,\text{FPS}$ 下，全屏片元新增算力负载 $< 0.035\,\text{GFLOPS}$，不足主流手机与核显预算的 **$0.4\%$**。

4. **CPU 物理与几何判定复杂度证明（$< 4\,\mu\text{s/frame}$，Zero-GC）**
   - 抽拉纸条二阶 ODE 与 $K \le 24$ 级联 `SmoothStep` 评估：固定数组循环，$\le 150$ 次浮点运算（$< 0.5\,\mu\text{s}$）；
   - 含水度精确指数步 + 连廊多边形点内判定（仅对玩家当前单一坐标 $\mathbf{x}(t)$ 查询包围盒过滤后的 $1\text{--}3$ 个邻近廊道多边形与食堂窗口距离平方）：$\le 80$ 次浮点运算（$< 0.4\,\mu\text{s}$）；
   - 对折拓印岸线合法性算子 $\mathcal{V}_{\text{rub}}$：**仅在玩家松手扣合压实的离散事件帧触发一次**，复用现有 `CampusSheet.Outline.Contains`，运行期常驻开销为 **$0$**；全程零堆内存分配（Zero GC Allocation）。
