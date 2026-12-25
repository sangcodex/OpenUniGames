# Prompts

This folder holds the multi-agent production prompts for Origami Campus.

## Layout

| Path | Contents |
| --- | --- |
| [`controller/`](controller) | Shared controller prompts. Start with [`00-controller.txt`](controller/00-controller.txt): game baseline and names, agent roles, parallel collaboration rules, conflict resolution, delivery format, and acceptance floor. Every agent reads it first. |
| [`zgs/`](zgs) | Zhejiang Gongshang University prompts only. Each school keeps its own folder under `prompts/`. |
| [`gdut/`](gdut) | Guangdong University of Technology (University Town, Longdong, Jieyang, Dongfeng Road). |
| [`ynu/`](ynu) | Yunnan University (Chenggong, Donglu). |
| [`scut/`](scut) | South China University of Technology, Guangzhou International Campus. |
| [`gdut/`](gdut) | Guangdong University of Technology, University Town Campus. |
| [`ynu/`](ynu) | Yunnan University, Chenggong Campus. |
| [`xisu/`](xisu) | Xi'an International Studies University, Chang'an Campus. |

## Naming and order

- Prompt files are `.txt` with lowercase English filenames and a two-digit order prefix.
- The shared controller prompt is `controller/00-controller.txt`.
- Each school numbers its own prompts by production order: `01-...` to `08-...` for zgs today.
- New prompts are appended with the next number (`09-...`, `10-...`). Do not renumber existing files.
- Do not use extra copy suffixes in prompt filenames.

## Multi-agent workflow

- One txt prompt is one agent role. Agents work in parallel on separate work copies or branches and touch only their own files.
- The controller agent snapshots the baseline, assigns work, owns shared files, merges manually, builds twice, and runs acceptance.
- Each agent's prompt names its role, scope, forbidden files, and what it hands back to the controller.
- Conflicts are settled between agents from the facts in the project. If no agreement is reached, the agent detours and documents it. Do not send conflicts to the user.
- All prompts use the current in-game names. Only features that exist in the current game are kept: no off-game website, promotion, or video prompts.

## Maintaining a school

- Keep only that school's prompt files in `prompts/<school-code>/`. Add a `README.md` and `README.zh.md` index and update the table in this file.
- Prompt files are `.txt`, ready to copy in full. Keep the school's own `README.zh.md` as the index.
- Do not edit another school's folder unless you are fixing a clear mistake.
- Keep English `README.md` files free of Chinese characters.

## Before publishing a prompt

- Never commit API keys, tokens, passwords, or certificates. Replace them with placeholders such as `<YOUR_AMAP_WEB_SERVICE_KEY>`.
- Replace machine-specific absolute paths with relative paths or placeholders.
- Keep only personal names and contact addresses approved for public release.

## Current schools

| Folder | School | Index |
| --- | --- | --- |
| [`zgs/`](zgs) | Zhejiang Gongshang University | [`zgs/README.zh.md`](zgs/README.zh.md) · [`zgs/README.md`](zgs/README.md) |
| [`gdut/`](gdut) | Guangdong University of Technology | [`gdut/README.zh.md`](gdut/README.zh.md) · [`gdut/README.md`](gdut/README.md) |
| [`ynu/`](ynu) | Yunnan University | [`ynu/README.zh.md`](ynu/README.zh.md) · [`ynu/README.md`](ynu/README.md) |
| [`scut/`](scut) | South China University of Technology | [`scut/README.zh.md`](scut/README.zh.md) · [`scut/README.md`](scut/README.md) |
| [`xisu/`](xisu) | Xi'an International Studies University | [`xisu/README.zh.md`](xisu/README.zh.md) · [`xisu/README.md`](xisu/README.md) |

Chinese notes: [README.zh.md](README.zh.md)
