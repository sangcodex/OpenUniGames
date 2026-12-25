# Xi'an International Studies University

[Chinese index](README.zh.md) · [Shared controller](../controller/00-controller.txt)

This folder holds the maintenance prompts for Xi'an International Studies University (`xisu`) across both campuses, ordered by production sequence:

| File | Campus and scene | Scope | Guide |
| --- | --- | --- | --- |
| [`01-changan.txt`](01-changan.txt) | Chang'an Campus (`XisuChangan`) | Modern red-brick and ivory East Gate with glazed mullion piers and granite boulder stele, open East-Gate-to-Library plaza axis (flagpole at `(79.5, 22.0)`), modern-classic skylight-and-clock-frieze Admin Hall, rounded cream-and-silver "rice cooker" Library dome with stone-rib drum and oculus skylight, skylit skywalk teaching blocks, cherry and ginkgo gardens, stone-coped Mingde Lake with organic lotus coves, 360-degree Qinling/Zhongnan mountain wrap and varied double-row University Town skyline; 62 sites, 16 interiors (30 inscriptions), and 20 stamps. | [XisuChangan.md](../../unity/Atelier/XisuChangan.md) |
| [`02-yanta.txt`](02-yanta.txt) | Yanta Campus (`XisuYanta`) | Historic 1952 red-brick twin-tower Main Gate with radial fanlight mullions and unobstructed right-flank stele (clear curb, no bullseye transom), restrained 4-column Heritage Main Hall with compact clock cupola, distinct cream-stone and teal modernist Yanta Library with clerestory roof lantern, cohesive timber-frame Han College with vermilion columns and rice-paper/jade lattice windows under a double-eave Tang roof, stone-coped Yanta Lake with organic lotus coves, Tang-plaza reflecting-pool 7-storey Giant Wild Goose Pagoda framed by varied Xi'an city blocks and 360-degree foothills; 48 sites, 14 interiors (22 inscriptions), and 20 stamps. | [XisuYanta.md](../../unity/Atelier/XisuYanta.md) |

## Modeling Discipline

- In `craft.py`, `slab(center, size, color, stock, edge)` paints `edge` onto all four vertical faces. Never pass a wall or frame color as `edge` on `"Window"`, `"Lamplight"`, `"Cellophane"`, poster, or screen slabs, and never add diagonal `p.cut` glint shards over glazing.
- Keep all Atelier Python modules free of CJK characters, secrets, and local absolute paths.

Append future prompts as `03-...` without renumbering existing entries. Both campuses share `schoolId: "xisu"` in the service catalog while keeping independent scenes, packs, supper letters, and save domains.
