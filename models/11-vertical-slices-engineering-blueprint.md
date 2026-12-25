# 《折纸高校 (Origami Campus)》五步垂直可玩切片工程落地总蓝图（`OC-MODEL-11`）

> **文档编号**：`OC-MODEL-11`（工程总控与切片交付蓝图）  
> **对标真实代码基线**：`dev` 分支 `84cb0d01` · Unity `6000.7.1f1` · Built-in `ForwardBase` 管线 · **5 所高校 · 12 座校区**（`ServiceCatalogZh.json` `schema: 3, revision: 10`：`Xiasha`, `Jiaogong`, `Tonglu`, `GdutDxc`, `YnuChenggong`, `ScutGzic`, `GdutLongdong`, `GdutJieyang`, `GdutDongfeng`, `YnuDonglu`, `XisuChangan`, `XisuYanta`，均已齐备 `SupperZh.json` 晚饭条目）  
> **上游权威理论依据**：[`01-cat-parametric-and-cv-model.md`](01-cat-parametric-and-cv-model.md) · [`02-popup-kinematics-and-shader-model.md`](02-popup-kinematics-and-shader-model.md) · [`03-narrative-dag-and-save-model.md`](03-narrative-dag-and-save-model.md) · [`04-coop-sync-and-camera-model.md`](04-coop-sync-and-camera-model.md) · [`05-zero-backend-codec-and-safety-model.md`](05-zero-backend-codec-and-safety-model.md) · [`06-campus-ecosystem-schema-and-audit-model.md`](06-campus-ecosystem-schema-and-audit-model.md) · [`07-cross-model-invariant-and-seam-audit.md`](07-cross-model-invariant-and-seam-audit.md)  
> **路径约定**：本文所有源码与资产路径均相对于游戏工程根目录 `open-university-game/`（例如 `unity/Assets/Community/LocalRecords.cs`、`unity/Atelier/evening_cats.py`）。

---

## 〇、工程落地铁律与真实代码基线勘察结论

在将 `brainstorm` 理论模型转译为可执行切片前，必须锁定从真实 `dev`（`84cb0d01`）源码勘察出的 **6 条架构铁律** 与 **4 处实机关键接缝**，确保每一刀切片均可独立编译、独立跑通无头验收、对既有 12 座校区零破坏：

### 0.1 不可违背的六条工程铁律
1. **源码纯英文标识符与英文注释**：所有新增与修改的 C#、Python、HLSL 文件中的类型、成员、参数与注释统一使用英文；所有玩家可见中文文案一律收拢至 `unity/Assets/.../Resources/*Zh.json`，严禁在 C# 逻辑层硬编码文案或校区坐标。
2. **IMGUI 严格读写分离**：严格沿袭 `CampusDesk.cs`（`if (Event.current.type != EventType.Repaint) return;`）与 `ServicePicker.cs`（`Input(ExploreJournal ui, Keyboard k)` vs `Draw(ExploreJournal ui, ...)`）范式——`OnGUI()` 只做纯渲染绘制，一切状态迁移、键鼠输入、CV 像素提取、短码编解码、磁盘读写均在 `Update()` 或专用无状态服务类中执行。
3. **双探索宿主对称挂载**：当前工程存在两套探索控制器——`ExploreMode`（`unity/Assets/Exploration/ExploreMode.cs`，专服务主线场景 `Xiasha`）与 `CampusVisit`（`unity/Assets/Campuses/CampusVisit.cs`，统一服务其余 11 座来访校区），二者共享 `ITravelTrail`、`ExploreWalker`、`ExploreVoyage`、`CampusSupper`、`Wardrobe`、`ExploreJournal`。凡属全 12 校通用的切片能力，一律抽离至 `Assets/Community/` 或 `Assets/Campuses/` 无场景耦合服务类，并以最小增量同时接入 `CampusVisit` 与 `ExploreMode`。
4. **既有 12 校区零字节回归（`THM-10`）**：`<Scene>Life.json` 采用可选伴随文件设计，缺省退化为空数组幺元 $\mathcal{L}_{\varnothing}$；`PlayerProfile.version` 保持 `1`、`Figure` 枚举保持 `0..4` 兼容。
5. **五域正交存档与跨校绝对隔离（`THM-06`）**：严格遵守 `LocalRecords.cs` 的 `User/`、`Settings/`、`Services/`、`Imported/`、`Maps/<Mode>/<schoolId>/<campusId>/` 五域划分，所有自动化验收强制绑定全新未使用的 `-foldprofile OCCheck*` 沙盒目录。
6. **正式构建净室门禁（`INV-L20`）**：每次切片合入前必须通过对应无头验收、`CampusAudit.Check`、`Letter.CheckCommunity`、`TandemDriver.CheckLetters`，且正式包 `Bind.Print` 严禁包含 `CAMPUS_PLAYTEST` 宏，连续两次构建的 `CampusDelivery.json` 摘要严格一致。

### 0.2 真实代码基线中识别出的四处隐蔽接缝（实机防踩坑清单）

| 实机接缝位置 | 现有源码约束（真实行号级发现） | 若直接硬改引发的回归风险 | 本蓝图采用的零破坏工程解法 |
| :--- | :--- | :--- | :--- |
| **`unity/Assets/Community/CampusServices.cs` 第 135 行** | `(s.scene != "Xiasha" && Array.Exists(s.modes, m => m != "Explore"))` 直接抛出 `InvalidDataException`；且 `CommunityAudit.cs` 对 11 座来访校区逐一断言 `!Allows(CampusMode.Duo)` | 若直接在 `ServiceCatalogZh.json` 给 11 校塞入 `"Duo"`，不仅 `Parse()` 拒收，还会立刻击穿 `Letter.CheckCommunity` 中 8 处来访校回归断言 | **VS-02** 在 `CampusMode` 新增枚举值 `DuoVisit` 作为全 12 校自动派生的零代码串门能力（不改动 `Service.Allows(CampusMode.Duo)`）；**VS-05** 引入白名单 `DuoStoryScenes`（`Xiasha`, `YnuChenggong`）放行专卷 `"Duo"` 并同步扩展 `CheckChenggong` |
| **`unity/Assets/Community/PlayerProfile.cs` 第 8, 33, 49 行** | `Figure` 为 `0..4`，`Look` 仅打包 `(model << 3) \| (equipped & 7)`（0..39），`Load()` 严格校验 `version == 1 && Enum.IsDefined(typeof(Figure), data.model)` | 新增 `Figure.CustomCat` 会导致旧 `TandemDriver.Validate`、`TandemBook.looks`（定长 6）与 `CommunityAudit` 越界崩毁 | **VS-01** 保持 `version = 1` 与 `Figure` 枚举冻结不变，仅在 `PlayerProfile` 追加向后兼容可选字段 `public string customCatFrame = ""`，并保留原 3 参 `Save(name, figure, outfit)` 签名 |
| **`unity/Assets/FrontCover.cs` 第 47-53 行 & `EveningProof.cs` 第 258, 309 行** | `EveningProof` 的 `Journey()` 与 `Duo()` 自动化脚本依赖封面按 `Key.Digit2` 直进 `Xiasha` 的 `CoverPage.Duo`，再按 `Enter` / `Down+Enter` 进入《末班车前》或《灯火来信》 | 若改动 `Key.Digit2` 的首屏菜单或改变选项 0/1 顺位，既有端到端测试 `EveningProof` 将全部超时失败 | **VS-02** 保留 `CoverPage.Duo` 第 `0/1/2` 项顺序不动，在第 `3` 项追加「周末串门 · 12 校任选」（打开 `ServicePicker(CampusMode.DuoVisit)`），并在 `CampusVisit` / `ExploreMode` 暂停页提供「邀请好友来本校串门」入口 |
| **`unity/Assets/Tandem/CampusPairWorld.cs` 第 39, 174 行** | `CampusPairWorld` 强依赖 `Letter.ExploreStage`（绑定 `Xiasha` 的 `CampusAtlas`），且合屏采用硬切 `camera.rect = new Rect(0, 0, Sharing ? 1 : .5f, 1)` | 无法直接挂载在 11 座 `CampusVisit` 场景中，且硬切在快门自拍时出现双屏长宽比瞬跳与控制方向反转 | **VS-02** 抽出轻量接口 `IPairStageHost` 统一封装 `Letter.ExploreStage` 与 `CampusVisit` 舞台，并以 `CampusPairCamera` 实现 `MODEL-04` $C^1$ 对称滑动视口与球臂流形插值 |

---

## 一、五切片全局架构依赖 DAG

五个垂直切片按**「核心引爆与数据基座（VS-01）→ 通用双人与明信片载体（VS-02）→ 单人轻叙事与跨校票根（VS-03）→ 零后端异步生态与桌面陪伴（VS-04）→ 立体书深物理与第二卷实景双人主线（VS-05）」**严格拓扑分层。任意完成至第 $k$ 步即可切出一个独立可发布、可验收、零死码的完整里程碑版本。

```mermaid
flowchart TB
    BASE["dev 84cb0d01 基线\n5 所高校 · 12 校区 · LocalRecords 五域\nCampusVisit + ExploreMode + TandemDriver + Bind.Print"]

    subgraph VS01["VS-01 · 折纸校猫剪纸台 + 离线 CV + OC-CAT-v1 + 12 校驻校猫"]
        S1A["Atelier/cat_atelier_parts.py\n6 铰链预烘池 + TNR 剪耳 + 麒麟尾 + LOD0/LOD1"]
        S1B["Community: CatRecipe + CatCodec (160b RS+CRC)\nCatPhotoExtractor (纯内存 256x256) + CatRoster"]
        S1C["Campuses: CampusLifeSheet (幺元 L_empty)\nCampusMascots (<=7官+2自) + CatAtelierPage"]
        S1D["Campuses (#if UNITY_EDITOR): CampusLifeAudit 基座\nINV-L01/02/03/05/14/16/17/19"]
    end

    subgraph VS02["VS-02 · 全 12 校零代码双人 周末串门 + C1 合屏相机 + 明信片"]
        S2A["Tandem: IPairStageHost + WeekendVisitSession\nSplitMix64 三心愿合成 + 双桨共振 + Hand/4 & Folio/4"]
        S2B["Tandem: CampusPairCamera\nC1 对称滑动视口 + 球臂插值 + Hor+ SafeArea"]
        S2C["Community: OpmCarrier (8x24 RS24-17) + PostcardPrinter\n1600x1000 PNG 导出与扫描"]
    end

    subgraph VS03["VS-03 · 全 12 校 一校三笺 + 弹出立体书签 + 跨校列车票根"]
        S3A["Campuses: CampusThreeSlips\n晨笺观察锥 + 暮笺慢步跟猫 + 零改复用 CampusSupper"]
        S3B["Community: PopupBookmarkShelf + TicketStubLedger\n绑定 CampusServices.Arrive 铸造 User/tickets.json"]
        S3C["Campuses (#if UNITY_EDITOR): CampusLifeAudit 扩展 INV-L04/L11"]
    end

    subgraph VS04["VS-04 · 零后端 活字纸鹤传书 + 八音盒 + 岁月重影 取景框"]
        S4A["Community: CranePostCodec (120b) + CraneInboxStore\nCraneProjection (L0~L5 优雅降级) + CranePostPage"]
        S4B["Campuses: MusicBoxSynthesizer + SoundStripRack\n22.05kHz Mono + 3 槽 LRU 4.23 MB 音频池"]
        S4C["Campuses: SketchViewfinder\n纯矢量笔触 R8 光栅化 + 取景对齐"]
        S4D["Campuses (#if UNITY_EDITOR): CampusLifeAudit 扩展 INV-L09/L10/L15"]
    end

    subgraph VS05["VS-05 · 立体书核心物理动词 + 第二卷云大呈贡 把星星拍进去"]
        S5A["Resources: Pulp.cginc / TurnPaper.cginc\n零新增 Pass: 节气转盘 SDF + 背光透射 + 微潮水渍"]
        S5B["Campuses/Exploration: PaperMoisture + PopupMechanismRuntime\n复合避雨场 ODE + 拉条/折坡/拓印 + Folio/4 同步"]
        S5C["Tandem: DuoVolumeSpec + EpistolarySemilattice\n云大呈贡四幕实景双人主线 + 跨城软继承半格"]
        S5D["Campuses (#if UNITY_EDITOR): CampusLifeAudit 终极闭环\nINV-L06/07/08/12/13/18/20"]
    end

    BASE --> S1A
    BASE --> S1B
    BASE --> S1C
    S1A --> S1C
    S1B --> S1C
    S1C --> S1D

    BASE --> S2A
    S1B --> S2C
    S2A --> S2B
    S2B --> S2C

    S1C --> S3A
    BASE --> S3B
    S3A --> S3B
    S3A --> S3C

    S1B --> S4A
    S2C --> S4A
    S1C --> S4B
    S1C --> S4C
    S4B --> S4D
    S4C --> S4D

    S1C --> S5A
    S5A --> S5B
    S2A --> S5B
    S2B --> S5C
    S2C --> S5C
    S3B --> S5C
    S5B --> S5C
    S5C --> S5D
```

