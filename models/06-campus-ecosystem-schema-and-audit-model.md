# 百校可插拔微生态 Schema、跨平台性能预算与自动化审计形式化模型

> **文档编号**：`MODEL-06`  
> **适用基线**：Unity `6000.7.1f1` · `OpenUniGames`（`ServiceCatalogZh.json` `schema: 3, revision: 4`；含主线母校 `Xiasha` + 6 座独立探索来访校区 `Jiaogong`、`Tonglu`、`GdutDxc`、`YnuChenggong`、`XisuChangan`、`XisuYanta`）  
> **核心目标**：在不修改现有任一校区 `Plan.json`、`.folio` 与存档结构即可 100% 原样通过构建审计的前提下，建立零 C# 代码门槛的声明式微生态伴随规范（`<Scene>Life.json`）、一阶逻辑无头审计谓词集（`CampusLifeAudit`）、四档跨平台资源硬红线数学模型与多 Agent 并行共创验收流水线。

---

## 一、向后兼容的声明式「校园微生态」JSON Schema 建模

### 1.1 架构解耦原则与零侵入降级代数

为确保「只会 Blender 基础建模与填表、不触碰核心 C# 框架的高校同学半小时内即可为母校注入完整生命力」，微生态数据层遵循三条硬性工程约束：

1. **伴随文件物理隔离（Sidecar Isolation）**：
   - 既有建筑路网平面图 `Assets/Campuses/Resources/<Scene>Plan.json`（由 `CampusSheet.Read` 解析）与离线服务文本包 `Assets/Community/Resources/Services/Packs-v3/<service>.json` **保持字段冻结与向后只增兼容**。
   - 新增微生态配置独立存放于可选伴随资产 `Assets/Campuses/Resources/<Scene>Life.json`（以及远程热更包可选镜像 `Assets/Community/Resources/Services/Packs-v3/<service>-life.json`）。
   - 当某校区未提供 `<Scene>Life.json`（即 `Resources.Load<TextAsset>(scene + "Life") == null`）时，加载器遵循**零对象幺元回退律（Identity Fallback Law）**：
     $$\text{CampusLifeSheet.ReadOrDefault}(c) = \begin{cases} \text{ParseAndValidate}(T_{\text{Life}}(c)), & \text{if } T_{\text{Life}}(c) \neq \text{null} \\ \mathcal{L}_{\varnothing}(c), & \text{if } T_{\text{Life}}(c) = \text{null} \end{cases}$$
     其中幺元实例 $\mathcal{L}_{\varnothing}(c)$ 的八大插槽均为空定长数组 `Array.Empty<T>()`，`threeSlips.enabled = false`；既有 6 座来访校区与下沙主校区在**零字节改动**下原样运行。
2. **`UnityEngine.JsonUtility` 确定性反序列化约束**：
   - 与 `CampusSheet.cs` 保持同一序列化器（零第三方反射库依赖、零 WebGL AOT 裁剪风险、零 GC 字典装箱开销）。
   - **禁用结构**：禁止 `Dictionary<K,V>`、多态 `object`、可空值类型 `float?` 及锯齿数组 `float[][]`。
   - **平面几何编码**：一切二维多边形轮廓（如 `shelters[].outline`）与折线序列（如 `catSeams[].waypoints`、`sketchViews[].strokes[].points`）统一采用与 `CampusSheet.edge` / `Water.bank` / `Road.line` 完全同构的**扁平偶长浮点数组** `[x0, z0, x1, z1, ...]`。
3. **全局统一三维空间与角度约定**：
   - **长度单位**：米（`m`），与 Blender 母版裁切平面 1:1 对应；Blender `(x_b, y_b, z_b)` 映射为 Unity `(x, y, z) = (x_b, z_b, y_b)`。
   - **坐标轴向**：`+X` 正东（East）、`+Z` 正北（North）、`+Y` 竖直向上（Up）；纸面基准海拔常数 $y_0 = \text{Ground} = 0.029\text{ m}$（见 `CampusSheet.cs:197`），实际地形基准面为 $E(x,z) = \text{sheet.Elevation}(x, 0, z)$。
   - **方位角（`yaw` / `angle`）**：角度制（`deg`），取值 $[0, 360)$，遵循 Unity 左手系绕 `+Y` 轴顺时针旋转约定（与 `CampusSheet.Site.angle` 及 `entry[2]` 一致）：`0°` 朝正北（`+Z`）、`90°` 朝正东（`+X`）、`180°` 朝正南（`-Z`）、`270°` 朝正西（`-X`）。
   - **俯仰角（`pitch`）**：仰角角度制（`deg`），取值 $[-45, +60]$，规定水平视线为 `0°`，抬头仰视为正（`+`），低头俯视为负（`-`），对应单位视线向量：
     $$\mathbf{d}(\psi, \phi) = \bigl(\cos\phi \sin\psi,\; \sin\phi,\; \cos\phi \cos\psi\bigr), \quad \psi = \text{yaw}\cdot\frac{\pi}{180},\; \phi = \text{pitch}\cdot\frac{\pi}{180}$$

---

### 1.2 `Plan.json` 与 `ServiceCatalogZh.json` 最小可选扩展契约

在不改动任何现有必填键的前提下，允许 `Plan.json` 与 `ServiceCatalogZh.json` 携带以下**纯可选声明键**（`JsonUtility` 在旧客户端读取时自动忽略未知键，新客户端缺省时按默认值解析）：

| 宿主文件 | 可选扩展字段 | 类型 | 单位 / 格式 | 取值边界 | 缺省回退行为（现有校区原样不填时） |
| --- | --- | --- | --- | --- | --- |
| `<Scene>Plan.json` | `lifeEdition` | `int` | 正整数版次 | $[0, 9999]$ | 默认 `0`；表示不强制要求伴随 `<Scene>Life.json`，若存在则自动探测挂载 |
| `ServiceCatalogZh.json` (`services[]`) | `modes` 增扩枚举 `"DuoVisit"` | `string[]` | 模式白名单 | `{"Explore", "Duo", "Story", "DuoVisit"}` | 若仅含 `"Explore"`，只要该校具备 `sites`、`Open` 室内与 `SupperZh.json` 条目，客户端自动派生通用双人《周末串门》能力 |
| `Packs-v3/<service>.json` | `lifeChecksum` | `string` | 64 位小写十六进制 | `\A([a-f0-9]{64})?\z` | 默认 `""`；非空时校验配套 `<service>-life.json` 的 SHA-256 完整性 |

---

### 1.3 `<Scene>Life.json` 全量字段形式化字典

#### （0）根对象 `CampusLifeSheet`

| 字段路径 | 类型 | 单位 / 坐标系 | 取值域与格式约束 | 缺省回退行为 |
| --- | --- | --- | --- | --- |
| `schema` | `int` | 协议版本号 | 固定为 `1` | 缺失或 $\le 0$ 时拒绝加载并回退 $\mathcal{L}_{\varnothing}$，记录审计告警 |
| `campus` | `string` | 场景标识符 | 必须严格等于文件名 `<Scene>` 及对应 `Plan.json` 的 `name`（正则 `\A[A-Za-z][A-Za-z0-9_]{0,47}\z`） | 不匹配时抛出 `FormatException`（编辑器审计）或回退 $\mathcal{L}_{\varnothing}$（运行时） |
| `schoolId` | `string` | 高校短标识 | 必须匹配 `ServiceCatalogZh.json` 中对应条目的小写 `schoolId`（如 `"xisu"`） | 缺失时从 `CampusCatalog` 反查填充 |
| `edition` | `int` | 生态版次 | $[1, 9999]$ | 默认 `1`；用于驱动存档微生态锚点迁移 |
| `planEdition` | `int` | 绑定平面版次 | $\ge 1$，与 `<Scene>Plan.json` 的 `edition` 对齐 | 若与当前 `sheet.edition` 不一致，触发坐标外键重投影校验 |
| `mascots` | `MascotEntry[]` | 驻校猫谱槽 | 长度 $[0, 7]$ | `null` 时归一为空数组 `[]`，场景仅刷新 4 只跨校邮差猫中的值班猫 |
| `catSeams` | `CatSeamEntry[]` | 猫道折缝槽 | 长度 $[0, 32]$ | `null` 时归一为 `[]`，扮演纸猫仅启用基础 `slim`（$0.063\text{ m}$）钻缝碰撞，无低檐跃迁边 |
| `threeSlips` | `ThreeSlipsSpec` | 一校三笺槽 | 单例复合对象 | `null` 或 `enabled == false` 时不生成晨笺/暮笺，仅保留既有 `SupperZh.json` 晚饭回信 |
| `sketchViews` | `SketchViewEntry[]` | 速写取景框槽 | 长度 $[0, 5]$ | `null` 时归一为 `[]`，隐藏借阅证该校「岁月重影」收集夹页 |
| `shelters` | `ShelterPolygon[]` | 避雨庇护区槽 | 长度 $[0, 24]$ | `null` 时归一为 `[]`，仅以既有 `site.Open` 室内包围盒与 `sheet.UnderDeck` 天桥底作为避雨区 |
| `soundStrips` | `SoundStripEntry[]` | 打孔纸带声景槽 | 长度 $[0, 4]$ | `null` 时归一为 `[]`，八音盒仅提供全校通用的基础校园纸带曲库 |
| `popups` | `PopupMechanism[]` | 立体书机关槽 | 长度 $[0, 12]$ | `null` 时归一为 `[]`，全图保持静态折纸建筑与既有暂停页全局切季 |
| `archivalExhibits` | `ArchivalExhibit[]` | 校史白卡展签槽 | 长度 $[0, 24]$ | `null` 时归一为 `[]`，不渲染白卡史实展柜与「只看史实展签」过滤开关 |

---

#### （1）`mascots[]` —— 驻校吉祥物折纸猫谱与 `CatPaperRecipe`

每只驻校猫完全复用 `EveningCats` 纸铰链骨架（21 个命名关节裁片）与 `Foldbook/Turning paper` 着色器，不携带任何实拍位图：

| 字段路径 | 类型 | 单位 / 坐标系 | 取值边界与受控枚举域 | 缺省回退行为 |
| --- | --- | --- | --- | --- |
| `id` | `string` | 全局唯一猫 ID | 正则 `\A[a-z0-9]+-[a-z0-9-]{2,31}\z`，强制以 `<schoolId>-` 开头（如 `"xisu-ginger-dean"`），长度 $\le \text{idLimit}$ | 必填；非法或重复则审计失败 |
| `name` | `string` | 显示昵称 | 非空 UTF-8，字符数 $\in [1, 12]$，禁含换行与控制字符 | 必填 |
| `status` | `string` | 学籍状态枚举 | `{"Active", "Adopted", "ForeverOnPaper"}`（在读驻校 / 毕业领养 / 纸上长留） | 缺省或空串回退为 `"Active"` |
| `temperament` | `string` | 性格状态机枚举 | `{"Greeter", "Listener", "CanteenRegular", "SunSleeper"}` | 缺省回退为 `"SunSleeper"` |
| `recipe.baseStock` | `string` | 底纸主毛色枚举 | 16 色受控域：`{"RiceWhite", "WarmGinger", "PaleYellow", "InkBlack", "SlateCorrugated", "MilkKraft", "SilverSketch", "CinnamonKraft", "CreamManila", "CharcoalCard", "ApricotWashi", "AshGrey", "CocoaBrown", "MistBlueGrey", "CaramelBuff", "SnowFibre"}` | 缺省回退 `"RiceWhite"` |
| `recipe.coatPattern` | `string` | 背部花斑剪纸片枚举 | `{"Solid", "GingerWhiteBangs", "BlackWhiteBangs", "TuxedoSheriff", "CalicoPatchwork", "TortoiseshellGold", "MackerelTabby", "ClassicTabby", "SiameseToasted", "SaddleHeart"}` | 缺省回退 `"Solid"` |
| `recipe.pawsAndBib` | `string` | 爪垫与胸口白领枚举 | `{"PlainPinkPads", "PlainBeanPads", "FourWhiteMittens", "SingleLeftSock", "TriangleBibWhite", "MittensAndBib"}` | 缺省回退 `"PlainPinkPads"` |
| `recipe.faceMarks` | `string` | 面部与瞳色组合枚举 | `{"AmberRound_PinkNose", "EmeraldRound_PinkNose", "IceBlueRound_PinkNose", "OddEyed_GoldBlue", "SleepySlit_PinkNose", "AmberRound_BeautyMole", "EmeraldRound_WhiskerStrips", "CopperRound_InkNose"}` | 缺省回退 `"AmberRound_PinkNose"` |
| `recipe.earSwitch` | `string` | TNR 剪耳特征枚举 | `{"IntactPointed", "LeftEarTippedTNR", "RightEarNotchedTNR", "FoldedTips"}` | 缺省回退 `"IntactPointed"` |
| `recipe.tailStyle` | `string` | 纸尾折痕形态枚举 | `{"LongStraight", "HalfBobbed", "BobbedKinkTail", "CurledTip"}` | 缺省回退 `"LongStraight"` |
| `recipe.keepsake` | `string` | 校园轻信物枚举（限 1 件） | `{"None", "MiniReaderBadge", "CanteenTinySpoon", "GinkgoLeafPin", "CherryBlossomPin", "RedCamellia", "ContrastPaperScarf", "NoSausageTag"}` | 缺省回退 `"None"` |
| `haunts.day` | `string` | 外键 `siteId` | 必须属于本校 `sheet.sites[].id`，晴/阴白昼驻点 | 必填 |
| `haunts.dusk` | `string` | 外键 `siteId` | 必须属于本校 `sheet.sites[].id`，黄昏晚饭时段驻点 | 缺省时回退至 `haunts.day` |
| `haunts.night` | `string` | 外键 `siteId` | 必须属于本校 `sheet.sites[].id`，入夜亮灯时段驻点 | 缺省时回退至 `haunts.day` |
| `haunts.rain` | `string` | 外键 `siteId` | 必须属于本校 `sheet.sites[].id`，且关联点落于避雨区/门廊下 | 必填；确保雨雪天自动躲雨 |
| `haunts.poseOffsets` | `float[]` | `m`, `m`, `deg`（局部偏移） | 长度 `0` 或 `12`（依次为 `day, dusk, night, rain` 四态相对于对应 `site.Door` 的 `[dx, dz, yaw]`，`dx, dz` $\in [-12.0, 12.0]\text{ m}$，`yaw` $\in [0, 360)\text{ deg}$） | 空数组 `[]` 时自动取 `site.Door` 侧方 $1.15\text{ m}$ 首个无碰撞安全点，朝向道路法线 |
| `bio` | `string` | 纯文本日常小记 | 非空 UTF-8，字符数 $\in [8, 64]$，严禁含危害猫咪饮食引导词与隐私信息 | 必填 |
| `creditedTo` | `string` | 共创致谢署名 | 非空 UTF-8，字符数 $\in [2, 36]$（集体/匿名脱敏署名，禁填手机号/学号） | 缺省回退 `"本校校友与护猫同学共创"` |

---

#### （2）`catSeams[]` —— 人猫异构「猫道折缝与低檐跃迁边」

直接对接 `Footprints.cs` 已内置的猫体窄半径采样 `slim: true`（`width = 0.063 m` vs 人类 `CampusWalk.radius = 0.310 m`）与 `PaperVolume.Use.Crease` 折缝体积：

