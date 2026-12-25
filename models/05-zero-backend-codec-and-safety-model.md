# 05 · 零后端编码协议、明信片视觉隐写与信息论内容安全形式化模型

> **建模定位**：本文档面向《折纸高校 (Origami Campus)》纯文档预研分支（`brainstorm`），在完全对齐现有 Unity 工程代码基线（`CampusCatalog.cs`、`CampusServices.cs`、`ServiceCatalogZh.json` [schema=3, revision=4]、`SupperZh.json`、`PlayerProfile.cs`、`LocalRecords.cs`）与项目最高内容安全准则（`README.zh.md`）的前提下，为跨校异步社交 **《活字印章 · 纸鹤传书》（`OC-POST-...`）** 与校友共创 **《折纸校猫认领卡》（`OC-CAT-...`）** 建立精确到比特偏移量的二进制帧协议、抗社交平台有损压缩的双模视觉承载几何规格、跨版本未安装校区包的前向兼容降级代数，以及自由文本隐蔽信道容量为零与现实猫窝空间隐私保护的信息论级安全证明。

---

## 一、设计公理与工程基线对齐

### 1.1 代码基线不变量提取

从现有客户端实现中提取以下不可违背的系统边界不变量：

1. **校区身份双层标识（`CampusServices.Service`）**：
   - 当前 `ServiceCatalogZh.json`（`schema = 3, revision = 4`）收录 4 所高校、7 个校区，每个条目由规范化小写作用域 `Scope = schoolId + "/" + id`（正则约束 `\A[a-z0-9-]{1,24}\z`）与场景标识 `scene`（如 `Xiasha`、`Jiaogong`、`Tonglu`、`GdutDxc`、`YnuChenggong`、`XisuChangan`、`XisuYanta`）唯一标识。
   - 校区交付分为**内置常驻（`download == false`）**与**可选按需下载包（`download == true`，存储为 `CampusPacks/<scene>-<sha256>.campus` 及 `Services/Packs-v3/<id>.json`）**。
2. **存档作用域隔离与卸载保留律（`LocalRecords.cs` & `CommunityAudit.cs`）**：
   - 存档按 `Maps/<Mode>/<schoolId>/<id>/` 隔离落盘；玩家卸载 `.campus` 资源包仅回收场景二进制缓存，**本地足迹、纸印与书信存档永久保留且重装后无缝恢复**。
3. **最高内容安全铁律（`README.zh.md` & `cats/mascot-claiming-and-upload.md`）**：
   - 海内外高校一律严禁涉密信息、内部资料与敏感院系信息；
   - 绝不建立中心化自由文本 UGC 数据库或未脱敏实拍照片图床（**原图绝不出本机**）；
   - 场景为折纸艺术化表达，不用于现实测绘或导航；校猫出没点仅关联宏观公共地标 `siteId`，严禁暴露现实隐秘猫窝精准坐标。

### 1.2 Crockford Base32 字符集与正规化词法层

双协议统一采用 **Crockford Base32** 字母表 $\Sigma_{32}$（每字符精确承载 $5\text{ bits}$，彻底剔除易与数字或脏话混淆的 `I`、`L`、`O`、`U` 四个字母）：

$$\Sigma_{32} = \texttt{0123456789ABCDEFGHJKMNPQRSTVWXYZ}, \quad |\Sigma_{32}| = 32 = 2^5$$

解码器前端设置幂等词法正规化映射 $\mathcal{N}: \Sigma_{\text{input}}^* \to \Sigma_{32}^* \cup \{\bot\}$：
- **分隔符剥离**：忽略所有连字符 `-`、空格与换行符（允许明信片分多行排版或玩家手输漏打 `-`）；
- **大小写折叠与视觉容错映射**：`a-z` $\mapsto$ `A-Z`；手输易混字符自动归一：`I`/`i`/`L`/`l` $\mapsto$ `1`，`O`/`o` $\mapsto$ `0`；
- **禁字拒绝**：凡含 `U`/`u` 或非 $\Sigma_{32}$ 字符（归一化后），词法层直接返回 $\bot$，从编码字母表层阻断英文敏感脏词随机拼出概率。
- **零填充位对齐（Zero-Padding Alignment）**：由于 $\operatorname{lcm}(8, 5) = 40\text{ bits}$（即 $5\text{ bytes} = 8\text{ Base32 chars}$），双协议二进制帧总长均严格取 $40\text{ bits}$ 的整数倍（协议 A 为 $3 \times 40 = 120\text{ bits}$，协议 B 为 $4 \times 40 = 160\text{ bits}$），**字节流与 Base32 符号流之间形成 $1:1$ 满射双射，不存在任何尾部冗余填充比特（0 Slack Bits）**。

---

## 二、双协议比特级帧结构精确设计（Bit-Level Frame Specifications）

所有多比特无符号整数字段均采用 **网络字节序（Big-Endian / MSB-First）** 紧致位打包；位偏移量记为 `[msb .. lsb]`（从帧首 `Bit 0` 起算）。

### 2.1 共享帧头：`24-bit` 跨协议同构路由头（`Byte 0..2`）

协议 A（`OC-POST-`）与协议 B（`OC-CAT-`）的前 24 比特（`Bit 0..23`）保持 **100% 二进制同构**，使客户端在未挂载目标校区包甚至面对未来新协议版本时，仅读取前 3 字节即可完成版本路由与「远方风物纪念邮票」降级着色。

| 位偏移 `[Start..End]` | 位宽 | 所属字节切片 | 字段标识符 | 取值域与合法性约束 | 形式化语义定义 |
| :---: | :---: | :---: | :--- | :--- | :--- |
| `0 .. 3` | `4b` | `Byte[0]` 高 4 位 | `version` | `0x1`（当前 v1）；`0x0` 永留非法 | 协议二进制主版本号 $p_{\text{frame}} \in [1, 15]$ |
| `4 .. 17` | `14b` | `Byte[0..2]` | `campus_id` | `1 .. 16383`（`0` 非法拒绝） | **双段式稳定校区标识**：<br>• `1..1023`：主线 `ServiceCatalogZh.json` 官方冻结注册表序号（`1=zjs/xiasha`, `2=zjs/grove`, `3=zjs/valley`, `4=gdut/gdut-dxc`, `5=ynu/ynu-chenggong`, `6=xisu/xisu-changan`, `7=xisu/xisu-yanta`, ... 永久单调递增不回收）；<br>• `1024..16383`：社区未合入分支确定性哈希段 `1024 + (FNV1a_32(schoolId + "/" + id) mod 15360)` |
| `18 .. 20` | `3b` | `Byte[2]` | `ink_palette` | `0 .. 7`（全定义） | **远方来信印泥色板摘要**（未安装校区包降级用）：<br>`0=朱砂红印 Seal`, `1=竹青黛印 Teal`, `2=藏青书院 Navy`, `3=金桂琥珀 Gold`, `4=樱粉春笺 Sakura`, `5=松烟墨印 Ink`, `6=滇云紫茜 Indigo`, `7=岭南赭石 Terracotta` |
| `21 .. 23` | `3b` | `Byte[2]` 低 3 位 | `scenic_motif` | `0 .. 7`（全定义） | **校园风物剪影母题摘要**（未安装校区包降级用）：<br>`0=飞檐校门 Gate`, `1=湖泊扁舟 Lake`, `2=钟楼塔影 Tower`, `3=山林云台 Mountain`, `4=连廊花木 Arcade`, `5=现代几何魔方 Cube`, `6=古建书院 Courtyard`, `7=星夜观象台 Observatory` |

---

### 2.2 协议 A：`OC-POST-...`（活字印章 · 纸鹤传书邮戳短码）

- **总帧长**：**`120 bits` = `15 bytes`**（有效载荷 `104 bits / 13 bytes` + 校验码 `16 bits / 2 bytes`）。
- **Crockford Base32 编码长度精确计算**：
  $$L_{\text{B32}}^{\text{POST}} = \frac{120\text{ bits}}{5\text{ bits/char}} = \mathbf{24\text{ 个易读字符}} \quad (\text{零填充位})$$
  加上协议类型头 `OCPOST`（6 个字母字符），**全码有效易读字母数字总长为 $6 + 24 = \mathbf{30\text{ 个字符}}$**（严格处于 **24~32 个易读字符** 黄金区间内！）。
  - 票面标准排版格式：`OC-POST-9A4F72C1-B8E03K5M-W6P2Q7R9`（或双行印章体 `OC-POST-` + `4×6` 字符块，词法层自动剥离 `-` 后恒为 30 个有效字符 / 24 个载荷字符）。

#### 表 2-1：协议 A（`OC-POST-...`）逐比特完整帧结构表（`120 bits`）