> **并行度洞察**：在完成 **VS-01**（锁定 `CampusLifeSheet`、`CatCodec` 底层 Reed-Solomon/Base32 与 `CatRoster`）之后，**VS-02** 与 **VS-03** 写集几乎正交，可由两条并行开发线同步推进；**VS-04** 依赖 VS-02 的 `OpmCarrier` 与 VS-01 的 `ReedSolomonCodec`；**VS-05** 汇合全部基础能力，交付第二卷《把星星拍进去》与立体书深物理。

---

## 二、切片 `VS-01` · 折纸校猫剪纸台、离线照片折纸化、`OC-CAT-v1` 短码与 12 校区驻校猫守护副卡

### 2.1 切片目标与跨模型契约对齐
- **核心价值（一号引爆点）**：打通「校友实拍校猫 → 纯内存离线折纸化 → 剪纸台 6 层微调 → `OC-CAT-v1` 32 字符认领短码 → 12 校区四时辰驻校生活与守护副卡化身扮演」全闭环，零后端、零原图外发、零跨校包体膨胀。
- **锁定上游契约**：
  - **`MODEL-07` 接缝 1（三态同构律）**：视觉核 `CatVisualCore` 精确锁定 **`38 bits`**；外部跨端短码唯一采用 **`160 bits` `OC-CAT-v1`**（`24b` 同构头 + `38b` 视觉核 + `4b` 脾气学籍 + `32b` 4 时辰 `siteId` + `14b` 双词根安全昵称 + `16b` `CRC-16-CCITT` + `32b` `RS(20,16)`，零尾填充位，废弃 64-bit 过渡码）；离线照片 $\Delta E_{00}$ 量化器仅投影至 15 种自然毛色（排除 `TealMoss` 防草坪串色）。
  - **`MODEL-07` 接缝 2（配额与迟滞律）**：单校区同屏非玩家纸猫硬上限 $N_{\text{npc\_cats}} \le 9$（官方驻校猫 $N_{\text{official}} \le 7$ + 玩家本地自定义在场巡游猫 $N_{\text{custom\_active}} \le 2$，本地猫谱收藏上限 64 只）；施密特迟滞切换阈值 $d_{0 \to 1} = 17.5\text{ m}$、$d_{1 \to 0} = 15.5\text{ m}$；主角猫保持完整 `score()` 卷轴细分，NPC `LOD0` 合并为 6 铰链刚体（`3,240 ~ 8,800` 顶点），NPC `LOD1` 合并为单网格（`1,600 ~ 3,240` 顶点，剔除 `< 2 mm` 微贴片）。
  - **`MODEL-01` `THM-01` & `THM-02`**：TNR 左耳平剪（$y_{\text{clip}} = 0.2286\text{ m}$）与右耳 V 口剪（$\mathbf{q}_{\text{valley}}=(0.05933, 0.23067), \beta_V=34^\circ$）均在 Blender 导出期走统一裁剪域 + `Part.cut()` 生成水密 2-流形（$V-E+F=2$）；叠层步进 $\delta_k \ge 1.80\text{ mm}$ + 内嵌 $\epsilon_{\text{embed}} = 1.20\text{ mm}$ 且省略内埋底面（`emit_buried_cap = False`）。
  - **`MODEL-03` `THM-06`**：跨校可扮演猫谱落盘 `User/cat_roster.json`（仅存规范化 160-bit 原始帧 + 本机可见 `localRemark`），单校驻校结缘与副卡状态落盘 `Maps/Explore/<schoolId>/<campusId>/Foldbook.Mascots.<Scene>.1.json`。

### 2.2 Blender `Atelier` 6 铰链预烘部件池与 `PaperCase` 管线
在 `unity/Atelier/` 新增 `cat_atelier_parts.py`（通过 `Atelier/make.py -- cat_atelier_parts` 生成 `unity/Atelier/Models/CatAtelierParts.blend` 与 `unity/Atelier/Exports/CatAtelierParts.folio`），不修改既有 `PaperCats.folio` 与 `EveningCats.folio`：
1. **复用基准几何**：导入 `north_yeye_stock.py`（`CARD=0.0889`, `CELL=0.0875`, `PLEAT=0.144`, `cut`, `mark`, `line`, `pin`, `score`）、`north_yeye_body.py` 与 `north_yeye_face.py`。
2. **预烘六大部件池 + 双级 LOD**（命名严格匹配 `PaperModel.Find(part, out _)`）：
   - `HeroBody_Scored` / `HeroHead_Scored`（供玩家化身支持 `_Arc` / `_Coil`）；
   - `NpcBody_LOD0` / `NpcHead_LOD0` + 10 种花斑叠片（`Coat_<PatternName>`）、4 种胸口领巾（`Bib_<Style>`）；
   - `EarL_Intact` / `EarL_FlatTNR` / `EarR_Intact` / `EarR_NotchTNR` / `EarL_Folded` / `EarR_Folded`（经统一平面裁剪与暖纸芯 `EDGE` 封边）；
   - `ArmL/R_Base`, `ArmL/R_Mitt`, `LegL/R_Base`, `LegL/R_Sock`（四爪独立开合白手套）；
   - `EyeL/R_<Shape>`（4 眼型 + 独立 `Iris` 子网格便于顶点色/MPB 异瞳着色）、`Nose_Base`、`Mark_<WhiskerMark>`；
   - `Tail_Long`, `Tail_HalfBob`, `Tail_Kink0`, `Tail_Kink1`, `Tail_Kink2`（麒麟尾三段铰链，Z 偏置角 $+22^\circ/-64^\circ/+72^\circ$，防穿插深度错层 $\Delta z = \mp 8\text{ mm}$）、`Tail_Bunny`, `Tail_Curl`；
   - `Keepsake_<Name>`（挂接至 `Socket_Chest`, `Socket_Collar`, `Socket_Head`）；
   - `NpcMerged_LOD1`（$1,600 \sim 2,400$ 顶点单网格，剔除 `< 2 mm` 腮红与雀斑，支持 GPU Instancing `_CatRecipePacked`）。
3. **Unity 导入注册**：在 `unity/Assets/PaperCase.cs` 新增 `public PaperModel catAtelier;` 字段，在 `unity/Assets/Editor/Press.cs` 的 `RegisterCase()` 追加 `Assign(ref caseFile.catAtelier, "CatAtelierParts");`；执行 `Press.Import -cuts CatAtelierParts -meshesOnly` 自动生成 `Assets/Studio/Prefabs/CatAtelierParts.prefab` 与 `Assets/Studio/Meshes/CatAtelierParts/*.asset`。

### 2.3 文件级改动与新增清单

| 仓库相对路径 | 操作类型 | 宿主类 / `partial class` | 精确职责与零破坏边界 |
| :--- | :---: | :--- | :--- |
| `unity/Atelier/cat_atelier_parts.py` | **新增** | Blender 生成脚本 | 导出 6 铰链预烘池 + TNR 剪耳 + 麒麟尾 + `LOD0/LOD1` 至 `CatAtelierParts.folio` |
| `unity/Assets/PaperCase.cs` | **修改** | `PaperCase` | 追加可选字段 `public PaperModel catAtelier;` |
| `unity/Assets/Editor/Press.cs` | **修改** | `Press` | 在 `RegisterCase()` 注册 `CatAtelierParts` 预制件 |
| `unity/Assets/Community/CatRecipe.cs` | **新增** | `CatVisualCore`, `CatPaperRecipe`, `CatStockPalette`, `CatNicknameTable` | 38-bit 视觉核位打包、16 色 D65 CIELAB 色卡表、128×128 双词根表 + 2 KB `BlockedNickBitmap` |
| `unity/Assets/Community/CatCodec.cs` | **新增** | `GaloisField256`, `ReedSolomonCodec`, `Crc16Ccitt`, `CrockfordBase32`, `CatCodec` | 160-bit `OC-CAT-v1` 编解码、RS(20,16) 自动纠错（$t \le 2\text{ B}$）、`L0..L5` 判定结果 |
| `unity/Assets/Community/CatRoster.cs` | **新增** | `CatRoster` | 读写 `User/cat_roster.json`（原始 160b 规范化帧 + 本机 `localRemark`），容量 64，单校在场自定义猫 $\le 2$ |
| `unity/Assets/Community/CatPhotoExtractor.cs` | **新增** | `CatPhotoExtractor` | 纯客户端易失内存 CV 提取器：去 EXIF `256×256` 降采样、边界 4-GMM 分割、7 分区、Von-Kries、$\Delta E_{00}$（15 自然色）、$\ell_{\text{corr}}$、TNR 凹度/平剪检测、置信度门控与强制 `Array.Clear()` |
| `unity/Assets/Community/CatPaperActor.cs` | **新增** | `CatPaperActor : IDisposable` | 装配 6 铰链纸猫 + 麒麟尾 3 段耦合运动学 + 施密特迟滞 LOD0/LOD1 切换 + GPU Instancing `MaterialPropertyBlock` |
| `unity/Assets/Community/CatAtelierPage.cs` | **新增** | `CatAtelierPage : IDisposable` | 折纸剪纸台控制器与纯渲染 IMGUI（严格分离 `Input()` 与 `Draw()`），支持 3D 旋转台实时预览、照片导入提取、短码导入/复制与本地安家 |
| `unity/Assets/Community/Resources/CatAtelierZh.json` | **新增** | JSON 文案资源 | 剪纸台、守护副卡、16 色卡、花斑、TNR、128+128 昵称词库与护猫科普中文文案 |
| `unity/Assets/Community/PlayerProfile.cs` | **修改** | `PlayerProfile` | 追加向后兼容字段 `public string customCatFrame = "";` 与 4 参 `Save(...)` 重载（保留原 3 参 `Save` 与 `version = 1` 不变） |
| `unity/Assets/Community/LocalRecords.cs` | **修改** | `LocalRecords` | 在 `ModeFor(string id)` 追加 `id.StartsWith("Foldbook.Mascots.")` 映射至 `"Explore"` |
| `unity/Assets/Community/ReaderCard.cs` | **修改** | `partial class Letter` | 在借阅证身份页增加「打开折纸剪纸台 / 校猫谱」入口，接入 `CoverPage.CatAtelier` |
| `unity/Assets/Community/PaperOutfit.cs` | **修改** | `partial class ExploreWalker` | 当 `PlayerProfile.customCatFrame` 非空时绑定 `CatPaperActor` 作为主角猫化身（支持 `_Arc`/`_Coil` 与围巾/背包/提灯） |
| `unity/Assets/Community/Wardrobe.cs` | **修改** | `Wardrobe` | 扩展页内行槽位支持在校区内热切换已结缘守护副卡猫与本地剪纸猫 |
| `unity/Assets/Campuses/CampusLifeSheet.cs` | **新增** | `CampusLifeSheet` | 加载 `Resources/<Scene>Life.json` 并执行缺省幺元 $\mathcal{L}_{\varnothing}$ 回退，定义全部 8 大微生态 `[Serializable]` 结构体（VS-01 先启用 `mascots`） |
| `unity/Assets/Campuses/CampusMascots.cs` | **新增** | `CampusMascots : IDisposable` | 12 校统一驻校猫生态运行时：四时辰/雨天避雨刷新、零 NavMesh `Footprints` 贴地、三时辰结缘印记持久化（`Foldbook.Mascots.<Scene>.1.json`）与签发守护副卡 |
| `unity/Assets/Campuses/CampusVisit.cs` & `unity/Assets/Campuses/CampusDesk.cs` | **修改** | `partial class CampusVisit` | `Awake()` 挂载 `CampusLifeSheet` + `CampusMascots`，`Walk()`/`Frame()` 驱动交互，`OnGUI()` 仅渲染副卡卡片与提示徽章 |
| `unity/Assets/Exploration/ExploreMode.cs` | **修改** | `partial class ExploreMode` | 对称接入 `CampusLifeSheet` + `CampusMascots`，让 `Xiasha` 同步支持驻校猫与守护副卡 |
| `unity/Assets/Campuses/Resources/XisuChanganLife.json`（及首期示范校 `Life.json`） | **新增** | JSON 声明资产 | 为示范校区提供符合 `MODEL-06` Schema 的 `mascots[]` 配置（未配文件校区自动退化 $\mathcal{L}_{\varnothing}$） |
| `unity/Assets/Campuses/CampusLifeAudit.cs` | **新增** | `CampusLifeAudit`（`#if UNITY_EDITOR`） | 紧贴 `CampusAudit.cs` 留在游戏主程序集以直接复用全部 `internal` 碰撞与编解码器（发布包零编入），提供 `[MenuItem("Foldbook/Verify/Campus life ecosystem")]`，首期实现 `INV-L01/02/03/05/14/16/17/19` 与 16,384 昵称笛卡尔积全量审计 |

