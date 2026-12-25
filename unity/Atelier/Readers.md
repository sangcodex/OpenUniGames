# 六位社团新同学

在封面按 `U` 打开校园借阅证。点击人物卡片，或用 `Tab` 和 `Shift + Tab` 切换，按回车保存。双人旅程沿用借阅证上的选择，也可以在准备前换人。

| 人物 | 模型名 | 存档编号 | 双人编号 | 造型和动作 |
| --- | --- | --- | --- | --- |
| 醒狮阿柑 | ClassmateLion | 5 | 6 | 头戴醒狮，腰间挂鼓，跑动时披肩扬起 |
| 观星鹿 | ClassmateDeer | 6 | 7 | 鹿角挂着星月，起跳时露出披风上的北斗七星 |
| 荷叶小满 | ClassmateLotus | 7 | 8 | 手捧标本册，小青蛙趴在轻晃的荷叶帽上 |
| 邮差狐 | ClassmateFox | 8 | 9 | 斜挎邮包，白尾巴随步伐摆动 |
| 快门熊猫 | ClassmatePanda | 9 | 10 | 胸前挂着相机，背后的胶卷随身体摇动 |
| 飞行阿翼 | ClassmatePilot | 10 | 11 | 背着纸翼，跑跳时头顶的螺旋桨加速 |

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

每个角色有 11 个可动部件。`Coat` 带动 `Hood`、`Loose`、`Grip` 和 `Flair`，`Eyes`、`Crest` 跟随头部，两侧的 `BootL/R`、`ShinL/R` 独立贴地。修改时保留部件名、父子关系、局部原点和 Card 纸材。动作和背包挂点在 [ExploreClassmate.cs](../Assets/Exploration/ExploreClassmate.cs) 里调整。

Unity 按所选角色读取 `Assets/Studio/Resources/Readers/` 下的预制体。借阅证和封面使用 `Assets/Studio/Resources/Stationery/Readers/` 下的 256 × 256 透明头像。改动造型时一起更新对应头像，沿用现有的 .meta 文件。

## 兼容性与自检

原有五个存档编号和双人舞台的天鹅编号 4 保持不变。外观值的低三位分别对应围巾、提灯和背包。使用新人物联机时，两端都需要支持新增的编号。

按 [Delivery.md](Delivery.md) 运行社区、校区和双人自检。`Letter.CheckCommunity` 检查旧编号、头像、模型部件和 88 种装备组合的编码。测试版的 `readers` 场景用键盘逐一切换并保存借阅证，`journey` 和 `duo` 场景检查同键盘双人选角。`host` 和 `guest` 使用邮差狐和飞行阿翼，检查双方到达结局时的角色是否一致。
