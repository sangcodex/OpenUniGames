# 折纸高校 · 玩法、剧情与形式化建模脑暴库（`brainstorm` 纯文档分支）

English index: [README.md](README.md)

这里是《折纸高校 · Origami Campus》的**纯文档孤立分支（Orphan Docs-Only Branch）**，已同步对齐 `open-university-game` 最新 `dev` 基线 `84cb0d01`（`revision: 10`，**5 所高校 · 12 座实景校区**）。

本分支**不包含任何 Unity 工程代码、三维模型或网页构建产物**，专门在写代码之前把两件事做到极致：
1. **感性发散与十二校区叙事层（`story/` · `cats/` · `gameplay/`）**：把五城跨校重逢、四组老新校区母校纵深线、校园小猫吉祥物认领与上传的人文温度、以及立体书日常微仪式彻底想透；
2. **理性形式化建模与工程切片层（[`models/`](models/README.zh.md)）**：11 卷总计超过 **8,400 行** 直接锚定真实源码与实测包体的数学、几何、着色器、音频 DSP、UI/UX、双人同步、零后端短码、分发治理与五步垂直切片蓝图。

---

## 一、从发散与建模走向可玩代码的四层漏斗

```text
[ brainstorm 纯文档分支 ]
  ├── 创意与十二校区剧本 (story / cats / gameplay)  ── 解决「玩什么、为什么打动校友」
  └── 十一卷形式化建模与切片蓝图 (models/01 ~ 11)   ── 解决「数学/几何/物理/协议/UI/音频/工程上如何零隐患落地」
          │
          ▼  （按 MODEL-11 从 VS-01 逐片切入工作区 specs）
[ 工作区本地 docs/spec & docs/todos ]               ── 每次只锁定能立即跑通并验收的最小切片
          │
          ▼  （编码实现 + CampusAudit / CampusLifeAudit / CheckCommunity / TandemDriver）
[ dev 可玩集成分支 ]                                ── 社区校区 PR 与新玩法切片的实机汇合处
          │
          ▼
[ main 稳定分支 / web 试玩分支 ]                    ── 面向玩家与校友的稳定发布
```

---

## 二、全库导航目录（共 24 份纯 Markdown 文档）

### A. 形式化深度建模与工程切片库（[`models/`](models/README.zh.md) · 11 卷全集）
- **[`models/README.zh.md`](models/README.zh.md) · 形式化建模总导览**
- **[`models/07-cross-model-invariant-and-seam-audit.md`](models/07-cross-model-invariant-and-seam-audit.md) · 跨模型 8 大接缝统一契约与 16 大核心定理速查表（`OC-MODEL-07`）**
- **[`models/11-vertical-slices-engineering-blueprint.md`](models/11-vertical-slices-engineering-blueprint.md) · 五步垂直可玩切片（`VS-01 ~ VS-05`）工程落地总蓝图（`OC-MODEL-11`）**
- **[`models/01-cat-parametric-and-cv-model.md`](models/01-cat-parametric-and-cv-model.md) · 折纸校猫参数化几何、TNR 剪耳水密裁剪、麒麟折尾与离线 $\Delta E_{00}$ 视觉提取（`OC-MODEL-01`）**
- **[`models/02-popup-kinematics-and-shader-model.md`](models/02-popup-kinematics-and-shader-model.md) · 立体书连杆运动学、零贴图节气转盘扇形 SDF、双层背光透射与微潮零坠毁 ODE（`OC-MODEL-02`）**
- **[`models/03-narrative-dag-and-save-model.md`](models/03-narrative-dag-and-save-model.md) · 跨校书信软继承半格、一校三笺自动机、校史白卡/米笺分轨与五域存档绝对隔离（`OC-MODEL-03`）**
- **[`models/04-coop-sync-and-camera-model.md`](models/04-coop-sync-and-camera-model.md) · 双人非对称同步、《周末串门》合成、双桨共振防晕船与 10 秒合屏 $C^1$ 零跳变相机（`OC-MODEL-04`）**
- **[`models/05-zero-backend-codec-and-safety-model.md`](models/05-zero-backend-codec-and-safety-model.md) · 零后端 `OC-POST`/`OC-CAT` 纠错比特帧、`OPM-v1` 八音盒打孔点阵与信息论零隐写安全（`OC-MODEL-05`）**
- **[`models/06-campus-ecosystem-schema-and-audit-model.md`](models/06-campus-ecosystem-schema-and-audit-model.md) · `<Scene>Life.json` 零代码微生态 Schema、20 条无头审计谓词与四档跨平台性能红线（`OC-MODEL-06`）**
- **[`models/08-paper-ui-ux-and-atelier-flow-model.md`](models/08-paper-ui-ux-and-atelier-flow-model.md) · 纸艺 UI/UX、三端交互、折纸校猫剪纸台线框、百校书签书架与 WCAG 无障碍契约（`OC-MODEL-08`）**
- **[`models/09-paper-audio-and-musicbox-model.md`](models/09-paper-audio-and-musicbox-model.md) · 30 音打孔纸带八音盒物理合成、12 校区地域声景矩阵、纸艺 Foley 与 4.23 MB LRU 音频池（`OC-MODEL-09`）**
- **[`models/10-pipeline-distribution-and-community-governance.md`](models/10-pipeline-distribution-and-community-governance.md) · Ed25519 分包分发、WebGL `174 -> 31.86 MiB` 瘦身、官网零后端联动与 PR 四道安全治理（`OC-MODEL-10`）**