### 2.4 精确 C# / Python 公开接口签名

```csharp
// unity/Assets/Community/CatRecipe.cs
using System;
using UnityEngine;

internal enum CatCoatPattern : byte
{
    Solid = 0, GingerWhiteBangs = 1, BlackWhiteBangs = 2, TuxedoSheriff = 3,
    CalicoPatchwork = 4, TortoiseshellGold = 5, MackerelTabby = 6, ClassicTabby = 7,
    SiameseToasted = 8, SaddleHeart = 9, CloudOverSnow = 10, ShadedEdge = 11
}

internal enum CatEarSwitch : byte
{
    IntactPointed = 0, LeftEarTippedTNR = 1, RightEarNotchedTNR = 2,
    FoldedTips = 3, AgedNotch = 4
}

internal enum CatTailStyle : byte
{
    LongStraight = 0, HalfBobbed = 1, BobbedKinkRight = 2,
    BobbedKinkLeft = 3, BunnyBob = 4, QuestionCurl = 5
}

internal enum CatTemperament : byte { Greeter = 0, Listener = 1, CanteenRegular = 2, SunSleeper = 3 }
internal enum CatMascotStatus : byte { Active = 0, Adopted = 1, ForeverOnPaper = 2 }

/// <summary>Exact 38-bit canonical visual core shared by CV extractor, Atelier UI, and OC-CAT-v1.</summary>
internal readonly struct CatVisualCore : IEquatable<CatVisualCore>
{
    internal readonly ulong Packed38; // Bit [37..0], upper 26 bits always zero
    internal byte BaseStock { get; }       // 4 bits [0..15]
    internal CatCoatPattern Pattern { get; } // 4 bits [0..11]
    internal byte SecondaryStock { get; }  // 3 bits [0..7], forced 0 when Pattern == Solid
    internal byte PawMask { get; }         // 4 bits [FL, FR, HL, HR]
    internal byte BibStyle { get; }        // 2 bits [0..3]
    internal byte PawPadInk { get; }       // 1 bit  (0=Pink, 1=DarkBean)
    internal byte EyeLeft { get; }         // 2 bits [0..3]
    internal byte EyeRight { get; }        // 2 bits [0..3]
    internal byte EyeShape { get; }        // 2 bits [0..3]
    internal byte NoseInk { get; }         // 1 bit  (0=Pink, 1=Ink)
    internal byte BeautyMark { get; }      // 2 bits [0..3]
    internal CatEarSwitch Ear { get; }     // 3 bits [0..4]
    internal CatTailStyle Tail { get; }    // 3 bits [0..5]
    internal byte Keepsake { get; }        // 5 bits [0..24]

    internal CatVisualCore(
        byte baseStock, CatCoatPattern pattern, byte secondaryStock, byte pawMask,
        byte bibStyle, byte pawPadInk, byte eyeLeft, byte eyeRight, byte eyeShape,
        byte noseInk, byte beautyMark, CatEarSwitch ear, CatTailStyle tail, byte keepsake);

    internal static bool TryUnpack(ulong raw38, out CatVisualCore core);
    internal Vector4 PackForInstancing();
    public bool Equals(CatVisualCore other);
}
```

```csharp
// unity/Assets/Community/CatCodec.cs
internal enum FrameDegradeLevel : byte
{
    L0_FullNative = 0, L1_CatalogKnownPackMissing = 1, L2_UnknownCampusStamp = 2,
    L3_PartialLexiconFallback = 3, L4_FutureMajorEnvelope = 4, L5_InvalidRejected = 5
}

internal readonly struct CatFrame
{
    internal readonly byte Version;        // 4 bits (1)
    internal readonly ushort CampusId;     // 14 bits [1..16383]
    internal readonly byte InkPalette;     // 3 bits [0..7]
    internal readonly byte ScenicMotif;    // 3 bits [0..7]
    internal readonly CatVisualCore Visual; // 38 bits
    internal readonly CatTemperament Temperament;
    internal readonly CatMascotStatus Status;
    internal readonly byte HauntDay, HauntDusk, HauntNight, HauntRain; // 8b each, 255=Roam
    internal readonly byte NickPrefixId, NickStemId;                   // 7b each
    internal readonly byte[] RawBytes20;   // Canonical 160-bit frame (zero slack bits)
}

internal static class CatCodec
{
    internal const string Prefix = "OC-CAT-";
    internal static string Encode(in CatFrame frame);
    internal static FrameDegradeLevel TryDecode(string text, out CatFrame frame, out int correctedBytes);
    internal static bool TryDecodeBytes(ReadOnlySpan<byte> frame20, out CatFrame frame, out int correctedBytes);
}

// unity/Assets/Community/CatPhotoExtractor.cs
internal readonly struct CatPhotoEstimate
{
    internal readonly CatVisualCore Core;
    internal readonly float ColorConfidence, PatternConfidence, EarConfidence, TailConfidence;
    internal readonly bool FrontalPose;
}

internal static class CatPhotoExtractor
{
    /// <summary>Extracts discrete CatVisualCore purely in volatile RAM; zeros all pixel buffers before return.</summary>
    internal static bool TryExtractFromEncodedImage(ReadOnlySpan<byte> imageBytes, out CatPhotoEstimate estimate);
}
```

```python
# unity/Atelier/cat_atelier_parts.py
from pathlib import Path
from craft import Book, Part

def clip_ear_horizontal(poly: list[tuple[float, float]], y_clip: float = 0.2286) -> list[tuple[float, float]]: ...
def clip_ear_v_notch(poly: list[tuple[float, float]], depth: float = 0.096, half_angle_deg: float = 34.0) -> list[tuple[float, float]]: ...
def build_kink_tail_chain(book: Book, parent: Part) -> tuple[Part, Part, Part]: ...
def build_npc_lod1_merged(book: Book, parent: Part) -> Part: ...
def make(output_folio: Path | None = None) -> None: ...
```

### 2.5 隔离 `-foldprofile` 无头验收命令与通过判据

```bash
# 1. Blender 导出 6 铰链预烘池并导入 Unity PaperCase（零改动旧母本）
cd open-university-game/unity
blender -b -P Atelier/make.py -- cat_atelier_parts
unity run . -- -batchmode -nographics -quit -executeMethod Press.Import -cuts CatAtelierParts -meshesOnly

# 2. 既有社区 + 12 校区几何零回归验证（必须全绿）
unity run . -- -batchmode -nographics -quit -foldprofile OCCheckVS01Base -executeMethod Letter.CheckCommunity
unity run . -- -batchmode -nographics -quit -executeMethod CampusAudit.Check

# 3. VS-01 专属无头验收（含 160b RS 纠错、16,384 昵称全审计、离线 CV 内存零残留与跨校隔离）
unity run . -- -batchmode -nographics -quit -foldprofile OCCheckVS01Cats -executeMethod CampusLifeAudit.CheckCatsSlice
```

- **硬通过判据**：
  1. `CatAtelierParts.folio` 导出水密检查 $V-E+F=2$，单 NPC `LOD0` $\le 8,800$ 顶点、`LOD1` $\le 1,600 \sim 3,240$ 顶点；
  2. `CatCodec` 随机 1,000 组合法帧往返 `Decode(Encode(x)) == x`，任意 1~2 字节损坏 100% 静默纠回，任意 3+ 字节损坏或越界保留位 100% 返回 `L5_InvalidRejected` 且磁盘写入 `0 B`；
  3. `CatNicknameTable` 全量 16,384 组合构建期扫描 `< 15 ms`，屏蔽组合均在 `BlockedNickBitmap` 中拒绝解码；
  4. `CatPhotoExtractor` 输入合成纯色/三花/奶牛/剪耳测试图，CPU 耗时 `< 11 ms`，绝不输出 `TealMoss`，且工作缓冲归零；
  5. 12 座校区在缺失 `<Scene>Life.json` 时 `CampusLifeSheet.ReadOrDefault` 返还 $\mathcal{L}_\varnothing$，已有存档 SHA-256 零变动；在配置 `XisuChanganLife.json` 时通过 `INV-L05`（四态可站立且雨天在庇护下）、单屏同场 NPC 猫 $\le 9$、卸载校区包后 `User/cat_roster.json` 守护猫仍可在其余 11 校化身漫游。

### 2.6 回归与回滚边界
- **回归守卫**：`PlayerProfile` 旧 `player.json` 无需升级即原样加载；`Yeye` 对原有 4 只邮差猫（`Orange/Teal/Snow/Inkwell`）的构造与 `WearCoat` 零变动；`EveningProof` 的 `cover`/`campus`/`duo`/`journey` 全部零修改通过。
- **回滚边界**：若需独立回滚，只需在 `ReaderCard`/`Wardrobe`/`CampusVisit`/`ExploreMode` 移除 `CatAtelierPage` 与 `CampusMascots` 挂载调用并删除新增文件；既有 `player.json` 中忽略未知键 `customCatFrame`（`JsonUtility` 原生忽略），`Maps/Explore/` 旧档案零污染。

---

## 三、切片 `VS-02` · 全 12 校区零代码双人《周末串门》模式 + $C^1$ 合屏自拍相机 + 明信片导出

### 3.1 切片目标与跨模型契约对齐
- **核心价值**：把双人同游从仅 `Xiasha` 一处解放至 **全部 12 座探索校区（5 所高校）**，且未来任何第 $N$ 所高校只需具备标准 `<Scene>Plan.json` 与 `SupperZh.json` 即可零 C# 代码自动支持约 15 分钟的《周末串门（东道主 × 外校访客）》，同步落地像素级 $C^1$ 合屏相机与防微信压缩 `OPM-v1` 明信片导出。
- **锁定上游契约**：
  - **`MODEL-04` §1.3–1.4**：升级 `Postbox` 上层应用帧至 `Hand/4` / `Folio/4`（30 Hz 房主权威，客端 50 ms 抖动缓冲三次 Hermite 插值 + 最大 120 ms 阻尼死算外推），内嵌 6-bit 零自由文本边缘压印提示信道（`0.85 s` 令牌桶防刷）与 `SafetyPin < MechanismFold < EpochBarrier` 无死锁联合锁；保留 `X1/` 与 `T3/` 协议标签与校验逻辑，保证下沙旧双人零回归。
  - **`MODEL-04` §2.2–2.4（`THM-07`）**：确定性种子 $\sigma = \operatorname{SplitMix64}(\operatorname{FNV1a64}(\text{scene}) \oplus \sigma_0)$ 在 $< 0.4\text{ ms}$ 内从 `CampusSheet` 合成三心愿（$\mathcal{Q}_1$ 亲水合船/水岸/林荫保底、$\mathcal{Q}_2$ 非食堂特色室内 5 s 同桌、$\mathcal{Q}_3$ 天际线双反或 5 s 石墩自拍），加终点 `SupperZh` 晚饭；双人合船采用高斯共振核 $\kappa_{\text{sync}}$（$\sigma = 0.22\text{ s}$，同相推力 $+35\%$，寄生偏航吸收 $72\%$），偏航峰值严格有界 $\le 34.4^\circ/\text{s}$、半衰期 $0.51\text{ s}$。
  - **`MODEL-04` §3.2–3.4（`THM-08`）**：升级 `CampusPairWorld.Sharing` 为 $C^1$ 对称滑动视口消融（$R_L(\alpha)=[0,0,\frac{1+\alpha}{2},1]$，$R_R(\alpha)=[\frac{1-\alpha}{2},0,\frac{1+\alpha}{2},1]$，$t_m=2.2\text{ s}$ 五次同伦 $\psi_5$）+ 局部球臂 `Slerp` + 余切焦距插值 + Hor+ `SafeArea` 构图包络（$\theta \in [42^\circ, 54^\circ]$ + 退距 $\Delta d^*$）。
  - **`MODEL-05` §3.2–3.4**：$1600 \times 1000\text{ px}$ 明信片底栏 $200\text{ px}$ 票根区承载 `OPM-v1` $8 \times 24$ 亮度通道打孔矩阵（`RS(24,17)`，步长 $16\text{ px}$，孔径 $5\text{ px}$，防裁边留白 $\ge 64\text{ px}$）+ ISO QR v3-Q + 等宽明文短码，抗 $s \ge 0.50$ / JPEG $Q \ge 50$ 二次压缩。

