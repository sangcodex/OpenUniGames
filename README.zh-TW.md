<a id="top"></a>

<div align="center">
  <img src="assets/logo.png" width="112" alt="摺紙高校標誌">
  <h1>摺紙高校 · Origami Campus</h1>
  <p><a href="README.md">English</a> · <a href="README.zh.md">简体中文</a> · <strong>繁體中文</strong> · <a href="README.ja.md">日本語</a> · <a href="README.ko.md">한국어</a> · <a href="README.es.md">Español</a></p>
  <p><strong>把一所大學摺到紙上，再走進這本立體書。</strong></p>
  <p>
    <a href="LICENSE"><img src="https://img.shields.io/badge/License-PolyForm%20Noncommercial%201.0.0-173451?style=flat-square" alt="授權條款：PolyForm Noncommercial 1.0.0"></a>
    <img src="https://img.shields.io/badge/Unity-6000.7.1f1-226369?style=flat-square&logo=unity&logoColor=white" alt="Unity 6000.7.1f1">
    <img src="https://img.shields.io/badge/%E6%A0%A1%E5%8D%80-7%20%E6%89%80%E5%A4%A7%E5%AD%B8%20%C2%B7%2016%20%E5%80%8B%E6%A0%A1%E5%8D%80-AF3326?style=flat-square" alt="7 所大學 · 16 個校區">
    <a href="https://sangcodex.github.io/OpenUniGames/"><img src="https://img.shields.io/badge/WebGL-%E7%B7%9A%E4%B8%8A%E8%A9%A6%E7%8E%A9-BC8936?style=flat-square" alt="WebGL 線上試玩"></a>
    <a href="https://github.com/sangcodex/OpenUniGames/stargazers"><img src="https://img.shields.io/github/stars/sangcodex/OpenUniGames?style=flat-square&color=864C34" alt="GitHub Stars"></a>
  </p>
  <p>
    <a href="https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1"><strong>下載 Mac 試玩版 · Apple Silicon</strong></a> ·
    <a href="https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/KiteClub.mp4">風箏社 55 秒實機</a> ·
    <a href="https://sangcodex.github.io/OpenUniGames/"><strong>線上試玩</strong></a> ·
    <a href="https://sangcodex.github.io/OrigamiCampusSite/"><strong>官方網站</strong></a> ·
    <a href="assets/demo/campus-tour.mp4?raw=true"><strong>看 30 秒實機短片</strong></a> ·
    <a href="https://www.bilibili.com/video/BV1cTUDzJEkX/">Bilibili</a> ·
    <a href="https://youtu.be/s-3h1FhwT3I">YouTube</a>
  </p>
  <p>
    <a href="#快速開始">快速開始</a> ·
    <a href="#玩法亮點">玩法亮點</a> ·
    <a href="#已收錄校園">已收錄校園</a> ·
    <a href="#內容安全說明">安全說明</a> ·
    <a href="#參與共創">參與共創</a> ·
    <a href="#本地執行與建置">本地執行</a> ·
    <a href="#路線圖">路線圖</a> ·
    <a href="#常見問題">常見問題</a>
  </p>
  <p>
    <a href="assets/demo/campus-tour.mp4?raw=true"><img src="assets/demo/unfold.gif" width="736" alt="紙頁攤開，飛翔門、教學樓、湖面與樹木沿摺痕立起。點擊觀看五校區實機短片"></a>
  </p>
  <p><em>晚風來信 · Unity 開發版實錄</em><br>7 所大學 · 16 個校區 · 單人探索與雙人合作</p>
</div>

還記得從教室走到餐廳的那條路嗎？下課鐘一響，樓下就有人喊你。你說「先去吧」，走到校門口才發現，朋友還在等。

《摺紙高校》是我出於個人興趣發起的非官方開源遊戲專案。我想把這些日常摺進一本立體書，和各地的同學、校友以及喜歡遊戲的朋友一起玩，也一起創作。

