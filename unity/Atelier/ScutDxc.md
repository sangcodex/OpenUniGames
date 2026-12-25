# 华南理工大学 · 大学城校区

从南门沿林荫大道走到文雅广场，喷泉后面是向内弯曲的图书馆。沿楼梯上八楼看看报告厅的采光顶，出门再去音乐厅找钢琴。想走得远些，可以过博学桥，顺着琴湖去看仁厚里的门廊。

![大学城图书馆的弧形立面与文雅广场喷泉](../../assets/scut-dxc/library.jpg)

## 进入校区

用 Unity 6000.7.1f1 打开 `unity/`，运行 [Cover](../Assets/Scenes/Cover.unity)，选择 **探索模式 → 国内高校 → 华南理工大学 → 大学城校区**。也可直接打开 [ScutDxc](../Assets/Scenes/ScutDxc.unity)。Windows 版可用 `-service scut-dxc` 预选，从程序同级的 `CampusPacks/` [安装校区包](Delivery.md)。本次没有更新网页试玩包。

## 三条散步路线

| 从哪里出发 | 沿途可以做什么 |
| --- | --- |
| 文雅广场 | 按 **K** 选「第八层的光」，到立牌前按 **Q** 读海报。参加后跟随路线去图书馆八楼，观察窗外的立面构件，再按 **Q** 打开纸签。选错可以重试。 |
| 音乐厅 | 沿路找音乐社的活动牌。走进音乐厅看看三角钢琴，再沿楼梯到楼座，从另一层看舞台。按 **B** 接受晚饭邀请，去第一饭堂选豉油鸡腿饭或红豆双皮奶，给饭盒盖印后收信。 |
| 琴湖 | 从博学桥往湖边走。在纸船埠按 **T** 选择纸船，靠岸后收船，去仁厚里看木构展廊，再到研究生宿舍的书房。 |

按 **M** 展开[地图](../Assets/Campuses/Prints/ScutDxcInk.png)，地图内按 **P** 看[纸印簿](../Assets/Campuses/Prints/ScutDxcSeals.png)。共有 70 个地点、23 栋可进入建筑、95 个可探索楼层、20 枚纸印和 8 项校园活动。

到门前按 **F** 进出，靠近纸印按 **E** 收集。进楼后按 **L** 看楼层平面和到访进度，点选一层或按对应数字键，角色会沿楼梯走过去。**Page Up / Page Down** 前往相邻楼层，也可以自己走到休息平台转身。活动、楼层足迹、纸印和晚饭回信跟随本校区存档。

![图书馆借还区、阅览区、过刊架和论文展柜](../../assets/scut-dxc/reading.jpg)

![图书馆楼梯和报告厅、音乐厅舞台与仁厚里](../../assets/scut-dxc/halls.jpg)

![沿路的活动牌、路口导向、第一饭堂和夜间喷泉](../../assets/scut-dxc/street.jpg)

## 取材与尺度

校区与景观参考华南理工大学的[大学城校区公开资料](https://www2.scut.edu.cn/dxc/)，图书馆分区参考[馆藏分布](https://www.lib.scut.edu.cn/gzfb/list.htm)。图片均来自游戏场景。纸模按步行节奏缩短路程，合并部分楼群。室内动线、陈设、活动和故事为游戏创作，包含虚构空间。实际通行请以校方指引为准。

## 维护与验证

- [校区平面](../Assets/Campuses/Resources/ScutDxcPlan.json)与[服务文字](../Assets/Community/Resources/Services/Packs-v3/scut-dxc.json)共用地点 ID。目录中保留学校标识 `scut`，校区服务为 `scut-dxc`，晚饭目标为 `Meal1`。
- 从[建筑](scut_dxc_halls.py)和[景观](scut_dxc_gardens.py)生成可编辑母版、裁片及[室内](../Assets/Campuses/Resources/ScutDxcFloors.json)与[街道](../Assets/Campuses/Resources/ScutDxcStreets.json)数据。调整楼层、楼梯、家具或海报后一起重新生成，保持楼层图、寻路和纸签位置一致。
- 以下命令从 `unity/` 运行。使用 Blender 5.3.1，内置 Python 需能导入 Shapely 2.1 或更高版本。地图与[纸印](scut_dxc_seals.py)生成需要 Python 3.10+ 和 Pillow。执行 Unity 命令前先关闭同一工程的编辑器。对需要 `-foldprofile` 的检查，每次换一个未使用过的以 `OCCheck` 开头的字母数字组合。

```sh
blender -b --factory-startup --python-exit-code 1 -P Atelier/make.py -- scut_dxc_halls scut_dxc_gardens
blender -b --factory-startup --python-exit-code 1 -P Atelier/campus_finish.py -- ScutDxcHalls ScutDxcGardens
python -c "import sys; sys.path.insert(0, 'Atelier'); from campus_map import atlas; atlas('ScutDxc')"
Unity -batchmode -nographics -projectPath . -executeMethod Press.Import -cuts ScutDxcHalls,ScutDxcGardens -meshesOnly -replaceCuts -quit
Unity -batchmode -nographics -projectPath . -executeMethod CampusAudit.Check -quit
Unity -batchmode -nographics -projectPath . -executeMethod ScutAudit.Check -foldprofile OCCheckDxcFloors01 -quit
Unity -batchmode -nographics -projectPath . -executeMethod Letter.CheckCommunity -foldprofile OCCheckDxcCommunity01 -quit
Unity -batchmode -nographics -projectPath . -executeMethod TandemDriver.CheckLetters -foldprofile OCCheckDxcDuo01 -quit
Unity -batchmode -nographics -projectPath . -executeMethod Bind.PrintWindows -quit
```

手动复查时，在楼上完成一张纸签，退回封面。移除后重新安装校区包，再次进校，确认楼层、纸印、活动与回信记录都能恢复。
