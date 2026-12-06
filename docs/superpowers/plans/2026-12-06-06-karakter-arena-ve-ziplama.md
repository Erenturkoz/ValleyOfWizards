# Plan 6 — Karakterler, zindan arenası ve çift zıplama: Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Kapsül oyuncuları animasyonlu KayKit Mage'e, kuklaları iskeletlere, düz arenayı zindan görünümüne çevirmek ve zıplama + çift zıplama eklemek.

**Architecture:** Görsel modeller yalnız görüntüdür; kapsül collider, vuruş alanları ve engel kutuları aynı kalır. Animasyon, her istemcide modelin bulunduğu nesnenin hareketinden ve var olan olaylardan türetilir (ek ağ verisi yok). Zıplama, tahminli motorun `[Replicate]`/`[Reconcile]` akışına eklenir; hava hakları saf C# kuralında.

**Tech Stack:** Unity 6.3 URP, FishNet 4.7.4, Input System, Cinemachine 3, KayKit (CC0) FBX.

**Spec:** `docs/superpowers/specs/2026-12-06-06-karakter-arena-ve-ziplama-design.md`

## Global Kısıtlar

Plan 1–5 kısıtları geçerli (`CLAUDE.md` → Conventions). Ek olarak:

- Tahmin edilen durum yalnız `[Replicate]` içinde değişir, `[Reconcile]`'da geri yüklenir; zaman tik sayısıyla ölçülür.
- Kapsül collider (`CharacterController`), `CameraTarget` yeri, büyü isabet alanları ve engel çarpışma kutuları **değişmez**.
- Zıplama değerleri (`MovementSettings`, alan başlangıç değerleri): `JumpHeight = 1.2f`, `DoubleJumpHeight = 1.0f`, `AirControl = 0.6f` (havada yatay ivme/hız çarpanı), `CoyoteTime = 0.1f`, `JumpBufferTime = 0.1f`. Havada en fazla **1** ek zıplama ve **1** atılma; ikisi de yalnız yere değince yenilenir. Havada atılma süresince dikey hız 0'da tutulur.
- Kilitli (donmuş vb.) iken zıplama ve atılma yok, yerçekimi sürer. Yavaşlama zıplama yüksekliğini etkilemez.
- Tuşlar: **Space = `Jump`**, **Shift (Left Shift) = `Dodge`**.
- Paket kaynakları (açılmış klasörler): `%USERPROFILE%\Downloads\KayKit_Adventurers_2.0_FREE\KayKit_Adventurers_2.0_FREE`, `...\KayKit_Skeletons_1.1_FREE\KayKit_Skeletons_1.1_FREE`, `...\KayKit_Dungeon_Pack_1.1_FREE\KayKit_Dungeon_Pack_1.1_FREE`, `...\KayKit Character Animations 1.2`. Projeye yalnız kullanılan dosyalar `Assets/ThirdParty/KayKit/<Paket>/` altına kopyalanır; `fbx(unity)` sürümü varsa o.
- Klipler (Rig_Medium, Mage ve iskeletler ortak): `Rig_Medium_General.fbx` → `Death_A, Death_B, Hit_A, Hit_B, Idle_A, Idle_B, Spawn_Air, Spawn_Ground, Throw, Use_Item, …`; `Rig_Medium_MovementBasic.fbx` → `Jump_Full_Long, Jump_Full_Short, Jump_Idle, Jump_Land, Jump_Start, Running_A, Running_B, Walking_A, Walking_B, Walking_C`.
- Class renkleri `ClassPalette`'ten (Ateş `#E5533D`, Buz `#4FA3E8`, Fırtına `#F2C94C`); yalnız şapka + cübbe boyanır.
- Performans: meşale ışıkları gölgesiz, en fazla 6; süsler `StaticEditorFlags.BatchingStatic`.
- `CREDITS.md`: her KayKit paketi bir satır, lisans CC0, kaynak `kaylousberg.itch.io`.

## Rota

