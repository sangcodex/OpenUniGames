# 阿笺与六位社团同学

在封面按 `U` 打开校园借阅证。点击人物卡片，或用 `Tab` 和 `Shift + Tab` 切换，按回车保存。双人旅程沿用借阅证上的选择，也可以在准备前换人。

“阿笺”仍使用经典折纸母版和原来的 `student.ajian` 存档。要换成立体版，选择第二排最右侧的“阿笺3D”。两张卡可以随时换回，围巾、提灯和背包的装备记录共用。

| 人物 | 模型名 | 存档编号 | 双人编号 | 造型和动作 |
| --- | --- | --- | --- | --- |
| 阿笺 | Student | 1 | 5 | 银杏蓝帽，六片活褶和随步伐展开的书签飘带 |
| 醒狮阿柑 | ClassmateLion | 5 | 6 | 头戴醒狮，腰间挂鼓，跑动时披肩扬起 |
| 观星鹿 | ClassmateDeer | 6 | 7 | 鹿角挂着星月，起跳时露出披风上的北斗七星 |
| 荷叶小满 | ClassmateLotus | 7 | 8 | 手捧标本册，小青蛙趴在轻晃的荷叶帽上 |
| 邮差狐 | ClassmateFox | 8 | 9 | 斜挎邮包，白尾巴随步伐摆动 |
| 快门熊猫 | ClassmatePanda | 9 | 10 | 胸前挂着相机，背后的胶卷随身体摇动 |
| 飞行阿翼 | ClassmatePilot | 10 | 11 | 背着纸翼，跑跳时头顶的螺旋桨加速 |
| 阿笺3D | student_ajian | 12 | 13 | 保留银杏帽、青绿折褶和红色滚边，手肘与膝盖可独立弯曲 |

## 五视图和比例

从 `unity/` 目录用 Blender 5.3 渲染。默认一次检查全部八张卡，可在命令末尾加 `--names Student Ajian3D` 单独比较两版阿笺。脚本只写入指定的输出目录。

```sh
blender -b --factory-startup -t 3 --python-exit-code 1 -P Atelier/reader_views.py -- --out ../reader-proof --samples 14 --portraits
```

- `views.png` 依次为正面、右前 45°、侧面、背面、顶面。正交镜头每格覆盖 1.245 米，所有人共用地面与比例。经典阿笺佩戴围巾，隐藏可选灯笼和背包。
- `silhouettes.png` 用同一镜头下不透明网格的覆盖范围生成黑底白色剪影。检查醒狮耳、鹿角、荷叶边、狐狸尾巴、相机和螺旋桨在四个方向的外轮廓。
- `portraits/` 输出 256 × 256 透明头像。确认无遮挡后，将 `Student.png` 复制到 `Assets/Studio/Resources/Stationery/Places/`，其余复制到相邻的 `Readers/`，保留已有 `.meta`。

Unity 中人物朝 −Z，脚底最低点为 Y = 0。折纸鞋底十个支撑点与 [ExploreFooting.Plant](../Assets/Exploration/ExploreFooting.cs) 采用同一椭圆，半轴为 74、104.34 毫米，中心 Z = −26 毫米。折纸肩轴横距 277 毫米，立体版 280 毫米。掌心最宽约 112 毫米。折纸头部支点比外套支点高 345 毫米，活动帽饰不改变支点。

下表按静止母版测量。头身数为全高除以下巴到最高帽饰的距离，眼高取眼部转轴或立体版面部挂点。三角面统计包括可关闭配件。前七行大小为压缩源文件 `.folio` 的字节数，最后一行为内嵌贴图的独立 GLB。

| 角色 | 全高 / 眼高（毫米） | 头身数 | 三角面，原 → 现 | 字节，原 → 现 |
| --- | ---: | ---: | ---: | ---: |
| 阿笺 | 1104 / 724 | 1.91 | 2183 → 4648 | 63989 → 112382 |
| 醒狮阿柑 | 1111 / 684 | 1.86 | 10528 → 11040 | 198850 → 211636 |
| 观星鹿 | 1123 / 701 | 1.83 | 7312 → 7820 | 151799 → 165807 |
| 荷叶小满 | 1119 / 714 | 1.85 | 7928 → 9024 | 188865 → 215841 |
| 邮差狐 | 1087 / 719 | 1.90 | 4360 → 5018 | 95793 → 112218 |
| 快门熊猫 | 1096 / 719 | 1.83 | 5652 → 6084 | 117027 → 129299 |
| 飞行阿翼 | 1128 / 698 | 1.83 | 6592 → 7232 | 132076 → 150272 |
| 阿笺3D | 1100 / 715 | 2.03 | 新增 3926 | 新增 495040 |