| 位偏移 `[Start..End]` | 位宽 | 字节边界对齐 | 字段标识符 | 取值域与规范化约束 | 语义映射与代码基线对齐 |
| :---: | :---: | :---: | :--- | :--- | :--- |
| `0 .. 3` | `4b` | `Byte[0]` | `version` | `0b0001` (`v1`) | 协议版本（非 `1` 转入高版本前向信封逻辑） |
| `4 .. 17` | `14b` | `Byte[0..2]` | `campus_id` | `1 .. 16383` (`0` 拒绝) | 寄出高校与校区稳定 ID（映射 `Service.Scope`） |
| `18 .. 20` | `3b` | `Byte[2]` | `ink_palette` | `0 .. 7` | 寄出校区主题印泥色板摘要 |
| `21 .. 23` | `3b` | `Byte[2]` 末 | `scenic_motif` | `0 .. 7` | 寄出校区标志风物剪影摘要（**`Byte 0..2` 结束**） |
| `24 .. 25` | `2b` | `Byte[3]` 首 | `time_of_day` | `0=晨, 1=昼, 2=暮, 3=夜` | 寄信时辰（对齐 `ExploreDay.night` 与《一校三笺》晨/暮/夜） |
| `26 .. 27` | `2b` | `Byte[3]` | `season` | `0=春, 1=夏, 2=秋, 3=冬` | 季节位（精确对齐 `ExploreArchive.Entry.season` `0..3`） |
| `28 .. 30` | `3b` | `Byte[3]` | `weather` | `0=晴, 1=微风, 2=雨, 3=落花叶, 4=雪`；`5..7` 拒绝 | 天气位（精确对齐 `ExploreArchive.Entry.weather` `0..4`） |
| `31 .. 34` | `4b` | `Byte[3..4]` | `tpl_id` | `0 .. 15` | **句式骨架 ID**：16 套官方审校固定语法模板 |
| `35 .. 42` | `8b` | `Byte[4..5]` | `slot_site` | `0 .. 254` 为校区 `sites[i]` 序号；`255` 为通用邮筒 | **强类型词槽 1（地标槽）**：索引寄出校区公开 `Pack.sites`（现役校区 12~83 地点，预留至 255） |
| `43 .. 49` | `7b` | `Byte[5..6]` | `slot_moment` | `0 .. 127` | **强类型词槽 2（近况槽）**：128 条受审校园日常近况词块 |
| `50 .. 55` | `6b` | `Byte[6]` 末 | `slot_flavor` | `0..1` 映射 `SupperZh` 本校双菜品；`2..7` 本校风物；`8..63` 全局风物 | **强类型词槽 3（餐食风物槽）**：优先绑定本校特色晚饭（如油泼扯面/鲜虾肠粉/小锅米线）（**`Byte 0..6` 结束**） |
| `56 .. 61` | `6b` | `Byte[7]` 首 | `slot_wish` | `0 .. 63` | **强类型词槽 4（邀约槽）**：64 条受审温暖结语与串门邀约 |
| `62 .. 66` | `5b` | `Byte[7..8]` | `stamp_0` | `0=未贴`, `1..31` 为校区第 $k$ 枚可收集纸印 | **纸印贴纸槽 1**（信笺左上角，现役每校区 20 枚纸印） |
| `67 .. 71` | `5b` | `Byte[8]` | `stamp_1` | `0=未贴`, `1..31` | **纸印贴纸槽 2**（信笺右下落款旁） |
| `72 .. 76` | `5b` | `Byte[9]` | `stamp_2` | `0=未贴`, `1..31` | **纸印贴纸槽 3**（信封折口封泥处） |
| `77 .. 89` | `13b` | `Byte[9..11]` | `sender_avatar` | 见下方双态联合体约束（非法保留位非零即拒绝） | **寄信人伙伴 / 折纸校猫微缩外观快照**：<br>• `Bit 77 == 0`（内置伙伴）：`[78..80]` `3b` `Figure` (`0..4`，`5..7` 拒绝) + `[81..83]` `3b` `Gear` (`Scarf\|Lantern\|Backpack`，对齐 `PlayerProfile.Look`) + `[84..85]` `2b` 邮票姿态 + `[86..89]` `4b` **强制置 `0000`**；<br>• `Bit 77 == 1`（自定义折纸猫快照）：`[78..81]` `4b` 底纸色 + `[82..84]` `3b` 核心花斑类 + `[85..86]` `2b` TNR 剪耳特征 + `[87..89]` `3b` 标志轻信物缩略 |
| `90 .. 103` | `14b` | `Byte[11..12]` 末 | `epoch_day` | `0 .. 16383` | **相对纪元天数**：自纪元 `2026-01-01 UTC` 起算的自然日数，覆盖 **44.86 年**（至 `2070-11-08`）（**`Byte 0..12` 载荷区精确结束，共 13 Bytes**） |
| `104 .. 119` | `16b` | `Byte[13..14]` | `crc16_ccitt` | `CRC-16/CCITT-FALSE` | 覆盖 `Byte[0..12]`（`104 bits`）：生成多项式 $G(x) = x^{16} + x^{12} + x^5 + 1$（`0x1021`），初值 `0xFFFF`，无反射，异或输出 `0x0000`（**总帧 `Byte 0..14` = 15 Bytes = 120 bits 结束**） |

---

### 2.3 协议 B：`OC-CAT-...`（折纸校猫认领与配方短码）

- **总帧长**：**`160 bits` = `20 bytes`**（业务载荷 `112 bits / 14 bytes` + 内层完整性校验 `CRC-16-CCITT` `16 bits / 2 bytes` + 外层前向纠错码 `Reed-Solomon RS(20, 16)` `32 bits / 4 bytes`）。
- **Crockford Base32 编码长度精确计算**：
  $$L_{\text{B32}}^{\text{CAT}} = \frac{160\text{ bits}}{5\text{ bits/char}} = \mathbf{32\text{ 个易读字符}} \quad (\text{零填充位})$$
  加上协议前缀 `OC-CAT-`，格式化为 `OC-CAT-XXXXXXXX-XXXXXXXX-XXXXXXXX-XXXXXXXX`（含分隔符共 42 字符，有效字母数字 38 字符，精确契合《折纸校猫认领卡》底部票根约 40 字符排版预算）。
- **为什么协议 B 采用 `CRC-16 + RS(20,16)` 双层纠错架构？**
  校猫认领卡常在校友微信群、朋友圈、小红书中跨届流传数年，玩家极易对着压缩截图手敲 32 位字符。外层伽罗瓦域 $\text{GF}(2^8)$（本原多项式 $p(x) = x^8 + x^4 + x^3 + x^2 + 1$，`0x11D`）上的 **$\text{RS}(20, 16)$** 码最小汉明距离 $d_{\min} = n - k + 1 = 5$，可在**未知错误位置时自动纠回最多 $t = \lfloor (20-16)/2 \rfloor = 2$ 个任意损坏字节**（对应玩家手输打错 $1 \sim 2$ 个 Base32 字符无需重输即可静默自愈！）；而内层 **`CRC-16-CCITT`** 在 RS 译码输出后二次验签，将 RS 越界误纠（Miscorrection）导致的“错解成另一只猫”假阳性率压低至 $< 2^{-16} \times P_{\text{RS-alias}} \approx 1.5 \times 10^{-8}$。

#### 表 2-2：协议 B（`OC-CAT-...`）逐比特完整帧结构表（`160 bits`）

