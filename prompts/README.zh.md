# 提示词

这个文件夹放《折纸高校》（Origami Campus）的多 Agent 协作提示词。

## 目录结构

| 路径 | 内容 |
| --- | --- |
| [`controller/`](controller) | 通用总控提示词文件夹。先读 [`00-controller.txt`](controller/00-controller.txt)：当前游戏基线、统一名称、Agent 分工、并行协作规则、冲突裁决、交付格式和验收底线。所有 Agent 开工前先读。 |
| [`zgs/`](zgs) | 只放浙江工商大学自己的提示词。以后每所学校在 `prompts/` 下建自己的文件夹。 |
| [`gdut/`](gdut) | 广东工业大学大学城、龙洞、揭阳、东风路四校区的地图维护与验收。 |
| [`ynu/`](ynu) | 云南大学呈贡、东陆两校区的地图维护与验收。 |
| [`scut/`](scut) | 华南理工大学广州国际校区的地图维护与验收。 |
| [`gdut/`](gdut) | 广东工业大学大学城校区的地图维护与验收。 |
| [`ynu/`](ynu) | 云南大学呈贡校区的地图维护与验收。 |
| [`xisu/`](xisu) | 西安外国语大学长安校区的地图维护与验收。 |

## 命名和顺序

- 提示词统一使用 `.txt`，文件名使用小写英文加两位数字序号。
- 通用总控提示词固定为 `controller/00-controller.txt`。
- 每所学校的提示词按制作顺序自己编号，目前 zgs 为 `01-...` 到 `08-...`。
- 后续新增的提示词按下一个序号继续补充（`09-...`、`10-...`），不要重排已有编号。
- 文件名里不要加额外的副本或复制后缀。

## 多 Agent 协作方式

- 一份 txt 提示词对应一个 Agent 角色。多个 Agent 并行工作，各自在独立工作副本或分支里改自己负责的文件。
- 总控 Agent 负责留基线、分派任务、管理共享文件、手工合并、连续构建两次和跑验收。
- 每份提示词都写明角色、负责范围、不能碰的文件和交给总控的交付物。
- 冲突由 Agent 之间按工程事实协商；协商不成时绕开并在交付里写明，不要交给用户裁决。
- 提示词统一使用当前游戏内名称，只保留当前游戏内部的玩法；不放游戏外网站、宣发和视频提示词。

## 怎么维护一所学校

- 把这所学校自己的提示词都放在 `prompts/<学校简称>/`。补 `README.md` 和 `README.zh.md` 索引，并更新本文件的学校表。
- 提示词一律用 `.txt`，整篇复制给 Agent 即可；学校索引使用 `README.zh.md`。
- 不要改动别的学校文件夹，除非是在修明显错误。
- 英文 `README.md` 中不要出现汉字。

## 公开前检查

- 不要提交 API Key、令牌、密码或证书。密钥替换为占位符，例如 `<YOUR_AMAP_WEB_SERVICE_KEY>`。
- 把本机绝对路径替换为相对路径或占位符。
- 只保留项目所有者同意公开的姓名和联系邮箱。

## 现有学校

| 文件夹 | 学校 | 索引 |
| --- | --- | --- |
| [`zgs/`](zgs) | 浙江工商大学 | [`zgs/README.zh.md`](zgs/README.zh.md) · [`zgs/README.md`](zgs/README.md) |
| [`gdut/`](gdut) | 广东工业大学 | [`gdut/README.zh.md`](gdut/README.zh.md) · [`gdut/README.md`](gdut/README.md) |
| [`ynu/`](ynu) | 云南大学 | [`ynu/README.zh.md`](ynu/README.zh.md) · [`ynu/README.md`](ynu/README.md) |
| [`scut/`](scut) | 华南理工大学 | [`scut/README.zh.md`](scut/README.zh.md) · [`scut/README.md`](scut/README.md) |
| [`xisu/`](xisu) | 西安外国语大学 | [`xisu/README.zh.md`](xisu/README.zh.md) · [`xisu/README.md`](xisu/README.md) |

English notes: [README.md](README.md)
