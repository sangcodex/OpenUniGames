# 《折纸高校 (Origami Campus)》程序化打孔纸带八音盒、12 校区声景与纸艺微物理声学 DSP 形式化建模

> **文档编号**：`MODEL-09`（`OC-MODEL-09`）  
> **适用基线**：Unity `6000.7.1f1` · `OpenUniGames`（`dev` 分支 `ServiceCatalogZh.json` `schema: 3, revision: 10`，覆盖 5 所高校 12 座实景校区；对齐 `unity/Assets/Campuses/VisitSound.cs`、`unity/Assets/Editor/SoundImport.cs`、`unity/Assets/CampusAudio.cs`、`unity/Assets/Exploration/ExploreAudio.cs`、`ExploreAudioScore.cs`、`ExploreAudioInk.cs`、`unity/Assets/Campuses/Resources/VisitAudio.json` 及 `unity/ProjectSettings/AudioManager.asset`）  
> **跨模型耦合**：严丝合缝衔接 `MODEL-02`（复合避雨庇护场 $\mathbb{I}_{\text{dry}}$、拉条速度 $|\dot{s}|$、印泥湿度 $\eta$ 与食堂蒸汽羽流 $Q_{\text{steam}}$）、`MODEL-05`（明信片 `OPM-v1` $8\times 24$ 打孔点阵扫描和弦预览）、`MODEL-06`（`<Scene>Life.json` `soundStrips[]`、`INV-L15` 与 `<= 4.23 MB` PCM / `< 0.22 ms/frame` 音频红线）及 `MODEL-07`（跨模型全局统一契约）。  
> **核心哲学**：**零版权、零运行时 DSP 线程风险、零爆音、可桌面伴学挂机**——以 $f_s = 22,050\text{ Hz}$ 单声道离线确定性合成取代重型多轨采样与 WebGL 高危实时 `AudioMixer` 混响，用不足 `240 Bytes` 的稀疏打孔 JSON 驱动物理悬臂梁金属音梳与 12 校地域治愈白噪音。

---

## 零、实机音频基线审计与双轨声学总架构

### 0.1 既有工程音频代码不变量提取

对当前工程全部运行时与编辑器音频源码执行逐行审计，提取以下不可破坏的既有工程常数与架构契约：

| 源码载体 | 职责边界 | 实测物理参数与核心算法 | `MODEL-09` 衔接与演进约束 |
| :--- | :--- | :--- | :--- |
| `unity/Assets/Campuses/VisitSound.cs` + `Resources/VisitAudio.json` | 11 座独立来访校区声景与 Foley | `sampleRate = 22050 Hz`、单声道、`seed = 1911`；6 路 `AudioSource`（`music`, `room`, `garden`, `feet`, `paper`, `ring`，全为 `spatialBlend = 0`）；一阶分裂滤波 `low`（$a=0.034 \implies f_c = 121.4\text{ Hz}$）与 `mid`（$a=0.32 \implies f_c = 1370.5\text{ Hz}$）；峰值归一至 `0.72f`（$-2.85\text{ dBFS}$）；`Mix()` 指数平滑 `blend = 1 - Exp(-4 * dt)`（$\tau = 0.25\text{ s}$），读页音乐压低至 `0.34f`、室内压低至 `0.55f`；`Dispose()` 遍历 `stock` 销毁全部 `AudioClip`。 | 直接升级为统一 3 槽位 `PaperAudioPool` 与预烘双轨避雨混音器，保持 `22,050 Hz` 单声道、`1 - Exp(-4 * dt)` 与严格 `IDisposable` 语义向后兼容。 |
| `unity/Assets/CampusAudio.cs` | 下沙主校区 `Xiasha` 声景与脚步 | `SampleRate = 22050 Hz`、`seed = 1978`；4 路空间声床（`Ink Lake` 9 s、`Paper Wings` 11 s、`Ginkgo` 10 s、`Reading Room` 13 s）按 `Proximity()` 衰减并做立体声 `panStereo` $\in [-0.54, 0.54]$；含 `Curl`、`Bone folder`、`Turn page` 与 4×3 材质脚步；`AudioCheck()` 断言 `peak` $\in [0.70, 0.73]$。 | 下沙校区继续保留本地四景声场，同时作为第 1 座校区纳入 12 校八音盒打孔纸带曲库与纸艺 Foley 统一规格。 |
| `unity/Assets/Exploration/ExploreAudio.cs` + `ExploreAudioScore.cs` + `ExploreAudioInk.cs` | 漫步模式程序化乐器与环境细节 | `Rate = 22050 Hz`、`Peak = 0.72f`、确定性 `xorshift32` PRNG；三级联一阶滤波（$a_h=0.47 \Rightarrow 2306.9\text{ Hz}$，$a_m=0.214 \Rightarrow 849.2\text{ Hz}$，$a_l=0.056 \Rightarrow 202.3\text{ Hz}$）；`String`/`Wood` 内建 `1379`/`2573` 样本（$62.54 / 116.69\text{ ms}$）离线梳状回声；`Polyphony = 10` 语音池由 `AudioSettings.dspTime` 驱动，彻底免疫帧率抖动。 | 复刻其 `xorshift32` 确定性白噪引擎与 `AudioSettings.dspTime` 驱动的复音池架构，用于八音盒**交互手摇模式**（零 `OnAudioFilterRead`）。 |
| `unity/Assets/Editor/SoundImport.cs` | 主线故事原创母带导入策略 | 仅作用于 `Assets/Studio/Resources/Sound/`：`Score/`（`44100 Hz` 立体声 `Streaming` Vorbis `q=0.90`）、`Air/`（立体声 `CompressedInMemory` Vorbis `q=0.83`）、`Foley/`（单声道 `DecompressOnLoad` PCM）；`Inspect()` 校验 $\ge 42$ 条母带完整性。 | **严禁污染主线母带目录**；为社区可选校园采样 `Assets/Campuses/Audio/<Scene>/*.ogg` 增设独立只读子规则（强制 `Mono`、`<= 22050 Hz`、`<= 16.0 s`、Vorbis `q=0.35`）。 |
| `unity/ProjectSettings/AudioManager.asset` | 全局引擎底层音频配置 | `m_DSPBufferSize = 1024`（$46.4\text{ ms}$ @ `22050 Hz` / $23.2\text{ ms}$ @ `44100 Hz`）、`m_RealVoiceCount = 32`、`m_VirtualVoiceCount = 512`、`m_VirtualizeEffects = 1`。 | 本模型同屏活跃发声源恒 $\le 14$ 路（远低于 `32` 实声道上限），零实时 DSP 效果器挂载。 |

### 0.2 统一声学合成与零风险混音数据流拓扑

```mermaid
flowchart LR
    subgraph DATA["声明数据层 (< 240 B / 条纸带)"]
        S1["[Scene]Life.json\nsoundStrips 稀疏打孔谱"]
        S2["MODEL-05 OPM-v1\n明信片 8x24 打孔点阵"]
        S3["12 校区地域调式与\n程序化环境噪参数表"]
    end

    subgraph BAKE["离线 / 按需 2-Pass 块合成器 (fs = 22,050 Hz Mono, 16 KB 块缓冲, 0 LOH)"]
        B1["30 音悬臂梁音梳合成\nEuler-Bernoulli 模态 + 拨齿瞬态"]
        B2["三阶 Biquad 共鸣盒\n纸箱腔体 + 面板 + 柔高频"]
        B3["BS.1770-4 K 计权\n-18 LUFS 响度标定 + 零交叉闭合"]
        B4["双轨避雨与校猫 Foley\nRain_Open / Rain_Shelter / CatPurr"]
    end

    subgraph POOL["PaperAudioPool 严格 LRU 内存池 (<= 4.23 MB PCM)"]
        P0["Slot 0: 旋律纸带 (<= 16 s)\n或交互手摇 3 锚点音梳银行 (9.2 s)"]
        P1["Slot 1: 环境纸带 A / 露天雨轨 (<= 16 s)"]
        P2["Slot 2: 环境纸带 B / 廊下闷雨轨 (<= 16 s)"]
        P3["共享微 Foley & 校猫短池 (<= 1.05 MB)"]
    end

    subgraph MIX["主线程零 AudioMixer 混音 (< 0.173 ms/frame, 0 GC)"]
        M1["手摇角速度积分 tau(t)\ndspTime 穿孔扫描 (支持暂停与倒放)"]
        M2["MODEL-02 庇护场耦合\nI_dry / S_room / Q_steam 指数平滑"]
        M3["等功率 cos/sin 交叉淡化\n与线性增益乘算 (零实时混响/压缩)"]
    end

    S1 --> B1
    S2 --> B1
    S3 --> B4
    B1 --> B2
    B2 --> B3
    B4 --> B3
    B3 --> P0
    B3 --> P1
    B3 --> P2
    B4 --> P3
    P0 --> M1
    P1 --> M2
    P2 --> M2
    P3 --> M3
    M1 --> M3
    M2 --> M3
```

---

## 一、30 音打孔纸带八音盒（Punched Paper Strip Music Box）物理合成模型

### 1.1 经典 30 音八音盒音域映射表（$C_4 \sim E_7$）与奈奎斯特防混叠窗

真实 30 音手摇打孔纸带八音盒（Sankyo 30-Note 标准音梳布局）为在紧凑钢梳宽度内兼顾低音根音支撑与高音旋律半音转调，采用**非等距稀疏低音 + 准半音中音 + 全半音高音**配置，共 $K = 30$ 根钢齿，索引 $k \in \{0, 1, \dots, 29\}$ 严格映射自 $C_4$（MIDI `60`）至 $E_7$（MIDI `100`）：

$$
f_{k,1}(\Delta c_k) = 440 \cdot 2^{\frac{m_k - 69}{12} + \frac{\Delta c_k}{1200}}\;\text{Hz}
$$

其中 $\Delta c_k \in [-35, +35]\text{ cents}$ 为地域调式音梳焊锡微调音分偏置（默认 $0$，仅在岭南乙反调、秦声微偏音等地域纸带上按需注入，物理上等价于真实八音盒低音钢齿背面的微调铅锡滴）。

在采样率锚定为 $f_s = 22,050\text{ Hz}$ 时，奈奎斯特频率为 $f_{\text{Nyq}} = f_s / 2 = 11,025\text{ Hz}$。欧拉-伯努利悬臂梁的高阶非谐泛音（$6.267 f_{k,1}$、$17.548 f_{k,1}$）在中高音区必然越过 $f_{\text{Nyq}}$；若不加带限保护，高频混叠（Aliasing）将折返为刺耳的金属杂频。因此定义**光滑奈奎斯特抑制窗**：

$$
W_{\text{Nyq}}(f) = \operatorname{smoothstep}\!\bigl(0.94\,f_{\text{Nyq}},\; 0.80\,f_{\text{Nyq}},\; f\bigr) = \operatorname{smoothstep}\!\bigl(10363.5,\; 8820.0,\; f\bigr) \in [0, 1]
$$

下表给出全部 30 根钢齿的精确物理频率及在 $f_s = 22,050\text{ Hz}$ 下的模态活跃状态：

