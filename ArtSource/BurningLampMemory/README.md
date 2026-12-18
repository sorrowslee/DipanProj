# 燃燈記憶 · 各血統頁定稿整理

作者 2026-12-17 要求：每做完一個血統的燃燈記憶頁，就把定稿整理進這裡（邊做邊整理，不等全部做完）。

- 每個系列一個資料夾 `<兩位數系列Id>_<素材Key>/`：背景、三階專用圖與剪影、整頁預覽（已覺醒／未覺醒兩張）、`NOTES.md`（設計與作者決定）。
- **整個資料夾由程式產生**：`python3 tools/memory/export_artsource.py [系列Id…]`（不給 Id＝全部已完成的系列）。要改內容請改來源再重跑，不要直接改這裡：
  - 圖：`DipanProj_Main/Assets/Resources/UI/BurningLampMemory/`
  - 位置與備註：`DipanProj_Main/Assets/Data/MemoryLayoutTable.csv`、`MemoryBloodlineTable.csv`
  - 設計說明：`readme/BURNING_LAMP_MEMORY.md` 版型表
- `Promo/`：網站宣傳圖（2026-12-18 起），每個系列一張 `<兩位數Id>_<Key>.png`（1920×720，只有背景＋三階＋名牌＋系列名）。由 `python3 tools/memory/preview_layout.py <Id> --promo -o …` 產生，說明見 `readme/BURNING_LAMP_MEMORY.md`〈7.5〉。
- `Promo_EN/`：英文版宣傳圖（系列名橫排、名牌橫式），`--promo --lang en` 產生；英文名稱與位置在 `tools/memory/promo_en.csv`。
- 這裡是「定稿存檔」，Unity 不讀；GPT 原始下載圖（去背前）不放這裡，留在 `TempImage/burning_lamp_memory/ui_art/<系列>/`（不進 git）。