| 位偏移 `[Start..End]` | 位宽 | 字节边界对齐 | 字段标识符 | 取值域与规范化约束 | 语义映射与 `CatPaperRecipe` 对齐 |
| :---: | :---: | :---: | :--- | :--- | :--- |
| `0 .. 3` | `4b` | `Byte[0]` | `version` | `0b0001` (`v1`) | 协议版本（与协议 A 同构） |
| `4 .. 17` | `14b` | `Byte[0..2]` | `campus_id` | `1 .. 16383` (`0` 拒绝) | 校猫所属高校与校区稳定 ID |
| `18 .. 20` | `3b` | `Byte[2]` | `ink_palette` | `0 .. 7` | 所属校区主题印泥色板摘要 |
| `21 .. 23` | `3b` | `Byte[2]` 末 | `scenic_motif` | `0 .. 7` | 所属校区风物剪影摘要（**`Byte 0..2` 结束**） |
| `24 .. 27` | `4b` | `Byte[3]` 高 4 位 | `base_stock` | `0 .. 15`（16 色全定义） | **拼贴层 1 · 底纸主毛色**：宣纸奶白、暖橘卡纸、浅姜黄、乌金墨黑、青灰瓦楞、奶咖牛皮、银灰素描等 16 种带 `_Grain` 纤维质感底纸 |
| `28 .. 31` | `4b` | `Byte[3]` 低 4 位 | `coat_topology` | `0 .. 15`（`12..15` 预留拒绝） | **拼贴层 2a · 花斑剪纸拓扑**：纯色、八字开脸、奶牛警长、三花拼布、玳瑁碎金、狸花虎斑折纹、漩涡虎斑、暹罗重点色、马鞍斑、背部爱心片、乌云盖雪、渐层纸边（**`Byte 3` 结束**） |
| `32 .. 34` | `3b` | `Byte[4]` 首 | `pattern_tint` | `0 .. 7` | **拼贴层 2b · 叠层副花色变体**：控制双色/三花叠纸色相组合（当 `coat_topology == 0` 纯色时**强制置 `000`**，消除冗余隐蔽位） |
| `35 .. 38` | `4b` | `Byte[4]` | `paw_socks_mask` | `0b0000 .. 0b1111` | **拼贴层 3a · 四爪白袜位掩码** `[FL, FR, HL, HR]`：`1111` 为四只白手套（踏雪寻梅），支持单只不对称白袜 |
| `39 .. 40` | `2b` | `Byte[4..5]` | `chest_bib` | `0=无, 1=小三角白领巾, 2=大燕尾胸巾, 3=心形胸斑` | **拼贴层 3b · 胸口白领巾形态** |
| `41 .. 41` | `1b` | `Byte[5]` | `paw_bean_ink` | `0=樱花粉肉垫, 1=黑豆豉肉垫` | **拼贴层 3c · 翻爪肉垫印泥色** |
| `42 .. 43` | `2b` | `Byte[5]` | `eye_left_tint` | `0=琥珀, 1=翠绿, 2=冰蓝, 3=茶褐` | **拼贴层 4a · 左眼圆纸珠色泽** |
| `44 .. 45` | `2b` | `Byte[5]` | `eye_right_tint` | `0=琥珀, 1=翠绿, 2=冰蓝, 3=茶褐` | **拼贴层 4b · 右眼圆纸珠色泽**（`left != right` 原生精确还原任意左右配色的**鸳鸯异瞳白猫**） |
| `46 .. 47` | `2b` | `Byte[5]` 末 | `eye_shape` | `0=铜钱圆眼, 1=眯眯睡眼, 2=杏仁机警眼, 3=弯月笑眼` | **拼贴层 4c · 折纸眼型裁切**（**`Byte 5` 结束**） |
| `48 .. 48` | `1b` | `Byte[6]` 首 | `nose_ink` | `0=粉鼻头, 1=黑鼻头` | **拼贴层 4d · 鼻头纸点色** |
| `49 .. 50` | `2b` | `Byte[6]` | `whisker_mark` | `0=对称白须, 1=左嘴角偷吃痣, 2=右嘴角偷吃痣, 3=额头小月牙` | **拼贴层 4e · 面部微记号** |
| `51 .. 53` | `3b` | `Byte[6]` | `ear_tnr` | `0=完整折耳, 1=左耳TNR平口, 2=右耳TNR V口, 3=天生软折角, 4=岁月小缺角`；`5..7` 拒绝 | **拼贴层 5a · 耳廓与 TNR 科学救助剪耳位** |
| `54 .. 56` | `3b` | `Byte[6..7]` | `tail_style` | `0=长直尾, 1=半截短尾, 2=右Z麒麟折尾, 3=左Z麒麟折尾, 4=圆团兔尾, 5=问号卷尾`；`6..7` 拒绝 | **拼贴层 5b · 折纸尾型铰链位** |
| `57 .. 61` | `5b` | `Byte[7]` | `keepsake` | `0=无`, `1..24` 已定义轻信物（借书证/小饭勺/银杏叶/樱花/红山茶/小围巾/科普吊牌等），`25..31` 预留拒绝 | **拼贴层 6 · 校园轻信物枚举** |
| `62 .. 63` | `2b` | `Byte[7]` 末 | `temperament` | `0=蹭腿迎客, 1=高冷旁听, 2=食堂蹲守, 3=嗜睡晒太阳` | **小猫脾气行为状态机枚举**（**`Byte 0..7` 共 8 Bytes 精确结束**） |
| `64 .. 65` | `2b` | `Byte[8]` 首 | `mascot_status` | `0=在读驻校, 1=毕业领养(有家啦), 2=纸上长留(永远晒太阳)`；`3` 拒绝 | **校猫学籍人文印记状态** |
| `66 .. 73` | `8b` | `Byte[8..9]` | `haunt_day` | `0..254` 为公开 `sites[i]` 索引；`255=漫游` | **白昼作息出没公共地标索引** |
| `74 .. 81` | `8b` | `Byte[9..10]` | `haunt_dusk` | `0..254` 为公开 `sites[i]` 索引；`255=漫游` | **黄昏作息出没公共地标索引** |
| `82 .. 89` | `8b` | `Byte[10..11]` | `haunt_night` | `0..254` 为公开 `sites[i]` 索引；`255=漫游` | **入夜作息出没公共地标索引** |
| `90 .. 97` | `8b` | `Byte[11..12]` | `haunt_rain` | `0..254` 为公开 `sites[i]` 索引；`255=漫游` | **雨天避雨连廊/门廊公共地标索引** |
| `98 .. 104` | `7b` | `Byte[12..13]` | `nick_prefix_id` | `0=空前缀(单主词)`, `1..127` 受审前缀词根 | **安全双词根昵称前缀 ID** |
| `105 .. 111` | `7b` | `Byte[13]` 末 | `nick_stem_id` | `0 .. 127` 受审核心名主词根 | **安全双词根昵称主词根 ID**（**`Byte 0..13` 载荷区精确结束，共 14 Bytes = 112 bits**） |
| `112 .. 127` | `16b` | `Byte[14..15]` | `crc16_ccitt` | `CRC-16/CCITT-FALSE` (`0x1021`, `0xFFFF`) | 覆盖 `Byte[0..13]`，拦截 RS 译码越界假阳性（**`Byte 0..15` 共 16 Bytes 结束**） |
| `128 .. 159` | `32b` | `Byte[16..19]` | `rs_parity[4]` | $\text{RS}(20, 16)$ over $\text{GF}(2^8)$ (`0x11D`) | 系统码生成多项式 $g(x) = \prod_{i=0}^{3}(x - \alpha^i)$，提供 $t=2$ 字节自动纠错与 $e=4$ 字节擦除恢复（**总帧 `Byte 0..19` = 20 Bytes = 160 bits 结束**） |

### 2.4 白名单双词根组合昵称编码器（Zero-Injection Combinatorial Nickname Codec）

为彻底消除跨玩家短码传播中的自由文本昵称违规风险（脏话、涉政谐音、微信号谐音、人身攻击），同时保留真实高校校友给校猫起名的鲜活烟火气，设计正交双词库编码器 $\Phi_{\text{nick}}: \{0,\dots,127\} \times \{0,\dots,127\} \to \mathcal{L}_{\text{nick}} \cup \{\bot\}$：

1. **词根正交分区（Lexical Orthogonality）**：
   - **前缀表 $\mathcal{V}_{\text{pre}}$（$2^7 = 128$ 项）**：`[0] = ""`（无前缀），`[1..31]` 毛色与花纹词根（`橘`、`大橘`、`小橘`、`雪`、`墨`、`三花`、`玳瑁`、`狸花`、`奶牛`、`煤球`、`姜黄`、`奶咖`...），`[32..63]` 体态与亲昵修饰（`大`、`小`、`胖`、`圆`、`团`、`糯`、`阿`、`老`、`眯眯`、`歪歪`、`短尾`、`剪耳`...），`[64..95]` 校园植物与节气风物（`银杏`、`樱花`、`桂花`、`山茶`、`青苔`、`晚风`、`初雪`、`秋叶`...），`[96..127]` 公共空间善意定语（`早八`、`高数`、`图书馆`、`食堂`、`北门`、`南门`、`湖畔`、`连廊`...）。**严禁收录任何真实人名姓氏、涉密编号或政治敏感字根。**
   - **主词根表 $\mathcal{V}_{\text{stem}}$（$2^7 = 128$ 项）**：`[0..47]` 食物团点类（`汤圆`、`团子`、`麻薯`、`年糕`、`布丁`、`豆包`、`馄饨`、`米线`、`糖藕`、`泡馍`、`可乐`、`奶糖`、`花生`...），`[48..87]` 善意校园戏称类（`学长`、`学姐`、`院长`、`馆长`、`班长`、`课代表`、`警长`、`保安`、`同桌`、`舍长`、`助教`、`博士`、`饭搭子`...），`[88..127]` 形态信物类（`袜子`、`手套`、`围巾`、`咪咪`、`圆圆`、`点点`、`球球`、`大王`、`大侠`、`船长`...）。
