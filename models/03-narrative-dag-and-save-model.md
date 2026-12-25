# 跨校叙事图代数与多校区存档隔离形式化模型

> **文档定位**：《折纸高校（Origami Campus）》跨校书信宇宙、单人百校《一校三笺》、校史馆「白卡 × 米笺」双色溯源机制及多模式·多校区正交存档系统的底层数学契约与不变量证明。  
> **工程基线对齐**：严格锚定现有 Unity 核心源码 `LocalRecords.cs`、`LegacyRecords.cs`、`CampusServices.cs`、`CampusPackages.cs`、`CampusSupper.cs`、`CampusArchive.cs`、`ExploreArchive.cs`、`SaveArchive.cs`、`TandemBook.cs`、`AfterClass.cs`、`Postcards.cs` 与 `PlayerProfile.cs`。

---

## 零、全域符号体系与工程基线公理（Preliminaries & Codebase Anchors）

在展开四部分形式化模型前，首先将工程代码中的核心实体抽象为精确的代数对象：

1. **校区目录全集 $\mathcal{C}$ 与唯一作用域映射 $\mathrm{scope}$**：
   由 `CampusServices.Catalog`（`schema = 3`）给出有限可扩展校区集合 $\mathcal{C} = \{c_0, c_1, \dots, c_{N-1}\}$。每个校区服务项 $c \in \mathcal{C}$ 携带：
   - 学校标识 $\mathrm{schoolId}(c) \in \mathcal{I}_{\text{school}}$ 与校区服务标识 $\mathrm{id}(c) \in \mathcal{I}_{\text{service}}$，二者均受正则语言 $\mathcal{L}_{\text{slug}} = \mathtt{\backslash A[a\text{-}z0\text{-}9\text{-}]\{1,24\}\backslash z}$ 约束（绝不含路径分隔符 `/`、`\` 或相对跳转 `..`）；
   - 场景名 $\mathrm{scene}(c) \in \mathcal{I}_{\text{scene}}$（如 `Xiasha`、`Jiaogong`、`Tonglu`、`GdutDxc`、`YnuChenggong`、`XisuChangan`、`XisuYanta`）；
   - 作用域二元组 $\mathrm{scope}(c) = \mathrm{schoolId}(c) \mathbin{\Vert} \texttt{"/"} \mathbin{\Vert} \mathrm{id}(c)$（例如 `zjs/xiasha`、`ynu/ynu-chenggong`、`xisu/xisu-changan`、`gdut/gdut-dxc`）。

   **公理 0.1（作用域单射性 / Scope Injectivity）**：由 `CampusServices.Parse` 中的唯一性校验 `!ids.Add(s.id)`，映射 $\mathrm{id}: \mathcal{C} \to \mathcal{I}_{\text{service}}$ 为单射，故作用域映射 $\mathrm{scope}: \mathcal{C} \to \mathcal{I}_{\text{school}} \times \mathcal{I}_{\text{service}}$ 严格为**单射（Injective）**：
   $$\forall A, B \in \mathcal{C},\quad A \neq B \implies \mathrm{scope}(A) \neq \mathrm{scope}(B)$$

2. **档案隔离根空间 $\mathcal{R}(p)$**：
   由 `LocalRecords.Profile()` 解析命令行参数 `-foldprofile <p>`（$p \in \mathtt{[A\text{-}Za\text{-}z0\text{-}9]\{1,40\}}$ 或缺省 $\epsilon$）：
   $$\mathcal{R}(p) = \begin{cases} \mathsf{SaveParent}/\texttt{OrigamiCampus/Player} & \text{若 } p = \epsilon \quad (\mathrm{Prefix} = \epsilon) \\ \mathsf{SaveParent}/\texttt{OrigamiCampus/Foldbook.QA.}p & \text{若 } p \neq \epsilon \quad (\mathrm{Prefix} = \texttt{"Foldbook.QA."}p\texttt{"."}) \end{cases}$$
   任一会话的读写均严格封闭在单一根树 $\mathcal{R}(p)$ 内，QA 自动化验收与真实玩家存档在文件系统层零交集。

3. **游戏模式集 $\mathcal{M}$**：
   对应 `CampusMode` 枚举 $\mathcal{M} = \{\mathsf{Explore}, \mathsf{Duo}, \mathsf{Story}\}$，其中每个校区 $c$ 允许进入的模式子集由声明式谓词 $\mathrm{Allows}(c, m) \in \mathbb{B}$ 判定。

---

## 一、跨校书信宇宙的「软继承状态半格（Soft-Inheritance Epistolary Semilattice）」模型

针对双人跨校主线长卷 **《第三副筷子》** 的四城十六幕（下沙《末班车前》、呈贡《把星星拍进去》、长安《三种语言的慢点吃》、大学城《未完赛的下半场》）以及未来第 $5 \sim N$ 所社区高校自由挂载的开放式书信单元卷，必须在数学上同时满足两个看似张力的目标：
- **情感连续性**：上一座城市在食堂点过的晚饭，真实改变寄往下一座城市的信件寒暄、餐桌纪念摆件与借阅证长桌拼画；
- **零拓扑锁死**：玩家以任意顺序安装/卸载校区包、以任意顺序游玩各卷、或重玩旧卷改选晚饭，绝不产生前置死锁、空包异常或抹除他校已解锁进度。

### 1.1 单元卷局部状态空间 $\Sigma_c$、底元 $\bot$ 与纤维化半格构造

设挂载了双人书信单元卷的校区集合为 $\mathcal{C}_{\text{ep}} \subseteq \mathcal{C}$。当前四城主线子集为：
$$\mathcal{C}_4 = \{c_1:\texttt{zjs/xiasha},\; c_2:\texttt{ynu/ynu-chenggong},\; c_3:\texttt{xisu/xisu-changan},\; c_4:\texttt{gdut/gdut-dxc}\} \subseteq \mathcal{C}_{\text{ep}}$$

#### 定义 1.1（单卷局部状态空间 $\Sigma_c$ — 严格对齐 `TandemRecord`）
在 `TandemBook.cs` 与 `AfterClass.cs` 中，单卷双人剧本包含 $4$ 幕（`chapter` $\in \{0,1,2,3\}$）、每幕 $2$ 拍（`bookmark` $\in \{0,1\}$），共 $8$ 个合作站点，并在终幕第 $8$ 站（`Activity.Supper`）根据双人投票 $(v_A, v_B) \in \{0,1\}^2$ 生成结局编码 `supper = s.ending + 1` $\in \{1,2,3\}$。据此，定义任意校区 $c \in \mathcal{C}_{\text{ep}}$ 的局部有效状态集 $\Sigma_c$ 为：

1. **解锁进度链 $(P_c, \le_P)$**：
   令 $P_c = \{0, 1, 2, \dots, 8\}$，赋予自然数全序 $0 <_P 1 <_P \dots <_P 8$。其与 `TandemRecord` 三元组 `(chapter, bookmark, complete)` 的双射 $\nu: \mathrm{ValidTandemTriple} \xrightarrow{\sim} P_c$ 定义为：
   $$\nu(h, b, \mathit{fin}) = \begin{cases} 2h + b \in \{0,\dots,7\} & \text{若 } \mathit{fin} = \mathsf{false},\; h \in \{0,1,2,3\},\; b \in \{0,1\} \\ 8 & \text{若 } \mathit{fin} = \mathsf{true},\; h = 3 \end{cases}$$
   （精确编码源码校验不变量 `!result.complete || result.chapter == 3`）。

2. **晚饭信物选择集 $D_c$**：
   令 $D_c = \{0, 1, 2, 3\}$，对应 `TandemRecord.supper`：
   - $d_c = 0$：尚未完成终幕盖饭盒（仅在 $p_c < 8$ 时出现）；
   - $d_c = 1$（同选甲菜，$v_A = v_B = 0$）：如 $c_1$ 同选 `云苑热汤`、$c_2$ 同选 `小锅米线`、$c_3$ 同选 `油泼扯面`、$c_4$ 同选 `鲜虾肠粉`；
   - $d_c = 2$（同选乙菜，$v_A = v_B = 1$）：如 $c_1$ 同选 `过桥米线`、$c_2$ 同选 `玫瑰鲜花饼`、$c_3$ 同选 `红豆铜锣烧`、$c_4$ 同选 `艇仔粥`；
   - $d_c = 3$（异菜拼桌，$v_A \neq v_B$）：如 $c_1$ 一人热汤一人米线。

3. **局部封缄纪元 $e_c \in \mathbb{N}$ 与状态集 $\Sigma_c$**：
   由于玩家在 $p_c = 8$ 后重玩终幕可改选菜品（$1, 2, 3$ 之间为平权覆写而非数值大小覆盖），引入单调递增的封缄纪元计数器 $e_c \in \mathbb{N}$（初始未通关时 $e_c = 0$，每次终幕成功盖上饭盒执行 $e_c \leftarrow e_c + 1$；对既有 `edition = 1` 无 `sealEpoch` 字段的旧存档，反序列化时无损映射为 $e_c = \mathbb{I}[p_c = 8]$）：
   $$\Sigma_c = \Bigl(\{0,1,\dots,7\} \times \{0\} \times \{0\}\Bigr) \;\cup\; \Bigl(\{8\} \times \{1,2,3\} \times \mathbb{N}^+\Bigr)$$
   记状态分量为 $\sigma_c = (p_c, d_c, e_c) \in \Sigma_c$，投影算子分别为 $\pi_P(\sigma_c) = p_c$、$\pi_D(\sigma_c) = d_c$、$\pi_E(\sigma_c) = e_c$。

#### 定义 1.2（底元扩展 $\widehat{\Sigma}_c$ 与跨校信物半格 $\mathcal{T}$）
引入底元 $\bot$ 表示**“校区 $c$ 的扩展包未安装，或校区 $c$ 的双人卷存档尚未创建”**，令 $\widehat{\Sigma}_c = \Sigma_c \cup \{\bot\}$（约定 $\pi_P(\bot) = -1$，$\pi_D(\bot) = 0$，$\pi_E(\bot) = -1$）。在 $\widehat{\Sigma}_c$ 上定义偏序 $\preceq_c$：
- $\forall x \in \widehat{\Sigma}_c,\; \bot \preceq_c x$；
- 对 $(p, d, e), (p', d', e') \in \Sigma_c$：
  $$(p, d, e) \preceq_c (p', d', e') \iff (p < p') \;\lor\; (p = p' \land e < e') \;\lor\; (p = p' \land e = e' \land d \le d')$$

由此，$(\widehat{\Sigma}_c, \preceq_c, \sqcup_c, \bot)$ 构成一个**全序有底并半格（Bounded Join-Semilattice）**，其并运算 $x \sqcup_c y = \max_{\preceq_c}(x, y)$ 满足结合律、交换律、幂等律与底元单位律（$x \sqcup_c \bot = x$）。

跨全宇宙所有双人叙事校区的**全局跨校信物状态空间**定义为直积半格：
$$\mathcal{T} = \prod_{c \in \mathcal{C}_{\text{ep}}} \widehat{\Sigma}_c, \qquad \boldsymbol{\tau} = (\tau_c)_{c \in \mathcal{C}_{\text{ep}}} \in \mathcal{T}$$
分量并运算定义为 $(\boldsymbol{\tau} \sqcup \boldsymbol{\tau}')_c = \tau_c \sqcup_c \tau'_c$，全局最小底元为 $\boldsymbol{\bot} = (\bot, \bot, \dots)$。同时定义**解锁进度遗忘同态（Progress Forgetful Semilattice Homomorphism）**：
$$\Phi_P : (\mathcal{T}, \sqcup) \to \left(\prod_{c \in \mathcal{C}_{\text{ep}}} (\{-1, 0, \dots, 8\}, \max),\; \sqcup_P\right), \qquad \Phi_P(\boldsymbol{\tau}) = \bigl(\pi_P(\tau_c)\bigr)_{c \in \mathcal{C}_{\text{ep}}}$$
显然 $\Phi_P(\boldsymbol{\tau} \sqcup \boldsymbol{\tau}') = \Phi_P(\boldsymbol{\tau}) \sqcup_P \Phi_P(\boldsymbol{\tau}')$。

---

### 1.2 双图解耦（准入图 $G_{\text{gate}}$ vs. 回响图 $G_{\text{echo}}$）与投影算子 $\Pi_c(\boldsymbol{\tau})$

传统线性叙事引擎将“剧情引用关系”与“关卡解锁前置关系”混为同一张图，一旦做成四城闭环就会死锁，一旦缺包就会断链。本模型通过**双图彻底正交解耦**消解该矛盾：

1. **关卡准入依赖有向图 $G_{\text{gate}} = (\mathcal{C}_{\text{ep}}, E_{\text{gate}})$**：
   规定**零硬前置公理** $E_{\text{gate}} = \emptyset$。即任意校区 $c \in \mathcal{C}_{\text{ep}}$ 的可进入谓词仅取决于本地包就绪态：
   $$\mathsf{CanEnter}_{\mathsf{Duo}}(c) \iff \mathrm{Allows}(c, \mathsf{Duo}) \;\land\; \mathrm{CampusPackages.Ready}(\mathrm{scene}(c))$$
   与 $\boldsymbol{\tau}$ 中任何其他分量 $\tau_{c'}$（$c' \neq c$）恒无关！

2. **书信回响引用有向图 $G_{\text{echo}} = (\mathcal{C}_{\text{ep}}, E_{\text{echo}})$**：
   有向边 $(u \to c) \in E_{\text{echo}}$ 表示校区 $c$ 的表现层会温柔呼应来自前驱校区 $u$ 的信物。在《第三副筷子》四城长卷中：
   $$E_{\text{echo}}^{(4)} = \{(c_1 \to c_2),\; (c_2 \to c_3),\; (c_3 \to c_4),\; (c_4 \to c_1)\}$$
   注意 $E_{\text{echo}}^{(4)}$ 构成一条**有向哈密顿闭环**（广州西三食堂的平局计分表回寄杭州下沙，四城拼合完整立体长桌画），而第 $N$ 所社区高校 $c_N$ 可附加任意入边 $(u \to c_N)$ 或独立为孤立点（$N_{\text{echo}}^-(c_N) = \emptyset$）。之所以 $G_{\text{echo}}$ 含环却绝无死锁，是因为 $E_{\text{echo}}$ **仅作用于无状态纯表现投影算子 $\Pi_c$，绝不反作用于状态转移守卫**。

```mermaid
flowchart LR
    subgraph GateGraph["准入依赖图 G_gate (零前置离散图: E_gate = Empty)"]
        direction TB
        G1["c1: 浙工商·下沙 (末班车前)"]
        G2["c2: 云大·呈贡 (把星星拍进去)"]
        G3["c3: 西外·长安 (三种语言的慢点吃)"]
        G4["c4: 广工·大学城 (未完赛的下半场)"]
        GN["cN: 第 N 所社区高校 (开放单元卷)"]
    end

    subgraph EchoGraph["书信回响图 G_echo (纯表现层投影引用环)"]
        direction LR
        E1["c1: 下沙\ntau_c1 in Sigma_c1 U {bot}"]
        E2["c2: 呈贡\nPi_c2(tau)"]
        E3["c3: 长安\nPi_c3(tau)"]
        E4["c4: 大学城\nPi_c4(tau)"]
        EN["cN: 社区新卷\nPi_cN(tau)"]

        E1 -- "rho(c1, tau_c1): 热汤/米线/双城拼贴/Default" --> E2
        E2 -- "rho(c2, tau_c2): 小锅米线/鲜花饼/十秒合照/Default" --> E3
        E3 -- "rho(c3, tau_c3): 油泼扯面/铜锣烧/三语词卡/Default" --> E4
        E4 -- "rho(c4, tau_c4): 鲜虾肠粉/艇仔粥/平局计分表 -> 四城长桌合页" --> E1
        E1 -. "可选软引用 (缺省回退 Default)" .-> EN
    end
