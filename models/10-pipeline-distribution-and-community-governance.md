# 百校多端分发、WebGL 首屏瘦身、官网零后端联动与社区 PR 安全治理模型（`MODEL-10`）

> **文档编号**：`MODEL-10`  
> **对齐基线**：`open-university-game` `dev` 分支（`84cb0d01`，Unity `6000.7.1f1`，`ServiceCatalogZh.json` `schema: 3, revision: 10`，5 所高校 · 12 个校区）与官网静态站仓库 `origami-campus-site`（TypeScript `5.9` + Vite `6.4` MPA 零后端架构）  
> **前置模型依赖**：严格对齐 `MODEL-01`（`CatPaperRecipe` 16 色 CIELAB $\Delta E_{00}$ 离线视觉提取）、`MODEL-05`（`OC-POST-v1` `120b` / `OC-CAT-v1` `160b + RS(20,16)`、`OPM-v1` 打孔点阵与 `L0~L5` 降级代数）、`MODEL-06`（`<Scene>Life.json` 八大微生态插槽、`INV-L01~L20` 与 `archivalExhibits` 白卡/留白占页协议）及 `MODEL-07`（跨模型统一权威契约）。

---

## 零、现役代码基线实测诊断与百校演进瓶颈审计

在建立百校分发、WebGL 瘦身、官网生态联动与开源安全治理模型之前，先对当前 `open-university-game`（`revision: 10`）与 `origami-campus-site` 真实工程基线进行逐项定量诊断，确立所有建模约束的经验起点：

| 诊断维度 | 现役代码 / 产物实测基线 | 制约「百校共创与多端流式传播」的核心结构性瓶颈 | 本文档对应解耦章节 |
| :--- | :--- | :--- | :---: |
| **校区目录规模上限** | `unity/Assets/Community/CampusServices.cs` 校验 `c.services.Length is <1 or >32`，`ServiceCatalogZh.json` 现为 `revision: 10`（5 校 12 区：浙工商大 3 区内置、广工 4 区 + 云大 2 区 + 华工 1 区 + 西外 2 区 `download: true`） | 硬编码 `32` 校区上限直接阻断百校接入；`ServiceCatalogZh.json` 与 `StreamingAssets/CampusDelivery.json` 均为编译期冻结静态文件，新增合规高校被迫强制玩家重装主程序 | **第一章** |
| **分包命名与跨平台短板** | `unity/Assets/Community/CampusCatalog.cs` 定义 `FileEntry.Name => scene + "-" + digest + ".campus"`（64 位完整哈希，无平台段）；`unity/Assets/Community/CampusPackages.cs` 第 34 行对 `isMobilePlatform \|\| RuntimePlatform.WebGLPlayer` 直接 `return`；`unity/Assets/Editor/MobileBuild.cs` 将全部 `SavedScenes()` 一次性打入 APK/IPA | 跨平台同目录分发发生文件名碰撞；iOS/Android/WebGL 均无法按需加载 `.campus` 包；缺乏 HTTP Range 断点续传、退避重试与旧版缓存垃圾回收（GC） | **第一章** |
| **WebGL 174 MiB 首屏痛点** | 现役 `web/Build/` 实测 **46 个 `.js` 文件共 `182,521,664 B`（`174.07 MiB`）**：底层 Gzip 载荷仅 `130.55 MiB`（`dataUrl` `121.32 MiB` + `codeUrl` `9.15 MiB` + `frameworkUrl` `0.08 MiB`），却被 Base64 `.js` 包装膨胀 $+33.3\%$；`OrigamiCampus.app` 中 `sharedassets1~3` 占 `373 MB`，`resources.assets.resS` 高达 `166 MB`（`StationeryImport.cs` 未压 `RGBA32`、`Stocks.cs` 未压 `RGB24`、`NotoSansCJKsc-Regular.otf` `16 MB`、`Sound/Score` `78 MB` WAV） | 首次打开即阻塞下载 `174 MiB` 且触发 JS 线程 `pako` 软解压与多份内存拷贝；未开启引擎模块深度裁剪、Brotli 原生预压与切校单峰卸载，Safari / 移动浏览器高概率 OOM 崩溃 | **第二章** |
| **官网与游戏零联动孤岛** | `origami-campus-site/` 现有 6 个纯静态页（`index/play/online/download/join/contact`）；`origami-campus-site/src/online-page.ts` 仅裸嵌 `<iframe>`；`origami-campus-site/src/releases.ts` 仅拉取静态 `releases.json` | 微信/小红书分享的 `OC-POST-...` 与 `OC-CAT-...` 缺少 1 秒秒开的零后端浏览落地页；校友共创校猫仍需本地跑环境，缺少浏览器离线剪纸台与 `MODEL-06` PR 片段生成器 | **第三章** |
| **社区 PR 合规与下架机制** | `unity/Assets/Campuses/CampusAudit.cs` 与 `unity/Assets/Community/CommunityAudit.cs` 已覆盖单机几何与存档测试，`README.zh.md` 确立了涉密零容忍与 `aixiasang@163.com` 权利人反馈入口 | 缺少自动化 L1 静态图像/EXIF/路径/涉密/校徽拦截、L2 `CampusLifeAudit`（`INV-L01~L20`）CI 门禁、L3 视觉巡检+双次确定性构建凭证，以及 24 小时无损撤包与留白占页协议 | **第四章** |

---

## 一、百校 `.campus` 分包多平台 HTTPS 分发与免升级目录签名模型

### 1.1 跨平台五端分发拓扑与内容寻址缓存规范（`manifest-v4.json`）

为支撑从当前 `revision: 10`（5 校 12 区）平滑演进至 **100+ 所高校、300+ 个校区** 且全平台共享同一静态 HTTPS 对象存储（无需任何动态业务后端或数据库），定义统一的 **v4 内容寻址静态分发拓扑**。

#### （1）突破 32 校区上限与稳定数值编号冻结

将 `unity/Assets/Community/CampusServices.cs` 的硬上限 `32` 升级为 `schema: 4` 规范上限 **`1023`**，与 `MODEL-05` §2.1 中 `OC-POST` / `OC-CAT` 帧头的 `14-bit campus_id` 官方保留区间 $[1, 1023]$ 形成精确 $1:1$ 双射（社区未合入分支继续落于 $[1024, 16383]$ 确定性 FNV-1a 哈希段）。现役 `revision: 10` 的 12 座校区按既有顺序永久冻结为 `campusNumericId = 1..12`（永不复用、永不重排）。

#### （2）五平台规范标签（`PlatformTag`）与不可变内容寻址文件名

Unity AssetBundle 的序列化布局与纹理压缩格式（BC7 / ASTC / ETC2）及图形后端（Metal / D3D11 / WebGL2 / Vulkan）强耦合，必须将平台维度纳入内容寻址文件名。升级 `unity/Assets/Community/CampusCatalog.cs` 中 `CampusDelivery.FileEntry.Name`：

$$\texttt{ArtifactName} = \texttt{<Scene>-<platform>-<sha256\_12>.campus} \quad \big(\text{WebGL 可选预压后缀 } \texttt{.br}\big)$$

| `PlatformTag` 枚举值 | 对应 Unity `BuildTarget` | 压缩格式与加载管线 | 纹理默认覆写格式 | 典型单校 `.campus` 预算目标 |
| :--- | :--- | :--- | :--- | :---: |
| `macos-universal` | `StandaloneOSX` | Chunk-Based LZ4HC (`StrictMode`) + `LoadFromFileAsync` | BC7 / Uncompressed UI | $\le 24.0\text{ MiB}$ |
| `win-x64` | `StandaloneWindows64` | Chunk-Based LZ4HC (`StrictMode`) + `LoadFromFileAsync` | BC7 / DXT5 | $\le 24.0\text{ MiB}$ |
| `webgl-br` | `WebGL` | Chunk-Based LZ4 + 静态 Brotli-11 (`.br`) + IndexedDB 持久化 | ASTC 6x6 / ETC2 / KTX2 | $\le 11.5\text{ MiB}$ (Brotli) |
| `ios-arm64` | `iOS` | Chunk-Based LZ4HC + `LoadFromFileAsync` (`Application.persistentDataPath`) | ASTC 6x6 (Metal) | $\le 20.0\text{ MiB}$ |
| `android-arm64` | `Android` | Chunk-Based LZ4HC + `LoadFromFileAsync` (`Application.persistentDataPath`) | ASTC 6x6 / ETC2 | $\le 20.0\text{ MiB}$ |

> **12 位十六进制摘要防碰撞定量核算**：文件名中 `<sha256_12>` 取完整 256-bit SHA-256 摘要的前 12 位小写十六进制（$48\text{ bits}$，空间大小 $2^{48} \approx 2.815 \times 10^{14}$）。由于文件名已受 `<Scene>-<platform>-` 命名空间隔离，同一校区同一平台的历史迭代版次 $m \le 20$ 时，生日碰撞概率上界为：
> $$P_{\text{coll}}(m=20) \le \frac{m(m-1)}{2 \cdot 2^{48}} \approx 6.75 \times 10^{-13}$$
> 同时，`manifest-v4.json` 仍强制携带完整 64 字符 `sha256` 字段，客户端下载落盘时执行**完整 256-bit 逐字节摘要校验**，兼具短 URL 可读性、CDN 永久不可变缓存键与 $2^{-256}$ 密码学完整性保证。

#### （3）静态 CDN / 对象存储零后端目录树与 HTTP 缓存头契约

```text
https://<static-cdn-origin>/origami-campus/v4/
├── abi/
│   └── u6000.7-abi4/
│       ├── manifest-v4.json              # Cache-Control: public, max-age=300, stale-while-revalidate=86400
│       ├── manifest-v4.json.sig          # 独立 64B Ed25519 原始/Base64 签名 + keyId 头
│       └── key-rotation.json.sig         # 可选：冷备根公钥签发的轮换凭证
├── packs/
│   ├── macos-universal/
│   │   └── XisuChangan-macos-universal-ecbdc32daa91.campus   # Cache-Control: public, max-age=31536000, immutable
│   ├── win-x64/
│   ├── webgl-br/
│   │   └── XisuChangan-webgl-br-7a41d0f9c28e.campus.br       # Content-Encoding: br, immutable
│   ├── ios-arm64/
│   └── android-arm64/
├── meta/
│   └── xisu-changan-pack-9f12a8c4e01b.json                   # Packs-v3 文案包内容寻址镜像 (immutable)
└── life/
    └── xisu-changan-life-3d84b17f5c02.json                   # MODEL-06 <Scene>Life.json 伴随包 (immutable)
```

#### （4）`manifest-v4.json` 完整契约结构（对齐 `revision: 10`）