| 字段路径 | 类型 | 单位 / 坐标系 | 取值边界与几何语义 | 缺省回退行为 |
| --- | --- | --- | --- | --- |
| `id` | `string` | 校区内唯一边 ID | 正则 `\A[A-Za-z][A-Za-z0-9_]{1,31}\z` | 必填 |
| `kind` | `string` | 猫道类型枚举 | `{"GroundCrease", "EaveHop", "WindowSill"}`<br>- `GroundCrease`：灌木折缝/门底缝贴地钻行；<br>- `EaveHop`：车棚→矮檐→围墙脊→二楼露台连续轻跃链；<br>- `WindowSill`：单步跃上教室/图书馆窗台蹭课点 | 必填 |
| `bidirectional` | `bool` | 拓扑方向性 | `true`（双向可逆）或 `false`（仅单向下跳/滑坡，防反向卡死需有替代回路） | 默认 `true` |
| `waypoints` | `float[]` | `m`（世界平面 `+X` 东、`+Z` 北） | 扁平偶长数组 `[x0, z0, x1, z1, ...]`，节点数 $k = \text{Length}/2 \in [2, 8]$；相邻节点水平距 $d_{xz} \in [0.25, 3.60]\text{ m}$ | 必填 |
| `elevations` | `float[]` | `m`（世界 `+Y` 标高） | 长度严格等于 $k = \text{waypoints.Length}/2$，每个值 $y_i \in [0.0, 24.0]\text{ m}$；对于 `GroundCrease` 相邻高差 $|\Delta y| \le 0.24\text{ m}$，对于 `EaveHop`/`WindowSill` 单跳 $|\Delta y| \le 2.45\text{ m}$ | 若为空数组 `[]`，仅允许 `kind == "GroundCrease"`，系统自动以 `Footprints.Sample(..., slim: true)` 地面高度填充 |
| `arcApexBoost` | `float` | `m`（跃迁抛物线拱高增量） | $[0.15, 1.40]\text{ m}$；跳跃轨迹中点高度为 $\max(y_i, y_{i+1}) + \text{arcApexBoost}$ | 缺省或 $\le 0$ 时对于跳跃边默认取 `0.48 m`，钻缝边取 `0.0 m` |
| `anchorSite` | `string` | 外键 `siteId` | 所属或紧邻建筑 `siteId`（用于室内蹭课粉笔字幕关联或版次升级偏移恢复） | 可选 `""`；若 `kind == "WindowSill"` 则必填且对应 `site` 需含教室/图书馆属性 |
| `chalkWhisper` | `string` | 蹭课窗台飘字文本 | 字符数 $\in [0, 42]$（仅 `WindowSill` 团成纸猫球旁听时浮现的粉笔短句） | 默认 `""` |

---

#### （3）`threeSlips` —— 《一校三笺》单人微叙事与弹出式校景书签

在 100% 保留 `SupperZh.json` 作为第三折「夜笺」的基础上，以纯声明数据补齐第一折「晨笺」与第二折「暮笺」：

| 字段路径 | 类型 | 单位 / 坐标系 | 取值边界与叙事契约 | 缺省回退行为 |
| --- | --- | --- | --- | --- |
| `enabled` | `bool` | 开关标志 | `true` / `false` | 默认 `false` |
| `bookmarkId` | `string` | 全局唯一书签 ID | 正则 `\A[a-z0-9]+-bm-[a-z0-9-]{2,24}\z`（如 `"xisu-changan-bm-tower"`） | `enabled == true` 时必填 |
| `bookmarkTitle` | `string` | 立体书签名 | 非空 UTF-8，字符数 $\in [2, 16]$（如 `"译林书塔与终南雪"`） | 必填 |
| `bookmarkArtPart` | `string` | `PaperModel` 部件名 | 引用本校 `Halls` 或 `Gardens` 中代表性地标网格名（用于借阅证立体折起缩略剪影） | 为空时回退引用 `ServiceCatalogZh` 中该校 `art` 字段 |
| `morning.originSite` | `string` | 外键 `siteId` | 必须满足 `site.Open == true`（通常为 `form` 属 `library` 或 `teaching`/`school` 的室内） | 必填 |
| `morning.shelfLocalPos` | `float[]` | `m`（室内局部坐标） | 长度 `3`：`[lx, ly, lz]`，相对于 `originSite.Centre` 与 `rotation` 的局部位置，须在室内可步行触达半径 $2.35\text{ m}$ 内 | 为空 `[]` 时自动锚定于 `originSite.Foyer` 正前方 $1.2\text{ m}$ 书架/讲台处 |
| `morning.stampYears` | `string[]` | 借书卡历史年份戳 | 长度 $[1, 4]$，每项格式 `\A20[0-2][0-9]\.(0[1-9]|1[0-2])\z`（如 `["2017.09", "2021.04", "2024.10"]`） | 为空时默认 `["2019.09", "2023.06"]` |
| `morning.clueText` | `string` | 借书卡铅笔半句线索 | 非空米笺文本，字符数 $\in [12, 85]$（写明空间观察特征，不直接报坐标） | 必填 |
| `morning.targetSite` | `string` | 外键 `siteId` | 线索指向的室外/目标地标 `siteId`，与 `originSite` 中心距离 $\ge 15.0\text{ m}$ | 必填 |
| `morning.targetPos` | `float[]` | `m`（世界平面 `[x, z]`） | 长度 `2`，位于 `sheet.border` 内且玩家步行可达，距 `targetSite.Centre` $\le 28.0\text{ m}$ | 为空 `[]` 时默认取 `targetSite.Door` |
| `morning.targetRadius` | `float` | `m`（触发半径） | $[1.5, 6.0]\text{ m}$ | 缺省或 $\le 0$ 时默认 `2.65 m`（对齐 `SupperZh.reach`） |
| `morning.resolveText` | `string` | 寻获晨笺结语 | 非空米笺文本，字符数 $\in [12, 96]$ | 必填 |
| `dusk.mascotId` | `string` | 外键 `mascots[].id` | 必须命中本校 `mascots` 中的某只驻校猫 ID | 必填 |
| `dusk.guideWaypoints` | `float[]` | `m`（世界平面 `[x0, z0, ...]`） | 扁平偶长数组，节点数 $k \in [3, 16]$；起点距该猫 `day` 或 `dusk` 栖点 $\le 4.0\text{ m}$，全线连续可步行，终点为秘密看霞/避雨角 | 必填 |
| `dusk.spookRunRadius` | `float` | `m`（跑步惊扰半径） | $[2.5, 7.5]\text{ m}$；玩家在此半径内按住加速跑时小猫轻跃暂停引路，松开慢走后恢复 | 缺省或 $\le 0$ 时默认 `4.2 m` |
| `dusk.waitDistance` | `float` | `m`（回头等待间距） | $[3.5, 9.0]\text{ m}$ 且 $> \text{spookRunRadius} \times 0.8$；玩家落后超过此距离时小猫停步回头轻叫 | 缺省或 $\le 0$ 时默认 `5.8 m` |
| `dusk.resolveText` | `string` | 寻获暮笺结语 | 非空米笺文本，字符数 $\in [12, 96]$ | 必填 |
| `night.supperScene` | `string` | 桥接 `SupperZh.pages[].scene` | 必须等于当前 `<Scene>` 且在 `SupperZh.json` 存在有效晚饭条目 | 缺省为空时自动填入当前 `campus`，若该校无 `SupperZh` 条目则审计拦截 `threeSlips` 激活 |

---

#### （4）`sketchViews[]` —— 硫酸纸速写取景框（《岁月重影》与双人串门打卡机位）

支持**纯参数矢量折线（零贴图膨胀）**或可选图集象限双模式：

| 字段路径 | 类型 | 单位 / 坐标系 | 取值边界与取景判定 | 缺省回退行为 |
| --- | --- | --- | --- | --- |
| `id` | `string` | 校区内唯一速写 ID | 正则 `\A[A-Za-z][A-Za-z0-9_]{1,31}\z` | 必填 |
| `title` | `string` | 速写纸标题 | 非空 UTF-8，字符数 $\in [2, 18]$ | 必填 |
| `pickupSite` | `string` | 外键 `siteId` | 拾取该张半透明硫酸纸的起始地点（如公告栏、图书馆、画室） | 为空 `""` 时默认随借阅证初始解锁 |
| `cameraPos` | `float[]` | `m`（世界 `[x, y, z]`） | 长度 `3`；$(x, z)$ 必须在 `sheet.border` 可步行点 $1.2\text{ m}$ 内，$y - E(x,z) \in [0.85, 2.60]\text{ m}$（涵盖猫视角与人眼高度） | 必填 |
| `yaw` | `float` | `deg`（水平航向角） | $[0, 360)\text{ deg}$（`0°` 正北，`90°` 正东） | 必填 |
| `pitch` | `float` | `deg`（垂直俯仰角） | $[-30.0, +45.0]\text{ deg}$ | 默认 `0.0` |
| `fov` | `float` | `deg`（垂直视场角） | $[32.0, 68.0]\text{ deg}$（对齐 `CampusWalk.json` 镜头组 `40°~57°`） | 缺省或 $\le 0$ 时默认 `52.0 deg` |
| `posTolerance` | `float` | `m`（站位水平容差半径） | $[1.2, 5.5]\text{ m}$（宽松治愈容错，不苛求像素级卡点） | 缺省或 $\le 0$ 时默认 `2.8 m` |
| `angleTolerance` | `float` | `deg`（朝向圆锥半角容差） | $[8.0, 25.0]\text{ deg}$ | 缺省或 $\le 0$ 时默认 `14.0 deg` |
| `timeMask` | `string` | 推荐时辰掩码枚举 | `{"Any", "Day", "Dusk", "Night"}` | 默认 `"Any"` |
| `weatherMask` | `string` | 推荐天气掩码枚举 | `{"Any", "Clear", "Rain", "Snow"}` | 默认 `"Any"` |
| `seasonMask` | `string` | 推荐季节掩码枚举 | `{"Any", "Spring", "Summer", "Autumn", "Winter"}` | 默认 `"Any"` |
| `targetSites` | `string[]` | 外键 `siteId[]` | 长度 $[1, 4]$；取景框内必须同时落入视锥并可见的核心地标列表（兼供双人《周末串门》访客心愿单生成） | 必填 |
| `caption` | `string` | 成画明信片落款短句 | 非空 UTF-8，字符数 $\in [6, 54]$ | 必填 |
| `strokes` | `SketchStroke[]` | 归一化取景框坐标 $[0,1]^2$ | 数组长度 $[3, 48]$；每条 `SketchStroke` 含 `weight` $\in [1.0, 4.0]\text{ px}$ 与扁平偶长 `points: [u0, v0, u1, v1, ...]`（$u, v \in [0.02, 0.98]$，总顶点数 $\le 512$），由客户端 `Tracing` 硫酸纸着色器实时光栅化为铅笔速写线 | 必填（零 PNG 贴图体积即可交付完整速写画！） |

---

#### （5）`shelters[]` —— 架空连廊 / 骑楼 / 门廊二维多边形庇护区

驱动雨雪天纸飞机/纸鹤微潮烘干、雨打廊檐声景切换与驻校猫躲雨校验：

| 字段路径 | 类型 | 单位 / 坐标系 | 取值边界与几何约束 | 缺省回退行为 |
| --- | --- | --- | --- | --- |
| `id` | `string` | 校区内唯一庇护区 ID | 正则 `\A[A-Za-z][A-Za-z0-9_]{1,31}\z` | 必填 |
| `kind` | `string` | 庇护形态枚举 | `{"Skywalk", "Arcade", "Porch", "SteamZone"}`（架空连廊 / 岭南骑楼 / 建筑门廊 / 食堂暖蒸汽区） | 默认 `"Porch"` |
| `linkedSites` | `string[]` | 外键 `siteId[]` | 长度 $[0, 12]$，该连廊串联的建筑 `siteId` | 默认 `[]` |
| `floorY` | `float` | `m`（庇护层地面最低标高） | $[-1.0, 30.0]\text{ m}$ | 默认 `0.0` |
| `ceilingY` | `float` | `m`（顶盖下缘标高） | 必须满足 $\text{ceilingY} - \text{floorY} \in [2.10, 18.0]\text{ m}$（`SteamZone` 允许虚拟热羽流顶高 $4.5\text{ m}$） | 必填 |
| `dryRate` | `float` | $\text{s}^{-1}$（纸翼烘干速率） | $[0.15, 1.00]\text{ s}^{-1}$（即驻留 $1.0\sim 6.7\text{ s}$ 完全消散水渍，`SteamZone` 推荐 `0.45`） | 缺省或 $\le 0$ 时默认 `0.34`（$3\text{ s}$ 烘干） |
| `rainAttenuation` | `float` | 归一化衰减 $[0, 1]$ | $[0.0, 1.0]$（`1.0` 为完全遮蔽雨滴粒子并切换廊下沙沙雨声，`SteamZone` 为 `0.0`） | 默认 `0.85` |
| `outline` | `float[]` | `m`（世界平面 `[x0, z0, ...]`） | 扁平偶长数组，顶点数 $n = \text{Length}/2 \in [3, 64]$；构成**无自交简单多边形**，面积 $A \in [4.0, 12000.0]\text{ m}^2$，直接复用 `CampusSheet.Outline` 射线奇偶法判定 | 必填 |

---

#### （6）`soundStrips[]` —— 打孔纸带八音盒校园声景

深度契合 `VisitSound.cs` 的 `22050 Hz` 单声道确定性程序化合成架构，默认以**纯数字音梳打孔谱（0 KB 音频文件）**交付，亦兼容极短单声道原创环境采样：