```

#### 定义 1.3（安全信物提取器 $\rho$ 与表现投影算子 $\Pi_c$）
对任意前驱校区 $u \in \mathcal{C}_{\text{ep}}$，定义**安全信物提取全函数** $\rho : \mathcal{C}_{\text{ep}} \times \widehat{\Sigma}_u \to \Omega_{\text{hook}} = \{\mathsf{Default}, 1, 2, 3\}$：
$$\rho(u, \tau_u) = \begin{cases} \mathsf{Default} & \text{若 } \tau_u = \bot \;\lor\; \pi_P(\tau_u) < 8 \\ \pi_D(\tau_u) \in \{1, 2, 3\} & \text{若 } \tau_u \neq \bot \;\land\; \pi_P(\tau_u) = 8 \end{cases}$$

对当前游玩校区 $c \in \mathcal{C}_{\text{ep}}$，记其主书信前驱为 $u_c \in N_{\text{echo}}^-(c) \cup \{\bot\}$（若无前驱则记 $\rho(\bot, \bot) = \mathsf{Default}$）。定义校区 $c$ 的**表现投影算子** $\Pi_c : \mathcal{T} \to \mathcal{V}_c = \mathcal{L}_c^{\text{open}} \times \mathcal{O}_c^{\text{table}} \times \mathcal{A}^{\text{album}}$：
$$\Pi_c(\boldsymbol{\tau}) = \Bigl(\,\lambda_c^{\text{open}}\bigl(\rho(u_c, \tau_{u_c})\bigr),\;\; \omega_c^{\text{table}}\bigl(\rho(u_c, \tau_{u_c})\bigr),\;\; \alpha^{\text{album}}(\boldsymbol{\tau})\,\Bigr)$$
其中：
- $\lambda_c^{\text{open}} : \Omega_{\text{hook}} \to \mathcal{L}_c^{\text{open}}$ 为开篇信封头两句寒暄文本的**本地全函数查表**（四条文案全部打包在校区 $c$ 自身的剧本 JSON 中，不读取校区 $u_c$ 的任何资产文件）；
- $\omega_c^{\text{table}} : \Omega_{\text{hook}} \to \mathcal{O}_c^{\text{table}}$ 为终幕食堂餐桌角落的折纸纪念摆件映射（所有轻量纸艺摆件网格预制于公共文具库或校区 $c$ 包内）；
- $\alpha^{\text{album}}(\boldsymbol{\tau}) = \bigl\{u \in \mathcal{C}_{\text{ep}} \mid \pi_P(\tau_u) = 8\bigr\} \times \mathbb{I}\!\left[\forall c' \in \mathcal{C}_4,\; \pi_P(\tau_{c'}) = 8\right]$ 控制借阅证夹袋相册已点亮扉页及四城大团圆立体长桌画的展开。

具体到《第三副筷子》四城长卷，$\Pi_c(\boldsymbol{\tau})$ 的确定性投影真值表如下：

| 当前卷 $c$ | 前驱 $u_c$ | $\rho(u_c, \tau_{u_c})$ | 开篇信封寒暄 $\lambda_c^{\text{open}}$ | 终幕食堂餐桌摆件 $\omega_c^{\text{table}}$ |
| :--- | :--- | :---: | :--- | :--- |
| $c_2$ 呈贡<br>《把星星拍进去》 | $c_1$ 下沙 | $\mathsf{Default}$ | 林晚独立来信默认开篇（“来昆明读研的第一个秋天，泽湖边风有点大……”） | 馀味堂木桌标准三副碗筷与折纸双反相机 |
| $c_2$ 呈贡 | $c_1$ 下沙 | $1$（同选热汤） | “昆明夜里起风时，还总想起下沙车站保温袋里那口云苑热汤。” | 馀味堂桌角摆着一只折纸保温汤袋 |
| $c_2$ 呈贡 | $c_1$ 下沙 | $2$（同选米线） | “没想到你们在杭州就先点过米线了，碗底那两张车票我一直夹在观测志里。” | 馀味堂桌上提前多摆好两碟卤水配菜与双车票压角 |
| $c_2$ 呈贡 | $c_1$ 下沙 | $3$（一汤一米线） | “看到你们在食堂窗雾上合画的那条路，我就知道这台相机该交出去了。” | 窗边立着下沙与呈贡双城拼贴折纸立牌 |
| $c_3$ 长安<br>《三种语言的慢点吃》 | $c_2$ 呈贡 | $\mathsf{Default} / 1 / 2 / 3$ | 默认退回三语明信片摘要 / 呼应泽湖星轨明信片 / 呼应压平玫瑰花瓣 / 呼应十秒三人合照 | 终南食府南窗桌角分别置放：空白三语签 / 泽湖星点书签 / 压花信封 / 三人微缩折纸相框 |
| $c_4$ 大学城<br>《未完赛的下半场》 | $c_3$ 长安 | $\mathsf{Default} / 1 / 2 / 3$ | 默认联展遗落蓝图摘要 / 呼应红油辣子香气折纹 / 呼应单词本银杏叶 / 呼应双层皮影戏票根 | 西三食堂折叠桌角分别置放：折纸卷尺 / 青花辣子小碟签 / 压金银杏书签 / 终南山剪影票根 |
| $c_1$ 下沙 / 全局相册 | $c_4$ 大学城 | $\forall i\in\{1..4\}, \pi_P(\tau_{c_i})=8$ | 解锁四季邮路回响尾声：“下一页，轮到写你的学校了。” | 借阅证夹袋弹开完整四城长桌晚宴立体合页画 |

---

### 1.3 三大核心性质的形式化证明

先给出单卷执行与跨校状态更新的算子化语义。在校区 $c$ 内，设局内关卡运行时状态为 $s_c \in S_c^{\text{rt}}$，单步推进算子为 $\delta_c : S_c^{\text{rt}} \times \mathcal{I}_{\text{duo}} \to S_c^{\text{rt}}$（对应 `CampusJourney.Advance(a, b, dt)`）。观察 `AfterClass.cs` 全文可知：$\delta_c$ 的所有分支守卫（`Search`、`Cipher`、`Flight`、`Exposure`、`Reunion`、`Supper`）仅依赖 $(s_c, a, b, \mathrm{dt})$ 及静态剧本配置 `story`，**与跨校向量 $\boldsymbol{\tau}$ 的外部各分量完全无关**。

定义校区 $c$ 的两类持久化状态更新算子 $F : \mathcal{T} \to \mathcal{T}$：
- **拍位推进算子 $\mathsf{Step}_{c, k}(\boldsymbol{\tau})$**（完成第 $k \in \{1,\dots,7\}$ 拍，对应 `AfterClass.Forward` 中 `n > record.chapter*2 + record.bookmark`）：
  $$\bigl(\mathsf{Step}_{c, k}(\boldsymbol{\tau})\bigr)_x = \begin{cases} \tau_x & \text{若 } x \neq c \\ \tau_c \sqcup_c (k, 0, 0) & \text{若 } x = c \end{cases}$$
- **终幕封缄算子 $\mathsf{Seal}_{c, d}(\boldsymbol{\tau})$**（在终幕以菜品组合 $d \in \{1,2,3\}$ 盖上饭盒，对应 `record.complete = true; record.supper = s.ending + 1`）：
  $$\bigl(\mathsf{Seal}_{c, d}(\boldsymbol{\tau})\bigr)_x = \begin{cases} \tau_x & \text{若 } x \neq c \\ \bigl(8,\; d,\; \max(0, \pi_E(\tau_c)) + 1\bigr) & \text{若 } x = c \end{cases}$$
  易验证在半格偏序 $\preceq_c$ 下，恒有 $\tau_c \prec_c (8, d, \max(0, \pi_E(\tau_c)) + 1)$，故 $\bigl(\mathsf{Seal}_{c, d}(\boldsymbol{\tau})\bigr)_c = \tau_c \sqcup_c \bigl(8, d, \max(0, \pi_E(\tau_c)) + 1\bigr)$ 亦是一个**严格单调升半格扩张（Inflationary Operator）**！

---

#### 定理 1.1（顺序无关可玩性 / Order-Independence & Confluence）
> **命题**：对任意已安装校区非空子集 $S = \{c_{i_1}, c_{i_2}, \dots, c_{i_m}\} \subseteq \mathcal{C}_{\text{ep}}$、各卷选定的晚饭菜品组合 $(d_{i_1}, \dots, d_{i_m}) \in \{1,2,3\}^m$，以及 $\{1,\dots,m\}$ 上的**任意置换（游玩/安装顺序）** $\pi \in \mathfrak{S}_m$：
> 1. **无死锁可达性（Deadlock-Freedom）**：按顺序 $\pi$ 依次游玩 $c_{i_{\pi(1)}}, \dots, c_{i_{\pi(m)}}$ 时，每一卷均能无阻塞地从初态抵达完结态 $p_c = 8$；
> 2. **跨校终态交换汇合性（Church-Rosser Confluence）**：任意两个置换 $\pi, \pi' \in \mathfrak{S}_m$ 产生的最终全局状态向量及所有校区的表现投影完全一致：
>    $$\boldsymbol{\tau}^{(\pi)} = \boldsymbol{\tau}^{(\pi')}, \qquad \forall c \in \mathcal{C}_{\text{ep}},\;\; \Pi_c\bigl(\boldsymbol{\tau}^{(\pi)}\bigr) = \Pi_c\bigl(\boldsymbol{\tau}^{(\pi')}\bigr)$$
> 3. **叙事一致性（Narrative Consistency）**：不同顺序下过程期观察到的 $\Pi_c(\boldsymbol{\tau})$ 无人物时空矛盾。

**证明**：
1. **无死锁可达性**：由准入图 $E_{\text{gate}} = \emptyset$，在序列 $\pi$ 的任一步 $r \in \{1,\dots,m\}$，校区 $c = c_{i_{\pi(r)}} \in S$ 满足 $\mathsf{CanEnter}_{\mathsf{Duo}}(c) = \mathsf{true}$。进入卷 $c$ 后，局内迁移函数 $\delta_c(s_c, a, b, \mathrm{dt})$ 对外部分量 $\{\tau_x\}_{x \neq c}$ 满足正交不变性 $\frac{\partial \delta_c}{\partial \tau_x} \equiv 0$。由于每卷单机剧本自身的 $8$ 拍有向路径 $0 \to 1 \to \dots \to 8$ 为有限无环链且失败重拍（如泽湖碰天鹅退回最近岸点、呈贡 10 秒快门无限重拍）均为同拍自环，故有限步协同输入必可达 $p_c = 8$。
2. **交换汇合性**：令单卷完整通关复合算子为 $T_{c, d} = \mathsf{Seal}_{c, d} \circ \mathsf{Step}_{c, 7} \circ \dots \circ \mathsf{Step}_{c, 1}$。对任意两座不同校区 $u \neq v \in S$ 及任意 $\boldsymbol{\tau} \in \mathcal{T}$，考察每个坐标分量 $x \in \mathcal{C}_{\text{ep}}$：
   - 若 $x \notin \{u, v\}$：$\bigl(T_{u, d_u}(T_{v, d_v}(\boldsymbol{\tau}))\bigr)_x = \tau_x = \bigl(T_{v, d_v}(T_{u, d_u}(\boldsymbol{\tau}))\bigr)_x$；
   - 若 $x = u$：因为 $T_{v, d_v}$ 在分量 $u \neq v$ 上为恒等映射，故 $\bigl(T_{u, d_u}(T_{v, d_v}(\boldsymbol{\tau}))\bigr)_u = \bigl(T_{u, d_u}(\boldsymbol{\tau})\bigr)_u$，同理 $\bigl(T_{v, d_v}(T_{u, d_u}(\boldsymbol{\tau}))\bigr)_u = \bigl(T_{u, d_u}(\boldsymbol{\tau})\bigr)_u$；
   - 若 $x = v$：对称可得二者均等于 $\bigl(T_{v, d_v}(\boldsymbol{\tau})\bigr)_v$。
   因此 $T_{u, d_u} \circ T_{v, d_v} = T_{v, d_v} \circ T_{u, d_u}$。由对称群 $\mathfrak{S}_m$ 由相邻对换生成，归纳即得对任意 $\pi, \pi' \in \mathfrak{S}_m$：
   $$\boldsymbol{\tau}^{(\pi)} = \bigl(T_{c_{i_{\pi(m)}}, d_{i_{\pi(m)}}} \circ \dots \circ T_{c_{i_{\pi(1)}}, d_{i_{\pi(1)}}}\bigr)(\boldsymbol{\tau}_0) = \bigl(T_{c_{i_{\pi'(m)}}, d_{i_{\pi'(m)}}} \circ \dots \circ T_{c_{i_{\pi'(1)}}, d_{i_{\pi'(1)}}}\bigr)(\boldsymbol{\tau}_0) = \boldsymbol{\tau}^{(\pi')}$$
   又因 $\Pi_c$ 为 $\boldsymbol{\tau}$ 的确定性纯函数，故 $\Pi_c(\boldsymbol{\tau}^{(\pi)}) = \Pi_c(\boldsymbol{\tau}^{(\pi')})$。
3. **叙事一致性**：在设定中，各卷故事发生于同一毕业季后的平行书信时间窗，每封信在世界观本体上早已寄达《折纸高校》立体书内，玩家的游玩行为是“逐页抚平折痕拆信”。当先拆开后一封信（$\tau_{u_c} = \bot$）时，$\lambda_c^{\text{open}}(\mathsf{Default})$ 呈现该卷信封自洽的本底来由；当补拆前一封信后重访该卷，$\lambda_c^{\text{open}}(d_{u_c})$ 仅补充两人当年那顿晚饭的具体味觉记忆细节，不改变任何角色身份、情感指向与结局状态，故全序排列下语义严格一致。 $\blacksquare$

---

#### 定理 1.2（缺包优雅退化 / Missing-Pack Resilience）
> **命题**：设当前已安装的二进制校区包集合为 $\mathcal{C}_{\text{inst}} \subseteq \mathcal{C}$。对任意已安装的双人卷校区 $c \in \mathcal{C}_{\text{ep}} \cap \mathcal{C}_{\text{inst}}$，即便其全部或部分回响前驱 $u \in N_{\text{echo}}^-(c)$ 未安装（$u \notin \mathcal{C}_{\text{inst}}$），或者曾安装游玩后被卸载，甚至其本地存档被物理移除（$\tau_u = \bot$）：
> 1. $\Pi_c(\boldsymbol{\tau})$ 恒良定义且不触发任何跨包 `AssetBundle` I/O 或空指针异常；
> 2. 卸载前驱校区包 $u$（`CampusPackages.Remove(u)`）不会导致已获得的跨城回响退化丢失。

**证明**：
1. **全函数封闭性与零跨包资产依赖**：考察 $\Pi_c(\boldsymbol{\tau})$ 的复合链路 $\mathcal{T} \xrightarrow{\pi_u} \widehat{\Sigma}_u \xrightarrow{\rho(u, \cdot)} \Omega_{\text{hook}} \xrightarrow{(\lambda_c^{\text{open}}, \omega_c^{\text{table}})} \mathcal{V}_c$。
   - 当 $u$ 从未安装或存档缺失时，只读探测发觉目标 JSON 文件不存在，立即返回 $\tau_u = \bot$（耗时 $O(1)$ `File.Exists` 检查，不调用 `CampusPackages.Prepare` 也不访问 `Services/Campuses/`）；
   - 由定义 1.3，$\rho(u, \bot) = \mathsf{Default} \in \Omega_{\text{hook}}$；
   - 有限域 $\Omega_{\text{hook}} = \{\mathsf{Default}, 1, 2, 3\}$ 基数仅为 $4$，映射 $\lambda_c^{\text{open}}$ 与 $\omega_c^{\text{table}}$ 在校区 $c$ 打包出厂时已通过静态审计（类似 `AfterClass.Read()` 对数组长度的全称断言）验证在全部 $4$ 个枚举点上有非空定义，且引用的字符串与折纸摆件全部驻留在校区 $c$ 或核心包内。因此 $\Pi_c$ 在 $\mathcal{T}$ 全域（包括边界底元点 $\boldsymbol{\bot}$）为无异常全函数。
2. **包卸载与信物持久正交性**：对照 `CampusPackages.cs` 的 `Remove(Entry entry)` 实现：
   $$\mathrm{Remove}(u) : \mathcal{F} \mapsto \mathcal{F} \setminus \bigl\{\texttt{Services/Campuses/}\mathrm{bundle}(u)\bigr\}$$
   该算子的作用域与 `Maps/Duo/<schoolId(u)>/<id(u)>/Foldbook.Tandem.Walk.1.json` 所在的状态域完全不交。因此若玩家曾在 $u$ 通关（$\pi_P(\tau_u) = 8, \pi_D(\tau_u) = d_u \in \{1,2,3\}$），卸载 $u$ 的百兆场景包以节省磁盘空间后，$\tau_u$ 在半格 $\mathcal{T}$ 中保持原值不变，$\rho(u, \tau_u) = d_u$，校区 $c$ 餐桌上的跨城纪念摆件依然完整呈现，完美兑现世界观中*“把这页夹页暂时收进书匣，但夹在借阅证里的纸印和回信永远都在”*的承诺。 $\blacksquare$

---

#### 定理 1.3（重玩单调非破坏性 / Monotone Non-Destructive Replay）
> **命题**：设玩家当前跨校状态为 $\boldsymbol{\tau} \in \mathcal{T}$，其中下沙 $c_1$、呈贡 $c_2$、长安 $c_3$ 等若干校区已有解锁进度（如 $\pi_P(\tau_{c_1}) = 8, \pi_D(\tau_{c_1}) = 1$；$\pi_P(\tau_{c_2}) = 5$；$\pi_P(\tau_{c_3}) = 8, \pi_D(\tau_{c_3}) = 2$）。当玩家重玩 $c_1$（从第 $0$ 拍重游或直接重进第 $4$ 幕）并在云苑食堂改选另一菜品组合 $d'_1 \in \{1,2,3\}$（如 $d'_1 = 2$）时，令变换后状态为 $\boldsymbol{\tau}'$，则：
> 1. **他校状态绝对不变性**：$\forall c \in \mathcal{C}_{\text{ep}} \setminus \{c_1\},\; \tau'_c = \tau_c$（呈贡已推至第 $5$ 拍、长安已通关及所选铜锣烧绝不被重置或回退）；
> 2. **本校与全局解锁进度单调不减性**：$\Phi_P(\boldsymbol{\tau}) \le_P \Phi_P(\boldsymbol{\tau}')$（特别地，已通关的 $c_1$ 在重玩任意中段章节时仍保持 $\pi_P(\tau'_{c_1}) = 8$，不会因重玩第 $1$ 幕而锁死第 $2\sim 4$ 幕选关权）；
> 3. **下游跨城回响即时更新性**：呈贡 $c_2$ 的投影自动更新为 $\Pi_{c_2}(\boldsymbol{\tau}') = \bigl(\lambda_{c_2}^{\text{open}}(d'_1), \omega_{c_2}^{\text{table}}(d'_1), \alpha^{\text{album}}(\boldsymbol{\tau}')\bigr)$。

**证明**：
1. **重玩过程期进度保护**：对照 `AfterClass.cs` 第 77 行与第 134 行：选章启动时 `int page = Clamp(chapter, 0, record.chapter)` 允许玩家回访任意已解锁旧章 $0 \le \text{page} \le 3$；中段过拍时仅当 `n > record.chapter * 2 + record.bookmark`（且未完结时）才推进高水位游标，对应半格并 $\mathsf{Step}_{c_1, k}(\boldsymbol{\tau})_{c_1} = \tau_{c_1} \sqcup_{c_1} (k, 0, 0)$。由于 $\tau_{c_1} = (8, d_1, e_1)$ 且对一切 $k \le 7$ 有 $(k, 0, 0) \prec_{c_1} (8, d_1, e_1)$，故重玩途中即便中途退出，$\tau_{c_1} \sqcup_{c_1} (k, 0, 0) = \tau_{c_1}$，既不丢失通关态 $p_{c_1} = 8$，也不丢失原晚饭信物 $d_1$！
2. **终幕改选的非破坏性**：当重玩抵达第 $8$ 站完成盖饭盒 $\boldsymbol{\tau}' = \mathsf{Seal}_{c_1, d'_1}(\boldsymbol{\tau})$ 时：
   - 对任意 $c \neq c_1$，由 $\mathsf{Seal}_{c_1, d'_1}$ 定义直接有 $\tau'_c = \tau_c$；
   - 对 $c = c_1$，$\tau'_{c_1} = (8, d'_1, e_1 + 1)$，故 $\pi_P(\tau'_{c_1}) = 8 \ge \pi_P(\tau_{c_1})$，结合各分量得 $\Phi_P(\boldsymbol{\tau}') = \Phi_P(\boldsymbol{\tau}) \ge_P \Phi_P(\boldsymbol{\tau})$；同时在纤维化半格序下 $(8, d_1, e_1) \prec_{c_1} (8, d'_1, e_1 + 1)$，严格单调前进。
3. **下游惰性求值一致性**：因为呈贡 $c_2$ 从不在 $\tau_{c_2}$ 中冗余拷贝 $d_1$ 的旧副本，而是在每次渲染/进入 $c_2$ 时按需计算纯函数 $\Pi_{c_2}(\boldsymbol{\tau}')$，此时 $\rho(c_1, \tau'_{c_1}) = \pi_D(8, d'_1, e_1 + 1) = d'_1$，故呈贡开篇寒暄与馀味堂桌面摆件无延迟更新为 $d'_1$ 对应回响，而 $c_2$ 自身的进度 $p_{c_2} = 5$ 毫发无损。 $\blacksquare$

---

## 二、单人百校《一校三笺》与跨校车票有限状态自动机（Three-Slips & Ticket Stub Automaton）

### 2.1 《一校三笺》三轨正交乘积自动机与立体书签幂等归约

为使任何社区接入的高校只需编写百余字 JSON 即可获得“晨遇求索 · 暮随校猫 · 夜赴食堂”的完整单人叙事弧，我们将校区 $c \in \mathcal{C}$ 的单人三笺系统形式化为**三轨正交并集（异步乘积）混成自动机**，外接一个**幂等归约层**：
$$\mathcal{A}_{\text{slips}}^{(c)} = \bigl(\mathcal{M}_{\text{morning}}^{(c)} \;\parallel\; \mathcal{M}_{\text{dusk}}^{(c)} \;\parallel\; \mathcal{M}_{\text{night}}^{(c)}\bigr) \;\triangleright\; \mathcal{R}_{\text{popup}}^{(c)}$$

#### 1. 第一轨：`MorningSlip`（无导航空间特征观察寻址自动机 $\mathcal{M}_{\text{morning}}^{(c)}$）
- **状态集**：$Q_M = \{m_0:\mathsf{Unfound},\; m_1:\mathsf{ClueHeld},\; m_2:\mathsf{Matched}\}$（持久化编码为 `morningState` $\in \{0, 1, 2\}$）。
- **静态空间锚点配置**（严禁生成屏幕路径引导箭头）：
  - 拾取源点 $(s_{\text{src}}, \mathbf{p}_{\text{src}}, r_{\text{pick}})$：绑定本校 `library` 或 `class` 室内书架/课桌；
  - 观察拼合点 $(\mathbf{p}_{\text{dst}}, r_{\text{match}}, L_{\text{landmarks}}, \theta_{\max})$：其中 $L_{\text{landmarks}} = \{\ell_1, \dots, \ell_k\} \subseteq \mathcal{S}_c$ 为借书卡文字描述的空间特征参照物集合（例如*“能同时看见校训石 $\ell_1$ 与柳树 $\ell_2$ 的长椅”*）。
- **无导航空间观察匹配谓词 $\mathsf{ObserveMatch}(\mathbf{x}, \hat{\mathbf{v}}_{\text{cam}})$**：
  $$\mathsf{ObserveMatch}(\mathbf{x}, \hat{\mathbf{v}}_{\text{cam}}) \iff \|\mathbf{x} - \mathbf{p}_{\text{dst}}\|_2 \le r_{\text{match}} \;\land\; \forall \ell \in L_{\text{landmarks}},\; \frac{(\mathbf{p}_{\ell} - \mathbf{x}) \cdot \hat{\mathbf{v}}_{\text{cam}}}{\|\mathbf{p}_{\ell} - \mathbf{x}\|_2} \ge \cos\theta_{\max}$$
- **状态转移函数 $\delta_M$**：
  - $\delta_M(m_0, \mathsf{Interact}) = m_1$，当且仅当 $\mathrm{TimeOfDay} \in \{\mathsf{Dawn}, \mathsf{Day}\} \land \|\mathbf{x} - \mathbf{p}_{\text{src}}\|_2 \le r_{\text{pick}}$（抽出半截旧借书卡）；
  - $\delta_M(m_1, \mathsf{Inspect}) = m_2$，当且仅当 $\mathsf{ObserveMatch}(\mathbf{x}, \hat{\mathbf{v}}_{\text{cam}}) = \mathsf{true}$（在目标机位驻足观察并按下互动键拼齐下联）；
  - $\forall \sigma,\; \delta_M(m_2, \sigma) = m_2$（吸收终态，支持借阅证无限重读）。

#### 2. 第二轨：`DuskSlip`（驻校猫慢步跟随混成状态机 $\mathcal{M}_{\text{dusk}}^{(c)}$）
- **状态集**：$Q_D = \{d_0:\mathsf{HauntIdle},\; d_1:\mathsf{NoseGreet},\; d_2:\mathsf{SlowFollow},\; d_3:\mathsf{WaitLookBack},\; d_4:\mathsf{StartledPerch},\; d_5:\mathsf{NookRevealed},\; d_6:\mathsf{DraftCollected}\}$（持久化压缩为离散里程碑 `duskState` $\in \{0:\text{未触发}, 1:\text{已达秘境 } d_5, 2:\text{已拾草稿 } d_6\}$，中途离开场景重进时 $d_1..d_4$ 安全复位至 $d_0$）。
- **连续运动学守卫与慢步维持不变量**：
  设玩家位置 $\mathbf{x}(t)$、速率 $v(t)$、奔跑键状态 $\mathit{sprint}(t) \in \{0,1\}$，引路驻校猫沿折缝样条 $\boldsymbol{\gamma}: [0, L] \to \Omega_c$ 的弧长进度为 $u(t) \in [0, L]$，人猫间距 $\Delta(t) = \|\mathbf{x}(t) - \boldsymbol{\gamma}(u(t))\|_2$：
  - **碰面唤醒谓词** $G_{\text{greet}}$：$\mathrm{Climate} \in \{\mathsf{Afternoon}, \mathsf{Dusk}, \mathsf{Rain}\} \land \Delta(t) \in [1.5\text{ m}, 4.5\text{ m}] \land \mathit{sprint}(t) = 0$；
  - **慢步跟随维持不变量（Slow-Step Invariant）** $I_{\text{follow}}$：
    $$\mathit{sprint}(t) = 0 \;\land\; v(t) \le v_{\text{walk}} \;\land\; \Delta(t) \in [r_{\text{personal}}, r_{\text{wait}}] \quad (r_{\text{personal}} = 1.2\text{ m},\; r_{\text{wait}} = 6.5\text{ m})$$
    满足 $I_{\text{follow}}$ 时，校猫以步速 $v_{\text{cat}}$ 推进弧长 $\dot{u}(t) = v_{\text{cat}} > 0$；
  - **驻足回头等待守卫** $G_{\text{wait}}$：$\mathit{sprint}(t) = 0 \land \Delta(t) \in (r_{\text{wait}}, r_{\text{leash}}]$（$r_{\text{leash}} = 14.0\text{ m}$），转入 $d_3$（$\dot{u}(t) = 0$，回头轻喵等待玩家跟上；跟进至 $\Delta \le r_{\text{wait}}$ 即回 $d_2$；若 $\Delta > r_{\text{leash}}$ 超时则无惩罚复位至 $d_0$）；
  - **惊扰跃墙守卫** $G_{\text{startle}}$：$(\mathit{sprint}(t) = 1 \land \Delta(t) < 6.0\text{ m}) \lor (\Delta(t) < r_{\text{personal}} \land v(t) > v_{\text{creep}})$，立即触发 $d_2 / d_3 \to d_4:\mathsf{StartledPerch}$（小猫竖耳跳上矮檐/灌木，冷却 $\tau_{\text{cool}} = 2.5\text{ s}$ 且玩家松开 `Shift` 后平滑退回 $d_1/d_2$，零挫败感）；
  - **秘境抵达与拾稿**：当 $u(t) = L$ 时进入 $d_5:\mathsf{NookRevealed}$（持久化 `duskState = 1`）；玩家在秘密角落拾起前人折纸草稿后进入吸收终态 $d_6:\mathsf{DraftCollected}$（持久化 `duskState = 2`）。

#### 3. 第三轨：`NightSlip`（复用既有 `CampusSupper` 折痕盖饭盒状态机 $\mathcal{M}_{\text{night}}^{(c)}$）
完全复用 `CampusSupper.cs` 现有代码与单整数存档键 $K_{\text{supper}}(c) = \mathrm{Prefix} + \texttt{"Foldbook.Supper."} + \mathrm{scene}(c) + \texttt{".1"}$：
- 运行时状态集 $Q_N = \{n_0:\mathsf{Unsealed},\; n_1:\mathsf{Invite},\; n_2:\mathsf{CatLeading},\; n_3:\mathsf{Order},\; n_4:\mathsf{Fold},\; n_5:\mathsf{Reply}(0),\; n_6:\mathsf{Reply}(1)\}$；
- 靠近判定 $\mathsf{Near}(\mathbf{x}) \iff \|\mathbf{x} - \mathbf{p}_{\text{canteen}}\|_2 \le 2.65\text{ m}$；
- 盖饭盒金色折痕往复对齐守卫（`CampusSupper.cs` 第 46、155 行）：
  $$\mathrm{Fold}(t) = \mathrm{PingPong}\!\left(\frac{2(t - t_{\text{start}})}{2.5}, 1\right), \qquad G_{\text{seal}}(t) \iff \bigl|\mathrm{Fold}(t) - 0.5\bigr| \le 0.215$$
- 当 $G_{\text{seal}}(t)$ 为真时，调用 `Seal(focus)` 写入 $K_{\text{supper}}(c) \leftarrow \mathit{focus} \in \{0, 1\}$ 并进入 $\mathsf{Reply}(\mathit{focus})$。即便玩家此后点击 `再约一次` 重新体验点菜，磁盘值始终保持在 $\{0, 1\}$ 内（永不写回 $-1$），故夜笺完结投影 $\mathrm{Done}_N(c) \iff \mathrm{LocalRecords.GetInt}(K_{\text{supper}}(c), -1) \in \{0, 1\}$ 是天然的单调不变量！

```mermaid
stateDiagram-v2
    direction TB

    state "一校三笺三轨正交自动机 A_slips(c)" as ThreeSlips {
        state "第一轨: MorningSlip (旧书夹页寻址)" as TrackM {
            state "m0: Unfound (未拾取)" as M0
            state "m1: ClueHeld (持半截借书卡)" as M1
            state "m2: Matched (空间观察拼合完成)" as M2
            [*] --> M0
            M0 --> M1 : "Dawn/Day 图书馆/教室拾取"
            M1 --> M2 : "无导航抵达目标 + 视线特征对齐"
            M2 --> M2 : "借阅证重读 (幂等吸收)"
        }
        --
        state "第二轨: DuskSlip (驻校猫慢步秘径)" as TrackD {
            state "d0: HauntIdle (日常晒太阳/避雨)" as D0
            state "d1: NoseGreet (温和靠近碰面)" as D1
            state "d2: SlowFollow (松开Shift慢步跟随)" as D2
            state "d3: WaitLookBack (猫驻足回头等)" as D3
            state "d4: StartledPerch (奔跑惊扰跃上矮檐)" as D4
            state "d5: NookRevealed (抵达未标名秘境)" as D5
            state "d6: DraftCollected (拾获折纸草稿)" as D6
            [*] --> D0
            D0 --> D1 : "Afternoon/Dusk/Rain & 非奔跑靠近"
            D1 --> D2 : "小猫起身引路"
            D2 --> D3 : "间距 > 6.5m"
            D3 --> D2 : "慢步跟进 <= 6.5m"
            D3 --> D0 : "超出 14m 脱离"
            D2 --> D4 : "按Shift猛冲 或 贴脸急跑"
            D4 --> D1 : "冷却 2.5s 且恢复慢步"
            D2 --> D5 : "样条进度 u = L"
            D5 --> D6 : "互动拾取草稿"
            D6 --> D6 : "借阅证重读 (幂等吸收)"
        }
        --
        state "第三轨: NightSlip (复用 CampusSupper)" as TrackN {
            state "n0: Unsealed (存档值 -1)" as N0
            state "n1: Invite/CatLeading (距食堂 > 2.65m)" as N1
            state "n3: Order (双招牌菜二选一)" as N3
            state "n4: Fold (金色折痕往复节拍)" as N4
            state "n5: Reply (已封缄: meal in {0,1})" as N5
            [*] --> N0
            N0 --> N1 : "按 B 打开晚饭约定 (未到店)"
            N0 --> N3 : "按 B 打开晚饭约定 (距店 <= 2.65m)"
            N1 --> N3 : "跟猫抵达 <= 2.65m"
            N3 --> N4 : "选定菜品 focus in {0,1}"
            N4 --> N4 : "|Fold(t) - 0.5| > 0.215 (差一点重试)"
            N4 --> N5 : "|Fold(t) - 0.5| <= 0.215 (原子写盘)"
            N5 --> N3 : "点击再约一次 (磁盘仍保持 meal >= 0)"
        }
    }

    state "借阅证弹出式立体地标书签归约器 R_popup(c)" as PopupReducer {
        state "Flat: 平面校区邮票 (popupUnfolded = false)" as K0
        state "Popped: 立体地标弹起 (popupUnfolded = true)" as K1
        [*] --> K0
        K0 --> K1 : "Done_M & Done_D & Done_N (发射单次首弹脉冲)"
        K1 --> K1 : "任意后续翻阅或重选夜笺菜品 (严格幂等保持)"
    }

    ThreeSlips --> PopupReducer : "布尔完结投影 (Done_M, Done_D, Done_N)"