2. **构建期全笛卡尔积穷举审计（Build-Time Exhaustive Cartesian Audit）**：
   - 总组合空间仅 $|\mathcal{V}_{\text{pre}}| \times |\mathcal{V}_{\text{stem}}| = 128 \times 128 = \mathbf{16,384}$ 个短字符串！
   - 在客户端构建与 CI 自检（`CampusAudit.Check`）中，无需依赖运行时启发式敏感词过滤，而是**在编译期 10 毫秒内穷举生成全部 16,384 个拼接结果及全拼/首字母音节序列**，对任何可能产生歧义谐音或生硬搭配的二元组 $(p, s)$ 显式记入静态位图 `BlockedNickBitmap`（$16384\text{ bits} = 2\text{ KB}$ 常量表）。UI 选名器置灰该组合，解码器遇到被屏蔽二元组直接判定非规范帧返回 $\bot$。
3. **跨网分享名与单机本地备注严格物理隔离**：
   - 玩家在单机《折纸猫谱》中仍可为爱猫填写仅自己可见的本地自由备注 `localRemark`（遵循 `PlayerProfile.Valid` 字符集校验，仅存储于本地 `User/MascotRemarks.json`），但**导出 `OC-CAT-...` 短码、印制分享明信片或生成社区 PR 草案时，序列化管线物理上不存在读取 `localRemark` 的字段通道**，只编码 `(nick_prefix_id, nick_stem_id)`。

---

## 三、明信片视觉打孔纹 / 二维码双模承载模型（Punched-Card & QR Visual Carrier）

玩家导出的《周末串门纪念明信片》与《折纸校猫认领卡》统一采用标准高清画幅 **$1600 \times 1000\text{ px}$**（`16:10` 折纸明信片比例），其中底部 $y \in [800, 1000)$（高 $200\text{ px}$）为带压痕撕线的 **「副券票根区（Perforated Stub Zone）」**，同时承载三种同源编码形态：
1. **左区**：**《八音盒打孔纸带点阵（Origami Punched-Hole Matrix, `OPM-v1`）》**——与游戏内《打孔纸带八音盒》美术语言完全融为一体，游戏客户端导入图片时优先扫描纸带孔位，并随孔位同步奏出 1.5 秒八音盒清脆和弦；
2. **右区**：**《微缩藏青压金二维码（Embossed Dual-Tone QR, ISO/IEC 18004 Version 3-Q）》**——供手机相机或微信长按直接唤起网页试玩版拆信接猫；
3. **底栏**：等宽活字印刷明文 `OC-POST-...` / `OC-CAT-...`——兜底人工手输。

### 3.1 社交平台图像退化信道建模 $H_{\text{social}}$

设原始导出图像为 $I_0(x, y)$，经微信聊天（非原图）、微信朋友圈、小红书或 QQ 群转发后的接收图像为：

$$I_{\text{rx}}(x, y) = \mathcal{C}_{\text{crop}} \Big( \mathcal{Q}_{\text{JPEG}, Q}\big( \mathcal{S}_{\text{YUV420}}( (I_0 * h_{\text{aa}}) \circ \mathbf{H}_s^{-1} ) \big) + \eta(x, y) \Big)$$

各退化算子的实测恶劣边界参数如下：
1. **分辨率下采样 $\mathbf{H}_s$**：长边压缩至 $1280\text{ px}$（$s = 0.8$）、$1080\text{ px}$（$s = 0.675$），乃至二次转发缩略图 $800 \times 500\text{ px}$（**极端缩放下界 $s_{\min} = 0.50$**），伴随轻微旋转/透视畸变（$|\theta| \le 10^\circ$）。
2. **色度子采样 $\mathcal{S}_{\text{YUV420}}$**：`Cb/Cr` 色度平面空间分辨率减半（$1/2 \times 1/2$），纯色相差异（如等亮度红底绿字）高频边缘严重混叠；**唯有亮度通道 $Y = 0.299R + 0.587G + 0.114B$ 保留 $1:1$ 全空间采样率**。
3. **DCT 块量化振铃 $\mathcal{Q}_{\text{JPEG}, Q}$**：质量因子 $Q \in [45, 75]$ 时，$8 \times 8$ 宏块边界产生 Gibbs 振铃与蚊式噪声（标准差 $\sigma_{\text{DCT}} \approx 0.035 \sim 0.075$ 归一化亮度单位）。
4. **社交信息流预览轻度裁边 $\mathcal{C}_{\text{crop}}$**：部分平台卡片预览自动裁切四周 $2\% \sim 4\%$ 边缘。

### 3.2 八音盒打孔纸带点阵（`OPM-v1`）精确像素几何规格

为在 $s_{\min} = 0.50$、JPEG $Q = 45$、`YUV 4:2:0` 与 $4\%$ 四周裁边下保持极高恢复率，设定以下几何与光度规范：

1. **抗裁边安全留白（Anti-Crop Guard Margin）**：
   - 所有定位锚点与编码孔位严格置于内缩安全框 $x \in [64, 1536]$、$y \in [824, 944]$ 内（距左/右边缘 $\ge 64\text{ px}$ [$4.0\%$]，距底边缘 $\ge 56\text{ px}$ [$5.6\%$]），四周即使被裁去 $4\%$ 亦不损失任何一颗定位锚点。
2. **统一物理矩阵容量（双协议同版刀模：`8 行音轨 × 24 列节拍 = 192 bits = 24 Bytes`）**：
   - 无论印制 `OC-POST` 还是 `OC-CAT`，明信片票根使用**完全相同的 $8 \times 24$ 打孔纸带物理网格**，由统一外层 **$\text{RS}(24, 17)$ over $\text{GF}(2^8)$**（$1\text{ Byte}$ 协议鉴别字 + $16\text{ Bytes}$ 业务帧 + $7\text{ Bytes}$ RS 校验字，最小距离 $d_{\min} = 8$）驱动：
     - 当承载 `OC-POST`（15 Bytes）时：`Byte[0] = 0xA5`（纸鹤魔数），`Byte[1..15]` 为完整 120-bit `OC-POST` 帧，`Byte[16] = 0x00`，`Byte[17..23]` 为 7 字节 RS 奇偶校验；
     - 当承载 `OC-CAT`（前 16 Bytes 为 112-bit 载荷 + 16-bit CRC16）时：`Byte[0] = 0x5A`（校猫魔数），`Byte[1..16]` 为 128-bit 核心载荷+CRC，`Byte[17..23]` 为 7 字节 RS 奇偶校验（解码成功后再由客户端本地确定性重算出标准 4 字节 $\text{RS}(20,16)$ 还原等价文本短码）。
   - 该矩阵最多可容忍 **$t = \lfloor 7/2 \rfloor = 3$ 整列（即最多 24 个打孔点！）同时被污损、手指遮挡或强压缩模糊**而 100% 无损恢复！
3. **网格步长、孔径与亮度对比度设计（纯 $Y$ 通道编码）**：
   - **网格中心步长（Cell Pitch）**：$p_x = p_y = \mathbf{16.0\text{ px}}$（24 列数据区宽 $384\text{ px}$，8 行音轨高 $128\text{ px}$；在 $s = 0.50$ 缩放后仍达 $p' = \mathbf{8.0\text{ px}}$，恰好跨越整块 JPEG $8\times 8$ DCT 宏块周期，彻底避免亚宏块混叠！）。
   - **打孔圆孔径（Aperture Radius）**：
     - 逻辑 `1`（已打孔）：绘制半径 $r_1 = \mathbf{5.0\text{ px}}$（直径 $d_1 = 10.0\text{ px}$，孔间距 $6.0\text{ px}$）的深藏青内凹阴影圆孔 `#173451`（亮度 $Y_1 = 0.186$）；压金装饰外环仅允许出现在 $r \in [5.2, 6.0]\text{ px}$ 环带，严禁侵入中心采样核；
     - 逻辑 `0`（未打孔纸面）：保持宣纸米白 `#FAF6EE`（亮度 $Y_0 = 0.968$），仅印极淡 $4\%$ 透明度音轨细虚线（$Y \ge 0.93$）。
     - **初始亮度差**：$\Delta Y_0 = Y_0 - Y_1 = \mathbf{0.782}$。
