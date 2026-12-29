# ep01〈年・跨年〉GPT 出圖 prompt 紀錄

ChatGPT「燃燈劫」專案內對話「宴席漫畫插圖」：
https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b3216aa-16dc-83ee-809d-de6f8a9ee49e

參考圖：`ref_Nian.jpg`（`ArtSource/Chibi/Gluttonborn/Nian.png` 貼白底、縮到 1024），只在第一則訊息上傳一次，後面幾格在同一對話接著出。

額度：共用 6 張（試畫 1 張作廢、第 1 格重出 1 張、正式 4 張）。

---

## 試畫（作廢）
GPT 照指示畫了「空白對話框」，但左上那個框會跟中文直書旁白搶位置 → 之後一律不畫任何對話框。

## 第 1 格 v1（`gpt/p1_v1_foodblocked.png`，作廢）
> New version of panel 1, same character and style as the attached reference. IMPORTANT CHANGES: NO speech bubbles at all, and absolutely no text, letters, numbers or symbols anywhere. Composition: place Nian in the RIGHT two-thirds of the square; the LEFT third must be calm, simple background only (wooden wall and one warm yellow lantern), no characters or props there, because a vertical caption will be added there later. Keep the top area above Nian's head fairly open too. Scene: cozy night banquet, wooden table full of dishes in front, warm yellow lanterns (no red decorations, no firecrackers). Nian lifts a big wooden wine barrel over his head with BOTH claws and pours wine into his upper mouth, cheeks flushed, happy and rowdy. Square 1:1.

問題：下方一整排飯菜，英文橫式旁白放下方會遮住。

## 第 1 格 v2（`gpt/p1.png`，採用）
> Redo panel 1 (the banquet panel where Nian pours the wine barrel into his mouth). Keep the same Nian character exactly, same pose idea, same style, same warm banquet room. NO speech bubbles and absolutely no text, letters, numbers or symbols. NEW COMPOSITION RULES (captions will be added later, so these zones must contain only plain background): 1) LEFT third: plain wooden wall only. 2) BOTTOM strip (lowest 22% of the image, full width): plain empty wooden floor only, no dishes, no table, no props. 3) Top area above Nian's head: open ceiling. Move the table with the dishes (roast chicken, dumplings, soups) to the middle ground behind / beside Nian on the right so the food is still clearly visible above the bottom strip. Nian stands in the right two-thirds, his feet above the bottom strip. Square 1:1.

## 第 2 格（`gpt/p2.png`）
> Panel 2 of the same comic. Same Nian character (exactly as reference), same thick-outline cartoon style, same banquet room (wooden walls, warm yellow lanterns, no red decorations). NO speech bubbles and absolutely no text, letters, numbers or symbols. Composition: Nian in the RIGHT two-thirds; the LEFT third is calm plain background only (wooden wall), nothing else there. Keep the upper-right corner open (night window background) with no objects. Medium close-up: Nian is tipsy, cheeks flushed, sitting and hugging the big wooden wine barrel to his chest, his mane and ears perked up, head tilted with a curious puzzled look, eyes turned toward the upper-right corner as if he just heard a voice from off-screen. Square 1:1.

## 第 3 格（`gpt/p3.png`）
> Panel 3 of the same comic. Same Nian character (exactly as reference), same thick-outline cartoon style, same banquet room. NO speech bubbles and absolutely no text, letters, numbers, sound-effect lettering or symbols. This panel uses the full frame (no empty left area needed). Moment: midnight, huge fireworks burst outside the window and strings of red firecrackers explode with sparks and smoke, the whole scene flooded with red and gold light. Nian is struck with terror: his whole mane bristles and explodes outward, his body frozen stiff and turned pale grey like a stone statue, eyes blank white circles, mouth wide open, comic shock lines around him. The wooden wine barrel is slipping out of his claws, falling mid-air with wine splashing. Leave some open sky area in the upper-left and upper-right for sound effects that will be added later. Square 1:1.

## 第 4 格（`gpt/p4.png`）
> Panel 4 (final) of the same comic. Same Nian character design (exactly as reference, normal brown colors again, not grey), same thick-outline cartoon style. NO speech bubbles and absolutely no text, letters, numbers or symbols. Composition: the LEFT third is calm plain background only (wooden wall), nothing else there; the scene is in the right two-thirds. Scene: a dim room next to the banquet hall, faint red firework glow through a small window. A tall wooden wardrobe that is far too small for Nian: he has squeezed himself inside, the door won't close, his curly dark brown mane and bone spikes bulge out of the door gap, one big teary eye peeks out through the crack, one claw trembles gripping the door edge, little shiver lines around the wardrobe. On the floor in front lies the overturned wooden wine barrel with spilled wine. Funny and pitiful mood. Keep the bottom-right corner simple. Square 1:1.

> 註：第 2～4 格出圖時還沒有「下方 22% 留白」規則，剛好下方沒有重要東西才沒出事；之後每格都要照 `ArtSource/Comics/COMIC_GUIDE.md` 第 5 節留白。

> 2026-12-28 搬到 `ArtSource/Comics/work/`。文中標「作廢」「舊版」的圖（檔名含 `_v1`、第 2 篇的 `gpt/p1.png`、`script_v1.json`）沒有進 git，只留在作者 Mac 的 `TempImage/comic_work/`。
