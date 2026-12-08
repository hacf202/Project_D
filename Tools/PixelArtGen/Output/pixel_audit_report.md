# BAO CAO KIEM TRA SPRITE (PIXEL ART PIPELINE QA)
Thoi gian: 22:38:04 5/12/2026
Tong so frame quet: 10

## 1. CAC ANH CO CANH BAO / LOI KY THUAT TU DONG
- Khong phat hien loi pixel tu dong nao (ALL_OK = True).

## 2. BANG CHI TIET AUDIT TUNG FRAME
| Frame | Size | Clip | Comps | Stray | Colors | YMax | Status |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| GoldCoin_icon | 32x32 | 0 | 1 | 0 | 5 | 25 | PASS |
| Blacksmith_idle_01 | 32x32 | 0 | 1 | 0 | 17 | 29/29 | PASS |
| Blacksmith_idle_02 | 32x32 | 0 | 1 | 0 | 17 | 29/29 | PASS |
| Blacksmith_idle_03 | 32x32 | 0 | 1 | 0 | 17 | 29/29 | PASS |
| Blacksmith_idle_04 | 32x32 | 0 | 1 | 0 | 17 | 29/29 | PASS |
| Blacksmith_hammer | 32x32 | 0 | 1 | 0 | 7 | 29/29 | PASS |
| DungeonGate_idle_01 | 48x48 | 0 | 1 | 0 | 10 | 44/44 | PASS |
| DungeonGate_idle_02 | 48x48 | 0 | 1 | 0 | 10 | 44/44 | PASS |
| DungeonGate_idle_03 | 48x48 | 0 | 1 | 0 | 10 | 44/44 | PASS |
| DungeonGate_idle_04 | 48x48 | 0 | 1 | 0 | 10 | 44/44 | PASS |

## 3. KIEM TRA DONG BO (diff_px == 0)
- Blacksmith_idle_01 vs Blacksmith_idle_strip[0]: diff_px = 0
- DungeonGate_idle_01 vs DungeonGate_idle_strip[0]: diff_px = 0