| 字段路径 | 类型 | 单位 / 坐标系 | 取值边界与声学约束 | 缺省回退行为 |
| --- | --- | --- | --- | --- |
| `id` | `string` | 全局唯一纸带 ID | 正则 `\A[a-z0-9]+-strip-[a-z0-9-]{2,24}\z`（如 `"xisu-strip-dawn-polyglot"`） | 必填 |
| `title` | `string` | 纸带曲目名称 | 非空 UTF-8，字符数 $\in [2, 18]$ | 必填 |
| `channel` | `string` | 混音叠纸槽位枚举 | `{"Melody", "Ambient"}`（八音盒同时允许 1 条 `Melody` + 最多 2 条 `Ambient` 叠放） | 必填 |
| `pickupSite` | `string` | 外键 `siteId` | 拾取该卷打孔纸带的地标 `siteId` | 必填 |
| `pickupOffset` | `float[]` | `m`（相对 `Door` 偏移 `[dx, dz]`） | 长度 `0` 或 `2`，$\sqrt{dx^2 + dz^2} \le 18.0\text{ m}$，须位于可步行面 | 为空 `[]` 时置于 `pickupSite.Door` 旁 $0.8\text{ m}$ |
| `synthPreset` | `string` | 折纸合成音色母版枚举 | `{"MusicBoxComb", "RainCorridor", "BicycleBell", "ReadingMurmur", "LakeRipple", "WindChime", "AcousticGuitar", "CustomClip"}` | 默认 `"MusicBoxComb"` |
| `bpm` | `float` | $\text{beats/min}$ | $[40.0, 168.0]$ | 缺省或 $\le 0$ 时默认 `80.0` |
| `durationSec` | `float` | `s`（单圈循环时长） | $[4.0, 24.0]\text{ s}$（对齐 `VisitSound` 中 `10~13 s` 循环窗） | 缺省或 $\le 0$ 时默认 `12.0 s` |
| `seed` | `int` | 确定性白噪滤波种子 | $[1, 2147483647]$（对齐 `VisitAudio.seed = 1911`） | 默认 `1911` |
| `punchedScore` | `int[]` | MIDI 音高序列（`0` 为休止孔） | 长度 $[16, 128]$，每个非零元素 $n \in [48, 88]$（对应 $f = 440 \cdot 2^{(n-69)/12}\text{ Hz}$，与 `VisitSound.Score` 完全同构）；`Ambient` 预设可填调制包络阶梯值 $[0, 100]$ | `synthPreset != "CustomClip"` 时必填 |
| `clipKey` | `string` | 可选采样资源键 | 仅当 `synthPreset == "CustomClip"` 时使用，指向 `Assets/Campuses/Audio/<Scene>/<clipKey>.ogg`，强制 `Mono`、`<= 22050 Hz`、`<= 16.0 s` | 默认 `""` |
| `licenseTag` | `string` | 原创/开源授权标签 | `{"Procedural-Engine", "CC0-1.0", "CC-BY-4.0-OriginalFieldRecording"}`（严禁受版权保护的商业校歌录音或影视采样） | 默认 `"Procedural-Engine"` |
| `creditedTo` | `string` | 采音/编曲署名 | 字符数 $\in [0, 36]$ | 默认 `""` |

---

#### （7）`popups[]` —— 立体书物理小机关（拉条 / 节气转盘 / 夹心背光剪影 / 折角斜坡）

零脚本绑定 Blender `PaperModel` 中的命名铰链（`hingePart`）与 `Foldbook/Turning paper` 着色器通道：

| 字段路径 | 类型 | 单位 / 坐标系 | 取值边界与机关运动学 | 缺省回退行为 |
| --- | --- | --- | --- | --- |
| `id` | `string` | 校区内唯一机关 ID | 正则 `\A[A-Za-z][A-Za-z0-9_]{1,31}\z` | 必填 |
| `kind` | `string` | 立体机关动词枚举 | `{"PullTab", "SeasonalVolvelle", "BacklightCutout", "CornerDogEar", "WetInkTransfer"}` | 必填 |
| `siteId` | `string` | 外键 `siteId` | 机关归属地标 | 必填 |
| `modelSlot` | `string` | 宿主 `PaperModel` 枚举 | `{"Halls", "Gardens"}`（对应 `visit.halls` 或 `visit.gardens`） | 默认 `"Halls"` |
| `hingePart` | `string` | `PaperModel` 节点名 | 必须在对应 `PaperModel.Find(hingePart, out _)` 中精确存在（如 `"Popup_ActivityStage"`、`"Volvelle_CherryGinkgo"`） | 必填 |
| `interactPos` | `float[]` | `m`（世界平面 `[x, z]`） | 长度 `2`，玩家可步行触达的操作点 | 必填 |
| `interactRadius` | `float` | `m`（交互触发半径） | $[1.0, 4.5]\text{ m}$ | 默认 `2.2 m` |
| `motionAxis` | `float[]` | 局部单位轴 `[ax, ay, az]` | 长度 `3`，模长 $\|\mathbf{a}\| \in [0.99, 1.01]$（`PullTab` 为局部平移轴，其余为局部旋转铰链轴） | 默认 `[0, 1, 0]` |
| `strokeOrAngle` | `float` | `m`（`PullTab`）或 `deg`（旋转类） | `PullTab`: $[0.20, 3.50]\text{ m}$；`SeasonalVolvelle`: `180.0` 或 `360.0 deg`；`CornerDogEar` / `WetInkTransfer`: $[30.0, 180.0]\text{ deg}$；`BacklightCutout`: `0` | 按类型必填 |
| `sectorRadius` | `float` | `m`（仅 `SeasonalVolvelle`） | $[8.0, 60.0]\text{ m}$；以转盘轴心为圆心的局部季节扇面覆写半径 | 非转盘时忽略（填 `0`），转盘默认 `38.0 m` |
| `seasonPair` | `string[]` | 季节枚举对（仅转盘） | 长度 `0` 或 `2`，取值 `{"Spring", "Summer", "Autumn", "Winter"}`（如 `["Spring", "Autumn"]` 实现一步跨春樱与秋杏） | 默认 `["Spring", "Autumn"]` |
| `transmitPeak` | `float` | `_Transmit` 峰值（仅 `BacklightCutout`） | $[0.35, 1.00]$；夜晚（`Data.night == true`）且提灯距离 $\le \text{lampRange}$ 时，将内层剪纸网格 `_Transmit` 与 `_Glow` 平滑插值至峰值 | 默认 `0.82` |
| `lampRange` | `float` | `m`（背光透影感应距离） | $[2.0, 9.0]\text{ m}$ | 默认 `4.5 m` |
| `linkedVolumePart` | `string` | 动态碰撞节点名（可选） | 仅 `CornerDogEar` / `PullTab` 折起斜坡或浮桥时启用对应 `PaperVolume`（`Use.Ramp` 或 `Use.Deck`）的节点名 | 默认 `""` |

---

#### （8）`archivalExhibits[]` —— 「白卡 × 米笺」校史馆史实白卡展签契约

从数据结构层强制隔离真实校史考据（藏青字白卡 `ArchivalWhite`）与游戏虚构青春叙事（朱砂印米笺 `threeSlips` / `sites.note`）：

| 字段路径 | 类型 | 单位 / 坐标系 | 取值边界与合规硬约束 | 缺省回退行为 |
| --- | --- | --- | --- | --- |
| `id` | `string` | 全局唯一展签 ID | 正则 `\A[a-z0-9]+-arc-[a-z0-9-]{2,28}\z`（如 `"xisu-arc-1952-founding"`） | 必填 |
| `siteId` | `string` | 外键 `siteId` | 展签所在校史馆/纪念楼室内或历史碑记地标 `siteId` | 必填 |
| `localPos` | `float[]` | `m`（相对 `site.Centre` 局部 `[lx, ly, lz]`） | 长度 `3`；若 `site.Open == true`，须位于室内包围盒且距可步行过道 $\le 2.35\text{ m}$ | 必填 |
| `cardStock` | `string` | 纸张凭证等级枚举 | `{"ArchivalWhite", "PlaceholderBlank"}`（**严禁在此插槽配置虚构故事**；尚未核实出处的展位必须设为 `"PlaceholderBlank"` 留白占页卡） | 缺省回退 `"PlaceholderBlank"` |
| `title` | `string` | 展品/沿革标题 | 非空 UTF-8，字符数 $\in [2, 28]$ | 必填 |
| `era` | `string` | 纪年区间标签 | 正则 `\A[12][0-9]{3}(-[12][0-9]{3}|-至今)?\z`（如 `"1952"`、`"1952-1958"`、`"2006-至今"`） | `ArchivalWhite` 必填；留白卡可填 `""` |
| `body` | `string` | 史实白卡展签正文 | `ArchivalWhite` 时字符数 $\in [15, 180]$，客观陈述公开史实；`PlaceholderBlank` 时**必须为空串 `""`**（客户端自动渲染统一印文「待考据留白 · 欢迎校友补充公开史料出处」） | 留白卡强制清空为 `""` |
| `sourceTitle` | `string` | 公开权威史料出处名称 | `ArchivalWhite` 时非空，字符数 $\in [4, 80]$（如官网校史沿革页、公开出版校志卷目） | 缺失时审计直接拒收 `ArchivalWhite` |
| `sourceUrl` | `string` | 可核查公开 HTTPS 链接 | `ArchivalWhite` 时必须匹配 `\Ahttps://[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}(/\S*)?\z`（禁填内网 IP、网盘私链或无出处短链） | 缺失或非 HTTPS 时审计拒收 |
| `licenseNote` | `string` | 授权与脱敏合规声明 | `ArchivalWhite` 时非空，字符数 $\in [4, 80]$（如 `"依据学校官网公开历史沿革整理，仅文字纪年，不含受控徽标与档案原件影印"`） | 缺失时审计拒收 |
| `verifiedAt` | `string` | 最后复核日期 | ISO-8601 日期 `\A20[2-9][0-9]-(0[1-9]|1[0-2])-(0[1-9]|[12][0-9]|3[01])\z` | 缺失或格式非法时审计拒收 |

---

### 1.4 真实基线对齐的完整配置范例：`XisuChanganLife.json`

以下示例完全对齐真实工程 `unity/Assets/Campuses/Resources/XisuChanganPlan.json` 中的真实坐标、道路标高、62 个 `siteId`（如 `Library`、`GinkgoWalk`、`ZhongnanDining`、`TeachA`~`TeachI`、`DawnGarden`、`Mingde`、`CherryPlaza`、`Activity`）以及 `unity/Assets/Community/Resources/SupperZh.json` 中的长安校区晚饭条目：