```

#### 定理 2.1（立体地标书签归约的幂等性与顺序对称性）
设校区 $c$ 的三轨完结谓词向量为 $\mathbf{b}_c(q) = \bigl(\mathbb{I}[q_M = m_2],\; \mathbb{I}[q_D = d_6],\; \mathbb{I}[\mathrm{meal}_c \in \{0,1\}]\bigr) \in \{0,1\}^3$，立体书签持久化位 $k_c \in \{0, 1\}$ 的状态更新规则定义为：
$$k'_c = \mathcal{R}_{\text{popup}}^{(c)}(k_c, \mathbf{b}_c) = k_c \;\lor\; \bigl(b_{c,M} \land b_{c,D} \land b_{c,N}\bigr), \qquad \mathit{emitPopAnim} = (\neg k_c) \;\land\; k'_c$$
则：
1. **三轨完全正交性**：$\mathcal{M}_{\text{morning}}^{(c)}$、$\mathcal{M}_{\text{dusk}}^{(c)}$、$\mathcal{M}_{\text{night}}^{(c)}$ 读写互不相交的状态字段，任意一轨处于中间态（如跟猫途中按 `B` 查看晚饭或进图书馆抽借书卡）绝不破坏其余两轨的已持久化里程碑；
2. **排列不变性**：合取式 $b_{c,M} \land b_{c,D} \land b_{c,N}$ 在对称群 $\mathfrak{S}_3$ 作用下严格不变，全部 $6$ 种收齐顺序等价触发 $k'_c = 1$；
3. **严格幂等性与首弹唯一性**：对任意输入序列，$\mathcal{R}_{\text{popup}}^{(c)}\bigl(\mathcal{R}_{\text{popup}}^{(c)}(k_c, \mathbf{b}_c), \mathbf{b}'_c\bigr) = 1$ 一旦达成即成为不动点，且布尔差分脉冲 $\mathit{emitPopAnim} = 1$ 在该校区全生命周期内**至多成立一次**。 $\blacksquare$

---

### 2.2 跨校切换 `G` 触发《折纸车票票根》有向图生成与夹袋持久化模型

对照 `CampusDoor.cs` 与 `CampusServices.cs` 的场景切换协议：玩家在校区 $u$ 按 `G` 呼出 `ServicePicker`，选定槽位对应的目标校区 $v$，依次经历 `CampusDoor.Enter(slot)` $\to$ `CampusPackages.Prepare`（若需按需挂载包） $\to$ `SceneManager.LoadSceneAsync(v.scene)` $\to$ 新场景内调用 `CampusServices.Arrive(v.scene)` 提交切换。

#### 定义 2.1（跨校车票有向图自动机 $\mathcal{A}_{\text{ticket}}$）
令跨校车票夹袋的状态空间为二元组 $(u_{\text{active}}, \mathcal{G}_{\text{ticket}})$，其中：
- $u_{\text{active}} \in \mathcal{C} \cup \{\bot\}$ 为当前已成功执行 `Arrive` 的驻留校区（在封面 `Cover` 冷启动尚未进入任何校区时 $u_{\text{active}} = \bot$）；
- $\mathcal{G}_{\text{ticket}} = (\mathcal{C}, E_{\text{ticket}}, \mu_{\text{stub}})$ 为**无自环简单有向图**，边集 $E_{\text{ticket}} \subseteq (\mathcal{C} \times \mathcal{C}) \setminus \Delta_{\mathcal{C}}$（其中对角线 $\Delta_{\mathcal{C}} = \{(c,c) \mid c \in \mathcal{C}\}$），边属性映射 $\mu_{\text{stub}} : e = (u, v) \in E_{\text{ticket}} \mapsto \mathsf{TicketStub}$ 记录首次打通该有向邮路时铸造的不可变票根：
  $$\mu_{\text{stub}}(u, v) = \bigl(\mathrm{scope}(u),\; \mathrm{scope}(v),\; \kappa(u, v),\; d_{\text{km}}(u, v),\; t_{\text{firstUtc}},\; \mathrm{verseId}(u, v),\; n_{\text{trips}}\bigr)$$
  其中票种分类函数 $\kappa(u, v)$ 自动区分同校跨区公交与跨城列车/纸鹤长途：
  $$\kappa(u, v) = \begin{cases} \mathsf{IntraCityShuttle} & \text{若 } \mathrm{schoolId}(u) = \mathrm{schoolId}(v) \quad (\text{如西外雁塔 }\xrightarrow{\text{616路}}\text{ 长安、浙工商教工路 }\to\text{ 下沙}) \\ \mathsf{InterCityRail} & \text{若 } \mathrm{schoolId}(u) \neq \mathrm{schoolId}(v) \quad (\text{如杭州下沙 }\xrightarrow{1840\text{ km}}\text{ 昆明呈贡}) \end{cases}$$

#### 状态转移与原子提交规则
**关键工程铁律**：车票铸造钩子**严禁挂在 `CampusDoor.Enter(slot)` 处**，**必须挂在 `CampusServices.Arrive(v.scene)` 校验通过时刻**（记刚离开的前序激活校区为 $u_{\text{prev}} = \mathrm{Active}_{\text{before}}$，新抵达校区为 $v = \mathrm{Active}_{\text{after}}$）：
$$\delta_{\text{ticket}}\bigl((u_{\text{prev}}, E_{\text{ticket}}),\; \mathsf{Arrive}(v)\bigr) = \begin{cases} (v,\; E_{\text{ticket}}),\quad \mathit{slideOut} = \mathsf{false} & \text{若 } u_{\text{prev}} = \bot \;\lor\; \mathrm{scope}(u_{\text{prev}}) = \mathrm{scope}(v) \\ (v,\; E_{\text{ticket}}),\quad \mathit{slideOut} = \mathsf{false}\; (n_{u_{\text{prev}} \to v}\text{++}) & \text{若 } (u_{\text{prev}}, v) \in E_{\text{ticket}} \\ \bigl(v,\; E_{\text{ticket}} \cup \{(u_{\text{prev}}, v)\}\bigr),\quad \mathit{slideOut} = \mathsf{true} & \text{若 } u_{\text{prev}} \neq \bot \land u_{\text{prev}} \neq v \land (u_{\text{prev}}, v) \notin E_{\text{ticket}} \end{cases}$$

此模型保证三条严格性质：
1. **下载取消/校验失败零误发**：若玩家按 `G` 点选未安装校区 $v$ 后中途按取消（`CampusPackages.Cancel()`）或网络校验失败留在原校区 $u$，`Arrive(v)` 未被调用，$E_{\text{ticket}}$ 不产生虚假边；
2. **有向不对称性**：$(u, v) \in E_{\text{ticket}}$ 与 $(v, u) \in E_{\text{ticket}}$ 独立建模去程与返程两张车票；边数严格受限于 $|E_{\text{ticket}}| \le |\mathcal{C}|(|\mathcal{C}| - 1)$（在 `Catalog` 上限 $32$ 个校区下 $|E_{\text{ticket}}| \le 992$，JSON 体积恒 $< 64\text{ KB}$）；
3. **老玩家秒切零阻塞**：同一有向边 $(u, v)$ 的票根滑出微动画 $\mathit{slideOut} = \mathsf{true}$ 仅在集合基数严格增长 $|E'_{\text{ticket}}| = |E_{\text{ticket}}| + 1$ 的首达瞬间触发一次（非模态侧袋轻滑，不拦截玩家移动输入），后续切图恒静默通过。

---

## 三、校史馆「白卡 × 米笺」双色溯源与纯史实投影模型（Archival Provenance Model）

为彻底杜绝“将游戏原创青春故事误读为真实校史”以及“未核实史料贸然上墙导致的失实/侵权风险”，本节建立类型级隔离的双色溯源代数模型。

### 3.1 「白卡 × 米笺」不交和类型系统与良构性契约（Type System & Contracts）

令任一校区 $c$ 内所有展陈与叙事文本实体集合为 $\mathcal{N}_c$。在代数数据类型（ADT）层面，将 $\mathcal{N}_c$ 定义为带显式纸色判别子（`paperStock`）的**不交和类型（Disjoint Sum Type）**：
$$\mathcal{N}_c = \mathcal{W}_c \;\sqcup\; \mathcal{S}_c, \qquad \mathcal{W}_c \cap \mathcal{S}_c = \emptyset$$
其中史实白卡类型 $\mathcal{W}_c$ 进一步分裂为**已核实展签**与**待考据留白占页卡**两个受控子类型：
$$\mathcal{W}_c = \mathcal{W}_c^{\mathsf{Verified}} \;\sqcup\; \mathcal{W}_c^{\mathsf{Placeholder}}$$

```mermaid
classDiagram
    class CampusNarrativeNode {
        <<abstract>>
        +String nodeId
        +PaperStock paperStock
        +String siteId
    }

    class ArchivalWhiteCard {
        +String exhibitId
        +PaperStock paperStock = ArchivalWhite
        +ProvenanceState provenanceState
        +Int32 revision
        +String title
        +String era
        +String bodyText
        +String meshAssetId
        +String sourceTitle
        +String sourceUrl
        +LicenseState licenseState
        +String licenseNote
        +String verifiedAt
        +PlaceholderReason placeholderReason
    }

    class StoryCreamSlip {
        +String slipId
        +PaperStock paperStock = StoryCream
        +StoryCategory category
        +String title
        +String bodyText
        +String watermark = "纸上书信 · 游戏原创故事"
    }

    class ProvenanceState {
        <<enumeration>>
        Verified
        Placeholder
    }

    class LicenseState {
        <<enumeration>>
        PublicDomain
        OfficialArchiveAuthorized
        OpenSourceCompatible
        PendingVerification
        RevokedOrRestricted
    }

    class PlaceholderReason {
        <<enumeration>>
        None
        AwaitingPublicSource
        LicenseInReview
        CuratorFeedbackRevision
        ArtifactModelUpdating
    }

    CampusNarrativeNode <|-- ArchivalWhiteCard : "白卡藏青字 (史实域 W_c)"
    CampusNarrativeNode <|-- StoryCreamSlip : "米黄朱砂印 (虚构域 S_c)"
    ArchivalWhiteCard --> ProvenanceState
    ArchivalWhiteCard --> LicenseState
    ArchivalWhiteCard --> PlaceholderReason