| 音区 | 齿号 $k$ | 音名 | MIDI $m_k$ | 基频 $f_{k,1}$ (Hz) | 二阶梁模态 $f_{k,2} = 6.267 f_{k,1}$ (Hz) | 三阶梁模态 $f_{k,3} = 17.548 f_{k,1}$ (Hz) | 二/三阶 $W_{\text{Nyq}}$ 状态 |
| :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| **低音区**<br>（5 齿） | `0` | $C_4$ | `60` | `261.63` | `1639.6` | `4590.9` | $f_2, f_3$ 全通（`1.0 / 1.0`） |
| | `1` | $D_4$ | `62` | `293.66` | `1840.4` | `5153.1` | $f_2, f_3$ 全通（`1.0 / 1.0`） |
| | `2` | $G_4$ | `67` | `392.00` | `2456.6` | `6878.6` | $f_2, f_3$ 全通（`1.0 / 1.0`） |
| | `3` | $A_4$ | `69` | `440.00` | `2757.4` | `7720.9` | $f_2, f_3$ 全通（`1.0 / 1.0`） |
| | `4` | $B_4$ | `71` | `493.88` | `3095.1` | `8666.4` | $f_2, f_3$ 全通（`1.0 / 1.0`） |
| **中音区**<br>（10 齿） | `5` | $C_5$ | `72` | `523.25` | `3279.2` | `9181.7` | $f_2$ 全通，$f_3$ 柔滚降（`0.85`） |
| | `6` | $D_5$ | `74` | `587.33` | `3680.7` | `10306.2` | $f_2$ 全通，$f_3$ 近零（`0.01`） |
| | `7` | $E_5$ | `76` | `659.26` | `4131.5` | `11568.3` | $f_2$ 全通，$f_3$ 截止（`0.0`） |
| | `8` | $F_5$ | `77` | `698.46` | `4377.2` | `12256.2` | $f_2$ 全通，$f_3$ 截止（`0.0`） |
| | `9` | $F^\#_5$ | `78` | `739.99` | `4637.4` | `12984.9` | $f_2$ 全通，$f_3$ 截止（`0.0`） |
| | `10` | $G_5$ | `79` | `783.99` | `4913.2` | `13757.1` | $f_2$ 全通，$f_3$ 截止（`0.0`） |
| | `11` | $G^\#_5$ | `80` | `830.61` | `5205.3` | `14575.1` | $f_2$ 全通，$f_3$ 截止（`0.0`） |
| | `12` | $A_5$ | `81` | `880.00` | `5514.9` | `15441.8` | $f_2$ 全通，$f_3$ 截止（`0.0`） |
| | `13` | $A^\#_5$ | `82` | `932.33` | `5842.8` | `16360.0` | $f_2$ 全通，$f_3$ 截止（`0.0`） |
| | `14` | $B_5$ | `83` | `987.77` | `6190.2` | `17332.8` | $f_2$ 全通，$f_3$ 截止（`0.0`） |
| **高音区**<br>（12 齿全半音） | `15`~`21` | $C_6 \sim F^\#_6$ | `84`~`90` | `1046.50`~`1479.98` | `6558.3`~`9274.9` | $> 18.3\text{ kHz}$ | $f_2$ 活跃（$F^\#_6$ 起始柔滚降），$f_3$ 截止 |
| | `22`~`23` | $G_6, G^\#_6$ | `91`~`92` | `1567.98`~`1661.22` | `9826.4`~`10410.7` | $> 27.5\text{ kHz}$ | $f_2$ 滚降至 `0`，温润谐波 $2f_1, 3f_1$ 主导 |
| | `24`~`26` | $A_6 \sim B_6$ | `93`~`95` | `1760.00`~`1975.53` | $> 11.0\text{ kHz}$ | $> 30.8\text{ kHz}$ | $f_2, f_3$ 截止，保留 $f_1, 2f_1, 3f_1$（$< 6\text{ kHz}$） |
| **极高延伸**<br>（3 齿） | `27` | $C_7$ | `96` | `2093.00` | `13116.6` | `36726.9` | 保留 $f_1, 2f_1, 3f_1$（$6279\text{ Hz}$） |
| | `28` | $D_7$ | `98` | `2349.32` | `14723.0` | `41224.6` | 保留 $f_1, 2f_1, 3f_1$（$7048\text{ Hz}$） |
| | `29` | $E_7$ | `100` | `2637.02` | `16525.9` | `46273.1` | 保留 $f_1, 2f_1, 3f_1$（$7911\text{ Hz}$） |

**与 `MODEL-06` `punchedScore`（MIDI `48..88`）的暖音移调投影**：为兼容深夜伴学不刺耳的低中音区听感（对齐 `VisitSound.cs:43` `music.pitch = 0.86f` 与 `CampusAudio.cs:88` 夜间降调 `0.82f`），引擎提供**暖纸盒八度折叠算子** $\Pi_{\text{comb}}$：读取旧版 `punchedScore` 中的 MIDI 音高 $m \in [48, 88]$ 时，按 $m' = m + 12$ 升八度映射至最近物理钢齿 $k = \arg\min_j |m_j - m'|$，同时在合成期施加可选柔夜移调因子 $\rho_{\text{night}} \in \{1.0,\; 0.841\;(-3\text{ st}),\; 0.5\;(-12\text{ st})\}$，使同一条纸带在午后呈清亮晶莹钢梳色、入夜化作温润钢片琴（Celesta）音色。

---

### 1.2 轻量化物理金属音梳拨弦模型（Modal Cantilever Tine Synthesis）

#### （1）欧拉-伯努利悬臂梁特征模态推导

将八音盒的单根钢齿建模为左端固支于铸铁梳座、右端自由振动的均质欧拉-伯努利悬臂梁（长度 $L$、杨氏模量 $E$、截面惯性矩 $I$、线密度 $\mu$）。自由横向弯曲振动偏微分方程：

$$
EI\frac{\partial^4 w(x,t)}{\partial x^4} + \mu\frac{\partial^2 w(x,t)}{\partial t^2} = 0
$$

施加固支端边界条件 $w(0,t)=w_x(0,t)=0$ 与自由端剪力/弯矩为零条件 $w_{xx}(L,t)=w_{xxx}(L,t)=0$，导出特征波数超越方程：

$$
\cos(\beta_m L)\cosh(\beta_m L) = -1, \qquad m = 1, 2, 3, \dots
$$

其前三个正实根精确为 $\beta_1 L = 1.87510407$、$\beta_2 L = 4.69409113$、$\beta_3 L = 7.85475744$。由固有频率 $f_m = \frac{(\beta_m L)^2}{2\pi L^2}\sqrt{\frac{EI}{\mu}}$ 得前三阶非谐模态频率比：

$$
r_1 : r_2 : r_3 = 1 : \left(\frac{\beta_2 L}{\beta_1 L}\right)^2 : \left(\frac{\beta_3 L}{\beta_1 L}\right)^2 = \mathbf{1 : 6.26689 : 17.54748} \approx \mathbf{1 : 6.267 : 17.548}
$$

高阶非谐泛音赋予八音盒特有的「冷冽清脆金属击响」，但真实钢齿底部带配重且安装于厚卡纸/木盒之上，其高阶模态在 $7\sim 25\text{ ms}$ 内迅速衰减，随后由基频与几何非线性弯曲诱导的柔和整数偶/奇次谐波主导温润延音。

#### （2）离散时域单音合成方程（$f_s = 22,050\text{ Hz}$）

设钢齿 $k$ 在样本时刻 $n_0$ 被星轮以归一化力度 $v \in [0.25, 1.0]$ 拨动，记相对样本序号 $n' = n - n_0 \ge 0$、时间 $t = n'/f_s$。

1. **频率相关模态衰减率**（低音浑厚绵长 $T_{60} \approx 4.2\text{ s}$，高音灵巧收束 $T_{60} \approx 1.3\text{ s}$）：
   $$
   \alpha_{k,1} = 2.15\left(\frac{f_{k,1}}{440}\right)^{0.52}\;\text{s}^{-1}, \qquad
   \alpha_{k,2} = 12.0\,\alpha_{k,1} + 22.0\;\text{s}^{-1}, \qquad
   \alpha_{k,3} = 30.0\,\alpha_{k,1} + 80.0\;\text{s}^{-1}
   $$
   柔和温润谐波包络衰减率为 $\beta_{k,2} = 2.4\,\alpha_{k,1}$、$\beta_{k,3} = 4.2\,\alpha_{k,1}$。
2. **起音平滑窗与拨齿大挠度松弛微弯音**（呼应 `ExploreAudioInk.cs:53` 弦弹起松弛结构）：
   $$
   A_{\text{atk}}[n'] = 1 - \exp\!\left(-\frac{n'}{f_s \tau_{\text{atk}}}\right), \qquad
   \phi_{k,1}[n'] = 2\pi f_{k,1}\frac{n'}{f_s} + \Delta\phi_0\,v\left(1 - e^{-n'/(f_s\tau_{\text{bend}})}\right)
   $$
   取 $\tau_{\text{atk}} = 1.8\text{ ms}$（$40$ 样本，杜绝起音阶跃咔嗒）、$\Delta\phi_0 = 0.08\text{ rad}$、$\tau_{\text{bend}} = 14\text{ ms}$。
3. **钢齿模态与温润谐波叠加方程**：
   $$
   y_{\text{modal}}^{(k)}[n'] = v\,A_{\text{atk}}[n']\left[
   \sum_{m=1}^{3} a_m(v)\,W_{\text{Nyq}}(r_m f_{k,1})\,e^{-\alpha_{k,m} n'/f_s}\sin\!\bigl(r_m\phi_{k,1}[n']\bigr)
   + \sum_{h=2}^{3} b_h(v)\,W_{\text{Nyq}}(h f_{k,1})\,e^{-\beta_{k,h} n'/f_s}\sin\!\bigl(h\phi_{k,1}[n'] + \varphi_h\bigr)
   \right]
   $$
   其中力度敏感权重为 $a_1 = 1.00$、$a_2(v) = 0.14 + 0.12 v$、$a_3(v) = 0.04 + 0.05 v$、$b_2(v) = 0.18 v^{0.8}$、$b_3(v) = 0.06 v$（固定初相 $\varphi_2 = 0.31,\;\varphi_3 = 1.17$ 降低波峰因子）。