### 3.2 最小侵入接入点设计（零回归保护 `Xiasha` 三大旧双人模式）
1. **模式枚举扩展**：在 `unity/Assets/Campuses/CampusDoor.cs` 将 `CampusMode` 扩展为 `{ Explore, Duo, Story, DuoVisit }`。`CampusServices.Service.Allows(CampusMode mode)` 对 `CampusMode.DuoVisit` 返回 `!string.IsNullOrEmpty(scene) && Allows(CampusMode.Explore)`；**完全不触碰 `ServiceCatalogZh.json` 中 11 校的 `"modes": ["Explore"]` 与 `CampusServices.Parse()` 第 135 行既有校验**，使 `CommunityAudit.cs` 全量断言原样通过！
2. **入口双通路**：
   - **封面通路**：`FrontCover.cs` 中 `CoverPage.Duo` 保持前 3 项（0: 末班车前、1: 灯火来信、2: 折桥同行）不变，新增第 3 项「周末串门 · 12 校任选」（打开 `ServicePicker(CampusMode.DuoVisit)`，选中任意校区并确保 `.campus` 包就绪后加载目标场景）。
   - **校区内通路**：`CampusVisit` 与 `ExploreMode` 暂停页新增「周末串门（双人）」选项，直接以当前校区进入 `TandemDriver` 串门大厅。
3. **舞台适配器 `IPairStageHost`**：
   - `CampusVisit.Awake()` 检测到 `CampusDoor.Mode == CampusMode.DuoVisit` 时，不启动单人 `Walk()` 循环，而是由 `CampusVisit` 作为宿主挂接 `TandemDriver` + `VisitPairHost`（复用当前场景已加载的 `halls`、`gardens`、`sheet`、`Footprints`、`eye`、`sun`、`SupperZh` 与 `VisitSound`），零场景复制、零二次加载！
   - `Xiasha` 场景在 `CampusDoor.Mode == CampusMode.DuoVisit` 时则由 `Letter` 挂载 `XiashaPairHost`（复用 `Letter.ExploreStage`），使 12 座校区共用同一套 `WeekendVisitSession` 与 `CampusPairCamera` 代码。

### 3.3 文件级改动与新增清单

| 仓库相对路径 | 操作类型 | 宿主类 / `partial class` | 精确职责与零破坏边界 |
| :--- | :---: | :--- | :--- |
| `unity/Assets/Campuses/CampusDoor.cs` | **修改** | `CampusMode`, `CampusDoor` | 新增 `CampusMode.DuoVisit` 枚举；不改变既有 `Explore/Duo/Story` 行为 |
| `unity/Assets/Community/CampusServices.cs` | **修改** | `CampusServices.Service` | `Allows(CampusMode.DuoVisit)` 对所有具备 `Explore` 的 12 校自动返回 `true`；`Parse()` 保持零破坏 |
| `unity/Assets/Community/LocalRecords.cs` | **修改** | `LocalRecords` | 在 `ModeFor(string id)` 追加 `id.StartsWith("Foldbook.Visit.")` 映射至 `"Duo"` |
| `unity/Assets/FrontCover.cs` | **修改** | `partial class Letter` | 在 `CoverPage.Duo` 第 3 槽位追加「周末串门」入口（不改动 0/1/2 槽位与 `EveningProof` 按键序列） |
| `unity/Assets/Tandem/IPairStageHost.cs` | **新增** | `IPairStageHost`, `VisitPairHost`, `XiashaPairHost` | 统一抽象 12 校区的地面采样、`CampusSheet`/路网查询、水域多边形、双相机与音效调用 |
| `unity/Assets/Tandem/TandemNetV4.cs` | **新增** | `TandemKeysV4`, `TandemStateV4`, `PairHermiteBuffer`, `EmbossedMarginCue` | `Hand/4` & `Folio/4` 协议编解码、50 ms 抖动缓冲三次 Hermite 插值、6-bit 无语音边缘压印与令牌桶 |
| `unity/Assets/Tandem/WishSynthesizer.cs` | **新增** | `WishSynthesizer`, `WeekendWishSet` | 纯 `CampusSheet` + `SupperZh` 确定性 `SplitMix64` 三心愿空间跨度优化与三阶无空集保底链 |
| `unity/Assets/Tandem/TandemSkiffPhysics.cs` | **新增** | `TandemSkiffPhysics` | 双人合船差速划桨高斯共振内核（$\sigma=0.22\text{ s}$）与各向异性龙骨流体积分（`THM-07`） |
| `unity/Assets/Tandem/WeekendVisitSession.cs` | **新增** | `WeekendVisitSession` | 房主权威串门仿真器：三心愿时序谓词 $\phi_1, \phi_2, \phi_3$、5 s 石墩自拍发条、食堂拼桌与 `Foldbook.Visit.<Scene>.1.json` 持久化 |
| `unity/Assets/Tandem/CampusPairCamera.cs` | **新增** | `CampusPairCamera : IDisposable` | 升级合屏渲染器：$C^1$ 对称滑动视口 $R_{L,R}(\alpha)$、中央羽化混合 Shader、球臂 `Slerp`、余切 FOV 与 Hor+ `SafeArea` 构图包络（`THM-08`） |
| `unity/Assets/Resources/PairDissolve.shader` | **新增** | `Foldbook/PairDissolve` | 极轻量屏幕空间双视口交叠羽化合成片元着色器（仅在 $0 < \alpha < 1$ 持续 2.2 s 期间激活，稳态 0 开销） |
| `unity/Assets/Tandem/CampusPairWorld.cs` | **修改** | `CampusPairWorld` | 将原硬切 `Sharing` 委托至 `CampusPairCamera`，保持既有下沙 `AfterClass` 镜头与 `LastTable` 零回归 |
| `unity/Assets/Tandem/TandemDriver.cs` & `unity/Assets/Tandem/PairPages.cs` | **修改** | `TandemDriver`, `partial class Letter` | 支持挂载 `WeekendVisitSession`（邀请码前缀 `V4/`，保留 `X1/` & `T3/`）；`PairPages` 接入折痕中缝渐隐曲线与边缘压印徽章绘制 |
| `unity/Assets/Campuses/CampusVisit.cs` | **修改** | `partial class CampusVisit` | 当 `CampusDoor.Mode == CampusMode.DuoVisit` 时切换至 `VisitPairHost` + `TandemDriver` 驱动 |
| `unity/Assets/Community/OpmCarrier.cs` | **新增** | `OpmCarrier`, `EmbossedQrEncoder` | `OPM-v1` $8 \times 24$ 亮度打孔矩阵编码/单应性解码（`RS(24,17)`）与 ISO QR v3-Q 像素生成 |
| `unity/Assets/Community/PostcardPrinter.cs` | **新增** | `PostcardPrinter`, `VisitPostcardLedger` | 导出 $1600 \times 1000\text{ px}$ 明信片 PNG 至 `User/Postcards/`（或另存路径），登记 `User/visit_postcards.json` |
| `unity/Assets/Tandem/Resources/WeekendVisitZh.json` | **新增** | JSON 文案资源 | 东道主/访客心愿便签模板、边缘压印图注、石墩快门提示与明信片落款文案 |
| `unity/Assets/Tandem/TandemProof.cs` | **修改** | `partial class TandemDriver` | 新增 `CheckWeekendVisit()` 无头批处理验收（遍历全 12 校合成三心愿、合船稳定性、$C^1$ 合屏连续性与 `OPM-v1` 二压往返） |

### 3.4 精确 C# 公开接口签名

```csharp
// unity/Assets/Tandem/IPairStageHost.cs
internal interface IPairStageHost : IDisposable
{
    string SceneName { get; }
    string CampusScope { get; }
    CampusSheet Sheet { get; }          // Null only on Xiasha legacy Atlas adapter; Use RoadGraph fallback
    Camera PrimaryCamera { get; }
    Footprints Floors { get; }
    Vector3 StartPosition { get; }
    bool SampleGround(Vector3 at, out float level);
    bool IsWater(Vector3 at, float margin, bool navigableOnly);
    void TickScenery(Vector3 primaryPos, Vector3 partnerPos, float dt);
    void PlayPageTurn();
}

// unity/Assets/Tandem/WishSynthesizer.cs
internal enum WishKind : byte { BoatRow = 0, ShoreStroll = 1, ParkStroll = 2, IndoorDesk = 3, SkylinePhoto = 4 }

internal readonly struct WishObjective
{
    internal readonly WishKind Kind;
    internal readonly string SiteId;
    internal readonly string WaterId;
    internal readonly Vector3 Anchor;
    internal readonly Vector3 Vantage;
    internal readonly Vector3 Crown;
    internal readonly float TargetMetric; // Row metres (<=22m) or co-stay seconds (5.0s)
}

internal readonly struct WeekendWishSet
{
    internal readonly ulong Seed;
    internal readonly WishObjective WaterOrWalk;
    internal readonly WishObjective Indoor;
    internal readonly WishObjective Skyline;
    internal readonly string SupperSiteId;
    internal readonly float ZoneCoverage; // [0..1]
    internal readonly float SpanScore;    // [0..1]
}

internal static class WishSynthesizer
{
    internal static WeekendWishSet Build(CampusSheet sheet, string supperStopId, ulong sessionSeed);
}

// unity/Assets/Tandem/CampusPairCamera.cs
internal readonly struct CameraPose
{
    internal readonly Vector3 Focus, Position;
    internal readonly Quaternion Rotation;
    internal readonly float VerticalFovDeg;
}

internal sealed class CampusPairCamera : IDisposable
{
    internal float MergeAlpha { get; } // C2 quintic homotopy [0..1]
    internal bool FullyMerged { get; }
    internal CampusPairCamera(Camera left, Camera right, bool localSplit);
    internal void Evaluate(
        in CameraPose followLeft, in CameraPose followRight,
        in CameraPose sharedTarget, ReadOnlySpan<Vector3> framingPoints,
        Rect safeAreaPx, float touchMarginPx, bool merging, float dt);
    internal float CreaseWidthPx();
    internal float CreaseAlpha();
    public void Dispose();
}

// unity/Assets/Community/OpmCarrier.cs & PostcardPrinter.cs
internal enum OpmMagic : byte { Post = 0xA5, Cat = 0x5A }

internal static class OpmCarrier
{
    internal const int Width = 1600, Height = 1000, StubTopY = 800;
    internal static void StampStub(Color32[] rgba1600x1000, OpmMagic magic, ReadOnlySpan<byte> payload16, string codeText);
    internal static bool TryScanImage(Color32[] pixels, int width, int height, out OpmMagic magic, out byte[] payload16);
}
```

### 3.5 隔离 `-foldprofile` 无头验收命令与通过判据

```bash
cd open-university-game/unity

# 1. 下沙既有双人零回归验收
unity run . -- -batchmode -nographics -quit -foldprofile OCCheckVS02LegacyDuo -executeMethod TandemDriver.CheckLetters
unity run . -- -batchmode -nographics -quit -foldprofile OCCheckVS02Community -executeMethod Letter.CheckCommunity

# 2. 全 12 校区周末串门、双桨稳定、C1 合屏与 OPM-v1 抗压扫描无头验收
unity run . -- -batchmode -nographics -quit -foldprofile OCCheckVS02Visit -executeMethod TandemDriver.CheckWeekendVisit

# 3. 桌面 Playtest 实机端到端回归（保留下沙 journey/duo + 新增周末串门自拍）
unity build . --target StandaloneOSX --execute-method Bind.Profile
Build/Measure.app/Contents/MacOS/OrigamiCampus -foldprofile OCCheckVS02Run1 -eveningProof journey Build/Proof/vs02-journey
Build/Measure.app/Contents/MacOS/OrigamiCampus -foldprofile OCCheckVS02Run2 -eveningProof duo Build/Proof/vs02-duo
```

- **硬通过判据**：
  1. `WishSynthesizer.Build` 在全部 12 座真实校区（含无水体的 `GdutDongfeng`、高台地的 `YnuChenggong`/`YnuDonglu`、双校区的 `XisuChangan`/`XisuYanta`）均在 `< 1.0 ms` 内生成合法非空三心愿，无重叠、无不可达坐标；
  2. `TandemSkiffPhysics` 极端单人连按正划 60 s 仿真中，峰值角速度 $|\omega_{\max}| \le 34.4^\circ/\text{s} < 45^\circ/\text{s}$，松桨后半衰期 $\approx 0.51\text{ s}$ 且零反向超调；
  3. `CampusPairCamera` 在 $\alpha \in [0, 1]$ 上验证 `left.aspect == right.aspect` 恒成立，且在 $\alpha = 1^-$ 与 $\alpha = 1$ 单相机切换帧处视图投影矩阵最大元素差 $< 10^{-5}$；
  4. `OpmCarrier.TryScanImage` 对导出 $1600 \times 1000$ PNG 经 $0.50\times$ 下采样 + 模拟 JPEG 量化噪声 $\sigma_n = 0.068$ + 四周 $4\%$ 裁边 + $10^\circ$ 旋转退化后，恢复成功率 $\ge 99.5\%$；
  5. `EveningProof` `journey` 与 `duo` 零报错全通，确认下沙既有双人模式零回归。