4. **四隅非对称折角定位锚点（Asymmetric Origami Finder Anchors）与上下同步齿孔导轨（Timing Rails）**：
   - 纸带四角各置一枚 $32 \times 32\text{ px}$ 同心回字形折纸定位靶 $(A_{\text{TL}}, A_{\text{TR}}, A_{\text{BL}}, A_{\text{BR}})$，其中仅右下靶 $A_{\text{BR}}$ 外框带 $45^\circ$ 折角缺口，唯一锁定纸带方向并直接求解平面单应性变换矩阵 $\mathbf{H} \in \mathbb{R}^{3\times 3}$（消除翻拍透视、缩放与旋转）；
   - 第 $-1$ 行（顶导轨）与第 $8$ 行（底导轨）印制固定交替牵引齿孔序列 `1, 0, 1, 0, ..., 1, 0`：
     - **局部亚像素相位纠偏**：逐列拟合齿孔质心修正纸带微弯曲；
     - **逐列自适应判决阈值 $T_c$**：由第 $c$ 列及邻列导轨实测明暗孔均值动态计算局部阈值：
       $$T_c = \frac{\hat{\mu}_{0,c} + \hat{\mu}_{1,c}}{2}$$
       彻底抵消翻拍屏幕时的手机阴影渐变与暗角效应！

### 3.3 微缩压金二维码（Embossed QR）几何规格

- **编码标准**：ISO/IEC 18004 **QR Version 3（$29 \times 29$ modules），纠错等级 Q（$25\%$ 字块纠错率）**，采用 Alphanumeric 模式（容量 77 字符，装入 42 字符 `OC-CAT-...` 绰绰有余）。
- **像素尺寸**：每模块边长 $m = \mathbf{5\text{ px}}$（主体 $145 \times 145\text{ px}$，四周静区 Quiet Zone 宽 $4m = 20\text{ px}$，总印区 $185 \times 185\text{ px}$，距右/底边缘留白 $\ge 56\text{ px}$）。在 $s = 0.50$ 缩放后每模块仍有 $2.5\text{ px}$，满足 Nyquist 采样下界（$\ge 2.0\text{ px/module}$）。
- **折纸视觉融合且不伤信噪比**：深色模块内部 $4 \times 4\text{ px}$ 核心区锁定纯藏青 `#173451`（$Y = 0.186$），仅在模块底边外沿叠加 $0.5\text{ px}$ 压金高光模拟活字压印凹凸感，不破坏扫码器二值化连通域。

### 3.4 采样容差与信噪比恢复边界定量推导

单应性逆变换重投影至标准坐标系后，对第 $(r, c)$ 格点中心施以截断半径 $\rho = 2.5\text{ px}$（标准差 $\sigma_k = 1.2\text{ px}$）的归一化二维高斯采样核 $W(u, v)$：

$$\hat{Y}_{r,c} = \sum_{(u,v) \in \mathcal{D}_\rho} W(u, v) \, Y_{\text{rect}}(x_c + u, y_r + v)$$

当亚像素配准误差为 $\delta = \sqrt{\delta_x^2 + \delta_y^2}$、下采样与 JPEG 低通等效高斯点扩散函数标准差为 $\sigma_{\text{blur}}(s) = \frac{0.65}{s}$ 时，孔中心有效亮度对比度衰减包络为：

$$\Delta Y_{\text{eff}}(s, \delta) = \Delta Y_0 \cdot \left(1 - \exp\!\left(-\frac{r_1^2}{2(\sigma_k^2 + \sigma_{\text{blur}}^2(s))}\right)\right) \cdot \exp\!\left(-\frac{\delta^2}{2(r_1^2 + \sigma_{\text{blur}}^2(s))}\right)$$

设等效加性量化与传感器噪声标准差为 $\sigma_n$，则单孔采样信噪比（$\text{SNR}$）与原始单比特误码率（Raw BER $p_b$）为：

$$\text{SNR}_{\text{dB}} = 20 \log_{10}\!\left(\frac{\Delta Y_{\text{eff}}(s, \delta)}{\sigma_n}\right), \qquad p_b = \frac{1}{2}\operatorname{erfc}\!\left(\frac{\Delta Y_{\text{eff}}(s, \delta)}{2\sqrt{2}\,\sigma_n}\right)$$

每列 8 比特构成 $\text{GF}(2^8)$ 上的一个符号，单列符号错误率 $p_{\text{sym}} = 1 - (1 - p_b)^8$。经 $\text{RS}(24, 17)$（纠错半径 $t = 3$）译码后，整张明信片视觉恢复失败概率上界为：

$$P_{\text{frame-fail}} = \sum_{k=4}^{24} \binom{24}{k} p_{\text{sym}}^k (1 - p_{\text{sym}})^{24 - k}$$

#### 表 3-1：主流社交传播链路下的视觉恢复信噪比与误帧率边界

| 传播链路工况 | 分辨率缩放因子 $s$ | 等效 JPEG $Q$ / 噪声 $\sigma_n$ | 配准容差 $\delta$ | 有效对比度 $\Delta Y_{\text{eff}}$ | 采样 $\text{SNR}_{\text{dB}}$ | 纠错前单孔 $p_b$ | $\text{RS}(24,17)$ 译码后整帧恢复成功率 $1 - P_{\text{frame-fail}}$ |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| 本地原图 / 微信勾选「原图」 | $1.00$ ($1600\times 1000$) | PNG / $\sigma_n \approx 0.008$ | $\le 0.4\text{ px}$ | $0.779$ | $39.8\text{ dB}$ | $< 10^{-30}$ | **$\approx 100\%$** |
| 微信聊天默认压缩 / 小红书单图 | $0.675$ ($1080\times 675$) | $Q \approx 65$ / $\sigma_n \approx 0.042$ | $\le 1.2\text{ px}$ | $0.742$ | $24.9\text{ dB}$ | $5.7 \times 10^{-19}$ | **$> 1 - 10^{-68}$** |
| 朋友圈多次转发二压图 | $0.50$ ($800\times 500$) | $Q \approx 50$ / $\sigma_n \approx 0.068$ | $\le 1.8\text{ px}$ | $0.671$ | $19.9\text{ dB}$ | $4.1 \times 10^{-7}$ | **$> 1 - 10^{-20}$** |
| **理论可靠恢复硬边界** | **$s_{\min} = 0.38$ ($608\times 380$)** | **$Q_{\min} = 35$ / $\sigma_n = 0.115$** | **$\delta_{\max} = 2.6\text{ px}$** | **$0.520$** | **$13.1\text{ dB}$** | **$1.18 \times 10^{-2}$** | **$99.14\%$**（低于此边界平滑引导手输底栏短码） |

> **工程恢复边界结论**：只要接收图片分辨率不低于 **$640 \times 400\text{ px}$**（原图 $0.4\times$）、JPEG 质量因子 $Q \ge 35$、四周裁边 $\le 4\%$、平面倾角 $|\theta| \le 15^\circ$ 且采样 $\text{SNR} \ge 13.1\text{ dB}$，`OPM-v1` 打孔点阵即可在单帧内实现 $>99\%$ 零人工干预解码。

---

## 四、跨版本与未安装校区包的前向兼容降级代数（Forward-Compatibility Algebra）

### 4.1 状态空间与谓词定义

对于任意接收到的候选比特串 $B$，设：
- $V_{\text{crc}}(B) \in \{0, 1\}$：外层 RS 纠错后内层 `CRC-16-CCITT` 校验及保留位规范化检查是否通过；
- $p_{\text{frame}} \in [1, 15]$：帧头协议版本（`Bit 0..3`）；$p_{\text{client}}$：当前客户端支持的最高协议主版本（当前 $p_{\text{client}} = 1$）；
- $c = \text{campus\_id}(B) \in [1, 16383]$：寄出校区标识；
- $v_{\text{client}} \in \mathbb{N}$：接收端内置 `ServiceCatalogZh.json` 的目录修订号（当前基线 `revision = 4`）；$v_{\text{sender}} = \text{since}(c)$ 为该校区首次并入官方目录的修订号；
- **目录知晓谓词 $K(c) \in \{0, 1\}$**：$K(c) = 1 \iff c \in \operatorname{Dom}(\text{Catalog}_{\text{client}})$（当该校区为官方主线校区时等价于 $v_{\text{client}} \ge v_{\text{sender}}$；若 $c$ 来自更新版本客户端新增高校或社区独立开发分支，则 $K(c) = 0$）；
- **本地包就绪谓词 $I(c) \in \{0, 1\}$**：$I(c) = 1 \iff$ 校区 $c$ 的场景与完整地标元数据 `Pack`（`Packs-v3/<id>.json` 与 `.campus` 包）已在本地安装就绪（注意：$I(c) = 1 \implies K(c) = 1$，因此 $(K=0, I=1)$ 为不可达空状态）；
- **词槽覆盖谓词 $S_{\text{lex}}(B) \in \{0, 1\}$**：帧内引用的全局活字词槽或轻信物枚举是否全部落在旧客户端当前词表上界之内。

### 4.2 完整决策真值表（Decision Truth Table）