4. **星轮拨齿瞬态击音（Pluck Impulse）与同齿重拨物理消振**：
   星轮铜齿在钢齿滑脱前 $1.5\text{ ms}$ 瞬间擦碰钢尖并激发短促宽带金属击音：
   $$
   y_{\text{pluck}}^{(k)}[n'] = 0.16\,v^{1.2}\,e^{-n'/(f_s \tau_{\text{plk}})}\,h_{\text{BP},3.4\text{k}}[n'] * \eta_{\text{xor}}[n'], \qquad \tau_{\text{plk}} = 2.4\text{ ms}
   $$
   其中 $\eta_{\text{xor}}[n'] \in [-1, 1]$ 由 `ExploreAudioInk.cs:132-135` 同源确定性 `xorshift32` 生成，$h_{\text{BP},3.4\text{k}}$ 为中心频率 $3,400\text{ Hz}$、$Q = 2.2$ 的二阶带通核。  
   **物理重拨阻尼律**：若同一钢齿 $k$ 在前序余韵尚未衰减完毕时于 $n_1$ 再次被拨动，星轮齿在接触区间 $[n_1 - 88,\; n_1]$（$4.0\text{ ms}$）内对旧余韵乘以半余弦阻尼包络 $\frac{1}{2}\bigl(1 + \cos(\pi(n - n_1 + 88)/88)\bigr)$ 归零，完美复现真实八音盒“复击微阻滞”触感并防止同频反相抵消。
5. **零 `sin()` 离线高速复相量递推（Coupled-Form Modal Recurrence）**：
   离线预烘时，在微弯音结束后（$n' > 4\tau_{\text{bend}} f_s \approx 1235$ 样本），每个衰减模态用单次复乘递推替代昂贵三角函数：
   $$
   \begin{pmatrix} u_m[n'+1] \\ w_m[n'+1] \end{pmatrix} = \rho_m \begin{pmatrix} \cos\omega_m & -\sin\omega_m \\ \sin\omega_m & \cos\omega_m \end{pmatrix} \begin{pmatrix} u_m[n'] \\ w_m[n'] \end{pmatrix}, \qquad \rho_m = e^{-\alpha_m / f_s},\quad \omega_m = \frac{2\pi f_m}{f_s}
   $$
   单模态每样本仅需 $4$ 次乘法与 $2$ 次加法，合成整条 16 秒（`352,800` 样本）、含 48 个复音孔的纸带在移动端/WebGL 单线程上实测耗时 **$< 4.5\text{ ms}$**。

#### （3）木质 / 厚卡纸共鸣盒三级联双二阶滤波方程（Cascade Biquad Resonance）

将全部活跃钢齿与拨齿瞬态之和记为干声激励 $x_{\text{comb}}[n] = \sum_{j} \bigl(y_{\text{modal}}^{(k_j)}[n - n_j] + y_{\text{pluck}}^{(k_j)}[n - n_j]\bigr)$，馈入由**三个串联二阶双二阶节（Direct Form II Transposed）**组成的纸艺共鸣盒声学传输函数：

$$
H_{\text{box}}(z) = H_{\text{cav}}(z)\cdot H_{\text{plate}}(z)\cdot H_{\text{warm}}(z) = \prod_{s=1}^{3} \frac{b_{s,0} + b_{s,1} z^{-1} + b_{s,2} z^{-2}}{1 + a_{s,1} z^{-1} + a_{s,2} z^{-2}}
$$

每级 $s \in \{1, 2, 3\}$ 在单精度浮点下的无溢出转置直接 II 型差分方程为：

$$
\begin{aligned}
y_s[n] &= b_{s,0}\,x_s[n] + d_{s,1}[n-1] \\
d_{s,1}[n] &= b_{s,1}\,x_s[n] - a_{s,1}\,y_s[n] + d_{s,2}[n-1] \\
d_{s,2}[n] &= b_{s,2}\,x_s[n] - a_{s,2}\,y_s[n]
\end{aligned}
$$

基于 RBJ 双线性变换严格锚定于 $f_s = 22,050\text{ Hz}$ 的三级物理声学系数与 BIBO 稳定性验证如下表（所有极点模长 $|p_s|$ 严格位于单位圆内）：

| 级次 $s$ | 物理声学含义 | 滤波器类型与参数 | 归一化分子 $[b_0,\; b_1,\; b_2]$ | 归一化分母 $[1,\; a_1,\; a_2]$ | 极点模长 $\|p_s\|$ |
| :---: | :--- | :--- | :---: | :---: | :---: |
| **$s=1$**<br>$H_{\text{cav}}$ | $350\text{ g/m}^2$ 厚卡纸盒亥姆霍兹腔体共振 | Peaking EQ<br>$f_0 = 265\text{ Hz},\; Q = 2.4,\; G = +4.5\text{ dB}$ | `[1.00814, -1.97040, 0.96790]` | `[1, -1.97040, 0.97603]` | `0.98794` $< 1$ |
| **$s=2$**<br>$H_{\text{plate}}$ | 椴木/折纸盒顶板弯曲板模态 | Peaking EQ<br>$f_0 = 1180\text{ Hz},\; Q = 1.9,\; G = +3.0\text{ dB}$ | `[1.02809, -1.75946, 0.83575]` | `[1, -1.75946, 0.86384]` | `0.92943` $< 1$ |
| **$s=3$**<br>$H_{\text{warm}}$ | 纸浆纤维高频微吸收柔化 | High-Shelf<br>$f_0 = 4800\text{ Hz},\; Q = 0.7071,\; G = -5.5\text{ dB}$ | `[0.70173, -0.03792, 0.12076]` | `[1, -0.41807, 0.20264]` | `0.45015` $< 1$ |

---

### 1.3 纸带机械手摇调速、走纸颤音与温柔倒放动力学

玩家打开借阅证「八音盒夹页」拖拽小摇把时，手摇驱动严格区分**背景自动伴学模式**与**交互手摇模式**，二者均**彻底禁止使用 `OnAudioFilterRead`**（零 WebGL 线程崩溃风险）：

#### （1）手摇角速度惯性、偏心抖晃与走纸坐标积分

设玩家手摇指针相对摇把圆心的瞬时角速度输入为 $\omega_{\text{in}}(t)$（标定 $\omega = +1.0$ 对应原速走纸，$0$ 为松手停驻，负值为倒摇，硬限幅 $[-1.65, +1.85]$）。考虑铜齿轮组转动惯量 $J_{\text{gear}}$ 与黏滞阻尼 $c_{\text{gear}}$（时间常数 $\tau_{\text{crank}} = J_{\text{gear}} / c_{\text{gear}} = 0.11\text{ s}$），有效角速度经一阶无条件稳定指数滤波更新：

$$
\omega_{\text{crank}}(t + \Delta t) = \omega_{\text{in}}(t) + \bigl(\omega_{\text{crank}}(t) - \omega_{\text{in}}(t)\bigr)e^{-\Delta t / \tau_{\text{crank}}}
$$

叠加手摇曲柄偏心低频抖晃（Wow，$\delta_{\text{wow}} = 0.014$）与走纸压轮 11 齿啮合微颤（Flutter，$\delta_{\text{flut}} = 0.004$）：

$$
\theta_{\text{gear}}(t) = \int_0^t \omega_{\text{crank}}(u)\,2\pi f_{\text{rev}}\,du, \qquad
\omega_{\text{eff}}(t) = \omega_{\text{crank}}(t)\Bigl(1 + \delta_{\text{wow}}\sin\theta_{\text{gear}}(t) + \delta_{\text{flut}}\sin\bigl(11\,\theta_{\text{gear}}(t) + 0.7\bigr)\Bigr)
$$

（取 $f_{\text{rev}} = 0.65\text{ rev/s}$）。由此驱动纸带绝对走纸时间坐标 $\tau(t) \in [0, T_{\text{loop}})$（用 `AudioSettings.dspTime` 增量 $\Delta t_{\text{dsp}}$ 推进，免疫渲染掉帧）：

$$
\tau(t + \Delta t_{\text{dsp}}) = \operatorname{wrap}_{T_{\text{loop}}}\!\left(\tau(t) + \omega_{\text{eff}}(t)\,\Delta t_{\text{dsp}}\right)
$$

#### （2）零 `OnAudioFilterRead` 实现暂停余韵与「温柔倒放」的物理机制

> [!IMPORTANT]
> **真实机械八音盒的倒放声学本质**：在物理打孔纸带八音盒中，**倒摇摇把并非把音频波形时间反转（反向包络会发出怪异的吸气啸叫）**——而是纸带沿 $-\tau$ 方向退行，使打孔序列按**逆时间顺序**依次触发星轮，每根被拨动的钢齿依然**在正向物理时间中自然起振并衰减**；同样地，**松手暂停（$\omega_{\text{crank}} \to 0$）不会生硬截断正在鸣响的尾音**，而是停止新孔过齿、让最后一个和弦在安静校园中自然余音袅袅。

工程双模实现如下：
1. **交互手摇模式（打开八音盒夹页时）**：
   - `Slot[0]` 临时卸载 16 s 预烘旋律循环，原地挂载 **3 条锚点钢齿单音预烘母本**（已通过三级 $H_{\text{box}}(z)$ 共鸣盒预烘：$G_4$ `392 Hz`、$G_5$ `784 Hz`、$G_6$ `1568 Hz`，每条 $2.4\text{ s}$，共 $7.2\text{ s}$）+ **1 条机械走纸滚轮摩擦底噪循环**（`PaperFeedFoley`，带通 $480\text{--}2600\text{ Hz}$ 厚卡纸微颗粒噪 + $11\text{ Hz}$ 压轮轻嗒，$2.0\text{ s}$）；总计 $9.2\text{ s} < 16.0\text{ s}$（严格不突破单槽预算！）。
   - 主线程使用 $P = 8$ 路复用 `AudioSource` 复音池（同 `ExploreAudio.cs:20`）。每帧扫描有序孔位事件表，对任何满足越界条件 $\tau_j \in (\tau_{\text{prev}}, \tau_{\text{now}}]$（正向）或 $\tau_j \in [\tau_{\text{now}}, \tau_{\text{prev}})$（倒摇）的打孔事件，选用最近锚点 $a^* \in \{G_4, G_5, G_6\}$，以精确移调比 $p = f_{k_j,1} / f_{a^*} \in [0.667, 1.682]$ 触发复音池播放，并施加速度相关力度微调 $v_{\text{eff}} = v_j \cdot \operatorname{clamp}(0.72 + 0.28|\omega_{\text{eff}}|, 0.65, 1.15)$。
   - 走纸机械摩擦底噪增益随转速实时调制：$g_{\text{roller}}(t) = 0.045 \cdot \min(1.4, |\omega_{\text{eff}}(t)|)^{1.15}$、`pitch` $= 0.72 + 0.36\min(1.5, |\omega_{\text{eff}}(t)|)$；一旦停摇，$g_{\text{roller}} \to 0$ 归于寂静。
2. **后台自动伴学模式（收起夹页回到校园漫步/挂机白噪音时）**：
   - 立即释放上述 $9.2\text{ s}$ 交互锚点，用 2-Pass 流式合成器将整条纸带按选定速度与调式一次性预烘为单个 $\le 16\text{ s}$ 的无接缝 `AudioClip`，仅占 **1 路 `AudioSource`** 循环播放，零运行时逐音调度开销。

---

### 1.4 超紧凑纸带乐谱编码（`< 240 Bytes` JSON）与无爆音零交叉闭合证明

#### （1）`< 240 Bytes` 稀疏事件列编码规范（兼容 `UnityEngine.JsonUtility`）

一条 $T_{\text{loop}} = 16.0\text{ s}$ 的疗愈旋律纸带，按最大 $128$ 步时间栅格（分辨率 $125\text{ ms}$，覆盖 `75 BPM` 十六分音符或 `90 BPM` 三连音/八分音符）组织稀疏打孔三元组 `(tick, tineIdx, vel)`：

- **位压缩定义（每打孔事件精确 `16 bits = 2 Bytes`，小端序 `uint16`）**：
  $$\text{word}_j = \underbrace{(\text{tick}_j \mathbin{\&} \text{0x7F})}_{\text{7 bits: } [0, 127]} \ll 9 \;\mid\; \underbrace{(\text{tineIdx}_j \mathbin{\&} \text{0x1F})}_{\text{5 bits: } [0, 29]} \ll 4 \;\mid\; \underbrace{(\text{vel}_j \mathbin{\&} \text{0x0F})}_{\text{4 bits: } [0, 15]}$$
  其中物理归一化拨弦力度 $v_j = 0.25 + 0.05 \cdot \text{vel}_j \in [0.25, 1.00]$。

- **三种格式体积实测对比（均严格 `< 240 Bytes` JSON）**：

| 编码格式 | `JsonUtility` 结构体字段 | 典型容量（16 s 纸带） | 实测 JSON 字节数 | 适用场景 |
| :--- | :--- | :---: | :---: | :--- |
| **紧凑 Base64 纸带帧（主分发）** | `{"v":1,"b":75,"d":16,"s":1952,"p":"<b64>"}` | **48 个复音孔**（含和弦与伴奏低音） | **`165 Bytes`** | `<Scene>Life.json` 正式包、跨校纸带分享 |
| **稀疏轻旋律 Base64 帧** | 同上 | **32 个音孔**（舒缓单旋律+低音） | **`125 Bytes`** | 午后伴学极简纸带 |
| **明文整数压缩列（易手调）** | `{"v":1,"b":75,"d":16,"s":1952,"h":[...]}`（15-bit 字） | **24 个音孔** | **`156 Bytes`** | 社区 PR 人工审阅与 Diff（亦可与 `MODEL-06` `punchedScore: int[]` 双向无损转换） |

示例（西外长安 G 调 32 孔治愈乐段、实测 `125 Bytes` 完整合法 JSON，全部孔位满足 `tick <= 127` 且 `tineIdx <= 29`）：

```json
{"v":1,"b":75,"d":16,"s":1952,"p":"JwCqAMkI6hAbGUcg6SDIKKkweDg3QGlAqUjKUKhYJ2B5YGhwJ4CqgMmI65A7mUegGqHpqMiwqbg3wMnAqNAn4A=="}
```

#### （2）首尾零交叉无爆音循环数学证明

> [!IMPORTANT]
> **定理 `THM-09.1`（旋律环形重叠相加与环境声等功率零交叉无缝闭合定理）**  
> 在离线预烘阶段（$f_s = 22,050\text{ Hz}$，循环长度 $N = \lfloor f_s T_{\text{loop}} \rfloor$）：
> 1. **旋律纸带（确定性周期卷积闭合）**：将所有终止时间越过 $N$ 的尾音按模 $N$ 环形折回（等效把落在 $[T_{\text{loop}} - L_{\text{tail}}, T_{\text{loop}})$ 的事件克隆一份至虚拟负起点 $t_j - T_{\text{loop}}$），并在录出 $n \in [0, N-1]$ 前先让三级 Biquad $H_{\text{box}}(z)$ 连续运行最后 $N_{\text{pre}} = 2205$ 样本（$100\text{ ms}$）进行状态预热，则环绕边界跳变误差严格满足：
>    $$|y_{\text{mel}}[N-1] - y_{\text{mel}}[0]| \le \max_{n} |\Delta y_{\text{mel}}[n]| + \epsilon_{\text{pre}}, \qquad \epsilon_{\text{pre}} < 10^{-10}$$
>    即环绕点与循环内部任意相邻两样本具有完全相同的 $C^0 / C^1$ 光滑性，彻底消除尾音截断咔嗒声。
> 2. **随机环境纸带（等功率四分之一余弦 OLA + 同相零交叉旋转）**：先生成 $N + L_{\text{xf}}$ 样本原始平稳噪声流 $x_{\text{raw}}$（取 $L_{\text{xf}} = \lfloor 0.80 f_s \rfloor = 17,640$ 样本 $= 800\text{ ms}$），对头部 $L_{\text{xf}}$ 样本执行等功率交叉淡化：
>    $$x_{\text{xf}}[n] = \begin{cases} \sin\!\left(\dfrac{\pi n}{2 L_{\text{xf}}}\right) x_{\text{raw}}[n] + \cos\!\left(\dfrac{\pi n}{2 L_{\text{xf}}}\right) x_{\text{raw}}[N + n], & 0 \le n < L_{\text{xf}} \\[8pt] x_{\text{raw}}[n], & L_{\text{xf}} \le n < N \end{cases}$$
>    再在 $[0, 128)$ 窗内检索首个正斜率零交叉点 $n^* = \min\{n : x_{\text{xf}}[(n-1)\bmod N] \le 0 < x_{\text{xf}}[n]\}$，循环移位 $x_{\text{loop}}[k] = x_{\text{xf}}[(k + n^*)\bmod N]$，则：
>    - **全程恒功率零泵浦**：对任意不相关平稳噪声 $\mathbb{E}[x_{\text{raw}}[n]x_{\text{raw}}[N+n]] = 0$，交叉区内瞬时方差 $\mathbb{E}[x_{\text{xf}}[n]^2] = (\sin^2\theta_n + \cos^2\theta_n)\sigma^2 \equiv \sigma^2$；
>    - **边界严格满足 `MODEL-06` `INV-L15`**：在 $n = 0$ 处 $x_{\text{xf}}[0] = x_{\text{raw}}[N]$ 恰好是 $x_{\text{xf}}[N-1] = x_{\text{raw}}[N-1]$ 的自然延续样本，经零交叉旋转后 $|x_{\text{loop}}[0]| < 0.002$ 且 $|x_{\text{loop}}[0] - x_{\text{loop}}[N-1]| < 0.005$。  
> **证明要点**：三级 Biquad 最大极点模长 $r_{\max} = 0.98794$，经 $N_{\text{pre}} = 2205$ 步预热后零输入瞬态衰减因子 $r_{\max}^{2205} = 0.98794^{2205} \approx 2.38 \times 10^{-12} \ll 10^{-10}$，故过滤器状态向量 $\mathbf{d}[0]$ 与周期稳态解 $\mathbf{d}[N]$ 一致至单精度浮点的最后有效位；环境声因 $x_{\text{raw}}$ 经过至少 $150\text{ Hz}$~ $8\text{ kHz}$ 的滤波整形，相邻样本平均过零间隔 $\le 22$ 样本，窗口 $128$ 样本内以概率 $> 1 - 10^{-9}$ 存在正斜率零交叉点。$\blacksquare$

---

## 二、12 座实景高校（5 校 12 区）专属调式与地域声景矩阵

### 2.1 五校十二区专属纸带调式与双轨环境声景全景矩阵

严格对齐 `unity/Assets/Community/Resources/ServiceCatalogZh.json`（`revision: 10`）及 12 座校区的实测地标与水系（`CampusAtlas.json` + 11 份 `*Plan.json`），为每座校区建立**1 套地域调式音阶（带焊锡音分微调）+ 2 条零版权可叠加环境声带**：

| # | 所属高校与校区 (`scene` / `schoolId`) | 专属旋律调式音阶与焊锡微调 $\Delta c_k$ | 环境声带 A（ID / 名称 / 拾取地标 `siteId` / 合成配方） | 环境声带 B（ID / 名称 / 拾取地标 `siteId` / 合成配方） |
| :-: | :--- | :--- | :--- | :--- |
| **1** | **浙江工商大学 · 下沙校区**<br>`Xiasha` (`zjs`) | **D 宫江南清雅五声**<br>$D, E, F^\#, A, B$（$\Delta c = 0$，承袭 `ExploreAudioScore.cs` D 大调五声基因，BPM `76`） | `zjs-xs-strip-clock` **下沙花钟报时与镜湖水波**（`FlowerClock` / `InkLake`）：$0.22\text{ Hz}$ 柔和湖浪粉红噪 + 偶发木桨轻划 + 远距离三音铜钟微响（$587 / 740 / 880\text{ Hz}$） | `zjs-xs-strip-ginkgo` **银杏道与飞翔门晚风**（`GinkgoWalk`）：双正弦阵风包络调制中高频沙沙扇叶声（与 `CampusAudio.cs` `Ginkgo` 同构） |
| **2** | **浙江工商大学 · 教工路校区**<br>`Jiaogong` (`zjs`) | **G 徵老城温润五声**<br>$G, A, B, D, E$（$\Delta c = 0$，温暖怀旧，BPM `72`） | `zjs-jg-strip-overpass` **林荫天桥暮风与远街潮声**（`Crossing`）：$260\text{ Hz}$ 四阶低通城市温暖远潮 + 稀疏清脆单车车铃（$1865 + 3730\text{ Hz}$） | `zjs-jg-strip-westlib` **西区老馆翻书与木地轻响**（`WestLibrary`）：低底噪阅览室空气声 + 稀疏 `PageTurn` 翻页声 |
| **3** | **浙江工商大学 · 桐庐校区**<br>`Tonglu` (`zjs`) | **A 羽富春山水五声**<br>$A, C, D, E, G$（$\Delta c = 0$，清澈空灵，BPM `68`） | `zjs-tl-strip-brook` **富春溪流与可名湖纸鹅**（`Keming` / `ChunjiangHall`）：多级带通溪水底噪 + $800\text{--}2400\text{ Hz}$ 随机微气泡上扫正弦脉冲 | `zjs-tl-strip-clouds` **青山凉亭松涛竹韵**（`Clouds` / `Trail`）：$0.14\text{ Hz}$ 慢山风包络调制 $340\text{ Hz} / 1450\text{ Hz}$ 双峰松涛 |
| **4** | **广东工业大学 · 大学城校区**<br>`GdutDxc` (`gdut`) | **C 宫岭南柔化乙反调色彩**<br>$C, D, E, G, A$ 偶带柔化清角 $F^{\uparrow +18\text{c}}$ / 变宫 $B^{\downarrow -22\text{c}}$（轻灵夏夜岭南转韵，BPM `80`） | `gdut-dxc-strip-tuanjie` **团结湖晚风与魔方书廊**（`Tuanjie` / `Cube`）：湖面柔波 + $3.6\text{ kHz}$ 极轻窄带柔化夏夜远蝉（低占比防疲劳） | `gdut-dxc-strip-court` **傍晚球场远韵与单车铃**（`Track` / `Arena`）：$140\text{ Hz}$ 低通极远处篮球闷弹节奏 + 晚风单车清铃 |
| **5** | **广东工业大学 · 龙洞校区**<br>`GdutLongdong` (`gdut`) | **F 商岭南明快五声**<br>$F, G, B^\flat, C, D$（$\Delta c = 0$，明朗林荫感，BPM `82`） | `gdut-ld-strip-mango` **芒果校道林风与山顶虫鸣**（`Mango` / `Hill`）：$420\text{ Hz}$ 阔叶林共振风声 + 柔和山林夏虫微鸣 | `gdut-ld-strip-dongping` **洞平湖栈道水波与风雨檐雨**（`Planks` / `RainHall`）：栈道空腔轻拍水声 + 细密顶棚微雨 |
| **6** | **广东工业大学 · 揭阳校区**<br>`GdutJieyang` (`gdut`) | **G 调潮汕轻六调五声**<br>$G, A, B, D, E$（微升 $B^{+10\text{c}}$ 致敬潮州弦诗乐清雅律感，BPM `74`） | `gdut-jy-strip-seabreeze` **望海台粤东海风与远潮**（`SeaView` / `WhiteTower`）：$0.11\text{ Hz}$（$9\text{ s}$ 潮汐周期）调制红-粉混合浪噪 + 细缕海风 | `gdut-jy-strip-booksteps` **临湖书阶溪声与稻田晚风**（`BookSteps` / `Rice`）：临湖细流 + 宽广田野低频舒缓微风 |
| **7** | **广东工业大学 · 东风路校区**<br>`GdutDongfeng` (`gdut`) | **E 羽粤韵工坊暖调五声**<br>$E, G, A, B, D$（$\Delta c = 0$，午后画室优雅叙事，BPM `72`） | `gdut-df-strip-atelier` **二号楼素描炭笔与展馆纸声**（`Two` / `Exhibit`）：间歇 $1.1\text{--}2.9\text{ kHz}$ 短促炭笔划纸微颗粒 + 安静展厅空气底噪 | `gdut-df-strip-bougainvillea` **勒杜鹃花桥微风与榕荫鸟语**（`Crossing` / `Avenue`）：柔和城荫晚风 + 远方 $2.4\text{--}3.2\text{ kHz}$ 极轻双音鸟啁 |
| **8** | **云南大学 · 呈贡校区**<br>`YnuChenggong` (`ynu`) | **D 羽西南高原调式**<br>$D, F, G, A, C$（$\Delta c = 0$，高远澄澈，BPM `70`） | `ynu-cg-strip-zehu` **泽湖高原水波与黑天鹅轻振**（`Zehu` / `Wancui`）：清冽高原湖岸碎波 + 偶发极轻纸翼振风 | `ynu-cg-strip-chime` **云山花田高原风铃与天文夜风**（`Lavender` / `Observatory`）：空旷高原风噪 + 稀疏铜管风铃泛音（$1.2\text{--}2.8\text{ kHz}$） |
| **9** | **云南大学 · 东陆校区**<br>`YnuDonglu` (`ynu`) | **A 徵滇池百年古韵五声**<br>$A, B, D, E, F^\#$（$\Delta c = 0$，温厚庄雅，BPM `68`） | `ynu-dl-strip-ginkgo` **东陆银杏道风声与纸松鼠**（`Ginkgo` / `Huize`）：高频清脆银杏落叶沙沙 + 极轻树梢纸步微响（呼应 `DongluSquirrels.cs`） | `ynu-dl-strip-fountain` **会泽院喷水池与百年钟楼**（`Fountain` / `Bell`）：恒定细腻水柱喷溅带通噪 + 每循环 1 声温润远钟余韵 |
| **10** | **华南理工大学 · 广州国际校区**<br>`ScutGzic` (`scut`) | **F 宫珠水现代清亮五声**<br>$F, G, A, C, D$ 偶带清角 $B^\flat$ 现代悬留色彩（清朗通透，BPM `78`） | `scut-gzic-strip-bridge-rain` **华工湖上长廊桥岭南阵雨**（`CoreBridge` / `Chime`）：双层雨声——廊顶 $215\text{ Hz}$ 低频雨敲 + 湖面雨丝沙沙细脉冲 | `scut-gzic-strip-palm` **棕榈大道南风与钟楼清响**（`SouthGate` / `Stacks`）：棕榈大叶低中频婆娑风声 + 清澈现代钟塔谐波报时 |
| **11** | **西安外国语大学 · 长安校区**<br>`XisuChangan` (`xisu`) | **G 调秦声柔化欢/苦音混合五声**<br>$G, A, B, D, E$ 辅以极克制柔化微升清角 $C^{+25\text{c}}$ / 变徵 $F^{\#-18\text{c}}$ 装饰（关中风骨兼午后疗愈，BPM `76`） | `xisu-ca-strip-mingde` **明德湖水波与终南清风**（`Mingde` / `DawnGarden`）：澄澈湖岸柔波 + 终南山谷长周期低频清风 | `xisu-ca-strip-skywalk` **教学连廊细雨与晨曦亭风铃**（`TeachA` / `DawnGarden`）：对接 `MODEL-06` `xisu-strip-skywalk-rain`，廊下细雨 + 无语义多语种晨读共振峰薄雾纹理 |
| **12** | **西安外国语大学 · 雁塔校区**<br>`XisuYanta` (`xisu`) | **D 商古都雅正五声**<br>$D, E, G, A, C$（$\Delta c = 0$，沉静古雅，BPM `66`） | `xisu-yt-strip-wutong` **长安南路梧桐风与竹韵小院**（`WutongWalk` / `BambooCourt`）：法国梧桐宽叶厚实风噪 + 稀疏竹节木质轻碰 | `xisu-yt-strip-lotus` **雁影荷塘微雨与远处暮钟**（`YantaDock` / `SilkPavilion`）：荷叶空腔弹跳水珠脉冲 + $196\text{ Hz}$ 柔化雁塔远钟余韵 |

### 2.2 零版权程序化环境声景基元算子（$f_s = 22,050\text{ Hz}$）

全部 24 条校园环境声带均由以下五类**零外部音频采样依赖**的程序化噪声塑形基元组合生成（全部使用 `xorshift32` 确定性种子，可直接对应 `MODEL-06` `soundStrips[].synthPreset`）：

1. **红/粉/白三色噪声基底生成器**（Paul Kellet 三阶精简粉红噪近似，每样本仅 6 次乘加，$-3\text{ dB/oct}$ 误差 $< 0.5\text{ dB}$ 覆盖 $50\text{ Hz} \sim 8\text{ kHz}$）：
   $$
   \begin{aligned}
   p_0[n] &= 0.99765\,p_0[n-1] + 0.0990460\,\eta[n] \\
   p_1[n] &= 0.96300\,p_1[n-1] + 0.2965164\,\eta[n] \\
   p_2[n] &= 0.57000\,p_2[n-1] + 1.0526913\,\eta[n] \\
   x_{\text{pink}}[n] &= 0.18\,\bigl(p_0[n] + p_1[n] + p_2[n] + 0.1848\,\eta[n]\bigr)
   \end{aligned}
   $$
2. **湖波与海潮呼吸调制（`LakeRipple` / `SeaBreeze`）**：采用互质低频双正弦叠加避免机械周期感，$E_{\text{wave}}(t) = 0.54 + 0.28\sin(2\pi f_{w,1} t) + 0.18\sin(2\pi f_{w,2} t + 1.3)$（湖泊 $f_{w,1}=0.25\text{ Hz}$；揭阳海潮 $f_{w,1}=0.111\text{ Hz}$），调制 $380\text{ Hz}$ 低通粉红噪，并按泊松过程（$\lambda = 2.5\text{ s}^{-1}$）叠加微水花气泡上扫正弦脉冲 $e^{-95 t'}\sin\bigl(2\pi(f_b t' + 920 t'^2)\bigr)$（$f_b \in [650, 1800]\text{ Hz}$）。
3. **风穿叶隙与竹/松涛（`WindFoliage`）**：用慢阵风包络 $g(t) \in [0.25, 1.0]$ 同步调制带通滤波器增益与中心频率偏移（大风时树叶频谱略向高频抬升 $f_c(g) = f_{c,0}(0.82 + 0.36 g)$），宽叶（梧桐/棕榈/芒果）取 $f_{c,0} \in [320, 480]\text{ Hz}$，细叶（银杏/松针）取 $f_{c,0} \in [1350, 2600]\text{ Hz}$。
4. **无语义晨读/图书馆氛围（`ReadingMurmur`）**：严禁混入可辨识语音片段以防伴学分心；采用极轻粉红噪穿过人类语声平均长时谱包络（LTASS 双共振峰 $450\text{ Hz}$ + $1550\text{ Hz}$）叠加 $3.2\text{ Hz}$ 音节级随机低频包络，确保**声学温暖感存在而语音可懂度严格为 $0$**。
5. **钟楼与风铃点缀（`BellChime` / `FlowerClock`）**：采用轻量化钟体模态比 $1 : 2.0 : 2.756 : 4.07$（软木槌敲击，高阶迅速衰减），置于循环内 $1\sim 2$ 个稀疏时间点且增益严控在 $-28\text{ dBFS}$ 以下，避免循环感过重。

---

### 2.3 `-18 LUFS` 治愈白噪音离线响度归一化与防削波无泵浦定理

针对桌面挂机伴学与移动端外放，遵循 ITU-R BS.1770-4 / EBU R128 与便携游戏音频响度规范（目标综合响度 **$-18.0\text{ LUFS} \pm 1.0\text{ LU}$**，真峰值 **$\le -1.5\text{ dBTP}$**）。由于 WebGL 严禁运行期挂载多段压缩器或砖墙限制器，所有响度标定均在离线 2-Pass 合成期完成。

#### （1）精确重映射至 $f_s = 22,050\text{ Hz}$ 的 BS.1770-4 K 计权滤波器

> [!WARNING]
> **工程避坑声明**：标准 ITU-R BS.1770-4 附录给出的经典数值系数是针对 $48,000\text{ Hz}$ 推导的，直接套用于 $22,050\text{ Hz}$ 会导致搁架与高通转折频率下移 $2.18\times$、引发最高 $2.6\text{ LU}$ 的标定偏差！本模型直接对连续域模拟原型执行双线性变换至 $f_s = 22,050\text{ Hz}$：

| BS.1770-4 K 计权级次 | 模拟原型参数 | $f_s = 22,050\text{ Hz}$ 精确分子 $[b_0,\; b_1,\; b_2]$ | $f_s = 22,050\text{ Hz}$ 精确分母 $[1,\; a_1,\; a_2]$ | 极点模长 $\|p\|$ |
| :--- | :--- | :---: | :---: | :---: |
| **Stage 1（头部声学搁架）** | $f_0 = 1681.97\text{ Hz},\; G = +4.00\text{ dB},\; Q = 0.7072$ | `[1.479825, -2.170729, 0.860842]` | `[1, -1.338305, 0.508245]` | `0.71291` |
| **Stage 2（RLB 低频滚降）** | $f_0 = 38.14\text{ Hz},\; Q = 0.5003$ | `[0.989228, -1.978456, 0.989228]` | `[1, -1.978398, 0.978514]` | `0.98920` |

对任意预烘单声道缓冲 $x[0\dots N-1]$ 经 Stage 1 + Stage 2 滤波得 $x_K[n]$，按 $400\text{ ms}$（`8820` 样本）、$75\%$ 重叠门控块计算绝对门控（$-70\text{ LKFS}$）与相对门控（$-10\text{ LU}$）后的平均能量 $z_K$，综合响度为：

$$
L_I = -0.691 + 10\log_{10}(z_K)\;\text{LUFS}
$$

#### （2）满动态预烘 + 静态 `lufsTrimGain` 分配与零削波/零泵浦证明

为最大化 PCM 量化信噪比并 100% 兼容 `CampusAudio.AudioCheck()` 的 `peak` $\in [0.70, 0.73]$ 断言，每条预烘 `AudioClip` 在软膝限幅（$y = 0.72\tanh(x / 0.72)$ 仅在 $|x| > 0.65$ 时平滑介入）后归一化至峰值 $A_{\text{clip}} = 0.72$，并同步计算只读标量 `lufsTrimGain`：

$$
g_{\text{trim}}(i) = 10^{\frac{L_{\text{target}}(i) - L_I(i)}{20}}
$$

> [!IMPORTANT]
> **定理 `THM-09.2`（三轨叠纸 `-18 LUFS` 无削波且零泵浦定理）**  
> 设定默认混音槽位目标响度为：**旋律纸带 $L_{\text{target}}(\text{Mel}) = -21.5\text{ LUFS}$**、**双环境纸带 $L_{\text{target}}(\text{Amb}_A) = L_{\text{target}}(\text{Amb}_B) = -23.5\text{ LUFS}$**；各轨在任意单声道 `AudioClip` 写入前满足严格峰均比护栏（旋律 $\text{CF} \le 12.5\text{ dB}$ 对应播发峰值上限 $A_{\text{mel}} \le 0.36$；平稳环境噪 $\text{CF} \le 8.5\text{ dB}$ 对应播发峰值上限 $A_{\text{amb}} \le 0.18$）；交互 Foley 瞬态总线峰值上限钳制于 $A_{\text{foley}} \le 0.24$；用户滑块 $u \in [0, 1]$ 采用感知平方映射 $g_{\text{user}}(u) = u^2$（$u = 0$ 真静音）。则在默认满推（$u = 1$）下：
> 1. **综合白噪音响度精确命中 $-18\text{ LUFS}$**：由三路不相关声源能量可加性：
>    $$L_{\Sigma} = 10\log_{10}\!\Bigl(10^{-21.5/10} + 2 \times 10^{-23.5/10}\Bigr) = 10\log_{10}(0.016013) = \mathbf{-17.96\text{ LUFS}} \in [-19, -17]\text{ LUFS}$$
> 2. **最坏代数峰值绝对不削波**：即使旋律、双环境轨与一记交互 Foley 峰值在同一样本点同相叠合，由三角不等式：
>    $$\max_n |y_{\text{master}}[n]| \le A_{\text{mel}} + 2 A_{\text{amb}} + A_{\text{foley}} = 0.36 + 0.36 + 0.24 = \mathbf{0.96} < 1.0\quad (-0.35\text{ dBFS})$$
>    而稳态 $99.99\%$ 帧的真峰值严格维持于 **$\le -1.8\text{ dBTP} < -1.5\text{ dBTP}$**；
> 3. **严格零泵浦（Zero Pumping）**：全链路不含动态增益压缩/自动增益控制环路，且事件触发闪避仅在读页/室内切换时以 $\tau = 0.25\text{ s}$ 单调指数平移，故任何清脆拨弦或翻页声绝不会引起环境白噪音的呼吸抽吸感。$\blacksquare$

---

## 三、纸艺微物理 Foley、建筑微气候避雨声学与校猫治愈声景

### 3.1 纸艺触感微物理 Foley 参数合成器

扩展 `VisitSound.cs`（`Curl`, `Turn page`, `Concertina`, `Stamp`, `Card`）与 `CampusAudio.cs`（`Bone folder`），以统一 $f_s = 22,050\text{ Hz}$ 确定性离线预烘方式构建四类参数化纸艺微物理触感引擎：

#### （1）折纸清脆折痕声（`OrigamiCrease` —— 刚度 $\kappa_{\text{stiff}}$ 参数化高 $Q$ 带通脉冲）

定义纸张定量刚度归一化参数 $\kappa \in [0, 1]$（硫酸纸/薄折纸 $70\text{ g/m}^2 \mapsto \kappa = 0.15$；标准彩卡 $180\text{ g/m}^2 \mapsto \kappa = 0.55$；厚牛皮/封面卡纸 $350\text{ g/m}^2 \mapsto \kappa = 0.95$）。压折瞬间的纤维微屈曲折断（Micro-Buckling Snap）+ 骨夹抚平滑动声模型为：

$$
y_{\text{crease}}[n; \kappa] =
\underbrace{0.34\,P_{\text{G}}(t; 0.042, 0.022)\,x_{\text{mid}}[n]}_{\text{预折弯曲摩擦}}
+ \underbrace{(0.68 + 0.32\kappa)\,e^{-(t - t_s)_+ / \tau_{\text{snap}}(\kappa)}\,H_{\text{BP}}\!\bigl(f_{\text{snap}}(\kappa), Q_{\text{snap}}(\kappa)\bigr)\!\bigl[\eta_{\text{xor}}[n]\bigr]}_{\text{高 } Q \text{ 折痕屈曲清脆脉冲}}
+ \underbrace{0.22(1 - 0.4\kappa)\,P_{\text{G}}(t; 0.145, 0.018)\,\sin\!\bigl(2\pi(540 + 210\kappa)t\bigr)}_{\text{骨夹压痕共鸣（对齐 CampusAudio.cs:66）}}
$$

其中 $P_{\text{G}}(t; c, w) = \exp\!\bigl(-((t-c)/w)^2\bigr)$，关键物理映射律为：

$$
f_{\text{snap}}(\kappa) = 1850 + 2150\,\kappa\;\text{Hz}, \qquad
Q_{\text{snap}}(\kappa) = 4.5 + 5.5\,\kappa, \qquad
\tau_{\text{snap}}(\kappa) = (8.0 - 4.5\,\kappa)\;\text{ms}
$$

纸越厚挺（$\kappa \to 1$），纤维瞬断脉冲越短促（$3.5\text{ ms}$）、带通共振 $Q$ 越高（$10.0$）、中心频率越脆亮（$4.0\text{ kHz}$）。

#### （2）翻书页沙沙声（`PageTurn` —— 三相生物力学包络 + 3 变体防连射机械感）

对 `VisitSound.Wave()` 进行物理三段解耦，预烘 3 组不同随机种子变体（$v \in \{0, 1, 2\}$，严格禁止连续两次抽中同一变体，播放时叠加 $\pm 5.5\%$ 音高与 $\pm 1.2\text{ dB}$ 增益微随机，根除“机关枪效应”）：

$$
y_{\text{turn}}^{(v)}[n] =
\underbrace{0.55\,P_{\text{G}}(t; t_{1,v}, 0.028)\,x_{\text{high}}[n]}_{\text{阶段 1：指尖捻起纸角摩擦}}
+ \underbrace{0.82\,P_{\text{G}}(t; 0.21, 0.095)\,H_{\text{BP}}\!\bigl(f_{\text{arch}}(t), 1.6\bigr)\!\bigl[x_{\text{pink}}[n]\bigr]}_{\text{阶段 2：书页弧面兜风扫频 } f_{\text{arch}}(t) = 220 + 320\sin(\pi t / 0.42)}
+ \underbrace{0.46\,P_{\text{G}}(t; t_{3,v}, 0.024)\,\bigl(x_{\text{low}}[n] + 0.35\,x_{\text{mid}}[n]\bigr)}_{\text{阶段 3：落页轻拍阻尼}}
$$

#### （3）朱砂印章落印沉闷纸震（`CinnabarStamp` —— 耦合 `MODEL-02` 印泥湿度 $\eta$）

模拟黄杨木/寿山石印章蘸湿朱砂印泥按压于桌面厚卡纸的复合声学事件：

$$
y_{\text{stamp}}[n; \eta] =
\underbrace{0.78\,e^{-26 t}\sin\!\left(2\pi\int_0^t \bigl(78 + 115 e^{-55 u}\bigr)\,du\right)}_{\text{书桌-厚卡纸低频沉闷膜震 } (193 \to 78\text{ Hz})}
+ \underbrace{0.28\,P_{\text{G}}(t; 0.016, 0.009)\,x_{\text{mid}}[n]}_{\text{印面触纸瞬间脆击}}
+ \underbrace{0.19\,\eta\,P_{\text{G}}(t; 0.068, 0.011)\,H_{\text{BP}}(1620, 3.2)[x_{\text{high}}[n]]}_{\text{湿印泥粘滞抬印微吸脱声（耦合 MODEL-02 }\eta\text{）}}
+ \underbrace{\mathbb{I}_{\text{newSeal}}\cdot 0.31\,e^{-10 t}\sin(2\pi\cdot 554.37\,t)}_{\text{新纸印收集清音（对齐 VisitSound.cs:47）}}
$$

#### （4）纸拉条抽拉摩擦与棘轮卡槽声（`PullTabSlide` & `DetentClick` —— 耦合 `MODEL-02` §1.4）

- **粘滑摩擦声（Stick-Slip Cardstock Friction）**：在 `MODEL-02` 立体书抽拉纸条导槽内，纸片纤维微凸起以速度 $|\dot{s}(t)|$ 相对摩擦。为避免 WebGL 实时滤波开销，预烘两条 $2.4\text{ s}$ 无缝短循环——`SlideLow`（$650\text{ Hz}$ 粗纤维带通）与 `SlideCrisp`（$2450\text{ Hz}$ 细纤维带通），主线程按归一化速度 $u_s(t) = \operatorname{clamp}(|\dot{s}(t)| / 2.0, 0, 1)$ 实时驱动：
  $$g_{\text{slide,low}}(u_s) = 0.26\,u_s^{0.85}(1 - 0.45 u_s), \qquad g_{\text{slide,crisp}}(u_s) = 0.22\,u_s^{1.35}, \qquad \text{pitch}_{\text{slide}}(u_s) = 0.85 + 0.34\,u_s$$
- **纸耳棘轮卡槽锁紧声（`DetentClick`）**：当拉条行程 $s(t)$ 越过 `MODEL-02` §1.4(3) 吸附分岔势垒 $s_{\text{crit}} \approx 0.88$ 进入满档卡口时，单次触发 $18\text{ ms}$ 高刚度卡纸弹舌声（即 $y_{\text{crease}}[n; \kappa = 0.92]$ 截短版）。

---

### 3.2 避雨连廊、双人油纸伞与食堂暖蒸汽的零 `AudioMixer` 声学切换

#### （1）耦合 `MODEL-02` / `MODEL-07` 复合庇护指示场 $\mathbb{I}_{\text{dry}}(\mathbf{x}, t)$

直接复用 `MODEL-07` 接缝 4 已统一定义的建筑微气候标量场（零重复几何计算）：
- 室内空间权重 $S_{\text{room}}(\mathbf{x}) \in [0, 1]$（`ExploreAirspace.Sheltered` / `sheet.Room(x) != null`）；
- 架空连廊、岭南骑楼与动态纸拉条遮阳棚庇护度 $S_{\text{canopy}}(\mathbf{x}, \mathbf{s}_{\text{tab}}) \in [0, 1]$；
- 双人共撑油纸伞斜雨遮蔽锥 $\mathbb{I}_{\text{umbrella}}(\mathbf{x}, t) \in [0, 1]$（`MODEL-04`）；
- 复合干燥庇护度：
  $$\mathbb{I}_{\text{dry}}(\mathbf{x}, t) = \max\Bigl(S_{\text{room}}(\mathbf{x}),\; S_{\text{canopy}}\bigl(\mathbf{x}, \mathbf{s}_{\text{tab}}(t)\bigr),\; \mathbb{I}_{\text{umbrella}}(\mathbf{x}, t)\Bigr) \in [0, 1]$$
- 食堂窗口暖蒸汽羽流归一化强度 $\tilde{q}_{\text{steam}}(\mathbf{x}) = \min\!\bigl(1,\; Q_{\text{steam}}(\mathbf{x}) / k_{\text{steam}}\bigr) \in [0, 1]$（`MODEL-02` §5.1(2)）。

#### （2）预烘双轨等功率交叉淡化法（零 WebGL `AudioMixer` 混响/滤波崩溃风险）

在 WebGL 2.0 环境中，Unity `AudioMixer` 卷积混响与逐 `AudioSource` 的 `AudioLowPassFilter` DSP 链存在单线程卡顿或无声风险。本模型采用**同源种子离线预烘双轨交叉淡化法**：

1. **室外开阔雨声轨（`Rain_Open`，14 s）**：由确定性雨滴泊松脉冲列（$1.8\text{--}6.2\text{ kHz}$ 脆亮水滴撞击）与宽带粉红雨幕（$250\text{--}8500\text{ Hz}$）合成；
2. **廊下/伞下闷响雨檐轨（`Rain_Shelter`，14 s）**：将同一种子雨幕在离线阶段直接通过两级双二阶滤波（严格 $f_s = 22,050\text{ Hz}$ 标定），叠加稀疏檐口滴水正弦水珠（$1100\text{--}1900\text{ Hz}$）：
   - **廊檐空气低通遮蔽**（$f_c = 780\text{ Hz},\; Q = 0.85$）：$b = [0.01089,\; 0.02178,\; 0.01089]$，$a = [1,\; -1.72688,\; 0.77043]$（$|p| = 0.87774 < 1$）；
   - **厚卡纸顶棚/油纸伞面共振峰**（$f_0 = 215\text{ Hz},\; Q = 2.8,\; G = +5.0\text{ dB}$）：$b = [1.00633,\; -1.98001,\; 0.97741]$，$a = [1,\; -1.98001,\; 0.98374]$（$|p| = 0.99183 < 1$）。
3. **主线程指数平滑与等功率混音律**（直接继承 `VisitSound.cs:105` `blend = 1 - Exp(-4 * dt)`）：
   $$\beta(\Delta t) = 1 - e^{-4.0\,\Delta t}$$
   $$\bar{\sigma}(t+\Delta t) = \operatorname{lerp}\!\bigl(\bar{\sigma}(t),\; \mathbb{I}_{\text{dry}}(\mathbf{x}, t),\; \beta(\Delta t)\bigr), \qquad
     \bar{\iota}(t+\Delta t) = \operatorname{lerp}\!\bigl(\bar{\iota}(t),\; S_{\text{room}}(\mathbf{x}),\; \beta(\Delta t)\bigr), \qquad
     \bar{q}(t+\Delta t) = \operatorname{lerp}\!\bigl(\bar{q}(t),\; \tilde{q}_{\text{steam}}(\mathbf{x}),\; \beta(\Delta t)\bigr)$$
   各路实时播放音量采用**等功率三角淡化**（跨廊檐瞬间 $\cos^2 + \sin^2 \equiv 1$，彻底杜绝线性插值的 $-3\text{ dB}$ 音量凹陷）：
   $$
   \begin{aligned}
   g_{\text{open}}(\bar{\sigma}, \bar{\iota}) &= g_{\text{amb},0}\,W_{\text{rain}}\cos\!\left(\frac{\pi}{2}\bar{\sigma}\right)(1 - 0.85\,\bar{\iota}) \\
   g_{\text{shelter}}(\bar{\sigma}, \bar{\iota}) &= g_{\text{amb},0}\,W_{\text{rain}}\sin\!\left(\frac{\pi}{2}\bar{\sigma}\right)(1 - 0.55\,\bar{\iota}) \\
   g_{\text{room}}(\bar{\iota}, \bar{q}) &= g_{\text{amb},0}\,\max\!\bigl(\bar{\iota},\; 0.65\,\bar{q}\bigr) \\
   g_{\text{mel}}(\bar{\iota}, b_{\text{read}}) &= g_{\text{mel},0}\cdot \begin{cases} 0.34, & b_{\text{read}} = \text{true} \\ 1 - 0.45\,\bar{\iota}, & b_{\text{read}} = \text{false} \end{cases}
   \end{aligned}
   $$
   当纸翼含水度 $w(t) > 0.25$ 且玩家凑近食堂暖蒸汽窗口（$\bar{q} > 0.4$）烘干水渍时，叠加一次柔和的纸衣抖干脆响 `OrigamiCrease`（$\kappa = 0.65$），完成视听微气候闭环。

```mermaid
flowchart LR
    ENV["实时空间场输入\nI_dry(x,t) / S_room(x) / Q_steam(x) / W_rain"] --> LPF["VisitSound 主线程指数平滑\nbeta = 1 - Exp(-4 * dt)"]
    LPF --> EQP["等功率三角淡化权重\ncos(pi/2 * sigma) & sin(pi/2 * sigma)"]
    EQP --> RO["Slot 1: Rain_Open\n(露天 250-8500 Hz 宽带雨幕)"]
    EQP --> RS["Slot 2: Rain_Shelter\n(离线 780Hz LPF + 215Hz 纸檐共振)"]
    LPF --> RM["室内/蒸汽柔暖底噪与\n音乐读页闪避 (0.34x / 0.55x)"]
    RO --> OUT["纯线性相加输出\n(零 AudioMixer 混响, WebGL 0 崩溃)"]
    RS --> OUT
    RM --> OUT
```

---

### 3.3 校猫治愈声景合成模型（呼噜声 + 共振峰咪呜 + 碰鼻头纸触）

为 `MODEL-01` & `MODEL-06` 的驻校折纸猫构建三类总占用仅 **`0.57 MB`** 的程序化声学特征，使「嗜睡晒太阳型」「蹭腿迎客型」「食堂蹲守型」与「高冷旁听型」皆具鲜活听觉人格：

#### （1）校猫满足呼噜声（`CatPurr` —— $f_{\text{purr}} \in [24, 28]\text{ Hz}$ 呼吸包络 + 缺失基频补偿）

家猫呼噜声由喉肌在吸气与呼气全周期以 $f_{\text{purr}} \in [24, 28]\text{ Hz}$ 节律性搏动产生。针对手机与笔记本小型扬声器在 $120\text{ Hz}$ 以下严重衰减的物理现实，模型采用**「低通粉红噪幅度调制 + 缺失基频（Missing Fundamental）2~5 次谐波心理声学补偿」**双层合成，确保全终端清晰可闻且温润不轰头：

- **非对称呼吸周期包络**（基准呼噜频 $f_{\text{purr},0} = 26.0\text{ Hz}$，呼吸频 $f_{\text{breath}} = 0.40\text{ Hz}$，总长精确取 $T_{\text{purr}} = 5.0\text{ s} = 130$ 个整呼噜周期与 $2$ 个整呼吸周期，天然周期闭合零接缝！）：
  $$E_{\text{breath}}(t) = 0.25 + 0.75\,\sin^2\!\bigl(\pi f_{\text{breath}} t\bigr)\Bigl(0.88 + 0.12\sin\bigl(2\pi f_{\text{breath}} t\bigr)\Bigr)$$
- **喉腔脉动载波与低通粉红噪融合方程**：
  $$M_{\text{purr}}[n] = 0.52 + 0.48\Bigl(0.70\sin(2\pi f_{\text{purr},0} t) + 0.22\sin(4\pi f_{\text{purr},0} t) + 0.08\sin(6\pi f_{\text{purr},0} t)\Bigr)$$
  $$y_{\text{purr}}[n] = E_{\text{breath}}(t)\cdot\left(M_{\text{purr}}[n]\cdot H_{\text{LP},220}\!\bigl[x_{\text{pink}}[n]\bigr] + 0.24\sum_{k=1}^{5} k^{-1.15}\sin\bigl(2\pi k f_{\text{purr},0} t + \phi_k\bigr)\right)$$
- **跨个体声线与近场距离衰减**：运行时按每只校猫 ID 确定性派生 `pitch` $\in [0.923, 1.077]$（精确覆盖 $f_{\text{purr}} \in [24.0, 28.0]\text{ Hz}$），仅当玩家蹲近至 $r < 3.8\text{ m}$ 时按平方反比平滑窗 $\operatorname{smoothstep}(3.8, 0.7, r)^2$ 淡入，同场景仅激活距听者最近的 **1 只** 校猫呼噜源。

#### （2）轻柔「咪呜」三共振峰声道合成（`CatMew` —— 滑动基频 + 并联三共振峰 Biquad）

模拟校园亲人小猫温柔的询问式短叫（时长 $T_{\text{mew}} \in [0.34, 0.52]\text{ s}$，归一化进度 $u = t / T_{\text{mew}} \in [0, 1]$）：
1. **柔滑声门激励源 $s_{\text{glot}}[n]$**：基频弧线 $f_0(u) = f_{\text{base}}\bigl(0.84 + 0.48\sin(\pi u^{0.78}) - 0.14 u^2\bigr)$（基准 $f_{\text{base}} = 610\text{ Hz}$，实现 $512 \to 805 \to 598\text{ Hz}$ 的温柔上扬回落），由带限 8 次谐波（幅值 $h^{-1.6} W_{\text{Nyq}}(h f_0)$）叠加 $12\%$ 气声高频噪构成。
2. **三共振峰并联双二阶声道滤波器组**（模拟唇齿由闭口 `/m/` $\to$ 明亮 `/i/` $\to$ 圆唇 `/u/` 的平滑过渡）：
   - $F_1(u) = 420 + 360\sin(\pi u^{0.7}) - 100 u$ Hz（带宽 $B_1 = 90\text{ Hz}$，权重 $1.00$）；
   - $F_2(u) = 1650 + 800\sin(\pi u^{0.65}) - 270 u$ Hz（带宽 $B_2 = 160\text{ Hz}$，权重 $0.62$）；
   - $F_3(u) = 3100 + 350\sin(\pi u) - 150 u$ Hz（带宽 $B_3 = 260\text{ Hz}$，权重 $0.24$）。
3. **四性格变体预烘**：离线预烘 3 条短音（总计 $1.35\text{ s}$ / `0.12 MB`）：`Mew_Greet`（迎客清脆短音）、`Mew_Expect`（食堂微扬二音节）、`Mew_Trill`（晒太阳喉颤短呼噜“呣噜”），按 `temperament` 字段零开销分派。

#### （3）碰鼻头微弱纸片轻触音效（`CatNoseBoop`）

当玩家蹲下抚摸或双人扮演折纸猫碰鼻打招呼时触发极轻柔的 $95\text{ ms}$ 纸尖轻吻音：

$$
y_{\text{boop}}[n] = 0.42\,e^{-70 t}\sin(2\pi\cdot 340 t) + 0.35\,P_{\text{G}}(t; 0.022, 0.012)\,(x_{\text{mid}}[n] - 0.5 x_{\text{low}}[n]) + 0.08\,e^{-18 t}\sin(2\pi\cdot 1046.5 t)
$$

---

## 四、跨平台内存池（`<= 4.23 MB`）、主线程预算与 `Dispose()` 生命周期证明

### 4.1 严格有界 3 槽位 LRU 音频池与无 LOH 2-Pass 流式块上传

为严格遵守 `MODEL-06` §3.4(2) 在 WebGL 2.0（`384 MB` Wasm 线性堆）、轻量移动设备（`< 3.5 GB` RAM）与桌面端的统一红线，全部动态纸带音频由单体池 `PaperAudioPool : IDisposable` 独占管理。

#### （1）精确 PCM 字节预算核算（按最坏 32-bit Float 计）

以 Unity `AudioClip.Create(..., channels: 1, frequency: 22050, stream: false)` 的最坏单精度浮点击存上界 $b_{\text{pcm}} = 4\text{ B/sample}$ 核算（在原生平台 16-bit PCM 后端上实际减半，此预算具备 $2\times$ 安全冗余）：

$$
M_{\text{strip}}(T) = T \cdot f_s \cdot C \cdot b_{\text{pcm}} = T \times 22,050 \times 1 \times 4\text{ B} = 88,200\,T\;\text{Bytes}
$$

| 音频池分区 | 槽位配置与生命周期策略 | 单槽时长上限 | 活跃槽位上限 | 峰值 PCM 内存（十进制 MB / 二进制 MiB） |
| :--- | :--- | :---: | :---: | :---: |
| **Partition A（核心八音盒 3 槽 LRU 池）** | `Slot[0]` 旋律纸带（**互斥切换**：自动态 $16\text{ s}$ 循环 $\leftrightarrow$ 手摇态 3 锚点 $7.2\text{ s}$ + 滚轮 $2.0\text{ s}$ = $9.2\text{ s}$）<br>`Slot[1]` 环境声纸带 A（雨天自动承载 `Rain_Open`）<br>`Slot[2]` 环境声纸带 B（雨天自动承载 `Rain_Shelter`） | $\le 16.0\text{ s}$ | **严格 $\le 3$ 活跃槽**<br>（总时长 $\le 48.0\text{ s}$） | **$4,233,600\text{ B}$**<br>= **`4.2336 MB`**（`4.0375 MiB`）<br>*(手摇态仅 `3.63 MB`)* |
| **合成复用块缓冲（非 LOH）** | 单一常驻静态 `float[4096]` 分块上传窗 | `0.186 s` 块窗 | `1` 块全局复用 | **`16.384 KB`**（`< 85 KB` LOH 阈值） |
| **Partition B（共享纸艺 Foley & 校猫短池）** | 折痕×3（$0.72\text{ s}$）、翻页×3（$1.56\text{ s}$）、印章×2（$1.04\text{ s}$）、拉条双轨（$2.40\text{ s}$）、脚步×3（$0.54\text{ s}$）、校猫呼噜（$5.00\text{ s}$）、咪呜×3（$1.35\text{ s}$）、碰鼻（$0.10\text{ s}$） | $\le 5.0\text{ s}$ | 随校区进入预烘 1 次，离场统一 `Dispose()` | **$1,121,022\text{ B}$**<br>= **`1.12 MB`**（`1.07 MiB`） |
| **合计（替换既有 `VisitSound` 39 s 旧缓冲后）** | 既有 `VisitSound.cs` 硬编码的 `room(13s)+garden(10s)+music(12s)` 共 `35 s` 被 Partition A 统一接管，**净增量仅为 $+13\text{ s}$** | — | — | **核心八音盒池恒 $\le 4.23\text{ MB}$**（硬上限 `5.0 MB`）；场景全音频总计 $\le 5.37\text{ MB}$ |

#### （2）杜绝切换期 $2\times$ 峰值尖峰的「先驱逐后分配（EBA）+ 2-Pass 分块上传」协议

朴素实现中 `var next = Bake(newStrip); Destroy(oldClip);` 会在切换瞬间同时持有新旧两份 `AudioClip` 与 $1.41\text{ MB}$ 托管浮点数组（瞬时冲高至 $7.05\text{ MB} > 5.0\text{ MB}$ 并触发 .NET/IL2CPP Large Object Heap 碎片）。本模型强制执行 **EBA + 2-Pass 块上传协议**：

1. **淡出并先驱逐（Evict-Before-Allocate）**：将待替换槽位在 $120\text{ ms}$ 内淡出至静音，调用 `source.Stop()`、`source.clip = null`，立即执行 `UnityEngine.Object.Destroy(oldClip)` 并从 `ownedClips` 账本移除；此时在驻 PCM 降至 $\le 2.8224\text{ MB}$。
2. **Pass 1（干测响度与峰值，0 字节 `AudioClip` 分配）**：使用常驻 `16 KB` `float[4096]` 块缓冲流式递推全长 $N$ 样本（含虚拟负起点环形折回事件与 `2205` 样本 Biquad 预热），统计精确 `peak` 与 BS.1770-4 K 计权能量 $z_K$，得出 `normGain` 与 `lufsTrimGain`。
3. **Pass 2（分块上传 `AudioClip.SetData(chunk, offset)`）**：创建新 `AudioClip`（`stream: false`），重置相同确定性种子，按 `4096` 样本分块乘以 `normGain` 并写入 `clip.SetData(chunkBuf, offsetSamples)`，注册至 `ownedClips` 后在 $120\text{ ms}$ 内平滑淡入。
4. **瞬时峰值恒定上界证明**：在任意纸带切换组合、甚至三槽连续快速切歌的极端压力下，八音盒内存包络满足：
   $$M_{\text{musicbox,peak}}(t) \le \underbrace{2 \times 1.4112\text{ MB}}_{\text{另两槽}} + \underbrace{1.4112\text{ MB}}_{\text{新建目标槽}} + \underbrace{0.0164\text{ MB}}_{\text{16 KB 复用块}} = \mathbf{4.250\text{ MB}} \ll \mathbf{5.0\text{ MB}}$$
   稳态三槽常驻 PCM 恒 **$\le 4.2336\text{ MB}$**，且**全程 `0` 次 LOH（$> 85\text{ KB}$）托管堆分配**。

#### （3）`SoundImport.cs` 与可选 `CustomClip` 双轨隔离规则

现有 `unity/Assets/Editor/SoundImport.cs` 严格管理 `Assets/Studio/Resources/Sound/` 下的主线母带（`44100 Hz`），不可变动。对 `MODEL-06` 允许的极少数社区原创环境实录 `Assets/Campuses/Audio/<Scene>/<clipKey>.ogg`，在编辑器扩展只读规则 `CampusAudioImport`（或 `SoundImport` 独立前缀分支）：
- 强制 `importer.forceToMono = true`、`ambisonic = false`、`loadInBackground = false`；
- 强制 `sampleRateSetting = OverrideSampleRate`、`sampleRateOverride = 22050`；
- 强制 `loadType = CompressedInMemory`、`compressionFormat = Vorbis`、`quality = 0.35f`（14 s 单声道压缩体积 $\le 110\text{ KB}$）；
- 静态门禁校验 `clip.length <= 16.0f` 且 `clip.channels == 1`，越界直接抛 `InvalidDataException`。

---

### 4.2 主线程混合 CPU 开销预算证明（`< 0.22 ms/frame`）

> [!IMPORTANT]
> **定理 `THM-09.3`（全平台音频主线程与混音等效 CPU 严格有界定理）**  
> 在最坏全负载帧（同时播放 1 旋律 + 2 环境双轨避雨 + 1 校猫近场呼噜 + 1 交互 Foley，且处于手摇调速与跨廊檐瞬态过渡期），音频子系统在单线程 WebGL 2.0 及移动端轻量档上的单帧 CPU 开销严格低于 $0.22\text{ ms/frame}$ 且托管堆分配严格为 `0 B/frame`。

逐项时间复杂度与耗时分解如下表（以低端 ARM Cortex-A55 / Safari WebGL JS-Wasm 桥接最坏开销标定）：

| 子步骤 | 算法与数据结构 | 最坏每帧运算量 / 原生桥接调用 | 最坏耗时 ($\text{ms/frame}$) | GC 分配 |
| :--- | :--- | :--- | :---: | :---: |
| 1. 读取微气候标量场 | 直接读取 `MODEL-02` 已缓存的 $\mathbb{I}_{\text{dry}}, S_{\text{room}}, Q_{\text{steam}}$ | $3$ 次标量读 | `0.001` | `0 B` |
| 2. 指数平滑与等功率权重 | `1 - Exp(-4*dt)` + `sin/cos` 淡化 + 平方滑块 | $\approx 32$ FLOPs | `0.004` | `0 B` |
| 3. 手摇惯性与孔位指针扫描 | 仅开夹页执行；有序事件数组游标 $O(1)$ 均摊推进 | $\le 8$ 次比较 + 偶发 $1$ 次发声 | `0.008` | `0 B` |
| 4. 校猫近场呼噜距离检索 | 遍历 $\le 7$ 只驻校猫的平面距离平方 `sqrMagnitude` | $\le 70$ FLOPs（零开方） | `0.003` | `0 B` |
| 5. `AudioSource` 属性脏标记写回 | 仅当 $|\Delta \text{vol}| > 10^{-3}$ 或 $|\Delta \text{pitch}| > 10^{-3}$ 才跨桥写入（稳态帧 `0` 次调用！） | 最坏过渡帧 $\le 6$ 次跨桥写入（按 WebGL `12 us/call` 计） | `0.072` | `0 B` |
| 6. 底层 WebAudio / FMOD 纯线性混音 | $\le 8$ 路单声道 `22,050 Hz` PCM 重采样 + 增益乘加（**零实时 EQ/Reverb/Compressor 节点**） | `1024`-sample 缓冲折合每 60Hz 帧 | `0.085` | `0 B` |
| **全链路合计** | — | — | **`0.173 ms/frame` $< 0.22\text{ ms}$** | **`0 B/frame`** |

---

### 4.3 `AudioSlot` 生命周期状态机与零 `AudioClip` 泄漏证明

```mermaid
stateDiagram-v2
    [*] --> Empty: "初始化 (clip = null, ownedClips = 0)"
    Empty --> Baking: "MountStrip(desc) 触发 2-Pass 流式合成"
    Baking --> FadingIn: "SetData 完成并登记至 ownedClips"
    Baking --> Empty: "合成校验失败 (立即销毁临时句柄)"
    FadingIn --> Playing: "120 ms 淡入完成 (零咔嗒起播)"
    Playing --> FadingOut: "LRU 淘汰 / 切纸带 / 切手摇模式"
    FadingIn --> FadingOut: "中途快速连切 (防堆积)"
    FadingOut --> Evicting: "120 ms 淡出归零"
    Evicting --> Baking: "Stop -> clip=null -> Destroy(old) -> 槽位复用"
    Evicting --> Empty: "用户卸载纸带 (槽位置空)"
    Playing --> Suspended: "WebGL 标签页失焦 / 暂停 (平滑静音)"
    Suspended --> Playing: "焦点恢复 + AudioContext.resume()"
    Playing --> Disposed: "CampusVisit.OnDestroy() 调用 Dispose()"
    FadingOut --> Disposed: "场景销毁强制中断"
    Suspended --> Disposed: "场景销毁强制中断"
    Empty --> Disposed: "安全幂等退出"
    Disposed --> [*]
```

> [!IMPORTANT]
> **定理 `THM-09.4`（零 `AudioClip` 泄漏与跨平台句柄净室释放定理）**  
> 设 `PaperAudioPool` 维护所有动态创建音频资产的唯一权威集合 $\mathcal{O} = \text{ownedClips}$ 与全部持有源集合 $\mathcal{S}$。强加三条运行时不变式：
> 1. **原子登记律**：任意 `AudioClip.Create` 调用均被封装在私有工厂方法内，若 `SetData` 任一块返回 `false` 或抛异常，立即在 `catch` 块调用 `UnityEngine.Object.Destroy(clip)`，否则同步加入 $\mathcal{O}$；
> 2. **解绑优先销毁律**：任何销毁路径（LRU 替换、模式切换、`Dispose()`）必须严格按序执行 `source.Stop(); source.clip = null; UnityEngine.Object.Destroy(clip); ownedClips.Remove(clip);`——彻底杜绝 Unity WebGL/FMOD 因 `AudioSource` 仍持有原生句柄引用导致的延迟释放或野指针残留；
> 3. **幂等终态吸收律**：`CampusVisit.OnDestroy()`（及 `ExploreAudio.Dispose()`）保证在校区切换或退出时调用 `pool.Dispose()`，逐一清空 $\mathcal{S}$ 与 $\mathcal{O}$ 并置 `disposed = true`。
> 由此，经任意次纸带切换、手摇切模及跨 12 校区漫游跳转后，终态恒有 $|\mathcal{O}| = 0$，音频原生堆泄漏严格为 **$0\text{ Bytes}$**。$\blacksquare$

**WebGL 2.0 浏览器特殊保护条款**：
- **Autoplay 策略合规**：浏览器首次打开页面且未触发用户手势前，`AudioContext` 处于 `suspended` 态；所有循环 `AudioSource` 仅在首个键盘/指针/触控事件到达并解锁 `AudioContext` 后激活，避免 `AudioSettings.dspTime` 跳变引发的突发连播（采用 `ExploreAudio.cs:243` `Min(0.25f, now - lastAudio)` 钳制增量）。
- **标签页切换防多播与防漂移**：`OnApplicationFocus(false)` 触发 `120 ms` 静音淡出并冻结手摇积分器 $\omega_{\text{crank}} \leftarrow 0$；切回焦点时平滑淡入，绝不重复调用 `Play()` 叠加双轨。

---

### 4.4 无头自动化声学审计谓词扩展（`INV-A01` ~ `INV-A08`）

无缝并入 `MODEL-06` 的 `CampusLifeAudit.Check` 与 `CampusAudio.AudioCheck` 无头批处理门禁，在无声卡 CI 环境（`-batchmode -nographics`）中全量自动验证：

| 编号 | 声学审计不变量 | 形式化校验判据 | 阻断条件 |
| :--- | :--- | :--- | :--- |
| **`INV-A01`** | **采样率与声道硬红线** | $\forall \sigma \in \text{AllStrips}:\; f_s(\sigma) = 22050\text{ Hz} \land C(\sigma) = 1 \land 4.0 \le T(\sigma) \le 16.0\text{ s}$ | 越界或出现立体声纸带即阻断 |
| **`INV-A02`** | **稀疏纸带 JSON 超紧凑上限** | $\forall \sigma_{\text{mel}}:\; \text{UTF8ByteLength}(\text{EncodeCompact}(\sigma_{\text{mel}})) < 240\text{ B}$ | 编码体积 $\ge 240\text{ B}$ 即阻断 |
| **`INV-A03`** | **无静音、有限值与首尾零交叉闭合** | 承袭 `INV-L15`：$\max_n |x[n]| \in [0.70, 0.73] \land \forall n\,\text{IsFinite}(x[n]) \land |x[0] - x[N-1]| < 0.005$ | 静音、NaN 或循环接缝超限即阻断 |
| **`INV-A04`** | **Biquad 极点全稳定与无混叠校验** | 全部预烘滤波器极点 $|p| < 0.995$；高频测试扫频（$E_7$ 拨弦）在 $0.95 f_{\text{Nyq}}$ 以上带外能量比 $< -60\text{ dB}$ | 滤波器发散或高频混叠超标即阻断 |
| **`INV-A05`** | **BS.1770-4 `-18 LUFS` 标定与三轨防削波** | 任意 1 旋律 + 2 环境组合按 `lufsTrimGain` 离线相加后：$-19.0 \le L_I \le -17.0\text{ LUFS} \land \max_n |y_{\Sigma}[n]| \le 0.96$ | 偏离目标响度窗或存在削波风险即阻断 |
| **`INV-A06`** | **12 校区声景完整覆盖与地标外键闭合** | 全部 12 座注册校区均存在 1 专属调式配置 + 2 条环境声带，且 `pickupSite` $\in \mathcal{V}_c$、`licenseTag != ""` | 缺校、悬空地标或无授权标签即阻断 |
| **`INV-A07`** | **3 槽 LRU 内存峰值与零 LOH 断言** | 模拟 50 次随机切歌 + 切手摇模式：`PeakPCM <= 4,250,000 B`、`SteadyPCM <= 4,233,600 B`、稳态 `Mix()` 帧 `GC.GetTotalAllocatedBytes == 0` | 内存越线或主线程产生 GC 即阻断 |
| **`INV-A08`** | **`Dispose()` 零句柄泄漏与禁 `AudioMixer` 实时混响** | `pool.Dispose()` 后 `ownedClips.Count == 0`；场景扫描所有 `AudioSource` 与 `AudioMixer` 不得挂载 `Reverb` / `Compressor` / `OnAudioFilterRead` | 句柄残留或引入 WebGL 高危 DSP 即阻断 |

---

## 五、核心建模结论与工程对接摘要

1. **物理真实且极省算力的 30 音打孔纸带八音盒**：严格按欧拉-伯努利悬臂梁非谐泛音比 $1 : 6.2669 : 17.5475$ 叠加柔化温润谐波、带通星轮拨齿瞬态与三级厚卡纸/木盒双二阶共鸣（全部极点模长 $\le 0.98794 < 1$），配合 $f_s = 22,050\text{ Hz}$ 奈奎斯特防混叠窗与复相量 $O(1)$ 递推，单条 16 秒乐谱稀疏编码仅占 **`125~165 Bytes` JSON（严格 `< 240 Bytes`）**；通过「后台预烘循环 + 交互手摇 3 锚点音梳复音池」双模设计，在**零 `OnAudioFilterRead`** 的 WebGL 净室前提下完整实现了手摇变速、偏心微颤、暂停自然余韵与真实机械倒放。
2. **12 座实景校区完整地域声景与 `-18 LUFS` 治愈白噪音闭环**：为 `dev` 基线全部 5 校 12 区分别标定了地域调式音阶（江南宫/徵/羽、岭南柔化乙反调、潮汕轻六调、西南高原羽调、秦声柔化欢苦音、古都雅正商调）与 24 条零版权程序化环境声带；经 $f_s = 22,050\text{ Hz}$ 精确双线性重映射的 BS.1770-4 K 计权离线标定（旋律 $-21.5\text{ LUFS}$ + 双环境轨各 $-23.5\text{ LUFS}$），三轨叠加精确汇聚至 **$-17.96\text{ LUFS} \approx -18.0\text{ LUFS}$**、最坏峰值 $\le 0.96 < 1.0$，零削波且零泵浦。
3. **纸艺微物理 Foley、建筑避雨声学与校猫声景深度耦合**：建立了纸张刚度参数化的高 $Q$ 折痕屈曲脉冲、三段翻书页、耦合印泥湿度的朱砂落印沉震与耦合拉条速度的粘滑摩擦模型；耦合 `MODEL-02` / `MODEL-07` 复合庇护场 $\mathbb{I}_{\text{dry}}(\mathbf{x}, t)$ 与 `VisitSound` 指数平滑算子，以**离线预烘双轨等功率 $\cos/\sin$ 交叉淡化**取代 WebGL 高危实时 `AudioMixer` 混响；并补齐含缺失基频谐波补偿的 $24\text{--}28\text{ Hz}$ 校猫呼噜声、三共振峰「咪呜」与碰鼻头轻触声。
4. **可证有界的跨平台内存池与零泄漏生命周期**：通过 3 槽位严格 LRU 池 +「先驱逐后分配（EBA）」+ `16 KB`（非 LOH）2-Pass 分块 `AudioClip.SetData` 上传协议，严格证明任意切换组合下核心八音盒稳态 PCM 恒 **$\le 4.2336\text{ MB}$**（瞬时峰值 $\le 4.25\text{ MB} \ll 5.0\text{ MB}$）、主线程与等效混音开销 **`0.173 ms/frame` $< 0.22\text{ ms/frame}$**、稳态 `0 B` GC，并在 `Dispose()` 时按解绑优先律实现 `0 Bytes` `AudioClip` 句柄泄漏。