### 3.6 回归与回滚边界
- **回归守卫**：下沙 `AfterClass`（`X1/`）与 `TandemGame`（`T3/`）代码路径与存档键（`Foldbook.Tandem.1`、`Foldbook.Tandem.Walk.1`）完全不受影响；`ServiceCatalogZh.json` 无需升版即可兼容旧客户端目录。
- **回滚边界**：回滚仅需移除 `CoverPage.Duo` 第 3 项入口与 `CampusVisit` 的 `DuoVisit` 分支，已写入 `Maps/Duo/<scope>/Foldbook.Visit.<Scene>.1.json` 与 `User/Postcards/` 的文件为孤立副产，不影响旧版读写。

---

## 四、切片 `VS-03` · 全 12 校区《一校三笺》单人微叙事 + 弹出式立体书签 + 跨校列车票根

### 4.1 切片目标与跨模型契约对齐
- **核心价值**：以极低 JSON 配置成本彻底消除 11 座来访校区“集完 20 枚纸印后空逛”的落差，用**晨笺（无导航空间特征寻址）+ 暮笺（驻校猫慢步引路）+ 夜笺（零改动复用 `CampusSupper`）**构成 15–25 分钟完整单人短篇弧，并在集齐三笺时弹起立体地标书签；同时按 `G` 跨校漫游自动铸造有向折纸车票票根。
- **锁定上游契约**：
  - **`MODEL-03` §2.1（Thm 2.1）**：三轨正交乘积自动机 $\mathcal{A}_{\text{slips}}^{(c)} = (\mathcal{M}_{\text{morning}} \parallel \mathcal{M}_{\text{dusk}} \parallel \mathcal{M}_{\text{night}}) \triangleright \mathcal{R}_{\text{popup}}$，严格保证 6 种收齐顺序排列不变性、立体书签幂等锁 $k'_c = k_c \lor (b_M \land b_D \land b_N)$ 与首弹脉冲全生命周期至多触发一次。
  - **`MODEL-03` §2.2**：跨校列车/校车票根自动机 $\mathcal{A}_{\text{ticket}}$ **严禁挂在 `CampusDoor.Enter(slot)`**，**唯一绑定在 `CampusServices.Arrive(string scene)` 挂载校验通过时刻**，确保取消下载、包校验失败零误发，且老玩家二次往返静默计数不弹模态框。
  - **`MODEL-06` `INV-L04` & `INV-L11`**：晨笺源点必为 `site.Open` 室内步行可达点，源与目标距离 $\ge 15.0\text{ m}$；暮笺折线全程按 $0.09\text{ m}$ 步进满足 `Fit_hum` 与高差 $\le \text{spec.rise}$；夜笺必命中 `SupperZh.json`。

### 4.2 零改动复用 `CampusSupper.cs` 与双宿主接入设计
1. **夜笺零侵入桥接**：`CampusSupper.cs` 本身已暴露 `internal int Meal => stage == Stage.Reply ? choice : -1;`（第 45 行）且持久化至 `Foldbook.Supper.<Scene>.1`。`CampusThreeSlips` 仅通过只读构造参数 `Func<bool> isNightSlipDone` 读取 `supper.Meal >= 0`，**对 `CampusSupper.cs` 实施 0 行改动**！
2. **晨笺无导航观察锥**：在 `originSite` 室内摆放一枚可交互折纸旧借书卡（复用 `Paper.Box` 轻几何，零新增 `.folio`），抽卡进入 `morningState = 1`。到达 `targetPos` 半径 `targetRadius` 内且相机前向 `eye.transform.forward` 对 `targetSite` 满足夹角 $\le \theta_{\max}$（默认 $28^\circ$）时激活轻纸页微光与 `E` 拼合下联（严禁绘制箭头导航线）。
3. **暮笺慢步跟猫**：绑定 `VS-01` 的 `CampusMascots` 对应驻校猫实体 `dusk.mascotId`。玩家处于非奔跑态（`!shift && speed <= settings.walk`）且人猫距 $\in [1.2\text{ m}, 6.5\text{ m}]$ 时沿 `guideWaypoints` 推进弧长；落后于 `(6.5m, 14.0m]` 触发 `WaitLookBack` 回头轻喵；半径 `spookRunRadius` 内猛跑触发 `StartledPerch`（2.5 s 冷却，零惩罚）；抵达终点揭示未标名秘密角落草稿进入 `duskState = 2`。
4. **跨校车票铸造点**：在 `CampusServices.Arrive(string scene)`（`unity/Assets/Community/CampusServices.cs:79-95`）记录 `var previous = Active;`；在 `CampusPackages.Arrived(scene)` 与 `Active` 更新完成后，若 `previous != null && Active != null && previous.Scope != Active.Scope`，调用 `TicketStubLedger.RecordArrival(previous, Active)`，在 `User/tickets.json` 原子写入/递增有向边 $(u, v)$，并返回 `bool firstDiscovery` 供新场景首个 `Walking` 帧在屏幕侧袋轻滑显示 3.5 s 非模态票根卡。

### 4.3 文件级改动与新增清单

| 仓库相对路径 | 操作类型 | 宿主类 / `partial class` | 精确职责与零破坏边界 |
| :--- | :---: | :--- | :--- |
| `unity/Assets/Community/CampusServices.cs` | **修改** | `CampusServices` | 在 `Arrive(string scene)` 校验成功后调用 `TicketStubLedger.RecordArrival(previous, Active)`（仅增 3 行钩子，零破坏） |
| `unity/Assets/Community/LocalRecords.cs` | **修改** | `LocalRecords` | 在 `ModeFor(string id)` 追加 `id.StartsWith("Foldbook.Slips.")` 映射至 `"Explore"` |
| `unity/Assets/Community/TicketStubLedger.cs` | **新增** | `TicketStubLedger`, `TicketStubRecord` | 维护 `User/tickets.json` 有向边集（自动判定 `IntraCityShuttle` vs `InterCityRail`、里程估算、非模态首达脉冲队列与纯渲染侧袋抽屉） |
| `unity/Assets/Community/PopupBookmarkShelf.cs` | **新增** | `PopupBookmarkShelf` | 维护 `User/keepsakes.json` 已解锁立体地标书签摘要，并在借阅证/印章册渲染弹出式立体折卡动画 |
| `unity/Assets/Campuses/CampusThreeSlips.cs` | **新增** | `CampusThreeSlips : IDisposable` | 三轨正交自动机（晨笺观察锥、暮笺慢步跟猫、只读夜笺投影、$\mathcal{R}_{\text{popup}}$ 幂等归约与 `Foldbook.Slips.<Scene>.1.json` 落盘） |
| `unity/Assets/Campuses/CampusVisit.cs` & `unity/Assets/Campuses/CampusDesk.cs` | **修改** | `partial class CampusVisit` | `Awake/Walk/Frame` 接入 `CampusThreeSlips` 与票根侧袋提示，`OnGUI` 纯渲染三笺便签与弹出动画 |
| `unity/Assets/Exploration/ExploreMode.cs` | **修改** | `partial class ExploreMode` | 对称接入 `CampusThreeSlips` 与 `TicketStubLedger` 侧袋提示（覆盖 `Xiasha`） |
| `unity/Assets/Community/Resources/SlipsAndTicketsZh.json` | **新增** | JSON 文案资源 | 三笺印章抬头、借书卡年份模板、车票站名/诗句库与立体书签首弹文案 |
| `unity/Assets/Campuses/Resources/*Life.json` | **修改** | 示范校微生态声明 | 补齐 `threeSlips` 插槽（与 `SupperZh.json` 严格桥接） |
| `unity/Assets/Campuses/CampusLifeAudit.cs` | **增量扩展（承接 VS-01）** | `CampusLifeAudit`（`#if UNITY_EDITOR`） | 增量激活 `INV-L04`（`planEdition` 与 `SupperZh` 桥接）与 `INV-L11`（晨笺可达 + 暮笺 `0.09 m` 步进连续性）及 `CheckSlipsAndTicketsSlice()` |

### 4.4 精确 C# 公开接口签名

```csharp
// unity/Assets/Campuses/CampusThreeSlips.cs
internal enum MorningSlipState : byte { Unfound = 0, ClueHeld = 1, Matched = 2 }
internal enum DuskGuideState : byte
{
    HauntIdle = 0, NoseGreet = 1, SlowFollow = 2, WaitLookBack = 3,
    StartledPerch = 4, NookRevealed = 5, DraftCollected = 6
}

internal sealed class CampusThreeSlips : IDisposable
{
    internal bool Enabled { get; }
    internal MorningSlipState Morning { get; }
    internal DuskGuideState Dusk { get; }
    internal bool NightDone { get; }
    internal bool PopupUnfolded { get; }
    internal bool HasInteractPrompt { get; }

    internal CampusThreeSlips(
        CampusSheet sheet, CampusLifeSheet life, CampusMascots mascots,
        Func<bool> nightDoneProbe, Action<string> tell, Action onBookmarkFirstPop);

    internal void Step(
        Vector3 playerPos, Vector3 cameraForward, float playerSpeed,
        bool sprinting, bool isNight, bool interactPressed, float dt);

    /// <summary>Pure evaluation helper exposed for headless audit tests.</summary>
    internal static bool EvaluateObserveCone(
        Vector3 playerPos, Vector3 targetPos, float targetRadius,
        Vector3 cameraForward, Vector3 landmarkPos, float maxAngleDeg);

    internal void DrawHudPrompt(ExploreJournal ui);
    internal void DrawSlipCard(ExploreJournal ui);
    public void Dispose();
}

// unity/Assets/Community/TicketStubLedger.cs
internal enum TicketKind : byte { IntraCityShuttle = 0, InterCityRail = 1 }

[Serializable]
internal sealed class TicketEdge
{
    public string fromScope, toScope, verseId, firstArrivedAtUtc;
    public TicketKind kind;
    public int distanceKm, tripCount;
}

internal static class TicketStubLedger
{
    internal static IReadOnlyList<TicketEdge> Edges { get; }
    internal static bool RecordArrival(CampusServices.Service from, CampusServices.Service to);
    internal static bool TryConsumeFirstSlideToast(out TicketEdge edge);
}
```

### 4.5 隔离 `-foldprofile` 无头验收命令与通过判据

```bash
cd open-university-game/unity

# 1. 一校三笺状态机（6 种排列对称性 + 幂等首弹）与跨校车票取消不误发验收
unity run . -- -batchmode -nographics -quit -foldprofile OCCheckVS03Slips -executeMethod CampusLifeAudit.CheckSlipsAndTicketsSlice

# 2. 全量微生态与既有 12 校审计回归
unity run . -- -batchmode -nographics -quit -executeMethod CampusAudit.Check
unity run . -- -batchmode -nographics -quit -foldprofile OCCheckVS03Comm -executeMethod Letter.CheckCommunity
```

- **硬通过判据**：
  1. `CampusSupper.cs` 保持 0 字节 diff，既有 12 校 `Foldbook.Supper.<Scene>.1.json` 读写 100% 兼容；
  2. 对三轨全部 $3! = 6$ 种收齐顺序进行自动化状态驱动，均唯一触发 `PopupUnfolded = true` 且 `onBookmarkFirstPop` 脉冲计数器严格等于 `1`；重选晚饭菜品后 `PopupUnfolded` 保持不动点；
  3. 模拟 `CampusDoor.Enter(slot)` 后立即 `CampusPackages.Cancel()`（不调用 `Arrive`），校验 `User/tickets.json` 边数增量为 `0`；真实连续切换 `Xiasha -> XisuYanta -> XisuChangan -> YnuChenggong` 后，准确产出 3 条有向边，其中 `xisu/xisu-yanta -> xisu/xisu-changan` 归类 `IntraCityShuttle`，其余归类 `InterCityRail`，再次切回不触发重复弹窗；
  4. `INV-L04` 与 `INV-L11` 在所有配置 `threeSlips` 的示范校全绿通过。

### 4.6 回归与回滚边界
- **回归守卫**：未启用 `threeSlips` 的校区自动静默隐藏晨/暮笺提示，单人体验 100% 等同 `dev` 基线；`CampusServices.Arrive` 钩子加 `try/catch (IOException)` 防护，磁盘满或权限异常绝不阻断切图。
- **回滚边界**：撤销 `CampusServices.Arrive` 3 行钩子与 `CampusVisit`/`ExploreMode` 挂载点即可完整回滚；`User/tickets.json`、`User/keepsakes.json` 与 `Foldbook.Slips.<Scene>.1.json` 物理孤立。

