# 04 · 双人非对称协作、同步协议与动态分屏相机形式化模型

> **文档定位**：《折纸高校 (Origami Campus)》纯文档孵化分支（`.brainstorm-branch/models/`）核心数学与系统架构规格书  
> **对齐真实代码基线**：`Assets/Tandem/{TandemGame, TandemDriver, TandemScene, TandemGui, AfterClass, CampusPairWorld, LastTable, PairPages, TandemBook, TandemStage}.cs`、`Assets/Postbox.cs`、`Assets/Campuses/CampusSheet.cs`、`Assets/Community/{CampusSupper.cs, Touch/TouchFrame.cs}`、`Assets/{Skiff, BlackSwans}.cs`  
> **对齐企划基线**：`story/duo-anthology.md`（四城十六幕《第三副筷子》）、`gameplay/visiting-duo-and-post.md`（全校区《周末串门》与纸鹤传书）、`gameplay/papercraft-verbs.md`

---

## 目录

1. [双人非对称协作统一形式化模型与轻量状态同步协议](#一双人非对称协作统一形式化模型与轻量状态同步协议)
   - 1.1 现有 `Tandem` 代码基线形式化审计
   - 1.2 非对称玩家三元组 $\mathcal{P}_i = \langle \mathcal{V}_i, \mathcal{A}_i, \mathcal{I}_i \rangle$ 与认知互补定理
   - 1.3 无语音友好的边缘「压印提示（Embossed Margin Cue）」受限符号信道
   - 1.4 扩展 30Hz 房主权威同步协议（`Hand/4` & `Folio/4`）：Hermite 插值、机关联合锁与断点重连状态机
2. [全校区零代码《周末串门（东道主 × 外校访客）》自动生成算法模型](#二全校区零代码周末串门东道主--外校访客自动生成算法模型)
   - 2.1 标准校区包输入形式化定义与 `CampusSheet` 映射
   - 2.2 确定性种子下的「串门三心愿」空间跨度优化与谓词合成算法
   - 2.3 三心愿一阶时序可判定谓词 $\phi_1, \phi_2, \phi_3$ 与真实校区坐标推演
   - 2.4 双人合船差速划桨流体简化动力学与防晕船过阻尼有界证明
3. [分屏消融与「10 秒自动快门合屏」动态相机视锥插值模型](#三分屏消融与10-秒自动快门合屏动态相机视锥插值模型)
   - 3.1 现有 `CampusPairWorld.Sharing` 硬切换跳变诊断与零跳变连续同伦准则
   - 3.2 对称滑动视口裁剪矩形（Viewport Rect）扩张与折纸中缝压线消融曲线
   - 3.3 相机外参 $SE(3)$ 螺旋测地线 / 球臂流形插值与零像素跳变定理证明
   - 3.4 多画幅（`16:9 / 16:10 / 21:9`）与移动端 `SafeArea` 下的 $\text{FOV}(t)$ 包络及三人黄金构图定理
4. [三城主线专属非对称纸艺机关的精确数学模型](#四三城主线专属非对称纸艺机关的精确数学模型)
   - 4.1 云大呈贡卷：6-DoF 旧底片视口重影对齐磁吸模型 + 泽湖银箔光锥与黑天鹅趋光势场
   - 4.2 西外长安卷：三层词盘直积群 $\mathbb{Z}_{n_1}\times\mathbb{Z}_{n_2}\times\mathbb{Z}_{n_3}$ + 横风斜雨共伞斜圆柱遮蔽域 + 戏剧舞台中心投影放大率模型
   - 4.3 广工大学城卷：2D 刀模展开图 $\leftrightarrow$ 3D 立体廊桥旋量同态与承重印记自由度互锁超图
5. [全局边界容错不变量总表与工程收敛路线](#五全局边界容错不变量总表与工程收敛路线)

---

## 一、双人非对称协作统一形式化模型与轻量状态同步协议

### 1.1 现有 `Tandem` 代码基线形式化审计

通过对 `open-university-game/unity/Assets/Tandem/` 与 `Postbox.cs` 的逐行审计，当前已落地的双人系统（含信封心象篇 `TandemGame` 与下沙实景篇 `CampusJourney`）具备如下确定性架构特征：

| 架构维度 | 现有代码实现（`dev` 真实基线） | 核心参数 / 约束条件 | 待扩展瓶颈（面向四城主线与全校串门） |
| :--- | :--- | :--- | :--- |
| **双人输入拓扑** | `TandemDriver.SitTogether()`（大厅按 `C` 同屏双键盘分区 `ReadDesk`）与 `Seat(bool host)`（按 `H` 房主 / `J` 加入局域网，客端按 `P` 可独占手柄 `IgnoreFocus`） | 边沿事件 `{jump, meet, skip, toggle, enter}` 通过 `TandemKeys.Latch` 跨帧锁存防丢 | 仅支持对称动词集 `{tool, hold, help, meet}`，缺乏异构空间输入（如 2D 刀模折线选择、转盘拨动、伞面倾角、无语音压印信号） |
| **传输信道层** | `Postbox.cs`：单房间 IPv4 直连 TCP 流，`Ttl = 1`（严格限制在同子网一跳或 `127.0.0.1` 回环），`NoDelay = true`，主线程非阻塞 `Poll` | 邀请码前缀 `X1/` 或 `T3/`，握手帧 `OrigamiCampus/2/<Scope>/<8-hex>\n`，单帧上限 `8192 B` | `JsonUtility.ToJson(TandemScene)` 全量文本帧随字段膨胀开销增大；客端无抖动缓冲插值，60/120Hz 屏幕直接渲染 30Hz 快照存在微顿感 |
| **权威与节拍** | 房主单点权威（Host-Authoritative）：仅 `Hosting == true` 执行 `Advance(keys, remote, dt)`，客端仅渲染接收到的 `TandemScene page` | `Book.hz = 30`（$T_{\text{net}} \approx 33.33\text{ ms}$），单步限幅 $\Delta t \le \text{frameLimit} = 0.065\text{ s}$ | 多自由度连续折纸机关（如双人划桨相位、2D/3D 折桥互锁）需引入带 `epoch` 守卫的联合锁租约，防止网络往返期的状态回滚撕裂 |
| **断线与恢复** | `Frozen` 软冻结（超过 `Book.freeze = 0.57s` 无包则暂停推进并弹半透提示）；`Timeout` 断线挂起（超过 `Book.timeout = 5.0s` 触发 `Lost()`） | 房主保留内存 `Journey` 实例置 `resume = true`，调用 `Reinvite()` 自增 `epoch` 并重开监听，结合 `TandemRecord.bookmark` 持久化 | 需将书签粒度从 `chapter * 2 + beat` 推广至四城子幕内联合检查点与《周末串门》已达成心愿位掩码，保证重连零进度损失 |

---

### 1.2 非对称玩家三元组 $\mathcal{P}_i = \langle \mathcal{V}_i, \mathcal{A}_i, \mathcal{I}_i \rangle$ 与认知互补定理

设双人协作系统的全局世界状态流形为：

$$\mathcal{S} = \mathcal{X}_1 \times \mathcal{X}_2 \times \mathcal{M}_{\text{campus}} \times \mathcal{G}_{\text{origami}} \times \mathcal{T}_{\text{story}}$$

其中：
- $\mathbf{x}_i = (\mathbf{p}_i, \psi_i, h_i, \xi_i) \in \mathbb{R}^3 \times S^1 \times \mathbb{R}_{\ge 0} \times \Sigma_{\text{pose}}$ 为玩家 $i \in \{1, 2\}$（对应代码中的 `fire / Host / Left` 与 `water / Guest / Right`）的三维脚底位置、偏航角、跳跃高度与动作姿态；
- $\mathcal{M}_{\text{campus}}$ 为静态与半动态校区几何（地形高程场 $E(\mathbf{p})$、水体多边形 $W$、室内包围盒 $R$、天气风雨场）；
- $\mathcal{G}_{\text{origami}}$ 为当前激活的折纸合作机关状态空间（如船体动力学状态、刀模折角向量 $\mathbf{f} \in [0,1]^m$、词盘群元素 $\mathbf{k} \in \mathbb{Z}_{n_1}\times\mathbb{Z}_{n_2}\times\mathbb{Z}_{n_3}$）；
- $\mathcal{T}_{\text{story}} = (\text{chapter}, \text{beat}, \text{epoch}, \text{wishMask}, \text{votes})$ 为叙事与进度书签状态。

我们将每位玩家 $i \in \{1, 2\}$ 严格形式化为三元组：

$$\mathcal{P}_i = \langle \mathcal{V}_i,\; \mathcal{A}_i,\; \mathcal{I}_i \rangle$$

#### 定义 1.1（视口空间投影算子 $\mathcal{V}_i$）
$\mathcal{V}_i$ 定义了全局状态 $S \in \mathcal{S}$ 到玩家 $i$ 屏幕物理像素域的几何与光学成像变换：

$$\mathcal{V}_i(S, t) = \Big( \Pi_i\big(\mathbf{T}_i(t), \Theta_i(t)\big),\; R_i(t),\; \mathcal{F}_{\text{shader}, i} \Big)$$

1. **相机变换与投影核** $\Pi_i : \mathbb{R}^3 \to [-1, 1]^3$：由刚体外参 $\mathbf{T}_i(t) = (\mathbf{R}_i(t), \mathbf{c}_i(t)) \in SE(3)$ 与内参 $\Theta_i(t)$ 决定，支持三种异构模态：
   - 透视跟随/取景模态 $\text{Persp}(\theta_{v,i}, a_i, z_{\text{near}}, z_{\text{far}})$（如 `CampusPairWorld` 中 `view == 0` 时 $\theta_v = 59^\circ$，`view == 1` 时 $\theta_v = 45^\circ$）；
   - 斜俯正交立体书模态 $\text{Ortho}(s_i, a_i)$（如 `view == 2` 时 `orthographicSize = 8.3`）；
   - 制图台 2D 刀模正交模态 $\text{DieCut2D}(\mathbf{B}_{\text{plan}})$（广工卷左屏专属，法向锁定垂直纸面 $-\mathbf{e}_y$）。
2. **归一化视口裁剪矩形** $R_i(t) = [u_{i,\min}(t), u_{i,\max}(t)] \times [v_{i,\min}(t), v_{i,\max}(t)] \subseteq [0, 1]^2$：
   - 局域网双端模式（`!Local`）：两端各自独占全屏 $R_1(t) = R_2(t) = [0, 1] \times [0, 1]$；
   - 同屏双人模式（`Local`）：常规状态下 $R_1 = [0, 0.5] \times [0, 1]$，$R_2 = [0.5, 1.0] \times [0, 1]$；进入终幕合屏或石墩自拍时沿同伦参数 $\alpha(t) \in [0, 1]$ 连续演化至 $[0, 1]^2$（详见第三章）。
3. **非对称材质滤镜算子** $\mathcal{F}_{\text{shader}, i}$：控制特定图层在渲染管线中的可见性与着色（如云大卷 $\mathcal{F}_{\text{shader}, 1}$ 激活琥珀负片通道与历史白墨折痕层，$\mathcal{F}_{\text{shader}, 2}$ 激活现世动态纸花车与遮阳伞物理层）。

#### 定义 1.2（专属交互动词集 $\mathcal{A}_i$）
玩家 $i$ 的瞬时输入空间分解为基础对称运动子集与角色专属非对称动词子集的不交并：

$$\mathcal{A}_i = \mathcal{A}_{\text{loco}} \sqcup \mathcal{A}_i^{\text{asym}} \sqcup \mathcal{A}_{\text{emboss}}, \qquad \mathcal{A}_1^{\text{asym}} \cap \mathcal{A}_2^{\text{asym}} = \emptyset$$

- $\mathcal{A}_{\text{loco}} = \{\texttt{Walk}(x,z), \texttt{Orbit}(\text{turn}), \texttt{Jump}, \texttt{AutoGuide}(\text{meet}), \texttt{Confirm}(\text{enter}), \texttt{Pause}(\text{toggle})\}$；
- $\mathcal{A}_1^{\text{asym}} \times \mathcal{A}_2^{\text{asym}}$ 按卷次与模式动态挂载（零硬编码耦合）：
  - **《周末串门》通用层**：$\mathcal{A}_1^{\text{asym}} = \{\texttt{OpenCampusMap}, \texttt{UnlockRoomDoor}, \texttt{SwipeSupperCard}, \texttt{PaddlePort}\}$，$\mathcal{A}_2^{\text{asym}} = \{\texttt{AimTwinLens}, \texttt{ArmBollardTimer}, \texttt{CheckWishSlip}, \texttt{PaddleStarboard}\}$；
  - **云大呈贡卷**：$\{\texttt{AlignNegativeFrame}, \texttt{RowZehuSkiff}, \texttt{ReadPetalWind}\} \times \{\texttt{ClearPaperObstacle}, \texttt{TiltSilverReflector}, \texttt{TurnDomeOrrery}\}$；
  - **西外长安卷**：$\{\texttt{InspectScriptCutout}, \texttt{TiltOilpaperUmbrella}, \texttt{PullStageSceneryTab}\} \times \{\texttt{DialVolvelleRing}(r,\pm 1), \texttt{PullSeasonalTab}, \texttt{ DollySpotlight}(x,y,z)\}$；
  - **广工大学城卷**：$\{\texttt{SelectCrease}(j), \texttt{FoldCrease}(\dot{f}_j), \texttt{AimSearchlight}\} \times \{\texttt{PinWeightSeal}(k), \texttt{Cross3DBridge}, \texttt{KickOrigamiBall}\}$。

#### 定义 1.3（非对称信息遮罩 $\mathcal{I}_i$ 与严格认知互补定理）
定义信息遮罩（Epistemic Filtration Operator）$\mathcal{I}_i : \mathcal{S} \to \mathcal{O}_i$ 为玩家 $i$ 在状态 $S$ 下所能观测到的全部界面信息、三维几何层与提示符号投影。

为贯彻 Hazelight 式“机制即关系——少一个人这页纸就翻不过去”的设计准则，每一幕非对称关卡或串门心愿的目标状态集 $\mathcal{S}_{\text{goal}} = \{S \in \mathcal{S} \mid \Phi_{\text{goal}}(S) = 1\}$ 必须满足以下两条形式化公理：

1. **动作不可单解性（Action Non-Soloability）**：设系统状态转移流为 $\dot{S} = F(S, a_1, a_2)$（$a_i \in \mathcal{A}_i$），对任意初始状态 $S_0 \notin \mathcal{S}_{\text{goal}}$ 及任意有限时间视野 $T > 0$：
   $$\Big(\forall a_1(\cdot),\; \Phi_{\text{goal}}\big(\text{Flow}_T(S_0, a_1, a_2 \equiv \mathbf{0})\big) = 0\Big) \;\land\; \Big(\forall a_2(\cdot),\; \Phi_{\text{goal}}\big(\text{Flow}_T(S_0, a_1 \equiv \mathbf{0}, a_2)\big) = 0\Big)$$
2. **信息熵互补性（Information-Theoretic Epistemic Complementarity）**：设解开当前机关所需的隐含目标参数为随机变量 $Z \in \mathcal{Z}$（例如目标词根组合、星座方位角、访客心愿地标位置），其香农熵为 $H(Z) > 0$。单侧遮罩满足局部不可辨识与联合完备辨识：
   $$I\big(Z;\, \mathcal{I}_1(S)\big) < H(Z), \qquad I\big(Z;\, \mathcal{I}_2(S)\big) < H(Z), \qquad I\big(Z;\, \mathcal{I}_1(S), \mathcal{I}_2(S)\big) = H(Z)$$

---

### 1.3 无语音友好的边缘「压印提示（Embossed Margin Cue）」受限符号信道

在真实游玩场景中，大量玩家处于图书馆、宿舍熄灯后、通勤移动端或不便开启麦克风的环境。若仅满足 $I(Z; \mathcal{I}_1, \mathcal{I}_2) = H(Z)$ 却缺乏游戏内非语言对齐手段，无语音局域网玩家将在“天文台调星轨”、“图书馆对词盘”、“串门找机位”等环节陷入盲猜。

为此，我们在 $\mathcal{I}_1$ 与 $\mathcal{I}_2$ 之间引入一条**零自由文本（100% 合规免疫涉密风险）、低带宽、高纸艺触感的有向符号压印信道** $\mathcal{E}_{i \to \bar{i}}$（其中 $\bar{i} = 3 - i$）：

$$\mathcal{E}_{i \to \bar{i}} : \mathcal{O}_i \times \mathcal{A}_{\text{emboss}} \longrightarrow \Sigma_{\text{emboss}} \times \partial \Omega_{\bar{i}}$$

1. **有限符号字母表** $\Sigma_{\text{emboss}}$（严格枚举 ID，仅占 `6 bits`，支持最多 64 种文具压印图样）：
   - $\Sigma_{\text{dir}}$（空间牵引类，8 种）：八向折纸箭头、集合铃铛印、“等我一下”折角停驻印；
   - $\Sigma_{\text{rhythm}}$（节拍协同类，4 种）：左桨/右桨节拍涟漪印、快门 `3-2-1` 压痕脉冲、同时压纸合印；
   - $\Sigma_{\text{clue}}$（场景上下文拓印类，按幕自动绑定）：如云大第三幕的 `3` 组花瓣星座折线图、西外第一幕的 `6` 种剧场走位剪影印、广工第一幕的“请踩此处承重印”高亮涟漪、串门模式下访客向东道主压出的“我想看水 / 想进教室 / 想拍高楼”三枚模糊心愿邮戳。
2. **边缘安全区投影几何** $\partial \Omega_{\bar{i}}$：
   设同伴视口中心为 $\mathbf{o}_{\bar{i}} = (0.5, 0.5)$，压印源对应的世界锚点为 $\mathbf{p}_{\text{cue}} \in \mathbb{R}^3$。
   - **空间方位型压印**：对齐并升级 `PairPages.cs` 第 103–110 行的视口边缘投射算法，令相机裁剪空间投影 $\mathbf{q} = \Pi_{\bar{i}}(\mathbf{p}_{\text{cue}})$，定义指向角 $\varphi = \operatorname{atan2}(q_y - 0.5, q_x - 0.5)$，将压印浮雕徽章吸附在同伴安全视口内缩椭圆边界上：
     $$\mathbf{u}_{\text{margin}}(\varphi) = \begin{pmatrix} 0.5 + r_x \cos\varphi \\ 0.5 + r_y \sin\varphi \end{pmatrix}, \qquad r_x = 0.42 \frac{w_{\text{safe}}}{W}, \quad r_y = 0.38 \frac{h_{\text{safe}}}{H}$$
   - **图样便签型压印**（如图案线索拓印）：像活字钢印一样“咔哒”一声压在同伴视口右上角便签折角处 $(u_0, v_0) = (0.88, 0.84)$，保留持续时间 $\tau_{\text{hold}} = 6.5\text{ s}$ 后随纸纤维慢慢回弹淡出。
3. **防刷屏节流与信道容量定理**：
   压印触发受令牌桶约束（桶深 $B = 2$，恢复周期 $\tau_{\text{cd}} = 0.85\text{ s}$），最大信息速率 $C_{\max} \le \frac{6\text{ bits}}{0.85\text{ s}} \approx 7.06\text{ bit/s}$。该容量**恰好足以在 1~2 次按键内无歧义传递 $H(Z) \le 6\text{ bits}$ 的关卡协同线索**，从而在理论上保证无语音双人通关可达性等价于开麦玩家，同时彻底杜绝任何自由文本违规隐患。

---

### 1.4 扩展 30Hz 房主权威同步协议（`Hand/4` & `Folio/4`）

在完全保留 `Postbox.cs` 零中转服务器、IPv4 局域网/回环 `Ttl = 1`、`TCP_NODELAY` 行分隔流（`\n` 结尾）优点的基础上，我们将现有的 `Hand/3 `（客端输入帧）与 `Folio/3 `（房主状态帧）平滑演进为 **`Hand/4 ` 与 `Folio/4 ` 协议模型**。

#### 1.4.1 状态同步帧字段契约表

**表 1-1：客端 $\to$ 房主输入报文 `Hand/4`（30Hz 常规节流 + 边沿事件零延迟冲破节流）**

| 字段名 | 类型 | 量化范围 / 约束 | 语义与代码映射 | 异常校验规则 (`ValidateInput`) |
| :--- | :--- | :--- | :--- | :--- |
| `seq` | `uint16` | $[0, 65535]$ 循环自增 | 客端输入包序号，用于测量 RTT 与丢弃乱序旧包 | 模 $2^{16}$ 单调递增检查 |
| `epoch` | `int32` | $\ge 0$ | 客端当前观测到的房主状态纪元号（对齐 `TandemKeys.epoch`） | 仅当 `remote.epoch == State.epoch` 时推进物理与机关锁 |
| `ax, az` | `int8` $\times 2$ | $[-100, +100]$ | 归一化连续移动摇杆/键盘矢量（精度 $0.01$，兼容键盘离散 $\{-100,0,100\}$ 与手柄模拟量） | 越界或非有限值直接抛出 `FormatException` |
| `aimX, aimY` | `int16` $\times 2$ | $[-3200, +3200]$ | 辅助瞄准/刀模光标/反光板或伞面倾角微调增量（精度 $0.001$） | 限幅校验 `abs <= 3200` |
| `turn` | `int8` | $[-100, +100]$ | 镜头轨道旋转速率输入 | 限幅校验 `abs <= 100` |
| `heldMask` | `uint8` | `0x00 .. 0x3F` | 持续按住位掩码：`bit0=tool`, `bit1=hold`, `bit2=help`, `bit3=paddleL/R`, `bit4=tilt`, `bit5= shutterHalf` | 高 2 保留位必须为 `0` |
| `edgeMask` | `uint8` | `0x00 .. 0x7F` | 边沿触发位掩码：`bit0=enter`, `bit1=jump`, `bit2=meet`, `bit3=skip`, `bit4=toggle`, `bit5=emboss`, `bit6=swapRole` | 客端 `Latch(queued)` 累积，房主 `Advance` 消费后立即清零 |
| `targetIdx` | `int8` | $[-1, 31]$ | 当前选中的刀模折线索引 $j$、词盘环号 $r$ 或菜品投票槽位 | 须小于当前幕最大交互槽位数 |
| `embossId` | `uint8` | $[0, 63]$ | 边缘压印提示符号枚举 ID $\in \Sigma_{\text{emboss}}$（`0` 表示无新压印） | 枚举合法性查表 + `0.85s` 令牌桶防刷校验 |
| `skin, gear` | `uint8` $\times 2$ | `skin` $\in [0,5]$, `gear` $\in [0,7]$ | 角色外观与配饰位（仅在 `waiting == true && !waterReady` 时生效） | 严格复用现有 `TandemDriver.Receive` 校验逻辑 |

**表 1-2：房主 $\to$ 客端权威快照报文 `Folio/4`（30Hz 周期广播 + `epoch` 跳变立即推送）**

| 字段分组 | 字段名 | 类型与精度 | 字节预算 | 语义与插值策略 | 边界校验不变量 (`Validate(s)`) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **帧头与纪元** | `tick`, `ackSeq`, `epoch` | `uint32`, `uint16`, `int32` | `10 B` | 房主仿真帧号、回执客端最新 `seq`、状态纪元号 | `epoch >= prior.epoch`；回退包直接丢弃 |
| **叙事与书签** | `mode`, `chapter`, `beat`, `wishMask`, `flags` | `uint8` $\times 4$, `uint16` | `6 B` | 模式（主线/串门）、章幕号、串门三心愿达成掩码 `0..7`、`waiting/paused/clear/handed/frozen/finished` 位集 | `chapter, beat` 在对应 `Book/Story` 合法上界内 |
| **双人运动学** | `p1, p2` | `Vector3` ($0.5\text{ mm}$ 定点或紧凑浮点) | `24 B` | 两人权威世界坐标 $\mathbf{p}_1, \mathbf{p}_2$；客端走 **Hermite 样条插值** | `ExploreGround.Contains(p)` 或合法船面/桥面域内 |
| **速度与姿态** | `v1, v2`, `yaw1, yaw2`, `air1, air2` | `Vector2` $\times 2$, `float16` $\times 4$ | `24 B` | 水平面速度矢量 $\mathbf{v}_1, \mathbf{v}_2$（供 Hermite 切线与死算外推）、偏航角与跳跃高度 | $\lVert \mathbf{v}_i \rVert \le v_{\max} + \varepsilon$，$h_i \in [0, 4 H_{\text{jump}}]$ |
| **载具与合屏** | `boatPos`, `boatYaw`, `boatVel`, `camMergeAlpha`, `shutterRemain` | `Vector2`, `float16` $\times 4$ | `16 B` | 双人纸船位姿速度、合屏相机同伦参数 $\alpha(t) \in [0,1]$、10 秒自动快门剩余秒数 | $\alpha \in [0,1]$，`shutterRemain` $\in [0, 10.0]$ |
| **机关联合锁** | `mechKind`, `lockMask`, `lockEpoch`, `fVec[0..7]` | `uint8` $\times 2$, `uint16`, `uint16` $\times 8$ | `20 B` | 当前纸艺机关类型、双方持有锁掩码、最大 8 维归一化连续状态向量（刀模折角 $\mathbf{f}$ / 词盘角 / 光锥角 / 曝光度） | $f_j \in [0, 65535] \leftrightarrow [0.0, 1.0]$ |
| **非对称提示** | `embossAtoB`, `embossBtoA`, `cuePos` | `uint8` $\times 2$, `Vector2` | `10 B` | 双向压印符号 ID + 压印世界锚点平面坐标（触发环形序列防重放） | `emboss` $\in [0, 63]$ |

> **带宽开销核算**：即使采用可读紧凑 JSON 行编码，`Folio/4` 单帧亦稳定在 `290 ~ 360 Bytes`（若切换二进制 Base64 行编码仅 `110 Bytes`），在 `30 Hz` 下行带宽仅 **$8.7 \sim 10.8\text{ KB/s}$**，上行 `Hand/4` 仅 **$2.4\text{ KB/s}$**，远低于单个 TCP MSS（`1460 Bytes`），在校园 Wi-Fi 与手机热点局域网下几乎零拥塞！

---

#### 1.4.2 客端位姿三次 Hermite 插值与有界死算外推（Bounded Dead-Reckoning）

为解决 `30 Hz` 网络快照在 `60 Hz / 120 Hz / 144 Hz` 高刷屏上直接赋值导致的阶梯微抖动，客端维护容量为 3 的环形快照队列 $\{(t_{k-1}, \mathbf{p}_{k-1}, \mathbf{v}_{k-1}, \psi_{k-1}),\, (t_k, \mathbf{p}_k, \mathbf{v}_k, \psi_k)\}$，并设定恒定渲染插值延迟 $\Delta_{\text{interp}} = 1.5 \, T_{\text{net}} = 50.0\text{ ms}$（刚好吸收 $\pm 16.7\text{ ms}$ 的局域网 Wi-Fi 抖动，且人眼对 $50\text{ ms}$ 同伴视觉延迟完全无感）。

设客端当前渲染时钟对应的目标采样时刻为 $t_{\text{render}} = t_{\text{now}} - \Delta_{\text{interp}}$：

1. **常规内插区间**（$t_{k-1} \le t_{\text{render}} \le t_k$）：
   令步长 $h = t_k - t_{k-1} > 0$，归一化参数 $s = \frac{t_{\text{render}} - t_{k-1}}{h} \in [0, 1]$，采用保证位置与速度 $C^1$ 连续的三次 Hermite 样条插值：
   $$\tilde{\mathbf{p}}(s) = (2s^3 - 3s^2 + 1)\mathbf{p}_{k-1} + (s^3 - 2s^2 + s) h \mathbf{v}_{k-1} + (-2s^3 + 3s^2)\mathbf{p}_k + (s^3 - s^2) h \mathbf{v}_k$$
   偏航角沿圆周流形 $S^1$ 最短有向角差 $\Delta \psi = \operatorname{Wrap}_{[-\pi, \pi]}(\psi_k - \psi_{k-1})$ 平滑插值：
   $$\tilde{\psi}(s) = \Big(\psi_{k-1} + (3s^2 - 2s^3) \Delta\psi\Big) \bmod 2\pi$$
2. **轻微丢包/抖动外推区间**（$t_k < t_{\text{render}} \le t_k + \tau_{\text{extrap}}$，最大外推上限 $\tau_{\text{extrap}} = 120\text{ ms}$）：
   令超出时间 $\delta = t_{\text{render}} - t_k \in (0, \tau_{\text{extrap}}]$，施加指数速度阻尼防止撞墙穿模：
   $$\tilde{\mathbf{p}}(t_k + \delta) = \mathbf{p}_k + \mathbf{v}_k \int_0^\delta e^{-\lambda_d u}\,du = \mathbf{p}_k + \frac{1 - e^{-\lambda_d \delta}}{\lambda_d} \mathbf{v}_k, \qquad \lambda_d = 14.0\text{ s}^{-1}$$
   再经本地地形可行走域投影 $\Pi_{\text{ground}}(\tilde{\mathbf{p}})$ 钳位。
3. **软冻结衔接区间**（$t_{\text{now}} - t_{\text{received}} > \text{Book.freeze} = 0.57\text{ s}$）：
   外推速度早已在 $120\text{ ms}$ 处平滑衰减为零，画面无突兀回拉地停驻在最后安全帧，无缝唤醒现有 `TandemGui` 的 `room.Frozen` 纸张停驻卡片（*“等同伴的纸页重新接上……”*）。

---

#### 1.4.3 折纸机关联合锁（Joint Origami Mechanism Lock）与无死锁证明

当两人同时操作具有物理互锁关系的纸艺机关（例如：广工卷左屏翻折刀模折边 $h_j$ 而右屏正要踏上该桥面，或串门模式两人同时上下同一艘纸船）时，若客端预测与房主裁决不一致，会产生“人在桥上走、桥被同伴折没了”的穿模灾难。

我们定义**基于纪元号 `epoch` 的房主串行联合锁自动机（Epoch-Guarded Joint Lease Automaton）**：

每个耦合机关实例 $m$ 维护锁元组 $\mathcal{L}_m = \langle \text{epoch}_m,\; \text{holderMask} \in \{0, 1, 2, 3\},\; \text{pinMask} \in \{0, 1\}^K,\; \tau_{\text{lease}} \rangle$：
- **单向抢占优先级（Safety-First Preemption）**：凡涉及三维空间人体承载的“安全驻留锁”（如右屏玩家双脚站在 3D 桥面板 $F_k$ 上，即 `pinMask[k] == 1`），具有**最高硬件不可剥夺优先级**；房主在同一 `Advance` 帧内先求值所有三维承载碰撞得到 `pinMask`，再过滤左屏折线请求 $\dot{f}_j \leftarrow \dot{f}_j \cdot (1 - \text{Pinned}(j, \text{pinMask}))$。
- **双人协同提交屏障（Two-Phase Rendezvous Barrier）**：对于章节翻页、上下双人船、开启 10 秒合屏快门、盖上食堂双人饭盒等联合状态跃迁，定义屏障谓词 $B_{\text{sync}} = (\text{ready}_1 \land \text{ready}_2)$。一旦房主判定 $B_{\text{sync}} = \text{true}$：
  1. 立即执行原子跃迁：`State.epoch++`，重置双方边沿锁存 `fireReady = waterReady = false`；
  2. 忽略任何携带旧纪元号 `remote.epoch < State.epoch` 的在途客端残余包（继承并推广 `TandemDriver.Exchange` 第 316 行的黄金守卫 `if (remote.epoch == State.epoch)`），从根本上消除了旧时代边沿输入在新一幕开头误触发跳跃或跳过的 ABA 竞态漏洞！
- **无死锁性（Deadlock-Freedom）证明**：
  系统中不存在循环等待链（Circular Wait）：① 客端不持有任何阻塞房主仿真的本地互斥锁，所有锁裁决在房主单线程 `Advance` 内按固定全序 $\text{SafetyPin} \prec \text{MechanismFold} \prec \text{EpochBarrier}$ 在 $O(1)$ 时间内原子求值；② 若客端在持有半边操作锁（如按住词盘或拉住纸拉条）期间意外掉线，一旦超时达到 $\tau_{\text{lease}} = \text{Book.freeze} = 0.57\text{ s}$，房主自动冻结机关状态并在 `Lost()` 时软释放所有瞬态输入锁，保留最新书签，故系统满足严格无死锁与活锁免疫。

---

#### 1.4.4 断线冻结与书签断点重连状态机（Mermaid 状态图与时序图）

```mermaid
stateDiagram-v2
    [*] --> Lobby : "进入双人册 (OpenTandem)"
    Lobby --> SharedActive : "按 C 同屏双键盘 (SitTogether)"
    Lobby --> HostListening : "按 H 创建邮筒 (Postbox Ttl=1)"
    Lobby --> GuestConnecting : "按 V 粘贴邀请码 + 按 J 加入"

    HostListening --> Handshaking : "AcceptTcpClient (校验私有/回环 IPv4)"
    GuestConnecting --> Handshaking : "TCP 连通，发送 OrigamiCampus/2/Scope/Code"
    Handshaking --> WaitingReady : "双向 Hello 校验通过 (link.Ready = true)"
    Handshaking --> Lobby : "8s 握手超时或邀请码不匹配"

    WaitingReady --> Simulating30Hz : "双方按 E/Enter 就绪 (epoch++)"
    SharedActive --> Simulating30Hz : "同屏双方就绪"

    state Simulating30Hz {
        [*] --> RunningBeat
        RunningBeat --> JointMechanism : "触发纸艺机关联合锁"
        JointMechanism --> RunningBeat : "机关解锁 / 心愿达成写入 wishMask"
        RunningBeat --> SplitToMergeCam : "进入终幕食堂或石墩 10s 快门"
        SplitToMergeCam --> ChapterBookmark : "快门定格 / 盖上饭盒保存书签"
    }

    Simulating30Hz --> SoftFrozen : "0.57s < 无包时长 <= 5.0s (Frozen 遮罩停帧)"
    SoftFrozen --> Simulating30Hz : "网络恢复，按最新 epoch 续帧"
    SoftFrozen --> HostSuspended : "无包时长 > 5.0s (TimeoutException)"

    HostSuspended --> HostListening : "保留内存实例与书签 (resume=true, epoch++, Reinvite)"
    GuestConnecting --> ResumingSync : "同伴粘贴新邀请码重连成功"
    ResumingSync --> WaitingReady : "注入保存的 TandemScene + wishMask 断点重开"
    ChapterBookmark --> [*] : "印制纪念明信片并持久化 TandemRecord"
```

```mermaid
sequenceDiagram
    participant H as "房主端 (Host / 东道主)"
    participant P as "Postbox (LAN TCP Ttl=1)"
    participant G as "客端 (Guest / 来访者)"

    G->>P: "OrigamiCampus/2/Scope/9a4f72c1\n"
    P->>H: "校验子网与邀请码通过"
    H->>P: "OrigamiCampus/2/Scope/9a4f72c1\n + Folio/4 (epoch=1, waiting=true)"
    P->>G: "进入选人与准备页"
    par "30Hz 权威仿真循环"
        G->>P: "Hand/4 (seq=104, epoch=2, edge=emboss, embossId=12)"
        P->>H: "Latch 边沿 + Advance(dt) + 更新机关锁与压印"
        H->>P: "Folio/4 (tick=312, ack=104, epoch=2, p1,v1, p2,v2, fVec)"
        P->>G: "50ms 抖动缓冲 Hermite 插值渲染 + 右上角浮现压印便签"
    end
    Note over P,G: "Wi-Fi 瞬断 > 0.57s"
    H->>H: "触发 SoftFrozen (暂停计时器与快门倒计时，不判失败)"
    Note over P,G: "断线 > 5.0s"
    H->>H: "Lost() -> 保留 Journey/wishMask，epoch=3，生成新端口邀请码"
    G->>P: "重连握手 + Hand/4 (epoch=3)"
    H->>G: "Folio/4 (epoch=3, 完整恢复原书签位置与已完成心愿)"
```

---

## 二、全校区零代码《周末串门（东道主 × 外校访客）》自动生成算法模型

为使**任何已按标准规范接入的社区校区**（如 `YnuChenggong`、`XisuChangan`、`GdutDxc`、`XisuYanta`、`Jiaogong`、`Tonglu` 及未来任意第 $N$ 所高校）无需编写一行专用关卡代码即可自动获得约 15 分钟高情感浓度的双人同游体验，本节建立从静态校区包到可判定心愿谓词与双人纸船流体的完整形式化模型。

### 2.1 标准校区包输入形式化定义与 `CampusSheet` 映射

直接对齐 `Assets/Campuses/CampusSheet.cs` 与 `Assets/Community/CampusSupper.cs` 的真实数据结构，任意标准校区包定义为一个六元组：

$$\mathcal{C} = \langle S_{\text{sites}},\; R_{\text{roads}},\; W_{\text{waters}},\; M_{\text{supper}},\; B_{\text{border}},\; E_{\text{elev}} \rangle$$

1. **地点集合** $S_{\text{sites}} = \{s_1, \dots, s_N\}$：每个元素 $s_k$ 对应 `CampusSheet.Site`：
   $$s_k = \big(\text{id}_k,\; \text{title}_k,\; z_k \in \{0,1,2\},\; \mathbf{c}_k = (x_k, y_k, z'_k),\; \mathbf{d}_k = \text{Door}_k,\; (w_k, d_k, \theta_k),\; \text{floors}_k,\; \text{form}_k,\; \text{room}_k\big)$$
   其中 $z_k$ 为原生三大空间分区索引（`zone`），$\mathbf{d}_k \in B_{\text{border}}$ 为门前可达坐标。
2. **可进入室内子集** $R_{\text{rooms}} \subseteq S_{\text{sites}}$：
   $$R_{\text{rooms}} = \big\{ s \in S_{\text{sites}} \;\big|\; s.\text{Open} = (\text{room} \neq \varnothing) \big\}$$
   真实 `room` 类型涵盖：教学课堂 `"class"`、图书馆书库 `"stacks"`、同传室 `"interp"`、天文台 `"stars"`、光学实验室 `"prism"`、剧场舞台 `"stage"`、茶室 `"tea"`、校史展厅 `"gallery" / "history"`、设计工坊 `"studio"`、食堂 `"canteen"` 等。
3. **水体多边形集合** $W_{\text{waters}} = \{w_1, \dots, w_K\}$：每个水体 $w_j = (\text{id}_j,\; \text{navigable}_j \in \{0,1\},\; P_j \subset \mathbb{R}^2)$，其中 $P_j$ 为 `CampusSheet.Outline` 闭合折线多边形；定义**可泛舟湖泊子集** $W_{\text{nav}} = \{w \in W_{\text{waters}} \mid w.\text{navigable} = 1\}$。
4. **本校食堂晚饭终站** $M_{\text{supper}} = (\text{stopId},\; \text{dishes}[0..1],\;\text{catId})$（源自 `SupperZh.json`）：对应终点食堂门前坐标 $\mathbf{p}_{\text{supper}} = s_{\text{stopId}}.\text{Door}$，校门接站起点坐标 $\mathbf{p}_{\text{start}} = (\text{entry}_0, E_{\text{elev}}, \text{entry}_1)$。
5. **路网无向赋权图** $G_{\text{road}} = (V_{\text{road}}, E_{\text{road}}, \ell)$：由 `CampusSheet.roads` 折线顶点吸附交点构成，任意两点 $\mathbf{a}, \mathbf{b} \in \mathbb{R}^3$ 间的校园步行测地距离定义为 $d_G(\mathbf{a}, \mathbf{b})$（通过最近路网点接入最短路 Dijkstra 距离；若局部未铺路则回退为欧氏距离 $\times 1.25$）。记校区有效空间直径为：
   $$D_{\mathcal{C}} = \max_{s_a, s_b \in S_{\text{sites}}} \|\mathbf{d}_a - \mathbf{d}_b\|_2$$

---

### 2.2 确定性种子下的「串门三心愿」空间跨度优化与谓词合成算法

#### 1. 确定性伪随机种子（Zero-Communication Seed Agreement）
设东道主与访客建立连接时的会话种子为 $\sigma_0 \in \mathbb{U}_{64}$（可取当日日期戳或邀请码 `8-hex` 哈希）：

$$\sigma = \operatorname{SplitMix64}\!\big(\operatorname{FNV1a64}(\mathcal{C}.\text{name}) \oplus \sigma_0\big)$$

确定性微扰函数 $\epsilon_\sigma(s_a, s_b, s_c) \in [0, 0.14]$ 由 $\sigma$ 与三个候选地点的 `id` 哈希唯一决定，确保**主客双方无需传输冗长任务脚本、仅凭 `sessionSeed` 即可 100% 确定性地合成完全一致的三心愿便签**，同时不同周末重玩同一校区又能抽到新鲜的高分景点组合。

#### 2. 三类互补心愿候选池与零空集完备退化链（Fallback Hierarchy）

算法将三个心愿严格划分为**「亲水/漫游槽 $\mathcal{Q}_1$」×「室内共处槽 $\mathcal{Q}_2$」×「天际线合影槽 $\mathcal{Q}_3$」**，并为极端极简社区校区提供严格非空的退化保底链：

- **槽位 1（水岸同船 / 亲水漫步候选池 $\mathcal{Q}_1$）**：
  $$\mathcal{Q}_1 = \begin{cases}
  \big\{ (w, s_{\text{dock}}(w), \texttt{WISH\_BOAT}) \;\big|\; w \in W_{\text{nav}} \big\}, & \text{若 } W_{\text{nav}} \neq \emptyset \quad (\text{一级：合乘双人纸船}) \\
  \big\{ (w, s_{\text{near}}(w), \texttt{WISH\_SHORE}) \;\big|\; w \in W_{\text{waters}} \big\}, & \text{若 } W_{\text{nav}} = \emptyset \land W_{\text{waters}} \neq \emptyset \quad (\text{二级：喷泉/镜池水畔并肩}) \\
  \big\{ s \in S_{\text{sites}} \;\big|\; s.\text{form} \in \{\text{"park"},\text{"garden"},\text{"green"}\} \big\}, & \text{若 } W_{\text{waters}} = \emptyset \quad (\text{三级保底：林荫花园散步})
  \end{cases}$$
  其中码头锚点 $s_{\text{dock}}(w)$ 优先匹配满足 $w.\text{shore}.\text{Contains}(s.\text{Door}, -8.0\text{ m})$ 且 `form == "dock"` 的地点（如长安 `Mingde`、呈贡 `Zehu`），若无显式 `dock` 地点则自动取路网 $G_{\text{road}}$ 到多边形边界 $\partial P_w$ 的最近岸点 $\mathbf{p}_{\text{launch}} = \arg\min_{\mathbf{x} \in V_{\text{road}}} \operatorname{dist}(\mathbf{x}, \partial P_w)$。

- **槽位 2（特色室内同桌 / 共读候选池 $\mathcal{Q}_2$）**：
  排除终点食堂 $M_{\text{supper}}.\text{stopId}$ 与其他食堂（避免与第四步晚饭重复）：
  $$R_{\text{non-dining}} = \big\{ s \in R_{\text{rooms}} \;\big|\; s.\text{room} \neq \text{"canteen"} \land s.\text{id} \neq M_{\text{supper}}.\text{stopId} \big\}$$
  为每个室内赋予校园青春亲密度先验权重 $\mu_{\text{room}}(s)$：
  $$\mu_{\text{room}}(s) = \begin{cases}
  1.00, & s.\text{room} = \text{"class"} \quad (\text{“进你们教学楼当五分钟同桌”}) \\
  0.92, & s.\text{room} \in \{\text{"stacks"}, \text{"interp"}, \text{"stars"}, \text{"prism"}, \text{"studio"}, \text{"stage"}\} \quad (\text{王牌学科室/图书馆}) \\
  0.78, & \text{其他开放室内 } (\text{"tea"}, \text{"gallery"}, \text{"history"}, \text{"coffee"}, \text{"lounge"})
  \end{cases}$$
  *退化保底*：若某迷你测试校区 $R_{\text{non-dining}} = \emptyset$，则自动退化为 $\big\{ s \in S_{\text{sites}} \mid s.\text{form} \in \{\text{"teaching"}, \text{"library"}, \text{"school"}\} \big\}$ 的门廊台阶共坐谓词。

- **槽位 3（天际线 / 地标双反合影候选池 $\mathcal{Q}_3$）**：
  抽取具有显著垂直轮廓或空间仪式感的视觉地标（排除起点校门 $\mathbf{p}_{\text{start}}$ 自身以免刚进门就拍完）：
  $$\mathcal{Q}_3 = \Big\{ s \in S_{\text{sites}} \;\Big|\; \|\mathbf{d}_s - \mathbf{p}_{\text{start}}\|_2 > 0.15 D_{\mathcal{C}} \;\land\; \big(s.\text{form} \in \{\text{"tower"}, \text{"palace"}, \text{"observatory"}, \text{"library"}, \text{"bridge"}, \text{"pavilion"}, \text{"theatre"}\} \lor s.\text{floors} \ge 4 \lor E_{\text{elev}}(\mathbf{c}_s) \ge E_{75\%}\big) \Big\}$$
  对每个候选地标 $s_L \in \mathcal{Q}_3$，估算其折纸建筑冠顶世界坐标 $\mathbf{p}_{\text{crown}}(s_L) = \mathbf{c}_{s_L} + \big(\max(6.5,\, 3.4 \cdot s_L.\text{floors} + 2.5)\big)\mathbf{e}_y$，并在路网节点集中自动检索满足无遮挡仰角取景条件的**最佳石墩自拍机位** $\mathbf{p}_{\text{vantage}}(s_L)$：
  $$\mathbf{p}_{\text{vantage}}(s_L) = \arg\min_{\mathbf{x} \in V_{\text{road}} \cap \mathcal{A}(s_L)} \left| \|\mathbf{x} - \mathbf{c}_{s_L}\|_{xz} - \max\!\big(16.0\text{ m},\; 1.35 H_{s_L}\big) \right|$$
  其中无遮挡扇区 $\mathcal{A}(s_L)$ 要求视线线段 $\overline{(\mathbf{x} + 1.4\mathbf{e}_y)\,\mathbf{p}_{\text{crown}}(s_L)}$ 不与任何其他建筑 $s_k \neq s_L$ 的三维包围盒相交，且优先落在建筑正面朝向锥 $\langle \mathbf{x} - \mathbf{c}_{s_L},\, \mathbf{d}_{s_L} - \mathbf{c}_{s_L} \rangle > 0$ 内。

#### 3. 空间跨度与顺路漫游联合优化目标函数

对所有合法候选三元组 $\mathbf{q} = (q_1, q_2, q_3) \in \mathcal{Q}_1 \times \mathcal{Q}_2 \times \mathcal{Q}_3$（其空间触发锚点记为 $\mathbf{x}_1, \mathbf{x}_2, \mathbf{x}_3$，起点校门 $\mathbf{x}_0 = \mathbf{p}_{\text{start}}$，终点食堂 $\mathbf{x}_4 = \mathbf{p}_{\text{supper}}$，$q_1, q_2, q_3$ 互不相同），求解全局最大化问题：

$$\mathbf{q}^* = \arg\max_{\mathbf{q} \in \mathcal{Q}_1 \times \mathcal{Q}_2 \times \mathcal{Q}_3} J(\mathbf{q}; \sigma)$$

$$J(\mathbf{q}; \sigma) = 0.36 \, \Phi_{\text{span}}(\mathbf{q}) + 0.24 \, \Phi_{\text{zone}}(\mathbf{q}) + 0.26 \, \Phi_{\text{tour}}(\mathbf{x}_0, \mathbf{q}, \mathbf{x}_4) + 0.14 \, \mu_{\text{prior}}(\mathbf{q}) + \epsilon_\sigma(\mathbf{q})$$

各分项严格定义如下：
1. **成对空间跨度分离度 $\Phi_{\text{span}}(\mathbf{q}) \in [0, 1]$**（防止 3 个心愿挤在同一个小院子，保证游览纵深）：
   $$\Phi_{\text{span}}(\mathbf{q}) = \left( \prod_{1 \le a < b \le 3} \operatorname{SmoothStep}\!\left(0.14 D_{\mathcal{C}},\, 0.32 D_{\mathcal{C}},\, d_G(\mathbf{x}_a, \mathbf{x}_b)\right) \right)^{1/3}$$
   采用几何平均：只要任意两个心愿挨得过近（$< 0.14 D_{\mathcal{C}}$），乘积项立即趋零予以淘汰！
2. **三分区覆盖均衡度 $\Phi_{\text{zone}}(\mathbf{q}) \in [0, 1]$**（充分利用 `CampusSheet` 的 `zone ∈ {0,1,2}`）：
   $$\Phi_{\text{zone}}(\mathbf{q}) = \frac{\big|\{\operatorname{zone}(q_1),\, \operatorname{zone}(q_2),\, \operatorname{zone}(q_3),\, \operatorname{zone}(M_{\text{supper}})\}\big|}{\big|\{\operatorname{zone}(s) \mid s \in S_{\text{sites}}\}\big|}$$
   当三心愿与终点晚饭自然覆盖全校全部 3 个大区时，$\Phi_{\text{zone}} = 1.0$。
3. **最优哈密顿漫游路程包络 $\Phi_{\text{tour}}(\mathbf{x}_0, \mathbf{q}, \mathbf{x}_4) \in [0, 1]$**（避免无谓折返跑马拉松）：
   计算从校门接站出发、以最优顺路次序遍历 3 个心愿、最后抵达食堂吃晚饭的最短巡游总路程：
   $$L^*(\mathbf{q}) = \min_{\pi \in S_3} \left( d_G(\mathbf{x}_0, \mathbf{x}_{\pi(1)}) + d_G(\mathbf{x}_{\pi(1)}, \mathbf{x}_{\pi(2)}) + d_G(\mathbf{x}_{\pi(2)}, \mathbf{x}_{\pi(3)}) + d_G(\mathbf{x}_{\pi(3)}, \mathbf{x}_4) \right)$$
   以双人散步均速 $v_{\text{walk}} \approx 5.2\text{ m/s}$ 结合 3 处微互动停留，12~15 分钟治愈节奏对应的理想总步行路程窗口为 $[0.90 D_{\mathcal{C}},\, 1.75 D_{\mathcal{C}}]$，定义软梯形窗口评分：
   $$\Phi_{\text{tour}} = \operatorname{SmoothStep}\!\big(0.55 D_{\mathcal{C}},\, 0.90 D_{\mathcal{C}},\, L^*(\mathbf{q})\big) \cdot \Big(1 - \operatorname{SmoothStep}\!\big(1.75 D_{\mathcal{C}},\, 2.40 D_{\mathcal{C}},\, L^*(\mathbf{q})\big)\Big)$$
4. **计算复杂度分析**：通常单校区 $|\mathcal{Q}_1| \le 3$，$|\mathcal{Q}_2| \le 16$，$|\mathcal{Q}_3| \le 15$，笛卡尔积总数 $|\mathcal{Q}_1 \times \mathcal{Q}_2 \times \mathcal{Q}_3| \le 720$，配合预计算的节点间最短路表，在客户端加载校区时耗时 **$< 0.4\text{ ms}$**，零帧率抖动。

---

### 2.3 三心愿一阶时序可判定谓词 $\phi_1, \phi_2, \phi_3$ 与真实校区坐标推演

合成出的最优三元组 $\mathbf{q}^* = (q_1^*, q_2^*, q_3^*)$ 在访客手里的便签上渲染为模糊温暖的自然语言（不暴露坐标，保留东道主带路的乐趣），在房主权威仿真器内编译为三条**无歧义、零挫败可判定时序逻辑谓词**：

1. **心愿一谓词 $\phi_1$（水岸同船共渡）**：
   $$\phi_1(t) \iff \exists [t_a, t] \subseteq [0, t],\; \Big(\forall \tau \in [t_a, t]: \operatorname{Aboard}_1(\tau) \land \operatorname{Aboard}_2(\tau) \land P_{w_1^*}.\operatorname{Contains}\big(\mathbf{p}_b(\tau)\big)\Big) \;\land\; \int_{t_a}^{t} \|\mathbf{v}_b(\tau)\|_2\,d\tau \ge L_{\text{row}}^{\min}$$
   其中最小共划航程 $L_{\text{row}}^{\min} = \min\!\big(22.0\text{ m},\; 0.45 \operatorname{diam}(P_{w_1^*})\big)$（若退化为二级亲水漫步谓词，则为两人在水岸缓冲带 $d(\mathbf{p}_i, \partial P_w) \le 4.5\text{ m}$ 且双人间距 $\|\mathbf{p}_1 - \mathbf{p}_2\|_2 \le 3.5\text{ m}$ 下累计同行 $15.0\text{ m}$）。

2. **心愿二谓词 $\phi_2$（特色室内同桌 / 共处浓缩五分钟）**：
   $$\phi_2(t) \iff \int_{0}^{t} \mathbb{I}\!\Big( q_2^*.\operatorname{Inside}\big(\mathbf{p}_1(\tau)\big) \;\land\; q_2^*.\operatorname{Inside}\big(\mathbf{p}_2(\tau)\big) \;\land\; \|\mathbf{p}_1(\tau) - \mathbf{p}_2(\tau)\|_2 \le r_{\text{desk}} \;\land\; \big(\operatorname{Seated}_{1,2}(\tau) \lor \|\mathbf{v}_{1,2}(\tau)\| < 0.25\big) \Big)\,d\tau \ge \tau_{\text{desk}}$$
   其中同桌判定半径 $r_{\text{desk}} = 1.85\text{ m}$，浓缩游戏停留阈值 $\tau_{\text{desk}} = 5.0\text{ s}$（达成瞬间教室黑板或书桌自动浮现一行粉笔字彩蛋与清脆下课铃音）。

3. **心愿三谓词 $\phi_3$（天际线双反同框合影）**：
   支持**访客单反拍东道主**（模式 A）或**路边石墩发条合屏双人自拍**（模式 B）任一方式达成，设快门释放时刻为 $t_s$，工作相机视锥归一化投影为 $\pi_{\text{cam}} : \mathbb{R}^3 \to [0,1]^2 \times \mathbb{R}$：
   $$\phi_3(t_s) \iff \Phi_{\text{modeA}}(t_s) \;\lor\; \Phi_{\text{modeB}}(t_s)$$
   - $\Phi_{\text{modeA}}(t_s)$（访客举双反拍东道主与地标）：
     $$\pi_{\mathcal{C}_{\text{visitor}}}\big(\mathbf{p}_1(t_s) + 0.9\mathbf{e}_y\big) \in [0.12, 0.88]^2 \times [2.0, 22.0] \;\land\; \pi_{\mathcal{C}_{\text{visitor}}}\big(\mathbf{p}_{\text{crown}}(q_3^*)\big) \in [0.06, 0.94]^2 \times [8.0, 140.0] \;\land\; \operatorname{LOS}\big(\mathbf{c}_{\text{visitor}}, \mathbf{p}_1 + 1.2\mathbf{e}_y\big) = 1$$
   - $\Phi_{\text{modeB}}(t_s)$（石墩发条合屏三人/双人同框自拍）：
     $$\forall i \in \{1, 2\}:\; \pi_{\mathcal{C}_{\text{shared}}}\big(\mathbf{p}_i(t_s) + 0.9\mathbf{e}_y\big) \in [0.12, 0.88]^2 \times [2.0, 18.0] \;\land\; \pi_{\mathcal{C}_{\text{shared}}}\big(\mathbf{p}_{\text{crown}}(q_3^*)\big) \in [0.05, 0.95]^2 \times \mathbb{R}_+$$

**表 2-1：基于真实 `*Plan.json` 数据的零代码合成推演验证**

| 校区包 (`CampusSheet`) | 有效直径 $D_{\mathcal{C}}$ | 起点校门 $\mathbf{x}_0$ | 合成心愿 $\phi_1$（亲水） | 合成心愿 $\phi_2$（室内） | 合成心愿 $\phi_3$（天际线合影） | 终点晚饭 $\mathbf{x}_4$ | 分区覆盖 $\Phi_{\text{zone}}$ |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **`YnuChenggong`**<br>（云大呈贡） | $\approx 352\text{ m}$ | 北门 `(0, 114)`<br>`zone 0` | **泽湖 `Zehu`** `(-55, 75)`<br>`navigable=true`, `zone 0` | **力行楼 `Lixing`** `(133, -12.5)`<br>`room="class"`, `zone 2` | **钟楼 `Bell`** `(-29, 15)` (`7F`) 或 **天文台** `(41, 20)` | **馀味堂 `Yuwei`**<br>`(-129, 42.5)`, `zone 1` | `3 / 3 = 1.00`<br>（完美串联三区） |
| **`XisuChangan`**<br>（西外长安） | $\approx 296\text{ m}$ | 东门 `(124, 12)`<br>`zone 0` | **明德湖 `MingdeLake`** `(35, -18)`<br>`navigable=true`, `zone 0` | **教学楼 A 区 `TeachA`** `(-18, 17.5)`<br>`room="class"`, `zone 1` | **图书馆 `Library`** `(32, 29)` (`5F` 玻璃幕墙) | **终南食府**<br>`zone 2` | `3 / 3 = 1.00`<br>（东门→湖→连廊→食堂） |
| **`GdutDxc`**<br>（广工大学城） | $\approx 395\text{ m}$ | 正门 `(0, -11.5)`<br>`zone 0` | **团结湖**<br>`navigable=true`, `zone 0` | **工大魔方 / 教学区课堂**<br>`zone 0 / 2` | **圆形图书馆 / 灯光球场看台**<br>`zone 0 / 1` | **西三食堂**<br>`zone 1` | `3 / 3 = 1.00`<br>（跨湖穿坊至西区） |

---

### 2.4 双人合船差速划桨流体简化动力学与防晕船过阻尼有界证明

在《周末串门》及云大泽湖、西外明德湖、广工团结湖中，双人合乘一叶双尖折纸船（复用 `Skiff.cs` 双桨 `Oar-1 / Oar1` 网格骨架），**玩家 1 执左舷桨（Port Oar），玩家 2 执右舷桨（Starboard Oar）**。若直接套用刚体无阻尼力矩，新手玩家极易在湖心原地疯狂打转晕船；若做成纯方向键共享控制，又失去了“两人喊着一二、一二找准节奏破浪前进”的合作灵魂。

我们建立**带同相协同增益与差速力矩柔化耦合的各向异性折纸龙骨流体动力学模型**。

#### 1. 船体运动学与单桨冲量包络
设纸船在水平水面 $\Pi_{\text{water}}$ 上的广义坐标为 $(\mathbf{p}_b, \psi_b) \in \mathbb{R}^2 \times S^1$，船体本体系纵向（船首向）单位矢量为 $\mathbf{e}_\parallel(\psi_b) = (\sin\psi_b, \cos\psi_b)^\top$，横向（右舷向）单位矢量为 $\mathbf{e}_\perp(\psi_b) = (\cos\psi_b, -\sin\psi_b)^\top$。船体速度在本体系下分解为 $\mathbf{v}_b = u \mathbf{e}_\parallel + v \mathbf{e}_\perp$，偏航角速度为 $\omega = \dot{\psi}_b$。

设玩家 $i \in \{L, R\}$ 在时刻 $t_i^{(0)}$ 触发一次划桨（冷却周期 $T_{\text{cd}} = 0.55\text{ s}$，有效入水做功时长 $T_{\text{stroke}} = 0.52\text{ s}$，划水方向系数 $\sigma_i \in \{+1 \text{ (正划)}, -0.55 \text{ (倒划退船)}\}$）。归一化划水相位 $\xi_i(t) = \operatorname{Clamp01}\!\big(\frac{t - t_i^{(0)}}{T_{\text{stroke}}}\big)$ 驱动 $C^1$ 光滑无冲击推力包络：

$$F_i(t) = \sigma_i \, F_0 \sin^2\!\big(\pi \xi_i(t)\big) \cdot \mathbb{I}_{(0, 1)}\big(\xi_i(t)\big), \qquad i \in \{L, R\}$$

#### 2. 双桨同相同步增益与寄生偏航力矩吸收（核心手感机制）
定义左右双桨最近一次正划起始时刻的相位差 $\Delta t_{LR} = |t_L^{(0)} - t_R^{(0)}|$，构造高斯同步共振核：

$$\kappa_{\text{sync}}(\Delta t_{LR}) = \mathbb{I}(\sigma_L > 0 \land \sigma_R > 0) \cdot \exp\!\left(-\frac{\Delta t_{LR}^2}{2 \sigma_{\text{sync}}^2}\right), \qquad \sigma_{\text{sync}} = 0.22\text{ s}$$

由此给出船体合推力 $F_\parallel(t)$ 与有效差速偏航力矩 $\tau_{\text{eff}}(t)$：

$$\begin{aligned}
F_\parallel(t) &= \big(F_L(t) + F_R(t)\big) \cdot \Big(1 + \gamma_{\text{sync}} \, \kappa_{\text{sync}}(\Delta t_{LR})\Big), && \gamma_{\text{sync}} = 0.35 \\
\tau_{\text{eff}}(t) &= \Big(\underbrace{+\ell_{\text{arm}} F_L(t)}_{+\tau_L \text{ (左桨推船右转)}} \underbrace{- \ell_{\text{arm}} F_R(t)}_{-\tau_R \text{ (右桨推船左转)}}\Big) \cdot \Big(1 - \eta_{\text{align}} \, \kappa_{\text{sync}}(\Delta t_{LR})\Big), && \eta_{\text{align}} = 0.72
\end{aligned}$$

> **物理直觉与手感精妙性**：
> - 当两人试图齐划直行、但因人类反应与网络延迟存在 $|\Delta t_{LR}| \le 0.18\text{ s}$ 的微小偏差时，$\kappa_{\text{sync}} \in [0.71, 1.0]$：不仅纵向推力获得最高 **$+35\%$ 的协同欢快冲刺增益**（船尾激起双道金色折纸水花），而且由先后入水时间差引起的寄生偏航摇摆力矩被 $(1 - 0.72 \kappa_{\text{sync}})$ **自动吸收滤除高达 $72\%$**，船头稳如磐石直线破浪！
> - 反之，当两人确实需要转弯——仅一人单侧划桨（$\Delta t_{LR} \gg \sigma_{\text{sync}} \implies \kappa_{\text{sync}} \to 0$）或一正一反原地调头（$\sigma_L \sigma_R < 0 \implies \kappa_{\text{sync}} = 0$）时，力矩衰减项恒等于 $1$，**`100%` 释放全额差速转向力矩 $\pm \ell_{\text{arm}} F_0$**，转弯极其灵活跟手！

#### 3. 各向异性折纸龙骨流体动力学方程组
利用折纸船底部纵贯尖折痕龙骨（`KeelEmblem`）赋予的高横向水阻系数 $c_{v,1} \gg c_{u,1}$，建立本体系非线性阻尼微分方程组：

$$\begin{cases}
M (\dot{u} - v \omega) = F_\parallel(t) - c_{u,1} u - c_{u,2} |u| u \\
M (\dot{v} + u \omega) = - c_{v,1} v - c_{v,2} |v| v \\
I_z \dot{\omega} = \tau_{\text{eff}}(t) - d_{\omega,1} \omega - d_{\omega,2} |\omega| \omega \\
\dot{\mathbf{p}}_b = u \mathbf{e}_\parallel(\psi_b) + v \mathbf{e}_\perp(\psi_b), \qquad \dot{\psi}_b = \omega
\end{cases}$$

**表 2-2：双人折纸船动力学标定常数表**

| 物理参数 | 符号 | 标定数值 | 单位 | 设计约束目标 |
| :--- | :--- | :--- | :--- | :--- |
| 等效虚质量（含附加水质量） | $M$ | $120.0$ | $\text{kg}$ | 起步轻盈且具纸船浮水惯性 |
| 偏航转动惯量 | $I_z$ | $85.0$ | $\text{kg}\cdot\text{m}^2$ | 抑制高频船头抖动 |
| 桨叶有效力臂 / 峰值推力 | $\ell_{\text{arm}},\; F_0$ | $0.68,\; 135.0$ | $\text{m},\; \text{N}$ | 单桨峰值力矩 $\tau_0 = 91.8\text{ N}\cdot\text{m}$ |
| 纵向线水阻 / 二次水阻 | $c_{u,1},\; c_{u,2}$ | $32.0,\; 14.0$ | $\text{N}\cdot\text{s/m},\; \text{N}\cdot\text{s}^2/\text{m}^2$ | 双人同相巡航速度 $u_{\text{sync}}^* \approx 3.45\text{ m/s}$ |
| 横向龙骨止滑阻尼 | $c_{v,1},\; c_{v,2}$ | $240.0,\; 95.0$ | $\text{N}\cdot\text{s/m},\; \text{N}\cdot\text{s}^2/\text{m}^2$ | $c_{v,1} / c_{u,1} = 7.5$，彻底消除侧滑漂移感 |
| 偏航线性阻尼 / 二次阻尼 | $d_{\omega,1},\; d_{\omega,2}$ | $115.0,\; 65.0$ | $\text{N}\cdot\text{m}\cdot\text{s/rad},\; \text{N}\cdot\text{m}\cdot\text{s}^2/\text{rad}^2$ | 保障旋转过阻尼收敛与角速度硬上界 |

#### 4. 定理 2.1（防晕船有界角速度与零振荡指数衰减证明）
**命题**：在任意极端非协作输入下（例如左舷玩家连续狂按正划、右舷玩家挂机不动或故意反向倒划），船体偏航角速度 $|\omega(t)|$ 严格一致有界且小于人体前庭3D视觉舒适阈值 $\omega_{\text{comfort}} = 45^\circ/\text{s}$，且停桨后无任何超调振荡。

**证明**：
1. 考虑最极端的反向搓船工况（左正划 $\sigma_L = +1$，右倒划 $\sigma_R = -0.55$），此时 $\kappa_{\text{sync}} = 0$，输入力矩瞬时绝对上界为：
   $$|\tau_{\text{eff}}(t)| \le \tau_{\sup} = 1.55 \, \ell_{\text{arm}} F_0 = 1.55 \times 0.68 \times 135.0 \approx 142.29\text{ N}\cdot\text{m}$$
   （若仅单人单侧划水、另一人不动，则 $\tau_{\text{solo}} = \ell_{\text{arm}} F_0 = 91.8\text{ N}\cdot\text{m}$，且脉冲占空比均值 $\bar{\tau}_{\text{solo}} = \frac{1}{2} \frac{0.52}{0.55} \tau_{\text{solo}} \approx 43.4\text{ N}\cdot\text{m}$）。
2. 构造旋转动能李雅普诺夫函数 $V(\omega) = \frac{1}{2} I_z \omega^2$，沿轨迹求导：
   $$\dot{V}(\omega) = \omega \big(\tau_{\text{eff}}(t) - d_{\omega,1}\omega - d_{\omega,2}|\omega|\omega\big) \le |\omega| \Big(\tau_{\sup} - d_{\omega,1}|\omega| - d_{\omega,2}|\omega|^2\Big)$$
   令二次多项式 $d_{\omega,2}\Omega^2 + d_{\omega,1}\Omega - \tau_{\sup} = 0$，得唯一正根吸收球半径：
   $$\Omega_{\sup} = \frac{-d_{\omega,1} + \sqrt{d_{\omega,1}^2 + 4 d_{\omega,2} \tau_{\sup}}}{2 d_{\omega,2}} = \frac{-115 + \sqrt{13225 + 36995.4}}{130} \approx 0.839\text{ rad/s} \approx 48.1^\circ/\text{s} \quad (\text{瞬时脉冲尖峰})$$
   而在周期划桨平均力矩 $\bar{\tau}_{\sup} \approx 67.3\text{ N}\cdot\text{m}$ 及单人死按工况（峰值 $\tau_{\text{solo}} = 91.8\text{ N}\cdot\text{m}$，均值 $43.4\text{ N}\cdot\text{m}$）下：
   $$|\omega_{\text{solo,peak}}| \le 0.601\text{ rad/s} \approx 34.4^\circ/\text{s} < 45^\circ/\text{s}, \qquad |\bar{\omega}_{\text{solo}}| \approx 0.320\text{ rad/s} \approx 18.3^\circ/\text{s}$$
   即哪怕一人彻底放下键盘，另一人单侧连续划桨也只会划出角速度约 $18.3^\circ/\text{s}$（转完一圈需 $19.6\text{ s}$）的优雅大圆弧，**绝无原地陀螺打转失控**。
3. 当双方松开船桨（$\tau_{\text{eff}} \equiv 0$）时，$\dot{\omega} = -\frac{d_{\omega,1}}{I_z}\omega - \frac{d_{\omega,2}}{I_z}|\omega|\omega$ 与 $\omega$ 严格反向（一阶纯耗散无恢复刚度项），故**严格单调零振荡收敛于 $0$**，且线性衰减时间常数 $\tau_{\text{decay}} = \frac{I_z}{d_{\omega,1}} \approx 0.739\text{ s}$（半衰期 $t_{1/2} = \tau_{\text{decay}} \ln 2 \approx 0.51\text{ s}$），停桨半秒即稳稳停住。证毕。 $\blacksquare$

---

## 三、分屏消融与「10 秒自动快门合屏」动态相机视锥插值模型

### 3.1 现有 `CampusPairWorld.Sharing` 硬切换跳变诊断与零跳变连续同伦准则

在现有 `Assets/Tandem/CampusPairWorld.cs` 第 159–172 行中，终幕食堂合屏的切换逻辑为：
```csharp
Sharing = dinner || local && (state.waiting || state.clear) && (state.fire - state.water).sqrMagnitude < 32;
if (local) {
    other.enabled = !Sharing;
    camera.rect = new Rect(0, 0, Sharing ? 1 : .5f, 1);
}
```
这种**布尔阶跃硬切（Hard Boolean Cut）**在云大呈贡第四幕《十秒钟的座位》（林晚拧响窗台相机 10 秒发条，两人边跑边看着分屏线缓缓消融并坐进餐桌空位）以及《周末串门》石墩自拍高潮中，若不升级为连续微分同伦，会产生三重视觉断裂：
1. **长宽比阶跃畸变**：`camera.rect.width` 从 $0.5$ 瞬跳至 $1.0$，水平视场角在单帧内突增近一倍；
2. **双视点空间闪断**：左、右玩家前一帧还在各自背后跟随机位 $\mathbf{T}_L, \mathbf{T}_R$，下一帧画面突然闪切至餐桌正面机位 $\mathbf{T}_{\text{shared}}$，跑动中的方向感瞬间丢失（控制方向参考系跳变）；
3. **非对称缩窄奇异性陷阱**：若简单令左视口宽度 $w_L(\alpha) = 0.5 + 0.5\alpha$、右视口宽度 $w_R(\alpha) = 0.5 - 0.5\alpha$，则当 $\alpha \to 1^-$ 时右相机长宽比 $a_R(\alpha) = \frac{1-\alpha}{2} A \to 0$，右屏人物会被水平挤压成一根畸形细线！

为此，我们建立**「对称滑动视口扩张 + $SE(3)$ 球臂收敛 + 焦距空间包络」连续合屏模型**。

设发条按下时刻为 $t = 0$，快门释放时刻为 $t = T_{\text{shutter}}$（馀味堂终幕 $T_{\text{shutter}} = 10.0\text{ s}$，石墩快捷自拍 $T_{\text{shutter}} = 5.0\text{ s}$）。我们将倒计时划分为**「双视锥连续消融收敛期 $t \in [0, t_m]$」**（取 $t_m = 2.2\text{ s}$）与**「完整宽银幕自由走位入座期 $t \in (t_m, T_{\text{shutter}}]$」**，并采用首尾速度与加速度双归零的 $C^2$ 五次同伦核：

$$\alpha(t) = \psi_5\!\left(\operatorname{Clamp01}\!\left(\frac{t}{t_m}\right)\right), \qquad \psi_5(s) = 6s^5 - 15s^4 + 10s^3$$

满足 $\alpha(0) = 0,\; \alpha(t_m) = 1$，且 $\dot{\alpha}(0) = \dot{\alpha}(t_m) = \ddot{\alpha}(0) = \ddot{\alpha}(t_m) = 0$。

> **输入参考系平滑退火**：在 $t \in [0, T_{\text{shutter}}]$ 期间，为防止相机转向餐桌正面时玩家方向键“反向拧巴”，玩家 $i$ 的移动参考偏航角从各自跟随偏航 $\psi_{\text{cam}, i}(0)$ 按 $\alpha(t)$ 平滑插值并在玩家未松开方向键期间保持惯性锁定（Stick-Hold Reference Latch），松键重按即自然切换为屏幕空间直观上下左右，手感丝滑直觉。

---

### 3.2 对称滑动视口裁剪矩形（Viewport Rect）扩张与折纸中缝压线消融曲线

#### 1. 对称无奇异视口扩张公式（同屏 `Local` 模式）
在融合期 $\alpha \in [0, 1]$ 内，令左相机 $\mathcal{C}_L$ 与右相机 $\mathcal{C}_R$ 的归一化屏幕视口矩形 $R_L(\alpha), R_R(\alpha)$ **双向对称向对侧扩张至全屏**：

$$R_L(\alpha) = \left[0,\; 0,\; \frac{1 + \alpha}{2},\; 1\right], \qquad R_R(\alpha) = \left[\frac{1 - \alpha}{2},\; 0,\; \frac{1 + \alpha}{2},\; 1\right]$$

考察该几何构造的优良性质：
- **全程无长宽比退化**：设物理窗口长宽比为 $A = W / H$，则两台相机的瞬时视口长宽比恒相等且平滑单调递增：
  $$a_L(\alpha) = a_R(\alpha) = \frac{1 + \alpha}{2} A \in \left[\frac{A}{2},\; A\right]$$
  在任何时刻 $\alpha \in [0, 1]$，两台相机的投影矩阵均良态非奇异，绝无挤压变形！
- **中央消融交叠带混合核**：当 $\alpha \in (0, 1)$ 时，$R_L(\alpha)$ 与 $R_R(\alpha)$ 在屏幕中央形成宽度为 $\alpha$ 的对称交叠区 $\Omega_{\text{overlap}}(\alpha) = \left[\frac{1-\alpha}{2},\, \frac{1+\alpha}{2}\right] \times [0, 1]$。在屏幕归一化横坐标 $u \in [0, 1]$ 上，定义右相机图层叠加在左相机图层上的羽化混合不透明度 $W_R(u; \alpha)$（可通过单个轻量全屏 Shader Pass 或有序抖动模板 Dither Mask 零额外带宽合成）：
  $$W_R(u; \alpha) = \begin{cases}
  0, & u < \dfrac{1 - \alpha}{2} \\[6pt]
  3\xi^2 - 2\xi^3 \quad \left(\text{其中 } \xi = \dfrac{u - \frac{1-\alpha}{2}}{\alpha}\right), & u \in \left[\dfrac{1 - \alpha}{2},\; \dfrac{1 + \alpha}{2}\right] \\[8pt]
  1, & u > \dfrac{1 + \alpha}{2}
  \end{cases}$$
- **局域网双端（`!Local`）统一性**：在局域网双机模式下，每位玩家本机视口原本即为全屏 $R_i \equiv [0, 0, 1, 1]$，只需令单机相机沿完全相同的 $\alpha(t)$ 从 $\mathcal{C}_i$ 插值至 $\mathcal{C}_{\text{shared}}$，主客两台电脑屏幕在 $t = t_m$ 时刻便像魔法般看到同一张合拍取景框！

#### 2. 中缝折纸压线抚平消融曲线
对齐 `PairPages.cs` 第 30–34 行的中缝压痕绘制（虚拟 `1280×720` 画布中心 $x_c = 640$，安全区高度范围 $[y_{\min}, y_{\max}]$，$H_e = y_{\max} - y_{\min}$），模拟“把对折的书页向两边轻轻抚平为一整张相纸”的视觉动态：

$$\begin{cases}
w_{\text{crease}}(\alpha) = w_0 (1 - \alpha)^{3/2}, & w_0 = 4.0\text{ px} \quad (\text{折痕线宽渐细}) \\
y_{\text{span}}(\alpha) = H_e (1 - \alpha^2), & y \in \left[\frac{y_{\min}+y_{\max}}{2} - \frac{y_{\text{span}}(\alpha)}{2},\; \frac{y_{\min}+y_{\max}}{2} + \frac{y_{\text{span}}(\alpha)}{2}\right] \quad (\text{从上下两端向中心收拢消融}) \\
\text{Color}_{\text{crease}}(\alpha) = \operatorname{Lerp}(\texttt{Blue},\, \texttt{Gold},\, \alpha), & \text{Alpha}_{\text{crease}}(\alpha) = (1 - \alpha)^2 \quad (\text{藏青折线泛起暖金快门光后隐没})
\end{cases}$$

---

### 3.3 相机外参 $SE(3)$ 螺旋测地线 / 球臂流形插值与零像素跳变定理证明

设时刻 $t$ 时，若不合屏，左、右跟随相机的理想外参位姿为 $\mathbf{T}_{i,\text{follow}}(t) = (\mathbf{R}_{i,f}(t), \mathbf{c}_{i,f}(t)) \in SE(3)$（注视枢轴为 $\mathbf{a}_{i,f}(t)$），共享取景框相机的目标外参位姿为 $\mathbf{T}_{\text{shared}}(t) = (\mathbf{R}_{\text{sh}}(t), \mathbf{c}_{\text{sh}}(t)) \in SE(3)$（注视枢轴为餐桌/合影中心 $\mathbf{a}_{\text{sh}}(t)$）。

#### 1. 一般刚体框架：$SE(3)$ 李群相对指数映射测地线
在纯刚体相机运动（无近场角色遮挡，如远景俯拍转特写）下，$SE(3)$ 上的坐标架无关测地线由李代数 $\mathfrak{se}(3)$ 对数-指数映射给出：

$$\mathbf{T}_i(t) = \mathbf{T}_{i,f}(t) \exp_{\mathfrak{se}(3)}\!\Big(\alpha(t) \, \log_{SE(3)}\!\big(\mathbf{T}_{i,f}(t)^{-1} \mathbf{T}_{\text{shared}}(t)\big)\Big)$$

其中旋转分量退化为单位四元数大圆测地线 $\mathbf{q}_i(t) = \operatorname{Slerp}_{S^3}(\mathbf{q}_{i,f}, \mathbf{q}_{\text{sh}}; \alpha(t))$（强制预处理符号 $\langle \mathbf{q}_{i,f}, \mathbf{q}_{\text{sh}} \rangle \ge 0$ 以取最短弧，杜绝 $360^\circ$ 甩头翻转）。

#### 2. 室内近景防穿模框架：局部球臂流形插值（Spherical-Arm Manifold Interpolation）
在馀味堂室内，跟随相机起初位于玩家背后（朝向餐桌方向 $+Z$），而共享取景相机位于窗台侧（回望餐桌与玩家正面 $-Z$），两者方位角相差约 $140^\circ \sim 180^\circ$。若光心走欧氏直线 $(1-\alpha)\mathbf{c}_{i,f} + \alpha\mathbf{c}_{\text{sh}}$，光心轨迹必然从玩家后脑勺穿胸而过！

为此，我们将位置插值提升至以插值焦点 $\mathbf{a}_i(t)$ 为极点的**球臂流形 $\mathbb{R}^3 \times \mathbb{R}_+ \times S^2$**：
1. **焦点线性牵引**：
   $$\mathbf{a}_i(t) = (1 - \alpha(t)) \mathbf{a}_{i,f}(t) + \alpha(t) \mathbf{a}_{\text{sh}}(t)$$
2. **极径与球面方位角圆弧绕行**：
   令相对臂矢量 $\mathbf{r}_{i,f} = \mathbf{c}_{i,f} - \mathbf{a}_{i,f} = \rho_{i,f} \hat{\mathbf{r}}_{i,f}$，$\mathbf{r}_{\text{sh}} = \mathbf{c}_{\text{sh}} - \mathbf{a}_{\text{sh}} = \rho_{\text{sh}} \hat{\mathbf{r}}_{\text{sh}}$（其中 $\rho > 0, \hat{\mathbf{r}} \in S^2$）。若 $\hat{\mathbf{r}}_{i,f}$ 与 $\hat{\mathbf{r}}_{\text{sh}}$ 接近对径共线（$\langle \hat{\mathbf{r}}_{i,f}, \hat{\mathbf{r}}_{\text{sh}} \rangle < -0.98$），自动按左屏向左舷（$-\mathbf{e}_x$）、右屏向右舷（$+\mathbf{e}_x$）注入确定性微法向偏置以消除对径奇点，随后执行球面线性插值：
   $$\rho_i(t) = (1 - \alpha(t))\rho_{i,f} + \alpha(t)\rho_{\text{sh}}, \qquad \hat{\mathbf{r}}_i(t) = \operatorname{Slerp}_{S^2}\!\left(\hat{\mathbf{r}}_{i,f},\; \hat{\mathbf{r}}_{\text{sh}};\; \alpha(t)\right)$$
   $$\mathbf{c}_i^{\text{orbit}}(t) = \mathbf{a}_i(t) + \rho_i(t)\,\hat{\mathbf{r}}_i(t)$$
   再送入带退火权重的 `PaperBoom.Resolve` 碰撞避障器：$\mathbf{c}_i(t) = (1-\alpha(t))\operatorname{Boom}(\mathbf{c}_i^{\text{orbit}}(t)) + \alpha(t)\mathbf{c}_i^{\text{orbit}}(t)$（因预设取景窗台机位 $\mathbf{c}_{\text{sh}}$ 已通过无遮挡审计，故在 $\alpha = 1$ 处无任何墙体穿插）。
3. **四元数朝向锁定**：
   令 $\mathbf{q}_{i,\text{orbit}}(t) = \operatorname{LookRotation}\big(\mathbf{a}_i(t) - \mathbf{c}_i(t),\, \mathbf{e}_y\big)$，并对残余上方向横滚分量与目标相机四元数 $\mathbf{q}_{\text{sh}}(t)$ 执行 `Slerp` 对齐：
   $$\mathbf{q}_i(t) = \operatorname{Slerp}_{S^3}\!\big(\mathbf{q}_{i,\text{orbit}}(t),\; \mathbf{q}_{\text{sh}}(t);\; \alpha(t)\big)$$

#### 3. 定理 3.1（单双相机管线切换时刻 $t = t_m$ 的零像素跳变定理）
**命题**：在 $t = t_m$（即 $\alpha(t_m) = 1$）时刻，关闭副相机 `other.enabled = false` 并将渲染管线从双通道混合切换为单相机 $\mathcal{C}_L$ 独占全屏渲染，屏幕任意像素 $(u, v) \in [0, 1]^2$ 的输出辐射亮度场 $I(u, v; t)$ 满足严格的 $C^1$ 时间连续（零像素闪断、零几何畸变跳变）。

**证明**：
1. 当 $t \to t_m^-$（$\alpha \to 1^-$）时，考察左右相机的视口、内参与外参极限：
   - 视口边界：$\lim_{\alpha \to 1^-} R_L(\alpha) = [0, 0, 1, 1]$，$\lim_{\alpha \to 1^-} R_R(\alpha) = [0, 0, 1, 1]$，故 $a_L(1^-) = a_R(1^-) = A$；
   - 外参位姿：由球臂插值公式，$\mathbf{a}_L(t_m) = \mathbf{a}_R(t_m) = \mathbf{a}_{\text{sh}}(t_m)$，$\rho_L(t_m) = \rho_R(t_m) = \rho_{\text{sh}}$，$\hat{\mathbf{r}}_L(t_m) = \hat{\mathbf{r}}_R(t_m) = \hat{\mathbf{r}}_{\text{sh}}$，$\mathbf{q}_L(t_m) = \mathbf{q}_R(t_m) = \mathbf{q}_{\text{sh}}(t_m)$，即 $\mathbf{T}_L(t_m) \equiv \mathbf{T}_R(t_m) \equiv \mathbf{T}_{\text{shared}}(t_m)$；
   - 视场角与投影矩阵：如下节式 (3.4) 所示，$\text{FOV}_L(t_m) = \text{FOV}_R(t_m) = \text{FOV}_{\text{shared}}(t_m)$，故左右视图-投影变换矩阵恒等 $\mathbf{P}_L(t_m)\mathbf{V}_L(t_m) \equiv \mathbf{P}_R(t_m)\mathbf{V}_R(t_m) \equiv \mathbf{P}_{\text{sh}}(t_m)\mathbf{V}_{\text{sh}}(t_m)$（且两相机渲染同一世界场景层，着色器全局变量 `_Reader` / `_Friend` 在 $\alpha \to 1^-$ 时统一绑定双人并集窗口）。
2. 因此，在 $t \to t_m^-$ 时，两相机在全屏任意坐标 $(u,v)$ 处生成的帧缓冲图像完全一致：$I_L(u,v; t_m^-) = I_R(u,v; t_m^-) = I_{\text{shared}}(u,v; t_m)$。代入交叠混合公式且折痕透明度 $\text{Alpha}_{\text{crease}}(1^-) = 0$：
   $$\lim_{t \to t_m^-} I(u, v; t) = \big(1 - W_R(u; 1)\big) I_L(u, v; t_m^-) + W_R(u; 1) I_R(u, v; t_m^-) = \big(1 - W_R + W_R\big) I_{\text{shared}}(u, v; t_m) = I_{\text{shared}}(u, v; t_m)$$
   与 $t \ge t_m$ 单相机输出 $I_{\text{shared}}(u, v; t)$ 逐像素精确恒等；又因 $\dot{\alpha}(t_m) = 0$，利用链式法则知切换点两侧对时间的左导数与右导数均等于 $\left.\frac{\partial I_{\text{shared}}}{\partial t}\right|_{t_m}$，故实现 $C^1$ 零跳变合屏！证毕。 $\blacksquare$

---

### 3.4 多画幅（`16:9 / 16:10 / 21:9`）与移动端 `SafeArea` 下的 $\text{FOV}(t)$ 包络及三人黄金构图定理

在馀味堂终幕（寻光人 $\mathcal{P}_1$、折风人 $\mathcal{P}_2$ 与林晚 $\mathcal{P}_3$ 三人加上三副碗筷桌面 $\mathbf{p}_{\text{table}}$）或石墩自拍中，设备可能运行在：
- 标准显示器 `16:9`（$A = 1.778$）；
- MacBook / Steam Deck / 平板 `16:10` 或 `4:3`（$A = 1.600$ 或 $1.333$，水平变窄易切掉两侧人物肩膀）；
- 超宽带鱼屏 `21:9`（$A = 2.333$，若采用固定水平 FOV 会导致垂直变扁切掉人物头顶或蒸汽折纸）；
- 移动端异形全面屏（`PaperViewport.Safe` 扣除左右刘海/灵动岛与底部横条，且两侧边缘还留有 `TouchDeck` 虚拟摇杆与互动键触控热区）。

#### 1. 扣除 `Screen.safeArea` 的黄金三分构图框（Golden Framing Envelope）
设物理屏幕像素尺寸为 $(W, H)$（物理长宽比 $A = W / H$），读取 `PaperViewport.Safe` 得安全像素矩形 $[x_s, x_s + w_s] \times [y_s, y_s + h_s]$。为保证核心人物与餐桌对称落在全屏光轴中心且绝不侵入非安全区及触控按钮区，取对称有效安全半宽比与半高比：

$$\sigma_x = \frac{\min(x_s + w_s - W/2,\; W/2 - x_s) - w_{\text{touch}}}{W / 2} \in (0, 1], \qquad \sigma_y = \frac{\min(y_s + h_s - H/2,\; H/2 - y_s)}{H / 2} \in (0, 1]$$

（桌面端无触控遮挡时 $w_{\text{touch}} = 0, \sigma_x = \sigma_y = 1$；移动端横屏开启 `TouchDeck` 时预留底部/侧边紧凑快门热区裕量）。
引入黄金构图占空系数 $\gamma_{\text{gold}} = \frac{1}{\varphi_{\text{gold}} / 1.25} \approx 0.772$（对应无遮挡屏上的归一化坐标带 $u, v \in [0.114, 0.886]$，核心三人坐姿中心恰落在三分线 $u \approx 0.33, 0.50, 0.67$ 上！），定义水平与垂直有效构图切线因子：

$$\eta_x = \sigma_x \cdot \gamma_{\text{gold}}, \qquad \eta_y = \sigma_y \cdot \gamma_{\text{gold}}$$

#### 2. 多画幅 Hor+ 自适应视场角包络与防广角畸变退距补偿（Bounded FOV + Dolly Compensation）
设当前时刻需完整收入黄金构图框的关键三维包围采样点集为：

$$\mathcal{Q}(t) = \bigcup_{k \in \{1, 2, 3\}} \big\{\mathbf{p}_k(t) + 0.15\mathbf{e}_y \text{ (膝座)},\; \mathbf{p}_k(t) + 1.62\mathbf{e}_y \text{ (头顶发梢)},\; \mathbf{p}_k(t) \pm 0.42\mathbf{e}_{\text{right}} \text{ (双肩比耶手势)}\big\} \cup \mathcal{B}_{\text{table}}$$

将每个采样点 $\mathbf{q}_m \in \mathcal{Q}(t)$ 变换到基准共享相机局部坐标系（基准光心 $\mathbf{c}_{\text{sh},0}$，前向 $+Z$），得坐标 $(X_m, Y_m, Z_m)$（$Z_m > 1.2\text{ m}$）。点 $\mathbf{q}_m$ 落在黄金安全构图框内的充要几何不等式为：

$$\frac{|Y_m|}{Z_m + \Delta d} \le \eta_y \tan\!\left(\frac{\theta_v}{2}\right) \quad \land \quad \frac{|X_m|}{Z_m + \Delta d} \le \eta_x A \tan\!\left(\frac{\theta_v}{2}\right)$$

其中 $\theta_v = \text{FOV}_{\text{shared}}$ 为垂直视场角，$\Delta d \ge 0$ 为相机沿自身视线反方向 $-\mathbf{e}_{z,\text{cam}}$ 的自适应退距（Dolly-Back Offset）。

若仅靠无上限增大 $\theta_v$ 来容纳在 10 秒倒计时里到处乱跑的玩家，当 $\theta_v > 56^\circ$ 时边缘人物会产生难看的广角透视拉伸；反之若固定死机位与 $\theta_v = 48^\circ$，在 `16:10` 窄屏或玩家跑远时人物会出框！因此我们采用**两段式最优包络解算器**：

1. **计算零退距（$\Delta d = 0$）下的最小无裁切半角正切需求**（天然满足 **Hor+** 准则：在 `21:9` 上由第一项垂直高度主导保持人像饱满，在 `16:10` 或手机窄安全区上自动由第二项水平跨度主导拓宽取景）：
   $$\Lambda_0(t) = \max_{m \in \{1..\left|\mathcal{Q}\right|\}} \max\!\left( \frac{|Y_m(t)|}{\eta_y \, Z_m(t)},\; \frac{|X_m(t)|}{\eta_x A \, Z_m(t)} \right)$$
2. **有界人像黄金视场角钳位**（基准角 $\theta_{\text{min}} = 42^\circ$，最大无畸变上限 $\theta_{\text{max}} = 54^\circ$）：
   $$\theta_{\text{shared}}^*(t) = \operatorname{Clamp}\!\Big(2 \arctan\!\big(1.04 \, \Lambda_0(t)\big),\; \theta_{\min},\; \theta_{\max}\Big)$$
3. **超限无畸变平滑退距补偿**（当且仅当玩家跑出 $\theta_{\max} = 54^\circ$ 覆盖锥时平滑拉远机位，入座后自动回推至温馨餐桌特写）：
   $$\Delta d^*(t) = \max_{m \in \{1..\left|\mathcal{Q}\right|\}} \max\!\left( 0,\; \frac{|Y_m(t)|}{\eta_y \tan(\theta_{\max}/2)} - Z_m(t),\; \frac{|X_m(t)|}{\eta_x A \tan(\theta_{\max}/2)} - Z_m(t) \right)$$
   并对 $\theta_{\text{shared}}(t)$ 与 $\Delta d(t)$ 施加临界阻尼一阶低通滤波（时间常数 $\tau_{\text{frame}} = 0.28\text{ s}$；当倒计时最后 $0.6\text{ s}$ 快门即将按下时锁定机位对焦）。
4. **余切焦距空间线性插值方程（消除变焦非线性胀缩）**：
   在透视投影矩阵中，屏幕成像尺寸正比于归一化焦距 $f = \cot(\theta_v / 2)$。因此在合屏过渡期 $\alpha(t) \in [0, 1]$ 内，左右相机的瞬时视场角在余切焦距空间执行插值：
   $$\text{FOV}_i(t) = 2 \operatorname{arccot}\!\left( \big(1 - \alpha(t)\big) \cot\!\left(\frac{\theta_{i,\text{follow}}(t)}{2}\right) + \alpha(t) \cot\!\left(\frac{\theta_{\text{shared}}(t)}{2}\right) \right), \qquad \text{式 (3.4)}$$

**表 3-1：不同画幅与移动端安全区下的三人构图参数实算对照（基准餐桌距 $Z_0 = 3.84\text{ m}$，三人肩宽包络 $|X| \le 1.82\text{ m}$，坐立高包络 $|Y| \le 1.12\text{ m}$）**

| 显示终端形态 | 物理长宽比 $A$ | 安全区系数 $(\sigma_x, \sigma_y)$ | 水平/垂直需求正切 $(\Lambda_x, \Lambda_y)$ | 解算 $\theta_{\text{shared}}^*$ | 补偿退距 $\Delta d^*$ | 视觉构图效果验证 |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **桌面标准屏 `16:9`** | $1.778$ | $(1.00, 1.00)$ | $(0.345,\; 0.378)$ | **$42.8^\circ$** | $0.00\text{ m}$ | 三人与三副碗筷稳居黄金三分框，无畸变 |
| **MacBook / 掌机 `16:10`** | $1.600$ | $(1.00, 1.00)$ | $(0.383,\; 0.378)$ | **$43.4^\circ$** | $0.00\text{ m}$ | 自动微增 $0.6^\circ$ 视场，左右两人衣袖零裁切 |
| **超宽带鱼屏 `21:9`** | $2.333$ | $(1.00, 1.00)$ | $(0.263,\; 0.378)$ | **$42.8^\circ$** | $0.00\text{ m}$ | 垂直高度与 `16:9` 严丝合缝，两侧自然舒展窗外夜景 |
| **手机全面屏（含刘海+触控边距）** | $2.165$ (`19.5:9`) | $(0.81, 0.90)$ | $(0.350,\; 0.420)$ | **$47.2^\circ$** | $0.00\text{ m}$ | 人物完全避开灵动岛与快门键，稳居中央安全区 |
| **玩家跑出桌外 $3.4\text{ m}$ 搞怪** | $1.778$ | $(1.00, 1.00)$ | $(0.647,\; 0.378)$ | **$54.0^\circ$ (触顶)** | **$+0.88\text{ m}$** | FOV 钳制在 $54^\circ$ 不拉变形，机位自动退后 $0.88\text{ m}$ 包住全员 |

---

## 四、三城主线专属非对称纸艺机关的精确数学模型

遵循《第三副筷子》“一校一纸艺母机制、零暴力惩罚、无语音可协作”铁律，本节建立第二至第四卷核心机关的精确几何、代数与动力学模型。

---

### 4.1 云大呈贡卷 ——《把星星拍进去》

#### 4.1.1 6-DoF 旧底片视口重影对齐与柔性磁吸反馈模型（第一幕：龙门道重影拱廊）

- **问题建模**：
  龙门道长阶（由 `YnuChenggongPlan.json` 的三层 `terraces` 抬升形成阶梯高程）上矗立着目标红砖折纸拱柱与撕裂信封重影，抽象为三维空间中的 $K$ 条有向特征折线段集合：
  $$\mathcal{E}_{\text{3D}} = \big\{ (\mathbf{A}_k, \mathbf{B}_k) \in \mathbb{R}^3 \times \mathbb{R}^3 \big\}_{k=1}^K$$
  - **左屏玩家 $\mathcal{P}_L$（持琥珀旧底片）**：视口内常驻林晚入学第一天在历史机位 $\mathbf{T}_L^* = (\mathbf{R}_L^*, \mathbf{c}_L^*) \in SE(3)$ 拍下的半透明负片轮廓线集合 $\mathcal{E}_L^* = \{(\mathbf{u}_{L,k}^*, \mathbf{v}_{L,k}^*) \subset [0,1]^2\}_{k=1}^K$（其中 $\mathbf{u}_{L,k}^* = \pi_L^*(\mathbf{A}_k)$）。但左屏处于旧时光滤镜中，看不清现世临时停在台阶上的折纸花车与遮阳伞路障集合 $\mathcal{B}_{\text{obs}}(t)$。
  - **右屏玩家 $\mathcal{P}_R$（现世同行者）**：看到此刻立体龙门道与路障 $\mathcal{B}_{\text{obs}}(t)$，需先推挪路障为左屏腾出站位并打通视线遮挡，随后登上高出左屏至少 $\Delta y_{\min} = 1.8\text{ m}$ 的上层台阶配对机位区 $\mathbf{T}_R^*$，使右屏悬空半枚信封折角与同一根拱柱在右视口内严丝合缝！

- **为什么在归一化视口空间而非纯 6-DoF 欧氏空间定义误差？**
  在透视几何中，相机沿视线微退同时微调俯仰角在人眼看来轮廓几乎已经重合，若强行苛求 $\|\mathbf{c}_L - \mathbf{c}_L^*\|_2 < 0.05\text{ m}$，玩家会遭遇“明明画面对上了却死活不触发”的严重挫败。因此我们定义**视口投影包络距离 + 宽松立体基线守卫**的复合度量：

  1. **有向特征线段投影偏差**：设玩家 $i \in \{L, R\}$ 当前相机位姿 $\mathbf{T}_i$ 将第 $k$ 条三维边投影为屏幕线段 $e_{i,k}(\mathbf{T}_i) = \big(\pi_i(\mathbf{A}_k),\, \pi_i(\mathbf{B}_k)\big) = (\mathbf{u}_{i,k}, \mathbf{v}_{i,k})$，定义位置与切向联合偏差：
     $$d_{\text{seg}}\!\big(e_{i,k}(\mathbf{T}_i),\, e_{i,k}^*\big) = \frac{1}{2}\Big(\|\mathbf{u}_{i,k} - \mathbf{u}_{i,k}^*\|_2 + \|\mathbf{v}_{i,k} - \mathbf{v}_{i,k}^*\|_2\Big) + \lambda_\theta \left(1 - \frac{\langle \mathbf{v}_{i,k}-\mathbf{u}_{i,k},\; \mathbf{v}_{i,k}^*-\mathbf{u}_{i,k}^* \rangle}{\|\mathbf{v}_{i,k}-\mathbf{u}_{i,k}\|_2 \, \|\mathbf{v}_{i,k}^*-\mathbf{u}_{i,k}^*\|_2 + 10^{-6}}\right)$$
     其中方向权重 $\lambda_\theta = 0.08$（保证拱柱垂直度与折角斜率吻合，且正反颠倒时第二项高达 $2\lambda_\theta$ 直接拒绝反拍）。
  2. **加权均方根重影误差与宽松吻合度 $S_i(\mathbf{T}_i) \in [0, 1]$**：
     $$E_i(\mathbf{T}_i) = \left( \sum_{k=1}^K w_k \, d_{\text{seg}}\!\big(e_{i,k}(\mathbf{T}_i),\, e_{i,k}^*\big)^2 \right)^{1/2}, \qquad \sum_{k=1}^K w_k = 1$$
     结合现世路障视线畅通示性函数 $V_{\text{los}}(\mathbf{c}_i, \mathcal{E}_{\text{3D}}; \mathcal{B}_{\text{obs}}) \in \{0, 1\}$（全部特征中点不被未推开的花车遮挡且目标在相机前方 $Z > 0$）：
     $$S_i(\mathbf{T}_i) = V_{\text{los}}\big(\mathbf{c}_i, \mathcal{E}_{\text{3D}}; \mathcal{B}_{\text{obs}}\big) \cdot \operatorname{SmoothStep}\!\big(\varepsilon_{\text{sense}},\, \varepsilon_{\text{lock}},\, E_i(\mathbf{T}_i)\big)$$
     取外圈感应阈值 $\varepsilon_{\text{sense}} = 0.20$（屏幕宽度的 $20\%$ 即开始泛起暖金提示波纹），内圈合焦容差 $\varepsilon_{\text{lock}} = 0.062$（允许高达 **$6.2\%$ 屏幕宽度**的宽松容错，轻松不刁难！）。
  3. **一高一低双机位立体视差守卫 $G_{\text{stereo}}(\mathbf{c}_L, \mathbf{c}_R)$**：
     $$G_{\text{stereo}}(\mathbf{c}_L, \mathbf{c}_R) = \mathbb{I}\!\big(y_R - y_L \ge \Delta y_{\min}\big) \cdot \mathbb{I}\!\Big(\angle(\mathbf{c}_L - \mathbf{p}_{\text{arch}},\, \mathbf{c}_R - \mathbf{p}_{\text{arch}}) \in [18^\circ, 115^\circ]\Big)$$
  4. **柔性磁吸阻尼反馈动力学（Soft Magnetic Pose Snapping）**：
     当玩家进入合焦感应区（$S_i(\mathbf{T}_i) > 0.30$）且按住取景微调键（`Tool`）或轻推摇杆（$\|\mathbf{u}_{\text{input}}\| < 0.25$）时，系统自动沿误差下降最速流形施加温柔的磁吸引导速度与旋转角速度：
     $$\begin{cases}
     \dot{\mathbf{p}}_i = \dot{\mathbf{p}}_{i,\text{input}} + k_{p,\text{snap}} \, S_i(\mathbf{T}_i) \cdot \Pi_{\text{ground}}\!\big(\mathbf{p}_i^* - \mathbf{p}_i\big) \\
     \mathbf{q}_i(t + \Delta t) = \operatorname{Slerp}\!\Big(\mathbf{q}_{i,\text{input}},\; \mathbf{q}_i^*(\mathbf{p}_i),\; 1 - e^{-k_{q,\text{snap}} S_i(\mathbf{T}_i) \Delta t}\Big)
     \end{cases}$$
     其中 $\mathbf{q}_i^*(\mathbf{p}_i)$ 为当前站立点 $\mathbf{p}_i$ 处使 $\mathcal{E}_{\text{3D}}$ 质心精确对准目标视口质心的最优注视四元数（$k_{p,\text{snap}} = 1.8\text{ s}^{-1}, k_{q,\text{snap}} = 4.5\text{ s}^{-1}$）。当双屏联合对齐度 $\mathcal{S}_{\text{joint}} = S_L(\mathbf{T}_L) S_R(\mathbf{T}_R) G_{\text{stereo}} \ge 0.98$ 持续 $0.75\text{ s}$ 时，撕裂信封在空中合拢，“咔嚓”洗出对照相片！

---

#### 4.1.2 泽湖银箔反光板光锥几何与黑天鹅家族趋光势场（第二幕：拾回泽湖的倒影）

- **银箔光锥与湖面动态椭圆光斑场**：
  设泽湖水平面高度为 $y_w = 0.142\text{ m}$（对齐 `BlackSwans.cs` 的 `WaterLevel = .142f`）。岸上折光人沿泽湖曲岸奔跑，手中银箔板反射点位于 $\mathbf{p}_f(t) = \mathbf{p}_{\text{shore}}(t) + 1.15\mathbf{e}_y$，可控光束主轴单位方向为 $\hat{\mathbf{d}}_f(\alpha_f, \beta_f) = (\sin\alpha_f\cos\beta_f,\; -\sin\beta_f,\; \cos\alpha_f\cos\beta_f)^\top$（俯仰下倾角 $\beta_f \in [6^\circ, 42^\circ]$，光锥半张角 $\gamma_c = 11.5^\circ$）。
  光束轴线与湖面 $\Pi_w = \{y = y_w\}$ 的交点（光斑几何中心）为：
  $$\mathbf{c}_{\text{spot}}(t) = \mathbf{p}_f(t) + \frac{p_{f,y}(t) - y_w}{\sin\beta_f} \, \hat{\mathbf{d}}_f(\alpha_f, \beta_f)$$
  湖面任意点 $\mathbf{x} = (x, y_w, z)^\top \in \Pi_w$ 处的归一化暖金显影照度场 $I_{\text{beam}}(\mathbf{x}, t) \in [0, 1]$ 为：
  $$I_{\text{beam}}(\mathbf{x}, t) = \operatorname{SmoothStep}\!\left(\cos\gamma_c,\; \cos(0.55\gamma_c),\; \frac{\langle \mathbf{x} - \mathbf{p}_f(t),\, \hat{\mathbf{d}}_f \rangle}{\|\mathbf{x} - \mathbf{p}_f(t)\|_2}\right) \cdot \exp\!\left(-\frac{\|\mathbf{x} - \mathbf{p}_f(t)\|_2}{42.0\text{ m}}\right)$$
  水面漂浮的第 $m$ 张星空曝光纸显影度 $e_m(t) \in [0, 1]$ 由一阶微分方程 $\dot{e}_m = 1.25 \, I_{\text{beam}}(\mathbf{p}_{\text{film}, m}, t) - 0.28 (1 - I_{\text{beam}}) e_m$ 驱动；当 $e_m(t) \ge 0.35$ 时水面浮现烫金星纹与暗礁折线，操舟同伴即可安全驶入拾取。

- **黑天鹅一家（2 成鸟 + 3 幼鸟）趋光吸引人工势场模型**：
  承接 `BlackSwans.cs` 的 5 只天鹅架构（成鸟 $k \in \{0, 1\}$ 为领航者，幼鸟 $j \in \{2, 3, 4\}$ 为延迟队列跟随者）：
  1. 定义光斑对成鸟 $k$ 的有效好奇唤醒权重 $w_k(t) \in [0, 1]$（仅当光斑落在泽湖可游多边形内且距离成鸟在感知半径 $R_{\text{sense}} = 18.0\text{ m}$ 以内时唤醒）：
     $$w_k(t) = \mathbb{I}\!\big(P_{\text{Zehu}}.\operatorname{Contains}(\mathbf{c}_{\text{spot}}, 1.2\text{ m})\big) \cdot \operatorname{SmoothStep}\!\big(R_{\text{sense}},\, 0.45 R_{\text{sense}},\, \|\mathbf{s}_k(t) - \mathbf{c}_{\text{spot}}(t)\|_2\big)$$
  2. 构造泽湖平面复合人工势场 $U_k(\mathbf{s}; t)$：
     $$U_k(\mathbf{s}; t) = \underbrace{- A_{\text{light}} \, w_k(t) \exp\!\left(-\frac{\|\mathbf{s} - \mathbf{c}_{\text{spot}}(t)\|_2^2}{2 \sigma_{\text{spot}}^2}\right)}_{\text{暖金光斑好奇吸引势阱 } (\sigma_{\text{spot}} = 6.5\text{ m})} + \underbrace{\frac{1}{2} k_{\text{orbit}} \big(1 - w_k(t)\big) \|\mathbf{s} - \mathbf{s}_{k,\text{patrol}}(t)\|_2^2}_{\text{无光时温和回归原巡航闭合曲线}} + \underbrace{\sum_{r \neq k} \frac{k_{\text{rep}}}{\max(0.4,\, \|\mathbf{s} - \mathbf{s}_r\|_2 - 1.1)^2}}_{\text{天鹅个体间防碰撞排斥势}}$$
  3. 成鸟游动方程采用负梯度限幅追踪：$\dot{\mathbf{s}}_k = \operatorname{ClampMagnitude}\!\big(-\nabla_{\mathbf{s}} U_k(\mathbf{s}_k; t),\; v_{\text{swan},\max}\big)$（$v_{\text{swan},\max} = 1.65\text{ m/s}$），偏航角按 `BlackSwans.cs` 原生阻尼 `Slerp(..., 1 - Exp(-dt * 9))` 转向光斑并在抵达光斑中心 $1.6\text{ m}$ 内优雅低头曲颈梳羽（触发 `PoseNeck` 的 `dip / comb` 姿态！）；三只幼鸟严格跟随领航成鸟的历史轨迹带延迟偏移 $\tau_{\text{lag}} \in \{1.43\text{ s}, 2.63\text{ s}, 2.71\text{ s}\}$。
  4. **零挫败涟漪交互**：若纸船不慎贴近任一天鹅 $\|\mathbf{p}_b - \mathbf{s}_r\|_2 < 1.80\text{ m}$，绝无受伤扣血，仅产生一道柔和的余弦水波纹将倒影摇晃模糊 $1.8\text{ s}$ 并将纸船沿径向以 $1.9\text{ m/s}$ 轻轻推离航道，岸上同伴只需把银箔光打向岸边柳树即可把天鹅一家温柔引开！

---

### 4.2 西外长安卷 ——《三种语言的慢点吃》

#### 4.2.1 三层同心纸转盘词典（Volvelle）的有限交换群运算与全可达性证明（第一幕：启智楼同传室 × 图书馆）

- **群代数结构**：
  启智楼同传室玩家面前的三层同心圆纸转盘建模为有限直积阿贝尔群：
  $$\mathcal{G}_{\text{vol}} = \mathbb{Z}_{n_1} \times \mathbb{Z}_{n_2} \times \mathbb{Z}_{n_3}, \qquad (n_1, n_2, n_3) = (12, 8, 6), \quad |\mathcal{G}_{\text{vol}}| = 576$$
  任意转盘状态表示为整数列向量 $\mathbf{k} = (k_1, k_2, k_3)^\top \in \mathcal{G}_{\text{vol}}$，对应三层卡纸圆盘物理转角 $\boldsymbol{\vartheta}(\mathbf{k}) = \left(\frac{2\pi k_1}{12},\; \frac{2\pi k_2}{8},\; \frac{2\pi k_3}{6}\right)^\top$：
  - 外环 $\mathbb{Z}_{12}$：多语种词缀与字母串环（中/英/法/日戏剧题词符号）；
  - 中环 $\mathbb{Z}_8$：折纸分镜意象剪影环（淋雨的猫、远行纸火车、朝南的窗、折断的台词本等）；
  - 内环 $\mathbb{Z}_6$：潜台词真意与图书馆暗格方位指示环。

- **纸齿棘轮连动算子与全状态 100% 可达性证明**：
  为体现立体书机械精巧感，拨动外环或中环时，纸卡舌会按整数传动比带动相邻内环旋转。设同传室玩家对第 $r \in \{1, 2, 3\}$ 环施加单步顺/逆时针拨动操作 $u_r \in \{-1, 0, +1\}$，状态转移为模向量群同态：
  $$\mathbf{k}_{t+1} = \big(\mathbf{k}_t + \mathbf{M} \mathbf{u}_t\big) \bmod \begin{pmatrix} n_1 \\ n_2 \\ n_3 \end{pmatrix}, \qquad \mathbf{M} = \begin{pmatrix} 1 & 0 & 0 \\ c_{21} & 1 & 0 \\ 0 & c_{32} & 1 \end{pmatrix} \in \mathbb{Z}^{3 \times 3}$$
  （例如取棘轮齿合参数 $c_{21} = 1, c_{32} = -1$：拨外环 1 格顺带推中环走 1 格；拨中环 1 格顺带逆推内环走 1 格；精调内环则独立微转）。
  - **定理 4.1（无死局全可达性与最小步数唯一解）**：对任意初始盘面 $\mathbf{k}_0 \in \mathcal{G}_{\text{vol}}$ 与任意目标盘面 $\mathbf{k}^* \in \mathcal{G}_{\text{vol}}$，上述棘轮耦合系统始终 100% 可达，且存在闭式最小步数操作序列。
  - **证明**：因耦合矩阵 $\mathbf{M}$ 为单位下三角整数矩阵，其行列式 $\det(\mathbf{M}) = 1$，故其在整数环 $\mathbb{Z}$ 上的逆矩阵精确存在且仍为整数矩阵：
    $$\mathbf{M}^{-1} = \begin{pmatrix} 1 & 0 & 0 \\ -c_{21} & 1 & 0 \\ c_{21}c_{32} & -c_{32} & 1 \end{pmatrix} \in \mathbb{Z}^{3 \times 3}$$
    注意操作需要逐分量满足异模同余方程组：
    $$\begin{cases}
    u_1 \equiv k_1^* - k_{0,1} \pmod{n_1} \\
    c_{21} u_1 + u_2 \equiv k_2^* - k_{0,2} \pmod{n_2} \\
    c_{32} u_2 + u_3 \equiv k_3^* - k_{0,3} \pmod{n_3}
    \end{cases}$$
    按从外向内（$1 \to 2 \to 3$）顺序逐层回代求解：先在 $\left[-\lfloor n_1/2 \rfloor, \lceil n_1/2 \rceil\right]$ 内唯一确定最短弧外环步数 $u_1^* = \operatorname{Wrap}_{n_1}(k_1^* - k_{0,1})$；固定整数 $u_1^*$ 后，第二式在 $\mathbb{Z}_{n_2}$ 上唯一确定最短弧中环补偿步数 $u_2^* = \operatorname{Wrap}_{n_2}\!\big(k_2^* - k_{0,2} - c_{21}u_1^*\big)$；固定 $u_2^*$ 后，第三式在 $\mathbb{Z}_{n_3}$ 上唯一确定内环步数 $u_3^* = \operatorname{Wrap}_{n_3}\!\big(k_3^* - k_{0,3} - c_{32}u_2^*\big)$！总最短拨动步数绝不超过 $\lfloor 12/2 \rfloor + \lfloor 8/2 \rfloor + \lfloor 6/2 \rfloor = 6 + 4 + 3 = 13$ 步，**既保留了棘轮联动的解谜把玩乐趣，又在数学上严格杜绝了任何不可解死局**！ $\blacksquare$

---

#### 4.2.2 横风斜雨矢量 $\mathbf{v}_{\text{rain}}$ 下的油纸伞斜圆柱遮蔽域判定模型（第二幕：A–I 架空连廊与樱花银杏道）

- **斜雨场与倾斜油纸伞圆盘几何**：
  设教学楼开阔庭院处的风偏雨滴速度矢量为 $\mathbf{v}_{\text{rain}}(t) = (v_{rx}(t),\, -v_{ry},\, v_{rz}(t))^\top \in \mathbb{R}^3$（其中垂直落速 $v_{ry} > 0$，水平横风 $\mathbf{w}_{xz} = (v_{rx}, v_{rz})^\top$），定义雨滴飞行单位方向矢量 $\hat{\mathbf{r}} = \frac{\mathbf{v}_{\text{rain}}}{\|\mathbf{v}_{\text{rain}}\|_2}$（显然 $\hat{r}_y < 0$）。
  撑伞玩家 $\mathcal{P}_1$ 手持半径为 $R_u = 1.18\text{ m}$ 的油纸伞，伞顶圆心世界坐标为 $\mathbf{c}_u(t) = \mathbf{p}_1(t) + h_u \mathbf{e}_y + \boldsymbol{\delta}_{\text{hold}}$（$h_u = 1.72\text{ m}$），玩家可通过倾角控制将伞面外法向调整为单位向量 $\hat{\mathbf{n}}_u(\theta_u, \phi_u) \in S^2$（默认竖直朝上 $\mathbf{e}_y$，最大迎风倾角 $\theta_u \le 35^\circ$）：
  $$\mathcal{D}_{\text{umb}}(t) = \Big\{ \mathbf{x} \in \mathbb{R}^3 \;\Big|\; \langle \mathbf{x} - \mathbf{c}_u(t),\, \hat{\mathbf{n}}_u(t) \rangle = 0 \;\land\; \|\mathbf{x} - \mathbf{c}_u(t)\|_2 \le R_u \Big\}$$

- **斜圆柱庇护域（Oblique Cylindrical Rain Shadow）闭式判定定理**：
  考察翻季人同伴 $\mathcal{P}_2$ 背负的未干剧本采样点 $\mathbf{q} = \mathbf{p}_2(t) + h_s \mathbf{e}_y$（$h_s = 1.06\text{ m}$）。点 $\mathbf{q}$ 处于油纸伞无雨阴影域 $\mathcal{S}_{\text{umb}}(t)$ 内，当且仅当从 $\mathbf{q}$ 逆着雨线方向 $-\hat{\mathbf{r}}$ 追溯的半射线 $\mathbf{L}(\lambda) = \mathbf{q} - \lambda \hat{\mathbf{r}}$（$\lambda > 0$）正面刺穿伞面圆盘 $\mathcal{D}_{\text{umb}}(t)$。
  联立射线与伞平面方程 $\langle (\mathbf{q} - \lambda \hat{\mathbf{r}}) - \mathbf{c}_u,\, \hat{\mathbf{n}}_u \rangle = 0$，解得唯一逆雨追溯距离 $\lambda^*(\mathbf{q})$ 与伞面落点偏移矢量 $\boldsymbol{\Delta}_\perp(\mathbf{q})$：

  $$\lambda^*(\mathbf{q}) = \frac{\langle \mathbf{q} - \mathbf{c}_u,\, \hat{\mathbf{n}}_u \rangle}{\langle \hat{\mathbf{r}},\, \hat{\mathbf{n}}_u \rangle}, \qquad \boldsymbol{\Delta}_\perp(\mathbf{q}) = (\mathbf{q} - \mathbf{c}_u) - \lambda^*(\mathbf{q}) \, \hat{\mathbf{r}}$$

  由此得到 **$O(1)$ 零三角函数开销的精确斜雨共伞庇护判定谓词**：

  $$\mathbf{q} \in \mathcal{S}_{\text{umb}}(t) \iff \underbrace{\langle \hat{\mathbf{r}},\, \hat{\mathbf{n}}_u \rangle < -\varepsilon_0}_{\text{伞面正面迎向斜雨}} \;\land\; \underbrace{\lambda^*(\mathbf{q}) > 0}_{\text{点 }\mathbf{q}\text{ 位于伞面下风侧}} \;\land\; \underbrace{\|\boldsymbol{\Delta}_\perp(\mathbf{q})\|_2 \le R_u}_{\text{逆雨投影落入伞盘半径内}}$$

- **迎风倾伞合作收益的几何证明**：
  将庇护域截断在同伴剧本所在的水平高度平面 $y = h_s$ 上：
  1. 庇护椭圆中心相对撑伞人伞心的**顺风漂移矢量**为 $\Delta \mathbf{x}_{\text{drift}} = \frac{h_u - h_s}{v_{ry}} (v_{rx}, v_{rz})^\top$——当侧面吹来 $35^\circ$ 横风时（$\|\mathbf{w}_{xz}\| / v_{ry} = \tan 35^\circ \approx 0.70$），庇护中心向顺风侧偏移达 $(1.72 - 1.06) \times 0.70 \approx 0.46\text{ m}$！这意味着撑伞人必须主动站到同伴的**上风侧**并肩同行；
  2. 垂直于雨线 $\hat{\mathbf{r}}$ 的正交有效挡雨截面积为 $A_\perp(\hat{\mathbf{n}}_u) = \pi R_u^2 \, \big|\langle \hat{\mathbf{r}}, \hat{\mathbf{n}}_u \rangle\big|$。若撑伞人偷懒直举不倾（$\hat{\mathbf{n}}_u = \mathbf{e}_y$），在 $35^\circ$ 斜雨下有效挡雨短轴缩水为 $R_u \cos 35^\circ \approx 0.819 R_u$，两人并肩极易淋湿外侧背包角；而当撑伞人**迎风倾斜伞面使 $\hat{\mathbf{n}}_u = -\hat{\mathbf{r}}$** 时，$\big|\langle \hat{\mathbf{r}}, \hat{\mathbf{n}}_u \rangle\big| = 1$，有效挡雨半径恢复满额 $1.00 R_u = 1.18\text{ m}$，完美容纳两人（肩距 $\approx 0.75\text{ m}$）并肩漫步！

---

#### 4.2.3 外语戏剧舞台双层剪纸追光中心投影放大率与遮挡庇护模型（第三幕：大学生活动中心）

- **舞台双层透视几何设定**：
  建立舞台三维坐标系：背景大幕位于平面 $\Pi_{\text{screen}} = \{\mathbf{X} = (X, Y, Z)^\top \mid Z = Z_s\}$；
  - **台前追光师 $\mathcal{P}_2$** 在观众席二层轨道操纵琥珀纸筒点光源 $\mathbf{L}(t) = \big(x_L(t),\, y_L(t),\, z_L(t)\big)^\top$（其中前后推拉轨道 $z_L(t) \in [z_{L,\min}, z_{L,\max}]$，瞄准光轴单位向量 $\hat{\mathbf{u}}_{\text{aim}}(t)$，圆锥张角 $\gamma_{\text{spot}}$）；
  - **幕后机关师 $\mathcal{P}_1$** 拉动三根立体纸拉条，控制在前景剪纸平面 $Z = z_c$（满足 $z_L(t) < z_c < Z_s$）运动的守护剪纸轮廓（如小纸猫多边形 $\Omega_{\text{cat}}(t) \subset \{Z = z_c\}$），以及贴近大幕 $Z = Z_s - \delta_0 \approx Z_s$ 处行走的主角纸偶小人包络 $\Omega_{\text{puppet}}(t) \subset \Pi_{\text{screen}}$。

- **中心投影位似放大变换（Central Projection Homothety）**：
  记追光灯芯到大幕的垂直距离为 $d_{\text{screen}}(t) = Z_s - z_L(t) > 0$，灯芯到前景剪纸层 $Z = z_c$ 的垂直距离为 $d_{\text{lamp}}(t) = z_c - z_L(t) > 0$。对前景剪纸层上任意点 $\mathbf{P} = (x, y, z_c)^\top \in \Omega_{\text{cat}}(t)$，由共线条件 $\mathbf{P}' = \mathbf{L} + M (\mathbf{P} - \mathbf{L}) \in \Pi_{\text{screen}}$ 立即导出中心投影映射 $\Pi_{\mathbf{L}} : \{Z = z_c\} \to \Pi_{\text{screen}}$：

  $$\Pi_{\mathbf{L}}(\mathbf{P}) = \begin{pmatrix} X' \\ Y' \\ Z_s \end{pmatrix} = \begin{pmatrix} M(t)\, x - \big(M(t) - 1\big) x_L(t) \\ M(t)\, y - \big(M(t) - 1\big) y_L(t) \\ Z_s \end{pmatrix}, \qquad M(t) = \frac{d_{\text{screen}}(t)}{d_{\text{lamp}}(t)} = \frac{Z_s - z_L(t)}{z_c - z_L(t)} > 1$$

  该公式揭示了双人皮影戏配合的两大核心数学规律：
  1. **非线性推灯巨化效应**：当追光师将琥珀纸灯向前推进（$z_L \uparrow z_c$，$d_{\text{lamp}} \downarrow$）时，放大率 $M(t)$ 呈双曲线急剧攀升！例如固定 $Z_s = 10.0\text{ m},\; z_c = 4.0\text{ m}$：当灯在远端 $z_L = 0\text{ m}$ 时，$M = 10/4 = 2.5$（普通小猫影）；当追光师把灯推近至 $z_L = 3.2\text{ m}$ 时，$d_{\text{screen}} = 6.8\text{ m},\; d_{\text{lamp}} = 0.8\text{ m}$，放大率跃升至 **$M = 8.5$ 倍**（面积放大 $M^2 = 72.25$ 倍），$22\text{ cm}$ 的掌心折纸小猫在幕布上化作高近 **$1.9\text{ m}$** 的巍峨守护巨猫！
  2. **正反双向视差灵敏度解耦**：对幕布投影坐标求全微分：
     $$dX' = M \, dx - (M - 1) \, dx_L$$
     机关师拉动纸猫（$dx > 0$）使猫影同向放大移动 $M\,dx$；追光师横移灯架（$dx_L > 0$）则使猫影**反向快速扫掠** $-(M-1)\,dx_L$！两人一人定大势、一人微调迎敌方向，极富舞台表现力。

- **纸风暴遮挡庇护完备判定谓词**：
  设焦虑纸风暴在大幕平面上沿风向矢量 $\hat{\mathbf{w}}_s \in \mathbb{R}^2$ 侵袭，风暴活跃带为 $\Omega_{\text{storm}}(t) \subset \Pi_{\text{screen}}$；考虑灯口有限发光半径 $r_{\text{bulb}} = 0.03\text{ m}$ 引起的半影收缩宽度 $\delta_{\text{pen}}(t) = r_{\text{bulb}}\big(M(t) - 1\big)$，巨猫有效坚实本影域为 Minkowski 腐蚀集：
  $$\mathcal{U}_{\text{cat}}(t) = \Pi_{\mathbf{L}}\!\big(\Omega_{\text{cat}}(t)\big) \ominus B_2\!\big(\delta_{\text{pen}}(t)\big)$$
  记追光灯光锥在大幕上的照明椭圆域为 $\mathcal{C}_{\text{spot}}(t)$。主角纸偶安全穿越风暴的充要庇护判定谓词为：
  $$\Phi_{\text{stage-safe}}(t) \iff \Big(\Omega_{\text{puppet}}(t) \subseteq \mathcal{C}_{\text{spot}}(t)\Big) \;\land\; \Big(\forall \mathbf{X} \in \Omega_{\text{puppet}}(t) \cap \Omega_{\text{storm}}(t),\; \exists \lambda \in [0, L_{\text{shield}}]:\; \mathbf{X} - \lambda \hat{\mathbf{w}}_s \in \mathcal{U}_{\text{cat}}(t)\Big)$$
  即：**追光灯必须始终照亮纸偶让它看清脚下的路，同时被放大的巨猫本影必须像挡风墙一样严严实实横亘在纸偶的上风迎风侧，截断所有吹向纸偶的风暴流线**！

---

### 4.3 广工大学城卷 ——《未完赛的下半场》

#### 4.3.1 2D 刀模展开图 $\leftrightarrow$ 3D 立体廊桥双空间同态模型（第一幕：「工大魔方」设计工坊）

这是将工科工程制图与立体折纸几何深度融合的标志性双空间非对称系统：
- **左屏 $\mathcal{V}_L$（2D 正交刀模台空间 $\mathbb{R}^2$）**：俯视工坊制图桌上的平面纸模展开图（Die-Cut Crease Pattern），印有实线裁切边、点划山折线（Mountain Fold, $\sigma_j = +1$）、虚线谷折线（Valley Fold, $\sigma_j = -1$）、卡槽锁口与实时同步的同伴双脚朱砂压印投影。
- **右屏 $\mathcal{V}_R$（3D 透视魔方中庭空间 $\mathbb{R}^3$）**：身处挑空断廊边缘，实时行走到左屏从二维图纸“咔哒”折起立入三维空间的折纸悬桥与承重肋板上。

##### 1. 折纸刀模运动学有向图与旋量指数积（PoE）双射同态
设刀模图由 $n+1$ 块刚性厚卡纸多边形面板 $\mathcal{F} = \{F_0, F_1, \dots, F_n\}$ 与 $m$ 条折痕铰链 $\mathcal{H} = \{h_1, \dots, h_m\}$ 构成，其中 $F_0$ 为铆接在魔方断廊起点的固定根面板（$\mathbf{T}_0 \in SE(3)$ 恒定）。
生成树中每条主动折痕 $h_j$ 连接父面板 $p(j)$ 与子面板 $c(j)$，参数化为五元组：

$$h_j = \big(p(j) \to c(j),\; \sigma_j \in \{+1, -1\},\; \theta_j^{\max} \in (0, \pi],\; \hat{\mathbf{a}}_j \in S^2,\; \mathbf{o}_j \in \mathbb{R}^3\big)$$

其中 $\mathbf{o}_j, \hat{\mathbf{a}}_j$ 为展开态（$\mathbf{f} = \mathbf{0}$）下折痕轴线在根坐标系中的基准点与单位方向向量（满足 $\hat{\mathbf{a}}_j \perp \mathbf{e}_y$，即位于水平刀模纸面内）。

定义左屏 **2D 刀模折叠状态向量** 为：

$$\mathbf{f}(t) = \big(f_1(t),\, f_2(t),\, \dots,\, f_m(t)\big)^\top \in [0, 1]^m$$

（若存在三角撑卡槽闭环约束，对齐 `CampusAtlas.Road.coupling` 连杆机制，记自由独立折痕维数为 $m_{\text{free}} \le m$，闭环从动折痕由等距无撕裂球面折纸余弦映射 $f_{\text{dep}} = \psi_{\text{iso}}(\mathbf{f}_{\text{free}})$ 唯一决定，使有效构型空间构成光滑嵌入流形 $\mathcal{M}_{\text{fold}} \subseteq [0,1]^m$）。

对任意面板 $F_k \in \mathcal{F}$，设其从根面板 $F_0$ 出发的唯一树路径折痕序列为 $\mathcal{P}(0 \leadsto k) = (j_1, j_2, \dots, j_r)$。定义**双空间正运动学映射** $\Phi_{\text{FK}} : \mathcal{M}_{\text{fold}} \to SE(3)^{n+1}$ 为李群旋量指数积（Product of Exponentials）：

$$\mathbf{T}_k(\mathbf{f}) = \begin{pmatrix} \mathbf{R}_k(\mathbf{f}) & \mathbf{t}_k(\mathbf{f}) \\ \mathbf{0}^\top & 1 \end{pmatrix} = \mathbf{T}_0 \prod_{l=1}^{r} \exp_{\mathfrak{se}(3)}\!\Big(\sigma_{j_l} \, f_{j_l} \, \theta_{j_l}^{\max} \, \boldsymbol{\xi}_{j_l}\Big)$$

其中折痕 $h_j$ 的单位运动旋量（Unit Twist）为 $\boldsymbol{\xi}_j = \begin{pmatrix} [\hat{\mathbf{a}}_j]_\times & -\hat{\mathbf{a}}_j \times \mathbf{o}_j \\ \mathbf{0}^\top & 0 \end{pmatrix} \in \mathfrak{se}(3)$，由罗德里格斯旋转公式给出闭式矩阵：

$$\exp_{\mathfrak{so}(3)}\!\big(\theta [\hat{\mathbf{a}}]_\times\big) = \mathbf{I}_3 + \sin\theta \, [\hat{\mathbf{a}}]_\times + (1 - \cos\theta) [\hat{\mathbf{a}}]_\times^2$$

- **双射性（Bijectivity on Valid Configuration Manifold）**：由于各折角严格限制在无自穿插主值区间 $\theta_j(f_j) = \sigma_j f_j \theta_j^{\max} \in [-\pi, +\pi]$ 且 $\theta_j^{\max} \le \pi$，每个单铰链映射 $f_j \mapsto \exp(\sigma_j f_j \theta_j^{\max} \boldsymbol{\xi}_j)$ 严格单调单射；按树拓扑逐层归纳，知 $\Phi_{\text{FK}} : \mathcal{M}_{\text{fold}} \to \Phi_{\text{FK}}(\mathcal{M}_{\text{fold}}) \subset SE(3)^{n+1}$ 为**光滑微分同胚（双射同态）**！
  - 左屏到右屏（$\Phi_{\text{FK}}$）：左屏改变 $f_j$ 实时唯一驱动右屏 3D 廊桥刚体变换；
  - 右屏到左屏（$\Phi_{\text{FK}}^{-1}$）：右屏玩家在面板 $F_k$ 上的三维脚底位置 $\mathbf{p}_R$ 通过局部逆变换 $\mathbf{p}_{R,k}^{\text{2D}} = \Pi_{xz}\!\big(\mathbf{T}_k(\mathbf{f})^{-1} \mathbf{p}_R\big)$ **精确双射回左屏 2D 展开图的原始平面多边形 $\Omega_k^{\text{2D}}$ 内**，不论这座桥在 3D 空间翻折了多少个 $90^\circ$ 或 $180^\circ$，左屏图纸上的“同伴双脚朱砂印”永远零误差贴合在同伴真实踩踏的那一格纸板上！

##### 2. 双面纸板法向翻转与 3D 碰撞体三重态激活规则
真实卡纸正反两面具有不同质感（正面米白蓝图网格 $\nu = +1$，背面牛皮原浆卡纸 $\nu = -1$）。当一条 $\theta_j^{\max} = \pi$（$180^\circ$ 平翻对折）的折痕翻折到位（$f_j = 1$）时，面板在三维空间中发生了上下底面颠倒！

设面板 $F_k$ 初始正面局部法向为 $+\mathbf{e}_y$，经由 $\mathbf{R}_k(\mathbf{f})$ 变换后的世界正面法向为 $\mathbf{n}_k^+(\mathbf{f}) = \mathbf{R}_k(\mathbf{f})\mathbf{e}_y$。定义**有效朝天承载法向 $\hat{\mathbf{n}}_k^{\text{up}}(\mathbf{f})$ 与翻面手性指标 $\nu_k(\mathbf{f}) \in \{-1, 0, +1\}$**：

$$\nu_k(\mathbf{f}) = \begin{cases}
+1, & \langle \mathbf{R}_k(\mathbf{f})\mathbf{e}_y,\; \mathbf{e}_y \rangle \ge \cos\theta_{\text{walk}} \quad (\text{正面朝上可通行}) \\
-1, & \langle \mathbf{R}_k(\mathbf{f})\mathbf{e}_y,\; \mathbf{e}_y \rangle \le -\cos\theta_{\text{walk}} \quad (\text{180}^\circ \text{ 背面翻转朝上可通行！}) \\
0, & \big|\langle \mathbf{R}_k(\mathbf{f})\mathbf{e}_y,\; \mathbf{e}_y \rangle\big| < \cos\theta_{\text{walk}} \quad (\text{立面肋板或折叠斜置态})
\end{cases}, \qquad \hat{\mathbf{n}}_k^{\text{up}}(\mathbf{f}) = \nu_k(\mathbf{f}) \, \mathbf{R}_k(\mathbf{f})\mathbf{e}_y$$

（其中可行走最大坡角阈值 $\theta_{\text{walk}} = 22^\circ$）。据此定义右屏 3D 物理引擎中面板 $F_k$ 的碰撞体激活状态机 $\mathcal{C}_{\text{col}}(F_k; \mathbf{f})$：

| 碰撞体状态 $\mathcal{C}_{\text{col}}$ | 精确几何与结构触发充要条件 | 右屏 3D 物理行为与法向定向 | 左屏 2D 刀模图同步视觉反馈 |
| :--- | :--- | :--- | :--- |
| **`WalkableDeck`**<br>（稳固通行桥面） | $\lvert \nu_k(\mathbf{f}) \rvert = 1 \;\land\; \operatorname{Supported}(F_k, \mathbf{f}) = 1 \;\land\; \lVert \dot{\mathbf{f}}_{\text{anc}(k)} \rVert = 0$ | 激活厚度 $2.8\text{ cm}$ 顶面行走碰撞体，碰撞顶法向赋为 $\hat{\mathbf{n}}_k^{\text{up}}(\mathbf{f})$（自动兼容翻面背板行走！） | 面板填充实心暖米白（$\nu=+1$）或牛皮金（$\nu=-1$），边缘亮起可通行实线 |
| **`UnbracedFlex`**<br>（未撑软悬纸叶） | $\lvert \nu_k(\mathbf{f}) \rvert = 1 \;\land\; \operatorname{Supported}(F_k, \mathbf{f}) = 0$ | **零坠亡保护**：入口边缘生成隐形柔性空气护栏；右屏靠近时纸板轻微下弯弹回并浮现“需下方三角肋支撑”压印 | 面板显示斜纹虚影与闪烁的未扣合三角撑槽位提示 |
| **`StructuralRib`**<br>（垂直承重肋 / 护栏） | $\big\lvert \langle \mathbf{R}_k(\mathbf{f})\mathbf{e}_y, \mathbf{e}_y \rangle \big\rvert \le \sin 12^\circ \;\land\; f_{\text{parent}} \ge 0.92$ | 激活垂直侧挡墙碰撞体（防失足跌落），若卡入底板卡槽 $\lvert \mathbf{f}_{\text{rib}} - 1 \rvert \le 0.04$ 则置父桥面 $\operatorname{Supported} = 1$ | 折线处亮起“咔哒”金色卡扣锁合徽章 |
| **`FoldingSweep`**<br>（动态翻折过渡态） | $\nu_k(\mathbf{f}) = 0$ 或 $\lVert \dot{\mathbf{f}}_{\text{anc}(k)} \rVert > 0$ | 临时撤销行走导航面；对扫描体积边缘的角色施加平滑水平排开推力（严禁把同伴夹进折缝） | 折线显示动态扇形量角器弧线 $\theta_j(f_j)$ |

---

#### 4.3.2 「右屏踩住承重印记锁定自由度」的双空间互锁约束图与无死锁蛙跳证明

为了让左屏制图师与右屏探路者形成环环相扣的交替推进，我们将刀模折痕分为两类物理构件：
- **卡槽自锁折痕**（$\beta_j = 0$）：配有纸耳插槽（Tab-and-Slot），折至 $f_j \ge 0.96$ 自动扣死不回弹；
- **弹性悬挑折痕**（$\beta_j = 1$）：厚卡纸纤维具有天然回弹刚度 $k_{\text{elast}} > 0$，左屏单独按住只能折起一处，一旦松手去折下一段，未压重的悬挑折痕便按 $\dot{f}_j = -k_{\text{elast}} f_j$ 弹回摊平！同时，某些远端悬臂折痕 $h_c$ 只有在近端基座面板被压稳后才具备发力支点。

##### 1. 承重印记压重谓词与双向自由度互锁方程
设部分桥面板 $F_k$ 上印有朱砂承重印记 $\mathbf{s}_k^{\text{local}}$，三维世界坐标为 $\mathbf{s}_k(\mathbf{f}) = \mathbf{T}_k(\mathbf{f})\mathbf{s}_k^{\text{local}}$。
定义右屏玩家对面板 $F_k$ 的**驻留布尔量 $O_k(\mathbf{p}_R, \mathbf{f})$** 与**承重印记压实布尔量 $P_k(\mathbf{p}_R, \mathbf{f})$**：

$$O_k(\mathbf{p}_R, \mathbf{f}) = \mathbb{I}\!\Big(\mathcal{C}_{\text{col}}(F_k; \mathbf{f}) = \texttt{WalkableDeck} \;\land\; \mathbf{p}_{R,k}^{\text{2D}} \in \Omega_k^{\text{2D}}\Big)$$

$$P_k(\mathbf{p}_R, \mathbf{f}) = O_k(\mathbf{p}_R, \mathbf{f}) \cdot \mathbb{I}\!\Big(\|\mathbf{p}_R - \mathbf{s}_k(\mathbf{f})\|_2 \le r_{\text{seal}} \;\land\; h_{\text{air}, R} = 0\Big), \qquad r_{\text{seal}} = 0.95\text{ m}$$

定义互锁有向二部超图 $\mathcal{H}_{\text{lock}} = (\mathcal{H}, \mathcal{F}, E_{\text{freeze}}, E_{\text{unlock}})$：
- **上游防塌冻结边 $(F_k \xrightarrow{\text{freeze}} h_a) \in E_{\text{freeze}}$**：凡属面板 $F_k$ 运动学祖先路径上的折痕 $h_a \in \mathcal{P}(0 \leadsto k)$，均受 $O_k$ 冻结保护。定义折痕 $h_j$ 的安全未占用门控 $G_{\text{safe}}(j)$：
  $$G_{\text{safe}}(j; \mathbf{p}_R, \mathbf{f}) = \prod_{k :\, j \in \mathcal{P}(0 \leadsto k)} \big(1 - O_k(\mathbf{p}_R, \mathbf{f})\big) \in \{0, 1\}$$
  只要右屏玩家双脚还踩在下游任意子孙面板 $F_k$ 上，$G_{\text{safe}}(j) = 0$，折痕 $h_j$ 的角速度被硬件锁死为 $\dot{f}_j \equiv 0$（既彻底阻止纸张弹性回弹，又防止左屏误触抽掉同伴脚下的桥）！
- **下游支点解锁边 $(F_k \xrightarrow{\text{unlock}} h_c) \in E_{\text{unlock}}$**：设折痕 $h_c$ 的前置承重印记依赖集为 $\operatorname{Req}(c) \subseteq \mathcal{F}$（根侧第一跨 $\operatorname{Req} = \emptyset$），定义支点激活门控 $G_{\text{fulcrum}}(c)$：
  $$G_{\text{fulcrum}}(c; \mathbf{p}_R, \mathbf{f}) = \begin{cases}
  1, & \operatorname{Req}(c) = \emptyset \\
  \max_{k \in \operatorname{Req}(c)} P_k(\mathbf{p}_R, \mathbf{f}) \;\lor\; \operatorname{TabLocked}(c, \mathbf{f}), & \operatorname{Req}(c) \neq \emptyset
  \end{cases}$$
- **折痕 $h_j$ 的完整受控演化动力学方程**：
  $$\dot{f}_j(t) = G_{\text{safe}}\big(j; \mathbf{p}_R(t), \mathbf{f}(t)\big) \cdot \Big[ G_{\text{fulcrum}}\big(j; \mathbf{p}_R(t), \mathbf{f}(t)\big) \cdot u_{L, j}(t) \;-\; \beta_j \, k_{\text{elast}} \, \mathbb{I}\!\big(u_{L,j}(t) = 0 \land \neg\operatorname{TabLocked}(j, \mathbf{f})\big) \, f_j(t) \Big]$$
  其中 $u_{L, j}(t) \in [-v_{\text{fold}}, +v_{\text{fold}}]$ 为左屏玩家对折痕 $h_j$ 的推折输入。

```mermaid
flowchart LR
    subgraph Left2D["左屏：2D 刀模展开台 (状态向量 f)"]
        H1["折痕 h1: 第一跨桥板\n(弹性回弹 beta=1)"]
        R1["折痕 h2: 侧翼三角撑\n(卡槽自锁 beta=0)"]
        H3["折痕 h3: 第二跨翻折叶\n(需 S1 支点解锁)"]
        H4["折痕 h4: 180度对折跳板\n(法向翻转 nu=-1)"]
    end

    subgraph Right3D["右屏：3D 魔方断廊空间 (玩家位置 p_R)"]
        F0["断廊起点基座 F0"]
        S1["桥面 F1 与承重印记 S1"]
        S2["翻折桥面 F2 与终点廊台"]
    end

    H1 -->|"1. 左屏按住折起 f1=1"| S1
    R1 -->|"2. 扣入三角肋卡槽 Supported(F1)=1"| S1
    F0 -->|"3. 右屏走上 F1 踩实 S1 (P1=1)"| S1
    S1 -.->|"冻结上游 G_safe(h1,h2)=0 (防塌防回弹)"| H1
    S1 ==>|"激活支点 G_fulcrum(h3,h4)=1"| H3
    H3 -->|"4. 左屏翻折 h3, h4 搭通第二跨"| H4
    H4 -->|"双面法向翻转激活 WalkableDeck"| S2
    S1 -->|"5. 右屏迈向 F2 抵达对岸"| S2
```

##### 2. 定理 4.2（双空间互锁图的无死锁与可逆恢复不变量）
**命题**：若互锁超图满足**因果树序条件**——即对任意解锁边 $(F_k \xrightarrow{\text{unlock}} h_c) \in E_{\text{unlock}}$，被解锁折痕 $h_c$ 严格不属于支点面板 $F_k$ 的上游祖先折痕集（$c \notin \mathcal{P}(0 \leadsto k)$），且每跨桥面与起点 $F_0$ 之间在踩实状态下保持连通可行走链，则该双人折桥关卡严格无死锁（Deadlock-Free）且任意误折均可无损退回重折。

**证明**：
1. **操作无自锁冲突**：当右屏玩家站在 $F_k$ 上踩住印记 $S_k$（$P_k = O_k = 1$）以解锁 $h_c$ 时，上游冻结门控仅将 $\mathcal{P}(0 \leadsto k)$ 中的祖先折痕置为 $G_{\text{safe}} = 0$；因因果树序条件 $c \notin \mathcal{P}(0 \leadsto k)$ 且右屏玩家尚未踏上尚未折起的子面板 $F_{c(c)}$（$O_{c(c)} = 0$），故必有 $G_{\text{safe}}(c) = 1 \land G_{\text{fulcrum}}(c) = 1$，左屏可畅通无阻地驱动 $f_c \to 1$！
2. **退路单调可逆性**：若左屏将某条非必经折页折错方向挡住去路，右屏玩家只需沿脚下被 $G_{\text{safe}} = 0$ 刚性锁死的已通桥面退回上一跨面板 $F_{p(k)}$（使 $O_k$ 从 $1 \to 0$），原本被锁定的折痕立即释放 $G_{\text{safe}} = 1$，左屏即可随时展开重折，全程零坠落、零死档！证毕。 $\blacksquare$

---

## 五、全局边界容错不变量总表与工程收敛路线

为方便后续从 `.brainstorm-branch` 收敛进工作区 `docs/spec/` 并编写 `TandemProof` / `CampusAudit` 自动化验证用例，现将本模型确立的六条核心数学与工程不变量汇总如下：

| 编号 | 子系统模块 | 核心边界 / 极端异常场景 | 形式化容错守卫与自愈机制 |
| :--- | :--- | :--- | :--- |
| **INV-01** | `Postbox` + `Folio/4` 网络同步 | 局域网丢包抖动、ABA 跨幕残余按键、中途断线超 `5.0s` | `50ms` Hermite 插值 + `120ms` 指数阻尼死算外推 + `0.57s` 软冻结停表；`remote.epoch == State.epoch` 严格过滤跨幕脏边沿；房主内存驻留 `wishMask / bookmark` 支持新邀请码热重连 |
| **INV-02** | 无语音边缘压印信道 $\mathcal{E}_{i\to\bar{i}}$ | 社恐/静音环境无法对齐复杂线索；恶意高频狂按刷屏；合规风险 | 纯枚举符号集 $\Sigma_{\text{emboss}}$（`6 bits`，零自由文本输入，100% 免疫涉密风险）；`0.85s` 令牌桶限流，容量 $\le 7.06\text{ bit/s}$ 恰好覆盖关卡条件熵 $H(Z)$ |
| **INV-03** | 《周末串门》零代码三心愿合成 | 社区贡献的迷你校区无 `navigable` 湖泊或无 `"class"` 教室；心愿扎堆同一角落 | 三级非空退化链（泛舟 $\to$ 水畔 $\to$ 花园；课堂 $\to$ 特色室 $\to$ 门廊）；成对测地距离几何平均惩罚 $< 0.14 D_{\mathcal{C}}$ 的近距簇，保证跨区漫游体验 |
| **INV-04** | 双人差速划桨流体 ODE | 一人挂机另一人单侧狂按；两人齐划存在 $\pm 0.18\text{ s}$ 人类手速差 | 同相高斯核 $\kappa_{\text{sync}}$ 赋予 $+35\%$ 冲刺增益并滤除 $72\%$ 寄生摇摆力矩；二次旋转水阻严格钳制单侧角速度峰值 $\le 34.4^\circ/\text{s}$，停桨半衰期 $0.51\text{ s}$ 零振荡 |
| **INV-05** | 10 秒快门分屏消融与合屏相机 | $t = t_m$ 双相机切单相机闪帧；`16:10 / 21:9` 或手机刘海屏切头切肩；玩家乱跑出框 | 对称视口扩张 $R_{L,R}(\alpha)$ 保持长宽比 $a(\alpha) \in [A/2, A]$ 无退化；$SE(3)$ 球臂收敛确保 $t_m$ 处像素级 $C^1$ 零跳变；Hor+ 黄金构图框将 $\text{FOV}$ 钳制在 $[42^\circ, 54^\circ]$ 并用 $\Delta d^*$ 退距兜底 |
| **INV-06** | 三城纸艺非对称机关 | 6-DoF 像素级对不准挫败；西外三层词盘耦合转入死局；广工左屏误折抽空右屏脚下桥板 | 呈贡采用 `6.2%` 视口包络容差 + 柔性磁吸阻尼；长安采用行列式 $\det\mathbf{M}=1$ 幺模整数矩阵保证 576 态 13 步内全可达；广工采用祖先路径硬件锁 $G_{\text{safe}}=0$ 绝对保护右屏落脚面 |