```json
{
  "schema": 4,
  "abiTag": "u6000.7-abi4",
  "unityVersion": "6000.7.1f1",
  "manifestSeq": 1004,
  "catalogRevision": 10,
  "issuedAt": "2026-12-25T06:00:00Z",
  "expiresAt": "2027-01-25T06:00:00Z",
  "keyId": "ed25519-release-2026a",
  "installTimeout": 120,
  "mirrors": [
    "https://packs.origamicampus.example/v4/",
    "https://mirror-cn.origamicampus.example/v4/"
  ],
  "revokedDigests": [],
  "campuses": [
    {
      "campusNumericId": 11,
      "id": "xisu-changan",
      "schoolId": "xisu",
      "school": "西安外国语大学",
      "campus": "长安校区",
      "scene": "XisuChangan",
      "region": 0,
      "since": 9,
      "modes": ["Explore"],
      "download": true,
      "takedownState": "active",
      "minClientSemver": "0.9.0",
      "description": "穿教学连廊看樱花与银杏，泛舟明德湖，远眺终南山。",
      "highlights": "多语种图书馆   /   樱花与银杏   /   明德湖",
      "art": "EastGate",
      "packMeta": {
        "path": "meta/xisu-changan-pack-9f12a8c4e01b.json",
        "sha256": "9f12a8c4e01b...",
        "length": 14820,
        "branch": "campus/xisu-changan"
      },
      "lifeMeta": {
        "path": "life/xisu-changan-life-3d84b17f5c02.json",
        "sha256": "3d84b17f5c02...",
        "length": 18432,
        "schema": 1,
        "edition": 1
      },
      "artifacts": {
        "macos-universal": {
          "file": "packs/macos-universal/XisuChangan-macos-universal-ecbdc32daa91.campus",
          "sha256": "ecbdc32daa91777c3e7b8b86b15cad0db733f1f2e04bd79f2d2a6c2385f800b9",
          "length": 22481920,
          "wireLength": 22481920,
          "encoding": "identity"
        },
        "webgl-br": {
          "file": "packs/webgl-br/XisuChangan-webgl-br-7a41d0f9c28e.campus.br",
          "sha256": "7a41d0f9c28e...",
          "rawSha256": "4b90c512a117...",
          "length": 15204352,
          "wireLength": 10380902,
          "encoding": "br"
        }
      }
    }
  ]
}
```

> **免重装热追加新高校的 ABI 安全边界**：客户端仅允许在 `manifest.abiTag == Client.AbiTag` 且 `campus.minClientSemver <= Client.Semver` 时热挂载新合入的高校包。之所以能够零主程序升级热追加，源于《折纸高校》架构的天然优势：**来访校区包内不包含任何新增 C# 程序集或自定义 MonoBehaviour 脚本**，完全由主程序内置的 `CampusVisit`、`PaperModel`、`CampusSheet` 与 `MODEL-06` 声明式 `<Scene>Life.json` 引擎驱动！若某新校未来引入了全新 C# 引擎特性，则提升 `minClientSemver` 或切至 `u6000.7-abi5` 桶，旧客户端在选校列表温和显示“新版折纸引擎解锁此校”，绝不强行加载引发 TypeTree 反序列化崩溃。

---

### 1.2 离线可验证的 Ed25519 维护者签名目录机制（Zero-Server Trust Root）

当前 `unity/Assets/Community/CampusPackages.cs` 之所以安全，是因为文件摘要索引 `StreamingAssets/CampusDelivery.json` 在编译期随主程序封装，攻击者无法篡改。当演进为从公开静态 CDN 拉取 `manifest-v4.json` 热追加百校包时，必须以密码学手段在无中心认证服务器下保持同等乃至更强的信任闭环。

#### （1）威胁模型与加密信任根设计

| 威胁向量 | 攻击面描述 | 形式化防御机制 |
| :--- | :--- | :--- |
| **$\mathcal{A}_1$ · 中间人 / CDN 账号劫持替换包** | 攻击者劫持镜像站或 CDN 桶，下发篡改目录或将某校 `.campus` 替换为恶意/违规场景包 | **内置 Ed25519 公钥离线验签** + 目标包全量 256-bit `sha256` 校验 + 加载前 `GetAllScenePaths()` 单场景白名单断言 |
| **$\mathcal{A}_2$ · 目录回滚 / 重放攻击（Freeze/Rollback）** | 攻击者向客户端重放一份过去合法签名、但包含已被下架违规校区的旧 `manifest-v4.json` | **本地单调递增序号水印 $S_{\text{high}}$**（拒绝 `manifestSeq < S_high`）+ `expiresAt` 30 天滚动窗口限制（联网态强制校验过期） |
| **$\mathcal{A}_3$ · 发布私钥泄露或交接轮换** | 常用发布签名私钥需年度轮换或意外暴露 | **双层密钥分离（Online Release Key + Offline Cold Root Key）**：主程序同时内置活跃发布公钥 $PK_{\text{rel}}$ 与离线冷备根公钥 $PK_{\text{root}}$；仅 $PK_{\text{root}}$ 可签发 `key-rotation.json` 吊销旧发布钥并激活新钥 |
| **$\mathcal{A}_4$ · URL 注入 / SSRF / 路径穿越** | 恶意配置试图将 `file` 指向 `../../`、非 HTTPS 域或带凭据/查询串的第三方地址 | 沿袭并强化 `CampusPackages.cs:79-103` 的严格 URI 规范化检验：仅允许 `https://`（开发测试宏 `CAMPUS_PLAYTEST` 才豁免回环）、禁止 `UserInfo`/`Query`/`Fragment`/`..`，相对路径强制匹配 `\A(packs|meta|life)/[A-Za-z0-9._/-]+\z` |

#### （2）域分离规范化签名协议（Domain-Separated Ed25519 over RFC 8785 JCS）

发布流水线签名时，不对易受缩进/键序差异影响的原始 JSON 字符串直接签名，而是执行 RFC 8785（JSON Canonicalization Scheme, JCS）规范化后再附加域分离前缀计算 SHA-256 摘要并签发 **Ed25519（RFC 8032）** 64 字节签名：

$$\sigma = \operatorname{Ed25519\_Sign}_{SK}\Big(\texttt{"ORIGAMI-CAMPUS-MANIFEST-V4\textbackslash n"} \;\|\; \text{SHA256}\big(\operatorname{JCS}(\text{manifest-v4.json})\big)\Big)$$

客户端离线验签核心不变量：
1. **零原生库依赖**：在 C# 托管层实现经 RFC 8032 官方测试向量验证的纯算法 `Ed25519Verify`（`< 400` 行无非托管 DLL，在桌面、iOS IL2CPP、Android 与 WebGL Wasm 上行为比特级一致，单次验签 $< 0.6\text{ ms}$）；
2. **签名信封结构 `manifest-v4.json.sig`**（固定 JSON，`< 300 B`）：
   `{"alg":"Ed25519","keyId":"ed25519-release-2026a","manifestSeq":1004,"digestSha256":"...","sigBase64":"..."}`
3. **离线断网零降级原则**：若玩家处于无网络环境（或校园网认证页劫持返回 HTTP 200 HTML 误导响应），`VerifySignature` 立刻拦截非法载荷，客户端**零报错静默回退至上一次已验签并持久化于本地的 `manifest-cached.json`**（首次安装断网则回退内置 `StreamingAssets/manifest-v4-stock.json`），所有已缓存校区与内置三校区 100% 可离线游玩！

#### （3）`THM-D1`：离线目录验签抗篡改与防回滚定理

> **定理 `THM-D1`（Zero-Server Manifest Authenticity & Monotonicity）**：设客户端内置只读根公钥集合 $\mathcal{K}_{\text{trust}} = \{PK_{\text{rel}}, PK_{\text{root}}\}$，本地持久单调高水位序号为 $S_{\text{high}} \ge S_{\text{stock}}$。在 Ed25519 存在不可伪造性（EUF-CMA）与 SHA-256 抗碰撞假设下，对于任意掌控全部网络链路与 CDN 存储桶的敌手，其构造未经维护者签名或序号倒退的目录 $M^*$ 并诱使客户端加载任意未授权 `.campus` 包的概率满足：
> $$\Pr\big[\operatorname{Accept}(M^*) = \top\big] \le \operatorname{Adv}_{\text{Ed25519}}^{\text{EUF-CMA}}(\lambda) + \operatorname{Adv}_{\text{SHA256}}^{\text{Coll}}(\lambda) + \text{negl}(\lambda) < 2^{-126}$$
> 且任何被合法目录接收的 `.campus` 场景包均被 `GetAllScenePaths()` 强制约束为唯一 `Assets/Scenes/<Scene>.unity` 且零新增可执行程序集，攻击面在密码学意义上与编译期硬编码索引等价。 $\blacksquare$

---

### 1.3 弱网断点续传、退避重试状态机与缓存垃圾回收（GC）模型

#### （1）断点续传协议与指数退避全抖动重试

针对高校宿舍晚高峰校园网、移动热点及跨运营商 CDN 波动，重构 `CampusPackages.Transfer` 传输核：

1. **原子断点续传（HTTP `Range` + `If-Range` / `ETag` 保护）**：
   - 下载写入确定性临时路径 `<Cache>/<ArtifactName>.part`（取消沿用旧代码每次生成随机 `Guid` 导致中断字节白费的问题，改以进程内单写锁保护同一目标文件）；
   - 续传前读取已存在 `.part` 的字节偏移量 $o = \operatorname{FileLength}(\text{part})$：若 $0 < o < L_{\text{expected}}$，发送 `Range: bytes=o-` 与 `If-Range: "<sha256_12>"`；
   - 若服务端返回 `206 Partial Content` 且 `Content-Range` 起始字节精确等于 $o$、总长等于 $L_{\text{expected}}$，使用 `DownloadHandlerFile(part, append: true)` 续写；若返回 `200 OK` 或 `416`，截断 `.part` 从字节 `0` 重新下载，并硬限制总接收字节 $\le L_{\text{expected}}$（继承 `CampusPackages.cs:110` 防超长包炸盘保护）。
2. **错误分级与全抖动指数退避（Full-Jitter Exponential Backoff）**：
   - **可重试瞬态故障**（TCP 断开、DNS 临时超时、`HTTP 408 / 429 / 500 / 502 / 503 / 504`、零字节卡顿超过 `stallTimeout = 15 s`）：最多重试 $K_{\max} = 5$ 次（若配置了备用镜像 `mirrors[1]`，在第 3 次失败后自动无缝切换至镜像源继续 `Range` 续传！），第 $k$ 次退避等待时长服从：
     $$\Delta t_k \sim \operatorname{Uniform}\!\Big(0,\; \min\big(24.0\text{ s},\; 1.2\text{ s} \cdot 2^{k}\big)\Big), \quad k \in \{0, 1, 2, 3, 4\}$$
   - **不可重试硬错误**（`HTTP 403 / 404 / 410 Gone`、Ed25519 验签失败、整包 SHA-256 校验连续 2 次不匹配、磁盘空间不足）：立即短路中止，清理损坏 `.part`，并向 `ServicePicker` 返回可读中文状态码（如 `410 Gone` 触发重新拉取最新 `manifest-v4.json`）。

