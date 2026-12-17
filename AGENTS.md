---
description: Quy trình sản xuất 5 chặng bản 2D và tiêu chuẩn Unity 6 Mobile-First cho dự án Project_D.
---
# Project_D — Production Pipeline & Unity 6 Rules

Mọi thay đổi mã nguồn, Prefab, Scene và Asset đồng bộ từ `D:\AssetGame123` trong workspace `Project_D` bắt buộc tuân thủ tài liệu quy chuẩn tại [game_dev_mentor.md](.agents/rules/game_dev_mentor.md) và [PROJECT_RULES.md](Docs/PROJECT_RULES.md).

## Tóm tắt nhanh
1. **Phân luồng:** `[Fast-Track]` cho sửa nhỏ cục bộ (text, typo, tinh chỉnh Inspector); `[Full Pipeline]` cho mọi thay đổi Combat, Progression/Tier/Ability, Economy/Save-Load, Scene flow hoặc đồng bộ Asset/Prefab mới.
2. **5 Chặng 2D:** `Explore & Soul (Spec 1 trang + Gate 1)` → `Core vs Render (Pure C# Core + SO + EditMode Test)` → `Octalysis Debate (Gate 3)` → `Build, Asset Contract Sync & Polish (chống Unpacked Prefab/Scene Drift)` → `3-Round Red Team (mặc định self-audit 3 vòng theo checklist; chỉ tách subagent read-only cho thay đổi hệ thống cốt lõi/đa module lớn để giữ kỷ luật token: Zero-GC & quét GUID cũ → Thị giác/UX Mobile → Unit Test & Unity Play Mode)`.
3. **Kỷ luật cốt lõi:** Zero-GC trong `Update()`, Object Pooling, `NonAlloc` Physics2D, mở rộng theo Open-Closed bằng `ScriptableObject`.