| 降级层级 | $V_{\text{crc}}$ | 协议版本关系 | $K(c)$<br>(`v_client >= v_sender`) | $I(c)$<br>(本地包安装) | $S_{\text{lex}}$ | `OC-POST`（纸鹤来信）渲染与交互行为 | `OC-CAT`（折纸校猫卡）渲染与安家行为 | 本地持久化策略 |
| :---: | :---: | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **L0 · 原生完整态** | `1` | $p_{\text{frame}} = p_{\text{client}}$ | `1` | `1` | `1` | 精确渲染学校+校区全称、精确 `sites[slot_site].title` 地标名、`SupperZh` 本校菜名、3 枚校区专属矢量纸印与寄信人外观；激活「前往该地标」按钮 | 100% 还原 3D 折纸校猫与组合昵称，即刻投放到该校区 4 个 `siteId` 按昼/暮/夜/雨作息生活，解锁借阅证化身扮演 | 落盘原始规范化比特帧 $B$ |
| **L1 · 目录已知但包未装态** | `1` | $p_{\text{frame}} = p_{\text{client}}$ | `1` | `0` | `1` | **仍精确显示校名与校区名**（取自内置 `ServiceCatalogZh`）及 `SupperZh` 招牌晚饭菜名！仅地标词槽优雅降级为该校 `highlights` 概览词或 `「校园某处风景」`；纸印按 `motif_digest` 着色；显示「一键下载该校区包还原详情」 | **校猫 3D 模型与昵称完全不依赖校区包，立即可在借阅证预览与化身扮演逛其他已装大学！** 驻校作息挂入 `PendingCampusCats[c]` 等待包安装 | 落盘原始规范化比特帧 $B$ |
| **L2 · 未知新高校纪念邮票态** | `1` | $p_{\text{frame}} = p_{\text{client}}$ | `0`<br>(`v_client < v_sender` 或社区新校) | `0` | `1` | **零报错、零崩溃**：提取帧头 `ink_palette` + `scenic_motif` 渲染一张高颜值 **《远方来信 · 通用风物纪念邮票》**（如紫茜印泥+观星台剪影，署 `「远方高校 · 邮戳 #XXXX」`）；本校私有菜品槽 `[0..7]` 降级为 `「一份热腾腾的远方食堂晚饭」`，全局词槽原样精准显示 | **仍 100% 渲染出完整 3D 折纸校猫与安全昵称**，授予《远方客座小猫》印记收入同学录并允许即刻化身扮演；校区归属标为 `「远方高校 #XXXX」` | 落盘原始规范化比特帧 $B$ |
| **L3 · 局部新词槽同态降级态** | `1` | $p_{\text{frame}} = p_{\text{client}}$ | `0` 或 `1` | `0` 或 `1` | `0` | 仅将超出本地小版本词表上界的个别词槽经同态缺省映射 $\pi_{\text{default}}(\text{slot\_type})$ 替换为同词性通用温柔短语（保证整句语法 100% 通顺），其余已知校名/地标/外观照常精确渲染 | 若 `keepsake` 为新版本新增挂件 ID，仅挂件槽降级为无挂件/通用小纸鹤，毛色、花斑、异瞳、TNR 剪耳与昵称 100% 原样呈现 | 落盘原始规范化比特帧 $B$（**严禁把降级缺省值覆写回帧！**） |
| **L4 · 高主版本前向信封态** | `1` | $p_{\text{frame}} > p_{\text{client}}$ | 任意 | 任意 | 任意 | 利用跨版本冻结的首 24-bit 帧头（`campus_id + motif_digest`）渲染一枚 **《未拆封的未来火漆信封》**，提示 `「来自新版折纸邮局的来信，已安全收进邮筒，更新游戏后自动拆阅」` | 渲染对应印泥色板的 **《远方猫爪火漆拜帖》**，先安全收进《折纸猫谱》待更新客户端后自动唤醒 | 无损落盘原始帧字节流 |
| **L5 · 损坏或非规范拒绝态** | `0` | 任意 | 任意 | 任意 | 任意 | **无状态硬拒绝**：不写入任何存档，UI 温和提示 `「邮戳有些模糊，纸鹤迷路啦——请核对短码是否漏字」` | **无状态硬拒绝**：不写入存档，提示 `「认领卡折痕模糊，没能看清小猫花色」` | **零落盘（0 Bytes Written）** |

### 4.3 解码与延迟升格状态流图

```mermaid
flowchart TD
    In["输入源：手输短码 / 明信片 PNG 打孔纸带 / 微缩二维码"] --> Lex["词法正规化与前缀分流\n剥离连字符，I/L->1, O->0，含 U 或长度不符即拒"]
    Lex -->|"词法非法"| L5["L5 无状态拒绝\n提示邮戳模糊，零存档写入"]
    Lex -->|"OC-POST (24 Base32 -> 120b)"| CheckA["CRC-16-CCITT 校验\n及保留位规范化核验"]
    Lex -->|"OC-CAT (32 Base32 -> 160b)"| CheckB["RS(20,16) 自动纠错 (t<=2 Bytes)\n+ 内层 CRC-16-CCITT 二次核验"]
    CheckA -->|"失败"| L5
    CheckB -->|"不可恢复或规范化失败"| L5
    CheckA -->|"通过"| Store["幂等指纹去重落盘\n仅持久化原始规范化比特帧 B"]
    CheckB -->|"通过"| Store
    Store --> Ver{"帧协议版本判定\np_frame vs p_client"}
    Ver -->|"p_frame > p_client"| L4["L4 前向密封火漆信封态\n读取首 24b 冻结头着色保存"]
    Ver -->|"p_frame == p_client"| CatCheck{"查询本地目录谓词 K(c)\ncampus_id 是否在 ServiceCatalog 中"}
    CatCheck -->|"K(c) == 0 (未知新高校)"| L2["L2 远方来信通用风物纪念邮票态\n按 ink_palette + scenic_motif 渲染\n校猫 3D 本体仍 100% 可扮演"]
    CatCheck -->|"K(c) == 1 (目录已知)"| PackCheck{"查询本地包状态 I(c)\nCampusPackages.Ready(scene)"}
    PackCheck -->|"I(c) == 0 (尚未下载校区包)"| L1["L1 已知校名与晚饭菜名态\n地标暂显概览，校猫挂入待入驻队列"]
    PackCheck -->|"I(c) == 1 (校区包已就绪)"| L0["L0 原生完整还原态\n精确还原 siteId 地标名、纸印与校猫四时辰驻点"]
    L2 -.->|"未来客户端升级目录\nK(c): 0 -> 1"| PackCheck
    L1 -.->|"玩家下载安装该校区包\nI(c): 0 -> 1 (零存档改写自动重投影)"| L0
    L0 -.->|"玩家卸载校区包释放空间\nI(c): 1 -> 0 (存档无损退回 L1)"| L1
```

### 4.4 延迟升格幂等性代数定理（Idempotent Upgrade Homomorphism）

定义客户端环境偏序格 $\mathcal{E} = (\mathcal{C}, \mathcal{I}, \mathcal{W})$，其中 $\mathcal{C}$ 为已知校区目录映射，$\mathcal{I} \subseteq \operatorname{Dom}(\mathcal{C})$ 为已安装校区包集合，$\mathcal{W}$ 为受审词库映射；当客户端版本升级或安装新校区包时，环境发生单调扩张 $\mathcal{E}_t \preceq \mathcal{E}_{t'}$（即 $\mathcal{C}_t \subseteq \mathcal{C}_{t'}$、$\mathcal{I}_t \subseteq \mathcal{I}_{t'}$、$\mathcal{W}_t \subseteq \mathcal{W}_{t'}$）。

**架构铁律**：本地信箱与猫谱存档文件（`Foldbook.Postbox.Inbox.json`、`Foldbook.Mascots.Claimed.json`）**永远只存储通过校验的原始规范化比特帧 $B \in \{0,1\}^{120 \lor 160}$**，绝不将降级后的临时占位文案（如 `"远方未知高校"`）烘焙进存档。UI 展示与场景生成均定义为纯投影算子 $\mathcal{R}(B \mid \mathcal{E}_t)$：

1. **信息无损与自动升格律**：对任意合法帧 $B$，无论玩家在旧版未装包的 $\mathcal{E}_0$ 下先拆信再升级至 $\mathcal{E}_2$，还是直接在完整环境 $\mathcal{E}_2$ 下首次拆信，其最终投影严格恒等：
   $$\mathcal{R}\big(\operatorname{Save}(B, \mathcal{E}_0) \;\big|\; \mathcal{E}_2\big) \equiv \mathcal{R}(B \mid \mathcal{E}_2)$$
   即一旦玩家日后更新版本或安装了朋友所在的高校包，原本显示为《远方风物纪念邮票》的旧来信与客座校猫在下次翻开借阅证时**零网络请求、零数据迁移地自动升格为完整校名、真实地标名与校区常驻校猫**。