```

#### 定义 3.1（静态构建审计良构性谓词 $\mathsf{WF}_{\text{node}}$）
任何校区包提交 PR 进入 `CampusAudit` 时，对每个节点 $x \in \mathcal{N}_c$ 强制执行可判定谓词 $\mathsf{WF}_{\text{node}}(x)$，不满足者直接阻断构建：

1. **已核实史实白卡良构公理（$w \in \mathcal{W}_c^{\mathsf{Verified}}$）**：
   $$\mathsf{WF}_{\mathsf{Verified}}(w) \iff \left\{\begin{aligned}
   &w.\mathrm{paperStock} = \mathsf{ArchivalWhite} \;\land\; w.\mathrm{provenanceState} = \mathsf{Verified} \\
   &\land\; w.\mathrm{exhibitId} \in \mathcal{L}_{\text{exhibit}} \quad (\mathtt{\backslash A[a\text{-}z0\text{-}9\text{-}]+:[a\text{-}z0\text{-}9\text{-}]+:[a\text{-}z0\text{-}9\_\text{-}]\{1,40\}\backslash z}) \\
   &\land\; w.\mathrm{era} \neq \epsilon \;\land\; w.\mathrm{sourceTitle} \neq \epsilon \;\land\; \mathsf{ValidHttpsUri}(w.\mathrm{sourceUrl}) \\
   &\land\; w.\mathrm{licenseState} \in \{\mathsf{PublicDomain},\; \mathsf{OfficialArchiveAuthorized},\; \mathsf{OpenSourceCompatible}\} \\
   &\land\; \mathsf{ValidIso8601Date}(w.\mathrm{verifiedAt}) \;\land\; w.\mathrm{placeholderReason} = \mathsf{None}
   \end{aligned}\right.$$

2. **待考据留白占页卡良构公理（$w \in \mathcal{W}_c^{\mathsf{Placeholder}}$ — 宁缺毋滥铁律）**：
   只要 `sourceUrl` 暂缺、或 `licenseState` $\in \{\mathsf{PendingVerification}, \mathsf{RevokedOrRestricted}\}$，$w$ **唯一合法的状态**即为 $\mathsf{Placeholder}$：
   $$\mathsf{WF}_{\mathsf{Placeholder}}(w) \iff \left\{\begin{aligned}
   &w.\mathrm{paperStock} = \mathsf{ArchivalWhite} \;\land\; w.\mathrm{provenanceState} = \mathsf{Placeholder} \\
   &\land\; w.\mathrm{exhibitId} \in \mathcal{L}_{\text{exhibit}} \;\land\; w.\mathrm{placeholderReason} \neq \mathsf{None} \\
   &\land\; w.\mathrm{bodyText} = \epsilon \;\land\; w.\mathrm{meshAssetId} = \texttt{"OrigamiBlankFoldCard"}
   \end{aligned}\right.$$
   *注*：强制 $w.\mathrm{bodyText} = \epsilon$ 从数据结构上物理杜绝了“表面挂着待考据标签、正文却夹带未经证实野史传闻”的灰色地带。

3. **故事米笺虚构隔离公理（$s \in \mathcal{S}_c$）**：
   $$\mathsf{WF}_{\mathsf{Cream}}(s) \iff s.\mathrm{paperStock} = \mathsf{StoryCream} \;\land\; s.\mathrm{watermark} \equiv \texttt{"纸上书信 · 游戏原创故事"} \;\land\; \neg\mathrm{HasField}(s, \texttt{verifiedAt})$$

---

### 3.2 馆方反馈修订生命周期与稳定 `exhibitId` 的无损进度映射

校史馆展品在长期开源运营中会经历馆方勘误、校友补充史料、授权范围调整或 3D 折纸模型精修。定义单件展品在版本序列 $E_1, E_2, \dots$ 上的生命周期状态机 $\mathcal{M}_{\text{exhibit}}$：

```mermaid
stateDiagram-v2
    direction LR
    state "Placeholder (AwaitingPublicSource) · 空白折纸占页卡 · 稳定 exhibitId" as P_Init
    state "Verified (rev = k, mesh = M_a) · 白卡藏青字 · 完整出处与授权" as V_Active
    state "Verified (rev = k+1, mesh = M_b) · 模型精修或勘误 · exhibitId 不变" as V_Updated
    state "Placeholder (CuratorFeedbackRevision) · 馆方反馈暂撤 · 保留槽位" as P_Revise

    [*] --> P_Init : "展柜立项 (暂无权威公开出处)"
    [*] --> V_Active : "首版即具备权威史料与合规授权"
    P_Init --> V_Active : "补齐 sourceUrl + licenseState 核准"
    V_Active --> V_Updated : "更换高精度折纸模型 M_b 或修订笔误"
    V_Updated --> V_Updated : "后续迭代 (rev 单调递增)"
    V_Active --> P_Revise : "馆方反馈史料存疑 或 授权变更撤回"
    V_Updated --> P_Revise : "馆方反馈史料存疑 或 授权变更撤回"
    P_Revise --> V_Updated : "重新提交权威史料复核通过 (rev++)"
