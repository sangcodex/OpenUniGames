# 广东财经大学 · 广州校区

在 Unity 6000.7.1f1 中打开 [GdufeGz 场景](../Assets/Scenes/GdufeGz.unity)，按 Play 即可开始。也可以从封面进入单人探索，在国内高校中选择「广东财经大学 → 广州校区」。Windows 版从与程序同级的 `CampusPacks/` 安装对应校区包，启动参数 `-service gdufe-gz` 可以预选校区。

[地图](../Assets/Campuses/Prints/GdufeGzInk.png)标有 50 个地点，其中 22 栋楼可以进入。沿 74 组双跑楼梯可探索 96 个公共楼层。另有 20 枚[纸印](../Assets/Campuses/Prints/GdufeGzSeals.png)和 8 项校园活动。

## 推荐路线

1. 在南门红墙收下第一枚纸印，沿木棉道走到榴园广场。西边是同德楼的校史馆，东面可以去勤学楼看模拟法庭。
2. 从博学楼往北走进大湾体育公园。站在大台阶旁看钟楼，穿过侨心桥，再到财源瀑布边找一尾会浮起来的纸鲤鱼。纸船埠设在侨心桥东侧。
3. 北区体育综合馆有比赛场和看台。走到图书馆，先在一楼找会展开的立体书，再沿楼梯去八楼的数字学习区。最后去正心广场，两边的产教大楼各有七个开放楼层。

按 **M** 选地点步行前往，靠近门口按 **F** 进出。进楼后按 **L** 选楼层，或按 **Page Up / Page Down** 去相邻楼层。角色会沿楼梯走过去，移动时可接手。按 **E** 收集纸印，在地图中按 **P** 查看纸印簿。按 **T** 选择纸船，按 **G** 换校区，按 **B** 跟着山茶去榴园餐厅赴晚饭约定。

## 活动与线索

按 **K** 查看校园活动，选择一项可先走到海报旁。按 **Q** 读海报并参加，到目标楼层后再按 **Q** 提交记录。完成后可从列表重读小记。

<details>
<summary>查看海报和目的地</summary>

| 活动 | 海报附近 | 目的地 |
| --- | --- | --- |
| 同德楼的旧校牌 | 南校门 | 同德楼 · 校史馆 1F |
| 法槌落下之前 | 榴园广场 | 勤学楼 · 模拟法庭 1F |
| 看台上的加时赛 | 公园篮球场 | 北区体育综合馆 2F |
| 一把算盘的旧账 | 钟楼 | 图书馆 6F |
| 最后一条注释 | 图书馆草坪 | 图书馆 8F |
| 沙盘上的一盏灯 | 正心广场 | 产教大楼 A 座 4F |
| 早餐档最后一笼 | 榴园餐厅 | 荔景餐厅 2F |
| 北区连廊速写 | 侨心桥 | 立德楼 4F |

</details>

## 取材与尺度

参考广东财经大学公开资料，包括[广州校区风光](https://www.gdufe.edu.cn/11014/list.htm)、[校方公告所附示意图](https://yzb.gdufe.edu.cn/2026/1215/c4690a246791/page.htm)、[校园地标](https://news.gdufe.edu.cn/45846)、[大湾体育公园](https://news.gdufe.edu.cn/61202)、[北区体育综合馆](https://news.gdufe.edu.cn/63180)。场景以公开地标外观、通行关系和游玩体验为依据。校内距离经过压缩，部分建筑合并。室内布局、开放楼层、活动、纸船埠和纸印故事均为游戏化设计，宿舍只描绘公共空间。地图不供实地导航。模型、地图和纸印由项目生成，未打包校方原图、原始地图或个人资料。

## 制作与验收

- 服务编号为 `gdufe-gz`，对照[平面图数据](../Assets/Campuses/Resources/GdufeGzPlan.json)、[楼层](../Assets/Campuses/Resources/GdufeGzFloors.json)、[道路与活动](../Assets/Campuses/Resources/GdufeGzWalks.json)和[服务包](../Assets/Community/Resources/Services/Packs-v3/gdufe-gz.json)维护稳定的地点编号。
- 独立探索存档为 `Maps/Explore/gdufe/gdufe-gz/Foldbook.GdufeGz.1.json`。测试卸载或重新安装时，应保留纸印、活动、已到访的楼层与落脚点。彩蛋预制体 `GdufeGzInlays.prefab` 位于 `Assets/Studio/Prefabs/` 并由场景中的 `CampusVisit.inlaysModel` 直接引用，随校区包按需加载。
- 在 `unity/` 下运行以下命令。生成需要 Blender、Shapely 2.1 和 Pillow。可用 `FOLDBOOK_DIECUT` 指向 Blender 可读的依赖目录。生成前保留已有母版，下面的导入命令会更新对应模型。

```sh
blender -b --factory-startup --python-exit-code 1 -P Atelier/make.py -- gdufe_halls gdufe_gardens gdufe_inlays
blender -b --factory-startup --python-exit-code 1 -P Atelier/campus_finish.py -- GdufeGzHalls GdufeGzGardens
python -B -c "import sys; sys.path.insert(0,'Atelier'); from campus_map import atlas; atlas('GdufeGz')"
Unity -batchmode -nographics -projectPath . -quit -executeMethod Press.Import -cuts GdufeGzHalls,GdufeGzGardens,GdufeGzInlays -meshesOnly -replaceCuts
Unity -batchmode -nographics -projectPath . -quit -executeMethod CampusPortraits.Trips
Unity -batchmode -nographics -projectPath . -quit -executeMethod GdufeAudit.Check
```

按[仓库交付手册](Delivery.md)继续执行全校区、存档、双人章节检查及桌面构建。手测时先在图书馆收印、上到顶层、返回室外，完成任一活动，切换校区再回来检查存档。
