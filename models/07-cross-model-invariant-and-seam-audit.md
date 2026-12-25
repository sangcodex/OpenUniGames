# 跨模型接口统一契约与全局不变量交叉审计（`OC-MODEL-07`）

> **审计范围**：交叉核对 `brainstorm` 纯文档分支全部 **11 份深度形式化建模规格书**（[`01`](01-cat-parametric-and-cv-model.md) ~ [`06`](06-campus-ecosystem-schema-and-audit-model.md)、[`08`](08-paper-ui-ux-and-atelier-flow-model.md) ~ [`11`](11-vertical-slices-engineering-blueprint.md)）与 12 校区全景叙事（[`twelve-campus-lore-and-fifth-volume.md`](../story/twelve-campus-lore-and-fifth-volume.md)），同步锚定 `open-university-game` 最新 `dev` 基线 `84cb0d01`（`ServiceCatalogZh.json` `schema: 3, revision: 10`，**5 所高校 · 12 座实景校区**），消除跨模块局部参数分歧，确立全系统唯一权威契约。

---

## 一、全系统模块耦合总拓扑

```mermaid
flowchart TB
    subgraph 数据声明与社区治理层
        PLAN["12 校区 Plan.json / SupperZh.json\n(dev 84cb0d01 · revision 10 基线)"]
        LIFE["&lt;Scene&gt;Life.json (MODEL-06)\n零代码八大微生态插槽"]
        DIST["Ed25519 分包 CDN · WebGL 瘦身 · PR 门禁 (MODEL-10)\n官网 /cat-studio.html 与 /postcard.html#"]
    end

    subgraph 几何物理与声学渲染层
        CATGEO["折纸校猫骨架与离线 CV (MODEL-01)\nCatPaperRecipe · TNR剪耳 · 麒麟尾"]
        POPUP["立体书连杆与纸艺 Shader (MODEL-02)\nPull-Tab · 节气转盘SDF · 背光 · 微潮ODE"]
        AUDIO["30 音打孔八音盒与纸艺 Foley DSP (MODEL-09)\n22.05kHz · -18 LUFS · 4.23MB LRU"]
    end

    subgraph 玩法状态、双人同步与文具界面层
        NARR["跨校书信半格与一校三笺自动机 (MODEL-03)\n五城回响 · 老新双页联动 · 白卡/米笺"]
        COOP["双人非对称同步与合屏相机 (MODEL-04)\n周末串门 · 双桨共振 · C1零跳变合屏"]
        UIUX["纸艺 UI/UX 与百校书签书架 (MODEL-08)\n剪纸台线框 · 触屏紧凑档 · WCAG/无障碍"]
    end

    subgraph 零后端协议、正交存档与工程切片层
        CODEC["零后端邮戳码与打孔点阵 (MODEL-05)\nOC-POST (120b) · OC-CAT (160b+RS)"]
        SAVE["LocalRecords 五域正交存档树 (MODEL-03)\n跨校区绝对隔离主定理"]
        SLICE["五步垂直可玩切片 VS-01~VS-05 (MODEL-11)\nC# partial 挂载点 · 无头验收闭环"]
    end

    PLAN --> LIFE
    DIST --> PLAN
    LIFE --> CATGEO
    LIFE --> POPUP
    LIFE --> AUDIO
    LIFE --> NARR
    PLAN --> COOP
    CATGEO <--> CODEC
    POPUP <--> COOP
    POPUP --> AUDIO
    COOP --> CODEC
    CATGEO --> UIUX
    AUDIO --> UIUX
    NARR --> UIUX
    CODEC <--> DIST
    NARR <--> SAVE
    CODEC <--> SAVE
    UIUX --> SLICE
    SAVE --> SLICE
```

---

## 二、八大跨模型接缝（Cross-Model Seams）统一裁决契约

后续任何切片转入工作区 `docs/spec/<slug>.md` 立项时，一律以本节裁决的唯一权威口径为准：