---

## 五、切片 `VS-04` · 零后端《活字纸鹤传书 `OC-POST-v1`》、打孔纸带八音盒与《岁月重影》硫酸纸取景框

### 5.1 切片目标与跨模型契约对齐
- **核心价值**：构筑零服务器、信息论安全的校友异步社交通道（活字纸鹤短码 + 明信片打孔纸带扫描），并赋予游戏桌面陪伴与摄影收集属性（打孔纸带八音盒 + 零 PNG 膨胀的硫酸纸速写取景框）。
- **锁定上游契约**：
  - **`MODEL-05` §2.2 & §4–5（`THM-09`）**：`OC-POST-v1` 精确 **`120 bits` = `15 Bytes` = `24` Crockford Base32 字符**（带前缀 `OC-POST-` 共 30 有效字母数字，0 尾部冗余位，保留位强校验清零），证明自由文本信道容量 $C_{\text{free-text}} \equiv 0\text{ bits/frame}$；`User/crane_inbox.json` **仅落盘规范化原始 120-bit 帧**（硬配额 `< 8 KB`，SHA-256 幂等去重，绝不为未装校区创建 `Maps/` 子目录）；投影器严格覆盖 **`L0 ~ L5` 全六级优雅降级**与装包后零迁移自动升格。
  - **`MODEL-06` §3.4(2) & `INV-L15`**：八音盒复用 `VisitSound.cs` `22,050 Hz` Mono 架构，零 `AudioMixer` 实时卷积混响（WebGL 安全），采用 **3 槽 LRU 音频池**（最多 `1 Melody <= 16 s` + `2 Ambient <= 16 s`），实时 PCM 峰值严格 $\le 48\text{ s} \times 22050 \times 4\text{ B} = \mathbf{4.23\text{ MB}}$（硬上限 $\le 5.0\text{ MB}$），切换即 `Object.Destroy()` 释放旧 `AudioClip`，首尾零交叉 $|x[0] - x[N-1]| < 0.005$。
  - **`MODEL-06` §1.3(4) & `INV-L09/L10`**：`sketchViews[]` 以纯归一化矢量折线 `strokes[]`（单张 $\le 512$ 顶点）交付，运行时一次性光栅化至单张复用 `512×512 R8` 蒙版（VRAM 固定 `0.25 MB`），站位容差 `2.8 m` / 朝向容差 `14°`。

### 5.2 核心子系统工程解耦设计
1. **活字纸鹤传书与双模明信片互通**：
   - `CranePostCodec.cs` 复用 `VS-01` 的 `Crc16Ccitt` 与 `CrockfordBase32`，以及 `VS-02` 的 `OpmCarrier`（魔数 `OpmMagic.Post = 0xA5`）。玩家既可在游戏内复制 30 字符 `OC-POST-...` 短码，也可导出带打孔纸带与压金 QR 的明信片；好友导入图片或粘贴短码即刻拆信，未装对方校区包时自动按帧头 `ink_palette` + `scenic_motif` 渲染《远方风物纪念邮票》（`L1/L2`），未来装包或升级目录后无损自动升格为 `L0`。
2. **打孔纸带八音盒（`VisitSound` 扩展而不覆写）**：
   - `MusicBoxSynthesizer.cs` 提供 7 种确定性程序化预设（`MusicBoxComb`, `RainCorridor`, `BicycleBell`, `ReadingMurmur`, `LakeRipple`, `WindChime`, `AcousticGuitar`）+ 可选合规单声道 `.ogg` 校验加载器；在采样循环末段施加 `35 ms` 余弦淡入淡出窗确保首尾无缝闭合。
   - `SoundStripRack.cs` 管理 3 条独立 `AudioSource`（1 旋律 + 2 环境），通过指数平滑 `1 - Exp(-4 * dt)` 压低或替换 `VisitSound` 默认背景音，退出场景或卸载纸带立即调用 `Dispose()` 销毁全部临时 `AudioClip`。
3. **《岁月重影》硫酸纸矢量取景框**：
   - `SketchViewfinder.cs` 在 `CampusVisit` / `ExploreMode` 的 `Walking` 态通过专用快捷键（如 `K` 或 HUD 相机小印）切换进入半透明硫酸纸叠加态；仅在切换选定速写时将 `strokes[]` 光栅化至单张 `Texture2D(512, 512, TextureFormat.R8, false)`，每帧 0 GC 校验站位距离与镜头前向锥角，对齐达标时轻响快门并持久化至 `Maps/Explore/<scope>/Foldbook.Sketches.<Scene>.1.json`（或并入 `CampusArchive` 同域）。

### 5.3 文件级改动与新增清单

| 仓库相对路径 | 操作类型 | 宿主类 / `partial class` | 精确职责与零破坏边界 |
| :--- | :---: | :--- | :--- |
| `unity/Assets/Community/CranePostCodec.cs` | **新增** | `CranePostFrame`, `CranePostCodec`, `CraneLexicon` | 120-bit `OC-POST-v1` 紧致位打包、规范化校验（保留位清零 + 越界拒收）、强类型活字词库查表 |
| `unity/Assets/Community/CraneInboxStore.cs` | **新增** | `CraneInboxStore`, `CraneProjection`, `ProjectedCraneLetter` | 管理 `User/crane_inbox.json`（仅存原始 120b 帧，配额 `< 8 KB`，SHA-256 去重）与 `L0..L5` 纯函数无状态投影器 |
| `unity/Assets/Community/CranePostPage.cs` | **新增** | `CranePostPage` | 活字拼信台与纸鹤收件箱控制器 + 纯渲染 IMGUI（支持手输/剪贴板粘贴/明信片 PNG 扫描导入） |
| `unity/Assets/Community/Resources/CranePostZh.json` | **新增** | JSON 词库与文案 | 16 句式骨架 + 128 近况词块 + 64 风物槽 + 64 邀约词块 + 8 印泥色板/8 风物母题名称 |
| `unity/Assets/Campuses/MusicBoxSynthesizer.cs` | **新增** | `MusicBoxSynthesizer` | `22,050 Hz` Mono 7 预设程序化 DSP 合成器（首尾零交叉 $|x[0]-x[N-1]|<0.005$，无 `AudioMixer` 依赖） |
| `unity/Assets/Campuses/SoundStripRack.cs` | **新增** | `SoundStripRack : IDisposable` | 3 槽（1 旋律 + 2 环境）LRU 音频池，硬锁 PCM 内存 $\le 4.23\text{ MB}$，切槽即时 `Destroy` 释放，并负责 `User/sound_strips.json` 解锁目录 |
| `unity/Assets/Campuses/VisitSound.cs` | **修改** | `VisitSound` | 增加 `internal void SetExternalDuck(float melodyDuck, float ambientDuck)`（仅增 4 行，不改变默认混音行为） |
| `unity/Assets/Campuses/SketchViewfinder.cs` | **新增** | `SketchViewfinder : IDisposable` | 矢量折线 `R8` 单纹理光栅化器、宽松对齐判定器（`posTolerance`/`angleTolerance`/`timeMask`）与纯渲染硫酸纸取景框 UI |
| `unity/Assets/Community/LocalRecords.cs` | **修改** | `LocalRecords` | 在 `ModeFor(string id)` 追加 `id.StartsWith("Foldbook.Sketches.")` 映射至 `"Explore"` |
| `unity/Assets/Campuses/CampusVisit.cs` & `unity/Assets/Exploration/ExploreMode.cs` | **修改** | `CampusVisit`, `ExploreMode` | 接入纸鹤邮筒页、八音盒夹页与 `SketchViewfinder` 硫酸纸取景态 |
| `unity/Assets/Campuses/CampusLifeAudit.cs` | **增量扩展（承接 VS-01）** | `CampusLifeAudit`（`#if UNITY_EDITOR`） | 增量激活 `INV-L09`（取景防贴墙）、`INV-L10`（目标地标入框无遮挡）、`INV-L15`（声学非静音零爆音）与 `CheckPostAndCompanionSlice()` |

### 5.4 精确 C# 公开接口签名

```csharp
// unity/Assets/Community/CranePostCodec.cs
internal readonly struct CranePostFrame
{
    internal readonly byte Version;             // 4 bits (1)
    internal readonly ushort CampusId;          // 14 bits [1..16383]
    internal readonly byte InkPalette;          // 3 bits [0..7]
    internal readonly byte ScenicMotif;         // 3 bits [0..7]
    internal readonly byte TimeOfDay, Season, Weather; // 2b + 2b + 3b (Weather 0..4)
    internal readonly byte TemplateId, SiteSlot, MomentSlot, FlavorSlot, WishSlot; // 4+8+7+6+6 bits
    internal readonly byte Stamp0, Stamp1, Stamp2;     // 5b each
    internal readonly ushort SenderAvatar13;           // 13b tagged union
    internal readonly ushort EpochDay14;               // Days since 2026-01-01 UTC
    internal readonly byte[] RawBytes15;               // Canonical 120-bit frame
}

internal static class CranePostCodec
{
    internal const string Prefix = "OC-POST-";
    internal static string Encode(in CranePostFrame frame);
    internal static FrameDegradeLevel TryDecode(string text, out CranePostFrame frame);
    internal static bool TryDecodeBytes(ReadOnlySpan<byte> frame15, out CranePostFrame frame);
}

// unity/Assets/Community/CraneInboxStore.cs
internal sealed class ProjectedCraneLetter
{
    internal FrameDegradeLevel Level;
    internal string SchoolLabel, CampusLabel, SiteLabel, FlavorLabel, RenderedBody;
    internal byte InkPalette, ScenicMotif;
    internal bool CanDownloadCampusPack;
}

internal static class CraneProjection
{
    /// <summary>Stateless projection R(B | E_t); never mutates persisted raw 120-bit frames.</summary>
    internal static ProjectedCraneLetter Project(in CranePostFrame frame);
}

// unity/Assets/Campuses/SoundStripRack.cs
internal sealed class SoundStripRack : IDisposable
{
    internal const int MaxMelodySlots = 1, MaxAmbientSlots = 2;
    internal const int SampleRateHz = 22050;
    internal const int MaxTotalPcmBytes = 4_435_200; // 48s * 22050 * 4B (~4.23 MiB)
    internal int AllocatedPcmBytes { get; }

    internal SoundStripRack(GameObject host, VisitSound baseSound);
    internal bool MountStrip(CampusLifeSheet.SoundStripEntry strip);
    internal void UnmountChannel(bool isMelody, int slotIndex);
    internal void TickMix(bool insideRoom, bool paused, float dt);
    public void Dispose();
}

// unity/Assets/Campuses/SketchViewfinder.cs
internal sealed class SketchViewfinder : IDisposable
{
    internal bool Active { get; }
    internal float AlignmentScore { get; } // [0..1]
    internal bool ReadyToSnap { get; }

    internal SketchViewfinder(CampusSheet sheet, CampusLifeSheet life);
    internal void SelectView(int index);
    internal bool EvaluatePose(Vector3 camPos, Vector3 camForward, bool isNight, int season, int weather);
    internal void DrawOverlay(ExploreJournal ui);
    public void Dispose();
}
```

### 5.5 隔离 `-foldprofile` 无头验收命令与通过判据

```bash
cd open-university-game/unity

# 1. OC-POST-v1 L0~L5 降级矩阵、零自由文本拒收、八音盒 4.23MB 内存锁与取景框视锥验收
unity run . -- -batchmode -nographics -quit -foldprofile OCCheckVS04Post -executeMethod CampusLifeAudit.CheckPostAndCompanionSlice

# 2. 全量社区与校区审计零回归
unity run . -- -batchmode -nographics -quit -foldprofile OCCheckVS04Comm -executeMethod Letter.CheckCommunity
unity run . -- -batchmode -nographics -quit -executeMethod CampusAudit.Check
```

- **硬通过判据**：
  1. `CranePostCodec` 构造覆盖 `L0`（已装 `Xiasha`）、`L1`（目录已知未装包）、`L2`（未知 `campus_id = 9999`）、`L3`（超界词槽）、`L4`（`version = 2`）、`L5`（保留位非零 / 含字符 `U` / CRC 错）六类测试向量，全部精准命中对应层级；验证 `L1 -> L0` 装包重投影前后 `User/crane_inbox.json` 字节完全不变且展示自动升格；验证连续导入 300 封信触发配额保护 `< 8 KB` 且不新建任何未装校区的 `Maps/` 目录；
  2. `MusicBoxSynthesizer` 对全部 7 种预设及示范校 `soundStrips[]` 执行离线波形检测，确认单声道 `<= 22,050 Hz`、峰值 $\in (0.01, 1.0]$、全有限值、首尾差 $|x[0]-x[N-1]| < 0.005$（`INV-L15`）；`SoundStripRack` 连续挂载 12 条纸带测试 LRU 淘汰后 `AllocatedPcmBytes <= 4_435_200`（`4.23 MiB`）且零 `AudioClip` 泄漏；
  3. `SketchViewfinder` 通过 `INV-L09/L10`（所有机位步行可达、近裁剪面 $0.065\text{ m}$ 无穿墙、目标地标位于 $[0.05, 0.95]^2$ 内且视线无全遮挡），纹理显存恒定 `262,144 B`（`512×512 R8`）。