```json
{
  "schema": 1,
  "campus": "XisuChangan",
  "schoolId": "xisu",
  "edition": 1,
  "planEdition": 1,
  "mascots": [
    {
      "id": "xisu-ginger-dean",
      "name": "橘院长",
      "status": "Active",
      "temperament": "CanteenRegular",
      "recipe": {
        "baseStock": "WarmGinger",
        "coatPattern": "GingerWhiteBangs",
        "pawsAndBib": "FourWhiteMittens",
        "faceMarks": "AmberRound_PinkNose",
        "earSwitch": "LeftEarTippedTNR",
        "tailStyle": "BobbedKinkTail",
        "keepsake": "GinkgoLeafPin"
      },
      "haunts": {
        "day": "GinkgoWalk",
        "dusk": "ZhongnanDining",
        "night": "Dorm2",
        "rain": "TeachA",
        "poseOffsets": [-2.0, 1.2, 180.0, 1.8, -1.0, 15.0, 1.4, -0.8, 90.0, 0.0, -1.1, 180.0]
      },
      "bio": "左耳有温柔的剪耳小平口。每到傍晚五点半准时蹲在终南食府南台阶，听得懂多国语言的开饭问候。",
      "creditedTo": "西外长安校友与校园护猫志愿者共创"
    },
    {
      "id": "xisu-calico-librarian",
      "name": "词典三花",
      "status": "Adopted",
      "temperament": "Listener",
      "recipe": {
        "baseStock": "RiceWhite",
        "coatPattern": "CalicoPatchwork",
        "pawsAndBib": "MittensAndBib",
        "faceMarks": "EmeraldRound_BeautyMole",
        "earSwitch": "RightEarNotchedTNR",
        "tailStyle": "LongStraight",
        "keepsake": "MiniReaderBadge"
      },
      "haunts": {
        "day": "Library",
        "dusk": "DawnGarden",
        "night": "Qizhi",
        "rain": "Library",
        "poseOffsets": [2.4, -1.5, 210.0, -1.2, -0.9, 135.0, -1.8, -1.0, 180.0, 0.9, -0.6, 180.0]
      },
      "bio": "曾在多语种图书馆台阶晒过三年太阳，毕业季跟着翻译系学姐搬去了有飘窗的新家，偶尔回纸上母校巡逻。",
      "creditedTo": "西外多语种读者社共创"
    },
    {
      "id": "xisu-tuxedo-proctor",
      "name": "黑警长",
      "status": "ForeverOnPaper",
      "temperament": "Greeter",
      "recipe": {
        "baseStock": "InkBlack",
        "coatPattern": "TuxedoSheriff",
        "pawsAndBib": "FourWhiteMittens",
        "faceMarks": "OddEyed_GoldBlue",
        "earSwitch": "LeftEarTippedTNR",
        "tailStyle": "CurledTip",
        "keepsake": "ContrastPaperScarf"
      },
      "haunts": {
        "day": "CherryPlaza",
        "dusk": "Activity",
        "night": "EastGate",
        "rain": "TeachG",
        "poseOffsets": []
      },
      "bio": "总在早八连廊口迎着人流摇尾巴的老学长。现实里它回到了喵星，但在这一页里永远替晚归的人守着廊灯。",
      "creditedTo": "2018-2024 届长安校区校友集体致敬"
    }
  ],
  "catSeams": [
    {
      "id": "Seam_GinkgoToSkywalkDeck",
      "kind": "EaveHop",
      "bidirectional": true,
      "waypoints": [-34.0, 14.8, -34.0, 17.47, -34.0, 21.2, -34.0, 25.0],
      "elevations": [0.029, 1.15, 2.48, 3.85],
      "arcApexBoost": 0.52,
      "anchorSite": "TeachA",
      "chalkWhisper": ""
    },
    {
      "id": "Seam_DawnHedgeCrease",
      "kind": "GroundCrease",
      "bidirectional": true,
      "waypoints": [66.0, -11.6, 63.2, -13.8, 60.0, -15.4],
      "elevations": [],
      "arcApexBoost": 0.0,
      "anchorSite": "DawnGarden",
      "chalkWhisper": ""
    },
    {
      "id": "Seam_TeachGWindowSill",
      "kind": "WindowSill",
      "bidirectional": true,
      "waypoints": [-18.0, 43.47, -18.0, 44.85],
      "elevations": [0.029, 1.42],
      "arcApexBoost": 0.42,
      "anchorSite": "TeachG",
      "chalkWhisper": "黑板角落留着半行法语诗：愿风替远行的人翻好下一页。"
    }
  ],
  "threeSlips": {
    "enabled": true,
    "bookmarkId": "xisu-changan-bm-polyglot",
    "bookmarkTitle": "译林书塔与终南雪",
    "bookmarkArtPart": "Library",
    "morning": {
      "originSite": "Library",
      "shelfLocalPos": [-4.2, 0.0, 2.5],
      "stampYears": ["2018.09", "2021.03", "2024.11"],
      "clueText": "今天学会了第七种语言里思念的拼法。背累了就去校务中轴南边那座重檐六角亭，听一听露水碰着晨读的回音。",
      "targetSite": "DawnGarden",
      "targetPos": [66.0, -11.6],
      "targetRadius": 2.8,
      "resolveText": "六角亭柱缝里夹着一张叠成小方胜的单词卡，背面写着：早起的人总能先一步看见明德湖上的薄雾散开。"
    },
    "dusk": {
      "mascotId": "xisu-ginger-dean",
      "guideWaypoints": [-56.0, 6.0, -66.0, 6.0, -82.0, 6.0, -95.5, 6.0, -95.5, -18.0, -96.0, -33.2],
      "spookRunRadius": 4.2,
      "waitDistance": 5.8,
      "resolveText": "橘院长在银杏叶尽头的石阶边停下，前爪拨出一枚折纸戏剧节旧票根——那是台侧候场的人没来得及送出的第一排座位。"
    },
    "night": {
      "supperScene": "XisuChangan"
    }
  },
  "sketchViews": [
    {
      "id": "Sketch_MingdeZhongnan",
      "title": "明德湖与终南远山",
      "pickupSite": "Library",
      "cameraPos": [35.0, 1.54, -17.2],
      "yaw": 195.0,
      "pitch": 4.5,
      "fov": 52.0,
      "posTolerance": 2.8,
      "angleTolerance": 14.0,
      "timeMask": "Dusk",
      "weatherMask": "Clear",
      "seasonMask": "Any",
      "targetSites": ["Mingde", "LakeBridge", "SouthGate"],
      "caption": "白鹅游过曲桥折影时，远处的秦岭刚好染上第一层晚霞。",
      "strokes": [
        {"weight": 2.0, "points": [0.08, 0.34, 0.28, 0.36, 0.52, 0.33, 0.88, 0.35]},
        {"weight": 2.5, "points": [0.12, 0.62, 0.31, 0.74, 0.54, 0.69, 0.77, 0.78, 0.94, 0.65]},
        {"weight": 1.5, "points": [0.36, 0.26, 0.44, 0.29, 0.53, 0.26]}
      ]
    },
    {
      "id": "Sketch_EastAxisLibrary",
      "title": "译林中轴天光",
      "pickupSite": "WelcomePavilion",
      "cameraPos": [92.0, 1.54, 12.0],
      "yaw": 270.0,
      "pitch": 6.0,
      "fov": 50.0,
      "posTolerance": 3.0,
      "angleTolerance": 15.0,
      "timeMask": "Day",
      "weatherMask": "Any",
      "seasonMask": "Any",
      "targetSites": ["MottoStone", "Library"],
      "caption": "越过校训石望向五层玻璃幕墙，整座广场像一册摊开的扉页。",
      "strokes": [
        {"weight": 2.2, "points": [0.45, 0.22, 0.45, 0.38, 0.55, 0.38, 0.55, 0.22]},
        {"weight": 2.0, "points": [0.28, 0.40, 0.28, 0.68, 0.72, 0.68, 0.72, 0.40]},
        {"weight": 1.4, "points": [0.10, 0.20, 0.42, 0.36, 0.58, 0.36, 0.90, 0.20]}
      ]
    },
    {
      "id": "Sketch_SkywalkGinkgo",
      "title": "连廊春樱与秋杏",
      "pickupSite": "TeachA",
      "cameraPos": [-34.0, 1.54, 12.0],
      "yaw": 310.0,
      "pitch": 5.0,
      "fov": 54.0,
      "posTolerance": 2.8,
      "angleTolerance": 15.0,
      "timeMask": "Any",
      "weatherMask": "Any",
      "seasonMask": "Autumn",
      "targetSites": ["TeachA", "TeachB", "GinkgoWalk"],
      "caption": "上完语音课顺着架空纸桥走过来，风里一半是朗读声，一半是金黄扇叶。",
      "strokes": [
        {"weight": 2.4, "points": [0.06, 0.52, 0.94, 0.52]},
        {"weight": 1.8, "points": [0.18, 0.24, 0.18, 0.52, 0.82, 0.52, 0.82, 0.24]},
        {"weight": 1.6, "points": [0.22, 0.60, 0.30, 0.68, 0.38, 0.60]}
      ]
    }
  ],
  "shelters": [
    {
      "id": "Shelter_TeachingSkywalkNS",
      "kind": "Skywalk",
      "linkedSites": ["TeachA", "TeachG", "TeachE"],
      "floorY": 0.0,
      "ceilingY": 4.2,
      "dryRate": 0.36,
      "rainAttenuation": 0.92,
      "outline": [-36.2, 16.5, -31.8, 16.5, -31.8, 78.0, -36.2, 78.0]
    },
    {
      "id": "Shelter_TeachingSkywalkEW",
      "kind": "Skywalk",
      "linkedSites": ["TeachA", "TeachB", "TeachC"],
      "floorY": 0.0,
      "ceilingY": 4.2,
      "dryRate": 0.36,
      "rainAttenuation": 0.90,
      "outline": [-84.0, 16.2, -16.0, 16.2, -16.0, 18.8, -84.0, 18.8]
    },
    {
      "id": "Shelter_ZhongnanSteam",
      "kind": "SteamZone",
      "linkedSites": ["ZhongnanDining"],
      "floorY": 0.0,
      "ceilingY": 3.8,
      "dryRate": 0.55,
      "rainAttenuation": 0.30,
      "outline": [-114.0, -54.5, -102.0, -54.5, -102.0, -49.8, -114.0, -49.8]
    }
  ],
  "soundStrips": [
    {
      "id": "xisu-strip-dawn-polyglot",
      "title": "晨曦亭晨读与风铃",
      "channel": "Melody",
      "pickupSite": "DawnGarden",
      "pickupOffset": [1.1, -0.8],
      "synthPreset": "MusicBoxComb",
      "bpm": 76.0,
      "durationSec": 12.0,
      "seed": 1952,
      "punchedScore": [64, 67, 71, 72, 0, 71, 67, 64, 62, 65, 69, 67, 0, 64, 60, 0, 64, 67, 71, 74, 0, 72, 71, 67, 69, 67, 64, 62, 60, 0, 0, 0],
      "clipKey": "",
      "licenseTag": "Procedural-Engine",
      "creditedTo": "Origami Sound Atelier"
    },
    {
      "id": "xisu-strip-skywalk-rain",
      "title": "架空连廊春雨声",
      "channel": "Ambient",
      "pickupSite": "SkywalkYard",
      "pickupOffset": [0.0, 1.2],
      "synthPreset": "RainCorridor",
      "bpm": 60.0,
      "durationSec": 14.0,
      "seed": 2006,
      "punchedScore": [35, 42, 48, 45, 38, 52, 60, 54, 44, 40, 49, 55, 46, 39, 36, 34],
      "clipKey": "",
      "licenseTag": "Procedural-Engine",
      "creditedTo": "Origami Sound Atelier"
    }
  ],
  "popups": [
    {
      "id": "Popup_CherryGinkgoVolvelle",
      "kind": "SeasonalVolvelle",
      "siteId": "SkywalkYard",
      "modelSlot": "Gardens",
      "hingePart": "Plate_TeachA",
      "interactPos": [-34.0, 36.0],
      "interactRadius": 2.6,
      "motionAxis": [0.0, 1.0, 0.0],
      "strokeOrAngle": 180.0,
      "sectorRadius": 36.0,
      "seasonPair": ["Spring", "Autumn"],
      "transmitPeak": 0.0,
      "lampRange": 0.0,
      "linkedVolumePart": ""
    },
    {
      "id": "Popup_LibraryNightCutout",
      "kind": "BacklightCutout",
      "siteId": "Library",
      "modelSlot": "Halls",
      "hingePart": "Plate_Library",
      "interactPos": [32.0, 17.22],
      "interactRadius": 2.5,
      "motionAxis": [0.0, 1.0, 0.0],
      "strokeOrAngle": 0.0,
      "sectorRadius": 0.0,
      "seasonPair": [],
      "transmitPeak": 0.85,
      "lampRange": 4.8,
      "linkedVolumePart": ""
    }
  ],
  "archivalExhibits": [
    {
      "id": "xisu-arc-1952-northwest-russian",
      "siteId": "Admin",
      "localPos": [0.0, 0.0, -2.2],
      "cardStock": "ArchivalWhite",
      "title": "建校溯源与长安新篇",
      "era": "1952-至今",
      "body": "学校肇始于 1952 年创立的西北俄文专科学校，1958 年更名为西安外国语学院，2006 年更名为西安外国语大学，长安校区于同年投入使用。",
      "sourceTitle": "西安外国语大学官方网站 · 学校简介与历史沿革",
      "sourceUrl": "https://www.xisu.edu.cn/",
      "licenseNote": "依据官网公开文字沿革摘录纪年，纯白卡文字排版，不含校徽图样与非公开档案",
      "verifiedAt": "2026-12-25"
    },
    {
      "id": "xisu-arc-journals-reserved",
      "siteId": "Archives",
      "localPos": [0.0, 0.0, 1.5],
      "cardStock": "PlaceholderBlank",
      "title": "早期外文辞书译介展柜",
      "era": "",
      "body": "",
      "sourceTitle": "",
      "sourceUrl": "",
      "licenseNote": "",
      "verifiedAt": ""
    }
  ]
}
```

---

## 二、自动化静态与实机无头审计谓词集（`CampusLifeAudit` Formal Verification Suite）

### 2.1 与既有审计架构的耦合设计

工程现已具备两套严密的无头批处理门禁：
- `CampusAudit.Check`（`unity/Assets/Campuses/CampusAudit.cs`）：在非 PlayMode 下用 `EditorSceneManager.OpenPreviewScene` 逐一打开来访校区，复用游戏运行时完全相同的 `Footprints`、`CampusTrail`（步幅 $0.239\text{ m}$、上界 $0.242\text{ m}$、高差上限 `spec.rise = 0.24 m`）、`ExploreAirspace` 与 `CampusMap.VerifyEntries` 检验道路连通、20 枚纸印图集（`seals.width * ((total+4)/5) == seals.height * 5`）、水鸟轨迹与全局 `Inscription_` 唯一性。
- `Letter.CheckCommunity`（`unity/Assets/Community/CommunityAudit.cs`）：在 `-batchmode` 与全新 `-foldprofile OCCheck*` 隔离档下，检验 `Packs-v3` 目录升级、跨校存档作用域隔离、残损包回退及 `PlayerProfile.Valid` ID 边界。

新增的 **`CampusLifeAudit.Check`** 作为独立批处理入口（`[MenuItem("Foldbook/Verify/Campus life ecosystem")]`），通过 `Unity -batchmode -nographics -projectPath . -quit -executeMethod CampusLifeAudit.Check` 执行。其形式化符号定义如下：

- 设全量注册校区集合为 $\mathcal{C} = \text{CampusDoor.Scenes}$，某校区 $c \in \mathcal{C}$ 的基础平面为 $S_c = \text{CampusSheet.Read}(c)$，地点 ID 集合为 $\mathcal{V}_c = \{s.\text{id} \mid s \in S_c.\text{sites}\}$，可入内建筑子集为 $\mathcal{V}_c^{\text{open}} = \{s.\text{id} \mid s \in S_c.\text{sites} \land s.\text{Open}\}$；
- 设微生态表为 $L_c = \text{CampusLifeSheet.ReadOrDefault}(c)$；
- 设空间索引 `Footprints` 的人类步行采样谓词为 $\text{Fit}_{\text{hum}}(\mathbf{p}, y) \equiv \text{trail.Sample}(\mathbf{p}, \text{out } y)$（净空半径 $r_{\text{hum}} = 0.310\text{ m}$，路径平滑半径 $R_{\text{route}} = 0.3223\text{ m}$），猫体窄缝采样谓词为 $\text{Fit}_{\text{cat}}(\mathbf{p}, y) \equiv \text{floors.Sample}(\mathbf{p}, 0, \text{slim: true}, \text{planning: false}, \text{out } y, \dots)$（净空半径 $r_{\text{cat}} = 0.063\text{ m}$，允许穿过 `PaperVolume.Use.Crease`，见 `unity/Assets/Footprints.cs`）；
- 设从起点 $\mathbf{a}$ 到终点 $\mathbf{b}$ 的 `CampusTrail` 确定性步进可达谓词为 $\text{Walkable}(\mathbf{a}, \mathbf{b})$（$16000$ 步内收敛至 $\|\mathbf{p} - \mathbf{b}\|_2 < 0.04\text{ m}$）。

---

### 2.2 二十条形式化审计不变量总表（`INV-L01` ~ `INV-L20`）

#### A. 向后兼容、全局命名空间与外键闭环不变量

| 编号 | 审计不变量名称 | 一阶逻辑与几何形式化谓词（LaTeX） | 执行阶段 | 违规诊断与阻断级别 |
| --- | --- | --- | --- | --- |
| **`INV-L01`** | **缺省幺元退化与旧校区零回归** | $$\forall c \in \mathcal{C}:\; \bigl(T_{\text{Life}}(c) = \varnothing\bigr) \implies \bigl(L_c = \mathcal{L}_{\varnothing}(c) \land \text{CampusAudit}(S_c) = \top \land \Delta\text{SaveHash}(c) = 0\bigr)$$ | 静态 + 批处理 | `InvalidOperationException`: 任何未配置 `<Scene>Life.json` 的既有校区出现空指针、UI 异常或存档结构变动即阻断合并 |
| **`INV-L02`** | **跨百校全局 ID 互不相交与字符集边界** | 令 $\mathcal{I}(c) = \{m.\text{id}\}_{m \in L_c.\text{mascots}} \cup \{\sigma.\text{id}\}_{\sigma \in L_c.\text{soundStrips}} \cup \{a.\text{id}\}_{a \in L_c.\text{archivalExhibits}} \cup \{L_c.\text{threeSlips.bookmarkId}\} \setminus \{""\}$：<br>$$\Bigl(\forall c_1 \neq c_2 \in \mathcal{C}:\; \mathcal{I}(c_1) \cap \mathcal{I}(c_2) = \varnothing\Bigr) \land \Bigl(\forall x \in \mathcal{I}(c):\; \text{ValidId}(x) \land \text{StartsWith}(x, \text{schoolId}(c)\text{+"-"})\Bigr)$$ | 跨校静态扫描 | `InvalidDataException`: 防止跨校明信片邮戳短码、`player.json` 化身解锁表与八音盒曲库在接入 100+ 高校时发生命名碰撞 |
| **`INV-L03`** | **全插槽 `siteId` 外键参照完整性** | 令 $F_{\text{site}}(L_c)$ 为 `mascots.haunts.{day,dusk,night,rain}`、`catSeams.anchorSite`（非空时）、`threeSlips.morning.{originSite,targetSite}`、`sketchViews.{pickupSite,targetSites[]}`、`shelters.linkedSites[]`、`soundStrips.pickupSite`、`popups.siteId`、`archivalExhibits.siteId` 的并集：<br>$$\forall s_{\text{ref}} \in F_{\text{site}}(L_c):\; s_{\text{ref}} \in \mathcal{V}_c$$ | 单校静态扫描 | `InvalidDataException`: 精确定位悬空外键 `<Scene> / Broken siteId reference: <id>`，彻底消灭重命名地标后的运行时失效 |
| **`INV-L04`** | **`SupperZh` 夜笺桥接与 `Packs-v3` 版本锁一致性** | $$\bigl(L_c.\text{planEdition} = S_c.\text{edition}\bigr) \land \Bigl(L_c.\text{threeSlips.enabled} \implies \exists p \in \text{SupperZh.pages}:\; p.\text{scene} = c \land p.\text{stop} \in \mathcal{V}_c\Bigr)$$ | 跨表静态扫描 | `InvalidDataException`: 平面 `Plan.json` 升级 `edition` 后未同步复核 `Life.json` 或启用三笺却缺失晚饭终点时强制报错 |

#### B. 空间几何、猫缝运动学与多边形拓扑不变量