### 接缝 1：`CatPaperRecipe` 视觉核、`OC-CAT-v1` 电文帧与静态配置的同构双射
- **核心视觉核 `CatVisualCore`（精确 `38 bits`）**：唯一锁定为 `baseStock (4b)` + `coatPattern (4b) + secondaryStock (3b)` + `pawMask (4b) + bibStyle (2b) + pawPadInk (1b)` + `eyeLeft (2b) + eyeRight (2b) + eyeShape (2b) + noseInk (1b) + beautyMark (2b)` + `earSwitch (3b)` + `tailStyle (3b)` + `keepsake (5b)` = **`38 bits`**。离线照片 $\Delta E_{00}$ 提取器（`MODEL-01` / `MODEL-10` 官网 Canvas 版）严格在其余 15 种自然纸色上投影（自动屏蔽 `TealMoss` 防草坪串色），原图提取后立即清零内存（`pixels.fill(0)` / 销毁 `Texture2D`）。
- **外部跨端分享唯一标准电文 `OC-CAT-v1`（精确 `160 bits = 20 Bytes = 32 Crockford Base32 字符`，采用 `MODEL-05`）**：`24b` 同构帧头 + `38b` `CatVisualCore` + `4b` 性格与三态学籍 + `32b` 四时辰公开 `siteId` + `14b` 双词根安全昵称 + `16b` `CRC-16-CCITT` + `32b` $\text{RS}(20,16)$ 纠错码（零尾填充，静默纠回最多 2 损坏字节）。废弃任何 `64-bit` 过渡短码，确保 Unity 客户端与官网 `/cat-studio.html` 共享同一套 64 组黄金测试向量 `codec-vectors-v1.json`。
- **静态配置与本地档案**：`<Scene>Life.json`（`MODEL-06`）采用可读英文枚举名；`User/cat_roster.json`（`MODEL-03`）持久化规范化 `160-bit` 原始帧及仅限本机展示的 `localRemark`；`PlayerProfile.cs`（`MODEL-11`）保持 `version = 1` 与原 `Figure (0..4)` 不变，仅追加可选 `customCatFrame` 字段实现零破坏扩展。

### 接缝 2：同屏驻校猫配额、施密特 LOD 迟滞带与顶点预算守恒
- **同屏非玩家纸猫硬上限 $N_{\text{npc\_cats}} \le 9$**：其中 `<Scene>Life.json` 官方驻校猫 $N_{\text{official}} \in [0, 7]$，玩家本地自定义猫同时实体化巡游槽位 $N_{\text{custom\_active}} \in [0, 2]$（本地总收藏上限 64 只，超出同屏槽位按时辰轮换）。
- **施密特触发迟滞带（防边界抖动）**：统一锁定降级阈值 $d_{0\to 1} = 17.5\,\text{m}$、升格阈值 $d_{1\to 0} = 15.5\,\text{m}$（中值 $16.5\,\text{m}$）。
- **三级几何精度阶梯**：玩家操控主角猫保持可卷曲 `25,860 ~ 27,222` 顶点（至多 2 只）；近景 NPC 驻校猫 `LOD0` 为 6 铰链非卷轴刚体（`3,240 ~ 8,800` 顶点）；中远景 `LOD1` 剔除微贴片与内嵌底面（`1,600 ~ 3,240` 顶点）。双屏满载总猫体顶点数恒 $< 1.25 \times 10^5$、稳态 `0 B` GC。

### 接缝 3：人猫异构碰撞孔径与 `Footprints.cs` 原生零硬编码闭合
`MODEL-01` 的人体/猫体尺寸推导与 `MODEL-06` 对 `Footprints.cs` `slim: true` 探针的源码核验严格闭合为单一不等式链：
$$2 r_{\text{cat,slim}}\;(0.126\,\text{m}) \;<\; W_{\text{slit}} \in [0.156,\; 0.280]\,\text{m} \;<\; 2 R_{\text{foot}}\;(0.422\,\text{m}) \;<\; 2 R_{\text{route}}\;(0.620\,\text{m})$$
$$\Delta y_{\text{jump}, H} = \frac{4.15^2}{2 \times 15.9} = 0.5416\,\text{m} \;<\; H_{\text{eave\_step1}} \in [1.05,\; 1.48]\,\text{m}$$
建模师将竖直折缝宽度设于 $[0.16, 0.28]\,\text{m}$ 并标记 `PaperVolume.Use.Crease`，即可零角色 ID 特判实现“阻人放猫”；低檐跃迁首阶高度锁于 $[1.05, 1.48]\,\text{m}$，由 `CampusLifeAudit`（`INV-L06/L07`）静态验算 16 段抛物线无穿墙与双图强连通。

