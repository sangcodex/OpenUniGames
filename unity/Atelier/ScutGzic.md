# 华南理工大学 · 广州国际校区

South China University of Technology, Guangzhou International Campus · [ScutGzic](../Assets/Scenes/ScutGzic.unity)

![E3 图书馆的外挑砖红格栅、坡地入口与玻璃中庭](../../assets/scut-gzic/e3.jpg)

从南门连成一体的红砖三拱门楼下穿过，沿两排棕榈向北走，先看见 E3 图书馆宽阔外挑的砖红书山和中央玻璃中庭。走进阅览室，在书架之间找一张靠窗的桌子。出门往西，沿智核的错层长窗走到钟楼。天快黑时，廊桥檐下的一排灯会把路引到北岸。

## 在 Unity 里探索

用 Unity 6000.7.1f1 打开 `unity/`，在 Project 窗口双击 `Assets/Scenes/ScutGzic.unity`，按 Play。也可以从 [Cover](../Assets/Scenes/Cover.unity) 进入 **探索模式 → 国内高校 → 华南理工大学 → 广州国际校区 → 选择校区**。桌面版可用 `-service scut-gzic` 预选；首次到访可从程序旁的 `CampusPacks/` 或发布源[安装校区包](Delivery.md)，移除后仍保留足迹、纸印与回信。仓库中的 `web/` 试玩包仍只含浙工商三个校区。

| 路线 | 沿途可以做的事 |
| --- | --- |
| 中轴 · 湖桥 | 从南门步行至 E3 图书馆，按 **F** 进出。经过智核、D3 圆窗和钟楼，在湖上长廊桥按 **E** 收纸印。到南岸纸船埠按 **T** 选纸船，靠岸后收船。 |
| 学院 · 运动场 | 从 D1 向西南走，经过学院楼和球场。去北区 D6 体育馆看看球场，出门就是田径场。 |
| 书院 · 生活区 | 逛铭诚和峻德书院图书室，到 D5 食堂吃一碗热饭，穿过双创中心去东边的木棉树下。 |
| 晚饭约定 | 步行时按 **B** 跟着青苔过长廊桥去 D5 食堂，点一碗鲜虾云吞面或杨枝甘露，盖上饭盒收好回信。 |

按 **M** 展开[地图](../Assets/Campuses/Prints/ScutGzicInk.png)，选中地点步行前往。全图有 63 个地点，20 栋可进入建筑、78 个可探索楼层、8 项校园活动和 20 枚[纸印](../Assets/Campuses/Prints/ScutGzicSeals.png)。在地图里按 **P** 翻阅纸印簿。已到访的地点可以乘纸鹤、纸飞机或御剑回访，屋檐下的最后几步需要步行。

## 走上楼看看

- 在 E3 门前按 **F** 进楼，先看古籍展柜。沿折返楼梯经过二楼新书区，到三楼的阶梯座位，再上四楼从国际特藏旁俯瞰中庭。四楼还有音乐坊，五楼设有研讨空间。
- 按 **L** 展开楼层图，查看楼梯、中庭和桌椅的位置。点选楼层或按对应数字键，角色会沿楼梯前往。**Page Up / Page Down** 选择相邻楼层。也可走到平台，转身自己上楼。
- 按 **K** 打开校园活动，选「圆窗观测计划」。靠近海报按 **Q** 参加，沿路线到 D3，在双圆窗附近找到纸签。也可以去 D1 屋顶花园参加「屋顶种植日志」。现场答错可以重试，完成后能重读小记。

![E3 中庭、古籍展柜、阶梯阅览区和国际特藏](../../assets/scut-gzic/atrium.jpg)

![D3 钟楼和圆窗旁的楼梯、D1 屋顶花园](../../assets/scut-gzic/landmarks.jpg)

![南门海报、智核车棚、北区校巴与音乐坊](../../assets/scut-gzic/street.jpg)

## 方位与创作