```

#### 定理 3.1（展品修订与降级下的玩家收藏无损映射定理）
> **建模**：设校区 $c$ 在包版本 $E$ 下的展品主键集为 $\mathcal{I}_c^{(E)} = \{w.\mathrm{exhibitId} \mid w \in \mathcal{W}_c^{(E)}\}$，其中已核实子集为 $\mathcal{I}_{c, \mathsf{Ver}}^{(E)} \subseteq \mathcal{I}_c^{(E)}$。玩家本地存档 `Foldbook.Archival.<Scene>.1.json` **仅持久化已到访阅览的稳定主键集与首次盖章时间戳映射** $\beta_{\text{player}} : B_c \to \mathbb{N}_{\text{utc}}$（其中 $B_c \subseteq \mathcal{I}_c^{(E)}$），外加可选历史重命名归并表 $\alpha_{E \to E'} : \mathcal{I}_c^{(E)} \to \mathcal{I}_c^{(E')}$（默认恒等嵌入 $\mathcal{I}_c^{(E)} \subseteq \mathcal{I}_c^{(E')}$，即**展柜主键只退化为 `Placeholder` 而不物理删除**）。
>
> 定义跨版本收藏迁移态射 $\mathcal{M}_{E \to E'}(B_c) = \{\alpha_{E \to E'}(id) \mid id \in B_c\} \cap \mathcal{I}_c^{(E')}$，以及界面双轨度量：
> - **现行核实展签阅览度**：$\eta_{\mathsf{Ver}}(B'_c, E') = \dfrac{|B'_c \cap \mathcal{I}_{c, \mathsf{Ver}}^{(E')}|}{\max\bigl(1, |\mathcal{I}_{c, \mathsf{Ver}}^{(E')}|\bigr)}$；
> - **历史到访足迹保留集**：$B'_c = \mathcal{M}_{E \to E'}(B_c)$。
>
> **结论**：
> 1. **更换模型/勘误零丢失**：当展品 $id_0$ 从 `(rev=k, mesh=M_a)` 升级为 `(rev=k+1, mesh=M_b)` 时，$\alpha_{E \to E'}(id_0) = id_0 \in \mathcal{I}_{c, \mathsf{Ver}}^{(E')}$，玩家无需重新跑图盖章，走进展厅直接呈现新模型 $M_b$，借阅证馆藏印章保持点亮；
> 2. **降级 `Placeholder` 零毁档且可逆恢复**：当展品 $id_0 \in B_c$ 因馆方修订从 `Verified` 退化为 `Placeholder`（$id_0 \in \mathcal{I}_c^{(E')} \setminus \mathcal{I}_{c, \mathsf{Ver}}^{(E')}$）时，$id_0$ **依然保留在玩家存档集合 $B'_c$ 中不被擦除**（借阅证中该印章显示为温和的灰金压印*“曾到访 · 展签考据修订中”*），同时现行导览完成度分母自动收缩至 $|\mathcal{I}_{c, \mathsf{Ver}}^{(E')}|$，绝不卡死新老玩家的满收集进度；且一旦后续版本 $E''$ 重新核实恢复 $id_0 \in \mathcal{I}_{c, \mathsf{Ver}}^{(E'')}$，因 $id_0 \in B'_c$ 始终在册，玩家馆藏印章**自动无损复亮**！ $\blacksquare$

---

### 3.3 「纯史实导览过滤算子（Pure-Archival Projection Operator）」 $\mathcal{F}_{\text{archival}}$

面向校庆接待、校友返校导览与严肃校史科普场景，定义布尔导览开关 $\chi_{\text{pure}} \in \{0, 1\}$。令校区场景中所有可渲染/可交互的叙事与动态角色对象总集为 $\mathcal{U}_c = \mathcal{W}_c^{\mathsf{Verified}} \sqcup \mathcal{W}_c^{\mathsf{Placeholder}} \sqcup \mathcal{S}_c \sqcup \mathcal{E}_c^{\text{fiction}}$（其中 $\mathcal{E}_c^{\text{fiction}}$ 为双人剧情触发点、三笺信物与纸猫对话气泡）。

定义纯史实导览过滤算子 $\mathcal{F}_{\text{archival}} : 2^{\mathcal{U}_c} \to 2^{\mathcal{U}_c}$（对应 $\chi_{\text{pure}} = 1$ 时的激活对象集）：
$$\mathcal{F}_{\text{archival}}(X) = X \cap \mathcal{W}_c = \bigl(X \cap \mathcal{W}_c^{\mathsf{Verified}}\bigr) \;\sqcup\; \bigl(X \cap \mathcal{W}_c^{\mathsf{Placeholder}}\bigr)$$
（在展柜列表检索视图下，可进一步复合核实筛选子算子 $\mathcal{F}_{\text{archival}}^+(X) = X \cap \mathcal{W}_c^{\mathsf{Verified}}$）。

**算子性质验证**：
1. **正交投影幂等性**：$\mathcal{F}_{\text{archival}} \circ \mathcal{F}_{\text{archival}} = \mathcal{F}_{\text{archival}}$，且单调保序 $X \subseteq Y \implies \mathcal{F}_{\text{archival}}(X) \subseteq \mathcal{F}_{\text{archival}}(Y)$；
2. **虚构零泄漏（Zero-Fiction Soundness）**：由和类型不交公理 $\mathcal{W}_c \cap (\mathcal{S}_c \sqcup \mathcal{E}_c^{\text{fiction}}) = \emptyset$，恒有 $\mathcal{F}_{\text{archival}}(\mathcal{U}_c) \cap (\mathcal{S}_c \sqcup \mathcal{E}_c^{\text{fiction}}) = \emptyset$，保证纯史实模式下 100% 不出现任何原创剧情对白或虚构人物设定；
3. **存档状态正交不变性**：开启或关闭 $\chi_{\text{pure}}$ 仅为表现层视图函子，对底层磁盘存档映射 $\mathcal{F}_{\text{disk}}$ 的写集为空集 $\emptyset$。

---

## 四、多模式·多校区存档隔离与原子迁移定理（Save Partitioning & Atomic Invariant Proof）

### 4.1 正交存档目录树（兼容 `LocalRecords.cs` 基线 + 四大新增子系统）

全面对照 `LocalRecords.cs`、`PlayerProfile.cs`、`CampusServices.cs` 与 `CampusPackages.cs` 的真实路径拓扑，我们将整个本地持久化空间严格划分为**五个正交顶层域**：
1. **`User/`（跨校区读者借阅证与收藏侧袋域）**：只存纯外观配方与不可变/只增纪念收藏，**绝不含任何校区的可写世界坐标或场景机关状态**；
2. **`Settings/`（全局视听与无障碍偏好域）**：与校区及角色解耦的客户端设置；
3. **`Services/`（校区目录与二进制包缓存交付域）**：可随时清理、校验、重装的内容层，与玩家进度完全分离；
4. **`Imported/`（单向旧版存档迁移回执域）**：独立于 `Maps/` 之外的 `.done` 幂等标记，确保卸载地图不会二次触发旧 `PlayerPrefs` 脏回滚；
5. **`Maps/<Mode>/<schoolId>/<campusId>/`（按模式 × 学校 × 校区三维严格分区的地图状态域）**：每个校区拥有物理隔离的专属子树 $\mathcal{D}(c)$！

容纳既有系统与新增**「校猫守护副卡与本地自定义猫谱」、「一校三笺与校史馆足迹」、「周末串门明信片簿」、「活字印章纸鹤收件箱与跨校车票夹袋」**后的完整正交存档目录树如下：

```text
<SaveParent>/OrigamiCampus/<Player | Foldbook.QA.<Profile>>/   # LocalRecords.Root
├── User/                                                      # [域 1] 跨校读者借阅证与纯收藏侧袋 (零地图坐标依赖)
│   ├── player.json (+ .previous)                              # [既有] PlayerProfile: id, model(Figure), owned/equipped(Gear)
│   ├── cat_roster.json (+ .previous)                          # [新增] 跨校可扮演折纸猫配方谱 (纯 CatPaperRecipe 裁片枚举 + 守护解锁令牌)
│   ├── tickets.json (+ .previous)                             # [新增] 跨校切换 G 铸造的《折纸车票票根》有向边集 E_ticket
│   ├── keepsakes.json (+ .previous)                           # [新增] 借阅证已弹起的各校《立体地标书签》轻量只读徽章摘要
│   ├── visit_postcards.json (+ .previous)                     # [新增] 双人《周末串门》纪念明信片簿元数据台账
│   ├── Postcards/                                             # [新增] 本地排印的串门合照/认领卡缩略图缓存 (纯本机图片，绝不联网上传)
│   │   └── <postcardId>.png
│   └── crane_inbox.json (+ .previous)                         # [新增] 零后端《活字印章·纸鹤传书》收发信箱 (纯枚举词块 ID 解码记录)
│
├── Settings/                                                  # [域 2] 全局客户端设置 (ModeFor(id) == null)
│   ├── Foldbook.Caption.json                                  # [既有] 字幕开关
│   ├── Foldbook.SlowPaper.json                                # [既有] 折纸缓动无障碍开关
│   ├── Foldbook.Theme.json                                    # [既有] 界面纸色主题
│   ├── Foldbook.Audio.Air.json                                # [既有] 环境风声混音音量
│   └── Foldbook.Audio.Action.json                             # [既有] 折纸动作音效音量
│
├── Services/                                                  # [域 3] 校区包目录与二进制缓存 (内容交付平面，卸载不伤 Maps/)
│   ├── catalog-v3.json                                        # [既有] 本地合并后的校区服务目录 (schema = 3)
│   ├── installed-v3                                           # [既有] 内置包首次释放水位线 revision 标记
│   ├── Staging/                                               # [既有] 目录更新暂存区
│   ├── Packs-v3/                                              # [既有] 各地图文本/站点描述 JSON 包 (<school-campus>.json)
│   └── Campuses/                                              # [既有] 按需下载经 SHA-256 校验的校区场景 AssetBundle (.part 原子替换)
│
├── Imported/                                                  # [域 4] LegacyRecords (PlayerPrefs / CFPreferences) 单次导入回执
│   ├── common/                                                # [既有] 全局设置导入回执 (*.json.done)
│   └── zjs/{xiasha,grove,valley}/                             # [既有] 初代三校区历史存档导入回执 (*.json.done)
│
└── Maps/                                                      # [域 5] 三维严格隔离的校区状态域 D(c) = Maps/<Mode>/<schoolId>/<campusId>
    ├── Story/
    │   └── zjs/xiasha/
    │       └── Foldbook.3.Atlas.json (+ .previous/.unreadable/.archive)  # [既有] 下沙单人十二书签《四季邮路》主线
    │
    ├── Duo/
    │   ├── zjs/xiasha/
    │   │   ├── Foldbook.Pair.1.Atlas.json (+ .previous)       # [既有] 旧双人同游存档
    │   │   ├── Foldbook.Tandem.1.json (+ .previous)           # [既有] 《灯火来信》四章信封心象舞台存档
    │   │   ├── Foldbook.Tandem.Walk.1.json (+ .previous)      # [既有+扩展] 《第三副筷子》第一卷《末班车前》(含 supper & sealEpoch)
    │   │   ├── Foldbook.Inbox.{Orange,Jade}.<guid>.json       # [既有] 双人局内互寄明信片原稿
    │   │   └── Foldbook.Visit.Xiasha.1.json (+ .previous)     # [新增] 下沙《周末串门》主客心愿会话快照
    │   ├── ynu/ynu-chenggong/
    │   │   ├── Foldbook.Tandem.Walk.1.json (+ .previous)      # [新增] 第二卷《把星星拍进去》独立进度与晚饭信物 tau_c2
    │   │   └── Foldbook.Visit.YnuChenggong.1.json             # [新增] 呈贡《周末串门》会话快照
    │   ├── xisu/xisu-changan/
    │   │   ├── Foldbook.Tandem.Walk.1.json (+ .previous)      # [新增] 第三卷《三种语言的慢点吃》独立进度与晚饭信物 tau_c3
    │   │   └── Foldbook.Visit.XisuChangan.1.json              # [新增] 长安《周末串门》会话快照
    │   ├── gdut/gdut-dxc/
    │   │   ├── Foldbook.Tandem.Walk.1.json (+ .previous)      # [新增] 第四卷《未完赛的下半场》独立进度与晚饭信物 tau_c4
    │   │   └── Foldbook.Visit.GdutDxc.1.json                  # [新增] 大学城《周末串门》会话快照
    │   └── <schoolId>/<campusId>/                             # [新增] 任意第 N 所高校自动获得周末串门与可选书信专卷槽位
    │       ├── Foldbook.Tandem.Walk.1.json                    # (可选：若该校挂载了双人书信单元卷)
    │       └── Foldbook.Visit.<Scene>.1.json                  # (全校区通用：双人周末串门会话状态)
    │
    └── Explore/
        ├── zjs/xiasha/
        │   ├── Foldbook.Exploration.1.json (+ .previous/.beforeSurvey/.unreadable) # [既有] 下沙漫游坐标、节气天气与收集
        │   ├── Foldbook.Library.FiveLeaves.1.json             # [既有] 校史五叶印记
        │   ├── Foldbook.Supper.Xiasha.1.json                  # [既有] 夜笺：食堂晚饭选择 (-1 / 0 / 1)
        │   ├── Foldbook.Slips.Xiasha.1.json (+ .previous)     # [新增] 一校三笺：晨笺/暮笺状态与立体书签弹出幂等位
        │   ├── Foldbook.Mascots.Xiasha.1.json (+ .previous)   # [新增] 本校吉祥物猫三时辰结缘、守护副卡与本地安家驻校猫
        │   └── Foldbook.Archival.Xiasha.1.json (+ .previous)  # [新增] 校史馆稳定 exhibitId 到访印章与纯史实导览开关
        └── <schoolId>/<campusId>/                             # [既有+新增] 所有来访校区 (grove, valley, gdut-dxc, ynu-chenggong, xisu-*, ...)
            ├── Foldbook.<Scene>.1.json (+ .previous/.unreadable) # [既有] CampusArchive.Page (坐标、anchor、offset、20纸印、航迹)
            ├── Foldbook.Supper.<Scene>.1.json                 # [既有] 夜笺：CampusSupper 单整数晚饭回信 (100% 原样保留)
            ├── Foldbook.Slips.<Scene>.1.json (+ .previous)    # [新增] 该校《一校三笺》晨笺/暮笺与立体书签状态
            ├── Foldbook.Mascots.<Scene>.1.json (+ .previous)  # [新增] 该校驻校猫结缘守护副卡与仅驻扎该校的自定义校猫作息绑定
            └── Foldbook.Archival.<Scene>.1.json (+ .previous) # [新增] 该校校史馆稳定 exhibitId 阅览足迹