### 5.6 回归与回滚边界
- **回归守卫**：未打开八音盒时 `VisitSound` 零衰减且行为与 `dev` 完全一致；`CranePostPage` 不修改既有局域网双人局内 `Postcards.cs` 流程；WebGL 端零 `AudioMixer` DSP 节点，杜绝 WebAudio 爆音或编译失败。
- **回滚边界**：移除 `CampusVisit`/`ExploreMode` 中的三个新功能入口与新增文件即可完整剥离，零破坏任何旧存档。

---

## 六、切片 `VS-05` · 立体书核心物理动词 + 第二卷云大呈贡《把星星拍进去》实景双人主线

### 6.1 切片目标与跨模型契约对齐
- **核心价值**：将《折纸高校》的纸艺质感推向高潮——在不新增任何 Render Pass 的前提下，为 `Pulp.cginc` / `TurnPaper.cginc` 注入**节气转盘极坐标 SDF、双层剪纸夜灯背光、连廊/油纸伞统一避雨场微潮 ODE**，补齐拉条/折坡/拓印立体书机关，并正式落地第二卷双人实景主线 **云南大学·呈贡校区《把星星拍进去》** 四幕全流程与跨城软继承半格闭环。
- **锁定上游契约**：
  - **`MODEL-02` §1–6（`THM-03`, `THM-04`）**：
    - 页角折坡临界角 $\beta = 30^\circ < 45^\circ$，$\phi^* = \arccos(-1/3) \approx 109.47^\circ$，生成宽敞无拉伸三角斜坡并切换 `PaperVolume.Use.Ramp`；
    - 节气转盘零额外纹理、零额外 DrawCall，采用精确无分支极坐标扇形 SDF $d_{\text{sector}}$ 复用已采样 `weave.b` 撕边 + 顶点折痕微凸波浪 $\Delta y_{\text{fold}}$；
    - 夜灯背光戏白天 `_Evening == 0` 标量一致分支 0 开销退出，夜晚单通道 Beer-Lambert 次表面透射复用闲置 `_MainTex.a`（或 `#pragma shader_feature_local _SANDWICH_CUTOUT` 64 KB `R8` 图集），在 `Pulp.cginc:185` 软肩部压缩前合成；
    - 微潮含水度 ODE 采用无条件稳定精确指数步，耦合 `ExploreVoyage.Sail()` 保持净主动爬升率 $\ge 7.55\text{ m/s} > 0$ 且松手缓降硬钳制于安全气垫 $h_{\text{top}} + 1.42\text{ m}$ 之上（`THM-04` 零坠毁零死锁）。
  - **`MODEL-07` 接缝 4**：静态建筑连廊 + 动态拉条遮阳棚 $\mathbb{I}_{\text{shelter}}$ 与油纸伞斜圆柱遮蔽锥 $\mathbb{I}_{\text{umbrella}}$ 统一为布尔上确界 $\mathbb{I}_{\text{dry}} = \max(\mathbb{I}_{\text{shelter}}, \mathbb{I}_{\text{umbrella}})$；活跃 `popups[k]` 在 `Folio/4` 中以 `uint16` 定点数同步（单帧增量 $< 12\text{ Bytes}$）。
  - **`MODEL-04` §4.1 & `MODEL-03` §1（`THM-05`, `THM-06`）**：云大呈贡四幕实景机关（龙门道 6-DoF 重影视口磁吸 + 泽湖银箔光锥与 `BlackSwans` 5 天鹅趋光势场 + 云山花田/天文台无语音压印联动 + 馀味堂 10 秒合屏快门），配合 `EpistolarySemilattice` 跨城只读投影 $\Pi_{c_2}(\boldsymbol{\tau})$（从 `Maps/Duo/zjs/xiasha/Foldbook.Tandem.Walk.1.json` 读取晚饭选择，零跨校写入、零前置锁死、缺包/卸载优雅退化至 `Default`）。

### 6.2 `Pulp.cginc` / `TurnPaper.cginc` 零新增 Render Pass 增量点
在 `unity/Assets/Resources/Pulp.cginc`（当前 197 行）与 `Card.shader` / `CatPaper.shader` 内实施精确手术级增量（**$\Delta \text{Pass} = 0$，常规表面 $\Delta \text{TexTap} = 0$**）：
1. **全局 Uniform 总线（`Pulp.cginc` 第 20 行后新增）**：
   - `float4 _VolvelleCenter;` `(x0, z0, R, ridgeAmp)`（`w <= 0` 时全屏 1 周期跳过）
   - `float4 _VolvelleAngles;` `(cosMid, sinMid, cosBeta, sinBeta)`
   - `float4 _VolvelleLead;` `(cosLead, sinLead, edgeWidth, inv2Sigma2)`
   - `half4 _VolvelleSeason;` 目标节气权重
   - `float4 _WalkerLampWorld;` `(wickX, wickY, wickZ, eveningIntensity)`
   - `half4 _PaperMoisture;` `(w, H3_w, wickScale, shakeTime)`
   - 共享材质可选常量 `_StockKind`（0=卡纸, 1=草坪, 2=道路, 3=树冠）与局部变体 `#pragma shader_feature_local _SANDWICH_CUTOUT` + `_CutoutGap`。
2. **顶点阶段（`Pulp.cginc:vert` 第 52–86 行）**：
   - 保持 `TurnPaper(v.vertex, v.normal)` 零改动；在取得 `o.world` 后若 `_VolvelleCenter.w > 0`，计算活动前沿距离 $d_{\text{lead}}$ 并叠加钟形纸拱抬升 $\Delta y_{\text{fold}}$ 与法线偏转，随后将第 70–86 行的 `_WalkSeason` 替换为局部混合后的 `localSeason`。
3. **片元阶段（`Pulp.cginc:frag` 第 104–186 行）**：
   - 复用第 104 行已采样的 `weave.b` 计算毛边极坐标扇形权重 $b_{\text{vol}}$ 驱动静态合并草坪/道路的逐片元春秋分界与烫金折痕线；
   - 复用 `weave.r` 结合载具 `p.uv.y`（边缘距离）调制纸翼毛细水渍压暗与 `_Transmit` 增透；
   - 在第 185 行 `shoulder = max(rgb - .9, 0)` **之前**插入 `#ifdef _SANDWICH_CUTOUT` 分支：仅当 `_WalkerLampWorld.w > 0` 时求值 Beer-Lambert 透射 $\mathcal{T}_{\text{BL}}$、视差偏移 $\mathbf{u}_{\text{inner}}$ 与单通道 SDF 柔化剪影并累加琥珀光 $\Delta\mathbf{L}_{\text{sandwich}}$。

### 6.3 文件级改动与新增清单

| 仓库相对路径 | 操作类型 | 宿主类 / `partial class` | 精确职责与零破坏边界 |
| :--- | :---: | :--- | :--- |
| `unity/Assets/Resources/Pulp.cginc` | **修改** | Shared HLSL | 零新增 Pass 注入节气转盘极坐标 SDF、毛细水渍与 `_SANDWICH_CUTOUT` 局部宏背光透射 |
| `unity/Assets/Resources/Card.shader` & `unity/Assets/Resources/CatPaper.shader` | **修改** | `Foldbook/Fibres`, `Foldbook/Turning paper` | 仅声明 `_StockKind`、`_CutoutGap` 与 `#pragma shader_feature_local _SANDWICH_CUTOUT`（不增 Pass，未启宏材质 0 指令增量） |
| `unity/Assets/Exploration/ExploreLights.cs` & `unity/Assets/Campuses/CampusCamera.cs` | **修改** | `ExploreLights`, `CampusCamera` | 同步上传全局 `_WalkerLampWorld`（复用既有 `walker.LampPosition` 与 `_Evening`） |
| `unity/Assets/Community/PaperMoisture.cs` | **新增** | `PaperMoisture`, `IShelterQuery` | 统一复合避雨场 $\mathbb{I}_{\text{dry}} = \max(\mathbb{I}_{\text{shelter}}, \mathbb{I}_{\text{umbrella}})$、食堂蒸汽热羽流场 $Q_{\text{steam}}$ 与精确指数步 ODE 积分器 |
| `unity/Assets/Exploration/ExploreVoyage.cs` | **修改** | `ExploreVoyage` | `Sail()` 耦合 `PaperMoisture.Level` 调制升阻/爬升/松手微沉，强制钳制净空气垫 $h_{\text{top}} + 1.42\text{ m}$（`THM-04`） |
| `unity/Assets/Campuses/PopupMechanismRuntime.cs` | **新增** | `PopupMechanismRuntime : IDisposable` | 驱动 `PullTab`（滑块曲柄 + 空程级联 + 棘轮势阱）、`SeasonalVolvelle`（上传全局 Uniform）、`BacklightCutout`、`CornerDogEar`（$\beta=30^\circ$ 切换 `PaperVolume.Use.Ramp`）、`WetInkTransfer`（Householder 反射 + `!sheet.Wet(..., -0.16f)`）及 `Folio/4` `uint16` 状态同步 |
| `unity/Assets/Campuses/CatSeamNavigator.cs` | **新增** | `CatSeamNavigator` | 落地 `catSeams[]`（`GroundCrease` $0.063\text{ m}$ 钻缝、`EaveHop` 低檐抛物线跃迁、`WindowSill` 窗台蹭课飘字），严格受 `INV-L06/L07` 守卫 |
| `unity/Assets/Tandem/TandemBook.cs` | **修改** | `TandemRecord` | 追加向后兼容单调字段 `public int sealEpoch;`（旧 `edition=1` 无此键时反序列化为 `0`，加载映射 `complete ? 1 : 0`） |
| `unity/Assets/Tandem/EpistolarySemilattice.cs` | **新增** | `EpistolarySemilattice`, `EchoHook`, `CrossCampusEcho` | 实现 `MODEL-03` 跨校软继承并半格 $\mathcal{T}$、安全提取器 $\rho$ 与只读表现投影 $\Pi_c(\boldsymbol{\tau})$（零跨校写入、零跨包 AssetBundle 加载） |
| `unity/Assets/Tandem/YnuChenggongDuo.cs` | **新增** | `YnuChenggongDuoSession`, `GhostFrameAligner`, `ZehuReflectorField`, `ObservatoryOrrery` | 第二卷云大呈贡四幕实景双人主线权威仿真器（龙门道重影磁吸 + 泽湖光锥与天鹅趋光 + 花田/天文台压印联动 + 馀味堂 10 s 合屏快门与晚饭） |
| `unity/Assets/Tandem/Resources/YnuChenggongDuoZh.json` | **新增** | JSON 剧本资源 | 第二卷四幕对白、四分支跨城寒暄（`Default / 热汤 / 米线 / 拼桌`）、3D 特征折线集、餐桌摆件键与晚饭双菜品 |
| `unity/Assets/Community/CampusServices.cs` & `unity/Assets/Community/Resources/ServiceCatalogZh.json` | **修改** | `CampusServices` | `Parse()` 放行已注册双人专卷场景（`Xiasha`, `YnuChenggong`）的 `"Duo"` 模式；`ServiceCatalogZh.json` 升版 `revision: 11` 为 `ynu-chenggong` 增加 `"Duo"` 并在 `CommunityAudit.CheckChenggong` 同步断言 |
| `unity/Assets/Campuses/CampusVisit.cs` | **修改** | `partial class CampusVisit` | 当 `CampusDoor.Mode == CampusMode.Duo` 且 `sheet.name == CampusDoor.YnuChenggong` 时挂载 `YnuChenggongDuoSession` + `CampusPairCamera` |
| `unity/Assets/Campuses/CampusLifeAudit.cs` | **增量扩展（承接 VS-01）** | `CampusLifeAudit`（`#if UNITY_EDITOR`） | 补齐最终全套门禁 `INV-L06/07/08/12/13/18/20`（猫缝抛物线与双图强连通、庇护多边形顶盖率、转盘无交叠、白卡强溯源、版次自愈、双次构建摘要校验）与 `CheckPopupAndYnuDuoSlice()` |

### 6.4 精确 C# / HLSL 公开接口签名