### 接缝 4：复合避雨场、立体书机关同步与预烘雨声交叉淡化的三向耦合
- **统一复合庇护指示函数**（耦合 `MODEL-02` 静态连廊/动态纸拉条遮阳棚与 `MODEL-04` 西外双人油纸伞斜圆柱遮蔽锥）：
  $$\mathbb{I}_{\text{dry}}(\mathbf{x}, t) = \max\Bigl(\mathbb{I}_{\text{shelter}}\bigl(\mathbf{x}, \mathbf{s}_{\text{tab}}(t)\bigr),\; \mathbb{I}_{\text{umbrella}}\bigl(\mathbf{x}, t\bigr)\Bigr) \in \{0, 1\}$$
  同时驱动三处运行系统：① 纸翼与信纸含水度一阶 ODE（`MODEL-02`）；② 驻校猫雨天躲廊状态机（`MODEL-01` / `INV-L05`）；③ `MODEL-09` 预烘双轨雨声 `Rain_Open` $\leftrightarrow$ `Rain_Shelter` 的等功率 $\cos/\sin$ 交叉淡化（零 `AudioMixer` 卷积混响，WebGL 100% 安全）。
- **机关 30Hz 同步量化**：`MODEL-06` `popups[k]` 的连续参数 $s_k \in [0, 1]$ 与转角 $\psi_k \in [0, 2\pi)$ 在 `MODEL-04` `Folio/4` 房主权威帧中量化为 `uint16` 定点数并服从 `SafetyPin < MechanismFold < EpochBarrier` 联合锁全序，单帧增量 $< 12\text{ Bytes}$。

### 接缝 5：12 校区官方注册表冻结、`32 -> 1023` 扩容与工程回归防线（对齐 `dev` `84cb0d01`）
- **官方 `14-bit` `campus_id` 冻结号段（`1..1023`）**：将最新 `ServiceCatalogZh.json`（`revision: 10`）中的全部 12 座实景校区永久冻结为 `1..12`：`1=xiasha`, `2=grove`, `3=valley`, `4=gdut-dxc`, `5=ynu-chenggong`, `6=scut-gzic`, `7=gdut-longdong`, `8=gdut-jieyang`, `9=gdut-dongfeng`, `10=ynu-donglu`, `11=xisu-changan`, `12=xisu-yanta`；`1024..16383` 留作社区未合入分支确定性哈希段。
- **突破 `32` 校区上限与百校选校升级**：将 `CampusServices.cs:125` 的 32 校区硬上限升级至 `1023`（`MODEL-10`），配套 `MODEL-08` `schema: 4` 的地区纸签 + 侧边字母索引耳 + $O(1)$ 虚拟化书架（向后兼容旧版 `schema: 3` 目录）。
- **既有源码五大工程安全防线（来自 `MODEL-11` 实机勘察）**：
  1. `CampusLifeAudit.cs` 置于 `unity/Assets/Campuses/`（`#if UNITY_EDITOR`），避免置于 `Assets/Editor/` 导致无法访问 `internal` 类型；
  2. 全 12 校《周末串门》采用派生模式 `CampusMode.DuoVisit`，零修改 `CampusServices.Parse` 对既有 `Service.Allows(CampusMode.Duo)` 的回归门禁；
  3. `FrontCover.cs` `CoverPage.Duo` 槽位 `0/1/2` 顺序冻结不动，于槽位 `3` 追加《周末串门》，保护既有 `EveningProof` 自动化脚本零回归。

### 接缝 6：WebGL 单峰内存护栏、八音盒 LRU 音频池与无障碍渲染预算对齐
- **WebGL 首屏瘦身与内存天花板（`MODEL-10` × `MODEL-09` × `MODEL-06`）**：
  - 剔除旧版 Base64 `.js` 包装税并剥离 `Jiaogong`/`Tonglu` 为按需包后，Stage A 封面（`15.36 MiB`）+ Stage B 下沙核心（`16.50 MiB`）= **`31.86 MiB <= 35 MiB`**；
  - 切校强制经 `< 16 KB` `Transit` 空场景先 `Unload(true)` 再挂新包，锁定 Wasm 堆稳态 $\le 238\text{ MB}$（远低于 Safari OOM 硬上限 `384 MB`）；
  - 30 音打孔八音盒采用离线预烘 + 3 槽位严格 LRU 池（1 旋律 + 2 环境，各 $\le 16\text{ s}$、`22,050 Hz` 单声道），稳态 PCM 恒 $\le 4.23\text{ MB}$、单帧主线程开销 $0.173\text{ ms} < 0.22\text{ ms}$，彻底规避 WebGL `OnAudioFilterRead` 与 `AudioMixer` 风险。