```

#### 存档实体关系图（ER Diagram）

```mermaid
erDiagram
    USER_PROFILE ||--o{ USER_CAT_ROSTER : "解锁扮演/本地剪纸"
    USER_PROFILE ||--o{ USER_TICKET_EDGE : "按G跨校首达铸造"
    USER_PROFILE ||--o{ USER_VISIT_POSTCARD : "周末串门完局排印"
    USER_PROFILE ||--o{ USER_CRANE_LETTER : "活字短码离线收发"
    USER_PROFILE ||--o{ USER_POPUP_SUMMARY : "三笺集齐徽章投影"

    CAMPUS_SCOPE ||--o| EXPLORE_ARCHIVE : "Maps/Explore/scope"
    CAMPUS_SCOPE ||--o| CAMPUS_SUPPER : "Foldbook.Supper.Scene.1"
    CAMPUS_SCOPE ||--o| CAMPUS_THREE_SLIPS : "Foldbook.Slips.Scene.1"
    CAMPUS_SCOPE ||--o| CAMPUS_MASCOT_BOND : "Foldbook.Mascots.Scene.1"
    CAMPUS_SCOPE ||--o| CAMPUS_ARCHIVAL_LOG : "Foldbook.Archival.Scene.1"
    CAMPUS_SCOPE ||--o| DUO_EPISTOLARY_SAVE : "Maps/Duo/scope"

    CAMPUS_THREE_SLIPS }o--|| CAMPUS_SUPPER : "只读投影 NightSlip (meal >= 0)"
    CAMPUS_THREE_SLIPS ||--o| USER_POPUP_SUMMARY : "幂等触发立体地标书签"
    CAMPUS_MASCOT_BOND ||--o{ USER_CAT_ROSTER : "签发守护副卡授权化身外观"
    DUO_EPISTOLARY_SAVE }o..o{ DUO_EPISTOLARY_SAVE : "只读软投影 Pi_c(tau) (零跨校写入)"

    CAMPUS_SCOPE {
        string schoolId PK "正则 [a-z0-9-]{1,24}"
        string campusId PK "全局唯一服务 ID"
        string scene "Unity 场景名"
        int edition "地图几何版次"
    }
    USER_PROFILE {
        int version "固定 1"
        string id "读者署名"
        int model "Figure 枚举或自定义猫槽"
        int owned "Gear 位掩码"
        int equipped "当前穿戴位掩码"
    }
    USER_CAT_ROSTER {
        string rosterId PK "UUID 或 guardian:<school>:<catId>"
        string nickname "仅本地显示的校猫昵称"
        string originScope "结缘或创建的来源校区标记"
        object recipe "CatPaperRecipe 6层纯枚举裁片配方"
    }
    USER_TICKET_EDGE {
        string edgeKey PK "fromScope->toScope 有向主键"
        string fromScope "出发校区 schoolId/id"
        string toScope "到达校区 schoolId/id"
        string ticketKind "IntraCityShuttle 或 InterCityRail"
        int distanceKm "邮路里程"
        string firstArrivedAt "ISO-8601 首次打通时间"
        int tripCount "累计漫游次数"
    }
    CAMPUS_THREE_SLIPS {
        int schema "固定 1"
        string campus "场景名校验绑定"
        int morningState "0:未拾 1:持借书卡 2:已拼齐"
        int duskState "0:未达 1:已达秘境 2:已拾草稿"
        bool popupUnfolded "立体书签弹出幂等锁"
        string completedAt "首次集齐三笺时间戳"
    }
    CAMPUS_MASCOT_BOND {
        int schema "固定 1"
        string campus "场景名校验绑定"
        array guardianBonds "内置校猫三时辰结缘位与副卡签发记录"
        array localResidents "驻扎本校 siteId 作息的自定义校猫列表"
    }
    CAMPUS_ARCHIVAL_LOG {
        int schema "固定 1"
        string campus "场景名校验绑定"
        bool pureArchivalMode "纯史实导览过滤偏好"
        array visitedExhibits "稳定 exhibitId 与首次核阅时间"
    }
    DUO_EPISTOLARY_SAVE {
        int edition "兼容 1 及扩展 2"
        int chapter "0..3 已解锁最高幕"
        int bookmark "0..1 幕内拍位"
        bool complete "终幕完结标志"
        int supper "0:未完 1:同甲 2:同乙 3:异菜"
        int sealEpoch "单调递增封缄纪元 e_c"
    }
    USER_VISIT_POSTCARD {
        string postcardId PK "本地唯一明信片编号"
        string campusScope "串门东道主校区"
        string hostName "东道主署名快照"
        string guestName "来访老友署名快照"
        array dishes "拼桌两道菜枚举快照"
        string stampedAt "排印日期"
    }
    USER_CRANE_LETTER {
        string craneId PK "短码 SHA-256 前缀去重键"
        string rawStampCode "OC-POST-... 纯枚举校验短码"
        string senderScope "发信校区标识 (无需本地已安装)"
        array wordBlockIds "活字词块枚举 ID 三元组"
        string receivedAt "拆信时间"
    }
```

#### `LocalRecords.ModeFor` 路由扩展契约
为使上述新增校区级存档无缝复用 `LocalRecords.FileFor(key)` 的自动分目录能力，仅需将 `LocalRecords.ModeFor(string id)` 的前缀判别表做纯增量正交扩展（100% 保持既有键路由不变）：
- `id.StartsWith("Foldbook.Slips.")` $\lor$ `id.StartsWith("Foldbook.Mascots.")` $\lor$ `id.StartsWith("Foldbook.Archival.")` $\implies \texttt{"Explore"}$；
- `id.StartsWith("Foldbook.Visit.")` $\implies \texttt{"Duo"}$。

---

### 4.2 核心 JSON Schema 规范（Draft 2020-12）

以下给出五大核心新增/演进数据结构的严格 JSON Schema 定义（禁止自由未校验字段，所有文本长度、枚举域与正则边界显式封闭）。

#### Schema A：单人《一校三笺》校区存档 `Foldbook.Slips.<Scene>.1.json`
```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://origamicampus.org/schemas/save/campus-three-slips.v1.json",
  "title": "CampusThreeSlipsRecord",
  "type": "object",
  "additionalProperties": false,
  "required": ["schema", "campus", "morningState", "duskState", "popupUnfolded"],
  "properties": {
    "schema": { "type": "integer", "const": 1 },
    "campus": { "type": "string", "pattern": "^[A-Z][A-Za-z0-9]{1,31}$" },
    "morningState": {
      "type": "integer",
      "enum": [0, 1, 2],
      "description": "0=Unfound, 1=ClueHeld, 2=Matched (NightSlip is projected read-only from Foldbook.Supper.<Scene>.1)"
    },
    "duskState": {
      "type": "integer",
      "enum": [0, 1, 2],
      "description": "0=Unfound, 1=NookRevealed, 2=DraftCollected"
    },
    "popupUnfolded": {
      "type": "boolean",
      "description": "Monotone idempotent latch: once true (morningState==2 && duskState==2 && supperMeal in {0,1}), never reverts to false"
    },
    "completedAtUtc": {
      "type": "string",
      "format": "date-time"
    }
  }
}
```

#### Schema B：跨校《折纸车票夹袋》有向边存档 `User/tickets.json`
```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://origamicampus.org/schemas/save/user-tickets.v1.json",
  "title": "TicketStubPocket",
  "type": "object",
  "additionalProperties": false,
  "required": ["schema", "edges"],
  "properties": {
    "schema": { "type": "integer", "const": 1 },
    "edges": {
      "type": "array",
      "maxItems": 1024,
      "items": {
        "type": "object",
        "additionalProperties": false,
        "required": ["fromScope", "toScope", "ticketKind", "distanceKm", "verseId", "firstArrivedAtUtc", "tripCount"],
        "properties": {
          "fromScope": { "type": "string", "pattern": "^[a-z0-9-]{1,24}/[a-z0-9-]{1,24}$" },
          "toScope": { "type": "string", "pattern": "^[a-z0-9-]{1,24}/[a-z0-9-]{1,24}$" },
          "ticketKind": { "type": "string", "enum": ["IntraCityShuttle", "InterCityRail"] },
          "distanceKm": { "type": "integer", "minimum": 1, "maximum": 25000 },
          "verseId": { "type": "string", "pattern": "^[a-z0-9_-]{1,32}$" },
          "firstArrivedAtUtc": { "type": "string", "format": "date-time" },
          "tripCount": { "type": "integer", "minimum": 1 }
        }
      }
    }
  }
}
```

#### Schema C：校史馆「白卡 × 米笺」双色展陈清单 `<Scene>Archival.json` 与玩家足迹 `Foldbook.Archival.<Scene>.1.json`
```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://origamicampus.org/schemas/content/campus-archival-manifest.v1.json",
  "title": "CampusArchivalManifest",
  "type": "object",
  "additionalProperties": false,
  "required": ["schema", "schoolId", "campusId", "scene", "nodes"],
  "properties": {
    "schema": { "type": "integer", "const": 1 },
    "schoolId": { "type": "string", "pattern": "^[a-z0-9-]{1,24}$" },
    "campusId": { "type": "string", "pattern": "^[a-z0-9-]{1,24}$" },
    "scene": { "type": "string", "pattern": "^[A-Z][A-Za-z0-9]{1,31}$" },
    "aliases": {
      "type": "object",
      "description": "Optional lossless redirect map oldExhibitId -> canonicalExhibitId",
      "propertyNames": { "pattern": "^[a-z0-9-]+:[a-z0-9-]+:[a-z0-9_-]{1,40}$" },
      "additionalProperties": { "type": "string", "pattern": "^[a-z0-9-]+:[a-z0-9-]+:[a-z0-9_-]{1,40}$" }
    },
    "nodes": {
      "type": "array",
      "items": {
        "oneOf": [
          { "$ref": "#/$defs/VerifiedWhiteCard" },
          { "$ref": "#/$defs/PlaceholderWhiteCard" },
          { "$ref": "#/$defs/StoryCreamSlip" }
        ]
      }
    }
  },
  "$defs": {
    "VerifiedWhiteCard": {
      "type": "object",
      "additionalProperties": false,
      "required": [
        "paperStock", "provenanceState", "exhibitId", "revision", "siteId",
        "title", "era", "bodyText", "meshAssetId", "sourceTitle", "sourceUrl",
        "licenseState", "licenseNote", "verifiedAt"
      ],
      "properties": {
        "paperStock": { "const": "ArchivalWhite" },
        "provenanceState": { "const": "Verified" },
        "exhibitId": { "type": "string", "pattern": "^[a-z0-9-]+:[a-z0-9-]+:[a-z0-9_-]{1,40}$" },
        "revision": { "type": "integer", "minimum": 1 },
        "siteId": { "type": "string", "maxLength": 64 },
        "title": { "type": "string", "minLength": 1, "maxLength": 48 },
        "era": { "type": "string", "minLength": 2, "maxLength": 32 },
        "bodyText": { "type": "string", "minLength": 1, "maxLength": 360 },
        "meshAssetId": { "type": "string", "pattern": "^[A-Za-z0-9_-]{1,48}$" },
        "sourceTitle": { "type": "string", "minLength": 2, "maxLength": 120 },
        "sourceUrl": { "type": "string", "format": "uri", "pattern": "^https://" },
        "licenseState": {
          "type": "string",
          "enum": ["PublicDomain", "OfficialArchiveAuthorized", "OpenSourceCompatible"]
        },
        "licenseNote": { "type": "string", "minLength": 2, "maxLength": 140 },
        "verifiedAt": { "type": "string", "format": "date" }
      }
    },
    "PlaceholderWhiteCard": {
      "type": "object",
      "additionalProperties": false,
      "required": [
        "paperStock", "provenanceState", "exhibitId", "revision", "siteId",
        "title", "licenseState", "placeholderReason"
      ],
      "properties": {
        "paperStock": { "const": "ArchivalWhite" },
        "provenanceState": { "const": "Placeholder" },
        "exhibitId": { "type": "string", "pattern": "^[a-z0-9-]+:[a-z0-9-]+:[a-z0-9_-]{1,40}$" },
        "revision": { "type": "integer", "minimum": 1 },
        "siteId": { "type": "string", "maxLength": 64 },
        "title": { "type": "string", "minLength": 1, "maxLength": 48 },
        "licenseState": {
          "type": "string",
          "enum": ["PendingVerification", "RevokedOrRestricted"]
        },
        "placeholderReason": {
          "type": "string",
          "enum": ["AwaitingPublicSource", "LicenseInReview", "CuratorFeedbackRevision", "ArtifactModelUpdating"]
        }
      }
    },
    "StoryCreamSlip": {
      "type": "object",
      "additionalProperties": false,
      "required": ["paperStock", "slipId", "siteId", "category", "title", "bodyText", "watermark"],
      "properties": {
        "paperStock": { "const": "StoryCream" },
        "slipId": { "type": "string", "pattern": "^[a-z0-9_-]{1,48}$" },
        "siteId": { "type": "string", "maxLength": 64 },
        "category": { "type": "string", "enum": ["CampusLegend", "AlumniFiction", "PostalCatNote"] },
        "title": { "type": "string", "minLength": 1, "maxLength": 48 },
        "bodyText": { "type": "string", "minLength": 1, "maxLength": 240 },
        "watermark": { "const": "纸上书信 · 游戏原创故事" }
      }
    }
  }
}
```

对应的玩家校史馆足迹存档 `Foldbook.Archival.<Scene>.1.json` 极简无耦合 Schema：
```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://origamicampus.org/schemas/save/campus-archival-progress.v1.json",
  "title": "CampusArchivalProgress",
  "type": "object",
  "additionalProperties": false,
  "required": ["schema", "campus", "pureArchivalMode", "visitedExhibits"],
  "properties": {
    "schema": { "type": "integer", "const": 1 },
    "campus": { "type": "string", "pattern": "^[A-Z][A-Za-z0-9]{1,31}$" },
    "pureArchivalMode": { "type": "boolean" },
    "visitedExhibits": {
      "type": "array",
      "maxItems": 256,
      "items": {
        "type": "object",
        "additionalProperties": false,
        "required": ["exhibitId", "firstReadAtUtc"],
        "properties": {
          "exhibitId": { "type": "string", "pattern": "^[a-z0-9-]+:[a-z0-9-]+:[a-z0-9_-]{1,40}$" },
          "firstReadAtUtc": { "type": "string", "format": "date-time" }
        }
      }
    }
  }
}
```

#### Schema D：校猫守护副卡与本地驻校猫 `Foldbook.Mascots.<Scene>.1.json`（含通用 `CatPaperRecipe`）
```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://origamicampus.org/schemas/save/campus-mascots.v1.json",
  "title": "CampusMascotBondAndResidents",
  "type": "object",
  "additionalProperties": false,
  "required": ["schema", "campus", "guardianBonds", "localResidents"],
  "properties": {
    "schema": { "type": "integer", "const": 1 },
    "campus": { "type": "string", "pattern": "^[A-Z][A-Za-z0-9]{1,31}$" },
    "guardianBonds": {
      "type": "array",
      "maxItems": 32,
      "items": {
        "type": "object",
        "additionalProperties": false,
        "required": ["mascotId", "sunnySit", "rainUmbrella", "duskPaperFish", "guardianCardIssued"],
        "properties": {
          "mascotId": { "type": "string", "pattern": "^[a-z0-9-]{1,40}$" },
          "sunnySit": { "type": "boolean" },
          "rainUmbrella": { "type": "boolean" },
          "duskPaperFish": { "type": "boolean" },
          "guardianCardIssued": { "type": "boolean" },
          "readerSignature": { "type": "string", "maxLength": 24 },
          "issuedAtUtc": { "type": "string", "format": "date-time" }
        }
      }
    },
    "localResidents": {
      "type": "array",
      "maxItems": 12,
      "description": "Custom cats settled specifically into THIS campus's siteIds",
      "items": {
        "type": "object",
        "additionalProperties": false,
        "required": ["residentId", "nickname", "temperament", "recipe", "haunts"],
        "properties": {
          "residentId": { "type": "string", "pattern": "^[a-f0-9]{16,32}$" },
          "nickname": { "type": "string", "pattern": "^[A-Za-z0-9_\\-\\u3400-\\u4DBF\\u4E00-\\u9FFF]{1,16}$" },
          "temperament": {
            "type": "string",
            "enum": ["AffectionateGreeter", "CoolAuditor", "CanteenRegular", "SunbathingSleeper"]
          },
          "recipe": { "$ref": "#/$defs/CatPaperRecipe" },
          "haunts": {
            "type": "object",
            "additionalProperties": false,
            "required": ["day", "dusk", "night", "rain"],
            "properties": {
              "day": { "type": "string", "maxLength": 64 },
              "dusk": { "type": "string", "maxLength": 64 },
              "night": { "type": "string", "maxLength": 64 },
              "rain": { "type": "string", "maxLength": 64 }
            }
          }
        }
      }
    }
  },
  "$defs": {
    "CatPaperRecipe": {
      "type": "object",
      "additionalProperties": false,
      "required": ["baseStock", "coatPattern", "pawsAndBib", "faceMarks", "earSwitch", "tailStyle", "keepsake"],
      "properties": {
        "baseStock": {
          "type": "string",
          "enum": [
            "XuanWhite", "WarmGinger", "PaleGinger", "InkBlack", "SlateCardboard",
            "KraftCaramel", "SilverSketch", "CreamRice", "ApricotBuff", "CharcoalPulp",
            "TeaTinted", "MistyBlue", "CinnamonKraft", "Oatmeal", "FrostWhite", "Walnut"
          ]
        },
        "coatPattern": {
          "type": "string",
          "enum": [
            "Solid", "GingerWhiteBangs", "BlackWhiteBangs", "TuxedoSheriff",
            "CalicoPatchwork", "TortoiseshellGold", "TabbyFoldStripes", "SiameseToastedEdge", "BackHeartCutout"
          ]
        },
        "pawsAndBib": {
          "type": "string",
          "enum": ["Plain", "FourWhiteMittens", "SingleWhiteSock", "WhiteTriangleBib", "MittensAndBib"]
        },
        "faceMarks": {
          "type": "string",
          "enum": [
            "AmberRoundEyes_PinkNose", "EmeraldRoundEyes_PinkNose", "IceBlueEyes_PinkNose",
            "OddEyed_AmberBlue", "SleepySlitEyes_BlackNose", "BeautyMole_WhiskerStrips"
          ]
        },
        "earSwitch": {
          "type": "string",
          "enum": ["IntactFoldedEars", "LeftEarTippedTNR", "RightEarNotchedTNR"]
        },
        "tailStyle": {
          "type": "string",
          "enum": ["LongStraightTail", "HalfBobbedTail", "BobbedKinkTail"]
        },
        "keepsake": {
          "type": "string",
          "enum": [
            "None", "MiniLibraryBadge", "TinyCanteenSpoon", "GinkgoLeafPin",
            "SakuraPetalPin", "RedCamelliaPin", "PaperScarf", "NoSausageTag"
          ]
        }
      }
    }
  }
}
```
*注*：`User/cat_roster.json` 直接复用上述 `#/$defs/CatPaperRecipe`（仅存 `{ rosterId, nickname, originScope, unlockKind: "CustomCutout" | "GuardianSubCard", recipe }`，**彻底剥离 `haunts` 校区地点字段**，故可在全球任意校区安全扮演）。

