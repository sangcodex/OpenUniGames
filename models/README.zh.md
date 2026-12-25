# 形式化深度建模规格库（`models/` · 11 卷全集）

返回分支总览：[../README.zh.md](../README.zh.md)

如果说 [`story/`](../story/)、[`cats/`](../cats/) 与 [`gameplay/`](../gameplay/) 回答的是**“玩什么、为什么动人”**，那么本目录（`models/`，共 11 卷约 **8,400 行**）回答的就是**“在数学、几何、着色器、DSP 声学、UI/UX 线框、网络协议、比特编码、分发治理、存档拓扑与 C# 工程切片上，如何严丝合缝地把它建出来且零隐患运行”**。

所有建模均直接锚定 `open-university-game/unity`（最新 `dev` 基线 `84cb0d01` · `revision: 10` · **5 所高校 12 座实景校区**）与 `origami-campus-site` 的真实源码量纲与实测包体。

---

## 文档矩阵与推荐阅读路径

建议先读 **`07` 跨模型统一契约与十六大定理总表** 及 **`11` 五步垂直切片工程蓝图**，再按需深入各专卷：

| 编号 | 建模规格书 | 对齐的真实工程基线 | 核心形式化产出 |
| --- | --- | --- | --- |
| **总纲**<br>`MODEL-07` | **[`07-cross-model-invariant-and-seam-audit.md`](07-cross-model-invariant-and-seam-audit.md)**<br>跨模型接口统一契约与全局不变量交叉审计 | 全模块 8 大跨边界接缝 · `dev 84cb0d01` | 统一 `38b` 视觉核 $\leftrightarrow$ `160b OC-CAT-v1` 双射、12 校 `campus_id` 冻结号段、施密特 LOD 迟滞、人猫孔径不等式链、复合避雨场三向耦合与 `THM-01~16` 速查表 |
| **落地蓝图**<br>`MODEL-11` | **[`11-vertical-slices-engineering-blueprint.md`](11-vertical-slices-engineering-blueprint.md)**<br>五步垂直可玩切片（`VS-01 ~ VS-05`）工程落地总蓝图 | `Letter.cs` · `CampusServices.cs` · `PlayerProfile.cs` · `Bind.cs` | 规避 5 处真实源码工程暗礁（程序集可见性、`CampusServices.Parse` 回归锁、`EveningProof` 槽位保护等），精确编排 `VS-01~VS-05` 文件级改动、C# 签名与 `-foldprofile` 无头验收命令 |
| **校猫几何与视觉**<br>`MODEL-01` | **[`01-cat-parametric-and-cv-model.md`](01-cat-parametric-and-cv-model.md)**<br>折纸校猫参数化几何、离线视觉提取与异构生态模型 | `craft.py` · `north_yeye_*.py` · `evening_cats.py` · `Footprints.cs` | `SWAP` 对合变换、防闪烁嵌入式纸厚步进、TNR 剪耳水密裁剪（$V-E+F=2$）、麒麟尾三段 Z 铰链动力学、原图零外发 $\Delta E_{00}$ 15 色提取树与猫缝孔径窗口 |
| **立体书物理**<br>`MODEL-02` | **[`02-popup-kinematics-and-shader-model.md`](02-popup-kinematics-and-shader-model.md)**<br>立体书机关运动学与纸艺着色器物理模型 | `Linkages.cs` · `MovingPaper.cs` · `Pulp.cginc` · `PassageTuning.json` | Euclid 勾股盒折、球面 V 折、拉条棘轮回弹、零贴图保持静态合批的节气转盘极角 SDF、折坡临界角 $\beta<45^\circ$ 定理、双层背光透射与微潮零坠毁 ODE |
| **叙事与存档**<br>`MODEL-03` | **[`03-narrative-dag-and-save-model.md`](03-narrative-dag-and-save-model.md)**<br>跨校叙事图代数与多校区存档隔离模型 | `LocalRecords.cs` · `CampusServices.cs` · `CampusSupper.cs` | 跨校软继承纤维化并半格（Church-Rosser 顺序无关汇合证明）、《一校三笺》乘积自动机、校史白卡/米笺不交和类型、五域正交存档树与跨校绝对隔离主定理 |
| **双人与合屏**<br>`MODEL-04` | **[`04-coop-sync-and-camera-model.md`](04-coop-sync-and-camera-model.md)**<br>双人非对称协作、同步协议与动态合屏相机模型 | `TandemGame.cs` · `TandemDriver.cs` · `TandemScene.cs` · `Skiff.cs` | 无语音 `6b` 边缘压印信道、30Hz `Hand/4 & Folio/4` 联合锁、《周末串门》三心愿合成与双桨高斯共振防晕船 ODE、10 秒自拍像素级 $C^1$ 零跳变合屏相机、三城专属机关几何解算 |
| **短码与安全**<br>`MODEL-05` | **[`05-zero-backend-codec-and-safety-model.md`](05-zero-backend-codec-and-safety-model.md)**<br>零后端编码协议、打孔点阵承载与信息论安全模型 | `CampusCatalog.cs` · `ServiceCatalogZh.json` · 内容安全底线 | 零尾填充 `OC-POST`（`120b/24字`）与 $\text{RS}(20,16)$ 自愈 `OC-CAT`（`160b/32字`）、抗微信二压 `OPM-v1` $8\times 24$ 亮度点阵、`L0~L5` 未装包降级自动升格、$C_{\text{free-text}}=0$ 与猫窝隐私证明 |
| **微生态与审计**<br>`MODEL-06` | **[`06-campus-ecosystem-schema-and-audit-model.md`](06-campus-ecosystem-schema-and-audit-model.md)**<br>百校可插拔微生态 Schema、性能预算与自动化审计模型 | `CampusAudit.cs` · `CommunityAudit.cs` · `XisuChanganPlan.json` | `JsonUtility` 原生 `<Scene>Life.json` 八大零代码积木、20 条一阶逻辑无头审计谓词 `INV-L01~L20`、实测 `.folio` 四档性能红线与 `05` 多 Agent 并行流水线 |
| **纸艺 UI/UX**<br>`MODEL-08` | **[`08-paper-ui-ux-and-atelier-flow-model.md`](08-paper-ui-ux-and-atelier-flow-model.md)**<br>纸艺 UI/UX、三端交互与剪纸台/百校选校模型 | `ReaderCard.cs` · `ServicePicker.cs` · `TouchDeck.cs` · `TouchFrame.cs` | `1280×720` 无重叠折纸校猫剪纸台线框与智能视角联锁、攻克 32 校上限的百校 $O(1)$ 虚拟化书签书架、四大文具覆盖层、WCAG 2.1（严禁 `BrassInk` 作正文）与 14 条 `ACC` 断言 |
| **音频与 DSP**<br>`MODEL-09` | **[`09-paper-audio-and-musicbox-model.md`](09-paper-audio-and-musicbox-model.md)**<br>程序化打孔纸带八音盒与纸艺声学 DSP 模型 | `VisitSound.cs` · `CampusAudio.cs` · `SoundImport.cs` · `VisitAudio.json` | 30 音欧拉-伯努利悬臂钢梳物理合成、`< 240 B` Base64 打孔乐谱、12 校区专属地域调式与 24 条零版权环境声带、`-18 LUFS` 22.05kHz 双线性 K 计权、4.23 MB 3 槽 LRU 零泄漏池 |
| **分发与治理**<br>`MODEL-10` | **[`10-pipeline-distribution-and-community-governance.md`](10-pipeline-distribution-and-community-governance.md)**<br>多端分发、WebGL 瘦身、官网联动与社区 PR 治理模型 | `CampusPackages.cs` · `CampusBuild.cs` · `origami-campus-site/src/` | Ed25519 离线验签热追加、实测解包攻克 WebGL `174.07 MiB -> 31.86 MiB` + Safari 防 OOM 单峰护栏、官网零后端 `/cat-studio.html` & `/postcard.html#` 联动与四道 PR 安全门禁/24h 撤包协议 |