楼号、分区和校门参考学校的[校园地图](https://www2.scut.edu.cn/gzic/30317/list.htm)与[校区交通指引](https://www2.scut.edu.cn/gzic/2021/1025/c30320a448333/page.htm)。建筑轮廓和取色参考[校园风光](https://www2.scut.edu.cn/gzic/30322/list.htm)、[校区图书服务](https://www2.scut.edu.cn/gzic/2021/1117/c30957a451555/page.htm)及[图书馆概况](https://www.lib.scut.edu.cn/bggk/list.htm)。相对方位另参考 [© OpenStreetMap contributors](https://www.openstreetmap.org/copyright)。

本页预览取自游戏场景。图书馆分区参考[馆藏分布](https://www.lib.scut.edu.cn/gzfb/list.htm)。游戏按步行节奏缩短路程，合并了部分楼群，简化了湖岸和桥梁。楼层动线、室内布置、校园活动、纸船埠、航行玩法与纸印故事为游戏创作，实际通行请以校方指引为准。校名使用文字标注，资源中未收录校徽、参考照片或地图截图。

## 维护校区

- [校区平面](../Assets/Campuses/Resources/ScutGzicPlan.json)记录道路、桥面、湖岸、入口和纸印。[服务包](../Assets/Community/Resources/Services/Packs-v3/scut-gzic.json)按相同地点 ID 和顺序提供文字。地图与纸印图集保存在 `Assets/Campuses/Prints/`，由场景里的 `CampusVisit` 直接引用。[选校图](../Assets/Studio/Resources/Stationery/Places/ScutGzic.png)取自南门 `SouthGate`，[晚饭约定](../Assets/Community/Resources/SupperZh.json)指向 `D5Dining`。调整湖边小径时，让步道从桥头接入，给两侧的护栏和立柱留出通行空间。
- [高校目录](../Assets/Community/Resources/ServiceCatalogZh.json)中的学校是 `scut`，服务是 `scut-gzic`，维护分支是 `campus/scut`。目录第 4 次修订将华工加入已有的 v3 服务列表。已有自定义目录在读取时合并，玩家的校区进度单独保存在 `Maps/Explore/scut/scut-gzic/Foldbook.ScutGzic.1.json`。
- [建筑](scut_halls.py)、[景观](scut_gardens.py)和[纸印](scut_seals.py)可单独修改。纸印按平面里带有小记的地点顺序排列。可编辑模型和裁片分别位于 `Atelier/Models/ScutGzic*.blend` 与 `Atelier/Exports/ScutGzic*.folio`。
- 南门是一体式红砖三拱门楼，前置中英文校名石。D3 面向湖区的立面以双圆窗翼楼、中央玻璃山墙和独立湖畔钟楼形成主要识别点。入口棕榈与北区木棉单独建模。更改 `Palm_`、`RainGallery` 等部件名时，同步检查 [CampusCamera.BindPaper](../Assets/Campuses/CampusCamera.cs) 的镜头碰撞范围。
- [楼层](../Assets/Campuses/Resources/ScutGzicFloors.json)和[街道](../Assets/Campuses/Resources/ScutGzicStreets.json)由模型脚本一同导出。调整家具、楼梯和展牌后一起更新，保持楼层图、碰撞和寻路一致。

### 重新生成

以下命令从 `unity/` 运行。模型使用 Blender 5.3.1。为 Blender 内置的 Python 安装 Shapely 2.1 或更高版本，可用 `FOLDBOOK_DIECUT` 指向安装目录。地图与纸印使用 Python 3.10+ 和 Pillow。

```sh
blender -b --factory-startup --python-exit-code 1 -P Atelier/make.py -- scut_halls scut_gardens
blender -b --factory-startup --python-exit-code 1 -P Atelier/campus_finish.py -- ScutGzicHalls ScutGzicGardens
python -c "import sys; sys.path.insert(0, 'Atelier'); from campus_map import atlas; atlas('ScutGzic')"
```

更新裁片后，关闭正在使用此工程的编辑器，用已激活的 Unity 更新网格和预制体。场景丢失时可从 `Foldbook/Recovery/Bind missing visiting campuses` 恢复。

```sh
Unity -batchmode -nographics -projectPath . -executeMethod Press.Import -cuts ScutGzicHalls,ScutGzicGardens -meshesOnly -replaceCuts -quit
Unity -batchmode -nographics -projectPath . -executeMethod CampusPortraits.Trips -quit
```

### 验证

在编辑器的非播放状态运行 `Foldbook/Verify/Visiting campuses`，检查场景引用、牌匾、地图选点、步行、室内通道、飞行回访和码头上下船。也可以关闭工程后运行以下命令。第二条模拟旧目录升级及存档隔离，第三条检查每层路线、楼梯与活动存档，每次使用未用过的、以 `OCCheck` 开头的字母数字组合。

```sh
Unity -batchmode -nographics -projectPath . -executeMethod CampusAudit.Check -quit
Unity -batchmode -nographics -projectPath . -executeMethod Letter.CheckCommunity -foldprofile OCCheckScut01 -quit
Unity -batchmode -nographics -projectPath . -executeMethod ScutAudit.Check -foldprofile OCCheckScutFloors01 -quit
Unity -batchmode -nographics -projectPath . -executeMethod TandemDriver.CheckLetters -foldprofile OCCheckScutDuo01 -quit
```

手动检查时，从高校目录进入华工，确认初始视角能看清校名。收下南门纸印，进出图书馆，经智核走过廊桥。按 **N** 切到夜晚，查看桥灯和两侧栏杆。到纸船埠下水、靠岸，按 **G** 切换到下沙，重返华工后核对落脚点、地图足迹和纸印记录。