#### Schema E：零后端《纸鹤收件箱》`User/crane_inbox.json` 与《周末串门明信片簿》`User/visit_postcards.json`
```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://origamicampus.org/schemas/save/user-postal-pocket.v1.json",
  "title": "UserPostalPocketSchemas",
  "$defs": {
    "CraneInbox": {
      "type": "object",
      "additionalProperties": false,
      "required": ["schema", "receivedCranes"],
      "properties": {
        "schema": { "type": "integer", "const": 1 },
        "receivedCranes": {
          "type": "array",
          "maxItems": 512,
          "items": {
            "type": "object",
            "additionalProperties": false,
            "required": [
              "craneId", "stampCode", "senderScope", "locationTimeBlockId",
              "dailyMomentBlockId", "invitationBlockId", "sealStampId", "catSilhouetteRecipe", "openedAtUtc"
            ],
            "properties": {
              "craneId": { "type": "string", "pattern": "^[a-f0-9]{16}$" },
              "stampCode": { "type": "string", "pattern": "^OC-POST-[A-Z0-9]{4}(-[A-Z0-9]{4}){3,6}$" },
              "senderScope": { "type": "string", "pattern": "^[a-z0-9-]{1,24}/[a-z0-9-]{1,24}$" },
              "locationTimeBlockId": { "type": "integer", "minimum": 0, "maximum": 4095 },
              "dailyMomentBlockId": { "type": "integer", "minimum": 0, "maximum": 4095 },
              "invitationBlockId": { "type": "integer", "minimum": 0, "maximum": 4095 },
              "sealStampId": { "type": "integer", "minimum": 0, "maximum": 1023 },
              "catSilhouetteRecipe": { "type": "integer", "minimum": 0, "maximum": 16777215 },
              "openedAtUtc": { "type": "string", "format": "date-time" }
            }
          }
        }
      }
    },
    "VisitPostcardAlbum": {
      "type": "object",
      "additionalProperties": false,
      "required": ["schema", "postcards"],
      "properties": {
        "schema": { "type": "integer", "const": 1 },
        "postcards": {
          "type": "array",
          "maxItems": 256,
          "items": {
            "type": "object",
            "additionalProperties": false,
            "required": [
              "postcardId", "campusScope", "hostLabel", "guestLabel",
              "hostLook", "guestLook", "wishesCompleted", "dishes", "snapshotFile", "stampedAtUtc"
            ],
            "properties": {
              "postcardId": { "type": "string", "pattern": "^[a-f0-9]{24}$" },
              "campusScope": { "type": "string", "pattern": "^[a-z0-9-]{1,24}/[a-z0-9-]{1,24}$" },
              "hostLabel": { "type": "string", "maxLength": 24 },
              "guestLabel": { "type": "string", "maxLength": 24 },
              "hostLook": { "type": "integer", "minimum": 0, "maximum": 4095 },
              "guestLook": { "type": "integer", "minimum": 0, "maximum": 4095 },
              "wishesCompleted": {
                "type": "array",
                "minItems": 1,
                "maxItems": 3,
                "items": { "type": "string", "pattern": "^[a-z0-9_-]{1,32}$" }
              },
              "dishes": {
                "type": "array",
                "minItems": 2,
                "maxItems": 2,
                "items": { "type": "integer", "minimum": 0, "maximum": 1 }
              },
              "snapshotFile": { "type": "string", "pattern": "^[a-f0-9]{24}\\.png$" },
              "stampedAtUtc": { "type": "string", "format": "date-time" }
            }
          }
        }
      }
    }
  }
}
```

#### Schema F：跨校双人书信卷向后兼容存档 `Foldbook.Tandem.Walk.1.json`
```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://origamicampus.org/schemas/save/duo-epistolary-record.v1.json",
  "title": "TandemEpistolaryRecord",
  "type": "object",
  "additionalProperties": false,
  "required": ["edition", "chapter", "bookmark", "complete", "supper"],
  "properties": {
    "edition": { "type": "integer", "enum": [1, 2] },
    "chapter": { "type": "integer", "minimum": 0, "maximum": 3 },
    "bookmark": { "type": "integer", "enum": [0, 1] },
    "leaf": { "type": "boolean", "default": false },
    "complete": { "type": "boolean" },
    "supper": {
      "type": "integer",
      "enum": [0, 1, 2, 3],
      "description": "0=Unfinished, 1=BothDishA, 2=BothDishB, 3=MixedDishes"
    },
    "sealEpoch": {
      "type": "integer",
      "minimum": 0,
      "default": 0,
      "description": "Monotone counter incremented on every terminal supper seal for fibered semilattice ordering"
    }
  },
  "if": { "properties": { "complete": { "const": true } } },
  "then": {
    "properties": {
      "chapter": { "const": 3 },
      "supper": { "enum": [1, 2, 3] }
    }
  }
}
```

---

### 4.3 写盘原子性、包卸载/版本迁移与跨校区绝对隔离的形式化证明

#### 1. 写盘原子性与双槽滚动恢复不变量（对齐 `LocalRecords.Write` & `CampusArchive.Store`）

将底层文件系统抽象为部分映射 $\mathcal{F} : \mathcal{P} \rightharpoonup \Sigma_{\text{byte}}^*$。考察 `LocalRecords.Write(dst, raw)` 的四步原语序列：
1. $\mathsf{CreateExclusive}(p_{\text{tmp}})$，其中 $p_{\text{tmp}} = p_{\text{dst}} \mathbin{\Vert} \texttt{"."} \mathbin{\Vert} \mathrm{guid} \mathbin{\Vert} \texttt{".tmp"} \notin \mathrm{dom}(\mathcal{F})$；
2. $\mathsf{WriteAndFsync}(p_{\text{tmp}}, \mathrm{UTF8}(\mathit{raw}))$（对应 `stream.Write(...)` + `stream.Flush(true)`，强制落盘至非易失介质）；
3. $\mathsf{AtomicRename}(p_{\text{tmp}} \to p_{\text{dst}})$（对应 `File.Replace(tmp, dst, null)` 或 `File.Move(tmp, dst)`，在单卷 POSIX VFS / Windows NTFS 上为单目录项指针原子切换）；
4. `finally` 块清理残留 $p_{\text{tmp}}$。

结合 `CampusArchive` / `ExploreArchive` / `TandemRecord` 的**双槽滚动备份协议（Dual-Slot Rolling Protocol）**，规定批处理刷盘 `LocalRecords.Save()` 的显式拓扑写序：
$$p.\texttt{beforeSurvey} \;\prec\; p.\texttt{unreadable} \;\prec\; p.\texttt{previous} \;\prec\; p\;\text{（主槽位）}$$

##### 定理 4.1（崩溃原子性与单点损坏无损自愈定理）
> 设任意存档槽位主路径为 $p$，其前序已落盘状态满足健康不变量 $\mathsf{Healthy}(\mathcal{F}) \iff \mathsf{Valid}(\mathcal{F}(p)) \lor \mathsf{Valid}(\mathcal{F}(p.\texttt{previous}))$。在执行任意一次存档事务期间，无论在指令流的任意位置发生进程崩溃、断电或磁盘满 `IOException`，崩溃后文件状态 $\mathcal{F}'$ 恒满足 $\mathsf{Healthy}(\mathcal{F}')$，且绝不出现半截 JSON（Torn File）。

**证明**：
- **若崩溃发生在单文件 `Write` 的步骤 1 或 2**：目录项 $p_{\text{dst}}$ 尚未被触碰，$\mathcal{F}'(p) = \mathcal{F}(p)$ 且 $\mathcal{F}'(p.\texttt{previous}) = \mathcal{F}(p.\texttt{previous})$；未完成的 $p_{\text{tmp}}$ 后缀为 `.tmp`，不匹配任何 `Foldbook.*.json` 键名，对加载器完全不可见。
- **若崩溃发生在步骤 3**：由于步骤 2 已完成 `Flush(true)` 数据块刷盘，且元数据重命名在操作系统内核具有原子性，故 $\mathcal{F}'(p_{\text{dst}}) \in \{\mathcal{F}(p_{\text{dst}}), \mathbf{b}_{\text{new}}\}$，二者皆为完整 UTF-8 JSON 字节序列。
- **多文件双槽交替期间的中断安全性**：按拓扑写序：
  - 若旧主槽 $\mathcal{F}(p)$ 合法（$\mathsf{Valid}(\mathcal{F}(p)) = \mathsf{true}$）：先将 $\mathcal{F}(p)$ 原子写入 $p.\texttt{previous}$（中断前 $\mathcal{F}(p)$ 仍合法；完成后 $\mathcal{F}'(p.\texttt{previous}) = \mathcal{F}(p)$ 合法），再将新合法快照 $\mathbf{b}_{\text{new}}$ 原子写入 $p$（中断前 $p.\texttt{previous}$ 已合法兜底；完成后二者皆合法）。
  - 若旧主槽 $\mathcal{F}(p)$ 曾遭外部篡改损坏（$\mathsf{Valid}(\mathcal{F}(p)) = \mathsf{false}$，此时由归纳假设 $\mathsf{Valid}(\mathcal{F}(p.\texttt{previous})) = \mathsf{true}$）：协议将损坏字节转存至 $p.\texttt{unreadable}$ 供排障取证，**跳过对 $p.\texttt{previous}$ 的覆盖**（对应 `CampusArchive.cs` 第 111 行 `if (LocalRecords.HasKey(slot) && !Recovered)`），随后直接用 $\mathbf{b}_{\text{new}}$ 修复 $p$。整个窗口期内 $p.\texttt{previous}$ 始终保持合法！
因此 $\mathsf{Healthy}(\mathcal{F}')$ 在一切故障轨迹下恒为真。 $\blacksquare$

---

#### 2. 校区包卸载/重装与跨版本几何升级安全锚点回退证明

```mermaid
flowchart TD
    Start["加载校区 c 存档 Page (存档版次 E, 现行地图版次 E')"] --> CheckPrimary{"主槽位 .1.json\nJSON 与基础数值有效?"}
    CheckPrimary -- "否 (缺失或损坏)" --> BackupCheck{"备份槽 .1.previous.json\n存在且有效?"}
    BackupCheck -- "否" --> InitStart["初始化新页: position = sheet.Start\n(必在边界 border 内)"]
    BackupCheck -- "是 (标记 Recovered = true)" --> CheckGeom
    CheckPrimary -- "是" --> CheckGeom{"E == E' 且 Finite(position)\n且 sheet.border.Contains(position)?"}

    CheckGeom -- "是 (Level 0 原位保持)" --> CleanTrail["保留原坐标 position\n过滤越界历史航迹点 trail"]
    CheckGeom -- "否 (版次升级 E != E' 或坐标越界)" --> ClearPassage["清空瞬态载具 passage = null\n查找稳定锚点 site = Find(sites, anchor)"]

    ClearPassage --> HasAnchor{"site != null 且 Finite(offset)\n且 ||offset||^2 < 900?"}
    HasAnchor -- "是 (Level 1 局部刚体协变重映射)" --> TransformPos["计算候选点 p' = site.Door + site.rotation * offset"]
    HasAnchor -- "否" --> FallbackStart["Level 2 回退校区入口安全锚点:\nposition = sheet.Start"]

    TransformPos --> CheckCandidate{"sheet.border.Contains(p')\n且非涉水/非封闭体块内部?"}
    CheckCandidate -- "是" --> UseCandidate["采用重映射坐标 position = p'"]
    CheckCandidate -- "否 (偏移点落在新增湖面或墙内)" --> CheckDoor{"sheet.border.Contains(site.Door)?"}
    CheckDoor -- "是" --> UseDoor["退至地标门廊锚点 position = site.Door"]
    CheckDoor -- "否" --> FallbackStart

    InitStart --> Ready["安全进入校区 c (离散纸印/三笺/校猫/晚饭 100% 保留)"]
    CleanTrail --> Ready
    UseCandidate --> Ready
    UseDoor --> Ready
    FallbackStart --> Ready
```

##### 定理 4.2（包生命周期与跨版次几何迁移安全性定理）
> 1. **卸载/重装无损性**：设内容交付目录为 $\mathcal{C}_{\text{bin}} = \mathcal{P}(\texttt{Services/Campuses/})$。对任意非活跃校区 $c$（$\mathrm{scene}(c) \neq \mathrm{active}$），执行卸载 `CampusPackages.Remove(c)` 再执行重装 `CampusPackages.Prepare(c)`，玩家在校区 $c$ 的全模式状态域 $\mathcal{D}(c)$ 与借阅证域 $\mathcal{D}_{\text{User}}$ 保持逐字节恒等不变。
> 2. **跨版次几何升级不卡死性（Anchor Fallback Safety）**：当校区包从几何版次 $E$ 升级至 $E'$（`sheet.edition` 递增、建筑平移旋转、纸页边界 $\Omega_c^{(E')}$ 裁剪或删除旧建筑）时，设加载器重定位算子为 $\mathcal{K}_{E \to E'}$。只要新版地图数据通过 `CampusSheet.Read` 静态门禁，则对任意旧存档状态 $p \in \mathsf{Page}^{(E)}$，迁移后坐标 $\mathbf{x}' = \mathcal{K}_{E \to E'}(p)$ **100% 为有限实向量且严格位于安全可行域 $\Omega_{c, \text{safe}}^{(E')}$ 内**，且离散收集进度无损继承。

