# 广东财经大学 · 佛山校区

在 Unity 6000.7.1f1 中打开 [GdufeFs 场景](../Assets/Scenes/GdufeFs.unity)，按 Play 即可开始。也可以从封面进入单人探索，在国内高校中选择「广东财经大学 → 佛山校区」。Windows 版从与程序同级的 `CampusPacks/` 安装对应校区包，启动参数 `-service gdufe-fs` 可以预选校区。

[地图](../Assets/Campuses/Prints/GdufeFsInk.png)标有 50 个地点，其中 21 栋楼可以进入。沿 50 组双跑楼梯可探索 71 个公共楼层。另有 20 枚[纸印](../Assets/Campuses/Prints/GdufeFsSeals.png)和 8 项校园活动。

## 推荐路线

1. 穿过东门的白拱门，在东门广场读第一块海报。沿涟湖东桥走上书岛，在图书馆找会展开的立体书，登上五楼去默识廊。
2. 从图书馆往西南走，经过观书台到纸船埠，靠近水岸找纸翠鸟。从涟湖西桥去励学楼，再沿沁湖绿道走到同心楼。二楼连廊通向两翼。
3. 由心形花园前往西门，经过田径场、快递站，两处有为书院分别在 9 栋和 22 栋。第三饭堂的楼上还有一场毕业聚餐。

按 **M** 选地点步行前往，靠近门口按 **F** 进出。进楼后按 **L** 选楼层，或按 **Page Up / Page Down** 去相邻楼层。角色会沿楼梯走过去，移动时可接手。按 **E** 收集纸印，在地图中按 **P** 查看纸印簿。按 **T** 选择纸船，按 **G** 换校区，按 **B** 跟着墨点去第三饭堂赴晚饭约定。

## 活动与线索

按 **K** 查看校园活动，选择一项可先走到海报旁。按 **Q** 读海报并参加，到目标楼层后再按 **Q** 提交记录。完成后可从列表重读小记。

<details>
<summary>查看海报和目的地</summary>

| 活动 | 海报附近 | 目的地 |
| --- | --- | --- |
| 白拱下的借阅证 | 东门广场 | 佛山校区图书馆 2F |
| 西江边的旧码头 | 图书馆广场 | 佛山校区图书馆 3F |
| 默识廊的灯 | 图书馆前草坪 | 佛山校区图书馆 5F |
| 镜头里的双翼 | 沁湖绿道 | 同心楼 3F |
| 二教的旁听席 | 一教路口 | 笃行楼 · 二教 2F |
| 心形花园的邀请 | 心形花园 | 有为书院 · 9 栋 2F |
| 一教的展示板 | 西门 | 励学楼 · 一教 4F |
| 靠窗多留一个座 | 涟湖纸船埠 | 第三饭堂 3F |

</details>

## 取材与尺度

参考广东财经大学公开资料，包括[佛山校区风光](https://www.gdufe.edu.cn/11015/list.htm)、[广东财经大学佛山校区](https://ss.gdufe.edu.cn/main.htm)、[广东财经大学图书馆](https://lib.gdufe.edu.cn/)。场景以公开地标外观、通行关系和游玩体验为依据。校内距离经过压缩，部分建筑合并。室内布局、开放楼层、活动、纸船埠和纸印故事均为游戏化设计，宿舍只描绘公共空间。地图不供实地导航。模型、地图和纸印由项目生成，未打包校方原图、原始地图或个人资料。

## 制作与验收

- 服务编号为 `gdufe-fs`，对照[平面图数据](../Assets/Campuses/Resources/GdufeFsPlan.json)、[楼层](../Assets/Campuses/Resources/GdufeFsFloors.json)、[道路与活动](../Assets/Campuses/Resources/GdufeFsWalks.json)和[服务包](../Assets/Community/Resources/Services/Packs-v3/gdufe-fs.json)维护稳定的地点编号。
- 独立探索存档为 `Maps/Explore/gdufe/gdufe-fs/Foldbook.GdufeFs.1.json`。测试卸载或重新安装时，应保留纸印、活动、已到访的楼层与落脚点。彩蛋预制体 `GdufeFsInlays.prefab` 位于 `Assets/Studio/Prefabs/` 并由场景中的 `CampusVisit.inlaysModel` 直接引用，随校区包按需加载。
- 在 `unity/` 下运行以下命令。生成需要 Blender、Shapely 2.1 和 Pillow。可用 `FOLDBOOK_DIECUT` 指向 Blender 可读的依赖目录。生成前保留已有母版，下面的导入命令会更新对应模型。

```sh
blender -b --factory-startup --python-exit-code 1 -P Atelier/make.py -- foshan_halls foshan_gardens gdufe_inlays
blender -b --factory-startup --python-exit-code 1 -P Atelier/campus_finish.py -- GdufeFsHalls GdufeFsGardens
python -B -c "import sys; sys.path.insert(0,'Atelier'); from campus_map import atlas; atlas('GdufeFs')"
Unity -batchmode -nographics -projectPath . -quit -executeMethod Press.Import -cuts GdufeFsHalls,GdufeFsGardens,GdufeFsInlays -meshesOnly -replaceCuts
Unity -batchmode -nographics -projectPath . -quit -executeMethod CampusPortraits.Trips
Unity -batchmode -nographics -projectPath . -quit -executeMethod GdufeAudit.Check
```

按[仓库交付手册](Delivery.md)继续执行全校区、存档、双人章节检查及桌面构建。手测时先在图书馆收印、上到顶层、返回室外，完成任一活动，切换校区再回来检查存档。