## 编辑与导出

从 `unity/` 目录执行下列命令。以邮差狐为例，直接编辑 [ClassmateFox.blend](Models/ClassmateFox.blend) 后，用 `press.py` 导出，再让 Unity 更新已有资源。Unity 版本与命令行变量见 [Delivery.md](Delivery.md)。

```sh
blender -b Atelier/Models/ClassmateFox.blend --python-exit-code 1 -P Atelier/press.py
"$Unity" -batchmode -nographics -projectPath "$PWD" -quit -executeMethod Press.Import -cuts ClassmateFox -meshesOnly -replaceCuts
```

要从纸样重新生成模型，可以修改对应的 `reader_*.py` 和共用的 [reader_stock.py](reader_stock.py)，再运行下方命令。**重新生成会覆盖对应的 .blend 和 .folio**，请先保留手工修改。省去 `-- Fox` 会重新生成全部六位同学。随后按上面的第二条命令导入，多个模型名用英文逗号分隔。

```sh
blender -b --factory-startup --python-exit-code 1 -P Atelier/readers.py -- Fox
```

六位社团同学各有 11 个可动部件。`Coat` 带动 `Hood`、`Loose`、`Grip` 和 `Flair`，`Eyes`、`Crest` 跟随头部，两侧的 `BootL/R`、`ShinL/R` 独立贴地。修改时保留部件名、父子关系、局部原点和 Card 纸材。动作和背包挂点在 [ExploreClassmate.cs](../Assets/Exploration/ExploreClassmate.cs) 里调整。

Unity 按所选角色读取 `Assets/Studio/Resources/Readers/` 下的预制体。经典阿笺使用 [Student.blend](Models/Student.blend) 的 23 个网格，包含共用的围巾、书包和提灯。编辑此母版后按上面的导出与导入步骤操作，将 `ClassmateFox` 换成 `Student`。

### 独立立体版

[reader_ajian.py](reader_ajian.py) 按同一套纸样和鞋底尺寸构建 `student.ajian3d`。它使用 18 个关节、一个材质、一张 256 像素纸纹色板。帽子与手套保持刚性，袖口、腿部和外套按关节混合。六个 `Socket_*` 分别跟随头部、面部、衣领、背部和双手。下列命令只更新立体版。

```sh
blender -b --factory-startup -t 3 --python-exit-code 1 -P Atelier/reader_ajian.py -- --out ../student_ajian.glb
cp ../student_ajian.glb Assets/Embodiment/Resources/Models3D/student_ajian.bytes
```

## 兼容性与自检

原有存档编号 0–11 和双人舞台的天鹅编号 4 保持不变。外观值的低三位分别对应围巾、提灯和背包，第 3–6 位存角色编号。社团房间访客使用 `student.ajian` 或六个 `student.*` 纸艺编号加载原来的折纸模型，立体版按目录 ID 加载。使用新人物联机时，两端都需要支持新增的编号。

按 [Delivery.md](Delivery.md) 运行社区、校区和双人自检。`Letter.CheckCommunity` 检查旧编号、头像、访客映射、模型部件、两版阿笺切换和 104 种基础装备组合。测试版的 `readers` 场景用键盘逐一切换并保存借阅证，`journey` 和 `duo` 场景检查同键盘双人选角。`host` 和 `guest` 使用邮差狐和飞行阿翼，检查双方到达结局时的角色是否一致。

合拍时在校园街道平地和社团房间沙发前各拍一张，让人物与奶娃（0.92 米）、橘邮（0.68 米）站在同一条线上。关闭提灯，先正面看鞋底，再侧转检查帽檐、背带和袖口。换人后确认访客端保留相同造型，启用背包和围巾后重新检查。