**证明**：
1. `CampusPackages.Remove` 仅对 `Services/Campuses/<entry.Name>` 调用 `File.Delete`；`CampusPackages.Prepare` 仅在 `Services/Campuses/` 内创建 `.part` 临时文件并在通过长度及 SHA-256 摘要校验后替换缓存包。二者写集均包含于 $\mathcal{C}_{\text{bin}}$，而 $\mathcal{C}_{\text{bin}} \cap (\mathcal{D}(c) \cup \mathcal{D}_{\text{User}}) = \emptyset$，故状态逐字节恒等。
2. 在新版地图加载阶段，`CampusSheet.Read(scene)`（`CampusSheet.cs` 第 151、164 行）强制校验两条静态几何公理：
   $$(\text{A1})\;\; \forall s \in \mathcal{S}_c^{(E')},\;\; \mathbf{d}_s^{(E')} \in \Omega_c^{(E')}; \qquad (\text{A2})\;\; \mathbf{x}_{\text{start}}^{(E')} \in \Omega_c^{(E')}$$
   违背任一条的新版包在 `Select()` 阶段即被 `InvalidDataException / FormatException` 拒绝挂载。因此，对于通过门禁的任意新版 $E'$：
   - 若旧存档满足 $E = E' \land \mathbf{x} \in \Omega_{c, \text{safe}}^{(E')}$，走 Level 0 原位保留；
   - 否则触发重定位：若稳定锚点 $a \in \mathcal{S}_c^{(E')}$ 仍存在，局部刚体标架变换 $\tilde{\mathbf{x}} = \mathbf{d}_a^{(E')} + R_a^{(E')} \boldsymbol{\delta}$（其中存储时 $\boldsymbol{\delta} = (R_a^{(E)})^{-1}(\mathbf{x} - \mathbf{d}_a^{(E)})$）精确抵消了建筑在地图修版时的整体平移与绕 $Y$ 轴旋转！若 $\tilde{\mathbf{x}} \in \Omega_{c, \text{safe}}^{(E')}$ 则采用 $\tilde{\mathbf{x}}$；若周边新增水体或围墙导致 $\tilde{\mathbf{x}}$ 不可站立，则退至地标门廊点 $\mathbf{d}_a^{(E')}$，由公理 (A1) 知 $\mathbf{d}_a^{(E')} \in \Omega_c^{(E')}$；
   - 若旧锚点 $a$ 在 $E'$ 中已被整体移除（$a \notin \mathcal{S}_c^{(E')}$），则走 Level 2 回退至 $\mathbf{x}_{\text{start}}^{(E')}$，由公理 (A2) 知 $\mathbf{x}_{\text{start}}^{(E')} \in \Omega_c^{(E')}$ 恒成立！
   同时，`stamps`、`seen`、`Foldbook.Supper.<Scene>.1`、`Foldbook.Slips.<Scene>.1`、`Foldbook.Mascots.<Scene>.1` 与 `Foldbook.Archival.<Scene>.1` 均通过稳定字符串 ID 索引，与三维坐标变换完全正交，故全部收集进度无损继承。 $\blacksquare$

---

#### 3. 跨校区状态域绝对隔离主定理（Master Theorem of Cross-Campus Non-Interference）

为了从根源上杜绝“在校区 $A$ 游玩/装模组/崩溃/改档却意外污染校区 $B$ 存档”的任何可能性，我们在编码契约上施加**基于能力令牌的作用域访问控制（Capability-Scoped Access Control）**：

1. **写入路径构造器封闭性**：一切地图模式存档写入必须经过 `LocalRecords.FileFor(key)`：
   - 键合法性门禁：$\mathrm{ValidKey}(k) \iff k.\mathrm{StartsWith}(\mathrm{Prefix} + \texttt{"Foldbook."}) \land |k| \le 200 \land k \cap (\{\texttt{'/'}, \texttt{'\textbackslash'}\} \cup \mathrm{InvalidFileNameChars}) = \emptyset$；
   - 目标路径解析：当 $\mathrm{ModeFor}(id) = m \in \mathcal{M}$ 时，唯一写入路径为：
     $$\mathrm{Path}(c_{\text{act}}, m, id) = \mathcal{R}(p) \mathbin{\Vert} \texttt{"/Maps/"} \mathbin{\Vert} m \mathbin{\Vert} \texttt{"/"} \mathbin{\Vert} \mathrm{scope}(c_{\text{act}}) \mathbin{\Vert} \texttt{"/"} \mathbin{\Vert} id \mathbin{\Vert} \texttt{".json"}$$
     其中 $c_{\text{act}} = \mathrm{CampusServices.Active}$ 为当前唯一挂载的活跃校区。
2. **切图前写缓冲清空不变量（Pending Buffer Flush-or-Clear Barrier）**：
   注意 `LocalRecords.pending` 以完整解析后的绝对路径 `FileFor(key)` 为字典键（而非延迟求值键），且在 `CampusDoor.Open` / `CampusServices.Arrive` 边界强制确保 `pending.Count == 0`。
3. **跨校只读信物访问器（Read-Only Epistolary Accessor）**：
   双人模式投影算子 $\Pi_A(\boldsymbol{\tau})$ 读取前驱校区 $B$ 的信物时，调用专用的无副作用纯读取函数 `LocalRecords.ReadScopedReadOnly(CampusMode.Duo, targetScope: B.Scope, "Foldbook.Tandem.Walk.1")`：该函数直接按白名单正则校验 `targetScope` 后只读打开目标文件（若不存在立即返回 `null`），**绝不调用 `SetString`、绝不修改 `pending`、绝不触发非活跃校区的 `Locate` 历史迁移写盘**（与 `LocalRecords.cs` 第 158 行 `if (scoped && CampusServices.Scope != former) return file;` 的保护哲学完全一致！）。

##### 定理 4.3（跨校区绝对隔离与信息流无干扰主定理 / Cross-Campus Non-Interference Theorem）
> **定理陈述**：设任意两座不同校区 $A, B \in \mathcal{C}$（$A \neq B$）。记校区 $X \in \mathcal{C}$ 的专属地图状态域为：
> $$\mathcal{D}(X) = \bigcup_{m \in \mathcal{M}} \mathcal{P}\Bigl(\mathcal{R}(p) \mathbin{\Vert} \texttt{"/Maps/"} \mathbin{\Vert} m \mathbin{\Vert} \texttt{"/"} \mathbin{\Vert} \mathrm{scope}(X) \mathbin{\Vert} \texttt{"/"}\Bigr)$$
> 设系统当前活跃校区为 $A$（$\mathrm{CampusServices.Active} = A$）。则在校区 $A$ 会话内执行的**任意有限或无限操作序列** $\pi_A = (o_1, o_2, \dots)$（包括但不限于：探索移动、盖印、一校三笺推进、晚饭盖饭盒、校猫认领与自定义猫本地安家、校史馆浏览、双人卷通关与重玩、周末串门印明信片、拆/寄外校纸鹤短码、以及任意时刻的 I/O 异常或断电恢复）下，令初始磁盘状态为 $\mathcal{F}_0$、结果磁盘状态为 $\mathcal{F}_n$，恒成立：
>
> 1. **物理状态域严格不交性（Spatial Disjointness）**：
>    $$\mathcal{D}(A) \cap \mathcal{D}(B) = \emptyset$$
> 2. **直接写入零污染（Direct Write Non-Interference）**：校区 $A$ 的可达写地址集 $\mathcal{W}(A)$ 与 $\mathcal{D}(B)$ 严格不交，故 $\mathcal{D}(B)$ 内所有文件（及不存在性）保持逐字节恒等：
>    $$\mathcal{W}(A) \cap \mathcal{D}(B) = \emptyset \implies \mathcal{F}_n\big|_{\mathcal{D}(B)} \equiv \mathcal{F}_0\big|_{\mathcal{D}(B)}$$
> 3. **经由 `User/` 域的间接语义零污染（Indirect Semantic Non-Interference）**：即便校区 $A$ 向共享读者域 $\mathcal{D}_{\text{User}} = \mathcal{P}(\mathcal{R}(p)\texttt{/User/})$ 追加了车票、纸鹤信、串门明信片或自定义可扮演猫配方（哪怕拆开的纸鹤信 `senderScope` 指向尚未安装的校区 $B$），当玩家随后进入校区 $B$ 时，校区 $B$ 的地图存档加载器 $L_B$、几何重定位器 $\mathcal{K}_B$、20 枚纸印收集器、一校三笺自动机 $\mathcal{A}_{\text{slips}}^{(B)}$、驻校猫作息表及校史馆足迹均与该些 `User/` 写入满足**信息流无干扰（Information-Flow Non-Interference）**：校区 $B$ 的地图内部状态演化完全不受影响！

**证明**：
1. **证明 $\mathcal{D}(A) \cap \mathcal{D}(B) = \emptyset$**：
   假设存在路径 $p^* \in \mathcal{D}(A) \cap \mathcal{D}(B)$。按规范化绝对路径前缀分解，$p^*$ 必须同时具有前缀 $\mathcal{R}(p)\texttt{/Maps/}m_1\texttt{/}\mathrm{scope}(A)\texttt{/}$ 与 $\mathcal{R}(p)\texttt{/Maps/}m_2\texttt{/}\mathrm{scope}(B)\texttt{/}$。由于 $m_1, m_2 \in \{\texttt{Explore}, \texttt{Duo}, \texttt{Story}\}$ 均不含 `'/'`，且 $\mathrm{schoolId}$ 与 $\mathrm{id}$ 均属于正则集 $\mathtt{[a\text{-}z0\text{-}9\text{-}]\{1,24\}}$（不含 `'/'`、`'..'`，且操作系统上校区目录非符号链接），逐段对齐必得 $m_1 = m_2$ 且 $\mathrm{scope}(A) = \mathrm{scope}(B)$。由**公理 0.1（作用域单射性）**，这蕴含 $A = B$，与前提 $A \neq B$ 矛盾！故 $\mathcal{D}(A) \cap \mathcal{D}(B) = \emptyset$。

2. **证明 $\mathcal{W}(A) \cap \mathcal{D}(B) = \emptyset$（直接写入零污染）**：
   枚举活跃校区为 $A$ 时系统中全部具有写盘能力的通道：
   - **通道 (i) `LocalRecords.SetString / Save`**：所有键 $k$ 经 `FileFor(k)` 校验，剥离 `Prefix` 后所得文件名 $id$ 严禁包含 `'/'`、`'\'`，故无法向上逃逸目录（Path Traversal Impossible：$id\texttt{.json}$ 必为当前目录直接子叶节点）。当 $\mathrm{ModeFor}(id) = \bot$ 时目标落入 $\mathcal{P}(\texttt{Settings/})$；当 $\mathrm{ModeFor}(id) = m \in \mathcal{M}$ 时目标落入 $\mathcal{P}(\texttt{Maps/}m\texttt{/}\mathrm{scope}(A)\texttt{/}) \subseteq \mathcal{D}(A)$。
   - **通道 (ii) `LocalRecords.Locate` 惰性历史迁移**：源码第 158 行显式守护 `if (scoped && CampusServices.Scope != former) return file;`。当 $A$ 活跃时，$\mathrm{CampusServices.Scope} = \mathrm{scope}(A)$，若 $B \neq A$，即便 $B$ 是初代三校区之一，也有 $\mathrm{scope}(A) \neq \mathrm{scope}(B)$，故 `Locate` 绝不在 $A$ 活跃期间向 $\mathcal{D}(B)$ 或 `Imported/<scope(B)>/` 触发任何写操作！
   - **通道 (iii) `User/` 域序列化器（`PlayerProfile`、车票、纸鹤收件箱、明信片簿、可扮演猫谱）**：固定写入静态子路径 $\mathcal{P}(\mathcal{R}(p)\texttt{/User/}) = \mathcal{D}_{\text{User}}$。
   - **通道 (iv) 临时文件与替换原语 `LocalRecords.Write(dst, raw)`**：临时文件 $p_{\text{tmp}} = \mathit{dst} + \texttt{".<guid>.tmp"}$ 与目标文件 $\mathit{dst}$ 严格同目录（$\mathrm{DirName}(p_{\text{tmp}}) = \mathrm{DirName}(\mathit{dst})$）。
   综上，校区 $A$ 会话的全域可达写集满足：
   $$\mathcal{W}(A) \subseteq \mathcal{D}(A) \;\cup\; \mathcal{D}_{\text{User}} \;\cup\; \mathcal{P}(\texttt{Settings/}) \;\cup\; \mathcal{P}\bigl(\texttt{Imported/}\mathrm{scope}(A)\texttt{/}\bigr) \;\cup\; \mathcal{P}(\texttt{Imported/common/})$$
   右侧五项与 $\mathcal{D}(B)$ 逐一求交均为空集 $\emptyset$，故 $\mathcal{W}(A) \cap \mathcal{D}(B) = \emptyset$。对操作序列长度 $n$ 施数学归纳，每步单操作 $o_t$ 均满足 $\mathcal{F}_t|_{\mathcal{D}(B)} = \mathcal{F}_{t-1}|_{\mathcal{D}(B)}$，故 $\mathcal{F}_n|_{\mathcal{D}(B)} \equiv \mathcal{F}_0|_{\mathcal{D}(B)}$。

3. **证明经由 $\mathcal{D}_{\text{User}}$ 的间接语义零污染**：
   考察校区 $B$ 启动与运行时的输入依赖签名：
   $$\mathsf{Run}_B : \mathcal{D}(B) \times \mathsf{ReadOnlyPack}(B) \times \mathsf{AvatarLook}(\mathcal{D}_{\text{User}}) \times \Pi_B(\boldsymbol{\tau}) \to \mathcal{D}(B) \times \mathcal{V}_B$$
   - $\mathcal{D}_{\text{User}}$ 中的 `crane_inbox.json`、`tickets.json`、`visit_postcards.json`、`keepsakes.json` 仅被借阅证 UI 面板作为展示列表读取，不在 $\mathsf{Run}_B$ 的状态迁移定义域中；特别地，在校区 $A$ 拆开一封 `senderScope == scope(B)` 的纸鹤短码信时，解码器仅将枚举元组追加至 `User/crane_inbox.json`，对 $\mathcal{D}(B)$ 为零触碰（若 $B$ 尚未游玩，$\mathcal{D}(B)$ 依然不存在，首次进入 $B$ 时仍从 `sheet.Start` 全新开始，不会因收过 $B$ 的纸鹤信而错误触发 `Recovered` 或坐标偏移）；
   - 本地安家的自定义驻校猫（含 `haunts` 校区地点绑定）严格存储在 $\mathcal{D}(A)$ 内的 `Foldbook.Mascots.<SceneA>.1.json` 中，校区 $B$ 绝不读取它；跨入 $\mathcal{D}_{\text{User}}$（`cat_roster.json` 与 `player.json`）的仅有剥离了切地图坐标的纯外观值 $\mathsf{AvatarLook}$（枚举位组 `Figure / Gear / CatPaperRecipe`），而正如 `PlayerProfile.cs` 第 33 行契约所锁定——*“Only the visible costume crosses the connection. It is never serialized into a map”*，$\mathsf{AvatarLook}$ 不进入 $\mathcal{D}(B)$ 的序列化像集；
   - 双人模式下的 $\Pi_B(\boldsymbol{\tau})$ 仅影响瞬态表现层 $\mathcal{V}_B$（开篇两句寒暄与桌面摆件显示），不进入 $\mathcal{D}(B)$ 的持久化写像集。

   因此，**在数学与工程实现的双重意义上，任何校区 $A$ 的任何操作均不可能读写污染或间接破坏任何其他校区 $B$ 的地图状态域 $\mathcal{D}(B)$**。 $\blacksquare$

---

## 五、工程落地核查清单（Implementation Verification Checklist）

当上述形式化模型收敛进入工作区 `docs/spec/<slug>.md` 实施切片时，可通过以下 6 条自动化断言（接入 `CommunityAudit.cs` / `CampusAudit.cs`）完成 100% 机器可判定验收：

1. **半格交换与重玩回归断言**：在 `-foldprofile OCCheckSemilattice` 下，分别按 $(c_1 \to c_2 \to c_3 \to c_4)$ 与 $(c_3 \to c_1 \to c_4 \to c_2)$ 写入通关记录，断言四校 $\Pi_c(\boldsymbol{\tau})$ 输出逐字段相等；随后在 $c_1$ 重置 `supper` 从 `1` 改为 `2`（`sealEpoch` $1 \to 2$），断言 $c_2, c_3, c_4$ 的 `chapter/complete/supper` 不变且 $\Pi_{c_2}$ 即时切换为双车票卤水摆件。
2. **缺包退化零 I/O 断言**：删除 `Services/Campuses/` 下 $c_1$ 的场景包或移除 $c_1$ 的 Duo 存档，加载 $c_2$ 时断言 $\rho(c_1, \bot) == \mathsf{Default}$，零异常且无任何 `AssetBundle` 加载请求。
3. **一校三笺幂等首弹断言**：以 $3! = 6$ 种排列顺序置位 `(morningState=2, duskState=2, supperMeal=0)`，断言 `popupUnfolded` 均跃迁为 `true` 且首弹脉冲仅触发 $1$ 次；此后改写 `supperMeal = 1`，断言 `popupUnfolded` 保持 `true` 且脉冲为 $0$。
4. **车票有向首达断言**：模拟 `Arrive(Xiasha) -> Arrive(XisuChangan) -> Arrive(XisuChangan) -> Arrive(Xiasha)`，断言 `User/tickets.json` 精确生成 `(zjs/xiasha -> xisu/xisu-changan)` 与 `(xisu/xisu-changan -> zjs/xiasha)` 两条有向边，且 `slideOut` 仅在两次首达时为真。
5. **白卡 × 米笺编译期门禁断言**：在 `CampusAudit` 中注入一条缺 `sourceUrl` 却标为 `Verified` 的白卡测试样例，断言审计器精准抛出 `InvalidDataException`；注入 `Verified -> Placeholder` 升级迁移测试，断言 `Foldbook.Archival.<Scene>.1.json` 中既有 `exhibitId` 零丢失。
6. **跨校区零污染快照哈希断言**：对校区 $B$ 的整个 `Maps/*/<schoolB>/<campusB>/` 目录计算递归 SHA-256 目录树哈希 $H_0$；切入校区 $A$ 执行全套读写、自定义校猫安家、拆来自 $B$ 的纸鹤短码、模拟崩溃恢复及卸载重装 $B$ 包后再算哈希 $H_1$，断言 $H_1 \equiv H_0$。
