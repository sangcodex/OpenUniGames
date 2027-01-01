<a id="top"></a>

<div align="center">
  <img src="assets/logo.png" width="112" alt="折り紙キャンパス ロゴ">
  <h1>折り紙キャンパス · Origami Campus</h1>
  <p><a href="README.md">English</a> · <a href="README.zh.md">简体中文</a> · <a href="README.zh-TW.md">繁體中文</a> · <strong>日本語</strong> · <a href="README.ko.md">한국어</a> · <a href="README.es.md">Español</a></p>
  <p><strong>大学を紙に折り、飛び出す絵本の中へ歩いていこう。</strong></p>
  <p>
    <a href="LICENSE"><img src="https://img.shields.io/badge/License-PolyForm%20Noncommercial%201.0.0-173451?style=flat-square" alt="ライセンス: PolyForm Noncommercial 1.0.0"></a>
    <img src="https://img.shields.io/badge/Unity-6000.7.1f1-226369?style=flat-square&logo=unity&logoColor=white" alt="Unity 6000.7.1f1">
    <img src="https://img.shields.io/badge/Campuses-7%20Universities%20%C2%B7%2016%20Campuses-AF3326?style=flat-square" alt="7 大学・16 キャンパス">
    <a href="https://sangcodex.github.io/OpenUniGames/"><img src="https://img.shields.io/badge/WebGL-Play%20Online-BC8936?style=flat-square" alt="ブラウザで遊ぶ"></a>
    <a href="https://github.com/sangcodex/OpenUniGames/stargazers"><img src="https://img.shields.io/github/stars/sangcodex/OpenUniGames?style=flat-square&color=864C34" alt="GitHub Stars"></a>
  </p>
  <p>
    <a href="https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1"><strong>Mac 体験版 · Apple Silicon</strong></a> ·
    <a href="https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/KiteClub.mp4">凧あげのプレイ映像 · 55 秒</a> ·
    <a href="https://sangcodex.github.io/OpenUniGames/"><strong>ブラウザで遊ぶ</strong></a> ·
    <a href="https://sangcodex.github.io/OrigamiCampusSite/"><strong>公式サイト</strong></a> ·
    <a href="assets/demo/campus-tour.mp4?raw=true"><strong>30 秒実機動画</strong></a> ·
    <a href="https://www.bilibili.com/video/BV1cTUDzJEkX/">Bilibili</a> ·
    <a href="https://youtu.be/s-3h1FhwT3I">YouTube</a>
  </p>
  <p>
    <a href="#はじめ方">はじめ方</a> ·
    <a href="#遊び方">遊び方</a> ·
    <a href="#収録キャンパス">収録キャンパス</a> ·
    <a href="#安全ガイドライン">安全ガイドライン</a> ·
    <a href="#キャンパス制作に参加する">参加する</a> ·
    <a href="#ローカル実行とビルド">ローカル実行</a> ·
    <a href="#ロードマップ">ロードマップ</a> ·
    <a href="#よくある質問">FAQ</a>
  </p>
  <p>
    <a href="assets/demo/campus-tour.mp4?raw=true"><img src="assets/demo/unfold.gif" width="736" alt="本が開き、正門や講義棟、湖、紙の木々が折り目に沿って立ち上がる。クリックすると5キャンパスの実機動画を再生"></a>
  </p>
  <p><em>夕風の手紙（Evening Letters） · Unity 開発ビルド</em><br>7 大学 · 16 キャンパス · ソロ探索＆2人協力プレイ</p>
</div>

教室から食堂へ向かうあの道を、覚えていますか？チャイムが鳴ると中庭から呼ぶ声がして、「先に行ってて」と答えたのに、正門に着くと友達はまだ待っていた——。

**折り紙キャンパス（Origami Campus）** は、個人の趣味から始めた非公式のオープンソースゲームです。そんな何気ない大学の思い出を飛び出す絵本に折り込み、学生や卒業生、ゲーム好きの仲間たちと一緒に遊び、自分の母校もページに加えていけるように作っています。