#### （2）客户端分发、验签与缓存生命周期状态机

```mermaid
stateDiagram-v2
    [*] --> Idle : 启动 Cover / 加载本地已验签目录
    Idle --> ManifestSync : 打开选校面板或距上次同步 >= 5min
    ManifestSync --> VerifySig : 收到 HTTPS 200 manifest + sig
    ManifestSync --> OfflineFallback : 断网 / 超时 / 5xx
    OfflineFallback --> Idle : 保留本地已验签缓存目录 (零报错)

    VerifySig --> RejectManifest : Ed25519 失败 或 manifestSeq 低于 S_high
    RejectManifest --> OfflineFallback : 告警丢弃，绝不覆写缓存
    VerifySig --> CommitManifest : 验签通过 且 单调递增
    CommitManifest --> CacheGC : 应用 revokedDigests 与目录更新
    CacheGC --> Idle : 异步回收过期旧哈希包与僵尸 .part

    Idle --> CacheProbe : 玩家选择未挂载校区
    CacheProbe --> MountBundle : 本地命中且 SHA-256 验证通过
    CacheProbe --> RangeDownload : 未命中或损坏 (保留合法 .part 偏移)

    RangeDownload --> BackoffWait : 瞬态网络中断 / 5xx / 15s 零进展
    BackoffWait --> RangeDownload : Full-Jitter 退避到期 (第 3 次切备用镜像)
    BackoffWait --> Failed : 重试超过 5 次耗尽
    RangeDownload --> Cancelled : 玩家按 Esc / G 主动取消
    RangeDownload --> VerifyArtifact : 下载字节等于 expectedLength

    VerifyArtifact --> RangeDownload : 首次 SHA-256 失配 (删 .part 重试一次)
    VerifyArtifact --> Failed : 二次失配 或 410/404 硬错
    VerifyArtifact --> AtomicCommit : SHA-256 全量 256b 一致

    AtomicCommit --> MountBundle : File.Replace 原子替换 / IndexedDB 事务提交
    MountBundle --> Failed : 场景路径不匹配唯一白名单 Scene.unity
    MountBundle --> PendingReady : 挂载校验通过 (WebGL 先切 Transit 卸旧包)
    PendingReady --> ActiveScene : CampusServices.Arrive(scene)
    ActiveScene --> Idle : 卸载旧包 + 触发配额 GC

    Cancelled --> Idle : 保留 .part 供下次续传并释放临时句柄
    Failed --> Idle : 界面温和提示 + 回退下沙按钮
```

#### （3）旧版与僵尸缓存确定性垃圾回收（Deterministic Cache GC）

当百校迭代至数百次修订时，缺乏 GC 将导致玩家设备被陈旧哈希包缓慢撑爆。设计 **三阶段安全 GC 策略**：

1. **只删白名单隔离目录**：GC 扫盘路径硬编码锁定为 `Path.Combine(LocalRecords.Root, "Services", "CampusPacks")`（桌面/移动）与独立 IndexedDB ObjectStore `OrigamiCampusPacks_v4/bundles`（WebGL）。
2. **三类清理优先级（严格串行）**：
   - **P0（合规吊销即刻清除）**：命中 `manifest.revokedDigests[]` 或 `takedownState == "removed"` 的本地包，若当前未挂载则即刻删除；若正在游玩则待退出至 `Cover` 后第一时间清除；
   - **P1（过期历史版本与僵尸 `.part`）**：任何文件名哈希不在最新已验签 `manifest-v4.json` 活跃引用集 $\mathcal{A}$ 中的旧版 `.campus` 文件（除非被标记为 `localOverride` 开发测试包），以及最后修改时间超过 `24 小时` 的悬空 `.part` 文件，自动清理；
   - **P2（软空间配额 LRU 驱逐）**：按平台设定缓存软配额 $B_{\text{quota}}$（WebGL `256 MiB` 或浏览器可用配额的 $35\%$ 取小值；iOS/Android `512 MiB`；Desktop `2,048 MiB`）。仅当 $B_{\text{cache}} > B_{\text{quota}}$ 时，按 `lastVisitedUtc` 升序驱逐非当前激活、非玩家星标「固定离线」的旧校区包，直至 $B_{\text{cache}} \le 0.80 \, B_{\text{quota}}$。
3. **定理 `THM-D2`（缓存 GC 非干扰与存档零损伤定理）**：由于用户存档树 `Maps/<Mode>/<schoolId>/<id>/`、`User/` 与本地修改文本 `Services/Packs-v3/` 均位于 GC 写权限集合之外（$\mathcal{W}_{\text{GC}} \cap (\mathcal{D}_{\text{Maps}} \cup \mathcal{D}_{\text{User}} \cup \mathcal{D}_{\text{Packs}}) = \varnothing$），任何自动 GC 驱逐或版本替换行为严格保持玩家全部纸印、足迹、书信与校猫谱 100% 完好，重下该校包后瞬间无缝恢复。 $\blacksquare$

---

## 二、WebGL 网页试玩首屏瘦身与按需流式加载模型（攻克 174 MiB 痛点）

### 2.1 现役 174.07 MiB 静态导出的字节级解剖

对现役仓库 `web/`（`0.4.0` 众创版）及 `unity/Build/Evening/OrigamiCampus.app` 的实际磁盘产物进行逐字节测绘，精准定位造成 **174.07 MiB** 首次加载墙的五大根源：

1. **Base64 `.js` 包装税（$+33.3\%$ 纯传输浪费，$+43.52\text{ MiB}$）**：
   - 检视 `web/index.html` 与 `web/Build/*.js` 可见：为了兼容本地文件协议直接双击打开 `web/index.html` 免服务器运行，现役导出将原本 `130.55 MiB` 的 Gzip 压缩包切分为 46 块（每块上限 `3,145,728 B`），封装为 `document.currentScript.campusData="H4sI..."` Base64 字符串！不仅凭空多传 **$43.52\text{ MiB}$**，还强制浏览器在主线程执行 `atob`/`fromBase64`、拼装 `Blob` 并在 Worker 里用纯 JS `pako` 软解压整份 `121.32 MiB` 的 `dataUrl`，制造严重峰值内存抖动。
2. **三座内置校区打包进同一初始 `dataUrl`**：
   - 当前 `OrigamiCampus.app/Contents/Resources/Data/` 实测显示：`Xiasha`（`sharedassets1.assets` `254 MB` + `level1` `3.7 MB`）、`Jiaogong`（`sharedassets2` `47 MB + 6.3 MB`）与 `Tonglu`（`sharedassets3` `51 MB + 9.3 MB`）全部内嵌于初始场景组，而轻量封面 `Cover`（`level0 + sharedassets0`）仅占 **`0.52 MB`**！
3. **`Resources/` 目录黑洞膨胀（实测未压缩原始体量 `210 MB`）**：
   - `unity/Assets/Editor/StationeryImport.cs` 第 23–24 行将 `Assets/Studio/Resources/Stationery/` 下几乎全部 UI 与地点缩略图（除 `Streets.png` 外）导入为 **`TextureImporterCompression.Uncompressed`（`RGBA32` + Mipmap）**，使 `14 MB` PNG 源图膨胀为 $>120\text{ MB}$ 的 `resources.assets.resS`；
   - `unity/Assets/Editor/Stocks.cs` 第 144 行将 18 张 $512 \times 512$ 纸纤维贴图设为 **`Uncompressed`（`RGB24` + Mipmap）**，占 `18.87 MB`；
   - `unity/Assets/Community/Resources/Type/NotoSansCJKsc-Regular.otf` 将 **`16.0 MB`** 完整 65,535 字形全字库无条件打入 `resources.assets`；
   - `unity/Assets/Studio/Resources/Sound/Score/` 包含 **`78 MB`** 原始 44.1 kHz 立体声 WAV（经 `SoundImport.cs` 以 `Vorbis q=0.90` 压缩后仍占 `19 MB` 的 `resources.resource`），且全部放在 `Resources/` 下无法按需流式加载。
4. **引擎模块与 Wasm 编译未深度裁剪（`28.21 MiB` Raw / `9.15 MiB` Gzip）**：
   - `unity/Packages/manifest.json` 保留了 14+ 项本项目未使用的包与内置模块（`com.unity.visualscripting`、`com.unity.timeline`、`terrain`、`terrainphysics`、`tilemap`、`vehicles`、`video`、`xr`、`cloth`、`physics2d`、`physicscore2d`、`ai`、`wind`、`umbra`、`tetgen`）；
   - `unity/ProjectSettings/ProjectSettings.asset` 实测 `webGLCompressionFormat: 1`（Gzip 而非 Brotli）、`webGLExceptionSupport: 1`（未使用 Wasm 2023 原生异常）、`managedStrippingLevel` / `il2cppCodeGeneration` / `il2cppLTOMode` 均未设置 WebGL 发行瘦身档。
5. **网格顶点流未量化压缩**：
   - `unity/Assets/Editor/Press.cs` 创建的 `PulpVertex`（`36 B/vert`：`float3 pos + float3 norm + float2 uv + Color32`）直接写入 `Mesh` 资产，未对 WebGL 导出执行半精度/八面体法线与 `MeshCompression.Medium` 后处理。

---

### 2.2 面向 Unity `6000.7` WebGL 2.0 + Brotli 的分层瘦身模型（目标 $\le 35\text{ MiB}$）

确立 **「取消线上 Base64 税 + 二级渐进首屏（Stage A 秒开封面 $\le 15.4\text{ MiB}$ + Stage B 后台预取下沙核 $\le 16.5\text{ MiB}$）+ Stage C 其余 11+ 校区按需懒加载」** 的三层架构。

#### 表 2-1：从 `174.07 MiB` 到 `31.86 MiB` 的量化瘦身核算总表

