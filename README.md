<a id="top"></a>

<div align="center">
  <img src="assets/logo.png" width="112" alt="Origami Campus logo">
  <h1>Origami Campus</h1>
  <p><strong>English</strong> · <a href="README.zh.md">简体中文</a> · <a href="README.zh-TW.md">繁體中文</a> · <a href="README.ja.md">日本語</a> · <a href="README.ko.md">한국어</a> · <a href="README.es.md">Español</a></p>
  <p><strong>Fold a university onto paper, then walk into the pop-up book.</strong></p>
  <p>
    <a href="LICENSE"><img src="https://img.shields.io/badge/License-PolyForm%20Noncommercial%201.0.0-173451?style=flat-square" alt="License: PolyForm Noncommercial 1.0.0"></a>
    <img src="https://img.shields.io/badge/Unity-6000.7.1f1-226369?style=flat-square&logo=unity&logoColor=white" alt="Unity 6000.7.1f1">
    <img src="https://img.shields.io/badge/Campuses-7%20Universities%20%C2%B7%2016%20Campuses-AF3326?style=flat-square" alt="7 Universities, 16 Campuses">
    <a href="https://sangcodex.github.io/OpenUniGames/"><img src="https://img.shields.io/badge/WebGL-Play%20Online-BC8936?style=flat-square" alt="Play WebGL Online"></a>
    <a href="https://github.com/sangcodex/OpenUniGames/stargazers"><img src="https://img.shields.io/github/stars/sangcodex/OpenUniGames?style=flat-square&color=864C34" alt="GitHub Stars"></a>
  </p>
  <p>
    <a href="https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1"><strong>Mac playtest · Apple Silicon</strong></a> ·
    <a href="https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/KiteClub.mp4">55s Kite Club video</a> ·
    <a href="https://sangcodex.github.io/OpenUniGames/"><strong>Play in Browser</strong></a> ·
    <a href="https://sangcodex.github.io/OrigamiCampusSite/"><strong>Official Site</strong></a> ·
    <a href="assets/demo/campus-tour.mp4?raw=true"><strong>Watch 30s Tour</strong></a> ·
    <a href="https://www.bilibili.com/video/BV1cTUDzJEkX/">Bilibili</a> ·
    <a href="https://youtu.be/s-3h1FhwT3I">YouTube</a>
  </p>
  <p>
    <a href="#start-here">Start Here</a> ·
    <a href="#gameplay">Gameplay</a> ·
    <a href="#campuses">Campuses</a> ·
    <a href="#content-safety">Content Safety</a> ·
    <a href="#contribute-a-campus">Contribute</a> ·
    <a href="#run-and-build-locally">Build Locally</a> ·
    <a href="#roadmap">Roadmap</a> ·
    <a href="#faq">FAQ</a>
  </p>
  <p>
    <a href="assets/demo/campus-tour.mp4?raw=true"><img src="assets/demo/unfold.gif" width="736" alt="The book opens and the gate, lecture hall, lake and paper trees rise from the page. Select the animation for a tour of five campuses."></a>
  </p>
  <p><em>Evening Letters · Unity development build</em><br>7 universities · 16 campuses · Solo and co-op</p>
</div>

Remember the walk from class to the canteen? Someone called up from the courtyard. You told them to go on ahead. When you reached the gate, they were still waiting.

I started **Origami Campus** as a personal, unofficial open-source project so students, alumni and fellow game enthusiasts can play with those memories and fold their own universities into the book.

> [!CAUTION]
> **Do not submit classified or sensitive department information—prohibited for all universities worldwide (domestic and international alike).** Please respect this boundary and don't ruin the game for everyone; when in doubt, leave it out. [Read more](#content-safety)

## Start here