> [!CAUTION]
> **禁止提交涉密或敏感院系資訊，海內外大學一律禁止。** 請守住底線，不要搞得我們沒有遊戲玩；拿不準能否公開的內容一律不要提交。[查看說明](#內容安全說明)

## 快速開始

| 想做什麼 | 從這裡進入 |
| --- | --- |
| **風箏社與紙蛙** | [下載 Apple Silicon Mac 試玩版](https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1)。完整解壓縮，將 `CampusPacks/` 保留在應用程式旁。採用本機臨時簽章，未經 Apple 公證。遊戲介面為簡體中文。 |
| 線上試玩 | [開啟網頁版](https://sangcodex.github.io/OpenUniGames/)，探索 7 所大學的 16 個校區。兩項新玩法收錄於 Mac 試玩版與 Unity 專案。 |
| 造訪官網 | 開啟[摺紙高校官網](https://sangcodex.github.io/OrigamiCampusSite/)，查看專案介紹、線上試玩與版本下載。 |
| 先看實機 | [30 秒五校區短片](assets/demo/campus-tour.mp4?raw=true)為 Unity 開發版無聲實錄（720p，約 8.7 MiB）。頂部的 Bilibili 與 YouTube 連結展示早期眾創版。 |
| 玩開發版或參與開發 | 用 Unity **6000.7.1f1** 開啟 [`unity/`](unity)，執行 [`Cover` 場景](unity/Assets/Scenes/Cover.unity)，體驗完整十六校區與雙人合作。見[本地執行與建置](#本地執行與建置)。 |

## 玩法亮點

### 風箏社與紙蛙

在任一校區的探索模式步行時按 **0**。按 **1** 畫圈收信，**2** 對摺郵戳，**3** 剪紙。第一張往右摺，等郵戳蓋好後按 **F**，再按 Enter 把風箏帶回校園。走出一個圈，等紙燕飛起來後在圈內跳一下。

到浙江工商大學下沙校區，按住空白鍵直到落地，用方向鍵瞄準，鬆手讓紙蛙彈起。停一下，等小紅蛙帶來回信。

[55 秒風箏社影片](https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/KiteClub.mp4) · [32 秒紙蛙影片](https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/OneHopBehind.mp4) · [參與試玩](https://github.com/sangcodex/OpenUniGames/issues/48)

### 探索模式：一條路，從白天走到亮燈

在借閱證上從 **11 位可玩角色**中選一位夥伴：除了學生**阿箋**與四隻紙貓（**橘郵**、**青苔**、**山茶**、**墨點**），還新增了**醒獅阿柑、觀星鹿、荷葉小滿、郵差狐、快門熊貓、飛行阿翼**六位紙藝同學。走過草叢時，紙葉會順著腳步摺下去，再慢慢彈回來。

| 浙工商大 · 教工路 | 雲南大學 · 呈貢 |
| :---: | :---: |
| ![橘郵提燈經過教工路校區，兩側教學樓的窗戶在夜裡亮起](assets/demo/day-night.gif) | ![墨點跟著山茶跑過雲南大學北門，穿過落花去赴晚飯之約](assets/demo/cats.gif) |
| 按 **N** 循環六種動態天空（白天 / 晚霞 / 藍調 / 夜晚 / 極光 / 晨曦） | 按 **B** 跟著貓去吃晚飯 |

其中 15 個校區各有兩道可選的晚飯。等金色摺痕對準紅印，按 **E** 蓋上飯盒，看看這次收到了誰的回信。

<details>
<summary><strong>探索按鍵、紙上出行與四季郵路</strong></summary>

- **移動與視角**：**WASD** 移動，**Shift** 跑步，**空白鍵** 跳躍。右鍵環視，滾輪縮放，**V** 切換正交俯視、斜俯視與近身 3D 視角；按 **C** 進入第一人稱或騎乘自由環視，**[** / **]** 調整滑鼠靈敏度。
- **地圖、紙印與多層校園**：**M** 開啟地圖，**E** 互動或收集紙印。在來訪校區用 **F** 進出建築，開啟地圖後按 **P** 翻閱紙印簿；在華工與廣財多層校區按 **L** 或 **Page Up / Page Down** 上下樓，按 **K** 查看校園活動、**Q** 讀海報與互動，沿途還藏有 **20 個紙藝互動彩蛋**（見[彩蛋說明](unity/Atelier/CampusEggs.zh.md)）。
- **換裝與出行**：**U** 換裝備，**G** 換校區，**T** 選出行方式，可步行、御劍、跳傘，或乘紙鶴、紙飛機與紙船。
- **四季郵路**：在下沙出發頁按 **L** 進入四季郵路，摺起十一座橋、收集四季郵票，與探索進度分開儲存。

</details>

### 雙人模式：末班車前

畢業照上有三個人的筆跡，畫面裡卻只有兩個人。還有一個人，當時站在鏡頭後面。

在浙江工商大學下沙校區，兩個人從飛翔門出發，分頭找回信件、交換暗號、放飛紙飛機，一起趕赴遲到的晚飯。四章共八站，最後點的菜會改變寄往雲南大學的那封信。

<p align="center">
  <img src="assets/demo/glider.gif" width="520" alt="雙人分割畫面實錄。左側尋光人操縱紙飛機穿越金環，右側摺風人趕到鏡湖棧道接信">
</p>
<p align="center"><em>左邊送風、穿環，右邊趕往鏡湖接信。要是風停了，就喊同伴再搭把手。</em></p>

**共用一副鍵盤**時，在雙人模式選擇《末班車前》，進入大廳按 **C**。左右兩邊各選好角色，分別按 **E** 與 **Enter** 準備。看完一封信，兩人一起翻頁。

<details>
<summary><strong>雙人按鍵、區域網路連線與其他路線</strong></summary>

| 動作 | 左側 · 尋光人 | 右側 · 摺風人 |
| --- | --- | --- |
| 移動 | `W` `A` `S` `D` | 方向鍵 |
| 互動、換圖案、翻頁 | `E` | `Enter` |
| 使用道具 | 按住 `Q` | 按住 `/` |
| 開始或停止引路 | `F` | `.`（句點鍵） |
| 跳躍 | `Space` | 右 `Ctrl` |
| 旋轉鏡頭 | `R` / `T` | `[` / `]` |

按 **V** 切換視角，**Esc** 暫停。放紙飛機時，尋光人按住 **Q** 送風並用 **A / D** 控制方向，摺風人按 **Enter** 放飛，再到鏡湖接信。

- **區域網路連線**：需要兩個同版本用戶端。房主按 **H** 開房、按 **C** 複製邀請，同伴貼上後按 **J** 加入。各用自己的 `WASD`、`E`、`Q`、`F`，由房主儲存共同章節。只和信任的同伴分享邀請。
- **更多雙人路線**：下沙還包含四章火水合作解謎《燈火來信》，以及區域網路修橋划船寄信的《摺橋同行》。

</details>

## 已收錄校園

Mac 試玩版、Unity 專案和線上網頁版都已收錄 **7 所大學、16 個校區**。

<details>
<summary><strong>展開查看全部 16 個校區與手冊</strong></summary>

| 大學與校區 | 交付方式 | 特色場景 | 規模與模式 | 手冊 |
| --- | --- | --- | --- | --- |
| 浙江工商大學 · 下沙 | 內建 | 飛翔門、玻璃金字塔、鏡湖、花鐘、圖書館 | 探索 / 雙人 / 四季郵路 | 主舞台 |
| 浙江工商大學 · 教工路 | 內建 | 西區圖書館、博物館、園林、天橋與東區 | 探索 | 內建 |
| 浙江工商大學 · 桐廬（杭州商學院） | 內建 | 可名湖、青春廣場、教學組團與書院宿舍 | 探索 | 內建 |
| 廣東工業大學 · 大學城 | 校區包 | 創新大道、團結湖、「工大魔方」、板球場 | 60 地點 / 14 室內 / 20 紙印 · 探索 | [GdutDxc.md](unity/Atelier/GdutDxc.md) |
| 廣東工業大學 · 龍洞 | 校區包 | 芒果校道、圓廣、教學大樓門洞、洞平湖棧道與綠頭鴨 | 69 地點 / 17 室內 / 20 紙印 · 探索 | [GdutLongdong.md](unity/Atelier/GdutLongdong.md) |
| 廣東工業大學 · 揭陽 | 校區包 | 北門框景、臨湖書階、環形圖書館、藍色跑道 | 67 地點 / 19 室內 / 20 紙印 · 探索 | [GdutJieyang.md](unity/Atelier/GdutJieyang.md) |
| 廣東工業大學 · 東風路 | 校區包 | 七號樓、工業設計展館與紙風輪、環市東路花橋 | 63 地點 / 18 室內 / 20 紙印 · 探索 | [GdutDongfeng.md](unity/Atelier/GdutDongfeng.md) |
| 雲南大學 · 呈貢 | 校區包 | 龍門道、澤湖黑天鵝、雲山花田、鐘樓、天文台 | 83 地點 / 22 室內 / 20 紙印 · 探索 | [YnuChenggong.md](unity/Atelier/YnuChenggong.md) |
| 雲南大學 · 東陸 | 校區包 | 九五台階、會澤院、至公堂、鐘樓、銀杏道紙松鼠 | 71 地點 / 23 室內 / 20 紙印 · 探索 | [YnuDonglu.md](unity/Atelier/YnuDonglu.md) |
| 華南理工大學 · 廣州國際 | 校區包 | 棕櫚中軸、E3 玻璃中庭圖書館、D3 圓窗、D1 屋頂花園、智核、長廊橋 | 63 地點 / 20 室內 / 78 層 / 20 紙印 · 探索 | [ScutGzic.md](unity/Atelier/ScutGzic.md) |
| 華南理工大學 · 大學城 | 校區包 | 文雅廣場噴泉、八層圖書館、音樂廳、仁厚里、琴湖與生活區天橋 | 70 地點 / 23 室內 / 95 層 / 20 紙印 · 探索 | [ScutDxc.md](unity/Atelier/ScutDxc.md) |
| 廣東財經大學 · 廣州 | 校區包 | 南門紅牆、鐘樓、僑心橋、圖書館、正心廣場 | 50 地點 / 22 室內 / 96 層 / 20 紙印 · 探索 | [GdufeGz.md](unity/Atelier/GdufeGz.md) |
| 廣東財經大學 · 佛山 | 校區包 | 東門白拱、漣湖雙橋、臨湖圖書館、同心樓、有為書院 | 50 地點 / 21 室內 / 71 層 / 20 紙印 · 探索 | [GdufeFs.md](unity/Atelier/GdufeFs.md) |
| 西安外國語大學 · 長安 | 校區包 | 校務鐘樓、多語種圖書館、教學連廊、世界之窗地球儀、櫻花銀杏、明德湖與終南山 | 62 地點 / 16 室內 / 20 紙印 · 探索 | [XisuChangan.md](unity/Atelier/XisuChangan.md) |
| 西安外國語大學 · 雁塔 | 校區包 | 1952 老教學樓鐘塔、法國梧桐大道、漢學院、雁影荷塘、老禮堂與大雁塔遠景 | 48 地點 / 14 室內 / 20 紙印 · 探索 | [XisuYanta.md](unity/Atelier/XisuYanta.md) |
| 北方工業大學 · 石景山 | 校區包 | 古松園、毓秀園月亮門、博遠橋 | 80 地點 / 39 紙印 · 探索 | [Ncut.md](unity/Atelier/Ncut.md) |

</details>

## 內容安全說明

- **嚴禁涉密與敏感院系資訊（海內外一律禁止）**：無論國內還是海外大學，嚴禁提交任何涉密資訊、內部資料或敏感院系資訊（涵蓋程式碼、圖文、模型、分支、提交紀錄、Issue、PR 及附件）。大家只是想開開心心一起玩遊戲，**請守住安全底線，不要搞得我們沒有遊戲玩。**
- **公開合法與審慎原則**：僅使用可公開傳播的合法素材，遵守當地法規與校方規定，尊重隱私、肖像權與著作權。**拿不準能否公開時，直接不要提交**，也不要將原件上傳供審核。維護者可直接要求修改、拒絕合併或移除違規內容。
- **非官方與藝術化聲明**：本專案為個人非官方興趣作品，不代表任何大學立場；校名僅用於場景識別，不使用未授權校徽；場景為摺紙藝術化表達，不用於現實測繪或導航。
- **大學及權利人回饋**：如發現內容失實、不宜公開或涉及侵權，請寄信至 [aixiasang@163.com](mailto:aixiasang@163.com)，說明涉及的校區、頁面或場景與處理訴求（**請勿附帶敏感原件**），我們會及時核實並修正、替換或移除。

## 參與共創

你可以認領一整座校區，也可以從一隻紙貓、一枚紙印、一處公開地標、修復問題或補充翻譯開始。海內外大學與創作者均歡迎參與。

1. **遵守安全底線**：推送至自己的 Fork 前，先確認內容符合上方的[內容安全說明](#內容安全說明)。
2. **基於 `dev` 開發**：Fork 儲存庫，同步最新 `dev` 並建立分支（如 `campus/your-university` 或 `fix/topic`）。
3. **遵循紙藝規範**：新校區獨立成頁，保留紙底、摺痕、紙厚與可編輯模型，按[製作手冊](unity/Atelier/Delivery.md)接入並完成本地測試。
4. **向 `dev` 提交 PR**：提交前再次同步 `dev`，向 **`dev`** 發起 PR，說明改動、公開參考來源與驗證結果。請勿直接向 `main` 提交或推送。

<details>
<summary><strong>儲存庫結構與分支約定</strong></summary>

| 路徑 / 分支 | 說明 |
| --- | --- |
| [`unity/`](unity) | Unity 6000.7.1f1 專案與 `Atelier/` 美術配樂源管線。 |
| [`web/`](web) | v0.5.0 Unity `6000.7.1f1` WebGL 靜態匯出（基礎包 + 12 個按需 `CampusPacks/`）。 |
| [`prompts/`](prompts/README.zh.md) | 多 Agent 協作提示詞（[總控流程](prompts/controller)與各校範例）。 |
| [`assets/`](assets) | 標誌、校區預覽與實機演示素材。 |
| `main` / `dev` / `web` / `ideas` | `main` 存穩定版；**PR 請提至 `dev`**；`web` 發布網頁試玩；[`ideas`](https://github.com/sangcodex/OpenUniGames/tree/ideas/ideas) 放設計與維護筆記。 |

</details>

## 本地執行與建置

<details>
<summary><strong>啟動網頁試玩（無需 Unity）</strong></summary>

[`web/`](web/README.zh.md) 為純靜態匯出，保留 `Build/`、`CampusPacks/`、`StreamingAssets/`、`Flight.jpg` 與 `index.html` 的相對路徑即可。使用支援 WebGL 2 與 WebAssembly 的桌面瀏覽器：

```sh
cd web
python3 -m http.server 8000
```

開啟 <http://localhost:8000/>，或用桌面版 Chrome 直接開啟 [`web/index.html`](web/index.html)。

</details>

<details>
<summary><strong>開啟 Unity 專案、安裝校區包與建置</strong></summary>

- 用 Unity **6000.7.1f1** 開啟 [`unity/`](unity)，從 [`Cover.unity`](unity/Assets/Scenes/Cover.unity) 啟動；編輯器也可直接開啟 [`GdutDxc.unity`](unity/Assets/Scenes/GdutDxc.unity) 或 [`YnuChenggong.unity`](unity/Assets/Scenes/YnuChenggong.unity)。
- 透過編輯器的 **Foldbook** 選單建置。桌面版內建浙工商大三校區；廣工、雲大、華工、廣財、西外與北方工業大學可透過同層 `CampusPacks/` 離線安裝，或設定 `CAMPUS_PACK_URL` 指向相符的 HTTPS 目錄。移除校區包會保留本地足跡、紙印與回信。
- 命令列自檢與 macOS 建置（在 `unity/` 下執行，Windows 請切至 Windows x64 並改用 `Bind.PrintWindows`）：

```sh
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod CampusAudit.Check
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Letter.CheckCommunity -foldprofile "OCCheck$(date +%s)"
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod TandemDriver.CheckLetters -foldprofile "OCCheckDuo$(date +%s)"
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Bind.Print -buildOutput "$PWD/Build/Evening/OrigamiCampus.app"
```

更多打包、Blender 角色母版（[阿箋](unity/Atelier/Models/Student.blend)、[紙貓](unity/Atelier/Models/PaperCats.blend)、[晚風貓](unity/Atelier/Models/EveningCats.blend)）與驗證細節見 [`unity/Atelier/Delivery.md`](unity/Atelier/Delivery.md)。

</details>

## 路線圖

- [x] 16 個校區的風箏社、八頁摺印故事、剪紙風箏與下沙紙蛙連跳
- [x] 十六座可探索紙藝校園（七所大學）、多層室內探索、二十項紙藝互動彩蛋、晚飯回信與下沙四季郵路
- [x] 雙人同屏與區域網路合作（《末班車前》《燈火來信》《摺橋同行》）
- [x] 可插拔校區包與可編輯 Blender 角色/建築母版
- [ ] 發布多平台校區包官方 HTTPS 來源，並更新網頁試玩匯出
- [ ] 擴展雲南大學雙人續章與有校方公開史料及授權的校史館專題
- [ ] 持續接納合規的海內外大學社群 PR

## 常見問題

<details>
<summary><strong>網頁版與 Unity 開發版有什麼區別？</strong></summary>

[線上版](https://sangcodex.github.io/OpenUniGames/)從 [web 分支](https://github.com/sangcodex/OpenUniGames/tree/web)發布，內建 3 個校區，另有 13 個校區包。此分支的 `web/` 靜態匯出仍有 12 個校區包。體驗風箏社、紙蛙或區域網路雙人合作，請使用 [Mac 試玩版](https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1) 或 Unity 專案。

</details>

<details>
<summary><strong>存檔存在哪裡？移除校區包會遺失進度嗎？</strong></summary>

網頁版存在瀏覽器本地資料中（避免無痕視窗或清除快取）；桌面版按校區獨立儲存在本機，移除校區包只會清理資源快取，足跡、紙印與回信均會保留。

</details>

<details>
<summary><strong>可以二次創作、錄影實況或商用嗎？</strong></summary>

本專案採用 **PolyForm Noncommercial 1.0.0** 並附加 **Claude 限制**。非商業性質的遊玩、學習、研究與創作分享在授權範圍內；商業使用須另行取得權利人書面授權；Claude、Anthropic 及代表其行事的個人或系統不得使用本作品。詳見 [`LICENSE`](LICENSE)。

</details>

## 授權、合作與致謝

- **開源授權**：遵循 **PolyForm Noncommercial 1.0.0** 並附加 Claude 限制，全文見 [`LICENSE`](LICENSE)。
- **合作聯繫**：歡迎就大學文化展示、校慶客製、贊助與發行等事宜聯繫 [aixiasang@163.com](mailto:aixiasang@163.com)。
- **致謝**：感謝 [@ZedingZhang](https://github.com/ZedingZhang)（廣東工業大學四校區、雲南大學兩校區、3D 角色體系重構與面部表情／搪膠著色／步態坐姿／DIY 人物匯入管線）、[@Bozheng-Li](https://github.com/Bozheng-Li)（華南理工大學兩校區、廣東財經大學兩校區、六種動態天空、第一人稱環視、六位紙藝同學與四校區二十個紙藝彩蛋）及所有[社群夥伴](https://github.com/sangcodex/OpenUniGames/graphs/contributors)的共創，以及 [`xikhar/papercraft`](https://github.com/xikhar/papercraft) 提供的紙藝靈感。

## 寫在最後

多年以後，我或許已經記不起那門課考了幾分，卻還記得圖書館窗外的晚霞，餐廳裡熟悉的味道，還有畢業那天沒說完的話。

我想把它們摺進一本書裡。等你再翻開這一頁，校門口那隻貓還在，朋友也給你留了座。

<p align="center">
  <img src="unity/Assets/Studio/Resources/Stationery/EveningPostcard.png" width="560" alt="四隻紙貓圍著提燈吃晚飯，身後是湖面與飛翔門"><br>
  <em>遊戲內晚飯明信片 · AI 輔助繪製。餐食、人物與書信均為遊戲創作。</em>
</p>

**讓每一所大學，都有屬於自己的一頁。**

—— 夏桑

<p align="right"><a href="#top">回到頂部 ↑</a></p>
