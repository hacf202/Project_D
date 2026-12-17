# BẢN QUY TẮC SẢN XUẤT & TIÊU CHUẨN LẬP TRÌNH GAME (UNITY 6 — 2D)
**Dự án:** Project_D — Hybrid Survivor x Dungeon Crawler (Vampire Survivors x Soul Knight)  
**Nền tảng mục tiêu:** Mobile (Android / iOS, màn hình dọc)  
**Phiên bản Engine:** Unity 6 (URP 2D)  
**Asset Pipeline đối tác:** `D:\AssetGame123` (Pixel Art 2D Outlineless)

---

## I. QUY TRÌNH 5 CHẶNG BẢN 2D & TƯ DUY KIẾN TRÚC

### 1. Ma Trận Phân Luồng (`[Fast-Track]` vs `[Full Pipeline]`)
- **`[Fast-Track]`:** Chỉ áp dụng cho sửa text UI, typo, tinh chỉnh giá trị Inspector, hoặc vá lỗi cục bộ không đổi cấu trúc (làm thẳng → kiểm tra Compile/Console/`Play Mode` → xong).
- **`[Full Pipeline]`:** Bắt buộc khi thêm/sửa **cơ chế Combat (damage/cooldown/hitbox/effect), Progression/Tier/Ability, Economy/Save-Load, Scene flow, hoặc đồng bộ Asset/Prefab mới**.

### 2. Quy Trình 5 Chặng (End-to-End 2D Pipeline)
1. **Chặng 1 — Explore & Soul (`Spec 1 trang` + Mẫu thử):**
   - Viết Spec tối đa 1 trang: (1) Trải nghiệm & cảm giác tay mong muốn, (2) Data input/output (`ScriptableObject`, Events), (3) File tác động, (4) Tiêu chí nghiệm thu. Nếu có art/UI mới từ `AssetGame123`, duyệt mẫu tĩnh trước (**Gate 1**).
2. **Chặng 2 — Core vs Render (`Pure C# Core` + `Zero-GC` Gate):**
   - Tách **Pure C# Core** (công thức sát thương, điều kiện nâng Tier, ability modifier, cooldown, state machine) khỏi **Unity View/Render** (`SpriteRenderer`, `SimpleSpriteStripAnimator`, `ParticleSystem`, `TMP_Text`, `Collider2D`) cho mọi module/tính năng mới; không bắt buộc đại tu code `MonoBehaviour` cũ đang chạy ổn trừ khi được yêu cầu.
   - Đưa toàn bộ thông số cân bằng ra `ScriptableObject`; ưu tiên **EditMode Unit Tests** cho logic Core thuần.
3. **Chặng 3 — Octalysis & Systems Debate (Phản biện trước khi dựng full):**
   - Với tính năng ảnh hưởng Combat/Meta/Progression, tự phản biện theo 8 Core Drives của Octalysis và 3 câu hỏi bắt buộc: *(1) Có tạo meta 1 lựa chọn phá cân bằng không? (2) UX 1 tay màn dọc có thoáng và rõ không? (3) Thêm tướng/lính/phòng mới có tuân thủ Open-Closed (chỉ thêm SO/data, không sửa code lõi) không?* → **Chốt Gate 3**.
4. **Chặng 4 — Build, Asset Sync & Polish:**
   - Dựng code, Prefab, Game Feel (Hit-stop, Telegraph cảnh báo đòn nguy hiểm, Particle, Sound, Sync từ `D:\AssetGame123` theo đúng **Asset Contract**: `cell_size`, `ppu`, `pivot`, `BoxCollider2D` size/offset, `sortingOrder` cao hơn nền/tường).
   - **Chống Prefab/Scene Drift:** Mọi tool Visual Sync bắt buộc cập nhật cả **Prefab gốc**, **Scene liên quan** (`Lobby.unity`, `InGame.unity`), **Tile Palette / Tile assets**, và cả **unpacked instances** lẫn **nested prefabs**.