| 构成模块 | 现役 `web/` 实测传输体积 | 优化手段（针对 Unity `6000.7.1f1` WebGL 2.0） | 目标 Brotli-11 传输体积 | 降幅 | 加载时机 |
| :--- | :---: | :--- | :---: | :---: | :---: |
| **Base64 `.js` 包装冗余税** | **`43.52 MiB`** | 线上静态站彻底移除 Base64 包装，改由原生 HTTPS `Content-Encoding: br`（离线双击试玩单独提供轻引导 `python3 -m http.server` 脚本） | **`0.00 MiB`** | **$-100\%$** | 移除 |
| **Loader + Framework JS** | `0.08 MiB` | `Decompression Fallback = Off`（剔除内嵌 `pako` JS 解压器，释放 `~150 KB`）+ Brotli-11 | **`0.06 MiB`** | $-25\%$ | **Stage A** |
| **Wasm 引擎与托管代码** | `9.15 MiB`<br>*(Raw `28.21 MiB`)* | 剔除 14 项未用模块 + `com.unity.web.stripping-tool` + `Managed Stripping = High` + `IL2CPP = Optimize Size` + `Disk Size with LTO` + `WebAssembly 2023`（原生 Wasm Exceptions）+ Brotli-11 | **`5.40 MiB`**<br>*(Raw `~16.2 MiB`)* | **$-41.0\%$** | **Stage A** |
| **封面与共享纸艺核心 (`core.data.br`)** | 混于 `dataUrl`<br>*(原 `Resources` 占 `~48 MiB` Gzip)* | ① `StationeryImport` WebGL 覆写 `ASTC/ETC2`、关闭 UI Mipmap、非首屏校缩略图随包懒加载 $\to 2.40\text{ MiB}$；<br>② 18 张 `Grains` 改为 `ASTC 6x6` + Brotli $\to 1.90\text{ MiB}$；<br>③ `NotoSansCJKsc-Regular.otf` 用 `pyftsubset` 裁剪为约 4,200 常用字 + 系统字回退 $\to 1.40\text{ MiB}$；<br>④ `PaperCase` 主角/折纸猫母版量化压缩 $\to 2.28\text{ MiB}$；<br>⑤ 核心 `Foley` + `Theme` 改 `22.05 kHz Mono Vorbis q=0.45` $\to 1.80\text{ MiB}$；<br>⑥ `Cover` 封面场景 $\to 0.12\text{ MiB}$ | **`9.90 MiB`** | **$-79.4\%$** | **Stage A**<br>*(合计 `15.36 MiB` 秒进封面)* |
| **下沙主校区探索核 (`Xiasha`)** | 混于 `dataUrl`<br>*(原 `~46 MiB` Gzip)* | WebGL 变体导入后处理：法线 `SNorm16` / UV `Float16` + `MeshCompression.Medium` + `Strip Unused Mesh Components` + 禁 `Read/Write` + 剔除下沙非首屏四季长曲（`Spring/Summer/Autumn/Winter` 改由 Streaming URL 按当前季节单轨延迟拉取，`~1.1 MiB/轨`）+ Brotli-11 | **`16.50 MiB`** | **$-64.1\%$** | **Stage B**<br>*(封面选人期间静默预取)* |
| **教工路 + 桐庐 (`Jiaogong` / `Tonglu`)** | 混于 `dataUrl`<br>*(原 `~27 MiB` Gzip)* | 在 WebGL 构建配置中将 `Jiaogong`、`Tonglu` 从初始 `.data` 剥离，转为与其他 9+ 座高校完全统一的按需 `.campus.br` 懒加载包 | **`0.00 MiB`**<br>*(首屏剥离)* | **$-100\%$** | **Stage C**<br>*(按需懒加载，各 `~7.5~9.0 MiB`)* |
| **其余 9+ 座来访高校** | 未包含于旧 `web/` | 每校独立 `webgl-br` `.campus.br` 分包，通过 IndexedDB 持久缓存，二次进入 `0 B` 瞬开 | **`0.00 MiB`**<br>*(首屏零开销)* | — | **Stage C**<br>*(单校 `8.5~11.5 MiB`)* |
| **总计首屏进入下沙传输量** | **`174.07 MiB`** | **Stage A (`15.36 MiB`) + Stage B (`16.50 MiB`)** | **`31.86 MiB`** | **$-81.7\%$** | **严格 $\le 35.0\text{ MiB}$** |

> **关键设计注记（`PlayerSettings.WebGL` CI 固化项）**：遵循 Unity `6000.7` Web 最佳实践，由于 `UnityEditor.WebGL.UserBuildSettings.codeOptimization` 存于本机 `Library/` 不随 Git 传播，必须在 CI 无头构建脚本 `Bind.PrintWebGL()` 中显式编码设置 `codeOptimization = WasmCodeOptimization.DiskSizeLTO`、`compressionFormat = WebGLCompressionFormat.Brotli`、`decompressionFallback = false`、`dataCaching = true`、`wasm2023 = true`、`Application.targetFrameRate = -1` 与 `QualitySettings.vSyncCount = 0`。

---

### 2.3 IndexedDB 持久化分包引擎与无自定义 Header 托管兼容策略

由于 `CampusPackages.cs` 在 WebGL 无法直接调用本地 `File.OpenRead` 与 `AssetBundle.LoadFromFileAsync`，为其增加独立的 `#if UNITY_WEBGL && !UNITY_EDITOR` 适配层 `WebCampusStore.cs` + `WebCampusStore.jslib`：

```mermaid
flowchart LR
    subgraph Browser["浏览器宿主层 (WebCampusStore.jslib + IndexedDB)"]
        Fetch["fetch() + ReadableStream\n(原生 Brotli 流式解压 / Range 续传)"]
        Hash["WebCrypto 增量 SHA-256\n校验 256b rawSha256"]
        IDB[("IndexedDB\nOrigamiCampusPacks_v4\nStore: bundles & manifests")]
        Quota["navigator.storage.estimate()\n配额检查 & 隐身模式降级"]
        Blob["URL.createObjectURL(blob)\n用毕即刻 revokeObjectURL"]
    end

    subgraph Unity["Unity 6000.7 WebGL Wasm 运行时"]
        Picker["ServicePicker / CampusPackages"]
        Transit["Transit 轻量过渡空场景 (<= 16 KB)"]
        UWR["UnityWebRequestAssetBundle\n(禁重复缓存, 单次挂载)"]
        Unload["Unload(true) +\nUnloadUnusedAssets() + GC.Collect()"]
    end

    Picker -->|"1. 请求 Scene-webgl-br-hash 包"| IDB
    IDB -->|"缓存未命中"| Fetch
    Fetch --> Hash
    Hash -->|"校验通过"| Quota
    Quota -->|"配额充足"| IDB
    IDB -->|"缓存命中 / 刚落盘"| Blob
    Quota -->|"隐身/受限: 纯内存流"| Blob
    Picker -->|"2. 切入 Transit 卸旧校"| Transit
    Transit --> Unload
    Unload -->|"3. 等待 2 帧释放峰谷"| UWR
    Blob --> UWR
    UWR -->|"4. 单场景验真后激活"| Picker
```

**托管环境自适应兼容矩阵**：
- **模式 A（推荐生产态：静态 CDN / Cloudflare Pages / R2 / OSS）**：配置 `Content-Encoding: br` + `Content-Type: application/wasm` + `CORS` 白名单头；浏览器原生 C++ 流式解压与 `WebAssembly.instantiateStreaming` 边下载边编译，达到理论最优 `31.86 MiB` 线上传输与最快启动。
- **模式 B（纯 GitHub Pages 零配置回退态）**：由于 GitHub Pages 无法为自定义 `.br` 文件下发 `Content-Encoding: br`，发布管线在 GitHub Pages 分支输出标准未加 `.br` 后缀的 `.wasm` / `.data` 与 LZ4HC `.campus` 文件，由 GitHub Fastly CDN 自动按请求头 `Accept-Encoding: br` 进行边缘动态压缩传输（实测对 `.wasm` 与未压资源可达近似 Brotli 压缩率），同样 **彻底消除旧版 $+33.3\%$ 的 Base64 `.js` 税与 JS 软解压开销**。

---

### 2.4 Wasm 线性内存峰值护栏与低速网络优雅进度模型

#### （1）Safari / iOS Gigacage 防 OOM 护栏与「单峰切校」定理

结合 Unity `6000.7` Web 内存行为（iOS `< 18` Safari WebContent 进程上限约 `1.5 GB`，Wasm 堆增量扩容易触发 `Cannot enlarge memory arrays` 强杀，Wasm 堆 $> 300\text{ MB}$ 即进入高风险区），必须修正桌面端 `CampusPackages.cs` 中“切校瞬间 `current` 与 `next` 双包并存”的行为：

1. **WebGL 内存配置固化**：
   - `webGLInitialMemorySize = 128`（MB，一次性预留基线，消除从 `32 MB` 起步时的多次线性表复制抖动）；
   - `webGLMemoryGrowthMode = Geometric`（增长步进 `0.2`，单次增长封顶 `64 MB`）；
   - `webGLMaximumMemorySize = 1024`（移动浏览器与 Safari 严守上限，桌面端允许 `2048`）；
   - 全项目纹理与网格强制关闭 `Read/Write Enabled`（杜绝 Wasm 堆与 WebGL VRAM 内存双倍拷贝）。
2. **定理 `THM-D4`（WebGL 单峰切校有界内存不变量）**：在 WebGL 平台上，任意校区切换 $c_1 \to c_2$ 必须经过 `< 16 KB` 的内嵌空场景 `Transit`，严格按 **「卸旧 $\to$ 回收 $\to$ 等 2 帧 $\to$ 挂新」** 时序执行：
   $$t_0:\;\text{Load}(\texttt{Transit}) \;\longrightarrow\; t_1:\;B(c_1).\text{Unload}(true) \;\longrightarrow\; t_2:\;\text{UnloadUnusedAssets}() + \text{GC.Collect}() \;\longrightarrow\; t_3:\;\text{Mount}(B(c_2))$$
   从而消除跨校重叠峰值，使任意时刻 Wasm 堆峰值严格受限于单校包络：
   $$M_{\text{peak}}^{\text{WebGL}} = M_{\text{resident}}\;(\le 118\text{ MB}) + \max_{c \in \mathcal{C}} M_{\text{campus}}^{\text{Wasm}}(c)\;(\le 112\text{ MB}) + \Delta M_{\text{life}}\;(\le 8\text{ MB}) \le \mathbf{238\text{ MB}} < \mathbf{280\text{ MB}}\;(\text{安全线}) \ll 384\text{ MB}\;(\text{硬红线})$$
   $\blacksquare$

#### （2）低速/代理网络下的四阶段折纸进度呈现（`online-page.ts` $\leftrightarrow$ `web/index.html`）

针对校园网慢速代理或移动弱网，设计**透明分阶段进度协议**，将加载进度从黑盒百分比升级为可感知、可干预的折纸翻页体验：