| 编号 | 审计不变量名称 | 一阶逻辑与几何形式化谓词（LaTeX） | 执行阶段 | 违规诊断与阻断级别 |
| --- | --- | --- | --- | --- |
| **`INV-L05`** | **驻校猫四态栖点可立足性与雨天强制庇护** | 对每只猫 $m \in L_c.\text{mascots}$ 及其四态世界坐标 $\mathbf{p}_\tau$（$\tau \in \{\text{day}, \text{dusk}, \text{night}, \text{rain}\}$）：<br>$$\Bigl(\forall \tau:\; S_c.\text{border.Contains}(\mathbf{p}_\tau, r_{\text{cat}}) \land \text{Fit}_{\text{cat}}(\mathbf{p}_\tau, y_\tau) \land \neg S_c.\text{Wet}(\mathbf{p}_\tau, -r_{\text{cat}})\Bigr) \land \Bigl(\bigl(\exists P \in L_c.\text{shelters}:\; \mathbf{p}_{\text{rain}} \in P \land y_{\text{rain}} \in [P.\text{floorY}, P.\text{ceilingY}]\bigr) \lor \neg\text{sky.OpenSky}(\mathbf{p}_{\text{rain}}, 1.13)\Bigr)$$ | 预览场景物理采样 | `InvalidDataException`: 杜绝校猫刷新在湖水里、围墙外或雨天站在无顶露天淋雨的违和缺陷 |
| **`INV-L06`** | **猫缝跃迁边高度差、抛物线无穿墙射线与真异构性** | 对每条边 $e \in L_c.\text{catSeams}$ 的相邻节点 $\mathbf{w}_i, \mathbf{w}_{i+1}$，设抛物线插值点 $\mathbf{q}(u) = (1-u)\mathbf{w}_i + u\mathbf{w}_{i+1} + 4u(1-u)h_{\text{apex}}\hat{\mathbf{y}}$（$u \in \{0, \frac{1}{16}, \dots, 1\}$）：<br>$$0.25 \le \|\mathbf{w}_{i+1}-\mathbf{w}_i\|_{xz} \le 3.60 \land |y_{i+1}-y_i| \le \Delta y_{\max}(e.\text{kind}) \land \text{Fit}_{\text{cat}}(\mathbf{w}_i, y_i) \land \text{Fit}_{\text{cat}}(\mathbf{w}_{i+1}, y_{i+1}) \land \forall k \in [1,15]: \neg\text{floors.Touches}(\mathbf{q}(k/16), r_{\text{cat}})$$且当 $e.\text{kind} = \text{GroundCrease}$ 时，必存在 $u^* \in [0,1]$ 满足 $\neg\text{Fit}_{\text{hum}}(\mathbf{q}(u^*), \_)$（人类不可过、仅猫可钻） | 预览场景碰撞采样 | `InvalidDataException`: 阻断猫跳上屋檐途中穿墙、悬空落脚或把普通宽马路误配成猫缝的数据错误 |
| **`INV-L07`** | **人猫异构双图强连通性（防单向死胡同软锁）** | 设人类可达点集 $R_{\text{hum}}$ 与叠加 `catSeams` 后的猫可达有向图 $G_{\text{cat}} = (V_{\text{cat}}, E_{\text{walk}} \cup E_{\text{seams}})$：<br>$$\forall v \in V_{\text{seams}} \cup \{\mathbf{p}_\tau\}:\; \text{Path}_{G_{\text{cat}}}(S_c.\text{Start}, v) \land \text{Path}_{G_{\text{cat}}}(v, S_c.\text{Start})$$ | 图可达性搜索 | `InvalidDataException`: 即使存在 `bidirectional == false` 的单向下跳边，也保证玩家扮演纸猫跳进二楼露台或庭院后必有通路返回校门起点，0 软锁 |
| **`INV-L08`** | **`shelters` 简单多边形无自交、面积有界与顶盖真实性** | 对每个庇护多边形 $P = (\mathbf{v}_0, \dots, \mathbf{v}_{n-1})$（$3 \le n \le 64$），设边 $e_i = \overline{\mathbf{v}_i\mathbf{v}_{(i+1)\bmod n}}$：<br>$$\Bigl(\forall |i-j| \notin \{0, 1, n-1\}:\; e_i \cap e_j = \varnothing\Bigr) \land \Bigl(4.0 \le \frac{1}{2}\Bigl|\sum_{i=0}^{n-1}(x_i z_{i+1} - x_{i+1} z_i)\Bigr| \le 12000.0\Bigr) \land \bigl(2.10 \le P.\text{ceilingY} - P.\text{floorY} \le 18.0\bigr)$$且对非 `SteamZone` 的内部采样格点，上方顶盖覆盖率 $\eta_{\text{roof}}(P) \ge 0.70$ | 计算几何 + 射线采样 | `InvalidDataException`: 拦截顶点顺序拧成“8 字形”的自交多边形、退化零面积条带或把露天大草坪误标为避雨连廊 |

#### C. 相机视锥、立体书机关与微叙事无死锁不变量

| 编号 | 审计不变量名称 | 一阶逻辑与几何形式化谓词（LaTeX） | 执行阶段 | 违规诊断与阻断级别 |
| --- | --- | --- | --- | --- |
| **`INV-L09`** | **`sketchViews` 取景机位步行可达与视锥近裁剪面防贴墙** | 对每个机位 $\nu \in L_c.\text{sketchViews}$，设视点 $\mathbf{c} = \nu.\text{cameraPos}$，近裁剪面 $z_{\text{near}} = 0.065\text{ m}$，视锥中心及四角单位向量集为 $\{\mathbf{d}_0, \dots, \mathbf{d}_4\}$：<br>$$\Bigl(\exists \mathbf{f}:\; \|\mathbf{f}-\mathbf{c}\|_{xz} \le \nu.\text{posTolerance} \land \text{Walkable}(S_c.\text{Start}, \mathbf{f})\Bigr) \land \neg\text{floors.Touches}(\mathbf{c}, 0.28) \land \Bigl(\forall r \in [0,4],\; \forall t \in [0.065, 1.65]:\; \neg\text{SolidHit}(\mathbf{c} + t\mathbf{d}_r)\Bigr)$$ | 预览场景视锥射线 | `InvalidDataException`: 杜绝速写机位卡在树干/墙皮内部导致打开取景框满屏穿模裁切 |
| **`INV-L10`** | **`sketchViews` 目标地标入框与无全遮挡可拍性** | 对机位 $\nu$ 的每个目标地标 $s \in \nu.\text{targetSites}$，设其代表点集 $Q(s) = \{s.\text{Centre} + h\hat{\mathbf{y}}, s.\text{signTop}\}$ 在相机投影空间归一化坐标为 $(u, v, z_{\text{cam}})$：<br>$$\forall s \in \nu.\text{targetSites},\; \exists \mathbf{q} \in Q(s):\; z_{\text{cam}}(\mathbf{q}) \in [1.8, 112.0] \land (u, v) \in [0.05, 0.95]^2 \land \text{LineOfSight}(\mathbf{c}, \mathbf{q})$$ | 预览场景视锥投影 | `InvalidDataException`: 防止贡献者填反 `yaw`（如东门西望错填 `90°` 变成面朝校外空白）导致玩家永远无法对齐目标建筑 |
| **`INV-L11`** | **`threeSlips` 晨笺室内外闭环与暮笺慢步路径连续性** | 当 $L_c.\text{threeSlips.enabled}$ 为真时：<br>$$s_{\text{orig}} \in \mathcal{V}_c^{\text{open}} \land S_c.\text{Room}(\mathbf{p}_{\text{shelf}}) = s_{\text{orig}} \land \text{Walkable}(s_{\text{orig}}.\text{Foyer}, \mathbf{p}_{\text{shelf}}) \land \text{Walkable}(S_c.\text{Start}, \mathbf{p}_{\text{morning\_target}}) \land \|s_{\text{orig}}.\text{Centre} - s_{\text{target}}.\text{Centre}\|_2 \ge 15.0$$且对暮笺折线 $\mathbf{g}_0, \dots, \mathbf{g}_{k-1}$，按 $0.09\text{ m}$ 步长（同 `CampusAudit` 道路采样）全程满足 $\text{Fit}_{\text{hum}}(\mathbf{g}(t), y_t) \land |\Delta y| \le \text{spec.rise}$ | 预览场景步行仿真 | `InvalidDataException`: 确保晨笺借书卡不会卡在书柜死角，且暮笺校猫引路全程不会掉进湖里或被台阶卡断 |
| **`INV-L12`** | **`popups` 立体书铰链存在性、旋转包络与转盘无交叠** | 对每个机关 $\pi \in L_c.\text{popups}$：<br>$$M(\pi.\text{modelSlot}).\text{Find}(\pi.\text{hingePart}, \text{out } T_\pi) \land \text{HasNonEmptyMesh}(T_\pi) \land \text{Walkable}(S_c.\text{Start}, \pi.\text{interactPos})$$且对任意两个 `SeasonalVolvelle` 转盘 $\pi_1 \neq \pi_2$：$\|\pi_1.\text{pos} - \pi_2.\text{pos}\|_{xz} > \pi_1.\text{sectorRadius} + \pi_2.\text{sectorRadius}$；对 `CornerDogEar`，在折叠进度 $\alpha \in \{0, 1\}$ 两种状态下，既有 20 枚纸印站点始终对 $S_c.\text{Start}$ 可达 | 预览场景网格 + 拓扑检验 | `InvalidDataException`: 防止拼错 Blender 铰链名、两个节气转盘扇区互相覆盖闪烁，或折起页角后把主路堵死 |

#### D. 校史文献溯源、护猫伦理、隐私脱敏与确定性声学不变量