- **视觉无障碍红线（`MODEL-08`）**：`BrassInk (#BC8936)` 在 `Cream (#FFFBED)` 上对比度为 `2.99:1`，全站严格限定仅用于非文本边框/折痕装饰，禁止承载任何正文与操作标签；正文色全部达到 WCAG AA~AAA（`6.10:1 ~ 13.59:1`）；手机端自动切入 `CompactTouch` 热区膨胀（满足 $\ge 44\text{ pt}$）。

### 接缝 7：五域正交存档树、原始比特帧持久化与 24h 权利人下架兼容性
- 跨校书信软继承信物 $\tau_c$（`Maps/Duo/<scope>/Foldbook.Tandem.Walk.1.json`）、单人《一校三笺》（`Maps/Explore/<scope>/Foldbook.Slips.<Scene>.1.json`）、校区驻校猫守护副卡（`Maps/Explore/<scope>/Foldbook.Mascots.<Scene>.1.json`）彼此严格隔离，**绝不跨校写穿透**；
- `User/cat_roster.json` 与 `User/crane_inbox.json` 永远**仅落盘规范化原始比特帧**，从不持久化降级占位文案：当收到未装包或已因权利人反馈下架（`MODEL-10` L4 24h 撤包协议）校区的历史帧时，自动优雅呈现为 `L1/L2` 通用纪念邮票且零崩溃、零丢档；
- 官网 `/postcard.html#OC-POST-...` 短码仅放 URL Fragment `#` 之后（连 HTTP Access Log 都零留痕），经 `postMessage` 递交 WebGL 后强制弹出人工预览确认卡，严禁静默写盘。

### 接缝 8：垂直切片执行序与 12 校区首批内容投放对齐
- 推荐以 **`VS-01`（校猫剪纸台 + 离线 CV + `OC-CAT-v1` + 12 校区首批驻校猫守护副卡）** 作为首个落地切片进入工作区 `docs/spec/campus-cats.md`；
- 紧接着并行推进 **`VS-02`（12 校零代码双人《周末串门》+ $C^1$ 合屏自拍）** 与 **`VS-03`（12 校《一校三笺》+ 立体书签 + 列车票根）**，数据内容直接取用 [`twelve-campus-lore-and-fifth-volume.md`](../story/twelve-campus-lore-and-fifth-volume.md) 已完成真实 `Plan.json` 校验的 12 校地标与 18 只示范校猫档案；
- 随后交付 **`VS-04`（`OC-POST-v1` + 30 音打孔八音盒 + 硫酸纸取景框）** 与 **`VS-05`（立体书物理着色器动词 + 云大呈贡第二卷双人主线）**。

---

## 三、全系统十六大核心形式化定理速查表（`THM-01 ~ THM-16`）

