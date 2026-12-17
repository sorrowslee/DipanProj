# 燃燈記憶 · 各血統頁定稿整理

作者 2026-12-17 要求：每做完一個血統的燃燈記憶頁，就把定稿整理進這裡（邊做邊整理，不等全部做完）。

- 每個系列一個資料夾 `<兩位數系列Id>_<素材Key>/`：背景、三階專用圖與剪影、整頁預覽（已覺醒／未覺醒兩張）、`NOTES.md`（設計與作者決定）。
- **整個資料夾由程式產生**：`python3 tools/memory/export_artsource.py [系列Id…]`（不給 Id＝全部已完成的系列）。要改內容請改來源再重跑，不要直接改這裡：
  - 圖：`DipanProj_Main/Assets/Resources/UI/BurningLampMemory/`
  - 位置與備註：`DipanProj_Main/Assets/Data/MemoryLayoutTable.csv`、`MemoryBloodlineTable.csv`
  - 設計說明：`readme/BURNING_LAMP_MEMORY.md` 版型表
- 這裡是「定稿存檔」，Unity 不讀；GPT 原始下載圖（去背前）不放這裡，留在 `TempImage/burning_lamp_memory/ui_art/<系列>/`（不進 git）。