| 阶段 | 触发条件与工作内容 | 界面折纸叙事文案与定量指标 | 弱网异常自救策略 |
| :---: | :--- | :--- | :--- |
| **Phase 1**<br>`0% ~ 45%` | 并行下载 `wasm.br` + `core.data.br`（`15.36 MiB`），同时执行 `instantiateStreaming` | `正在铺开折纸封面 · 8.4 / 15.4 MiB · 1.2 MB/s` | 连续 `8 s` 零字节推进时弹出「切换加速镜像线路」与「改用桌面离线包」浮条 |
| **Phase 2**<br>`45% ~ 50%` | 封面 `Cover` 场景立起，**立刻解锁玩家交互**（选伙伴、填玩家 ID、浏览 12 校手册） | 隐藏全屏遮罩！仅在底栏保留轻巧纸飞机进度条：`后台展开下沙校区中 · 68%` | 玩家可在封面阅读或直接点击已缓存的其他校区，零无效干等 |
| **Phase 3**<br>`50% ~ 95%` | 后台静默预取 `Xiasha`（`16.50 MiB`）或按需下载选定来访校区包（`8.5~11.5 MiB`） | `正在折叠西外长安页 · 已续传 6.2 / 10.4 MiB`（本地 IndexedDB 命中则直显`已收藏在本地书架 · 秒开`） | 支持随时点「取消」保留分块缓存；配额受限时自动提示无痕模式降级为单校畅玩 |
| **Phase 4**<br>`95% ~ 100%` | SHA-256 校验、通过 `Transit` 卸载旧校、挂载目标 `.campus` 并立起场景 | `正在点亮镜湖与路牌...` | 若捕获 `webglcontextlost` 或 OOM，展示专属「清理非活跃校区缓存并重启」按钮 |

---

## 三、官网（`origami-campus-site`）与游戏端零后端双向联动生态建模

严格遵守 `origami-campus-site` 既有工程范式（`package.json` 零运行时第三方重框架、`vite.config.ts` MPA 多页静态导出、`src/shell.ts` 统一顶栏 + 中英切换 + 白/黑/夜三色主题、`src/dom.ts` 纯 `textContent` 防 XSS 构建），在不引入任何服务器、API 接口或数据库的前提下，扩展两座高传播力、100% 隐私合规的新页面，并在 `origami-campus-site/src/codec/` 中落地与游戏 C# 客户端比特级同构的零依赖纯 TypeScript 编解码共享核。

### 3.1 官网 MPA 路由扩展与零依赖共享核心模块

在 `origami-campus-site/vite.config.ts` 的 `rollupOptions.input` 与 `origami-campus-site/src/pages.ts` 的 `PageId` 中仅新增两个静态入口，保持既有相对路径 `base: "./"` 与 GitHub Pages 零配置部署特性：

```text
origami-campus-site/
├── cat-studio.html                  # 新入口 ①：折纸校猫剪纸台 & 投稿生成器 (data-page="cat-studio")
├── postcard.html                    # 新入口 ②：纸鹤邮戳 & 校猫卡秒开解码页 (data-page="postcard")
├── public/
│   └── catalog-lite.json            # CI 从 ServiceCatalogZh.json + SupperZh.json + 公开 siteId 自动同步的只读索引 (<35 KB)
└── src/
    ├── codec/
    │   ├── base32.ts                # Crockford Base32 正规化 (I/L->1, O->0, 拒 U)
    │   ├── fec.ts                   # CRC-16/CCITT-FALSE + GF(2^8) RS(20,16) & RS(24,17)
    │   ├── frames.ts                # OC-POST-v1 (120b) & OC-CAT-v1 (160b) 精确位打包/解包 + L0~L5 降级投影
    │   ├── lexicons.ts              # 受审四词槽、双词根 128x128 昵称表 + 2KB BlockedNickBitmap
    │   ├── opm-qr.ts                # 1600x1000 明信片 Canvas 渲染器 (OPM-v1 8x24 打孔点阵 + QR v3-Q)
    │   └── cv-quantizer.ts          # MODEL-01 纯前端离线 Canvas CIELAB Delta E00 15色量化器
    ├── cat-studio-page.ts           # 剪纸台交互、SVG 4视图预览、短码/PNG/MODEL-06 PR JSON 导出
    ├── postcard-page.ts             # URL Fragment (#) 解码、立卡展示、WebAudio 八音盒和弦播放
    └── online-page.ts               # 扩展：安全读取 #import=... 经 postMessage 握手注入 WebGL iframe
```

> **跨语言比特一致性锁死机制**：在 CI 中维护唯一权威测试夹具 `codec-vectors-v1.json`（覆盖 `OC-POST`、`OC-CAT`、边界位、1~2 字节错字 RS 自愈、非法保留位拒绝、屏蔽双词根拒绝、`OPM-v1` 点阵位图共 64 组向量），要求游戏端 C# 与官网端 TypeScript 测试套件同时通过 **100% 比特级一致断言**（`INV-D13`）。

---

### 3.2 官网功能页 ①：纯前端「折纸校猫剪纸台 & 投稿生成器」（`/cat-studio.html`）

#### （1）绝对离线图像边界（Zero-Upload Air-Gapped Canvas Pipeline）

为彻底兑现「原图永不发往任何服务器、绝不建立校猫实拍图床」的最高红线：
1. 页面级 CSP 策略严格锁定 `connect-src 'self'`（仅允许读取同源 `catalog-lite.json` 静态字典），浏览器 DevTools Network 面板在用户选图、提取、预览、导出的全程产生 **严格 `0 Bytes` 网络请求**；
2. 图像读入仅允许走浏览器本地 `File` 句柄 $\to$ `createImageBitmap(file, { imageOrientation: "from-image", resizeWidth: 256, resizeHeight: 256 })` 直接在易失内存中重采样为 $256 \times 256$ `OffscreenCanvas` 像素块——**原生剥离全部 EXIF（GPS 经纬度、拍摄设备、原图时间）**；
3. 提取出 `38-bit CatVisualCore`（耗时 `< 15 ms`）后，**同帧立即执行 `pixels.fill(0)` 内存归零与 `bitmap.close()`**，浏览器 LocalStorage / IndexedDB 仅可缓存轻量 `CatPaperRecipe` 枚举，绝不留存任何像素位图！

#### （2）与 `MODEL-01` & `MODEL-07` 同构的交互工作流与三大零后端产出

1. **步骤 1 · 照片取色或直接手拼**：
   - 运行 `cv-quantizer.ts`（复刻 `MODEL-01` §3.2–3.4：四周 $14\text{ px}$ 边缘环 $K=4$ 去背景 $\to$ 7 解剖学区域采样 $\to$ Von-Kries 白平衡 + CIELAB $\Delta E_{00}$ 投影至 15 自然纸色 $\mathcal{S}_{\text{natural}} = \{0..14\}$，屏蔽 `TealMoss = 15` 防草坪串色 $\to$ 花斑拓扑与 TNR 剪耳推断，低置信度槽位自动温和回退并提示手调）；
   - 右侧实时渲染**多层折纸矢量 SVG 校猫预览**（精确还原 16 色底纸纹理底纹、花斑片、四爪白袜掩码、胸巾、左右独立鸳鸯眼珠、左平/右 V 口 TNR 剪耳、6 种纸尾形态与 24 种轻信物），支持切换正/侧/背/俯 4 视图与白/黑/夜官网主题自适应。
2. **步骤 2 · 校区公共地标与安全昵称绑定**：
   - 从 `catalog-lite.json` 选择高校、校区与白昼/黄昏/入夜/雨天 4 个公开 `siteId`（仅可选取经 `CampusAudit` 审核的公开宏观地标，物理上无经纬度/坐标输入框，满足 `MODEL-05` `THM-09` 猫窝空间隐私证明）；
   - 昵称选择器严格受限于 `MODEL-05` §2.4 双词根表 $(\mathcal{V}_{\text{pre}} \times \mathcal{V}_{\text{stem}}) \setminus \mathcal{B}_{\text{blocked}}$（实时查 2 KB `BlockedNickBitmap` 置灰歧义搭配）。
3. **步骤 3 · 三大一键零后端导出**：
   - **导出 A · `OC-CAT-v1` 32 字符校友分享短码 & 直达链接**：编码完整 `160-bit` 帧（含 `CRC-16-CCITT` + `RS(20,16)`），生成 `OC-CAT-XXXXXXXX-XXXXXXXX-XXXXXXXX-XXXXXXXX` 及一键分享网址 `https://sangcodex.github.io/OrigamiCampusSite/postcard.html#OC-CAT-...`；
   - **导出 B · $1600 \times 1000\text{ px}$ 认领明信片 PNG**：浏览器 Canvas 离线合成，底部 $200\text{ px}$ 票根内嵌严格遵循 `MODEL-05` §3.2–3.3 几何规格的 **`OPM-v1` $8\times 24$ 亮度通道打孔点阵（`0x5A` 魔数 + $\text{RS}(24,17)$）** 与 **`QR v3-Q` 压金二维码**（扫码直达 `/postcard.html#OC-CAT-...`）；
   - **导出 C · 一键复制合规 `MODEL-06` `<Scene>Life.json` PR 片段**：自动生成严格符合 `MODEL-06` §1.3 `mascots[]` Schema 的 JSON 对象（自动将 `CatVisualCore` 转为可读英文枚举名、生成 `<schoolId>-<slug>` 规范 `id`、默认填充安全占位 `bio` 并在浏览器端前置运行 `HarmfulDiet` 禁喂词 + PII 正则自检），附带一键复制与 GitHub PR 投稿说明链接。

---

### 3.3 官网功能页 ②：纯前端「纸鹤邮戳解码展示页」（`/postcard.html#OC-POST-...`）

#### （1）URL Fragment (`#`) 零服务端留痕与 1 秒秒开渲染机制

好友在微信聊天、朋友圈或小红书点开分享链接：
- 纸鹤来信：`https://sangcodex.github.io/OrigamiCampusSite/postcard.html#OC-POST-9A4F72C1-B8E03K5M-W6P2Q7R9`
- 折纸校猫：`https://sangcodex.github.io/OrigamiCampusSite/postcard.html#OC-CAT-7C2E91K4-M5P8Q3R6-T0V4W9X2-A1B6D8F3`

页面总静态资源体积 **$< 120\text{ KB}$**（无需加载任何 Unity WebGL 引擎），在微信内置浏览器内 **$< 1\text{ s}$** 完成纯本地解码与立体明信片呈现：
1. 读取 `window.location.hash.slice(1)`，经 `base32.ts` 词法正规化（去连字符/空格、`I/L -> 1`、`O -> 0`、拒绝 `U`）；
2. 根据前缀分流：`OC-POST` 执行 `CRC-16-CCITT` + 保留位规范化校验；`OC-CAT` 执行 $\text{RS}(20,16)$ 静默纠错（$t \le 2\text{ B}$）+ 内层 `CRC-16-CCITT` 二次验签；
3. 查静态 `catalog-lite.json` 按 **`MODEL-05` `L0 ~ L5` 降级真值表**执行纯函数投影渲染：
   - 已知高校显示完整校名、校区、地标名、招牌晚饭菜名与印泥配色；未知新校优雅降级为《远方高校 · 邮戳 #XXXX》纪念邮票；
   - 若为 `OC-POST`，同步以 **Web Audio API（零音频文件，纯振荡器合成）** 提供 1.5 秒「点击试听八音盒打孔和弦」；若为 `OC-CAT`，实时渲染折纸校猫四视图剪影与学籍印记（在读驻校 / 毕业领养 / 纸上长留）。
   - 所有文本节点严格通过 `dom.ts` 的 `el()` 与 `textContent` 写入，**零 `innerHTML`、零动态脚本求值**。