```csharp
// unity/Assets/Community/PaperMoisture.cs
internal interface IShelterQuery
{
    float SampleStaticShelter(Vector3 worldPos);   // Rooms + UnderDeck + shelters[] + PullTab awnings
    float SampleSteamPlume(Vector3 worldPos);      // Canteen serving hatch thermal plumes
}

internal sealed class PaperMoisture
{
    internal float Level { get; private set; }     // w in [0, 1)
    internal float HermiteWeight { get; }          // H3(w) = w^2 * (3 - 2w)
    internal float ClimbRateScale { get; }         // 1 - 0.40 * H3(w) in [0.60, 1.00]
    internal float PassiveSinkSpeed { get; }       // [0, 0.85] m/s (clamped above safe cushion)
    internal float CruiseSpeedScale { get; }       // 1 - 0.18 * H3(w) in [0.82, 1.00]

    internal static bool InsideUmbrellaCone(
        Vector3 samplePos, Vector3 umbrellaCenter, Vector3 umbrellaNormal,
        float umbrellaRadius, Vector3 rainVelocity);

    internal void Step(
        Vector3 worldPos, bool airborne, float rain, float snow, float mist,
        IShelterQuery shelters, bool insideUmbrella, float dt);

    internal void PushGlobals(); // Uploads _PaperMoisture
}

// unity/Assets/Tandem/EpistolarySemilattice.cs
internal enum EchoHook : byte { Default = 0, SharedDishA = 1, SharedDishB = 2, SplitTable = 3 }

internal readonly struct EpistolaryToken
{
    internal readonly int Progress;   // -1 (bot) or [0..8]
    internal readonly int Supper;     // 0..3
    internal readonly int SealEpoch;  // -1 (bot) or >= 0
    internal EchoHook ExtractHook();
    internal static EpistolaryToken Join(in EpistolaryToken a, in EpistolaryToken b);
}

internal static class EpistolarySemilattice
{
    /// <summary>Read-only probe of another campus's TandemRecord; never writes or loads target bundles.</summary>
    internal static EpistolaryToken ProbeReadOnly(string schoolId, string campusId);
    internal static EchoHook ProjectPredecessor(string predecessorSchoolId, string predecessorCampusId);
}
```

```hlsl
// unity/Assets/Resources/Pulp.cginc (Zero-Pass Uniform Bus & Polar Sector SDF)
float4 _VolvelleCenter; // (x0, z0, R, ridgeAmp)
float4 _VolvelleAngles; // (cosMid, sinMid, cosBeta, sinBeta)
float4 _VolvelleLead;   // (cosLead, sinLead, edgeWidth, inv2Sigma2)
half4  _VolvelleSeason; // Target season simplex
float4 _WalkerLampWorld;// (wickX, wickY, wickZ, eveningIntensity)
half4  _PaperMoisture;  // (w, H3_w, wickScale, shakeTime)

inline float VolvelleSectorSdf(float2 worldXZ)
{
    float2 r = worldXZ - _VolvelleCenter.xy;
    float qPar  =  _VolvelleAngles.x * r.x + _VolvelleAngles.y * r.y;
    float qPerp = abs(-_VolvelleAngles.y * r.x + _VolvelleAngles.x * r.y);
    float2 qFold = float2(qPar, qPerp);
    float2 eBeta = _VolvelleAngles.zw;
    float dArc = length(qFold) - _VolvelleCenter.z;
    float proj = clamp(dot(qFold, eBeta), 0.0, _VolvelleCenter.z);
    float dRay = length(qFold - proj * eBeta);
    float sgn  = (qPerp * eBeta.x >= qPar * eBeta.y) ? 1.0 : -1.0;
    return max(dArc, sgn * dRay);
}
```

### 6.5 隔离 `-foldprofile` 无头验收命令与通过判据

```bash
cd open-university-game/unity

# 1. 立体书物理 ODE、零坠毁气垫、节气转盘无交叠、跨城半格交换汇合与呈贡四幕无头仿真
unity run . -- -batchmode -nographics -quit -foldprofile OCCheckVS05Popup -executeMethod CampusLifeAudit.CheckPopupAndYnuDuoSlice

# 2. 全量 20 条不变量 (INV-L01..INV-L20) 与既有审计大满贯
unity run . -- -batchmode -nographics -quit -executeMethod CampusLifeAudit.Check
unity run . -- -batchmode -nographics -quit -executeMethod CampusAudit.Check
unity run . -- -batchmode -nographics -quit -foldprofile OCCheckVS05Comm -executeMethod Letter.CheckCommunity
unity run . -- -batchmode -nographics -quit -foldprofile OCCheckVS05Duo -executeMethod TandemDriver.CheckLetters

# 3. 净室双次确定性发布构建与摘要一致性核验 (INV-L20)
unity build . --target StandaloneOSX --execute-method Bind.Print -buildOutput Build/ReleaseRun1/OrigamiCampus.app
unity build . --target StandaloneOSX --execute-method Bind.Print -buildOutput Build/ReleaseRun2/OrigamiCampus.app
shasum -a 256 Build/ReleaseRun1/OrigamiCampus.app/Contents/Resources/Data/StreamingAssets/CampusDelivery.json \
              Build/ReleaseRun2/OrigamiCampus.app/Contents/Resources/Data/StreamingAssets/CampusDelivery.json
```

- **硬通过判据**：
  1. `PaperMoisture` + `ExploreVoyage` 在暴雨满潮（$w = 1.0$）下验证主动爬升率 $\ge 7.55\text{ m/s}$、湖心松手悬停高度 $\ge h_{\text{top}} + 1.42\text{ m}$（零坠水），进入连廊 $10\text{ s}$ 自然阴干、进入食堂蒸汽羽流 $3.0\text{ s}$ 消散 $> 98.6\%$ 水渍；
  2. `EpistolarySemilattice` 穷举测试下沙与呈贡 2 种顺序及 4 种晚饭选择、卸载下沙 `.campus` 包与重玩改选菜品，验证严格满足 `THM-05`（交换汇合）与 `THM-06`（`Maps/Duo/ynu/ynu-chenggong/` 写入绝不触碰 `Maps/Duo/zjs/xiasha/`）；
  3. `YnuChenggongDuoSession` 无头跑通 4 幕 8 拍（龙门道重影对齐、泽湖光锥显影 + 天鹅引流 + 湖心换位、云山花田压印 + 天文台对星、馀味堂 10 s 合屏快门 + 晚饭盖盒），最终存档 `Foldbook.Tandem.Walk.1.json` 完整落盘；
  4. `Pulp.cginc` 在 macOS Metal、Windows D3D11、WebGL 2.0 目标着色器编译零报错，非激活校区 `_VolvelleCenter.w == 0`、`Pass` 数零增长、DrawCall 增量 $\le 2$；
  5. 两次净室发布构建 `CampusDelivery.json` 中 9 个按需 `.campus` 包（`GdutDxc`, `YnuChenggong`, `ScutGzic`, `GdutLongdong`, `GdutJieyang`, `GdutDongfeng`, `YnuDonglu`, `XisuChangan`, `XisuYanta`）的字节长与 SHA-256 100% 逐字一致，且不含 `CAMPUS_PLAYTEST` 符号。

### 6.6 回归与回滚边界
- **回归守卫**：未勾选 `_SANDWICH_CUTOUT` 的 99% 校园材质零指令膨胀；`_VolvelleCenter.w == 0` 与 `_PaperMoisture.x == 0` 时着色器输出与原 `Pulp.cginc` 逐比特视觉等价；下沙既有双人专卷 100% 保持原逻辑。
- **回滚边界**：物理动词系统由 `<Scene>Life.json` 的 `shelters`/`popups`/`catSeams` 数据驱动，呈贡专卷由 `ServiceCatalogZh.json` `"Duo"` 标记控制，任意子模块均可独立关闭或回退，不伤及 VS-01~VS-04 已交付能力。

---

## 七、五切片工作量估算、风险等级、依赖关系与推荐启动顺序总控表

| 切片编号 | 核心交付物与用户可见高光 | 前置依赖 | 预估工作量（人日） | 工程风险等级与主要风险点 | 关键无头门禁与验收命令 | 推荐启动顺序与立项出口 |
| :---: | :--- | :---: | :---: | :--- | :--- | :--- |
| **`VS-01`** | **折纸校猫剪纸台 + 离线 CV + `OC-CAT-v1` + 12 校驻校猫与守护副卡** | `dev` (`84cb0d01`) | **12 ~ 16 人日**<br>（Blender 池 3d · Codec/CV 4d · 运行时/UI 5d · 审计 2d） | **中（Medium）**<br>① `Atelier` 6 铰链 TNR 水密与叠层抗闪烁精度；<br>② 离线 CV 在复杂草坪/黄昏光下的色卡鲁棒性 | `CampusLifeAudit.CheckCatsSlice`<br>+ `CampusAudit.Check`<br>+ `Letter.CheckCommunity` | **第 1 顺位（立即立项！）**<br>可直接转写为根目录 `docs/spec/campus-cats.md` & `docs/todos/campus-cats.md` |
| **`VS-02`** | **全 12 校零代码双人《周末串门》+ $C^1$ 合屏自拍相机 + `OPM-v1` 明信片** | `VS-01`（复用 `ReedSolomonCodec` 与 `CatCodec`） | **14 ~ 18 人日**<br>（Host 抽象与三心愿 5d · `Hand/4`+合船 4d · $C^1$ 相机 4d · `OPM-v1` 3d） | **中高（Medium-High）**<br>① 12 校 `CampusVisit` 零侵入托管双相机；<br>② 微信二压图单应性配准边界与 `EveningProof` 按键零回归 | `TandemDriver.CheckWeekendVisit`<br>+ `TandemDriver.CheckLetters`<br>+ `EveningProof` (`journey`/`duo`) | **第 2 顺位（可与 VS-03 并行）**<br>立项出口：`docs/spec/weekend-visit-duo.md` |
| **`VS-03`** | **全 12 校《一校三笺》单人微叙事 + 弹出立体书签 + 跨校列车票根** | `VS-01`（复用 `CampusLifeSheet` 与 `CampusMascots`） | **7 ~ 10 人日**<br>（三笺状态机 3d · 票根/书签 2d · 示范校文案与审计 3d） | **低（Low）**<br>零修改复用 `CampusSupper.cs`；唯一注意点是车票钩子严格绑定 `CampusServices.Arrive` 防取消误发 | `CampusLifeAudit.CheckSlipsAndTicketsSlice`<br>+ `CampusAudit.Check` | **第 2 顺位（与 VS-02 并行，低风险速赢）**<br>立项出口：`docs/spec/three-slips-and-tickets.md` |
| **`VS-04`** | **零后端《活字纸鹤传书 `OC-POST-v1`》+ 4.23 MB 打孔八音盒 + 硫酸纸取景框** | `VS-01`（Base32/CRC）+ `VS-02`（`OpmCarrier`） | **10 ~ 13 人日**<br>（`OC-POST` 与 `L0~L5` 4d · 八音盒 DSP/LRU 3d · 矢量取景框 3d · 审计 2d） | **低中（Low-Medium）**<br>WebGL WebAudio 内存与零 `AudioMixer` 约束；`L0~L5` 原始帧无损降级与升格回归 | `CampusLifeAudit.CheckPostAndCompanionSlice`<br>+ `Letter.CheckCommunity` | **第 3 顺位（打通网页端与桌面端社交闭环）**<br>立项出口：`docs/spec/crane-post-and-musicbox.md` |
| **`VS-05`** | **立体书物理动词（微潮 ODE / 拉条 / 转盘 SDF / 背光）+ 云大呈贡第二卷双人主线** | `VS-01` ~ `VS-04` 全部基座 | **18 ~ 24 人日**<br>（Shader 零 Pass 升级 5d · 机关/微潮 ODE 5d · 呈贡四幕主线 8d · 全 20 项审计与双构建 3d） | **高（High）**<br>① `Pulp.cginc` 跨平台（Metal/D3D11/WebGL2）着色器零退化；<br>② 呈贡四幕实景机关在台地与泽湖上的联机同步手感 | `CampusLifeAudit.CheckPopupAndYnuDuoSlice`<br>+ 全量 `INV-L01..L20`<br>+ 双次 `Bind.Print` SHA-256 校验 | **第 4 顺位（重磅版本里程碑压轴）**<br>立项出口：`docs/spec/popup-verbs-and-ynu-duo.md` |

> **总计工作量与交付节奏**：全五切片合计约 **61 ~ 81 人日**（若双线并行推进 `VS-02` 与 `VS-03`，端到端日历周期可压缩至约 **10 ~ 12 周**）。每一切片完成后均可直接面向玩家发布公开小版本，且在启动 **`VS-01`** 当天即可从本文第二章直接切出 `docs/spec/campus-cats.md` 与 `docs/todos/campus-cats.md` 投入编码实现。