5. **Chặng 5 — 3-Round Red Team (Tách Người làm / Người chấm):**
   - Để tuân thủ kỷ luật token toàn cục, chỉ mở subagent `read-only` chấm tối đa 3 vòng cho các tác vụ `[Full Pipeline]` thay đổi hệ thống cốt lõi hoặc đa module lớn; tác vụ vừa/nhỏ dùng checklist 3 bước trong cùng lượt:
     - **Vòng 1 (Kỹ thuật & Drift):** Zero-GC `Update()`, `NonAlloc` physics, `ObjectPool`, race condition (`Awake`/`Start`), **quét GUID/asset cũ còn sót trong `Assets/_Project`** (`*.prefab`, `*.unity`, `*.asset`), Compile `0` lỗi/cảnh báo.
     - **Vòng 2 (Thị giác & UX Mobile):** Ảnh/Game View kiểm tra `sortingOrder`, hitbox khớp sprite, không che UI/màn dọc, đúng chuẩn padding mobile (`0/4/8px`).
     - **Vòng 3 (Gameplay & Edge Cases):** Chạy EditMode Unit Tests + `Play Mode` qua Unity MCP trên scene mục tiêu (`Lobby.unity`, `InGame.unity`, `CombatTestSandbox.unity`), kiểm tra chuyển phòng/reset trạng thái. Đạt **0 Blocker / 0 Major** mới bàn giao.

### 3. Tiêu Chuẩn Kiến Trúc & Mobile First (Bắt buộc mọi chặng)
- **Composition over Inheritance** & **ScriptableObject-Driven Design** & **Observer Events**.
- **Zero Allocation trong `Update()` / `FixedUpdate()`:** Không `new List/Array/string`, không `GetComponent`, không `FindObjectOfType`.
- **Object Pooling & Physics NonAlloc:** Bắt buộc dùng pool cho quái, đạn, VFX, damage text, Exp gem, audio; dùng `Physics2D.OverlapCircleNonAlloc` / `RaycastNonAlloc`.
- **Target 60 FPS & Safe Area:** Thiết lập `Application.targetFrameRate = 60` và đảm bảo UI gọn trên màn hình dọc có tai thỏ.

---

## II. ĐẶC TẢ TÍNH NĂNG TRÒ CHƠI (CORE GAME MECHANICS)

Sự kết hợp giữa 2 phong cách chơi kinh điển:
1. **Cơ chế Phòng Hầm Ngục (Soul Knight Style)**:
   - Bản đồ chia thành các phòng (Room Grid).
   - Khi vào phòng: Cửa đóng sập, rào chắn kích hoạt, kích hoạt wave quái.
   - Hoàn thành phòng: Mở cửa, xuất hiện rương thưởng / bùa lợi / cổng dịch chuyển sang phòng tiếp theo hoặc phòng Boss.
2. **Cơ chế Sinh Tồn & Xả Đạn (Vampire Survivors Style)**:
   - Di chuyển bằng Virtual Joystick mượt mà, tự động tìm mục tiêu & khai hỏa (Auto-Aim / Auto-Cast).
   - Số lượng quái đông đảo (Swarm Mob), rớt ngọc kinh nghiệm (Exp Gems) có cơ chế nam châm hút.
   - Thăng cấp giữa trận: Dừng thời gian (Pause Game), xuất hiện giao diện chọn 1 trong 3 nâng cấp ngẫu nhiên.
3. **Cảm Giác Đánh & Độ Trọng Lượng ("Juice" / Game Feel)**:
   - **Hit-Stop (Micro-freeze)**: Khựng hình 0.03 - 0.05s khi đòn đánh mạnh trúng đích.
   - **Flash White on Hit**: Quái nháy trắng 1 frame báo hiệu nhận sát thương.
   - **Camera Shake**: Rung lắc camera nhẹ khi nổ hoặc chịu sát thương lớn.
   - **Knockback chọn lọc:** Dùng lực đẩy cho đòn nặng/kỹ năng đặc biệt của phe người chơi (không gắn đẩy lùi mặc định vào đòn thường của quái gây khó chịu khi di chuyển).
4. **Meta-Progression & Lưu Trữ (Save/Load System)**:
   - Thu thập vàng/ngọc trong trận đấu để nâng cấp chỉ số vĩnh viễn trong sảnh (Lobby) hoặc mở khóa nhân vật/vũ khí mới.

---

## III. QUY CHUẨN TỔ CHỨC DỰ ÁN & MÃ NGUỒN UNITY 6

### 1. Cấu Trúc Thư Mục Chuẩn (`Assets/_Project/`)
Tất cả tài nguyên tự viết phải nằm trong thư mục `_Project` để không lẫn với các Asset/Plugin bên thứ 3:
```text
Assets/
└── _Project/
    ├── Art/                (Sprites, UI Icons, Animations, Materials)
    ├── Audio/              (SFX, BGM)
    ├── Prefabs/            (Player, Enemies, Projectiles, UI, Rooms)
    ├── Scenes/             (Boot, Lobby, Dungeon)
    ├── ScriptableObjects/  (Weapons, Enemies, Upgrades, GameEvents)
    └── Scripts/
        ├── Core/           (Bootstrapper, GameStateManager, ObjectPooler, Safe Area)
        ├── Player/         (PlayerController, PlayerStats, Movement)
        ├── Combat/         (Weapons, Projectiles, HealthSystem, DamageSystem)
        ├── Enemies/        (EnemyAI, EnemySpawner, WaveManager)
        ├── Dungeon/        (RoomController, Door, DungeonGenerator)
        ├── Upgrades/       (UpgradeManager, UpgradeDataSO, CardUI)
        ├── UI/             (HUD, Joystick, LevelUpUI, GameOverUI)
        └── Audio/          (AudioManager, SoundPool)
```