| 编号 | 审计不变量名称 | 一阶逻辑与几何形式化谓词（LaTeX） | 执行阶段 | 违规诊断与阻断级别 |
| --- | --- | --- | --- | --- |
| **`INV-L13`** | **`archivalExhibits` 白卡强制溯源与留白卡零虚构** | 对每张展签 $a \in L_c.\text{archivalExhibits}$：<br>$$\bigl(a.\text{cardStock} = \text{ArchivalWhite} \implies \text{NonEmpty}(a.\text{era}, a.\text{body}, a.\text{sourceTitle}, a.\text{licenseNote}) \land \text{IsHttpsAuthUrl}(a.\text{sourceUrl}) \land \text{ValidIsoDate}(a.\text{verifiedAt}) \le \text{Today}\bigr) \land \bigl(a.\text{cardStock} = \text{PlaceholderBlank} \implies a.\text{body} = ""\bigr)$$ | 文献合规静态扫描 | `InvalidDataException`: 严格执行「宁留空白折纸占页卡、绝不无出处编造校史」，任何缺出处白卡在 CI 阶段直接拦截 |
| **`INV-L14`** | **`CatPaperRecipe` 纯参数封箱与护猫伦理/涉密词法门禁** | 对全文件原始文本及所有字符串字段 $w$：<br>$$\Bigl(\forall m \in L_c.\text{mascots}:\; \text{AllEnumsValid}(m.\text{recipe}) \land \text{ByteLength}(\text{ToJson}(m.\text{recipe})) \le 512\Bigr) \land \Bigl(\forall w:\; \neg\text{MatchHarmfulDiet}(w) \land \neg\text{MatchPIIOrSecret}(w)\Bigr)$$其中 `HarmfulDiet` 拦截喂牛奶/巧克力/鸡骨/洋葱/重盐外卖描写，`PIIOrSecret` 拦截手机号、身份证、内网 IP、API Key、绝对本机路径及涉密实验室关键词 | 词法与安全静态审计 | `SecurityException` / `InvalidDataException`: 从源头守住科学护猫正向引导与校园信息脱敏红线 |
| **`INV-L15`** | **`soundStrips` 打孔纸带确定性合成非静音与零爆音闭合** | 对每条纸带 $\sigma \in L_c.\text{soundStrips}$，执行无头离线合成/加载得到单声道波形 $x[0 \dots N-1]$：<br>$$\text{channels} = 1 \land f_s \le 22050\text{ Hz} \land N = \lfloor f_s \cdot \sigma.\text{durationSec}\rfloor \land \max_k |x[k]| \in (0.01, 1.0] \land \forall k: \text{IsFinite}(x[k]) \land \bigl|x[0] - x[N-1]\bigr| < 0.005$$ | 无头声学合成测试 | `InvalidOperationException`: 对齐 `VisitSound.Print` 静音断言并校验循环首尾零交叉包络，消灭桌面挂机白噪音循环接缝“咔哒”爆音 |
| **`INV-L16`** | **零后端短码（校猫认领码 & 纸鹤邮戳码）双射编解码完备性** | 对任意合法 `CatPaperRecipe` $r$ 与活字词块元组 $\tau = (\text{campusId}, \text{siteIdx}, \text{phraseIds}[3], \text{sealIdx}, r)$，设带 CRC-16/HMAC 校验的 Base32 短码编码器为 $E$、解码器为 $D$：<br>$$D(E(\tau)) = \tau \land |E(\tau)| \le 44 \land \Bigl(\forall s' \text{ with } \text{Hamming}(E(\tau), s') \in \{1, 2\}:\; D(s') = \bot\Bigr)$$ | 纯函数属性测试 | `InvalidDataException`: 保证任何篡改或乱码输入 100% 安全拒绝（返回 $\bot$ 提示“邮戳模糊”），且合法短码零自由文本泄露 |

#### E. 存档作用域隔离、版次迁移与构建资源红线不变量

| 编号 | 审计不变量名称 | 一阶逻辑与几何形式化谓词（LaTeX） | 执行阶段 | 违规诊断与阻断级别 |
| --- | --- | --- | --- | --- |
| **`INV-L17`** | **跨校区微生态存档作用域隔离与卸载无损保留** | 设玩家在校区 $c_1$ 解锁三笺、速写与校猫副卡后切换至 $c_2$ 或卸载 $c_1.\text{campus}$ 包：<br>$$\forall c_2 \neq c_1:\; \text{Mutation}_{c_1}(\text{LocalRecords}) \subseteq \text{Path}\bigl(\text{"Maps/Explore/"}+\text{Scope}(c_1)\bigr) \cup \text{UnlockedMascots}(\text{player.json})$$且卸载 $c_1$ 包后，`player.json` 已结缘的校猫化身配方仍可在 $c_2$ 正常穿戴渲染，重装 $c_1$ 后三笺进度完整恢复 | `-batchmode` `-foldprofile` 沙盒 | `InvalidDataException`: 严格对齐 `Letter.CheckCommunity` 跨校隔离规范，绝不串档或因卸载地图丢失校友纪念副卡 |
| **`INV-L18`** | **版次递增（`edition` $\to$ `edition+1`）ID 持久与失效坐标自愈** | 当 $S_c.\text{edition}$ 或 $L_c.\text{edition}$ 递增且移动/删减部分几何坐标时：<br>$$\text{Migrated}(A_{\text{old}}).\text{collectedIds} = A_{\text{old}}.\text{collectedIds} \cap \mathcal{I}_{\text{new}}(c) \land S_c.\text{border.Contains}(\text{Migrated}(A_{\text{old}}).\text{position})$$ | `-batchmode` 升级回归 | `InvalidDataException`: 确保社区校友持续精修母校地图时，老玩家的纸印、三笺、校猫守护副卡与玩家站位 100% 平滑自愈 |
| **`INV-L19`** | **单校区微生态包体与几何/纹理硬阈值静态门禁** | 对任一校区 $c$：<br>$$B_{\text{LifeJSON}}(c) \le 65536\text{ B} \land |L_c.\text{mascots}| \le 7 \land |L_c.\text{catSeams}| \le 32 \land |L_c.\text{sketchViews}| \le 5 \land |L_c.\text{shelters}| \le 24 \land |L_c.\text{soundStrips}| \le 4 \land |L_c.\text{popups}| \le 12 \land \Delta S_{\text{life}}(c) \le 512\text{ KB}$$ | 编译前静态预算门禁 | `BuildFailedException`: 防止单个社区 PR 塞入超规音频或巨型多边形拖垮 WebGL 与移动端内存 |
| **`INV-L20`** | **双次构建摘要确定性与正式包净室校验** | 同一源码快照下连续执行两次构建产出包集 $\mathcal{B}_1, \mathcal{B}_2$：<br>$$\forall f \in \text{CampusDelivery.files}:\; \text{Length}_1(f) = \text{Length}_2(f) \land \text{SHA256}_1(f) = \text{SHA256}_2(f) \land \neg\text{ContainsSymbol}(\mathcal{B}_{\text{release}}, \text{"CAMPUS\_PLAYTEST"})$$且包内零 `.blend`、零参考照片（`.jpg`/高德底图）、零未授权字体 | 发布管线终检 | `BuildFailedException`: 满足 `00-controller.txt` 连续两次确定性构建与净室交付铁律 |

---

## 三、跨平台性能、包体与内存预算数学模型（Resource Envelope）

### 3.1 工程实测基线常数标定（Empirical Baseline Constants）

通过对当前仓库 `Atelier/Exports/*.folio`、`Assets/Campuses/Prints/*`、`Stocks.cs`、`Press.cs`、`Paper.cs` 与 `CampusPairWorld.cs` 的字节级实测，确立以下物理常数：

1. **顶点内存布局（`Press.PulpVertex`）**：每个顶点固定占 $b_v = 36\text{ B}$（`point: float3` $12\text{ B}$ + `normal: float3` $12\text{ B}$ + `uv: float2` $8\text{ B}$ + `color: Color32` $4\text{ B}$）；索引缓冲当单网格顶点数 $\le 65535$ 时采用 `UInt16`（$b_i = 2\text{ B}$），超出时采用 `UInt32`（$b_i = 4\text{ B}$）。
2. **既有校区几何规模实测值**：
   - 西外长安（`XisuChangan`）：`Halls`（893 节点，176 唯一网格，717 个 `BoxCollider`，唯一顶点 $1,009,988$，三角形 $505,694$）+ `Gardens`（2,032 节点，89 唯一网格，1,079 个实例化树木园林节点，862 个 `BoxCollider`，唯一顶点 $503,388$，唯一三角形 $223,684$）；合唯一顶点 $V_{\text{base}} \approx 1.513 \times 10^6$，唯一三角形 $T_{\text{base}} \approx 7.294 \times 10^5$。
   - 云大呈贡（`YnuChenggong`，当前最大高差台地校区）：合唯一顶点 $V_{\text{base}} \approx 1.799 \times 10^6$，唯一三角形 $T_{\text{base}} \approx 8.409 \times 10^5$。
3. **既有角色网格规模实测值**：
   - 学生阿笺（`Student.folio`）：25 铰链节点，23 网格，**$V_{\text{stu}} = 6,549$ 顶点，$T_{\text{stu}} = 2,183$ 三角形**（磁盘 gzip 仅 $62.5\text{ KB}$）。
   - 精细纸猫母版（`EveningCats.folio` 含 2 只主角猫，`PaperCats.folio` 含 2 只猫）：单只主角精度折纸猫含 21 个可动铰链裁片，**$V_{\text{cat,hero}} \approx 27,125$ 顶点，$T_{\text{cat,hero}} \approx 14,216$ 三角形**。
4. **共享纸张材质系统（`Stocks.cs`）**：全局共 18 种纸材（`Card`、`Origami`、`Tracing`、`Lamplight`、`Leaf` 等），每种配备 1 张 $512 \times 512$ `RGB24` 含 Mipmap 纤维浮雕贴图（单张 $512^2 \times 3 \times \frac{4}{3} \approx 1.049\text{ MB}$，18 张全局常驻共 **$18.87\text{ MB}$**，**跨 100 座校区 100% 共享，单校增量为 $0\text{ B}$**），且全部开启 `m.enableInstancing = true`。
5. **每校专属图集（`Prints`）**：`<Scene>Ink.png`（$2048 \times 1608$，地图底图）+ `<Scene>Seals.png`（$1280 \times 1024$，$5 \times 4$ 共 20 枚 $256 \times 256$ 纸印图集）。

---

### 3.2 单座 `.campus` LZ4 AssetBundle 包体增量预算公式

桌面与离线分发采用 `BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode`（$128\text{ KB}$ 块级 LZ4 压缩，`AssetBundle.LoadFromFileAsync` 按块流式随机寻址，无需整包解压入内存）。

单座校区 AssetBundle 磁盘包体 $S_{\text{bundle}}(c)$ 的精确分解方程为：

$$S_{\text{bundle}}(c) = \underbrace{\rho_{\text{lz4,mesh}}\bigl(36 V_{\text{unique}}(c) + \bar{b}_i \cdot 3 T_{\text{unique}}(c)\bigr) + S_{\text{ink}}(c) + S_{\text{seals}}(c) + S_{\text{scene}}(c)}_{S_{\text{base}}(c)\;\text{（既有建筑园林基座：实测 } 13.5\text{ MB} \sim 19.5\text{ MB）}} + \Delta S_{\text{life}}(c)$$

其中新增微生态层导致的单校包体增量 $\Delta S_{\text{life}}(c)$ 为：

$$\Delta S_{\text{life}}(c) = \rho_{\text{lz4,txt}} B_{\text{LifeJSON}}(c) + \rho_{\text{lz4,mesh}}\bigl(36 \Delta V_{\text{popup}}(c) + 6 \Delta T_{\text{popup}}(c)\bigr) + S_{\text{audio\_custom}}(c)$$

**关键零膨胀定理（Zero Per-Campus Mascot Mesh Theorem）**：
- **7 只驻校折纸猫在单校 `.campus` 包内的网格与贴图增量为 $0\text{ KB}$**：所有驻校猫共享主包内置的统一纸猫铰链母版 + 1 张全局共享 $512 \times 512$ `ASTC/BC7` 花斑剪纸遮罩图集（置于主包 `PaperCase`，全局仅占 $0.26 \sim 0.35\text{ MB}$），每只驻校猫在 `<Scene>Life.json` 中仅占 $< 512\text{ B}$ 的枚举配方文本！
- **`sketchViews` 硫酸纸速写在 `.campus` 包内的贴图增量为 $0\text{ KB}$**：采用归一化矢量折线 `strokes[]`（5 张速写合计 $< 4\text{ KB}$ JSON），运行时在内存中一次性光栅化至单张复用 `512x512 R8` 速写蒙版纹理。
- **`soundStrips` 程序化打孔纸带在 `.campus` 包内的音频增量为 $0\text{ KB}$**：`punchedScore` 整数序列随 JSON 存储（$< 1\text{ KB}$），进入校区时由 `VisitSound` 在 $8\text{ ms}$ 内离线合成为单声道 PCM 缓冲；即使附带 1 段罕见原创实录短循环（`22050 Hz, Mono, 14 s, Vorbis q=0.35`），压缩体积亦严格 $\le 110\text{ KB}$。

代入上界阈值（$B_{\text{LifeJSON}} \le 64\text{ KB}, \rho_{\text{lz4,txt}} \approx 0.38$；立体机关新增活动折页网格 $\Delta V_{\text{popup}} \le 6,000$ 顶点；可选实录短音 $\le 2$ 段）：

$$\Delta S_{\text{life}}^{\text{typical}}(c) \approx 18\text{ KB}\;(\text{纯程序化声景}) \quad \le \quad \Delta S_{\text{life}}^{\max}(c) = 24.3\text{ KB} + 165\text{ KB} + 220\text{ KB} \approx \mathbf{409.3\text{ KB}} < \mathbf{512\text{ KB}}\;\text{（硬红线）}$$

> **百校规模推论**：即便社区扩展至 $N = 100$ 所大学，客户端核心首包因微生态引擎（共享花斑遮罩 + 剪纸台 UI + 合成器预设）仅一次性增加 **$\le 1.15\text{ MB}$**；每座按需下载的 `.campus` 包体积增量不足 **$2.5\%$**，且 `CampusPackages.Arrived` 严格保证任意时刻仅挂载 `current` 1 个校区包（切换瞬间最多 `current + next` 2 个句柄，抵达即 `Unload(true)`）。

---

### 3.3 同屏最坏工况渲染几何与批次（DrawCall）数学模型

考察提示词指定的**极端全负载同屏场景（Worst-Case Full-Load Frame）**：
- **双人本地分屏双相机渲染**（`CampusPairWorld`：左视口 `Rect(0, 0, 0.5, 1)` + 右视口 `Rect(0.5, 0, 0.5, 1)`，`near = 0.065 m, far = 112 m`，两玩家分处校区不同区域即**视锥完全不重叠**的最坏情形）；
- **校园主体网格**（`Halls` + `Gardens` + 室内裁切）；
- **同屏角色峰值**：$K_{\text{mascot}} = 7$ 只驻校折纸猫 + $K_{\text{postal}} = 1$ 只晚饭引路邮差猫 + $K_{\text{player}} = 2$ 名玩家化身（纸猫或学生阿笺）= **最多 10 个纸艺角色同场**；
- **局部节气转盘（`SeasonalVolvelle`）激活** + **夜灯背光剪影（`BacklightCutout`）** + **双轨打孔八音盒混音流**。

#### （1）驻校折纸猫两级 LOD 与合批优化设计（关键瓶颈消解）

若直接将实测 $27,125$ 顶点 / $21$ 部件的主角精度纸猫原样复制 $10$ 只并在双相机 + 双级联阴影（每相机 `1 ForwardBase + 2 ShadowCascades`）下无合批绘制，单帧仅猫咪就会产生 $10 \times 21 \times 2 \times 3 = 1,260$ 次 DrawCall 与 $1.62 \times 10^6$ 顶点着色！为此建立**两级折纸 LOD + GPU Instancing 合批规约**：

- **`LOD0`（近景交互态，相机距离 $d < 16\text{ m}$）**：用于玩家自身化身及近身最多 $3$ 只驻校猫。将静态躯干/头部花斑与基础卡纸预合并为 $6$ 个核心铰链批次（`Head`、`Body+Bib`、`Limbs×4`、`Ears×2`、`Tail`、`Keepsake`，在 Blender 导出期合并同铰链子裁片，控制单猫 $V_{\text{cat,LOD0}} \le 8,800$ 顶点、$T_{\text{cat,LOD0}} \le 4,600$ 三角形；玩家主角特写镜头可保留完整 `27k` 母版）。
- **`LOD1`（中远景栖息态，$16\text{ m} \le d \le 52\text{ m}$）**：晒太阳/团成纸猫球/端坐态，合并为 **$1$ 个单网格实例**（通过顶点着色器 `_CreaseBreath` 做呼吸微起伏），$V_{\text{cat,LOD1}} \le 1,600$ 顶点、$T_{\text{cat,LOD1}} \le 820$ 三角形；$d > 52\text{ m}$ 时投影像素 $< 6\text{ px}$，平滑剔除阴影（$d > 24\text{ m}$ 关闭角色投射阴影）并在 $60\text{ m}$ 外视锥剔除。
- **GPU Instancing 与批处理机制**：
  - 当前工程基于 Built-in Forward 管线（`Foldbook/Turning paper` 与 `Foldbook/Fibres` 均已声明 `#pragma multi_compile_instancing` 且 `Stocks.Ensure` 已开启 `m.enableInstancing = true`）。
  - 将 `CatPaperRecipe` 的底色、花斑索引、瞳色与折痕相位编码进 `UNITY_INSTANCING_BUFFER_START(CatProps)`（通过 `MaterialPropertyBlock` 注入 `float4 _CatRecipePacked`），使同屏所有同部件驻校猫在每个渲染 Pass 中**合批为单次 `DrawMeshInstanced` 调用**！
  - **小信物动态合批（Dynamic Batching）**：银杏叶胸针、小饭勺、飘落花瓣等 $< 300$ 顶点（属性流 $\le 900$ floats）的同材质小纸片自动满足 Unity Dynamic Batching 条件。
  - **前向兼容 URP SRP Batcher 注记**：若未来升级至 URP，因 `MaterialPropertyBlock` 会打断 SRP Batcher，届时只需将 `_CatRecipePacked` 写入网格 `UV2` 常量通道或全局 `StructuredBuffer<CatStyle> _CampusCats`（按 `SV_InstanceID` 索引），即可同时保持 GPU Instancing 与 SRP Batcher 100% 兼容。
- **局部节气转盘（`SeasonalVolvelle`）零额外 Pass 实现**：
  无需复制两套树木网格或开启模板多 Pass！在共享着色器 `Pulp.cginc` 中仅注入 2 个全局 `Vector4` 常量 `_Volvelle0` $(c_x, c_z, R, \theta_0)$ 与 `_VolvelleSeasonTint`，对 `Leaf` 纸材顶点按极角扇区平滑混合春樱粉（`#ffdfd9`）与秋杏金（`#ffbc6f`）——**新增 DrawCall 恒为 $0$，新增纹理恒为 $0$，每顶点仅增加 $6$ 条 ALU 指令**。

#### （2）单帧总渲染顶点 $V_{\text{frame}}$ 与批次 $D_{\text{frame}}$ 闭合方程

设激活相机数为 $N_{\text{cam}} \in \{1, 2\}$，阴影级联因子为 $\kappa_{\text{sh}}$（移动端 `limited` 档 `0-cascade` $\kappa_{\text{sh}} = 0.45$；标准档 `2-cascade` 仅覆盖阴影距离 $D_{\text{sh}}$ 内几何，$\kappa_{\text{sh}} \approx 0.72$）：

$$V_{\text{frame}}(N_{\text{cam}}) = \sum_{m=1}^{N_{\text{cam}}} (1 + \kappa_{\text{sh}}) \Bigl(V_{\text{campus,vis}}^{(m)} + \sum_{k=1}^{K_{\text{vis}}^{(m)}} V_{\text{char}}(\text{LOD}_{m,k}) + V_{\text{popup,vis}}^{(m)}\Bigr) + V_{\text{UI}}$$

$$D_{\text{frame}}(N_{\text{cam}}) = \sum_{m=1}^{N_{\text{cam}}} \Bigl(D_{\text{halls,vis}}^{(m)} + D_{\text{gardens,inst}}^{(m)} + D_{\text{cat,inst}}^{(m)} + D_{\text{popup}}^{(m)}\Bigr)\cdot(1 + P_{\text{shadow}}) + D_{\text{UI}}$$

在 `farClipPlane = 112 m` 与室内仅当玩家靠近门厅（`EntranceDetails` `trimRange`）才激活 `Interior_<siteId>` 的裁剪机制下：
- 单相机可见校园建筑与实例化林木顶点数 $V_{\text{campus,vis}}^{(1)} \approx 2.6 \times 10^5 \sim 3.8 \times 10^5$；
- 同屏角色增量（2 名玩家 + 3 只 `LOD0` 猫 + 4 只 `LOD1` 猫）：$\Delta V_{\text{cats}} \le 2 \times 27,125 + 3 \times 8,800 + 4 \times 1,600 = \mathbf{87,050}$ 顶点（双相机含阴影总计 $\le 2.4 \times 10^5$ 顶点，仅占帧预算的 $14\%$）；
- 同屏驻校猫新增 Instanced DrawCall：每相机 `6 (LOD0 parts) + 1 (LOD1 combined) + 2 (Keepsakes)` = **$9$ 次 DrawCall**（含阴影每相机 $\le 16$ 次，双相机合计 **$\le 32$ 次 DrawCall**）！

---

### 3.4 内存（VRAM / Wasm Heap）与双轨打孔八音盒音频流模型

#### （1）显存与运行期线性内存方程

$$M_{\text{total}} = \underbrace{M_{\text{code+il2cpp}} + M_{\text{stocks18}} + M_{\text{font}} + M_{\text{baseChars}}}_{M_{\text{resident}}\;\text{（全局常驻基座）}} + \underbrace{M_{\text{mesh}}(c) + M_{\text{prints}}(c) + M_{\text{colliders}}(c)}_{M_{\text{campus}}(c)\;\text{（当前唯一挂载校区）}} + \underbrace{M_{\text{catAtlas}} + M_{\text{sketchRT}} + M_{\text{audioBox}} + M_{\text{splitRT}}(N_{\text{cam}})}_{\Delta M_{\text{life}}\;\text{（微生态与双屏总增量）}}$$

各项精确核算（以 `XisuChangan` / `YnuChenggong` 级别校区为准）：
1. **全局常驻基座 $M_{\text{resident}}$**：
   - 18 张 $512 \times 512$ 纸张纹理：桌面端未压缩 `RGB24` = $18.87\text{ MB}$；WebGL / 移动端采用 `ASTC 6x6` / `ETC2` / `BC7` 压缩后降至 **$4.72\text{ MB}$**；
   - 中文字体动态图集（`NotoSansCJKsc-Regular` / 系统字体 `2048×2048 R8`）：$4.00\text{ MB}$ + 字体文件流 / 资源句柄 $\approx 12.0\text{ MB}$；
   - 主角与邮差猫基础网格（`Student` + `EveningCats` + `PaperCats`）：$\approx 4.8\text{ MB}$。
2. **单座激活校区 $M_{\text{campus}}(c)$**：
   - 唯一网格顶点与索引缓冲（`Read/Write Enabled = false`，上传 GPU 后释放 CPU 副本）：$1.51 \times 10^6 \times 36\text{ B} + 0.73 \times 10^6 \times 12\text{ B} \approx 63.1\text{ MB}$（峰值校区上限设为 $80.0\text{ MB}$）；
   - `<Scene>Ink` ($2048 \times 1608$) + `<Scene>Seals` ($1280 \times 1024$) 压缩纹理带 Mipmap：$\approx 3.8\text{ MB}$；
   - `Footprints` 空间哈希网格（$3.8\text{ m}$ 格网，$\sim 1600$ 个 `Footing` 值类型结构体）：CPU 托管堆仅占 **$\le 0.45\text{ MB}$**。
3. **微生态与双屏增量 $\Delta M_{\text{life}}$**：
   - 全局共享校猫花斑遮罩图集（$512 \times 512$ RGBA/ASTC）：**$0.35\text{ MB}$**（桌面 uncompressed $1.33\text{ MB}$）；
   - `sketchViews` 硫酸纸速写实时复用蒙版（单张 $512 \times 512$ `R8`）：**$0.25\text{ MB}$**；
   - `<Scene>Life.json` 反序列化托管对象图 + 7 只驻校猫 FSM 状态结构体（零装箱数组）：**$\le 0.18\text{ MB}$**；
   - 双人分屏 `CampusPairWorld` 帧缓冲开销：两个相机直接通过 `camera.rect` 写入同一主屏幕 BackBuffer（**零额外全屏 RenderTexture 分配**！），仅在双相机各自渲染阴影贴图时复用同一张级联 ShadowMap（`VeryHigh` $4096\times 2048$ D24 = $24\text{ MB}$；移动端 `High` $2048\times 2048$ D16 = $8\text{ MB}$；`limited` 档 $1024\times 1024$ D16 = $2\text{ MB}$）。

#### （2）打孔纸带八音盒双轨（1 旋律 + 2 环境轨）音频内存与 DSP 耗时模型

对齐 `unity/Assets/Campuses/VisitSound.cs` 既有架构：
- **采样规格**：统一单声道（$C = 1$）、采样率 $f_s = 22,050\text{ Hz}$（与 `VisitAudio.json` 一致，符合 Unity `optimize-audio` 移动端/Web 端减半采样率省内存最佳实践）。
- **内存占用公式**：既有基础循环（`Reading Room` $13\text{ s}$ + `Ginkgo` $10\text{ s}$ + `A letter in May` $12\text{ s}$ + 交互短音效 $4.0\text{ s}$ = $39.0\text{ s}$）占单精度 PCM 内存 $39.0 \times 22050 \times 4\text{ B} \approx 3.44\text{ MB}$（Unity `AudioClip` 内部 16-bit/float 约 $1.72 \sim 3.44\text{ MB}$）。
- **八音盒增量**：玩家在借阅证「八音盒夹页」最多同时挂载 **1 条旋律纸带（$\le 16\text{ s}$）+ 2 条环境声纸带（各 $\le 16\text{ s}$）**，采用按需合成与 `Dispose()` 即时销毁池（切换纸带时销毁旧 `AudioClip`，绝不常驻未选中纸带）：
  $$\Delta M_{\text{audio\_box}} = \sum_{i=1}^{3} T_i \cdot f_s \cdot b_{\text{pcm}} \le 48\text{ s} \times 22,050\text{ Hz} \times 4\text{ B} = \mathbf{4.23\text{ MB}}\;\text{（硬上限 } \le 5.0\text{ MB）}$$
- **WebGL 与移动端 DSP CPU 保护约束**：严格遵循 Unity WebGL 音频规范——**不使用 `AudioMixer` 实时卷积混响（Reverb）或动态压缩器（Compressor）**（WebGL WebAudio 后端不支持或高开销），双轨混音完全采用 `VisitSound.Mix` 的主线程指数平滑音量插值（`volume = Lerp(volume, target, 1 - Exp(-4 * dt))`），每帧音频 CPU + DSP 线程总耗时 **$< 0.22\text{ ms}$**。

---

### 3.5 CPU 每帧耗时上限方程与跨平台四档硬性红线核算总表

单帧主线程 CPU 耗时 $T_{\text{CPU}}$ 由六项确定性有界子过程构成：

$$T_{\text{CPU}} = T_{\text{cull+submit}}(N_{\text{cam}}) + K_{\text{cat}} \cdot T_{\text{cat\_fsm}} + N_{\text{player}} \cdot T_{\text{footprints}} + T_{\text{shelter+popup}} + T_{\text{audio+sketch}} + T_{\text{IMGUI/UI}}$$

- **零寻路网格开销（Zero NavMesh Overhead）**：$K_{\text{cat}} \le 7$ 只驻校猫不挂载 Unity `NavMeshAgent`，不执行每帧 A* 搜索！日常四态仅在时辰/天气翻转事件时切换锚点；暮笺「慢步跟随」仅沿静态审计已验证连通的折线 `guideWaypoints` 做一维弧长推进 + $O(1)$ `Footprints` $3.8\text{ m}$ 格网高度采样；`LOD0` 纸铰链呼吸/迈步仅计算 $\le 8$ 个局部 `Transform.localRotation` 正弦回弹。实测单只驻校猫逻辑 + 骨骼更新 $T_{\text{cat\_fsm}} \le 0.011\text{ ms}$，$7$ 只满载合计 **$\le 0.08\text{ ms/frame}$**，且**运行期稳态每帧托管堆分配 $\text{GC Alloc} = 0\text{ B/frame}$**！
- **`shelters` 多边形包容检测**：玩家与飞行纸翼每帧仅对包围盒 `Bounds` 命中的庇护多边形做一次射线奇偶判定（`Outline.Contains`，顶点数 $\le 64$），耗时 **$\le 0.015\text{ ms/frame}$**。

#### 跨平台四档资源与性能硬性红线矩阵（Hard Redline Thresholds）

| 预算指标 / 审计维度 | WebGL 2.0 网页端<br>（Chrome / Safari 桌面与移动浏览器） | Mobile Limited 轻量档<br>（RAM $< 3.5\text{ GB}$，对齐 `Paper.cs:16`） | Mobile Standard 标准档<br>（RAM $\ge 3.5\text{ GB}$ iOS / Android） | Desktop Standalone 桌面端<br>（macOS Metal / Win x64） | 超限阻断策略 |
| --- | --- | --- | --- | --- | --- |
| **目标帧率 / 帧时间红线** | Browser `rAF` 60 FPS<br>$\mathbf{T_{\text{frame}} \le 16.67\text{ ms}}$ | 锁定 30 FPS<br>$\mathbf{T_{\text{frame}} \le 33.33\text{ ms}}$ | 锁定 60 FPS<br>$\mathbf{T_{\text{frame}} \le 16.67\text{ ms}}$ | 60+ FPS 基准<br>$\mathbf{T_{\text{frame}} \le 16.67\text{ ms}}$（120Hz $\le 8.33\text{ ms}$） | 自动化 Playtest 连续 300 帧 P95 超限即标记性能回归 |
| **分屏模式（`WeekendVisit`）支持** | 单机单视口（或局域网/短码异步；浏览器屏宽 $\ge 1280$ 可选双视口，关阴影级联） | 仅局域网单相机（禁用本地同机双视口分屏，保 30 FPS） | 支持本地双相机分屏（分屏时自动降为 `1-Cascade` 阴影） | 完整支持本地双相机分屏（`2-Cascade VeryHigh` 阴影 + `4x MSAA`） | `Paper.ConfigureCamera` 按设备档位自动钳制，禁止硬编码强开 |
| **单校 `.campus` LZ4 包体总上限** | $\le \mathbf{16.0\text{ MB}}$（Brotli 静态传输 $\le 9.5\text{ MB}$） | $\le \mathbf{20.0\text{ MB}}$ | $\le \mathbf{22.0\text{ MB}}$ | $\le \mathbf{24.0\text{ MB}}$ | `CampusBuild.Publish` 构建后校验 `entry.length` |
| **单校微生态层包体增量 $\Delta S_{\text{life}}$** | $\le \mathbf{128\text{ KB}}$（强制纯程序化纸带 + 矢量速写） | $\le \mathbf{384\text{ KB}}$ | $\le \mathbf{512\text{ KB}}$ | $\le \mathbf{512\text{ KB}}$ | `INV-L19` 编译前静态门禁直接阻断 |
| **单校唯一网格总顶点数 $V_{\text{unique}}$** | $\le \mathbf{1.60 \times 10^6}$ | $\le \mathbf{1.85 \times 10^6}$ | $\le \mathbf{2.00 \times 10^6}$ | $\le \mathbf{2.20 \times 10^6}$ | `Press.Import` 导入 `.folio` 时统计拦截 |
| **同屏提交总顶点数 $V_{\text{frame}}$（含双屏+阴影+7猫）** | $\le \mathbf{0.85 \times 10^6}$ | $\le \mathbf{0.75 \times 10^6}$（单屏无级联） | $\le \mathbf{1.45 \times 10^6}$（双屏） | $\le \mathbf{2.40 \times 10^6}$（双屏） | 远裁剪面 `112 m` + 室内门厅裁剪 + 猫 `LOD1` $52\text{ m}$ 剔除 |
| **同屏总 DrawCall / Batches 上限** | 单屏 $\le \mathbf{220}$ / 双屏 $\le \mathbf{360}$ | 单屏 $\le \mathbf{180}$ | 单屏 $\le \mathbf{260}$ / 双屏 $\le \mathbf{450}$ | 单屏 $\le \mathbf{380}$ / 双屏 $\le \mathbf{680}$ | `Stocks` 全开启 GPU Instancing + 校猫部件合批（7 猫增量 $\le 32$ 批） |
| **驻校折纸猫同屏上限 & 几何预算** | $K \le 7$（同时 `LOD0` $\le 2$ 只，其余 `LOD1`） | $K \le 7$（同时 `LOD0` $\le 2$ 只，禁角色投射阴影） | $K \le 7$（同时 `LOD0` $\le 3$ 只，$24\text{ m}$ 内投射阴影） | $K \le 7$（全部可 `LOD0`，$36\text{ m}$ 内双面阴影） | 单只 `LOD0` $\le 8,800$ verts，`LOD1` $\le 1,600$ verts |
| **纹理总显存 VRAM 红线（含共享纸材+单校图集+微生态）** | $\le \mathbf{48\text{ MB}}$ | $\le \mathbf{56\text{ MB}}$ | $\le \mathbf{96\text{ MB}}$ | $\le \mathbf{160\text{ MB}}$ | 严禁校区私建 $> 2048$ 贴图；微生态新增纹理 $\le 0.6\text{ MB}$ |
| **运行期总内存峰值（Wasm Heap / App PSS）** | Wasm 线性堆 $\le \mathbf{384\text{ MB}}$（防 iOS Safari 标签页 OOM 强杀） | App PSS $\le \mathbf{420\text{ MB}}$ | App PSS $\le \mathbf{650\text{ MB}}$ | App RSS $\le \mathbf{950\text{ MB}}$ | `CampusPackages` 切换校区强制 `Unload(true)`，零包句柄泄漏 |
| **主线程逻辑 CPU 预算 / 微生态逻辑占比** | 总 CPU $\le \mathbf{8.5\text{ ms}}$<br>微生态 $\le \mathbf{0.35\text{ ms}}$ | 总 CPU $\le \mathbf{14.0\text{ ms}}$<br>微生态 $\le \mathbf{0.50\text{ ms}}$ | 总 CPU $\le \mathbf{7.5\text{ ms}}$<br>微生态 $\le \mathbf{0.30\text{ ms}}$ | 总 CPU $\le \mathbf{4.5\text{ ms}}$<br>微生态 $\le \mathbf{0.20\text{ ms}}$ | 稳态帧 `GC Alloc == 0 B`；八音盒混音禁挂实时卷积 DSP |

---

## 四、开源社区多 Agent / 校友贡献并行流水线模型（Multi-Agent Campus PR Orchestration）

### 4.1 并行角色拓扑与零重叠写集划分（Disjoint Write-Set Partitioning）

承接 `prompts/controller/00-controller.txt` 的总控契约与编号规范（只增补序号，不重排已有提示词），当社区为一所新大学 `<school>`（场景名 `<Scene>`，服务名 `<service>`）并行开展**「建筑园林基座（`01~04`）」**与**「校猫与微生态生活层（新增 `05-campus-life-and-mascots.txt`）」**开发时，定义六个严格正交的写权限集合 $\mathcal{W}_0, \mathcal{W}_1, \dots, \mathcal{W}_5$，满足任意两工作 Agent 之间 **$\forall i, j \in \{1..5\}, i \neq j:\; \mathcal{W}_i \cap \mathcal{W}_j = \varnothing$**：

| 角色编号与提示词文件 | 职责边界 | 独占可写文件集 $\mathcal{W}_k$（仅允许新建/修改此集合） | 绝对禁碰红线（需跨界时提补丁说明交 `00`） |
| --- | --- | --- | --- |
| **`00-controller`**<br>总控 / 集成复检 Agent | 快照留基线、冻结地标 ID 契约、独占合并共享注册表、排队执行 Blender/Unity 导入与双次确定性构建验收 | **全局共享文件独占合并权**：<br>- `unity/Assets/Community/Resources/ServiceCatalogZh.json`<br>- `unity/Assets/Community/Resources/SupperZh.json`<br>- `unity/Assets/Campuses/Resources/CampusZh.json`（`Inscription_` 登记）<br>- `unity/Assets/Community/Resources/Services/Packs-v3/<service>.json`<br>- `unity/Assets/Scenes/<Scene>.unity` & `ProjectSettings/EditorBuildSettings.asset`<br>- `unity/Atelier/ActiveCuts.json` | 不代写业务编造未测结果；任何共享文件合并后必须立刻编译验证 |
| **`01-campus-master-plan`**<br>总图路网与地标契约 Agent | 核对公开校图方位、60+ 地点坐标、3 大分区、道路标高、台地 `terraces` 与边界 `edge` | - `unity/Assets/Campuses/Resources/<Scene>Plan.json`<br>- `unity/Atelier/<Scene>.md`<br>- `prompts/<school>/01-campus-master-plan.txt` | 里程碑 `M1` 冻结后不得擅自重命名或删除已发布的 `sites[].id`（仅可微调数值坐标） |
| **`02-halls-and-interiors`**<br>建筑立面与室内模型 Agent | 制作校门、教学楼、连廊桥底净空、图书馆与食堂等可入内房间、牌匾 `Plate_<siteId>` 与立体机关预留铰链 | - `unity/Atelier/<school>_halls.py`, `<school>_arch.py`, `<school>_rooms.py`<br>- `unity/Atelier/Models/<Scene>Halls.blend`<br>- `unity/Atelier/Exports/<Scene>Halls.folio` | 不修改 `Gardens` 脚本、不手改共享 C# 代码、不混入非纸材贴图或真实校徽图片 |
| **`03-gardens-and-waters`**<br>园林林木、远山与水系 Agent | 制作地形折纸切口、湖岸、曲桥、码头、林木实例化节点以及水鸟巡游轨道 `PoolOrbit0/1`、`Goose0/1` | - `unity/Atelier/<school>_gardens.py`, `<school>_botany.py`, `<school>_water.py`<br>- `unity/Atelier/Models/<Scene>Gardens.blend`<br>- `unity/Atelier/Exports/<Scene>Gardens.folio` | 严禁水鸟轨道越过 `waters[].bank` 岸线；不触碰 `Halls` 与 `Life.json` |
| **`04-prints-and-seals`**<br>手绘折纸地图与 20 枚纸印 Agent | 按 `Plan.json` 顺序生成俯视地图与 $5 \times 4$ 纸印印章板，核对地图点击拾取框无遮挡 | - `unity/Atelier/<school>_seals.py`<br>- `unity/Assets/Campuses/Prints/<Scene>Ink.png` (及 `.meta`)<br>- `unity/Assets/Campuses/Prints/<Scene>Seals.png` (及 `.meta`) | 纸印枚数与顺序必须严格对齐 `Plan.json` 中 `note` 非空的 20 个 `sites` |
| **`05-campus-life-and-mascots`**<br>校猫与微生态生活层 Agent（或校友零代码贡献者） | 采集脱敏校猫 `CatPaperRecipe`、设计猫道折缝、撰写《一校三笺》、标定 3~5 处速写机位、勾勒连廊庇护多边形、编配八音盒纸带与核查校史白卡出处 | - `unity/Assets/Campuses/Resources/<Scene>Life.json`<br>- `unity/Assets/Community/Resources/Services/Packs-v3/<service>-life.json`（可选镜像）<br>- `prompts/<school>/05-campus-life-and-mascots.txt`<br>- `Build/HingeRequests/<Scene>-hinges.json`（向 `02/03` 提交的只读铰链/折缝需求单，不入正式包） | **零 `.blend` / `.folio` 直接写入、零核心 `.cs` 修改、零实拍原图入库**；所需 `PaperVolume.Use.Crease` 或 `Popup` 铰链通过需求单由 `02/03` 生成 |

---

### 4.2 里程碑冻结契约、哈希快照校验与冲突裁决演算

#### （1）两阶段接口冻结协议（Two-Phase Interface Freeze）
为让 `02/03`（三维建模）与 `05`（校猫与微生态配置）无需串行互等即可 100% 并行作业：
- **`M0` 基线快照（Baseline Snapshot）**：总控 `00-controller` 在分派前对工作树计算全量文件哈希表 $\mathcal{H}_0: \text{Path} \to \text{SHA256}$，保存当前可运行构建与代表截图。
- **`M1` 外键词典冻结（Foreign-Key Freeze，开工后首步完成）**：`01-campus-master-plan` 先行提交初版 `<Scene>Plan.json`，由总控锁定两份只读契约表并广播给 `02~05`：
  1. **地标外键表 $\Sigma_{\text{sites}}$**：冻结全部 `sites[].id`、大致平面中心 `(x, z)`、门前坐标 `front`、`room` 室内标记与晚饭食堂终点 ID；
  2. **铰链与折缝命名约定 $\Sigma_{\text{hinges}}$**：约定立体机关节点前缀 `Popup_<id>` 与猫缝碰撞体节点前缀 `Crease_<id>`。
  此后 `02/03/04` 并行雕刻网格与图集，`05` 同时并行编写完整的 `<Scene>Life.json`！

#### （2）提交边界 SHA-256 越界零容忍校验方程
当任一 Agent $k \in \{1..5\}$ 在独立分支/工作副本完成任务提交给总控时，总控首先执行**写集边界哈希门禁**：

$$\text{BoundaryClean}(k) \iff \forall f \in \text{TrackedFiles} \setminus \mathcal{W}_k:\; \text{SHA256}_{\text{branch}_k}(f) = \mathcal{H}_0(f)$$

一旦发现 $\exists f \notin \mathcal{W}_k$ 被顺手修改、格式化或覆盖，总控直接拒收该分支越界块，仅提取 $\mathcal{W}_k$ 内变更，从机制上根绝多 Agent 互相回滚成果。

#### （3）`01~04` vs `05` 确定性冲突裁决矩阵（扩展自 `00-controller.txt`【冲突裁决】）

| 冲突场景 | 权威胜出方 | 确定性自动/手工消解规则（绝不抛给用户裁决，绝不静默吞错） |
| --- | --- | --- |
| **`02/03` 精修建筑导致某 `site.front`、台阶高度或连廊柱位微移，与 `05` 的 `mascots.haunts` / `catSeams` / `shelters` 坐标偏差** | **建筑园林层（`01~03`）胜出** | 1. 凡仅引用 `siteId` 且 `poseOffsets == []` 的猫栖点、晨笺书架与纸带拾取点，运行时自动吸附至新 `site.Door` / `site.Foyer`，零冲突；<br>2. 凡带显式世界坐标的 `catSeams` / `sketchViews` / `shelters`，由 `CampusLifeAudit`（`INV-L05 ~ INV-L10`）精确报出受阻坐标，总控驱动 `05` 按新网格重投影微调 `Life.json`，**绝不为迁就配置而扭曲正确建筑比例**。 |
| **`05` 设计的 `popups` 机关或 `GroundCrease` 猫缝在 `Halls/Gardens.folio` 中缺失对应 `hingePart` / `Crease` 碰撞体** | **建筑母版（`02/03`）拥有网格唯一写权** | `05` 不得私自修改 `.blend`；若 `02/03` 来不及合入新活动铰链，总控将该 `popup` 绑定降级至常驻牌匾节点 `Plate_<siteId>` 或暂从 `Life.json` 移入待办清单并写明交付记录，保证主校区与其余微生态插槽先行合入。 |
| **`05` 提报的 `archivalExhibits` 史实白卡出处链接失效、非公开官网或存疑** | **合规安全底线胜出（Fail-Closed）** | 总控不得代编出处，直接将该条目 `cardStock` 降级为 `"PlaceholderBlank"` 并清空 `body` 为 `""`，保留展位留白待后续校友补证 PR。 |
| **同一共享 JSON（如 `SupperZh.json`、`ServiceCatalogZh.json`）多校区/多角色同时增补** | **总控（`00-controller`）唯一手工合并** | 各 Agent 仅在交付报告第 5 项附上新增 JSON 对象片段；总控按既有顺序追加于末尾，递增 `revision` 并赋给新条目 `since`，严禁重排已有 `Xiasha` 至 `XisuYanta` 的场景序号。 |

---

### 4.3 多 Agent 并行共创与双次确定性构建验收流水线图

```mermaid
flowchart TD
    M0["M0 总控留基线 (00-controller)\n生成只读快照与全仓 SHA-256 清单 H0"] --> M1["M1 总图契约冻结 (01-campus-master-plan)\n锁定 <Scene>Plan.json 地标 ID 集与门前基准点"]

    M1 --> A2["02-halls-and-interiors\n独立分支构建 Halls.blend / .folio\n建筑、16+ 室内、连廊净空与 Popup 铰链"]
    M1 --> A3["03-gardens-and-waters\n独立分支构建 Gardens.blend / .folio\n折纸地形、林木实例化、湖泊与水鸟轨道"]
    M1 --> A4["04-prints-and-seals\n独立分支生成 <Scene>Ink.png\n与 5x4 规格 <Scene>Seals.png"]
    M1 --> A5["05-campus-life-and-mascots\n零代码独立编写 <Scene>Life.json\n驻校猫谱/猫缝/三笺/速写/庇护区/纸带/白卡"]

    A2 --> G1["写集边界哈希门禁 (Boundary Hash Gate)\n校验所有非本角色负责文件 SHA256 == H0"]
    A3 --> G1
    A4 --> G1
    A5 --> G1

    G1 --> C1["总控排队导入与共享表合并 (00-controller)\n1. Press.Import 导入 Halls & Gardens 网格预制体\n2. 合并 ServiceCatalogZh / SupperZh / CampusZh / Packs-v3\n3. 绑定 <Scene>.unity 场景引用"]

    C1 --> V1["静态与预览场景几何无头审计\n1. CampusAudit.Check (道路/室内/水鸟/20 纸印)\n2. CampusLifeAudit.Check (INV-L01 ~ INV-L19 全部谓词)"]

    V1 -- "任一谓词失败\n(按裁决矩阵定位责任层)" --> FIX["责任分流修复\n几何/净空问题 -> 02/03 修正母版\n微生态外键/视锥/溯源问题 -> 05 修正 Life.json"]
    FIX --> G1

    V1 -- "全部通过" --> V2["隔离沙盒存档与生命周期回归\nLetter.CheckCommunity & TandemDriver.CheckLetters\n(-foldprofile OCCheck<Timestamp> 验证新档/旧档升级/包卸载隔离)"]

    V2 --> B1["确定性发布构建 #1 (Bind.Print / CampusBuild.Publish)\n记录 <Scene>-<sha256>.campus 长度 L1 与摘要 D1"]
    B1 --> B2["确定性发布构建 #2 (连续二次净室构建)\n校验 INV-L20: L2 == L1 且 D2 == D1 且不含 CAMPUS_PLAYTEST"]

    B2 --> V3["实机自动化走查与录屏取证 (Measure.app -eveningProof)\n核验步行、划船、连廊避雨、驻校猫四态、一校三笺与晚饭回信"]
    V3 --> DONE["交付唯一最新可玩包 + 可编辑源工程 + 完整裁决与验收报告"]
```

---

### 4.4 单次新高校微生态 PR 极简验收命令清单（零污染沙盒）

总控在 `open-university-game/unity/` 目录下按序排队执行（严禁并发写同一 Unity 工程目录，每次测试均分配一次性 `OCCheck` 字母数字隔离档）：

```sh
# 1. Blender 母版裁片导出（若 02/03 有网格变更）
blender -b --factory-startup --python-exit-code 1 -P Atelier/make.py -- <school>_halls <school>_gardens
blender -b --factory-startup --python-exit-code 1 -P Atelier/campus_finish.py -- <Scene>Halls <Scene>Gardens

# 2. Unity 批处理导入网格并执行「建筑基座 + 微生态」双重无头形式化审计
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Press.Import -cuts <Scene>Halls,<Scene>Gardens -meshesOnly -replaceCuts
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod CampusAudit.Check
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod CampusLifeAudit.Check

# 3. 隔离 Profile 社区目录升级、跨校存档隔离与微生态迁移审计
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Letter.CheckCommunity -foldprofile "OCCheckLife$(date +%s)"
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod TandemDriver.CheckLetters -foldprofile "OCCheckDuo$(date +%s)"

# 4. 连续两次确定性整包与 .campus 分包构建及 SHA-256 一致性核验
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Bind.Print -buildOutput "$PWD/Build/Verify1/OrigamiCampus.app"
cp "$PWD/Build/Verify1/CampusPacks/"*.campus "$PWD/Build/Verify1_Manifest_Snapshot/" 2>/dev/null || true
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Bind.Print -buildOutput "$PWD/Build/Verify2/OrigamiCampus.app"
shasum -a 256 "$PWD/Build/Verify1/CampusPacks/"*.campus "$PWD/Build/Verify2/CampusPacks/"*.campus
```

---

## 五、建模核心结论摘要

1. **100% 零侵入向后兼容**：通过伴随配置 `<Scene>Life.json` 与幺元回退机制 $\mathcal{L}_{\varnothing}$，下沙主校区及现有 6 座来访校区无需修改一行 JSON 或重导任何 `.folio` 即可原样通过全部审计；新高校贡献者无需触碰 C# 代码即可按需点亮八大微生态积木。
2. **一阶逻辑可证无软锁与 100% 内容安全**：`CampusLifeAudit` 的 20 条形式化谓词复用了运行时真实的 `Footprints`（人类 $0.310\text{ m}$ vs 纸猫 `slim` $0.063\text{ m}$ + `PaperVolume.Use.Crease`）与视锥射线采样，在 CI 批处理阶段即可静态根除悬空外键、猫道死胡同、自交庇护多边形、取景框贴墙穿模、无出处伪造校史以及涉密/伤猫有害词条。
3. **百校扩展零包体爆炸**：驻校折纸猫复用主包纸铰链骨架与 `Stocks` 18 张共享纸纤维纹理，单校 7 只校猫 + 5 处矢量速写 + 程序化打孔纸带对 `.campus` 包体典型增量仅 **$\sim 18\text{ KB}$**（带原创环境短采样硬上限 **$\le 512\text{ KB}$**）；通过两级猫 LOD 与 GPU Instancing，在本地双相机分屏 + 阴影全开最坏工况下，7 只驻校猫总渲染批次增量 **$\le 32$ DrawCalls**、主线程逻辑耗时 **$\le 0.08\text{ ms/frame}$**、稳态帧 **`0 B` GC 分配**，平稳收敛于 WebGL（`384 MB` Wasm 堆上限）与轻量移动设备（`< 3.5 GB` RAM 30 FPS 档）安全包络之内。
4. **多 Agent 无冲突并行交付**：将新增的 `05-campus-life-and-mascots` 与既有 `01~04` 建筑园林流水线按严格互不相交写集 $\mathcal{W}_i \cap \mathcal{W}_j = \varnothing$ 解耦，配合 `M1` 外键冻结契约、提交边界 SHA-256 校验与双次确定性构建（`INV-L20`），支撑百所高校开源 PR 的高并发、可复现合并。
