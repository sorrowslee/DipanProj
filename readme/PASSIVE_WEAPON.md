# 被動武器掛載系統（Passive Weapons）

> 返回 [文件總覽](README.md)
> 相關：[RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈Familiar 浮游〉（被動武器本身怎麼填）、[GEM_SOCKET.md](GEM_SOCKET.md)（珠子怎麼疊到它身上）、[BLOODLINE.md](BLOODLINE.md) 表B、[INVENTORY.md](INVENTORY.md) ItemTable 欄位。
>
> **狀態：2026-10-01 程式完成；2026-12-03 掛載方式改成「加裝技能」（被動武器＝一種效果，Roslyn 編譯 0 錯誤）；⏳ 都還沒實測。**

---

## 0. 一句話

**被動武器＝「裝備著就自己運作、沒有扳機」的武器。它不佔當前武器，所以可以跟主武器並存，而且任何來源都能掛：
裝備內建它、鑲一顆它的珠子、血統自帶它——三種來源的等級相加。**

> **2026-12-03 作者定「加裝技能」**：所有效果都是可拆裝的單位，一件裝備帶某個效果＝它身上裝了那顆珠子。
> 被動武器因此改成 **GemTable 的一種效果**（`PassiveWeaponID` 欄），不再是寫在道具列／血統列上的武器 ID。
> 應龍護身符＝「護身符＋應龍水珠 lv1」，所以算**良品**；應龍血統原本也自帶 lv1，2026-12-28 作者移除（三階特效改成潭底龍影），現在**只有護身符有**。

目前唯一的被動型模式是 **`Mode=Familiar` 浮游**（應龍水珠：本體繞身、自動朝最近的怪射子彈）。

---

## 1. 兩種「能力」，只有被動型能嫁接

配方表上的東西要拆成兩類看：

| | 例子 | 能不能掛到護身符／血統上 |
|---|---|---|
| **修飾型**（數值／旗標） | 反彈次數、傷害、射速、環繞數量 | **能**——這是珠子系統（`PlayerAbilities`）早就做好的事：珠子鑲在哪件裝備上都是全身累加 |
| **行為型**（`Mode`：這把武器怎麼出手） | 雷射、拋物線、近戰、召喚 | **不能**——主動模式綁著扳機、瞄準、攻擊動作，同一時間只能有一把「當前武器」 |
| **行為型的被動子類**（`ModeSpec.Passive = true`） | 浮游 Familiar | **能**——沒有扳機、不瞄準、不擺動作，跟主武器沒有衝突 |

所以「應龍水珠放在戒指上」做得到，「雷射放在戒指上」刻意不做。

---

## 2. 資料：被動武器＝GemTable 的一種效果（2026-12-03 起）

| 表 | 欄 | 填什麼 | 目前 |
|---|---|---|---|
| `GemTable.csv` | **`PassiveWeaponID`**（表尾新欄） | 這個效果帶著哪把被動武器（WeaponTable ID）。`Calc`＝`Level`、`Attribute`＝`PassiveWeapon`；`Target` 決定它能出現在哪個部位（[EQUIPMENT.md](EQUIPMENT.md) §2.4） | **40 應龍水珠**（`Target`＝`Jewelry`、`PassiveWeaponID`＝72、`MaxLv`＝16） |
| `ItemTable.csv` | **`InnateFx`**（第 22 欄 / index 21） | 這件裝備**天生自帶**的內建效果：`效果ID@等級`，多條用 `\|` 分隔 | **503 應龍護身符**＝`40@1` |
| `BloodlineTable.csv` 表B | `Effects`（第 33 欄，原本就有） | 血統自帶的效果：`名稱:等級;…`（狀態效果與被動武器效果都能放） | 目前沒有血統填被動武器（62 應龍的 `應龍水珠:1` 2026-12-28 移除） |

- **等級＝每次出手射幾道**（作者定）：lv1 一道、lv2 兩道並排…（實作＝那把被動武器的平行道數 +（等級−1），上限 16 道）。
- **同一種效果全身等級相加、只出一把**：例如護身符（lv1）＋血統也自帶（lv1）⇒ **一組水珠、每次射兩道**，不是兩組。
- **`InnateFx` 算在品質裡**：自帶一條＝至少良品（品質＝內建效果條數＋1）。產生裝備時最先放（`ItemQuality.RollAffixes` ⓪），部位類別不合會警告略過。
- **被動武器效果不進隨機骰池**（`ItemQuality.CanRoll`）：隨便一顆戒指不會骰到水珠；它只來自 `InnateFx`、掉落規格寫死（`fx=40@1`）、血統、或之後出的珠子。
- **還沒有「應龍水珠」這顆珠子道具**：要出的話在 ItemTable 加一列能力珠（`GemID`＝40）並補 GemTable 40 的 `Icon`；它是珠寶類，只能鑲護身符／戒指。

被動武器**本身**（外觀、傷害、耗魔、配方）仍然完整住在 `WeaponTable`＋`RecipeTable`。武器工坊 Play 中照樣能調（見 §5）。

> **舊欄 `PassiveWeaponIds`**（ItemTable 第 19 欄／BloodlineTable 第 27 欄）：程式還讀（相容），每填一次就是獨立的一把、沒有等級。
> **現在兩張表都沒有任何一列填它，新的被動武器不要再用。**

---

## 3. 來源與疊加

`Scripts/Weapon/PassiveWeaponSet.cs` 每次重算：

```
① 工坊模擬／劇情覆寫的武器是被動型   ← 工坊 Play 中才調得到浮游；夢境武器也能給被動。**背包武器欄不算**（見下）
② 被動武器效果：全身效果等級（裝備內建效果＋鑲的珠子，PlayerAbilities.Levels）＋血統 Effects
   同一種效果等級相加 ⇒ 一把；總等級（封頂 MaxLv）−1 ＝ 多射幾道
③ 舊欄 PassiveWeaponIds（相容）
每一把 → WeaponManager.AbilityResolver（吃珠子）→ 加道數 → 玩家專屬拷貝 → WeaponFamiliar 一組
```

- **被動武器不能裝在武器欄**（作者 2026-10-01 拍板）：道具列的 `WeaponID` 指到被動型武器時 `PlayerController.OnInventoryChanged` 印警告並視為空手。
- **吃的是全身的效果，全身不含雙武器的待命那把**（作者 2026-12-03 確認，規則沒變）。改制後攻擊類珠子只能鑲在武器上，
  所以實際上＝吃**手上那把武器**的武器珠：武器 A 有平行珠 ⇒ 切到 A 時水珠再多一道，切回沒有的 B 又少一道。
  有效性仍過 `WeaponModeSpec.IsEffective`（Familiar 吃：群環／環距／疾發／銳利／須彌／遠射／平行＋一般子彈那套；聚氣、連擊無效）。
- **不存檔**：清單完全由表與裝備推導。裝備自帶的效果存在那一件的 `ItemInstance.affixes` 裡（跟其他內建效果一樣）。
- 不同種的被動武器效果各出一組；多組同軌道時每組相位錯開 `360 ÷ (本體數 × 組數)`。

---

## 4. 執行：三個掛點

| 檔案 | 角色 |
|---|---|
| `Weapon/PassiveWeaponSet.cs` | 收集來源、解析、簽章比對（`NeedsRebuild`／`Rebuild`）、`Describe()` 除錯 |
| `Weapon/WeaponFamiliar.cs` | **一個元件管多組**：每把浮游武器＝一個 `Group`（本體／冷卻／輪替／相位）；`Sync(清單)` 依序對齊、外型沒變不重生、冷卻沿用 |
| `PlayerController` | `PassiveWeapons`（清單；`CanRunPassive` 為 false 回空）、`SyncPassiveWeapons`（簽章比對）、`TickPassiveWeapons`（在 `HandleFiring` **開頭**、所有 guard 之前推進）、`FireFamiliarShot`（真的射那一下） |
| `Weapon/WeaponModeSpec.cs` | `ModeSpec.Passive` 旗標＋`IsPassive(mode)`；**新增一種被動型模式只要在 `BuildModes` 對它 `.AsPassive()`** |

### 重算時機＝每幀比三個值

`PlayerController.SyncPassiveWeapons` 比對 **背包 `LoadoutVersion`＋血統 Id＋`GetCurrentWeapon()` 參照**，任一變了才重收集。
刻意不在 `BloodlineSystem`／`WeaponManager` 各加事件：來源的變動路徑太多（換裝備、改珠子、喝藥、夢境覆寫、讀檔、工坊每幀改值），比對最不會漏。
重算本身便宜（幾個字典查找＋`Resolve`）。

### `CanFire` vs `CanRunPassive`

| | 條件 | 誰看 |
|---|---|---|
| `CanFire` | 有**主動**武器 ＋ 地圖沒禁武。**當前武器是被動型（只會來自工坊模擬／劇情覆寫）⇒ false**（視為空手：按攻擊鍵沒反應、不轉身） | 主動發射 guard、轉身 |
| `CanRunPassive` | 活著 ＋ 地圖沒禁武。**不要求有主武器** | `PassiveWeapons` |

背包開著時本體仍在、只是不射（發射節奏只在 `HandleFiring` 推進，與主武器一致）；卸下裝備、進禁武地圖、死亡、換血統，本體由 `WeaponFamiliar.LateUpdate` 每幀自問清單、當場收掉。

教學「補一發」（`RequestFireOnce`）**不算**被動的射擊——那個機制在等玩家「出手」。

---

## 5. 怎麼加一個新的被動武器（零程式）

1. `RecipeTable.csv` 加一列，`Mode=Familiar`（或之後的其他被動型模式），填好節奏／索敵／子彈欄（見 [RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈Familiar 浮游〉）。
2. `WeaponTable.csv` 加一列指向它，填本體三欄 `FamiliarVfxId`（必填、那列 VfxTable 要 `Loop=1`、`Duration=-1`）／`FamiliarSize`／`FamiliarSpin`。
3. 開 **武器工坊**（`Project Tools → 武器工坊`）選它、Play 中調到滿意、存回 CSV——工坊模擬的被動武器會以「當前武器」身分進清單（§3 ①），本體立刻看得到。
4. `GemTable.csv` 加一列效果：`Calc`＝`Level`、`Attribute`＝`PassiveWeapon`、`Target`＝它能出現的部位、`Lv1`／`PerLv` 填 1、`MaxLv` ≤ 16、`PassiveWeaponID`＝第 2 步那把武器。
5. 決定誰帶著它：某件裝備的 `ItemTable.InnateFx`（`效果ID@1`）、某個血統的 `BloodlineTable.Effects`（`效果名:1`）、或出一顆珠子（ItemTable 能力珠列的 `GemID`）。

要做「新的被動型模式」（不是浮游）：`WeaponModeSpec.BuildModes` 加模式並 `.AsPassive()`，執行端比照 `WeaponFamiliar` 接在 `TickPassiveWeapons`——清單那層不用動。

---

## 6. 怎麼測（實機）

1. 作弊面板（L）「給道具」輸入 ID **503** 應龍護身符（⚠ 要**新給一件**：改版前拿到的舊護身符身上沒有內建效果，不會有水珠）＋任一把主動武器。
2. tooltip 顯示「良品 應龍護身符」、特殊能力「應龍水珠 Lv1」。裝備它 → 身邊兩顆水珠自動射、每次一道；左鍵照樣用主武器。
3. 卸下主武器只留護身符 → 水珠照射、按左鍵不轉身。
4. 喝到應龍（血統 62）→ 沒戴護身符時身邊**沒有水珠**（2026-12-28 移除自帶）；戴著護身符一樣是一組兩顆、每次一道。
5. 手上武器鑲**平行珠** → 水珠再多一道；按 Q 切到沒有平行珠的另一把 → 少一道。
6. 進禁武地圖／開背包／死亡：本體收掉或停火。
7. 工坊選 72 調 `OrbitalCount`／`FamiliarSize` → Play 中即時變。

---

## 7. 已知缺口

- [ ] 未編譯未實測（2026-10-01）。
- [ ] 不同組之間不互相錯開（只在組內錯開），四顆水珠偶爾會同幀出兩發。
- [ ] 被動武器的來源（「血統 應龍」「護身符 應龍水珠」）目前只在 `PassiveWeaponSet.Describe()`，沒接到任何 UI／tooltip。

---

*建立於 2026-10-01：浮游從「當前武器的一種 Mode」解耦成被動武器（同日拍板：被動武器不能裝武器欄）；`PassiveWeaponIds` 掛載欄（ItemTable／BloodlineTable）；`PassiveWeaponSet`；`WeaponFamiliar` 多組化；道具 72（武器型的應龍水珠）移除、新增 503 應龍護身符、應龍血統 62 附帶。WeaponTable 72 應龍水珠仍是被動武器的本體定義。*