### 2. Quy Tắc Code C#
- **Naming Conventions**:
  - `PascalCase` cho Tên Class, Struct, Enum, Public Method, Public Property.
  - `_camelCase` cho Private Field (Ví dụ: `[SerializeField] private float _moveSpeed;`).
  - Hậu tố định danh rõ ràng: `PlayerController`, `WeaponDataSO`, `EnemySpawner`, `RoomController`.
- **Unity 6 Features**:
  - Sử dụng Unity New Input System (`UnityEngine.InputSystem`).
  - Sử dụng `Awaitable` hoặc Coroutine an toàn vòng đời (hủy khi object bị disable/destroy).
  - Tận dụng URP 2D Renderers & Sprite Unlit Shader cho hiệu năng tối đa.

---

## IV. LỘ TRÌNH MODULE TÍNH NĂNG CỐT LÕI (7 PHÂN HỆ)

- **Giai đoạn 1: Nền tảng Core, Input & Điều khiển Mobile**
  - Cấu trúc thư mục `_Project`.
  - `Bootstrapper`: Thiết lập Mobile (60 FPS, SleepTimeout, Safe Area).
  - New Input System + Virtual Joystick cho Mobile (hỗ trợ cả Keyboard test trên Editor).
  - `PlayerController` mượt mà (Rigidbody2D, State di chuyển, Flip sprite theo hướng).

- **Giai đoạn 2: Hệ thống Auto-Aim & Framework Object Pooling Tối Ưu**
  - Xây dựng hệ thống Object Pooling hiệu năng cao, linh hoạt.
  - Cơ chế Auto-Aim (quét mục tiêu gần nhất bằng `Physics2D.OverlapCircleNonAlloc`).
  - Vũ khí cơ bản đầu tiên: Tự động bắn đạn bay thẳng, xử lý vòng đời của đạn qua Pool.

- **Giai đoạn 3: Swarm Enemy AI & Hệ thống Wave Spawner**
  - Quái vật cơ bản bám đuổi người chơi, tối ưu vật lý cho số lượng lớn.
  - Spawner sinh quái theo nhịp hoặc theo wave phòng hầm ngục.
  - Cơ chế Pool quái để không lag khi spawn hàng chục con cùng lúc.

- **Giai đoạn 4: Hệ thống Combat, Game Feel & Rớt Ngọc Exp**
  - `HealthSystem` & `DamageSystem` tách rời, tái sử dụng cho cả Player lẫn Enemy.
  - Cảm giác đánh (Game Feel): Hit-stop, Flash White, Knockback, Floating Damage Text.
  - Rớt ngọc kinh nghiệm, cơ chế nam châm hút ngọc (Magnet/Lerp).

- **Giai đoạn 5: Hệ thống Lên Cấp (Level Up) & Thẻ Nâng Cấp (Upgrade Cards)**
  - Tích lũy Exp -> Tăng cấp.
  - Tạm dừng thời gian game (Pause via Game State Machine).
  - Bốc ngẫu nhiên 3 thẻ bài nâng cấp từ `ScriptableObject UpgradeData`.
  - Áp dụng hiệu ứng nâng cấp (tăng tốc độ bắn, tăng đạn, tăng sát thương).

- **Giai đoạn 6: Cơ chế Phòng Hầm Ngục (Soul Knight Room Mechanics)**
  - `RoomController`: Trạng thái phòng (Chưa kích hoạt -> Đang chiến đấu -> Đã dọn sạch).
  - Hệ thống cửa phòng (Door System): Khóa cửa khi chiến đấu, mở cửa khi hết quái.
  - Camera Transition: Di chuyển camera mượt mà sang phòng tiếp theo (Cinemachine Confiner).
  - Rương thưởng / Cổng dịch chuyển.

- **Giai đoạn 7: UI/UX, Audio Pool, Meta-Progression & Build Hoàn Thiện**
  - Hệ thống âm thanh `AudioManager` tối ưu pool.
  - Sảnh (Lobby) & Hệ thống Nâng cấp vĩnh viễn (Save/Load JSON / PlayerPrefs).
  - Tối ưu hóa Build Android APK (Profiler, Draw Calls, Compression).