#### （2）官网 $\leftrightarrow$ WebGL $\leftrightarrow$ 桌面/移动端零后端双向联动时序

```mermaid
sequenceDiagram
    actor Sender as 校友 A (游戏端或官网剪纸台)
    participant Chat as 微信 / 朋友圈 / 小红书
    participant PostPage as 官网 postcard.html (纯静态无后端)
    participant OnlinePage as 官网 online.html (静态宿主页)
    participant WebGL as 内嵌 Unity WebGL iframe
    participant Native as 桌面 / 移动客户端

    Sender->>Chat: 发送链接 /postcard.html#OC-POST-... 或 明信片 PNG
    Note over Chat,PostPage: RFC 3986 规范：# 之后 Fragment 永不发往任何服务器与 Access Log
    Chat->>PostPage: 好友 B 点击链接 (HTTP 仅请求 /postcard.html)
    PostPage->>PostPage: 纯前端 Base32 + RS/CRC 验签 + L0~L5 投影 (1 秒内秒开)
    PostPage-->>Chat: 呈现立体折纸明信片 + WebAudio 八音盒和弦试听

    alt 转化路径 1：好友 B 点击立刻网页版拆纸鹤或接校猫
        PostPage->>OnlinePage: 跳转 ./online.html#import=OC-POST-...
        OnlinePage->>OnlinePage: 校验短码词法并缓存于页面易失变量 (零外发)
        OnlinePage->>WebGL: 加载瘦身版 WebGL iframe (Stage A 15.4 MiB)
        WebGL-->>OnlinePage: postMessage(ORIGAMI_READY, siteOrigin)
        OnlinePage->>WebGL: postMessage(IMPORT_CODE + code, webgameOrigin)
        WebGL->>WebGL: 二次独立验签 -> 弹出内存预览卡 (绝不静默写存档)
        Note over WebGL: 好友 B 主动按 E 确认收下 -> 写入浏览器本地存档
    else 转化路径 2：好友 B 已有桌面或移动安装版
        PostPage->>Native: 一键复制标准短码 或 下载含 OPM-v1 点阵明信片 PNG
        Native->>Native: 粘贴短码 / 拖入 PNG 扫孔 -> 二次验签 -> 确认收下
    end
```

#### （3）`THM-D3`：URL Fragment 零服务端留痕与零自由文本 XSS 免疫定理

> **定理 `THM-D3`（Zero-Server-Trace Fragment Transport & DOM XSS Immunity）**：
> 1. **网络层零留痕**：在 `/postcard.html#<code_frame>` 与 `/online.html#import=<code_frame>` 的全部跳转与渲染链路中，载荷唯一存放于 URI Fragment 组件。依据 RFC 3986 §3.5 与 Fetch/Referer 规范，用户代理在向静态托管节点发起 `GET` 请求时强制剥离 Fragment，故任意第三方 CDN、代理或 GitHub Pages 访问日志捕获邮戳短码比特的互信息恒为 $I(\text{HTTP\_Log}; B) \equiv 0$；
> 2. **前端安全闭环**：`postcard-page.ts` 解码函数 $D_{\text{web}}$ 与 `MODEL-05` 满足比特同构，$D_{\text{web}}(\Sigma^*) \subseteq \mathcal{L}_{\text{safe}} \cup \{\bot\}$，且全部渲染仅绑定有限只读词库到 `Node.textContent`（禁止 `innerHTML` / `eval` / 动态 `href` 注入）；同时 `online-page.ts` 与 WebGL `iframe` 之间的 `postMessage` 强制实施双向精确 `event.origin` 白名单校验与客户端二次独立验签。因此任意恶意构造的 URL Fragment 引发 DOM XSS、任意文案注入或未确认静默写存档的概率恒为 **$0$**。 $\blacksquare$

---

## 四、百校开源共创 PR 自动化安全门禁与内容合规治理流水线（CI/CD & Governance Model）

为让全国乃至海外高校同学低门槛提交「新校区 PR」与「本校校猫/微生态 PR」，同时牢牢守住 `README.zh.md` 确立的**「海内外高校一律严禁涉密信息、内部资料与敏感院系信息；绝不收录未脱敏实拍照片与未授权校徽」**最高底线，建立 **L1 ~ L4 四道纵深自动化 + 人工复核治理流水线**。

### 4.1 四道纵深安全治理流水线全景（泳道图）

```mermaid
flowchart TB
    PR["社区贡献者提交 PR 至 dev 分支\n(新校区 / Life.json 校猫 / 官网文案)"] --> L1

    subgraph L1["L1 静态红线门禁 · Linux Runner (<= 30s, 零引擎依赖)"]
        direction TB
        L1A["L1-A 零实拍原图与 EXIF 阻断\n拦截 .jpg/.jpeg/.heic/.webp\n校验白名单 PNG 无 GPS/摄影 EXIF & 尺寸合法"]
        L1B["L1-B 零本机路径与凭据扫描\n拦截跨平台家目录绝对路径与本地文件 URI\n拦截密钥、手机号、身份证、内网 IP"]
        L1C["L1-C 涉密词法、校徽特征与分支护栏\n阻断直提 main & 非授权改核心 C#/公钥\n涉密院系/禁喂词/圆形校徽特征预警"]
        L1A --> L1B --> L1C
    end

    L1 -->|"任一红线命中"| Block1["立即标红阻断 PR\n输出精确违规行号与整改指引"]
    L1 -->|"全绿通过"| L2

    subgraph L2["L2 Schema 与无头引擎形式化门禁 · Headless Unity (5~12min)"]
        direction TB
        L2A["JSON Schema + 双词根猫名全量审计\nServiceCatalogZh revision/since 校验\n16,384 笛卡尔积 + BlockedNickBitmap + INV-L13 溯源"]
        L2B["CampusAudit.Check + CampusLifeAudit.Check\n全量执行 INV-L01 ~ INV-L20 几何/猫缝/视锥/声学谓词"]
        L2C["Letter.CheckCommunity + TandemDriver.CheckLetters\n全新 OCCheckCI 隔离档验证存档隔离与跨版本升级"]
        L2A --> L2B --> L2C
    end

    L2 -->|"任一不变量违背"| Block2["阻断合并并归档审计日志\n精确定位违规 siteId / 坐标 / 谓词编号"]
    L2 -->|"全绿通过"| L3

    subgraph L3["L3 视觉巡检与双次确定性净室构建凭证 · Release Runner"]
        direction TB
        L3A["自动无头渲染 PR 巡检拼贴\n6 视角无穿模建筑/室内图 + 校猫 4 视图 + 速写框实拍"]
        L3B["双次净室隔离构建 (RunA vs RunB)\n比对五端 .campus 包 Length 与 SHA-256 100% 比特一致\n校验包体红线 & 0 .blend / 0 CAMPUS_PLAYTEST"]
        L3C["自动回帖 PR 凭证摘要\n待维护者人工审阅视觉/合规后合入 dev 并 Ed25519 签发"]
        L3A --> L3B --> L3C
    end

    L3C -->|"合入 dev 并签发 manifest-v4"| CDN["静态 HTTPS CDN 发布 & 官网 catalog-lite 同步"]

    subgraph L4["L4 权利人 / 校方 24h 快速响应与无损撤包协议"]
        direction TB
        L4A["T+0~2h 受理邮件 (aixiasang@163.com)\n核验身份与精准对象 ID (exhibitId / mascotId / scope)"]
        L4B["T+2~6h 热目录 Ed25519 熔断\n级别I: 展签切 PlaceholderBlank 留白\n级别II: 新哈希替换包 + 旧包 410\n级别III: 整校标记 removed + revokedDigests"]
        L4C["T+6~24h 全端验证、官网同步下线与书面回执\n客户端自动 GC 清包且玩家既有存档 L2 降级零损坏"]
        L4A --> L4B --> L4C
    end

    CDN -.->|"收到校方/权利人合规反馈"| L4A
```

---

### 4.2 L1 静态红线拦截门禁详细规约（$< 30\text{ s}$ 秒级阻断）

在 GitHub Actions 轻量 Linux Runner 上对 PR 变更集（`git diff --name-only --diff-filter=AM` 及新增文本内容）执行零误漏的确定性拦截：

| 门禁子项 | 检测对象与形式化规则 | 豁免白名单与防误报边界 | 触发动作 |
| :--- | :--- | :--- | :--- |
| **L1-A1 · 禁止实拍照片扩展名** | 拦截任何新增或修改的 `*.jpg`, `*.jpeg`, `*.heic`, `*.heif`, `*.webp`, `*.raw`, `*.dng`, `*.tiff`, `*.bmp`, `*.psd` | 仅豁免历史冻结文件 `web/Flight.jpg`（且禁止新增） | **Hard Fail**（直接拒绝） |
| **L1-A2 · PNG 目录白名单与影像取证** | 所有新增 `.png` 必须落于白名单路径：`unity/Assets/Campuses/Prints/<Scene>(Ink\|Seals).png`、`unity/Assets/Studio/Resources/Stationery/Places/*.png` 或 `assets/demo/*`；同时执行二进制 chunk 扫描：拒绝含 `eXIf`（含 `GPSInfo`/`Make`/`Model`）或 `iTXt` 相机/地图瓦片水印的 PNG，且校验色彩熵与尺寸契合纸艺平面图（防止将实拍照片或卫星图改后缀为 `.png` 混入） | 仅允许 Blender / 程序化渲染器生成的无 EXIF 折纸 PNG | **Hard Fail**（含 EXIF 或越界路径即拒） |
| **L1-B · 绝对路径、PII 与凭据扫描** | 扫描全部文本改动，匹配拦截：macOS / Linux / Windows 本机用户家目录绝对路径与本地文件协议 URI、云服务密钥前缀（`AKIA`, `ghp_`, `-----BEGIN PRIVATE KEY`）、大陆手机号、18 位身份证号、内网 IP（`10.*`, `192.168.*`, `172.16-31.*`） | 豁免 `README*.md` / `contact` 中声明的官方联系邮箱 `aixiasang@163.com` 与文档示例保留段 `203.0.113.*`（RFC 5737） | **Hard Fail** |
| **L1-C1 · 涉密院系与护猫伦理词法门禁** | 扫描全部 JSON、Markdown、脚本及 `.folio` 解压后的节点名：拦截涉密单位番号/涉密科研院所关键词、非公开内部资料字样，以及 `MODEL-06` `INV-L14` 定义的危害猫咪饮食词（喂牛奶/巧克力/洋葱/葡萄/尖锐鸡骨/高盐火腿肠） | 仅校验新增与修改块，词库由维护者私有或受审规则集维护 | **Hard Fail**（涉密命中同时隐藏/提醒提交者立刻清理 Fork 历史） |
| **L1-C2 · 未授权校徽特征核查** | 规则 1：文件名拦截 `*logo*`, `*emblem*`, `*badge*`, `*crest*`, `*xiaohui*`；规则 2：对新增 `Prints/` 与 `Places/` PNG 运行轻量边缘检测，识别高对称同心双圆环形徽章结构 | 若为合法圆形建筑俯视（如揭阳 `RoundLibrary` 环形图书馆），由维护者审核视觉图后添加显式白名单豁免标签 | **Label `needs-trademark-review` + 人工复核阻断** |
| **L1-C3 · 分支与关键安全面保护** | PR 目标分支必须为 `dev`（阻断直提 `main` / `web`）；非 `CODEOWNERS` 维护者严禁修改 `CampusPackages.cs`、`Ed25519Verify.cs`、信任公钥常量、`.github/workflows/*` 与既有无关高校目录 | `CODEOWNERS` 强制要求维护者 100% 审批 | **Hard Fail** |