2. **可逆卸载安全律**：与 `EveningProof.cs` 中卸载重装测试一致，当玩家卸载某校区包（$\mathcal{I}_{t'}(c): 1 \to 0$）时，$\mathcal{R}(B \mid \mathcal{E}_{t''})$ 平滑回退至 `L1` 态，绝不抛出空引用异常，亦不丢失任何一封异地来信。

---

## 五、信息论级内容安全与反滥用形式化证明（Information-Theoretic Safety Proof）

### 5.1 威胁模型（Threat Model）

设攻击者拥有客户端完整开源代码与逆向能力（白盒对手模型，遵循 Kerckhoffs 原则：安全性绝不依赖编码算法保密，不设易被逆向提取的所谓“客户端签名私钥”），考察四类核心攻击向量：

- **$\mathcal{T}_1$（任意比特篡改与畸形帧模糊攻击）**：攻击者脱离游戏 UI，用脚本构造任意比特串 $B^* \in \{0,1\}^*$ 或篡改明信片打孔像素，企图引发数组越界、反序列化代码执行、WebGL DOM/XSS 注入或非法状态写入。
- **$\mathcal{T}_2$（敏感词 / 涉密院系信息 / 黑灰产联系方式隐蔽夹带）**：攻击者试图利用短码传输涉密科研院所名称、违禁政治/色情词汇、微信号/QQ号/手机号/外部网址。
- **$\mathcal{T}_3$（批量伪造刷屏与本地资源耗尽攻击）**：攻击者在公开社区散布成百上千条合法格式短码，诱导玩家导入以撑爆本地存档或导致单校区生成过量实体掉帧。
- **$\mathcal{T}_4$（现实流浪猫隐秘窝点精准测绘与虐猫定位威胁）**：现实恶意人员试图解析校友分享的 `OC-CAT-...` 短码，反推某只真实校猫夜间栖息草丛、偏僻产房或灌木死角的精确三维坐标 $(x,y,z)$ 或 GPS 经纬度。

---

### 5.2 定理一：输出空间封闭性与自由文本隐蔽信道零容量证明

**定义 5.1（受审安全语义空间 $\mathcal{L}_{\text{safe}}$）**：
令客户端只读内置（或经官方社区 PR 合规审查签发）的有限词库集合族为 $\{\mathcal{V}_k\}_{k=1}^m$。双协议解码器 $D = \mathcal{V}_{\text{canon}} \circ \mathcal{F}_{\text{FEC}} \circ \mathcal{N}$ 是从输入字符串空间 $\Sigma^*$ 到有限笛卡尔积加上拒绝元 $\{\bot\}$ 的确定性全函数：

$$D_{\text{POST}}: \Sigma^* \to \mathcal{L}_{\text{safe}}^{\text{POST}} \cup \{\bot\}, \qquad D_{\text{CAT}}: \Sigma^* \to \mathcal{L}_{\text{safe}}^{\text{CAT}} \cup \{\bot\}$$

其中有效语义输出空间严格定义为各强类型有限枚举集合的子集：

$$\mathcal{L}_{\text{safe}}^{\text{POST}} \subset \mathcal{V}_{\text{campus}} \times \mathcal{V}_{\text{motif}} \times \mathcal{V}_{\text{env}} \times \mathcal{V}_{\text{tpl}} \times \mathcal{V}_{\text{site}} \times \mathcal{V}_{\text{moment}} \times \mathcal{V}_{\text{flavor}} \times \mathcal{V}_{\text{wish}} \times \mathcal{V}_{\text{stamp}}^3 \times \mathcal{V}_{\text{avatar}} \times \mathcal{V}_{\text{day}}$$

$$\mathcal{L}_{\text{safe}}^{\text{CAT}} \subset \mathcal{V}_{\text{campus}} \times \mathcal{V}_{\text{motif}} \times \mathcal{V}_{\text{recipe}} \times \mathcal{V}_{\text{temper}} \times \mathcal{V}_{\text{status}} \times \mathcal{V}_{\text{site}}^4 \times \big((\mathcal{V}_{\text{pre}} \times \mathcal{V}_{\text{stem}}) \setminus \mathcal{B}_{\text{blocked}}\big)$$

上述空间的信息熵绝对上界分别为：

$$H\big(\mathcal{L}_{\text{safe}}^{\text{POST}}\big) \le \log_2 \big|\mathcal{L}_{\text{safe}}^{\text{POST}}\big| < 104\text{ bits}, \qquad H\big(\mathcal{L}_{\text{safe}}^{\text{CAT}}\big) \le \log_2 \big|\mathcal{L}_{\text{safe}}^{\text{CAT}}\big| < 112\text{ bits}$$

**定理 5.1（自由文本与未授权语义零可达性 / Zero Free-Text Channel Capacity）**：
*对于任意不属于官方预审安全表现集 $\mathcal{R}(\mathcal{L}_{\text{safe}})$ 的自由文本消息、涉密词汇、数字串联系方式或未授权图像载荷 $m_{\text{unsafe}} \in \mathcal{M}_{\text{arbitrary}} \setminus \mathcal{R}(\mathcal{L}_{\text{safe}})$，以及任意攻击者构造的输入串 $s^* \in \Sigma^*$，接收端渲染输出 $Y = \mathcal{R}(D(s^*))$ 满足：*

$$\Pr\big[Y = m_{\text{unsafe}}\big] \equiv 0$$

*且从攻击者试图注入的任意非白名单自由文本随机变量 $X_{\text{free}}$（满足 $\operatorname{supp}(X_{\text{free}}) \cap \mathcal{R}(\mathcal{L}_{\text{safe}}) = \emptyset$）到接收端屏幕非白名单语义事件 $\tilde{Y} = \mathbb{I}[Y \notin \mathcal{R}(\mathcal{L}_{\text{safe}}) \cup \{\text{StaticErrorNotice}\}]$ 的香农信道容量严格为零：*

$$C_{\text{free-text}} = \max_{P(X_{\text{free}})} I(X_{\text{free}} \,;\, \tilde{Y}) = 0\text{ bits/frame}$$

**严格证明**：
1. **无字符码点解释路径（Zero Code-Point Interpretation）**：遍历表 2-1 与表 2-2 的全部 $120\text{ bits}$ 与 $160\text{ bits}$，解码管线中**不存在任何一个比特被解释为 `ASCII`、`UTF-8`、`UTF-16` 字符码点、十进制电话数字序列或像素颜色流**。所有整数字段仅用作只读静态数组 `ReadOnlySpan<T>` 的有界下标查找 $A[i]$（越界或落入未分配枚举区间即由 $\mathcal{V}_{\text{canon}}$ 映射为 $\bot$）。
2. **语法生成树闭合性（Context-Free Grammar Closure）**：
   - 对 `OC-POST`，每一套句式骨架 $T_k \in \mathcal{V}_{\text{tpl}}$ 仅含 4 个强类型占位符 $(\tau_{\text{site}}, \tau_{\text{moment}}, \tau_{\text{flavor}}, \tau_{\text{wish}})$，不同词槽严格类型隔离，不可跨槽混填，亦不支持任意长度循环拼接（树深恒为 $1$）。由于有限集合的笛卡尔积仍为有限集合，且每一词库元素不含阿拉伯数字串、网址符号（`@`, `.com`, `://`）及敏感院系字样，故任意组合生成的完整句子必然不含任何联系方式、外链或涉密短语。
   - 对 `OC-CAT`，唯一涉及名称生成的 $(p, s) \in (\mathcal{V}_{\text{pre}} \times \mathcal{V}_{\text{stem}}) \setminus \mathcal{B}_{\text{blocked}}$ 已在编译期经全空间 $16,384$ 项完备穷举审计，保证 $\forall (p, s) \notin \mathcal{B}_{\text{blocked}}$，拼接词 $p \circ s$ 恒为合规校猫昵称。
3. **冗余位隐蔽信道清零（Zero Slack-Bit Covert Channel）**：
   - 编码层：$120 \bmod 5 = 0$ 且 $160 \bmod 5 = 0$，Base32 尾字符无多余悬空比特；
   - 字段层：所有条件分支未用位（如 `OC-POST` 内置伙伴分支的 `Bit 86..89`、`OC-CAT` 纯色花斑分支的 `Bit 32..34`）以及全部预留枚举值均实施 **严格零值/定义域规范化断言（Strict Canonical Rejection）**——任何携带非零私货比特的帧均被判定为 $D(s^*) = \bot$ 且**零字节落盘**。因此攻击者甚至无法利用本地存档文件作为盲中继存储未渲染的隐写比特。 $\blacksquare$

> **关于外部事先约定密码本（Out-of-Band Codebook）的边界说明**：信息论上，只要一个系统允许玩家在 $>1$ 种合法明信片间做选择（$|\mathcal{L}_{\text{safe}}| > 1$），两个在游戏外早已私聊串通好密码本的人总能约定“寄桂花糖藕代表明天见”。但这需要双方**事先已具备外部自由通信信道**；对于任何未串通的普通玩家而言，收到的永远只是一张100% 温暖合规的折纸校园明信片或小猫卡，**攻击者绝无可能向陌生玩家单向投递可读的违规口号、涉密信息或黑灰产导流联系方式**。

---

### 5.3 定理二：粗粒度空间量化与现实隐秘猫窝零暴露证明

**定理 5.2（现实空间坐标不可逆粗化与猫窝隐私下界）**：
*设某高校现实物理校园平面区域为连续有界域 $\Omega \subset \mathbb{R}^2$，以现实精准寻窝分辨率 $\delta = 0.5\text{ m}$ 离散化为网格空间 $\Omega_\delta$（对于典型 $800\text{ m} \times 800\text{ m}$ 校区，$|\Omega_\delta| = 2.56 \times 10^6$ 格，单点先验位置熵 $H(\mathbf{x}_{\text{real}}) \approx 21.29\text{ bits}$）。在 `OC-POST` 与 `OC-CAT` 协议下：*
1. *对于位于公开地标覆盖区之外的任意现实隐秘角落/灌木猫窝 $\mathbf{x}_{\text{nest}} \in \Omega_{\text{hidden}} = \Omega_\delta \setminus \bigcup_{s \in \mathcal{S}_{\text{public}}} \Omega_s$，协议帧 $B$ 泄露的位置互信息恒为零：*
   $$I(\mathbf{x}_{\text{nest}} \,;\, B) = 0\text{ bits}$$
2. *即便校猫日常活动关联到某一公开地标 $s = Q_{\text{site}}(\mathbf{x}) \in \mathcal{S}_{\text{public}}$（每个宏观公共地标关联现实开放区域面积下界 $\operatorname{Area}(\Omega_s) \ge A_{\min}$），攻击者获知完整短码 $B$ 后，对该猫现实具体微位置的条件香农熵（剩余位置不确定度）恒满足硬下界：*
   $$H(\mathbf{x}_{\text{real}} \mid B) = H(\mathbf{x}_{\text{real}} \mid s) \ge \log_2\!\left(\frac{A_{\min}}{\delta^2}\right)$$

**严格证明**：
1. **协议层零连续坐标字段**：检查表 2-1（`slot_site`，`8 bits`）与表 2-2（`haunt_day/dusk/night/rain`，各 `8 bits`），双协议帧中**不存在任何浮点或定点三维坐标 $(x, y, z)$、局部偏移向量 $(\Delta x, \Delta z)$ 或照片 EXIF GPS 字段**（且本地照片转 `CatPaperRecipe` 在纯内存像素色块提取后立即销毁图像缓冲区，从不读取 EXIF 元数据）。
2. **多对一粗粒度不可逆投影 $Q_{\text{site}}$**：所有地点引用只能取自校区包经 `CampusAudit` 审核的公开宏观建筑/大道集合 $\mathcal{S}_{\text{public}}(c)$（如 `"Library"` 多语种图书馆、`"ZhongnanDining"` 二食堂、`"GinkgoWalk"` 银杏道；严禁收录涉密院系、内部实验室或偏僻死角）。
3. **数值下界核算**：宏观公共地标开敞区面积 $A_{\min} \ge 2,500\text{ m}^2$（例如 $50\text{ m} \times 50\text{ m}$ 的食堂广场或百米林荫道），在 $\delta = 0.5\text{ m}$ 网格下包含至少 $\frac{2500}{0.25} = 10,000$ 个微位置单元。在无额外侧信道条件下，给定 `siteId = s` 后的条件熵 $H(\mathbf{x}_{\text{real}} \mid B) \ge \log_2(10000) \approx \mathbf{13.29\text{ bits}}$（即仍存在 $\ge 2,500\text{ m}^2$ 的宏观模糊区），且游戏内校猫驻留点由场景折纸长椅/门廊预设锚点驱动，与现实灌木死角彻底解耦，从协议数学结构上封死了利用游戏短码精准测绘现实隐秘猫窝的路径。 $\blacksquare$

---

### 5.4 客户端零后端反刷屏与存档资源边界（Anti-Spam & Resource Quotas）

针对威胁 $\mathcal{T}_3$，在纯客户端无中心服务器架构下建立三道确定性防护闸门：

1. **显式交互确认门（Human-Intent Confirmation Gate）**：
   - 无论通过网页 URL Hash（`#code=OC-POST-...`）还是剪贴板/图片导入，客户端**绝不静默自动写入存档**，必须先在内存态弹出明信片/校猫预览卡，由玩家主动按下 **E / 确认收下** 后方才入库，彻底阻断网页恶意链接后台批量灌库。
2. **帧指纹幂等去重（SHA-256 Frame Deduplication）**：
   - 以规范化比特帧 $B$ 的前 64 位哈希 `FrameKey = SHA256(B)[0..7]` 作为唯一主键；重复导入同一串短码（或同一张明信片的不同压缩截图）满足严格幂等 $\operatorname{Import}(S, B) = S$，仅聚焦展示已有记录，绝不重复占槽。
3. **有界环形配额与场景同屏上限（Bounded Storage & Spawn Cap）**：
   - **存储硬上限**：本地邮筒未归档队列上限 `MaxActiveInbox = 64` 封，同学录永久收藏邮戳册上限 `MaxArchivedPostcards = 256` 封（每封仅存 `15 Bytes` 原始帧 + `8 Bytes` 本地接收时间戳 = `23 Bytes`，满额总磁盘占用 **$< 8\text{ KB}$**！）；自定义认领校猫图鉴上限 `MaxClaimedMascots = 128` 只（满额总磁盘占用 **$< 4\text{ KB}$**！）。
   - **同屏渲染预算隔离**：单座校区场景内同时激活实体化的自定义认领校猫上限锁定为 `MaxSpawnedCustomCatsPerCampus = 5` 只（玩家可在《折纸猫谱》中勾选“常驻出场”星标，其余小猫安静栖息于图鉴夹页或按日轮换登场），确保低配核显与 WebGL 浏览器帧率恒定不受导入数量影响。

---

## 六、核心工程验收指标汇总（供后续 `docs/spec/` 切片立项直接引用）

| 维度 | 协议 A：`OC-POST-...`（纸鹤传书） | 协议 B：`OC-CAT-...`（校猫认领卡） |
| :--- | :--- | :--- |
| **二进制总帧长** | `120 bits`（`15 Bytes`，零填充位） | `160 bits`（`20 Bytes`，零填充位） |
| **Crockford Base32 字符数** | **载荷 `24` 字符**；含 `OCPOST` 头共 **`30` 个有效易读字符** | **载荷 `32` 字符**；格式化 `OC-CAT-` 共 `38` 个有效字符（含 `-` 42 字符） |
| **检错 / 自愈能力** | `CRC-16-CCITT`（100% 检出 $\le 16\text{b}$ 突发错误，误放行率 $2^{-16}$） | 外层 $\text{RS}(20,16)$ 自动纠回 **$2\text{ Bytes}$ 手输错字** + 内层 `CRC-16-CCITT` 验签 |
| **明信片双模视觉承载** | `OPM-v1` $8\times 24$ 八音盒打孔点阵（$\text{RS}(24,17)$，$t=3$ 列纠错）+ `QR v3-Q` | 同版 $8\times 24$ 八音盒打孔点阵（魔数 `0x5A` 区分）+ `QR v3-Q` |
| **抗微信/朋友圈压缩下界** | 分辨率 $\ge 640\times 400$（$s \ge 0.38$）、JPEG $Q \ge 35$、四周裁边 $\le 4\%$、$\text{SNR} \ge 13.1\text{ dB}$ | 同左，整帧视觉一次解码成功率 $> 99.1\%$ |
| **未装包 / 旧客户端兼容** | 落盘原始 `15B` 帧，`motif_digest` 渲染通用风物纪念邮票，装包后零迁移自动升格 | 落盘原始 `20B` 帧，**未装包即可立即渲染并扮演 3D 折纸校猫**，装包后自动入驻 `siteId` |
| **自由文本隐蔽信道容量** | **$0\text{ bits/frame}$**（无字符码点解释、严格零填充位与保留位规范化拒绝） | **$0\text{ bits/frame}$**（双词根 $128\times 128$ 编译期全穷举审计 + 本地备注物理隔离） |
| **现实隐秘猫窝暴露互信息** | $I(\mathbf{x}_{\text{nest}}; B) = 0$（仅 `8b` 公开 `siteId`，无连续 $XYZ$ 坐标） | $I(\mathbf{x}_{\text{nest}}; B) = 0$，公开地标内微位置剩余不确定度 $\ge 13.29\text{ bits}$ |