| What would you like to do? | Where to start |
| --- | --- |
| **Kite Club & One Hop Behind** | [Download for Apple Silicon Mac](https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1). Unzip the whole folder and keep `CampusPacks/` next to the app. Locally signed, without Apple notarization. The game UI is in Chinese. |
| Play in the browser | [Open the WebGL preview](https://sangcodex.github.io/OpenUniGames/). Explore 16 campuses across seven universities. The two new activities are available in the Mac playtest and Unity source. |
| Visit the official site | Browse [Origami Campus Site](https://sangcodex.github.io/OrigamiCampusSite/) for an overview, embedded web play and downloads. |
| See the game in motion | Watch the [30-second tour of five campuses](assets/demo/campus-tour.mp4?raw=true) (silent Unity dev build, 720p, ~8.7 MiB). Bilibili and YouTube links above show the earlier Community Edition. |
| Try the dev build or develop | Open [`unity/`](unity) in Unity **6000.7.1f1** and play [Cover.unity](unity/Assets/Scenes/Cover.unity) for all sixteen campuses and co-op. See [Run and build locally](#run-and-build-locally). In-game UI is in Chinese. |

## Gameplay

### Kite Club

A classmate tore a sheet in half for you on the first day. Eight folds later, you'll find out what happened to the other half.

**Try this first.** In the [Mac playtest](https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1) or the Unity project, choose **探索模式** (Explore) on any campus. Press **0** on foot or click **风筝社** below the map. Press **2**, then **D**. When the stamp dries, press **F** to turn the pattern into a kite. Choose a colour, drag through the white dots and press **Enter** to take it outside.

<p align="center">
  <a href="https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/KiteClub.mp4"><img src="assets/demo/kite-club.gif" width="576" alt="A kite loops around an envelope, a page folds, and the player cuts a kite and leads three paper swallows around the school gate."></a>
</p>

| Page | What to try |
| --- | --- |
| **1 · Catch the mail** | Drag or steer with **WASD**. Close a loop around both letters at sunset. In the rain, leave the cloud outside. Hold **Space** to reel in the line. **R** changes the wind. |
| **2 · Print a letter** | Swipe, click a paper arrow or use **WASD**. Wet stamps move together. Match each one to its outline. **Z** undoes a fold, **H** offers a hint and **[ ]** turn the page. |
| **3 · Cut a kite** | Each cut opens in four places. **C** changes colour, **X** switches tools and **Z** undoes a whole stroke. The same holes show through in flight and in photos. Choose **收起随行风筝** to put it away. |

All three pages are open from the start. **P** pauses the club and **Esc** returns to your walk. Take your kite around a patch of pavement. When the swallows appear, step inside the line and jump. Each campus has its own memory. Outside the club, **P** opens your camera and **Space** takes a photo.

[55-second gameplay video](https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/KiteClub.mp4) · [In-game photo](docs/playtest/kite-club/swifts.png) · [Test notes and input trace](docs/playtest/kite-club.md) · [Playtest issues](https://github.com/sangcodex/OpenUniGames/issues/48)

### One hop behind

Choose **浙江工商大学 → 下沙校区** (Zhejiang Gongshang University, Xiasha). On a new profile, **1 → 1 → Enter** takes you to the crosswalk. Look for the jade frog.

Tap **Space** for the usual jump. Hold through landing to fold a spring under your feet. Aim with **WASD** or the arrow keys and watch the flower mark your landing. Release to launch. Hold again just before touchdown to chain jumps.

Stop after a hop. The little red frog is carrying the other half of a note. At Ink Lake, stand just west of the south end of the wooden bridge and aim north. When a paper lily opens, try reversing direction as you touch it.

<p align="center">
  <a href="https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/OneHopBehind.mp4"><img src="docs/playtest/paper-hop/lotus.png" width="576" alt="Lotus and two folded frogs at the Xiasha gate in a photograph taken with the in-game camera."></a>
</p>

[32-second gameplay video](https://github.com/sangcodex/OpenUniGames/releases/download/kite-club-preview-1/OneHopBehind.mp4) · [Playtest notes](docs/playtest/paper-hop.md)

### Explore: Walk the same path after dark

Choose from **11 playable characters** on your library card: the student **Ajian**, four campus cats (**Orange Post**, **Moss**, **Camellia**, **Inkspot**), and six papercraft classmates (**Lion**, **Stargazer Deer**, **Lotus**, **Postman Fox**, **Shutter Panda**, and **Pilot**). Paper grass folds underfoot and springs back as you pass.

| Zhejiang Gongshang · Jiaogong Road | Yunnan University · Chenggong |
| :---: | :---: |
| ![An orange cat walks down the same tree-lined path by day and after the windows light up](assets/demo/day-night.gif) | ![Inkspot follows Camellia through falling petals beside the north gate on the way to dinner](assets/demo/cats.gif) |
| Press **N** to cycle 6 dynamic skies (Day, Sunset, Blue Hour, Night, Aurora, Dawn) | Press **B** to follow a cat to dinner |

Fifteen campuses offer two dinner choices each. Press **E** when the gold crease aligns with the red seal, close the lunchbox and read who wrote back.

<details>
<summary><strong>Explore controls, paper vehicles and the four-season mail route</strong></summary>

- **Movement & camera**: **WASD** to move, **Shift** to run, **Space** to jump. Right-drag to look around, scroll to zoom, and **V** to cycle orthographic, angled and close 3D views.
- **First person** in exploration mode. Press **C** to look through your character’s eyes on foot or look around freely while riding. Press **C** or **V** to return to the previous view. Press **V** again to cycle cameras. Scroll to zoom, middle-click to reset, and use **[** and **]** or the pause menu to adjust mouse sensitivity.
- **Map, stamps, multi-floor, album & easter eggs**: **M** opens the map and **E** interacts or collects stamps. On visiting campuses, **F** steps through doorways and **P** inside the map opens your stamp album. On multi-floor campuses (SCUT & GDUFE), press **L** or **Page Up / Page Down** to walk stairs between floors, **K** for campus activities, **Q** to read posters or solve trail prompts, and on GDUFE press **O** for the day/night postcard album; 20 interactive papercraft easter eggs are tucked along their landmarks (see [CampusEggs.zh.md](unity/Atelier/CampusEggs.zh.md)).
- **Gear & travel**: **U** swaps gear, **G** switches campuses and **T** chooses travel options—walk, ride a paper sword, parachute, fly on a crane or plane, or sail a paper boat.
- **Four-season mail route**: On the Xiasha departure page, press **L** to fold eleven bridges and collect seasonal stamps on a separate save.

</details>

### Duo: Before the Last Bus

Three people wrote on the back of a graduation photo. Only two appear in it. The third was holding the camera.

Start at the winged gate on Zhejiang Gongshang University's Xiasha campus. Split up to find the letters, trade clues, launch a paper glider and make it to a long-overdue dinner. Across four chapters and eight stops, even your dinner order changes the letter bound for Yunnan University.

<p align="center">
  <img src="assets/demo/glider.gif" width="520" alt="Split-screen co-op. The player on the left steers a paper glider through gold hoops while the player on the right runs to the lakeside pier to catch the letter.">
</p>
<p align="center"><em>One player keeps the glider aloft. The other has to reach the pier in time.</em></p>

**Sharing a keyboard?** Pick *Before the Last Bus* under Duo and press **C** in the lobby. Choose a character on each side, then press **E** and **Enter** to ready up. Both players turn the page after reading a letter.

<details>
<summary><strong>Co-op controls, LAN play and other routes</strong></summary>

| Action | Left · Light | Right · Wind |
| --- | --- | --- |
| Move | `W` `A` `S` `D` | Arrow keys |
| Interact, swap symbols, turn page | `E` | `Enter` |
| Hold tool | `Q` | `/` |
| Start or stop guidance | `F` | `.` (Period) |
| Jump | `Space` | Right `Ctrl` |
| Rotate view | `R` / `T` | `[` / `]` |

Press **V** to change views and **Esc** to pause. At launch, the left player holds **Q** and steers with **A / D**, while the right player presses **Enter** to launch and runs to the lake to catch the letter.

- **LAN co-op**: Needs two clients on the same version. The host presses **H** to open a room and **C** to copy the invite; the guest pastes it and presses **J** to join. Both use `WASD`, `E`, `Q` and `F` on their own keyboard, and the host keeps the chapter bookmark. Share invites only with people you trust.
- **More duo routes**: Xiasha also includes *Lantern Letters* (four fire-and-water chapters) and the LAN bridge route (repair bridges, row a boat and exchange letters).

</details>

### 3D Characters, Photo Mode, Club Studio & DIY Workshop

- **29 full-3D soft-vinyl characters, wildlife & props**: Includes the canonical **Naiwa** family alongside campus wildlife and props, with **7 dynamic facial expressions (`Z`)** and **6 meme emotes (`X`)**.
- **3D Campus Photo Mode (`P`) & 100% local Real-Person Co-Photo (`C`)**: Frame shots with **3D Standee** and **Postcard PiP** layouts, **4 color filters (`F`)**, and **4 corner stamp stickers**; review captures in the in-game local **Photo Album (`L`)** with one-click mounting to the Club Studio wall.
- **Full-3D Club Studio (`J`)**: Decorate your club space with furniture and a **North 3-frame gallery photo wall**, host **LAN co-posing visits** with live **quick-chat speech bubbles** preserved in Photo Mode, and sync custom creations across LAN automatically via `DiyPeerSyncService`.
- **Local DIY 3D Workshop (`K`)**: Import and equip local `.glb` / `.vrm` avatars, accessories, and props directly in-game.

## Campuses

The [Mac playtest](https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1), Unity source and [live browser preview](https://sangcodex.github.io/OpenUniGames/) cover **7 universities and 16 campuses**. The static export in this branch's `web/` directory has 15.

<details>
<summary><strong>Show all 16 campuses and guides</strong></summary>

| University and campus | Delivery | Highlights | Scale and modes | Notes |
| --- | --- | --- | --- | --- |
| Zhejiang Gongshang University · Xiasha | Built-in | Winged gate, glass pyramid, lake, flower clock, library | Explore / Duo / Four-season mail route | Main stage |
| Zhejiang Gongshang University · Jiaogong Road | Built-in | West library, museum, gardens, footbridge and east grounds | Explore | Built-in |
| Zhejiang Gongshang University · Tonglu (Hangzhou College of Commerce) | Built-in | Keming Lake, Youth Square, academic blocks and residences | Explore | Built-in |
| Guangdong University of Technology · University Town | Campus pack | Innovation Avenue, Tuanjie Lake, Cube library, cricket oval | 60 places / 14 interiors / 20 stamps · Explore | [GdutDxc.md](unity/Atelier/GdutDxc.md) |
| Guangdong University of Technology · Longdong | Campus pack | Mango avenue, round plaza, teaching arch, Dongping Lake boardwalk and mallards | 69 places / 17 interiors / 20 stamps · Explore | [GdutLongdong.md](unity/Atelier/GdutLongdong.md) |
| Guangdong University of Technology · Jieyang | Campus pack | North gate view, lakeside book steps, round library, blue running track | 67 places / 19 interiors / 20 stamps · Explore | [GdutJieyang.md](unity/Atelier/GdutJieyang.md) |
| Guangdong University of Technology · Dongfeng Road | Campus pack | Building No. 7, industrial design galleries, kinetic wheel, bougainvillea footbridge | 63 places / 18 interiors / 20 stamps · Explore | [GdutDongfeng.md](unity/Atelier/GdutDongfeng.md) |
| Yunnan University · Chenggong | Campus pack | Longmen steps, Zehu Lake black swans, flower fields, bell tower, observatory | 83 places / 22 interiors / 20 stamps · Explore | [YnuChenggong.md](unity/Atelier/YnuChenggong.md) |
| Yunnan University · Donglu | Campus pack | 95 steps, Huize Hall, Zhigong Hall, bell tower, Ginkgo Avenue squirrels | 71 places / 23 interiors / 20 stamps · Explore | [YnuDonglu.md](unity/Atelier/YnuDonglu.md) |
| South China University of Technology · Guangzhou International | Campus pack | Palm avenue, E3 glass-atrium library, D3 round windows, D1 rooftop garden, Zhihe, covered lake bridge | 63 places / 20 interiors / 78 floors / 20 stamps · Explore | [ScutGzic.md](unity/Atelier/ScutGzic.md) |
| South China University of Technology · University Town | Campus pack | Wenya Square fountain, 8-storey library, concert hall, Renhou Lane, Qin Lake and footbridge | 70 places / 23 interiors / 95 floors / 20 stamps · Explore | [ScutDxc.md](unity/Atelier/ScutDxc.md) |
| Guangdong University of Finance and Economics · Guangzhou | Campus pack | Red wall, clock tower, Qiaoxin Bridge and the tiered library | 50 places / 22 interiors / 96 floors / 20 stamps · Explore | [GdufeGz.md](unity/Atelier/GdufeGz.md) |
| Guangdong University of Finance and Economics · Foshan | Campus pack | East gate, Lian Lake bridges, lakeside library and Tongxin Hall | 50 places / 21 interiors / 71 floors / 20 stamps · Explore | [GdufeFs.md](unity/Atelier/GdufeFs.md) |
| Xi'an International Studies University · Chang'an | Campus pack | Clock tower hall, multilingual library dome, skywalk halls, world globe, cherry & ginkgo, Mingde Lake, Qinling folds | 62 places / 16 interiors / 20 stamps · Explore | [XisuChangan.md](unity/Atelier/XisuChangan.md) |
| Xi'an International Studies University · Yanta | Campus pack | 1952 heritage clock hall, French plane-tree walk, Han College, lotus pond, vintage auditorium, Giant Wild Goose Pagoda skyline | 48 places / 14 interiors / 20 stamps · Explore | [XisuYanta.md](unity/Atelier/XisuYanta.md) |
| North China University of Technology · Shijingshan | Unity campus pack | Ancient pine garden, moon gate and Boyuan Bridge | 80 places / 39 stamps · Explore | [Ncut.md](unity/Atelier/Ncut.md) |

</details>

## Content safety

- **No classified or sensitive department info (prohibited worldwide)**: For every university—both domestic and international—never upload, submit or share classified information, internal records or sensitive department information across code, text, media, models, branches, commit history, Issues, PRs or attachments. We want everyone to keep enjoying this game together—**please keep it safe and don't ruin the game for everyone.**
- **Public sources only**: Use only lawful, publicly shareable material; follow local laws and school policies, and respect privacy, likeness and copyright. **If you are unsure whether something may be made public, do not submit it** or upload originals for review. Maintainers may request changes, decline PRs or remove non-compliant material.
- **Unofficial & artistic project**: Origami Campus is an independent hobby project and does not represent any university. School names identify the settings only, official logos are not used without permission, and stylized paper scenes are unsuitable for surveying or navigation.
- **Universities and rights holders**: If you spot an inaccuracy, unsuitable material or a potential rights issue, email [aixiasang@163.com](mailto:aixiasang@163.com) with the campus, page or scene and requested action (**do not attach sensitive originals**). We will investigate promptly and correct, replace or remove it as needed.

## Contribute a campus

Maintain an entire campus, or start with a cat, stamp, public landmark, bug fix or translation. Contributors from domestic and international universities are welcome.

1. **Follow the safety rule**: Before pushing to your fork, make sure your contribution follows [Content safety](#content-safety).
2. **Branch from `dev`**: Fork the repo, sync the latest `dev` and create a branch such as `campus/your-university` or `fix/topic`.
3. **Keep the papercraft style**: Keep each new campus on its own page with paper base, creases, card thickness and editable models; follow the [production guide](unity/Atelier/Delivery.md) and test locally.
4. **Open a PR against `dev`**: Sync `dev` again and open your PR to **`dev`** with a summary, public sources and test results. Do not push or submit PRs directly to `main`.

<details>
<summary><strong>Repository layout and branches</strong></summary>

| Path / Branch | Purpose |
| --- | --- |
| [`unity/`](unity) | Unity 6000.7.1f1 project and `Atelier/` art and audio pipeline. |
| [`web/`](web) | Static Unity `6000.7.1f1` WebGL export (v0.5.0, core build + 12 on-demand `CampusPacks/`). |
| [`prompts/`](prompts/README.md) | Multi-agent production prompts ([controller workflow](prompts/controller) and school examples). |
| [`assets/`](assets) | Logo, campus renders and gameplay clips. |
| `main` / `dev` / `web` / `ideas` | `main` holds stable builds; **target PRs to `dev`**; `web` deploys GitHub Pages; [`ideas`](https://github.com/sangcodex/OpenUniGames/tree/ideas/ideas) holds design and maintenance notes. |

</details>

## Run and build locally

<details>
<summary><strong>Run the web preview (no Unity required)</strong></summary>

The static [web export](web/README.md) needs no backend or API key. Keep `Build/`, `StreamingAssets/`, `Flight.jpg` and `index.html` together and use a desktop browser with WebGL 2 and WebAssembly:

```sh
cd web
python3 -m http.server 8000
```

Open <http://localhost:8000/>, or open [`web/index.html`](web/index.html) directly in desktop Chrome.

</details>

<details>
<summary><strong>Open Unity, install campus packs and build</strong></summary>

- Open [`unity/`](unity) in Unity **6000.7.1f1** and launch [`Cover.unity`](unity/Assets/Scenes/Cover.unity), or open [`GdutDxc.unity`](unity/Assets/Scenes/GdutDxc.unity) / [`YnuChenggong.unity`](unity/Assets/Scenes/YnuChenggong.unity) directly in the Editor.
- Build from the **Foldbook** menu. Desktop builds include the three Zhejiang Gongshang campuses. Install GDUT, YNU, SCUT, GDUFE, XISU, or NCUT packs offline via a sibling `CampusPacks/` folder or set `CAMPUS_PACK_URL` to a matching HTTPS directory. Removing a pack keeps local trails, stamps and letters.
- Batch checks and macOS build from `unity/` (on Windows switch to Windows x64 and run `Bind.PrintWindows`):

```sh
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod CampusAudit.Check
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Letter.CheckCommunity -foldprofile "OCCheck$(date +%s)"
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod TandemDriver.CheckLetters -foldprofile "OCCheckDuo$(date +%s)"
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Bind.Print -buildOutput "$PWD/Build/Evening/OrigamiCampus.app"
```

See [`unity/Atelier/Delivery.md`](unity/Atelier/Delivery.md) for packaging, Blender masters ([Ajian](unity/Atelier/Models/Student.blend), [PaperCats](unity/Atelier/Models/PaperCats.blend), [EveningCats](unity/Atelier/Models/EveningCats.blend)) and verification details.

</details>

## Roadmap

- [x] Kite Club on all 16 campuses, eight stamp puzzles, cut-paper kites and frog jumps at Xiasha
- [x] Sixteen playable papercraft campuses across seven universities, multi-floor interiors, 20 interactive easter eggs, dinner replies and the Xiasha four-season mail route
- [x] 29 full-3D soft-vinyl models (Naiwa family, wildlife & props), 3D Campus Photo Mode & 100% local Real-Person Co-Photo, Full-3D Club Studio (LAN visits & P2P DIY sync), and local DIY 3D Workshop
- [x] Split-screen and LAN co-op (*Before the Last Bus*, *Lantern Letters*, *Bridge Together*)
- [x] Modular campus packs and editable Blender character/building masters
- [ ] Official HTTPS hosting for multi-platform campus packs and an updated WebGL export
- [ ] Yunnan University co-op continuation and authorized, source-verified campus history galleries
- [ ] Ongoing compliant community PRs from domestic and international universities

## FAQ

<details>
<summary><strong>How does the web preview differ from the Unity dev build?</strong></summary>

The [live site](https://sangcodex.github.io/OpenUniGames/) runs from the [web branch](https://github.com/sangcodex/OpenUniGames/tree/web). It includes three built-in campuses and 13 on-demand packs, including NCUT. The [static export here](web/README.md) still has 12 packs. To play Kite Club, try the Xiasha frogs or use LAN co-op, choose the [Mac playtest](https://github.com/sangcodex/OpenUniGames/releases/tag/kite-club-preview-1) or run the [Unity project](unity).

</details>

<details>
<summary><strong>Where are saves kept? Does removing a campus pack erase progress?</strong></summary>

Web saves live in local browser storage (avoid private windows or clearing site data). Desktop saves are stored locally per campus; uninstalling a pack removes only cached bundle files while preserving trails, stamps and letters.

</details>

<details>
<summary><strong>Can I record videos, make fan works or use this commercially?</strong></summary>

This project uses **PolyForm Noncommercial 1.0.0** plus the **Claude Restriction**. Noncommercial play, study, research and creative sharing are allowed; commercial use requires separate written permission, and Claude, Anthropic and parties acting for them may not use this work. See [`LICENSE`](LICENSE).

</details>

## License, partnerships and credits

- **License**: **PolyForm Noncommercial 1.0.0** with the Claude Restriction. See [`LICENSE`](LICENSE).
- **Partnerships**: Contact [aixiasang@163.com](mailto:aixiasang@163.com) for campus exhibitions, anniversary editions, sponsorship or publishing.
- **Credits**: Thanks to [@ZedingZhang](https://github.com/ZedingZhang) (GDUT 4 campuses, YNU 2 campuses, 3D character cast overhaul, facial expressions, vinyl shading, grounded locomotion & DIY GLB/VRM avatar pipeline), [@Bozheng-Li](https://github.com/Bozheng-Li) (SCUT 2 campuses, GDUFE 2 campuses, 6 dynamic skies, first-person look, 6 paper classmates & 20 campus easter eggs) and all [community contributors](https://github.com/sangcodex/OpenUniGames/graphs/contributors), plus [`xikhar/papercraft`](https://github.com/xikhar/papercraft) for papercraft inspiration.

## A note from the creator

Years from now I might forget what I scored on that exam. I'll still remember the sunset outside the library window, the smell of dinner and the things we never quite said on graduation day.

I wanted to fold those moments into a book. When you open it again, the cat is still by the gate, and a friend has saved you a seat.

<p align="center">
  <img src="unity/Assets/Studio/Resources/Stationery/EveningPostcard.png" width="560" alt="Four paper cats share dinner around a lantern with the lake and winged gate behind them."><br>
  <em>In-game dinner postcard · AI-assisted illustration. The dishes, characters and letters are fictional.</em>
</p>

**A page for every university.**

— Xia Sang

<p align="right"><a href="#top">Back to top ↑</a></p>