---

### 4.3 L2 Schema 与无头 Unity 引擎形式化审计门禁

L1 全绿后，调度托管的无头 Unity `6000.7.1f1` Runner 按严格顺序运行四组确定性命令，任一退出码非 `0` 即阻断合并：

1. **静态目录、Schema 与双词根猫名全量脱敏检验**：
   - 验证 `unity/Assets/Community/Resources/ServiceCatalogZh.json`：`revision` 严格递增、`since == revision`、既有 12 校顺序与 `schoolId/id` 未被篡改；
   - 验证 `<Scene>Life.json` 符合 `MODEL-06` 全量字段边界，且 `archivalExhibits[]` 满足 `INV-L13`（每张 `ArchivalWhite` 必须具备可核查 HTTPS 公开官方史料出处，未核实者必须为 `PlaceholderBlank` 且 `body == ""`）；
   - 运行 **双词根猫名编译期全量审计**（对齐 `MODEL-05` §2.4）：10 ms 内穷举 $128 \times 128 = 16,384$ 组合并校验 `BlockedNickBitmap` 与新增自定义词根零敏感谐音，同时运行 `codec-vectors-v1.json` 跨 C#/TS 比特同构测试。
2. **既有校区几何连通性与纸印审计（`CampusAudit.Check`）**：
   ```sh
   "$Unity" -batchmode -nographics -projectPath unity -quit -executeMethod CampusAudit.Check
   ```
   校验全部来访校区 `Halls`/`Gardens` `.blend` 与 `.folio` 存在性、`20` 枚纸印图集比例、道路按 `0.09 m` 步进无阻断、水鸟轨道不越岸、全局 `Inscription_` 唯一性。
3. **微生态 20 条一阶逻辑不变量审计（`CampusLifeAudit.Check`，`INV-L01 ~ INV-L20`）**：
   ```sh
   "$Unity" -batchmode -nographics -projectPath unity -quit -executeMethod CampusLifeAudit.Check
   ```
   全量检验 `INV-L01`（无 `Life.json` 旧校零回归）至 `INV-L20`（双次构建确定性），覆盖驻校猫雨天必入庇护区（`INV-L05`）、猫缝 16 段抛物线无穿墙与真异构性（`INV-L06`）、双图强连通无软锁（`INV-L07`）、速写机位不贴墙且地标入框（`INV-L09/L10`）、打孔纸带合成非静音与首尾零爆音闭合（`INV-L15`）及微生态包体增量 $\Delta S_{\text{life}} \le 512\text{ KB}$（WebGL $\le 128\text{ KB}$，`INV-L19`）。
4. **隔离存档回归与双人主线契约验证**：
   ```sh
   "$Unity" -batchmode -nographics -projectPath unity -quit -executeMethod Letter.CheckCommunity -foldprofile "OCCheckCI${RUN_ID}"
   "$Unity" -batchmode -nographics -projectPath unity -quit -executeMethod TandemDriver.CheckLetters -foldprofile "OCCheckDuoCI${RUN_ID}"
   ```
   验证从旧版 `revision` 升级不覆盖用户本地编辑、跨校存档零串写及卸载包不丢记录。

---

### 4.4 L3 视觉巡检拼贴与双次确定性净室构建凭证（Reproducible Attestation）

代码与几何通过无头测试后，L3 阶段为维护者提供**「一眼可判的视觉证据 + 密码学可复现构建证明」**，大幅降低百校 PR 人工审查心智负担：

1. **自动化 PR 视觉巡检拼贴（Bot Comment）**：
   - 调用扩展后的 `CampusPortraits` 与离屏相机，在无 UI 遮挡下为受影响校区自动产出三张高清审查拼贴图并上传至 PR 临时构件评论：
     - **拼贴 A · 建筑立面与室内防穿模 6 视图**：正门框景、全校鸟瞰、最高连廊/天桥底净空、核心 `Open` 建筑（如图书馆/展馆）室内门厅视角（肉眼与深度缓冲双检零穿模）、昼/夜灯光切换对比；
     - **拼贴 B · 新增折纸校猫 4 视图与 LOD 对照表**：正/侧/背/俯 4 视图（清晰核查 TNR 剪耳封边、异瞳与轻信物）+ `LOD0`/`LOD1` 顶点数、批次实测值；
     - **拼贴 C · 硫酸纸速写框实景叠加图**：在 `sketchViews[].cameraPos` 机位将矢量 `strokes[]` 叠画在实时渲染帧上，确认构图不偏、无树干遮挡。
2. **双次净室确定性构建凭证（Double Clean-Room Determinism，对齐 `INV-L20`）**：
   - 在两个彼此隔离的全新工作区 `WorkA/` 与 `WorkB/` 上，锁定 `SOURCE_DATE_EPOCH`、固定排序遍历资产路径、禁用 `CAMPUS_PLAYTEST` 宏，连续两次运行 `CampusBuild.Publish` 生成各平台 `.campus` 包；
   - 强制断言：
     $$\forall p \in \text{Platforms},\; \forall c \in \text{ChangedCampuses}:\quad \text{SHA256}_A(c, p) \equiv \text{SHA256}_B(c, p) \;\land\; \text{Length}_A(c, p) \equiv \text{Length}_B(c, p)$$
   - 同时扫描产出 `.campus` 二进制包内资产表：断言 **0 个 `.blend`、0 张未授权参考图、0 个非法脚本 GUID、0 个 `CAMPUS_PLAYTEST` 符号**；
   - 校验通过后，CI 自动在 PR 下方生成结构化构建凭证表格（含各平台字节数、WebGL Brotli 传输体积与完整 64 位 SHA-256），供维护者合入 `dev` 后离线使用硬件签发私钥签署 `manifest-v4.json.sig` 并推送至 CDN 与官网 `catalog-lite.json`。

---

### 4.5 L4 权利人 / 校方 24 小时快速响应与无损下架协议

开源非官方高校项目能长期健康生存的关键，不仅在于事前严防，更在于收到校方或权利人正式反馈（`aixiasang@163.com`，明确不要求亦不接收敏感原件）时具备**精准、迅速、对其他玩家零波及的外科手术式处置能力**。

#### （1）三级外科手术式处置矩阵与 24 小时 SLA

| 响应级别 | 典型反馈场景 | 技术处置手段（依托独立 `.campus` 包 + 稳定 `exhibitId`） | 客户端生效方式 | SLA 时限 |
| :---: | :--- | :--- | :--- | :---: |
| **级别 I · 精准展签留白 / 纠错** | 校方或史料专家指出某条校史馆白卡年份或表述需修正、暂不宜展示 | 依据稳定 `archivalExhibits[].id`（`exhibitId`），在 `<id>-life-<newHash>.json` 中将该条切换为 `cardStock: "PlaceholderBlank"`（`body: ""`，显示「待考据留白」）或替换为经确认的新公开表述；**零重新打包 3D 场景** | 维护者 Ed25519 签发新 `manifestSeq + 1`，客户端下次打开选校或进图自动拉取 `< 20 KB` 新 `lifeMeta` 生效 | **$\le 4\text{ 小时}$** |
| **级别 II · 局部建筑 / 招牌 / 校猫定向替换** | 某座楼宇名称变更、某块牌匾或某只校猫设定存在失实或争议 | 在独立修复分支修正对应模型/文案，走 L1~L3 产出全新哈希 `<Scene>-<platform>-<newHash>.campus` 上线；旧哈希包在 CDN 立即置为 `HTTP 410 Gone` 并写入 `revokedDigests[]` | 客户端拉取新目录后，自动删除旧缓存并按需拉取合规新版包，**零主程序重装** | **$\le 12\text{ 小时}$** |
| **级别 III · 整座校区无损撤包（Tombstone）** | 高校官方或权利人要求整座移除某校区场景 | ① 签发新 `manifest-v4.json`，将该校 `takedownState` 置为 `"removed"` 并将其所有历史平台包摘要追加至 `revokedDigests[]`；<br>② CDN 物理删除对应 `.campus`、`.json` 文件并返回 `410 Gone`；<br>③ 同步更新官网 `catalog-lite.json`、`play-page.ts` 展示清单，并按规范清理 Git 主分支及必要提交历史 | 客户端联网同步目录后，GC 立即清除本地已缓存的该校 `.campus` 包，选校界面隐藏该校入口 | **$\le 24\text{ 小时}$** |

#### （2）`THM-D5`：合规撤包零破坏玩家本地既有记录定理

> **定理 `THM-D5`（Zero-Data-Loss Compliant Takedown Theorem）**：当任意校区 $c^*$ 进入级别 III 撤包态（`takedownState == "removed"`）并触发客户端本地 `.campus` 物理删除时，客户端的存档系统与 `MODEL-05` 渲染投影算子满足以下三条不变保证：
> 1. **正在游玩态安全折返**：若触发同步时 `CampusServices.Active?.scene == c*.scene`，客户端先弹出中性温和提示（「本页校园风景已应维护要求收起，纸鹤将带你返回封面页」），随后切回 `Cover` 并执行 `Unload(true)` 与缓存文件物理删除，零崩溃、零卡死；
> 2. **零波及他校存档**：由 `MODEL-03` `THM-06` 的五域正交存档树保证，撤包与 GC 绝不触碰任何 $c \neq c^*$ 的 `Maps/<Mode>/<schoolId>/<id>/` 存档目录；
> 3. **跨校信件与猫谱无损降级**：玩家个人 `User/crane_inbox.json`、`User/cat_roster.json` 与 `User/tickets.json` 中既有的规范化原始帧 $B$ 无需删除或迁移数据库——当 `catalog-lite` / `manifest-v4` 移除 $c^*$ 后，目录知晓谓词自然由 $K(c^*)=1$ 回退至 $K(c^*)=0$，受影响的历史来信自动平滑投影为 **`MODEL-05` `L2` 通用风物纪念邮票态**（以中性文案「一页已收起的远方校园风景」替换敏感校名），既有折纸校猫本体因零依赖校区包仍保持完整可预览，且不产生任何空引用异常或 JSON 反序列化损坏。 $\blacksquare$