### B. 剧情与十二校区世界观全集（[`story/`](story/)）
- **[`story/worldview-and-cast.md`](story/worldview-and-cast.md) · 世界观与群像设定：《未寄出的同学录》**（阿笺本体、四只邮差猫 × 百校驻校猫校门碰鼻交接、实景篇与信封心象篇统合）
- **[`story/duo-anthology.md`](story/duo-anthology.md) · 双人跨校主线长卷（第一至四卷）：《第三副筷子》**（浙工商下沙《末班车前》→ 云大呈贡《把星星拍进去》→ 西外长安《三种语言的慢点吃》→ 广工大学城《未完赛的下半场》）
- **[`story/solo-three-slips.md`](story/solo-three-slips.md) · 单人百校叙事框架：《一校三笺》与校史馆「白卡 × 米笺」双色制度**
- **[`story/twelve-campus-lore-and-fifth-volume.md`](story/twelve-campus-lore-and-fifth-volume.md) · 十二校区全景补完与第五卷《廊桥第九盏灯》**（华工广州国际校区四幕剧本、四组老新校区母校纵深双页联动、全 12 校区实库校验《一校三笺》与 18 只首批示范校猫及纸松鼠小邻居）

### C. 校园小猫吉祥物认领与上传共创（[`cats/`](cats/)）
- **[`cats/mascot-claiming-and-upload.md`](cats/mascot-claiming-and-upload.md) · 校园小猫吉祥物认领、本地照片转折纸配方与三态学籍（在读驻校 / 毕业领养 / 纸上长留）**
- **[`cats/cat-gameplay-and-asymmetry.md`](cats/cat-gameplay-and-asymmetry.md) · 人猫异构双动线：猫缝屋檐、蹭课旁听、碰鼻换情报与四时辰作息**

### D. 立体书核心机制、双人串门与社区积木（[`gameplay/`](gameplay/)）
- **[`gameplay/papercraft-verbs.md`](gameplay/papercraft-verbs.md) · 立体书交互动词库**（纸拉条、局部改季转盘、对折拓印、夜灯双层背光戏、连廊避雨烘干）
- **[`gameplay/micro-rituals.md`](gameplay/micro-rituals.md) · 校园日常微缩仪式**（硫酸纸速写《岁月重影》、打孔纸带八音盒混音、跨届旧借书卡、初夏毕业季纸箱摊）
- **[`gameplay/visiting-duo-and-post.md`](gameplay/visiting-duo-and-post.md) · 全校区零代码双人《周末串门》与零后端《活字纸鹤传书》**
- **[`gameplay/community-life-kit.md`](gameplay/community-life-kit.md) · 开源共创 JSON 积木、四梯队孵化路线图与淘汰池（Anti-Goals）**

---

## 三、维护约定

1. **只放文档**：本分支严禁拷入 `unity/`、`web/`、`.blend`、`.campus` 或任何二进制构建包。
2. **严守内容安全与零本机路径底线**：即便是脑暴草稿、数学算例与校猫示例，也绝不记录任何涉密或敏感院系信息、未脱敏实拍原图或本机绝对路径。
3. **收敛进 `spec` 再动代码**：当选定 `VS-01 ~ VS-05` 中某一片立项时，先在工作区 `docs/spec/<slug>.md` 与 `docs/todos/<slug>.md` 定好契约，再在 `dev` 落地可运行真代码。