| 编号 | 定理 / 严格保证名称 | 核心数学与工程结论 | 所在规格书 |
| --- | --- | --- | --- |
| **THM-01** | **TNR 剪耳 2-流形水密闭合定理** | 左耳水平裁剪与右耳 V 口射线截交经 `Part.cut()` 与 `score()` 切分后满足 $V-E+F=2$，暖纸芯封边零破面 | [`01` §2.3](01-cat-parametric-and-cv-model.md) |
| **THM-02** | **深度缓冲零闪烁步进下界不等式** | 外凸步进 $\delta_k \ge 1.80\text{ mm}$ + 内嵌锚定 $1.20\text{ mm}$ + `17.5 m` LOD1 微层剔除根除 `Cull Off` 叠层闪烁 | [`01` §2.1](01-cat-parametric-and-cv-model.md) |
| **THM-03** | **页角折坡临界仰角定理** | 垂直纸墙沿仰角 $\beta$ 折痕倒伏成着地三角斜坡当且仅当 $\cos\phi^* = -\tan^2\beta \iff 0 < \beta < 45^\circ$（$\beta=30^\circ$ 最优） | [`02` §3.1](02-popup-kinematics-and-shader-model.md) |
| **THM-04** | **雨天纸翼微潮零坠毁死锁定理** | 耦合 `PassageTuning.json` 参数，全含水度净主动爬升率恒 $\ge 7.55\text{ m/s} > 0$，松手微沉钳制于 $h_{\text{top}}+1.42\text{ m}$ 上方 | [`02` §5.3](02-popup-kinematics-and-shader-model.md) |
| **THM-05** | **跨校书信软继承 Church-Rosser 汇合定理** | 准入图 $E_{\text{gate}}=\emptyset$ 与回响图正交解耦，不同校区通关算子可交换，任意游玩排列零死锁且终态唯一汇合 | [`03` §1.3](03-narrative-dag-and-save-model.md) |
| **THM-06** | **跨校区存档绝对隔离主定理** | 任意校区 $A \neq B$ 直接写集 $\mathcal{W}(A) \cap \mathcal{D}(B) = \emptyset$，且经 `User/` 全局域满足非干扰性 | [`03` §4.4](03-narrative-dag-and-save-model.md) |
| **THM-07** | **双人双桨高斯共振防晕船稳定定理** | 相位共振核（$\sigma=0.22\text{ s}$）滤除 $72\%$ 抖动偏航，李雅普诺夫能量证明偏航峰值 $\le 34.4^\circ/\text{s}$、半衰期 $0.51\text{ s}$ 零超调 | [`04` §2.2](04-coop-sync-and-camera-model.md) |
| **THM-08** | **10 秒自拍合屏像素级 $C^1$ 零跳变定理** | 对称滑动视口 $R_{L,R}(\alpha)$ + 球臂 `Slerp` + 余切焦距插值保证 $\alpha \to 1^-$ 切单相机瞬间零像素跳变与零畸变 | [`04` §3.2](04-coop-sync-and-camera-model.md) |
| **THM-09** | **零自由文本隐蔽信道与猫窝空间隐私定理** | 零尾填充规范化帧使 $C_{\text{free-text}} = 0\text{ bits}$；非公开猫窝互信息 $I(\mathbf{x}_{\text{nest}}; B) = 0$，公开地标微位置熵 $\ge 13.29\text{ bits}$ | [`05` §4.2-4.3](05-zero-backend-codec-and-safety-model.md) |
| **THM-10** | **既有校区零字节修改向后兼容幺元律** | `<Scene>Life.json` 缺省时退化为空数组幺元 $\mathcal{L}_{\varnothing}$，全部既有 12 校区零改动 100% 通过审计与净室构建 | [`06` §1.1](06-campus-ecosystem-schema-and-audit-model.md) |
| **THM-11** | **百校虚拟化书架 $O(1)$ 零分配绘制定理** | 无论校区扩充至 12 所还是 1,023 所，单帧 IMGUI 可见行恒 $\le 8$ 行、筛选走构建期 `searchKey` 零运行时分词与零 GC | [`08` §3.3](08-paper-ui-ux-and-atelier-flow-model.md) |
| **THM-12** | **打孔纸带无缝循环与 `-18 LUFS` 防削波定理** | 环形模 $N$ 累加 + 2205 样本预热满足 `INV-L15` 零爆音；`22.05 kHz` 双线性 K 计权三轨混音精确收敛 $-17.96\text{ LUFS}$、峰值 $\le 0.96$ | [`09` §1.5 & §2.3](09-paper-audio-and-musicbox-model.md) |
| **THM-13** | **3 槽位严格 LRU 音频池零泄漏定理** | 先驱逐后分配（EBA）+ $16\text{ KB}$ 分块上传锁定稳态 PCM $\le 4.2336\text{ MB}$、切带无 LOH 碎片、`Dispose()` 零句柄泄漏 | [`09` §4.2](09-paper-audio-and-musicbox-model.md) |
| **THM-14** | **Ed25519 离线信任根与防回滚安全定理** | 内嵌双公钥离线验签 `manifest-v4` + 本地单调高水位 $S_{\text{high}}$ 杜绝 CDN 劫持与历史降级重放，无需重装即可安全热增高校 | [`10` §1.3](10-pipeline-distribution-and-community-governance.md) |
| **THM-15** | **WebGL 单峰切校 Safari 防 OOM 定理** | `Stage A+B = 31.86 MiB` 首屏 + `Transit` 空场景先 `Unload(true)` 再挂新包将 Wasm 线性堆稳守 $\le 238\text{ MB} \ll 384\text{ MB}$ | [`10` §2.4](10-pipeline-distribution-and-community-governance.md) |
| **THM-16** | **官网 Fragment 零日志与 24h 无损撤包定理** | `/postcard.html#` 零后端零 HTTP 访问日志留痕；L4 撤包/替换仅操作分包缓存与稳定 `exhibitId`，零损坏玩家跨校既有存档 | [`10` §3.2 & §4.4](10-pipeline-distribution-and-community-governance.md) |