---

## 五、全链路形式化不变量清单（`INV-D01` ~ `INV-D20`）与分期落地契约

### 5.1 二十条分发、瘦身、官网联动与治理不变量总表

| 编号 | 不变量名称 | 形式化判定条件与工程硬约束 | 验证节点 |
| :---: | :--- | :--- | :--- |
| **`INV-D01`** | **百校目录上限扩展与编号冻结** | `manifest.schema == 4`，`campuses.Length` $\in [1, 1023]$，既有 `revision: 10` 的 12 座校区 `campusNumericId` 严格锁定为 `1..12` 永不重排 | L2 静态审计 |
| **`INV-D02`** | **跨平台内容寻址命名规范** | 所有分包严格命名 `<Scene>-<platform>-<sha256_12>.campus(.br)`，且 `<sha256_12>` 必须严格等于 `sha256.Substring(0, 12)` | `CampusBuild.Publish` |
| **`INV-D03`** | **ABI 与零热更代码安全隔离** | 热追加目录仅在 `manifest.abiTag == Client.AbiTag` 且 `minClientSemver <= Client.Semver` 时生效；包内零新增 `.dll`/未注册脚本 GUID | `CampusPackages` + L3 |
| **`INV-D04`** | **Ed25519 域分离离线验签** | 客户端仅信任由内置 `TrustedKeys[]` 对 `DomainPrefix \|\| SHA256(JCS(manifest))` 签发且验证通过的目录 | `ManifestVerifier` 单元测试 |
| **`INV-D05`** | **目录序号单调防回滚** | 任何远端目录若 `manifestSeq < localHighWaterSeq` 直接硬拒绝，且联网态必须满足 `now <= expiresAt` | `ManifestVerifier` |
| **`INV-D06`** | **HTTPS 强制与路径穿越阻断** | 正式构建仅接受 `https://`（禁 `UserInfo`/`Query`/`Fragment`），相对路径禁含 `..`；`CAMPUS_PLAYTEST` 宏在发布包中强制为 `0` | `CampusPackages` + L3 |
| **`INV-D07`** | **HTTP Range 断点续传边界安全** | `.part` 续传校验 `206` 与 `Content-Range` + `If-Range`，接收总字节硬钳制 $\le \text{expectedLength}$，落盘前必过完整 256-bit SHA-256 | `EveningProof.Delivery` |
| **`INV-D08`** | **缓存 GC 写权限正交隔离** | GC 仅可删改 `Services/CampusPacks/` 或 IndexedDB `bundles` Store，绝不触碰 `Maps/`、`User/` 与 `Services/Packs-v3/` | `CommunityAudit` + `THM-D2` |
| **`INV-D09`** | **WebGL 零 Base64 包装税** | 新版 WebGL 发布产物禁止将 `.wasm`/`.data`/`.campus` Base64 编码为 `.js` 分块，杜绝 $+33.3\%$ 传输膨胀 | WebGL 构建后检 |
| **`INV-D10`** | **WebGL 首屏传输红线 $\le 35\text{ MiB}$** | Stage A (`Cover`+引擎+共享纸材 `<= 16 MiB`) + Stage B (`Xiasha` 探索核 `<= 19 MiB`) 合计 Brotli-11 传输量严格 $\le 35.0\text{ MiB}$ | WebGL CI 预算门禁 |
| **`INV-D11`** | **WebGL 单峰切校防 OOM 护栏** | 切校必经 `< 16 KB` `Transit` 场景执行 `Unload(true) + UnloadUnusedAssets + GC.Collect`，Wasm 堆峰值 $\le 280\text{ MB}$（硬上限 `384 MB`） | 浏览器自动化实测 |
| **`INV-D12`** | **WebGL 字体与贴图压缩门禁** | WebGL 禁含未裁剪 `> 2.5 MiB` CJK 全字库，禁含未压缩 `RGBA32` UI 大图与 `44.1 kHz Stereo` 常驻 BGM | `WebOptimizer` 预检 |
| **`INV-D13`** | **跨端 C# / TS 协议比特同构** | `origami-campus-site/src/codec/` 与 Unity C# 解码器对 `codec-vectors-v1.json` 全部 64 组向量输出 100% 比特一致 | 双仓库 CI 联合测试 |
| **`INV-D14`** | **官网剪纸台零原图外发与内存擦除** | `/cat-studio.html` 选图至导出全流程网络外发 `0 B`；Canvas `256×256` 降采样丢弃 EXIF，提取后立即 `pixels.fill(0)` 擦除 | Playwright 抓包测试 |
| **`INV-D15`** | **官网 Fragment 零服务端留痕与零 XSS** | `/postcard.html#...` 与 `/online.html#import=...` 仅读 `location.hash`、零 `innerHTML`、双向 `postMessage` 强校验 `origin` | Playwright + ESLint 规则 |
| **`INV-D16`** | **跨端导入显式人类确认门** | WebGL 经 `postMessage` 收到 `IMPORT_CODE` 后仅弹预览卡，必须由玩家主动按 E/点击确认方可写入存档 | WebGL 集成测试 |
| **`INV-D17`** | **L1 零实拍图片与零绝对路径红线** | PR 变更集含非白名单图像后缀、含 GPS/相机 EXIF PNG、含本机用户绝对路径或本地文件 URI、凭据或涉密词即秒级阻断 | L1 GitHub Actions |
| **`INV-D18`** | **L2 全量引擎不变量闭合** | 新校区与微生态 PR 必须 100% 通过 `CampusAudit.Check` + `CampusLifeAudit.Check`（`INV-L01~L20`）+ `16,384` 双词根脱敏审计 | L2 Headless Unity CI |
| **`INV-D19`** | **L3 双次净室构建比特确定性** | 同快照下 `RunA` 与 `RunB` 产出全部 `.campus` 文件的 `Length` 与 `SHA-256` 100% 相等，且零 `.blend`/零测试宏 | L3 Release CI |
| **`INV-D20`** | **L4 24h 合规撤包零坏档降级** | `exhibitId` 留白占页 $\le 4\text{h}$、整校撤包 $\le 24\text{h}$ 生效；受影响历史帧无损退回 `L2` 通用邮票态，他校存档零受损 | L4 演练剧本 + `THM-D5` |

---

### 5.2 核心定理与既有模型接缝索引

| 定理编号 | 定理名称 | 对接的既有模型 | 核心工程保证 |
| :---: | :--- | :--- | :--- |
| **`THM-D1`** | **离线 Ed25519 目录抗劫持与防回滚定理** | `CampusPackages.cs` / `CampusCatalog.cs` | 零后端静态 CDN 下以内置双公钥 + 单调序号达成等价编译期硬编码的安全性，实现百校免重装热追加 |
| **`THM-D2`** | **缓存 GC 非干扰与存档零损伤定理** | `MODEL-03` `THM-06` / `LocalRecords.cs` | GC 写集与五域存档树严格不交，清理旧版/释放空间永不损坏任意高校的足迹、纸印与书信 |
| **`THM-D3`** | **URL Fragment 零留痕与零自由文本 XSS 免疫定理** | `MODEL-05` `THM-09` / `origami-campus-site` | `#` 载荷永不触达服务器与 HTTP 日志；封闭词库 + `textContent` 使 DOM XSS 与违规文案注入概率恒为 `0` |
| **`THM-D4`** | **WebGL 单峰切校有界内存不变量** | `MODEL-06` §3.4 / `optimize-web` | 经 `Transit` 空场景强同步卸旧再挂新，消除双校并存内存尖峰，Wasm 线性堆稳守 $\le 280\text{ MB}$ 防 Safari 强杀 |
| **`THM-D5`** | **24 小时合规撤包零坏档降级定理** | `MODEL-05` `L0~L5` / `MODEL-06` `INV-L13` | 独立 `.campus` 包 + 稳定 `exhibitId` 支持分钟~小时级外科手术替换/留白/撤包，玩家本地记录自动无损退回 `L2` |

---

### 5.3 分期落地实施路线图（供后续 `docs/spec/` 切片立项直接拆解）

1. **Phase 1（分包基座升级与签名发布管线）**：
   - 将 `CampusServices.cs` 上限由 `32` 扩至 `1023`，升级 `CampusCatalog.cs`、`CampusPackages.cs`、`CampusBuild.cs` 与 `MobileBuild.cs` 支持五平台 `<Scene>-<platform>-<sha256_12>.campus` 命名、`manifest-v4.json` + Ed25519 验签、`Range` 断点续传与缓存 GC。
2. **Phase 2（WebGL 174 MiB $\to \le 35\text{ MiB}$ 瘦身攻坚）**：
   - 落地 `WebOptimizer` 构建前处理（剔除 14 项未用模块、`Managed High`、`DiskSizeLTO`、`Wasm 2023`、`Stationery`/`Grains` 压缩覆写、`NotoSansCJKsc` 常用字子集化、BGM 降采样外置流式化、剥离 `Jiaogong`/`Tonglu` 改为按需包），上线 `WebCampusStore.jslib` IndexedDB 缓存与 `Transit` 单峰切校场景，并升级 `origami-campus-site/src/online-page.ts` 四阶段折纸进度联动。
3. **Phase 3（官网零后端双页生态上线）**：
   - 在 `origami-campus-site` 落地 `src/codec/` 共享核（与游戏 C# 共跑 64 组测试向量），发布 `/cat-studio.html`（离线剪纸台 + `OC-CAT-v1` + 认领明信片 PNG + `MODEL-06` PR JSON 生成器）与 `/postcard.html#...`（秒开邮戳拆信页 + WebAudio 八音盒和弦 + `#import=` 跳转网页试玩闭环）。
4. **Phase 4（GitHub L1~L4 安全门禁与合规演练固化）**：
   - 上线 L1 静态红线 Action（零实拍图/EXIF/路径/涉密/校徽预警）、L2 无头 Unity `CampusAudit` + `CampusLifeAudit` 门禁、L3 视觉巡检拼贴 + 双次净室构建凭证，以及 L4 校方/权利人 24 小时三级响应手册与定期无损撤包演练脚本。