| Görev | İş | Worker | Dalga |
|---|---|---|---|
| 1 | Zıplama, çift zıplama, havada atılma, tuşlar | GPT Astra | 1 |
| 2 | KayKit içe aktarma, içe aktarma ayarları, CREDITS | Sonnet `unity-implementer` | 1 |
| 3 | Mage prefab'ı, class dokuları, Animator, animasyon sürücüsü | Opus | 2 |
| 4 | Zindan arenası | Sonnet `unity-implementer` | 2 |
| 5 | İskelet kuklalar | Sonnet `unity-implementer` | 3 |
| 6 | Lobi vitrini (büyücüler) | Sonnet `unity-implementer` | 3 |
| 7 | (İsteğe bağlı) Character Animations 1.2 aktarımı | Opus | 3 |

Builder sahipliği: `PlayerPrefabBuilder` = Görev 3; `ArenaDevSceneBuilder` = Görev 4; `DummyPrefabBuilder` = Görev 5; yeni `*Setup.ConfigureScene()` çağrılarını şef bağlar.

## Review Focus

1. **Yeniden oynatmada zıplama:** düzeltme (reconcile) bir zıplamanın ortasına denk gelince karakter iki kez zıplamamalı ve hava hakkı geri gelmemeli. → Görev 1 testi `AirRules_ReplayFromSnapshot_IsDeterministic`.
2. **Alçak siperin (1,2 m) üstüne inmek:** üstüne inen oyuncu "yerde" sayılmalı, hakları yenilenmeli, kenardan düşünce coyote payı çalışmalı. → Görev 1 testi `Landing_OnAnySurface_ResetsAirCharges` + `Coyote_AllowsJumpWithinWindowOnly`.
3. **Zıplama girdisinin kaybolması/çiftlenmesi:** tek basış = tek zıplama, menü açıkken basılan zıplama sonra gelmemeli. → Görev 1 testi `ConsumeJumpPressed_BlockedAndReplayRules` (PlayerInputReaderTests).
4. **Model ile kapsülün uyumsuzluğu:** model ayakları zeminde, boyu kapsülle uyumlu, isim etiketi ve duvar arkası gizleme bozulmamalı. → Görev 3 adımı: builder sonrası ölçü doğrulaması (`Assert` model bounds yüksekliği 1.6–2.2 m, alt sınır |y| < 0.05).
5. **Ölüm/kill görüntüsü:** ölen oyuncu despawn edilirken bırakılan donmuş kopya (HitFeedback stand-in) Mage modelini ölüm animasyonuyla göstermeli, T-poz değil. → Görev 3 adımı (play-test maddesi + stand-in Animator'ın `Death` tetiklenmesi).

---

### Task 1: Zıplama, çift zıplama, havada atılma

**Worker:** GPT Astra · **Dalga 1**

**Files:**
- Create: `Runtime/Movement/AirMoveRules.cs` (saf C#), `Tests/EditMode/Movement/AirMoveRulesTests.cs`
- Modify: `Runtime/Movement/MovementSettings.cs`, `Runtime/Player/NetworkPlayerMotor.cs`, `Runtime/Player/PlayerInputReader.cs`, `Input/PlayerControls.inputactions`, `Tests/EditMode/PlayerInputReaderTests.cs`

**Interfaces:**
- Produces:
  - `MovementSettings`: `JumpHeight`, `DoubleJumpHeight`, `AirControl`, `CoyoteTime`, `JumpBufferTime` (değerler Global Kısıtlar'da).
  - `struct AirMoveState { byte AirJumpsUsed; bool AirDodgeUsed; ushort TicksSinceGrounded; ushort JumpBufferTicks; }` ve `static class AirMoveRules`:
    - `AirMoveState Tick(AirMoveState s, bool grounded, bool jumpPressed, int coyoteTicks, int bufferTicks, out JumpKind jump)` — `enum JumpKind : byte { None, Ground, Air }`
    - `bool CanAirDodge(AirMoveState s, bool grounded)`, `AirMoveState ConsumeAirDodge(AirMoveState s, bool grounded)`
    - `static float LaunchVelocity(float height, float gravity)` = `sqrt(2 * height * -gravity)`
  - `PlayerInputReader.ConsumeJumpPressed()` (engel ve `_blockVersion` kuralları `ConsumeDodgePressed` ile aynı).
  - `NetworkPlayerMotor.MoveData.Jump` (bool); `ReconcileData` → `AirMoveState` alanları.
  - `NetworkPlayerMotor.IsGroundedVisual` (bool, son `Move` sonrası `CharacterController.isGrounded`) — Görev 3 isterse okur.

- [ ] **Step 1: Failing tests** (`AirMoveRulesTests`):
  - `GroundJump_FromGround_ReturnsGround` — grounded=true, jumpPressed → `JumpKind.Ground`, `AirJumpsUsed == 0`.
  - `AirJump_OnlyOnce_UntilLanding` — havada 1. basış `Air`, 2. basış `None`; yere değince tekrar `Air` mümkün.
  - `Coyote_AllowsJumpWithinWindowOnly` — yerden ayrıldıktan sonra `coyoteTicks` içinde basış `Ground` sayılır (hava hakkı harcanmaz), sonrası `Air`.
  - `JumpBuffer_FiresOnLanding` — inişten ≤ `bufferTicks` önce basılırsa yere değdiği tikte `Ground`; daha önce basılırsa hiçbir şey.
  - `Landing_OnAnySurface_ResetsAirCharges` — `AirJumpsUsed` ve `AirDodgeUsed` grounded=true tikinde sıfırlanır.
  - `AirDodge_OncePerAirtime` — `CanAirDodge` havada ilk true, `ConsumeAirDodge` sonrası false, yerde her zaman true.
  - `LaunchVelocity_ReachesHeight` — `LaunchVelocity(1.2f, -20f)` ≈ 6.928 (±0.001).
  - `AirRules_ReplayFromSnapshot_IsDeterministic` — aynı başlangıç durumu + aynı girdi dizisi iki kez oynatılınca aynı `JumpKind` dizisi ve son durum.
  - `PlayerInputReaderTests.ConsumeJumpPressed_BlockedAndReplayRules` — engelliyken false, engel açılınca önceden kuyruklanan basış gelmez, tek basış tek true.
- [ ] **Step 2:** Uygula. Motor: zıplama `[Replicate]` içinde; `JumpKind.Ground` → `_verticalVelocity = LaunchVelocity(JumpHeight)`, `Air` → `LaunchVelocity(DoubleJumpHeight)`; havada yatay hız `AirControl` ile; havada atılma `CanAirDodge` ile, süresince dikey hız 0. Kilitliyken `jumpPressed` ve atılma false. Sunucu kapısı mevcut atılma kapısı gibi: istemcinin bildirdiği hava zıplamasını sunucu kendi `AirMoveState`'iyle doğrular.
- [ ] **Step 3:** Girdi: `Jump` eylemi (`<Keyboard>/space`), `Dodge` bağlaması `<Keyboard>/leftShift`.
- [ ] **Step 4:** Şef testleri çalıştırır → PASS. MPPM'de iki istemci: zıplama, çift zıplama, siper üstüne çıkma, havada atılma; geri sarma yok.
- [ ] **Step 5: Commit** — `feat: add predicted jump, double jump and air dodge`

---

### Task 2: KayKit içe aktarma ve CREDITS

**Worker:** Sonnet `unity-implementer` · **Dalga 1**

**Files:**
- Create: `Editor/KayKitImporter.cs` (`public static void Import()` — dosyaları kopyalar, `AssetDatabase.Refresh`), `Editor/KayKitImportSettings.cs` (`AssetPostprocessor`)
- Create (kopya): `Assets/ThirdParty/KayKit/Adventurers/` (`Mage.fbx`, `staff.fbx`, `mage_texture.png`, `Rig_Medium_General.fbx`, `Rig_Medium_MovementBasic.fbx`), `Assets/ThirdParty/KayKit/Skeletons/` (`Skeleton_Minion/Warrior/Rogue/Mage.fbx`, `skeleton_texture.png`, kuklaların silahları gerekirse), `Assets/ThirdParty/KayKit/Dungeon/` (Görev 4'ün listesi: `floor_tile_large*.fbx`, `floor_tile_small*.fbx`, `wall*.fbx` (wall, wall_corner, wall_pillar, wall_half, wall_broken, wall_cracked, wall_arched), `pillar.fbx`, `pillar_decorated.fbx`, `column.fbx`, `box_*.fbx`, `crates_stacked.fbx`, `barrel_*.fbx`, `torch_mounted.fbx`, `torch_lit.fbx`, `banner_*_red/blue/yellow.fbx`, `chest.fbx` + paket dokuları), her paketin `License.txt`'si
- Modify: `CREDITS.md`

**Interfaces:**
- Produces: `KayKitPaths` sabitleri (`Editor/KayKitImporter.cs` içinde `public static class KayKitPaths`): `MageModel`, `StaffModel`, `MageTexture`, `RigGeneral`, `RigMovement`, `SkeletonModels` (string[]), `SkeletonTexture`, `DungeonFolder`.
- İçe aktarma ayarları: karakter ve rig FBX'leri **Generic** rig, `Mage.fbx` avatarı kaynak; animasyon FBX'leri aynı avatarı kopyalar (`CopyFromOther`); döngü: `Idle_*`, `Walking_*`, `Running_*`, `Jump_Idle` loop; diğerleri tek sefer. Malzemeler dışarı çıkarılmaz (builder kendi malzemelerini yapar). Zindan modelleri: rig yok, collider üretilmez, ölçek 1.

- [ ] **Step 1:** Importer'ı yaz; şef `Unity.exe -batchmode … -executeMethod BuyucuArena.Editor.KayKitImporter.Import` çalıştırır. Expected: dosyalar yerinde, hata yok, klip adları Global Kısıtlar'daki gibi görünür.
- [ ] **Step 2:** EditMode testi `KayKitAssetsTests.RequiredClipsExist` — `RigGeneral` ve `RigMovement` içinde `Idle_A, Walking_A, Running_A, Jump_Start, Jump_Idle, Jump_Land, Throw, Hit_A, Death_A, Spawn_Ground` adlı `AnimationClip`'ler var ve `Idle_A.isLooping`.
- [ ] **Step 3:** `CREDITS.md`: KayKit Adventurers 2.0, Skeletons 1.1, Dungeon Pack 1.1 (+ Görev 7 yapılırsa Character Animations 1.2), "Kay Lousberg — CC0".
- [ ] **Step 4: Commit** — `chore: import KayKit characters, skeletons and dungeon assets`

---

### Task 3: Mage oyuncu modeli ve animasyon

**Worker:** Opus · **Dalga 2**

**Files:**
- Create: `Editor/CharacterAnimatorBuilder.cs` (`public static AnimatorController LoadOrCreatePlayerController()`; `public static AnimatorController LoadOrCreateDummyController()` — Görev 5 kullanır), `Editor/ClassTextureBuilder.cs` (Mage dokusundan 3 class dokusu + malzeme), `Runtime/Player/PlayerAnimationDriver.cs`, `Runtime/Feedback/CharacterMotionSampler.cs` (saf C#: konum örneklerinden düzlem hızı, dikey hız, "havada çift zıplama" ve "atılma" olaylarını çıkarır), `Tests/EditMode/Feedback/CharacterMotionSamplerTests.cs`
- Modify: `Editor/PlayerPrefabBuilder.cs`, `Editor/FeedbackAssetBuilder.cs` (yalnız `ConfigurePlayer` gereken kadar), `Runtime/Feedback/HitFeedback.cs` (stand-in ölüm animasyonu), `Runtime/Spells/SpellWorld.cs` (yalnız istemci olayı)

**Interfaces:**
- Consumes: Görev 2 `KayKitPaths`; Plan 5 `PlayerAppearance` (`body`, `classMaterials`), `DamageFlash.renderers`, `StatusVisuals.tintRenderers`.
- Produces:
  - Animator parametreleri: `Speed` (float, m/s), `Grounded` (bool), `VerticalSpeed` (float), tetikler `DoubleJump`, `Dodge`, `Cast`, `Hit`, `Death`, `Spawn`.
  - `public static event Action<int> SpellWorld.CastVisualStarted` (caster ClientId) — her istemcide, her büyü atışında bir kez (sahibinde `PlayLocalCast`, diğerlerinde ilgili RPC'de).
  - `CharacterMotionSampler`: `void Push(Vector3 position, float time)`, `float PlanarSpeed`, `float VerticalSpeed`, `bool ConsumeDoubleJump()`, `bool ConsumeDodge()`.
  - `PlayerAppearance.body` artık Mage gövde renderer'ı; `classMaterials` = `ClassTextureBuilder` çıktısı (`Assets/_Project/Characters/Materials/MageClass{0,1,2}.mat`, mevcut `PlayerBodyClass*.mat` silinir ve referanslar güncellenir).

- [ ] **Step 1: Failing tests** (`CharacterMotionSamplerTests`): `PlanarSpeed_FromSamples` (2 m/0.5 s → 4), `DoubleJump_DetectedOnAirborneUpwardSpike`, `DoubleJump_NotOnGroundJump`, `Dodge_DetectedOnPlanarSpike` (hız ≥ MoveSpeed × 1.8 aniden), `NoiseBelowThreshold_NoEvents`.
- [ ] **Step 2:** Uygula. `PlayerPrefabBuilder`: kapsül görseli → `Graphics/Model/Mage` (+ sağ el kemiğine `staff`); renderer bağlantıları yenilenir; model ölçeği ve yüksekliği ayarlanır.
- [ ] **Step 3:** Animator: Locomotion blend (`Speed` 0 → Idle_A, ~2 → Walking_A, ≥4 → Running_A), Jump_Start → Jump_Idle → Jump_Land (`Grounded`/`VerticalSpeed`), `DoubleJump` = Jump_Start hızlı + `Model` pivotunda 0,35 s'lik 360° takla (kod), `Cast` = Throw (üst gövde maskeli katman), `Hit` = Hit_A (katkı/üst katman), `Death` = Death_A, `Spawn` = Spawn_Ground. Root motion kapalı.
- [ ] **Step 4:** `PlayerAnimationDriver` her istemcide `Graphics` konumunu örnekler (sahip dahil); `Grounded` için kısa aşağı ışın (zemin + engel katmanları); `Hit` `PlayerCombat.OnHitClient`'ten, `Cast` `SpellWorld.CastVisualStarted`'tan, `Spawn` `OnStartClient`'ta, `Death` stand-in'de.
- [ ] **Step 5:** Builder doğrulaması (Review Focus 4): `PlayerPrefabBuilder.Build` sonunda model bounds yüksekliği 1.6–2.2 m ve taban |y| < 0.05 değilse exception.
- [ ] **Step 6:** Şef: `KayKitImporter` → `PlayerPrefabBuilder` → `ArenaDevSceneBuilder`, testler PASS. Play-test: renkler, animasyonlar, hit-flash, donma rengi, ölüm kopyası.
- [ ] **Step 7: Commit** — `feat: replace player capsule with animated class-tinted mage`

---

### Task 4: Zindan arenası

**Worker:** Sonnet `unity-implementer` · **Dalga 2**

**Files:**
- Create: `Editor/DungeonDressing.cs` (`public static void Dress(Transform ground, Transform walls, Transform obstacles)`)
- Modify: `Editor/ArenaDevSceneBuilder.cs` (yalnız zemin/duvar/engel/ışık bölümleri ve `DungeonDressing.Dress` çağrısı)

**Interfaces:** Consumes Görev 2 `KayKitPaths.DungeonFolder`. Produces: yok.

**Davranış:** 70 × 70 m zemin taş karolarla; dört duvar zindan duvar parçaları + köşe sütunları (mevcut görünmez çarpışma kutuları kalır, renderer'ları kapanır); 6 yüksek engel → `pillar`/`pillar_decorated` (görsel, kutu ölçüsüne sığdırılır), 8 alçak engel (1,2 m) → `crates_stacked`/`box_*`/`wall_half` dizisi kutu ölçüsüne sığdırılır. Kenarlarda en fazla 6 `torch_mounted` (gölgesiz nokta ışık), varil ve bayrak (kırmızı/mavi/sarı) yalnız duvar diplerinde, oyun alanına girmeden. Ortam ışığı loş ama okunur; ana yönlü ışık kalır. Tüm süsler static. Eğitim alanı ve mesafe işaretleri korunur. Duvar arkası isim gizleme için engel katmanı aynı kalır.

- [ ] **Step 1:** EditMode testi `DungeonDressingTests.ObstacleCollidersUnchanged` — Dress sonrası `Obstacles` altındaki her `BoxCollider`'ın dünya merkezi ve boyutu Dress öncesiyle aynı (±0.001), süs nesnelerinde collider yok.
- [ ] **Step 2:** Uygula; şef sahneyi üretir, testler PASS.
- [ ] **Step 3: Commit** — `feat: dress the arena with dungeon pieces`

---

### Task 5: İskelet kuklalar

**Worker:** Sonnet `unity-implementer` · **Dalga 3**

**Files:**
- Modify: `Editor/DummyPrefabBuilder.cs`, `Runtime/Training/TrainingDummy.cs`
- Create: `Runtime/Training/DummyAppearance.cs`

**Interfaces:** Consumes `CharacterAnimatorBuilder.LoadOrCreateDummyController()` (Görev 3), `KayKitPaths.SkeletonModels`. Produces: `DummyAppearance : NetworkBehaviour` — `SyncVar<byte> Variant` (0–3, sunucu doğumda rastgele), istemcide ilgili iskelet modelini açar.

**Davranış:** Prefab dört iskeleti `Graphics/Model` altında taşır, yalnız `Variant` olanı açık. Idle_A döngü, isabette Hit_A, ölümde Death_A, yeniden doğuşta Spawn_Ground. DamageFlash/StatusVisuals/HitFeedback bağlantıları aktif iskeletin renderer'larına. Kapsül collider aynı.

- [ ] **Step 1:** Uygula; şef `DummyPrefabBuilder` → `ArenaDevSceneBuilder`, testler PASS.
- [ ] **Step 2: Commit** — `feat: turn training dummies into animated skeletons`

---

### Task 6: Lobi vitrini

**Worker:** Sonnet `unity-implementer` · **Dalga 3**

**Files:**
- Create: `Runtime/UI/LobbyShowcase.cs`, `Editor/LobbyShowcaseSetup.cs` (`ConfigureScene()`; şef bağlar)

**Interfaces:** Consumes `MatchDirector.LobbyEntries/Phase/EntriesChanged/PhaseChanged`, Görev 3'ün Mage görsel prefab'ı (`Assets/_Project/Characters/MageVisual.prefab` — Görev 3 bunu `PlayerPrefabBuilder` içinde ayrıca kaydeder) ve `classMaterials`, `SpectatorCamera` genel görünüm merkezi.

**Davranış:** Yalnız `Phase == Lobby`'de, arena merkezinde yay şeklinde en fazla 8 Mage, kamera genel görünümüne dönük, Idle_A; class değişince malzeme anında değişir; hazır olanlar kısa `Spawn_Ground`/el sallama yerine Use_Item oynatır (hazır değişiminde bir kez). Ağ nesnesi değil, istemci görseli; Countdown bitince kaybolur. Lobi paneli onları kapatmasın diye kadraj sağ/sol yarıya hizalanır.

- [ ] **Step 1:** Uygula; şef bağlar, testler PASS.
- [ ] **Step 2: Commit** — `feat: show lobby members as mages in the arena`

---

### Task 7 (isteğe bağlı): Character Animations 1.2 aktarımı

**Worker:** Opus · **Dalga 3** · **Zaman kutusu:** bir oturum; olmazsa şef "atlandı" kararı yazar.

Character Animations 1.2'deki dash ve zafer (`Cheer`) kliplerini Rig_Medium Mage'e Humanoid aktarımıyla taşımayı dene. Olursa `Dodge` tetiğine dash, maç sonu kazanana `Cheer` (yalnız Results ekranı arkasında yerel görsel). Olmazsa hiçbir dosya değişmez.

- [ ] **Step 1:** Dene; sonuç rapora.
- [ ] **Step 2 (başarılıysa):** Commit — `feat: add dash and cheer animations`

---

## Plan sonu: oyun testi

Şef: `KayKitImporter` → `UiAssetBuilder` → `PlayerPrefabBuilder` → `DummyPrefabBuilder` → `MainMenuSceneBuilder` → `ArenaDevSceneBuilder`, testler, tüm dal incelemesi, Windows build. Geliştiriciye: MPPM 2 oyuncu (zıplama/çift zıplama/siper üstü/havada atılma; renkler; animasyonlar; ölüm kopyası; iskeletler; zindan; lobi vitrini; kare hızı) ve iki bilgisayar Steam testi.
