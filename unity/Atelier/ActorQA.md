# 3D 角色交付检查

在 `unity/` 下用 Blender **5.3** 运行。脚本使用该版自带的 glTF 导入器、NumPy、Cycles 和图像缓冲区接口。它只读入自包含的 GLB 2.0 角色文件，支持改名为 `.bytes` 的 Unity 资源。每次导入会重置场景，请始终使用独立的后台进程。

## 生成审查拼图

```sh
blender -b --factory-startup -t 3 --python-exit-code 1 -P Atelier/blender_actor_qa.py -- \
  --out Build/ActorQA --report-only --benchmark
```

不传文件会检查 [角色表](../Assets/Embodiment/Resources/BuiltinActorsZh.json) 中有模型路径的所有角色，跳过纯纸偶、道具和无骨架野生动物。也可以在命令末尾列出一个或多个文件。每轮使用不同输出目录，避免把上次的图片当成本轮结果。

- `report.json` 逐个列出体积、三角面、绘制次数估计、纹理边长、骨骼、脚底高度、缺陷数与超预算项。
- 每个角色的同名 PNG 包含从 Unity 正面 `−Z` 起每隔 45° 的八张等比例图、面部特写和四个骨骼压力姿势。检查头顶、脚底、脸部接缝、抬臂、抬腿屈肘、坐姿和躯干扭转。旧骨架只驱动已有骨骼，缺少受权重影响的手臂或腿部时改测侧倾、前倾或抬头。默认每像素 8 个采样，精查可用 `--samples 32`。
- `--benchmark` 同时输出 `benchmark.md`。第二次针对同名新模型运行时加 `--before Build/ActorQA/report.json` 并换一个 `--out` 目录，可直接得到改造前后对照表。可用 `--codecs` 额外测量临时压缩副本。原文件不变。

## 本地或 CI 门禁

```sh
blender -b --factory-startup -t 3 --python-exit-code 1 -P Atelier/blender_actor_qa.py -- \
  --out Build/ActorGate --platform webgl --lod 0 --check-only \
  Assets/Embodiment/Resources/Models3D/naiwa_classic.bytes
```

`--check-only` 省略渲染。保留 `--python-exit-code 1`，缺陷、超预算、输入错误和渲染失败都会让命令失败。`--report-only` 仅用于查看历史存量，仍会因读写、导入或渲染错误失败。旧版 `2def0597` 的 12 个角色均超过 12,000 三角面，示例门禁对该版应返回 1。增量 CI 可传入本次变更的角色，按 LOD 分批检查。回归用例可在 Blender 加入 PATH 后从 `Atelier/` 运行 `python -m pytest tests/mesh3d/test_actor_qa.py`。

- 按 mesh 节点独立检查局部拓扑。按位置合并 UV 与硬边切分后统计非流形边、绕序冲突、内翻闭壳及零面积面。独立面岛小于总面数的 0.5% 且未连接或相交时标记为碎片。几何分离的大部件仍需目视确认。
- 只有同一 primitive 内包括 UV、法线、蒙皮与形变在内的属性完全重复才算重复顶点。若某三角面三个顶点法线都背离面法线，记录 `flipped_normals`。
- 在 Blender 修正数据前读取各组原始权重，单点最多 4 个正权重，和与 1 的差不超过 0.001。检查关节索引、父子关节零距离和导入后的绑定姿势。GLB 不存储末端骨骼的尾点，母版仍须在 Blender 复核。
- 需要一套可驱动的原版或标准化骨架，以及 `Socket_HeadTop/Face/Neck/Back/HandL/HandR` 六个挂点。以 Face、Back 和左右手检查朝向，以变形后世界坐标检查 `|min Y| ≤ 1 mm`。挂点无法识别贴图或几何本身画反的情况，请再看拼图第一格。

## 单角色上限

每个可见渲染通道按每个 glTF primitive 一次绘制估计。硬件实际批次还受阴影、合批与佩戴物影响。当前桌面与 WebGL 共用模型，评审共享交付件时用更严格的 `--platform webgl`。默认 `desktop`、LOD0。WebGL 漫游建议 LOD1，近景拍照再使用 LOD0。此工具只验收交付件，不在游戏里切换资源。

| 目标 | LOD | 三角面 | 绘制次数 | 单图最长边 px | GLB KiB |
| --- | --- | ---: | ---: | ---: | ---: |
| desktop | 0 | 12,000 | 4 | 2,048 | 3,072 |
| desktop | 1 | 6,000 | 2 | 1,024 | 1,536 |
| desktop | 2 | 2,000 | 1 | 512 | 512 |
| webgl | 0 | 12,000 | 2 | 1,024 | 2,048 |
| webgl | 1 | 6,000 | 2 | 512 | 1,024 |
| webgl | 2 | 2,000 | 1 | 256 | 384 |

优先缩减纹理尺寸，再考虑对不含透明度的底色使用 JPEG。法线建议用线性 RGB PNG（切线空间 Y+），避免 JPEG 色度损失。[DiyGlbLoader](../Assets/DIY/DiyGlbLoader.cs) 启用 mipmap，并将 glTF 法线贴图绑定到 [VinylSurface](../Assets/Embodiment/Resources/VinylSurface.shader) 的 `_BumpMap`，保留 `_NormalIsRgb = 1`。1024² RGBA8 的完整 mip 链约 5.33 MiB，减到 512² 后约 1.33 MiB，磁盘压缩率无法代表显存占用。未在 WebGL 和 Metal 双端验证 glTFast 解码、法线方向和斜视缩图前，交付仅允许 PNG/JPEG 与未压缩几何。

## 实测示例

Windows x64，i5-10600KF，Blender 5.3.1，`-t 3`。共 12 个角色，列出总字节、总面数及各角色中位数的中位数。导入预热一次后测 5 次，计时包括 glTF 读取和场景创建。CPU 姿势帧预热四帧后测 32 帧，计时包括施加骨骼旋转和刷新依赖图。未测 Unity 帧率、GPU 绘制或浏览器下载。

| 样本 | 总字节 | 总三角面 | 导入 ms | CPU 姿势帧 ms |
| --- | ---: | ---: | ---: | ---: |
| `2def0597` 原版 | 21,370,116 | 238,816 | 117.18 | 0.443 |
| [#23](https://github.com/sangcodex/OpenUniGames/issues/23) 重拓扑 LOD0 试样，烘焙和形态键接入前 | 5,384,288 | 124,736 | 39.81 | 0.293 |

试样仅用于展示同名资产比较，尚未计入后续法线、遮罩和表情数据。提交时请对最终导出件复测。

再把原版从同一场景分别导出为三组临时 GLB，控制重导出造成的顶点切分差异。解码耗时取一次预热后 11 次中位数，每次重新构造访问器，统计 Blender 解码器及缓冲区拷贝，排除文件解析。

| 重导出方案 | 总字节 | 节省 | 解码 ms | 导入 ms | CPU 姿势帧 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| 无压缩 | 21,408,080 | — | — | 115.98 | 0.445 |
| Draco，位置 14 位、法线 10 位、UV 12 位 | 12,822,204 | 40.1% | 12.72 | 134.03 | 0.439 |
| EXT_meshopt，Blender 内置指数滤波 | 16,175,984 | 24.4% | 1.31 | 116.50 | 0.493 |

本机 Draco 最小，Meshopt 解码更快。两者均只在临时目录评估，正式交付还需考虑播放器解码依赖、量化后关节和形态键误差，以及首次解码开销。