> [!CAUTION]
> **機密情報やセンシティブな学部・学科情報の投稿は、国内外の大学を問わず全面禁止です。** みんなで楽しく遊び続けられるよう、安全ラインを守ってください。公開してよいか迷う内容は投稿しないでください。[詳しく見る](#安全ガイドライン)

## はじめ方

| やりたいこと | ここからスタート |
| --- | --- |
| **凧あげと折り紙のカエル** | [Apple Silicon Mac 体験版をダウンロード](https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1)。フォルダ全体を展開し、アプリの隣に `CampusPacks/` を置いてください。ローカル署名済みで Apple の公証は受けていません。ゲーム内の表記は簡体字中国語です。 |
| ブラウザで遊ぶ | [Web 版を開く](https://sangcodex.github.io/OpenUniGames/)。7 大学の 16 キャンパスを探索できます。新しい二つの遊びは Mac 体験版と Unity プロジェクトに収録しています。 |
| 公式サイトを見る | [折り紙キャンパス公式サイト](https://sangcodex.github.io/OrigamiCampusSite/)で概要、埋め込み試遊、ダウンロード情報を確認できます。 |
| 実機映像を見る | [5 キャンパスの 30 秒動画](assets/demo/campus-tour.mp4?raw=true)（Unity 開発ビルドの無音実機クリップ、720p、約 8.7 MiB）。上の Bilibili / YouTube 動画は初期コミュニティ版の映像です。 |
| 開発版を遊ぶ・開発する | Unity **6000.7.1f1** で [`unity/`](unity) を開き、[`Cover.unity`](unity/Assets/Scenes/Cover.unity) を実行してください。16 キャンパスと 2 人協力プレイに対応しています（ゲーム内 UI は中国語）。手順は[ローカル実行とビルド](#ローカル実行とビルド)へ。 |

## 遊び方

### 凧あげと折り紙のカエル

探索中に歩いているときに **0** を押します。**1** で手紙を囲み、**2** で紙を折ってスタンプを写し、**3** で凧の模様を切り抜けます。最初の紙を右に折り、スタンプが乾いたら **F**、続いて **Enter** で凧を持ち帰ります。一周してツバメが現れたら、輪の中で跳んでみてください。

下沙キャンパスでは着地までスペースキーを押し続け、方向キーで狙いを定めてから離すとカエルが跳びます。少し待つと赤いカエルが返事を届けます。

[凧あげの映像 · 55 秒](https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/KiteClub.mp4) · [カエルの映像 · 32 秒](https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/OneHopBehind.mp4) · [テストに参加](https://github.com/sangcodex/OpenUniGames/issues/48)

### 探索モード：昼から灯りのともる夜へ、同じ道を歩く

図書カードで **11 人のプレイアブルキャラクター**から相棒を選べます。学生**阿箋（Ajian）**と 4 匹の紙猫（**橘郵・青苔・山茶・墨点**）に加え、獅子舞・星見鹿・蓮葉・郵便狐・カメラパンダ・飛行パイロットの 6 人の紙細工の同級生が登場します。草むらを歩くと、紙の葉が足元で折れてふわりと戻ります。

| 浙江工商大学 · 教工路 | 雲南大学 · 呈貢 |
| :---: | :---: |
| ![橘郵が昼から窓に灯りがともる夜の並木道を歩く](assets/demo/day-night.gif) | ![墨点が山茶の後を追い、散る花びらの中を北門から夕食へ向かう](assets/demo/cats.gif) |
| **N** キーで 6 種の空テーマ（昼・夕焼け・ブルーアワー・夜・オーロラ・朝焼け）を切替 | **B** キーで猫について夕食へ |

15 キャンパスでそれぞれ 2 種類の夕食を選べます。金の折り目が赤い印に重なった瞬間に **E** キーで弁当箱を閉じ、誰から返事が届くのか確かめてみてください。

<details>
<summary><strong>探索操作・紙の乗り物・四季の郵路</strong></summary>

- **移動とカメラ**：**WASD** で移動、**Shift** で走る、**Space** でジャンプ。右ドラッグで視点回転、ホイールでズーム、**V** で平行投影・斜め見下ろし・近接 3D 視点を切り替え。**C** で一人称視点／乗物フリールック、**[**・**]** でマウス感度を調整。
- **地図・スタンプ・多層キャンパス・仕掛け**：**M** で地図を開き、**E** で調べる・スタンプ収集。訪問キャンパスでは **F** で屋内に出入りでき、地図画面で **P** を押すとスタンプ帳が開きます。華南理工大学・広東財経大学の多層建築では **L** または **Page Up / Page Down** で階段移動、**K** でキャンパス活動、**Q** でポスター閲覧と参加ができ、20 個の紙細工イースターエッグも隠れています（[CampusEggs.zh.md](unity/Atelier/CampusEggs.zh.md)）。
- **装備と移動手段**：**U** で装備変更、**G** でキャンパス切り替え、**T** で移動方法を選択（徒歩、紙の剣、パラシュート、折り鶴、紙飛行機、紙の小舟）。
- **四季の郵路**：下沙の出発ページで **L** を押すと、11 の橋を折り、季節の切手を集める専用セーブの旅が始まります。

</details>

### 2人協力モード：終バス前に（Before the Last Bus）

卒業写真の裏には 3 人分のメッセージ。でも写っているのは 2 人だけ。もう 1 人は、カメラの後ろに立っていました。

浙江工商大学・下沙キャンパスの飛翔門から出発し、二手に分かれて手紙を探し、合図を交わし、紙飛行機を飛ばして遅れた夕食へ急ぎます。全 4 章・8 ステージの旅で、最後に選んだ料理が雲南大学へ届く手紙の内容まで変えていきます。

<p align="center">
  <img src="assets/demo/glider.gif" width="520" alt="画面分割の2人協力プレイ。左のプレイヤーが紙飛行機を金の輪へ導き、右のプレイヤーが湖畔の桟橋へ走って手紙を受け取る">
</p>
<p align="center"><em>左は風を送って輪をくぐり、右は時間までに湖畔の桟橋へ。</em></p>

**1 台のキーボードを分け合う場合**は、2 人モードで《末班车前（Before the Last Bus）》を選び、ロビーで **C** を押します。左右それぞれキャラクターを選び、**E** と **Enter** で準備完了。手紙を読んだら 2 人でページをめくります。

<details>
<summary><strong>2人協力操作・LAN 通信・その他のルート</strong></summary>

| 操作 | 左側 · 尋光（Light） | 右側 · 折風（Wind） |
| --- | --- | --- |
| 移動 | `W` `A` `S` `D` | 矢印キー |
| 調べる・記号切替・ページめくり | `E` | `Enter` |
| 道具を使う | `Q` 長押し | `/` 長押し |
| 案内の開始・停止 | `F` | `.`（ピリオド） |
| ジャンプ | `Space` | 右 `Ctrl` |
| カメラ回転 | `R` / `T` | `[` / `]` |

**V** で視点切り替え、**Esc** で一時停止。紙飛行機を飛ばす場面では、左側が **Q** を押しながら **A / D** で操縦し、右側が **Enter** で発射して湖畔へ受け取りに向かいます。

- **LAN 協力プレイ**：同じバージョンのクライアントが 2 つ必要です。ホストが **H** で部屋を作り **C** で招待をコピー、相手が貼り付けて **J** で参加します。各自の `WASD`・`E`・`Q`・`F` で操作し、ホストが進行を保存します。招待は信頼できる相手のみに共有してください。
- **その他の 2 人ルート**：下沙では火と水を操る全 4 章の《灯火来信（Lantern Letters）》や、橋を直し舟を漕いで手紙をやり取りする LAN ルート《折桥同行》も遊べます。

</details>

## 収録キャンパス

Mac 体験版、Unity プロジェクト、公開中の Web 版には **7 大学・16 キャンパス** を収録しています。

<details>
<summary><strong>全 16 キャンパスとガイドを見る</strong></summary>

| 大学・キャンパス | 収録形態 | 見どころ | 規模・モード | ガイド |
| --- | --- | --- | --- | --- |
| 浙江工商大学 · 下沙 | 同梱 | 飛翔門、ガラスピラミッド、鏡湖、花時計、図書館 | 探索 / 2人協力 / 四季の郵路 | メイン舞台 |
| 浙江工商大学 · 教工路 | 同梱 | 西区図書館、博物館、庭園、歩道橋と東区 | 探索 | 同梱 |
| 浙江工商大学 · 桐廬（杭州商学院） | 同梱 | 可名湖、青春広場、講義棟群と学生寮 | 探索 | 同梱 |
| 広東工業大学 · 大学城 | キャンパスパック | 創新大道、団結湖、「工大魔方」図書館、クリケット場 | 60 地点 / 14 屋内 / 20 紙印 · 探索 | [GdutDxc.md](unity/Atelier/GdutDxc.md) |
| 広東工業大学 · 龍洞 | キャンパスパック | マンゴー並木、円形広場、講義棟アーチ、洞平湖遊歩道とマガモ | 69 地点 / 17 屋内 / 20 紙印 · 探索 | [GdutLongdong.md](unity/Atelier/GdutLongdong.md) |
| 広東工業大学 · 掲陽 | キャンパスパック | 北門からの眺望、湖畔の書階、円形図書館、青い陸上トラック | 67 地点 / 19 屋内 / 20 紙印 · 探索 | [GdutJieyang.md](unity/Atelier/GdutJieyang.md) |
| 広東工業大学 · 東風路 | キャンパスパック | 7 号館、工業デザイン展示館と紙風車、ブーゲンビリアの歩道橋 | 63 地点 / 18 屋内 / 20 紙印 · 探索 | [GdutDongfeng.md](unity/Atelier/GdutDongfeng.md) |
| 雲南大学 · 呈貢 | キャンパスパック | 龍門道、沢湖のコクチョウ、雲山花畑、鐘楼、天文台 | 83 地点 / 22 屋内 / 20 紙印 · 探索 | [YnuChenggong.md](unity/Atelier/YnuChenggong.md) |
| 雲南大学 · 東陸 | キャンパスパック | 九五階段、会沢院、至公堂、鐘楼、イチョウ並木の紙リス | 71 地点 / 23 屋内 / 20 紙印 · 探索 | [YnuDonglu.md](unity/Atelier/YnuDonglu.md) |
| 華南理工大学 · 広州国際 | キャンパスパック | ヤシ並木、E3 吹き抜け図書館、D3 円窓、D1 屋上庭園、智核、回廊橋 | 63 地点 / 20 屋内 / 78 階層 / 20 紙印 · 探索 | [ScutGzic.md](unity/Atelier/ScutGzic.md) |
| 華南理工大学 · 大学城 | キャンパスパック | 文雅広場の噴水、8 階建て図書館、音楽ホール、仁厚里、琴湖と歩道橋 | 70 地点 / 23 屋内 / 95 階層 / 20 紙印 · 探索 | [ScutDxc.md](unity/Atelier/ScutDxc.md) |
| 広東財経大学 · 広州 | キャンパスパック | 南門の赤い壁、時計塔、僑心橋、段層図書館、正心広場 | 50 地点 / 22 屋内 / 96 階層 / 20 紙印 · 探索 | [GdufeGz.md](unity/Atelier/GdufeGz.md) |
| 広東財経大学 · 仏山 | キャンパスパック | 東門の白いアーチ、漣湖の二橋、湖畔図書館、同心楼、有為書院 | 50 地点 / 21 屋内 / 71 階層 / 20 紙印 · 探索 | [GdufeFs.md](unity/Atelier/GdufeFs.md) |
| 西安外国語大学 · 長安 | キャンパスパック | 時計塔本館、多言語図書館ドーム、連絡回廊、地球儀彫刻、桜林と銀杏並木、明徳湖と終南山 | 62 地点 / 16 屋内 / 20 紙印 · 探索 | [XisuChangan.md](unity/Atelier/XisuChangan.md) |
| 西安外国語大学 · 雁塔 | キャンパスパック | 1952年歴史講義棟時計塔、プラタナス並木、漢学院、蓮池、旧講堂と大雁塔の遠景 | 48 地点 / 14 屋内 / 20 紙印 · 探索 | [XisuYanta.md](unity/Atelier/XisuYanta.md) |
| 北方工業大学 · 石景山 | キャンパスパック | 古松園、毓秀園の月洞門、博遠橋 | 80 地点 / 39 紙印 · 探索 | [Ncut.md](unity/Atelier/Ncut.md) |

</details>

## 安全ガイドライン

- **機密・センシティブな学部情報の全面禁止（国内外共通）**：国内外のどの大学であっても、機密情報、内部資料、センシティブな学部・学科・研究施設に関する情報の投稿は一切禁止です（コード、文章、画像、動画、モデル、ブランチ、コミット履歴、Issue、PR、添付ファイルすべてが対象）。みんなが楽しく遊び続けられるよう、**安全ラインを守り、ゲームが続けられなくなるような投稿はしないでください。**
- **公開可能な素材のみを使用**：合法的に公開できる素材のみを使い、各地域の法令・学内規程およびプライバシー・肖像権・著作権を尊重してください。**公開してよいか判断に迷う場合は投稿せず**、確認目的での原本アップロードも行わないでください。違反が確認された場合、メンテナーは修正依頼・マージ拒否・削除を行うことがあります。
- **非公式・アート表現の明記**：本作は個人による非公式の趣味プロジェクトであり、いかなる大学・機関も代表しません。大学名は舞台の識別にのみ使用し、無断での校章利用は行いません。紙細工風にデフォルメされた景観のため、測量やナビゲーション用途には適しません。
- **大学・権利者様からのご連絡**：事実と異なる記述、公開に不適切な内容、権利侵害の懸念がある場合は [aixiasang@163.com](mailto:aixiasang@163.com) までご連絡ください。対象キャンパス、該当ページまたはゲーム内シーン、ご希望の対応をお知らせください（**機密・センシティブな原本は添付しないでください**）。速やかに確認のうえ、修正・差し替え・削除等の対応を行います。

## キャンパス制作に参加する

キャンパス丸ごとの制作はもちろん、紙猫 1 匹、スタンプ 1 枚、公開ランドマーク、不具合修正、翻訳からの参加も大歓迎です。国内外の大学・クリエイターの参加をお待ちしています。

1. **安全ガイドラインを確認**：自分の Fork へプッシュする前に、内容が上記の[安全ガイドライン](#安全ガイドライン)を満たしていることを確認してください。
2. **`dev` からブランチを作成**：リポジトリを Fork し、最新の `dev` と同期してから `campus/your-university` や `fix/topic` のようなブランチを作成します。
3. **紙細工のスタイルを統一**：新しいキャンパスは独立したページとして作り、紙地・折り目・厚み・編集可能なモデルを保ち、[制作ガイド](unity/Atelier/Delivery.md)に沿ってローカルで検証します。
4. **`dev` へ PR を作成**：提出前にもう一度 `dev` と同期し、変更点・公開出典・テスト結果を添えて **`dev`** 宛てに PR を送ってください。`main` への直接プッシュや PR は行わないでください。

<details>
<summary><strong>リポジトリ構成とブランチ運用</strong></summary>

| パス / ブランチ | 内容 |
| --- | --- |
| [`unity/`](unity) | Unity 6000.7.1f1 プロジェクトおよび `Atelier/` 美術・音楽制作パイプライン。 |
| [`web/`](web) | v0.5.0 Unity `6000.7.1f1` 静的 WebGL 出力（コア + 12 オンデマンド `CampusPacks/`）。 |
| [`prompts/`](prompts/README.md) | マルチエージェント制作プロンプト（[全体進行](prompts/controller)と各校サンプル）。 |
| [`assets/`](assets) | ロゴ、キャンパス画像、実機デモ素材。 |
| `main` / `dev` / `web` / `ideas` | `main` は安定版、**PR はすべて `dev` へ**、`web` は GitHub Pages 公開用、[`ideas`](https://github.com/sangcodex/OpenUniGames/tree/ideas/ideas) は設計・保守メモ。 |

</details>

## ローカル実行とビルド

<details>
<summary><strong>ブラウザ版を起動する（Unity 不要）</strong></summary>

[`web/`](web/README.md) はバックエンド不要の静的サイトです。`Build/`、`CampusPacks/`、`StreamingAssets/`、`Flight.jpg`、`index.html` の配置を保ったまま、WebGL 2 と WebAssembly 対応のデスクトップブラウザで開いてください：

```sh
cd web
python3 -m http.server 8000
```

<http://localhost:8000/> を開きます（デスクトップ版 Chrome なら [`web/index.html`](web/index.html) を直接開くこともできます）。

</details>

<details>
<summary><strong>Unity プロジェクト起動・キャンパスパック導入・ビルド</strong></summary>

- Unity **6000.7.1f1** で [`unity/`](unity) を開き、[`Cover.unity`](unity/Assets/Scenes/Cover.unity) から再生します。エディタ上では [`GdutDxc.unity`](unity/Assets/Scenes/GdutDxc.unity) や [`YnuChenggong.unity`](unity/Assets/Scenes/YnuChenggong.unity) を直接開くこともできます。
- ビルドはエディタの **Foldbook** メニューから実行します。デスクトップ版には浙江工商大学の 3 キャンパスが同梱されます。広東工業大学・雲南大学・華南理工大学・広東財経大学・西安外国語大学・北方工業大学をオフライン導入する場合は一致する `CampusPacks/` をアプリと同じ階層に置くか、`CAMPUS_PACK_URL` に HTTPS ディレクトリを指定してください。パックを削除しても足跡・スタンプ・手紙は残ります。
- `unity/` でのバッチチェックおよび macOS ビルド例（Windows の場合は Windows x64 に切り替えて `Bind.PrintWindows` を使用）：

```sh
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod CampusAudit.Check
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Letter.CheckCommunity -foldprofile "OCCheck$(date +%s)"
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod TandemDriver.CheckLetters -foldprofile "OCCheckDuo$(date +%s)"
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Bind.Print -buildOutput "$PWD/Build/Evening/OrigamiCampus.app"
```

パッケージング、Blender マスターデータ（[Ajian](unity/Atelier/Models/Student.blend)、[PaperCats](unity/Atelier/Models/PaperCats.blend)、[EveningCats](unity/Atelier/Models/EveningCats.blend)）、検証手順の詳細は [`unity/Atelier/Delivery.md`](unity/Atelier/Delivery.md) を参照してください。

</details>

## ロードマップ

- [x] 16 キャンパスでの凧あげ、8 枚の手紙、切り紙の凧、下沙でのカエルの連続ジャンプ
- [x] 7 大学・16 の探索可能な紙細工キャンパス、多層屋内探索、20 の紙細工仕掛け、夕食の返事、下沙・四季の郵路
- [x] 画面分割＆LAN 2人協力プレイ（《末班车前》《灯火来信》《折桥同行》）
- [x] 着脱可能なキャンパスパックと編集可能な Blender キャラクター／建物マスター
- [ ] マルチプラットフォーム向け公式 HTTPS 配信と WebGL 試遊版のアップデート
- [ ] 雲南大学の 2 人協力続編および公開史料・許諾に基づく校史館コンテンツ
- [ ] ガイドラインに準拠した国内外大学からのコミュニティ PR の継続受け入れ

## よくある質問

<details>
<summary><strong>ブラウザ版と Unity 開発版の違いは何ですか？</strong></summary>

[公開中の Web 版](https://sangcodex.github.io/OpenUniGames/) は [web ブランチ](https://github.com/sangcodex/OpenUniGames/tree/web) から配信され、3 キャンパスと追加パック 13 個を収録しています。このブランチの `web/` 内の静的ファイルでは追加パックは 12 個です。凧あげ、カエル、LAN 協力プレイは [Mac 体験版](https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1) または Unity プロジェクトで遊べます。

</details>

<details>
<summary><strong>セーブデータはどこに保存されますか？パックを消すと消えますか？</strong></summary>

ブラウザ版はローカルストレージに保存されます（シークレットウィンドウやサイトデータ消去にご注意ください）。デスクトップ版はキャンパスごとにローカル保存され、キャンパスパックをアンインストールしてもキャッシュのみ削除され、足跡・スタンプ・手紙は保持されます。

</details>

<details>
<summary><strong>実況配信、二次創作、商用利用はできますか？</strong></summary>

本作は **PolyForm Noncommercial 1.0.0** に **Claude 制限** を加えたライセンスです。非商用でのプレイ、学習、研究、創作・共有は許可されます。商用利用には権利者からの別途書面許諾が必要です。また Claude、Anthropic およびその代理となる個人・システムは本作を利用できません。詳細は [`LICENSE`](LICENSE) をご覧ください。

</details>

## ライセンス・提携・謝辞

- **ライセンス**：**PolyForm Noncommercial 1.0.0** + Claude 制限。全文は [`LICENSE`](LICENSE)。
- **提携・お問い合わせ**：大学文化展示、創立記念エディション、スポンサー、パブリッシング等のご相談は [aixiasang@163.com](mailto:aixiasang@163.com) まで。
- **謝辞**：[@ZedingZhang](https://github.com/ZedingZhang)（広東工業大学 4 キャンパス・雲南大学 2 キャンパス・3D キャラクター刷新／表情・ビニル表現・接地歩行・DIY GLB/VRM 導入基盤）、[@Bozheng-Li](https://github.com/Bozheng-Li)（華南理工大学 2 キャンパス・広東財経大学 2 キャンパス・6 種の空テーマ・一人称視点・6 人の紙細工同級生・20 のイースターエッグ）をはじめとする[コミュニティの皆さま](https://github.com/sangcodex/OpenUniGames/graphs/contributors)、および紙細工表現の着想を与えてくれた [`xikhar/papercraft`](https://github.com/xikhar/papercraft) に感謝します。

## 作者より

何年か経てば、あの試験で何点を取ったかは忘れてしまうかもしれません。それでも、図書館の窓の外の夕焼けや、食堂の懐かしい匂い、卒業の日に言いそびれた言葉だけはきっと覚えています。

そんな瞬間を 1 冊の本に折りたかったのです。もう一度ページを開いたとき、正門のあの猫はまだそこにいて、友達が席を取って待っていてくれるように。

<p align="center">
  <img src="unity/Assets/Studio/Resources/Stationery/EveningPostcard.png" width="560" alt="ランタンを囲んで夕食を楽しむ4匹の紙猫。奥には湖と飛翔門が見える"><br>
  <em>ゲーム内の夕食ポストカード · AI 補助イラスト。料理・キャラクター・手紙はすべて創作です。</em>
</p>

**すべての大学に、自分のページを。**

—— Xia Sang（夏桑）

<p align="right"><a href="#top">トップへ戻る ↑</a></p>
