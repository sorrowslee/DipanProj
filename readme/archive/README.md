# readme/archive — 封存區

本目錄存放**不再代表當前現況**的文件與從正檔搬出來的歷史條目。
封存是為了保留歷史脈絡與「當時為什麼這樣做」，**不作為開發依據**。

> ⚠️ 當前架構／規範／現況一律以 `readme/` 的主題文件、`/AGENTS.md`、
> `readme/PROBLEMS.md`（正檔）為準。本目錄內容可能與現碼不符。
> 封存規則見 [../DOCS_GUIDE.md](../DOCS_GUIDE.md) 第五節。

| 檔案 | 內容 | 封存原因 |
|---|---|---|
| `PROGRESS-archive.md` | PROGRESS 較舊條目（專案初期 ~ 2026-11-17，共 522 條，正序，檔頭有逐條索引） | 正檔依大小規則瘦身（2026-08-21 第一次搬入 160 條；2026-08-27 第二次搬入 22 條；2026-10-01 第三次搬入 123 條；2026-12-03 第四次搬入 217 條）；**原文照錄，一條未刪** |
| `TODO-done.md` | TODO 整節全部完成的節（原文照錄，依搬入順序） | 2026-12-21 建檔（TODO.md 檔頭的規則連結原本指向不存在的檔）；目前還是空的，之後整節完成就搬入 |
| `PROBLEMS-archive.md` | 已淘汰的踩坑條目原文（A3、A9；G6、G9、G20） | A3、A9：2026-07-03 部署改 itch.io + butler 後，git push 類的坑不再發生。G6、G9、G20：2026-12-07 攻擊動畫改出手幀制（G30），起播／結束幀自動判斷退役。正檔都留存根 |
| `HANDOFF_ATTACK_FIRE_FRAME.md` | 交接單：玩家攻擊動畫改成「出手幀」制的規格、討論定案、研究結果 | 2026-12-07 已完成；現況看 ACTORS_AND_COMBAT〈攻擊動畫怎麼播〉、BLOODLINE §2〈`AttackReleaseFrame`〉 |
| `PIXEL_REFLECT_LASER.md` | Pack 4 像素雷射素材拆解、平鋪折線渲染與武器「鏡界折光」的像素外觀 | 2026-11-18 雷射外觀改 DipanVfx BeamFxTable，像素雷射程式與素材已刪 |
| `BLOODLINE_TRANSFORM_LIGHTNING.md` | 血統變身演出「天雷版」的時間軸、素材與雷柱素材取捨的實測紀錄（原 BLOODLINE §5 一段） | 2026-12-11 作者要求把天雷＋煙塵＋電弧換成血球；現況看 BLOODLINE §5、DIPAN_VFX §4f |
| `ROADMAP.md` | 專案早期（2026 年 6 月前）的六項規劃 | 大半已完成或被超越；「下一步」現在看 TODO.md 檔尾＋CORE_LOOP_DESIGN.md；殘餘點子已萃取進 TODO.md |
