# Plan 2 — Büyü Sistemi, Hasar ve Haklar: Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Hedef:** Oyuncular kameranın baktığı yere iki tür büyü atabilir: **mermi** (Ateş Topu) ve **alan** (Patlama). Büyüler sunucuda isabet eder, hasar verir ve geri savurur. Can biten oyuncu bir hak kaybeder ve 3 saniye sonra yeniden doğar. 3 hakkı biten oyuncu elenir. Vuruşlar görsel olarak hissedilir.

**Mimari:**
- **Kurallar saf C#'ta:** can, haklar, bekleme süreleri, nişan ve mermi hareketi Unity'den bağımsız sınıflarda durur ve EditMode testleriyle doğrulanır.
- **Büyüler veri:** her büyü bir `SpellDefinition` ScriptableObject'i. Hasar, hız, yarıçap gibi değerler kod değiştirmeden ayarlanır.
- **Büyü atma sunucu otoriteli:** istemci "şu slotu, şu noktaya" diye istek gönderir (ServerRpc). Sunucu bekleme süresini **kendi saatiyle** kontrol eder, mermiyi kendi simüle eder ve isabete kendisi karar verir.
- **Mermiler ağ nesnesi değil:** istemciler sadece görselini gösterir. Atan oyuncu mermiyi anında yerel olarak çizer. Diğerleri sunucudan gelen RPC ile, geçen süre kadar ileri sararak çizer. İsabet RPC'si gelince görsel silinir.
- **Ölüm = oyuncu nesnesinin silinmesi:** haklar oyuncu nesnesinde değil, sunucudaki bağlantı başına kayıtta (`MatchRoster`) tutulur. Yeniden doğma yeni bir oyuncu nesnesi doğurur. Böylece tahminli harekete "ışınlama" eklemek gerekmez.
- **Geri savrulma tahmin sistemine dahil:** sunucu vuruş anında hıza ekler. Bu hız tahminli hareketin durumunun bir parçasıdır, her tick azalır ve reconcile ile düzeltilir.
- **Vuruş hissi sadece görsel ve yerel:** kamera sarsıntısı (Cinemachine Impulse), kısa beyaz parlama ve modelin kısa süre donması (hit-stop). Sunucuda zaman durmaz.

**Teknoloji:** Plan 1 ile aynı (Unity 6.3 LTS, FishNet 4.7.4, Cinemachine 3, Input System). Yeni paket yok.

**Spec:** `docs/superpowers/specs/2026-11-29-buyucu-arena-design.md` (bölüm 3.1, 3.2, 3.2.1, 3.3: kendine hasar yok)

## Global Kısıtlar

Plan 1'in tüm kısıtları geçerli (`CLAUDE.md` → Conventions). Ek olarak:

- **Sayısal değerler** (Claude'un başlangıç tahminleri; spec bunları builder'a bırakıyor, oynanırken ayarlanacak):
  - Can: **100**. Hak: **3**. Yeniden doğma: **3 s**. Doğduktan sonra hasar almama: **1.5 s**.
  - **Ateş Topu** (mermi): hasar **20**, hız **25 m/s**, yarıçap **0.3 m**, menzil **40 m**, bekleme **0.6 s**, geri savrulma **4 m/s**.
  - **Patlama** (alan): hasar **30**, yarıçap **3 m**, gecikme **0.6 s**, menzil **25 m**, bekleme **4 s**, geri savrulma **9 m/s**.
  - Geri savrulma azalması: **saniyede 12 m/s** (tamamen bitene kadar).
  - Sunucu bekleme toleransı: **6 tick** (Plan 1'deki `ServerDodgeGate` ile aynı mantık).
- **Kontroller:** Sol tık → slot 0 (Ateş Topu). Sağ tık veya **Q** → slot 1 (Patlama).
- **Oyuncu kendi büyüsünden hasar almaz** (spec 3.3).
- Hasar, can, hak, ölüm ve doğma kararlarının hepsi sunucuda verilir. İstemcinin gönderdiği hiçbir değer (nişan noktası dahil) doğrulanmadan kullanılmaz.
- Kill bilgisi (kim kimi öldürdü) şimdiden kaydedilir. Plan 4'teki XP ve Plan 5'teki kill akışı bunu kullanacak.

## Görev Yönlendirmesi (orkestrasyon)

| Task | İş | Worker |
|---|---|---|
| 1 | Savaş kuralları (saf C# + testler) | GPT Sol 6.1 (Codex) |
| 2 | Büyü verisi ve katalog | GPT Sol 6.1 (Codex) |
| 3 | Tahminli harekete geri savrulma | GPT Astra (Codex), kıdemli netcode |
| 4 | Ağda can, haklar, ölüm, yeniden doğma | GPT Astra (Codex) |
| 5 | Büyü atma, sunucu mermi/alan simülasyonu, istemci görselleri | GPT Astra (Codex) |
| 6 | Vuruş hissi | Opus 5.5 (subagent), kıdemli frontend |
| 7 | Geliştirici HUD'u, kontroller, sahne/prefab güncellemesi | `unity-implementer` (Sonnet) |

Her görevden sonra: şef (Opus) diff'i okur ve `tools/run-tests.ps1` çalıştırır, ardından `code-reviewer` görevi inceler. Görevler sırayla yapılır, çünkü Unity'yi aynı anda tek bir süreç kullanabilir.

## Review Focus

- **Aynı anda ölüm:** İki oyuncu aynı tick'te birbirini öldürürse ikisi de hak kaybeder ve hiçbir şey iki kez sayılmaz. (Task 4)
- **Ölü oyuncunun büyüsü:** Ölmüş ya da elenmiş bir oyuncunun havadaki mermisi isabet ederse hasar sayılır ama kill sahibinin bağlantısı kopmuşsa sunucu çökmez. (Task 5)
- **Hileli nişan:** İstemci menzil dışı, NaN ya da sonsuz bir nişan noktası gönderirse sunucu bunu menzile kırpar ya da isteği reddeder. (Task 1 testleri + Task 5)
- **Büyü spam'i:** Bekleme süresi dolmadan gelen istekler, istemci tick'i ileri atsa bile sunucuda reddedilir. (Task 1 testleri + Task 5)
- **Doğma koruması ve geç katılan:** Yeni doğan oyuncu 1.5 s hasar almaz. Maç ortasında katılan oyuncu 3 hakla başlar ve havadaki mermileri görmese bile isabetler doğru işlenir. (Task 4, Task 5)

---

### Task 1: Savaş kuralları (saf C#, testli)

**Worker:** GPT Sol 6.1

**Dosyalar:**
- Oluştur: `Assets/_Project/Scripts/Runtime/Combat/Health.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Combat/StockCounter.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Combat/HitInfo.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Combat/KnockbackMath.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Spells/SpellCooldowns.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Spells/AimMath.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Spells/ProjectileMath.cs`
- Test: `Assets/_Project/Tests/EditMode/Combat/HealthTests.cs`, `StockCounterTests.cs`, `KnockbackMathTests.cs`
- Test: `Assets/_Project/Tests/EditMode/Spells/SpellCooldownsTests.cs`, `AimMathTests.cs`, `ProjectileMathTests.cs`

**Arayüzler:**
- Üretir (namespace `BuyucuArena.Combat`):
  - `sealed class Health(int max)`: `int Current`, `int Max`, `bool IsDead => Current == 0`, `DamageResult ApplyDamage(int amount, uint tick)`, `void SetInvulnerableUntil(uint tick)`, `bool IsInvulnerable(uint tick)`.
    - `enum DamageResult { Ignored, Damaged, Killed }`. Negatif ya da sıfır hasar, ölü hedef, korumalı hedef → `Ignored`. `Killed` yalnızca canı sıfıra **indiren** vuruşta bir kez döner.
  - `sealed class StockCounter(int stocks)`: `int Remaining`, `bool IsEliminated => Remaining == 0`, `bool LoseStock()` (eleme anında `true` döner; elenmişken çağrılırsa hiçbir şey yapmaz, `false`).
  - `readonly struct HitInfo`: `int AttackerClientId` (yoksa `-1`), `int Damage`, `Vector3 Knockback`, `byte SpellId`.
  - `static class KnockbackMath`:
    - `Vector3 Impulse(Vector3 from, Vector3 to, float strength)`: XZ düzleminde `from`'dan `to`'ya yön × güç, y = 0. İki nokta aynıysa `Vector3.zero`.
    - `Vector3 Decay(Vector3 velocity, float decelPerSecond, float delta)`: büyüklüğü `decel × delta` kadar azaltır, sıfırın altına inmez, yön değişmez.
- Üretir (namespace `BuyucuArena.Spells`):
  - `sealed class SpellCooldowns(float[] cooldownSeconds, float tickDelta, uint toleranceTicks)`: `bool CanCast(int slot, uint tick)`, `void Record(int slot, uint tick)`. Geçersiz slot → `CanCast` `false`. Tolerans, `ServerDodgeGate` ile aynı şekilde uygulanır (bekleme tick'leri − tolerans). Saniye→tick dönüşümü `ceil(x − 1e-4)`.
  - `static class AimMath`:
    - `bool IsFinite(Vector3 v)`
    - `Vector3 ClampToRange(Vector3 origin, Vector3 target, float range)`: hedef menzil dışındaysa aynı yönde menzil sınırına çeker.
    - `bool TryGetDirection(Vector3 origin, Vector3 target, out Vector3 direction)`: normalize yön. Nokta sonlu değilse ya da origin'e çok yakınsa (`< 0.01 m`) `false`.
  - `static class ProjectileMath`:
    - `Vector3 PositionAt(Vector3 origin, Vector3 direction, float speed, float seconds)`
    - `bool IsExpired(float travelledSeconds, float speed, float range)`: kat edilen mesafe ≥ menzil.

- [ ] **Step 1: Başarısız testleri yaz.** En az şu testler, spec değerleriyle:

```csharp
// HealthTests
[Test] public void ApplyDamage_ReducesCurrent()                 // 100 → 20 hasar → 80, Damaged
[Test] public void ApplyDamage_ToZero_ReturnsKilledOnce()       // 90 hasar sonra 20 hasar → Killed, sonra 5 → Ignored, Current 0
[Test] public void ApplyDamage_WhileInvulnerable_IsIgnored()    // SetInvulnerableUntil(100); tick 99 → Ignored; tick 100 → Damaged
[Test] public void ApplyDamage_NonPositive_IsIgnored()
// StockCounterTests
[Test] public void LoseStock_ThreeTimes_Eliminates()            // 3 → true yalnızca üçüncüde
[Test] public void LoseStock_WhenEliminated_DoesNothing()
// KnockbackMathTests
[Test] public void Impulse_PointsAwayOnPlane()                  // (0,0,0)→(0,5,2), güç 4 → (0,0,4)
[Test] public void Impulse_SamePoint_IsZero()
[Test] public void Decay_ReducesMagnitude_AndStopsAtZero()      // 9 m/s, 12/s, 0.5 s → 3; 0.5 s daha → 0
// SpellCooldownsTests  (tickDelta 1/60, cooldown {0.6, 4}, tolerans 6 → slot0 30 tick, slot1 234 tick)
[Test] public void CanCast_FirstTime_True()
[Test] public void CanCast_BeforeCooldownMinusTolerance_False()  // Record(0,100); CanCast(0,129) false; CanCast(0,130) true
[Test] public void Slots_AreIndependent()
[Test] public void CanCast_InvalidSlot_False()
// AimMathTests
[Test] public void ClampToRange_KeepsTargetInside()
[Test] public void ClampToRange_PullsFarTargetToRange()          // origin 0, hedef (0,0,100), menzil 25 → (0,0,25)
[Test] public void TryGetDirection_NaN_ReturnsFalse()
[Test] public void TryGetDirection_TooClose_ReturnsFalse()
// ProjectileMathTests
[Test] public void PositionAt_MovesAlongDirection()             // hız 25, 0.4 s → 10 m
[Test] public void IsExpired_AtRange()                           // hız 25, menzil 40 → 1.6 s'de true, 1.59 s'de false
```

- [ ] **Step 2:** `tools/run-tests.ps1` → Beklenen: derleme hatası (sınıflar yok).
- [ ] **Step 3:** Sınıfları yukarıdaki imzalarla yaz. `ServerDodgeGate` ile `SpellCooldowns` aynı tick dönüşümünü kullandığı için ortak bir `static class TickMath { int SecondsToTicks(float seconds, float tickDelta) }` (`Assets/_Project/Scripts/Runtime/Common/TickMath.cs`) çıkar ve `DodgeState` + `ServerDodgeGate`'i de ona geçir.
- [ ] **Step 4:** `tools/run-tests.ps1` → Beklenen: tüm testler PASS (Plan 1'in 25 testi dahil).
- [ ] **Step 5: Commit.** `feat: add combat and spell rules with tests`

---

### Task 2: Büyü verisi ve katalog

**Worker:** GPT Sol 6.1

**Dosyalar:**
- Oluştur: `Assets/_Project/Scripts/Runtime/Spells/SpellDefinition.cs` (ScriptableObject)
- Oluştur: `Assets/_Project/Scripts/Runtime/Spells/SpellCatalog.cs` (ScriptableObject)
- Oluştur: `Assets/_Project/Scripts/Editor/SpellAssetBuilder.cs`
- Test: `Assets/_Project/Tests/EditMode/Spells/SpellCatalogTests.cs`
- Üretilir (builder ile): `Assets/_Project/Spells/FireBolt.asset`, `Assets/_Project/Spells/Blast.asset`, `Assets/_Project/Spells/SpellCatalog.asset`

**Arayüzler:**
- Tüketir: —
- Üretir:
  - `enum SpellKind : byte { Projectile, GroundArea }`
  - `SpellDefinition : ScriptableObject` alanları (public field, Inspector'da düzenlenebilir): `byte Id`, `string DisplayName`, `SpellKind Kind`, `int Damage`, `float CooldownSeconds`, `float Range`, `float Speed` (yalnız Projectile), `float Radius`, `float DelaySeconds` (yalnız GroundArea), `float KnockbackStrength`, `GameObject ProjectileVisual`, `GameObject ImpactVisual`, `GameObject TelegraphVisual` (görseller boş olabilir).
  - `SpellCatalog : ScriptableObject`: `IReadOnlyList<SpellDefinition> Spells`, `bool TryGet(byte id, out SpellDefinition spell)`, `float[] CooldownsFor(IReadOnlyList<byte> loadout)`. `OnValidate` aynı Id iki kez geçerse hata loglar.
  - `SpellAssetBuilder.Build()` (menü: **Buyucu Arena → Build Spell Assets**): Global Kısıtlar'daki değerlerle `FireBolt` (Id 1, "Ateş Topu", Projectile) ve `Blast` (Id 2, "Patlama", GroundArea) asset'lerini ve kataloğu oluşturur ya da günceller. Görsel alanları şimdilik boş; Task 6 dolduracak.

- [ ] **Step 1: Başarısız testleri yaz.**

```csharp
[Test] public void TryGet_ReturnsSpellById()                     // ScriptableObject.CreateInstance ile iki büyü, Id 1 ve 2
[Test] public void TryGet_UnknownId_ReturnsFalse()
[Test] public void CooldownsFor_FollowsLoadoutOrder()            // loadout {2,1} → {4, 0.6}
```
- [ ] **Step 2:** `tools/run-tests.ps1` → FAIL.
- [ ] **Step 3:** Sınıfları ve builder'ı yaz. Builder'ı batch modda çalıştır: `-executeMethod BuyucuArena.Editor.SpellAssetBuilder.Build`. Üretilen asset'lerdeki değerlerin Global Kısıtlar'la aynı olduğunu YAML'dan kontrol et.
- [ ] **Step 4:** `tools/run-tests.ps1` → PASS.
- [ ] **Step 5: Commit.** `feat: add data-driven spell definitions and catalog`

---

### Task 3: Tahminli harekete geri savrulma

**Worker:** GPT Astra (kıdemli netcode)

**Dosyalar:**
- Değiştir: `Assets/_Project/Scripts/Runtime/Player/NetworkPlayerMotor.cs`
- Değiştir: `Assets/_Project/Scripts/Runtime/Movement/MovementSettings.cs` (`float KnockbackDeceleration = 12f`)

**Arayüzler:**
- Tüketir: Task 1'deki `KnockbackMath.Decay`.
- Üretir:
  - `NetworkPlayerMotor.ServerApplyKnockback(Vector3 impulse)`: **yalnızca sunucuda** çağrılır (değilse hiçbir şey yapmaz). Darbe bir sonraki sunucu tick'inde `Simulate` içinde mevcut geri savrulma hızına eklenir. Sonlu olmayan darbe yok sayılır.
  - `ReconcileData`'ya `Vector3 KnockbackVelocity` eklenir ve reconcile'da geri yüklenir.
  - `Simulate` içinde: `horizontal = (dodge aktifse dodge hızı, değilse planar) + _knockbackVelocity`, ardından `_knockbackVelocity = KnockbackMath.Decay(...)`. Geri savrulma karakterin baktığı yönü **değiştirmez**.
  - Sahip istemci darbeyi tahmin edemez. Darbe ona reconcile ile gelir, bu kabul edilen davranıştır.

- [ ] **Step 1:** `ServerApplyKnockback` ve durum alanını ekle. Sunucuda bekleyen darbe birikimi (`_pendingKnockback`) yalnızca `IsServerStarted && state.ContainsTicked()` iken tüketilir, böylece replay'lerde iki kez uygulanmaz.
- [ ] **Step 2:** `tools/run-tests.ps1` → önceki testler PASS.
- [ ] **Step 3: Doğrulama (geçici geliştirici kısayolu ile, elle).** Yalnızca editörde derlenen (`#if UNITY_EDITOR`) bir test kısayolu ekle: host'ta **K** tuşu, host dışındaki tüm oyunculara 9 m/s darbe uygular. Multiplayer Play Mode ile 2 oyuncu, 150 ms gecikme. Beklenen: Player 2 geriye savrulur, titreme ya da ışınlanma olmadan durur. Ardından kısayolu sil.
- [ ] **Step 4: Commit.** `feat: add server-driven knockback to predicted movement`

---

### Task 4: Ağda can, haklar, ölüm ve yeniden doğma

**Worker:** GPT Astra

**Dosyalar:**
- Oluştur: `Assets/_Project/Scripts/Runtime/Combat/CombatSettings.cs` (ScriptableObject: `MaxHealth 100`, `Stocks 3`, `RespawnSeconds 3`, `SpawnProtectionSeconds 1.5`)
- Oluştur: `Assets/_Project/Scripts/Runtime/Combat/MatchRoster.cs` (sunucu, saf C#)
- Oluştur: `Assets/_Project/Scripts/Runtime/Player/PlayerCombat.cs` (NetworkBehaviour)
- Değiştir: `Assets/_Project/Scripts/Runtime/Networking/PlayerSpawner.cs`
- Değiştir: `Assets/_Project/Scripts/Editor/PlayerPrefabBuilder.cs`, `Assets/_Project/Scripts/Editor/ArenaDevSceneBuilder.cs` (`CombatSettings` asset'i ve bağlantıları)
- Test: `Assets/_Project/Tests/EditMode/Combat/MatchRosterTests.cs`

**Arayüzler:**
- Tüketir: Task 1 (`Health`, `StockCounter`, `HitInfo`, `DamageResult`), Task 3 (`ServerApplyKnockback`).
- Üretir:
  - `MatchRoster(int stocksPerPlayer)` (saf C#, bağlantı kimliğiyle çalışır): `void Join(int clientId)` (zaten varsa dokunmaz), `void Leave(int clientId)`, `int StocksOf(int clientId)`, `bool LoseStock(int clientId)` (eleme anında `true`), `bool IsEliminated(int clientId)`, `void RecordKill(int killerClientId, int victimClientId)`, `int KillsOf(int clientId)`. Kendi kendini öldürme ve `-1` saldırgan kill sayılmaz.
  - `PlayerCombat : NetworkBehaviour`:
    - `SyncVar<int> Health`, `SyncVar<int> Stocks`, `SyncVar<bool> IsProtected` (salt sunucu yazar).
    - `event Action<HitInfo, DamageResult> OnHitClient` (tüm istemcilerde, `ObserversRpc` ile; Task 6 bunu dinler).
    - `[Server] DamageResult ServerApplyHit(HitInfo hit)`: saldırgan bu oyuncunun kendisiyse `Ignored`. Hasarı `Health` kuralıyla uygular, darbe varsa `ServerApplyKnockback` çağırır, `OnHitClient`'ı tetikler. `Killed` ise `PlayerSpawner.ServerHandleDeath(this, hit)` çağırır.
  - `PlayerSpawner` (değişiklik):
    - `MatchRoster`'ı tutar. Bağlantı geldiğinde `Join`, koptuğunda `Leave`.
    - `ServerHandleDeath(PlayerCombat victim, HitInfo hit)`: kill'i kaydeder, hak düşürür, oyuncuyu despawn eder. Elenmediyse `RespawnSeconds` sonra en az kullanılan doğma noktasında yeni oyuncu doğurur ve `SpawnProtectionSeconds` koruma verir. Elendiyse yeniden doğurmaz ve bağlantıya `TargetRpc` ile "Elendin" bildirir (`event Action OnLocalEliminated`; Task 7'deki HUD dinler).
    - Yeniden doğma bekleyen bir bağlantı koparsa zamanlayıcı iptal edilir.

- [ ] **Step 1: Başarısız `MatchRosterTests` yaz:** `Join_StartsWithStocks` (3), `LoseStock_Third_Eliminates`, `Join_Twice_DoesNotReset`, `RecordKill_CountsForKiller`, `RecordKill_SelfOrUnknown_NotCounted`, `Leave_ThenStocksOf_ReturnsZero`.
- [ ] **Step 2:** `tools/run-tests.ps1` → FAIL.
- [ ] **Step 3:** `MatchRoster`, `CombatSettings`, `PlayerCombat` yaz ve `PlayerSpawner`'ı güncelle. `PlayerCombat`'ı oyuncu prefab'ına ekleyen değişiklik `PlayerPrefabBuilder`'a yapılır, ardından sahne batch modda yeniden üretilir.
- [ ] **Step 4:** `tools/run-tests.ps1` → PASS.
- [ ] **Step 5: Doğrulama (geçici, editörde, elle).** `#if UNITY_EDITOR` kısayolu: host'ta **L** tuşu, diğer tüm oyunculara 40 hasar verir (saldırgan = host). Beklenenler: 3 basışta ölüm, 3 s sonra yeniden doğma, doğunca 1.5 s hasar yememe, 3. ölümde yeniden doğmama ve Console'da "Elendin". Ardından kısayolu sil.
- [ ] **Step 6: Commit.** `feat: add networked health, stocks, death and respawn`

---

### Task 5: Büyü atma, sunucu simülasyonu ve istemci görselleri

**Worker:** GPT Astra

**Dosyalar:**
- Değiştir: `Assets/_Project/Input/PlayerControls.inputactions` (`Cast0`: `<Mouse>/leftButton`; `Cast1`: `<Mouse>/rightButton` ve `<Keyboard>/q`)
- Değiştir: `Assets/_Project/Scripts/Runtime/Player/PlayerInputReader.cs` (`bool ConsumeCastPressed(int slot)`)
- Oluştur: `Assets/_Project/Scripts/Runtime/Spells/SpellLoadout.cs` (MonoBehaviour: `byte[] SpellIds = {1, 2}`)
- Oluştur: `Assets/_Project/Scripts/Runtime/Player/PlayerAim.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Player/PlayerCaster.cs` (NetworkBehaviour)
- Oluştur: `Assets/_Project/Scripts/Runtime/Spells/SpellWorld.cs` (sahnede tek; sunucu simülasyonu + istemci görselleri)
- Oluştur: `Assets/_Project/Scripts/Runtime/Spells/ProjectileVisual.cs`
- Değiştir: `Assets/_Project/Scripts/Editor/PlayerPrefabBuilder.cs`, `Assets/_Project/Scripts/Editor/ArenaDevSceneBuilder.cs`

**Arayüzler:**
- Tüketir: Task 1 (`SpellCooldowns`, `AimMath`, `ProjectileMath`, `KnockbackMath`, `HitInfo`), Task 2 (`SpellCatalog`, `SpellDefinition`), Task 4 (`PlayerCombat.ServerApplyHit`).
- Üretir:
  - `PlayerAim : MonoBehaviour` (yalnız sahipte anlamlı): `Vector3 AimPoint`: kameranın merkezinden ileri, `Physics.Raycast` ile 100 m. Çarpmazsa 100 m ilerideki nokta. Kendi collider'ını yok sayar.
  - `PlayerCaster : NetworkBehaviour`:
    - `Vector3 CastOrigin`: karakterin 0.6 m önü, 1.4 m yukarısı. Sunucu bunu **kendi** konumundan hesaplar; istemcinin çıkış noktası kullanılmaz.
    - `float CooldownRemaining(int slot)`: sahipteki yerel bekleme kopyasından kalan saniye (Task 7'deki HUD kullanır).
    - Sahip, `Update`'te `ConsumeCastPressed(slot)` ve yerel `SpellCooldowns` uygunsa: yerel görseli hemen başlatır (`SpellWorld.PlayLocalCast`) ve `[ServerRpc] CastRequest(byte slot, Vector3 aimPoint, byte castSequence)` gönderir.
    - Sunucu `CastRequest`: oyuncu ölü değilse, `slot` geçerliyse, `aimPoint` sonluysa ve `SpellCooldowns.CanCast(slot, TimeManager.LocalTick)` ise: nişanı `AimMath.ClampToRange` ile menzile kırpar, `Record` eder ve `SpellWorld.ServerCast(this, spell, CastOrigin, clampedAim, castSequence)` çağırır. Aksi halde isteği sessizce reddeder.
  - `SpellWorld : NetworkBehaviour` (sahnede bir `NetworkObject` üzerinde):
    - `[Server] void ServerCast(PlayerCaster caster, SpellDefinition spell, Vector3 origin, Vector3 aimPoint, byte castSequence)`
    - **Projectile:** sunucu her tick (`TimeManager.OnTick`) mermiyi `ProjectileMath` ile ilerletir ve önceki konumdan yeni konuma `Physics.SphereCast` yapar. Atan oyuncunun collider'ı yok sayılır. Oyuncuya çarparsa `ServerApplyHit(new HitInfo(attackerClientId, Damage, KnockbackMath.Impulse(...), Id))`. Duvara çarparsa ya da menzil dolarsa yok olur. Atan oyuncu öldükten ya da çıktıktan sonra da mermi uçmaya devam eder; saldırgan kimliği sayı olarak saklanır, nesne referansı tutulmaz.
    - **GroundArea:** sunucu `DelaySeconds` (tick olarak) sonra `Physics.OverlapSphere(aimPoint, Radius)` ile bulduğu her oyuncuya bir kez vurur (atan hariç), darbe merkezden dışarı.
    - İstemci RPC'leri (hepsi `[ObserversRpc]`):
      - `RpcProjectileSpawned(ushort projectileId, byte spellId, Vector3 origin, Vector3 direction, uint serverTick, int casterClientId, byte castSequence)`: atan istemci kendi yerel görselini `castSequence` ile bu kimliğe bağlar ve ikinci görsel çizmez. Diğerleri görseli `(TimeManager.Tick − serverTick) × TickDelta` kadar ileri sararak başlatır.
      - `RpcProjectileEnded(ushort projectileId, Vector3 point, bool hitPlayer)`: görseli siler, `ImpactVisual` varsa oynatır.
      - `RpcAreaTelegraph(byte spellId, Vector3 point, uint detonateTick)` ve `RpcAreaDetonated(byte spellId, Vector3 point)`.
    - Görsel prefab'ı yoksa basit yer tutucu kullanılır (mermi için küçük turuncu küre, alan için yarı saydam disk).
  - `ProjectileVisual : MonoBehaviour`: `Init(origin, direction, speed, range, secondsAhead)`, kendi kendine ilerler, menzil dolunca kendini yok eder. Sunucu sonucu gelince `End(point)`.

- [ ] **Step 1:** Girdi eylemlerini ve `ConsumeCastPressed`'i ekle (dodge ile aynı kuyruk mantığı).
- [ ] **Step 2:** `PlayerAim`, `SpellLoadout`, `PlayerCaster`, `SpellWorld`, `ProjectileVisual` yaz. Builder'lara ekle: prefab'a `PlayerAim`, `SpellLoadout`, `PlayerCaster`; sahneye `NetworkObject` + `SpellWorld` (katalog referansıyla). Sahne yeniden üretilir.
- [ ] **Step 3:** `tools/run-tests.ps1` → PASS.
- [ ] **Step 4: Doğrulama (elle, Multiplayer Play Mode, 3 oyuncu, 150 ms gecikme).** Beklenenler:
  - Sol tık: turuncu mermi atan oyuncuda **anında** çıkar ve nişangâhın baktığı yere gider. Diğer pencerelerde de görünür.
  - İsabet eden mermi rakibin canını 20 düşürür ve onu geri iter. Duvara çarpan mermi kaybolur.
  - Sağ tık / Q: hedef noktada disk görünür, 0.6 s sonra patlar. İçindeki rakipler 30 hasar alır ve dışarı savrulur. Atan oyuncu kendi patlamasından etkilenmez.
  - Ateş Topu 0.6 s'den, Patlama 4 s'den sık atılamaz.
  - Mermi uçarken atan oyuncu ölse de mermi isabet ederse hasar verir.
- [ ] **Step 5: Commit.** `feat: add server-authoritative spell casting with projectiles and area spells`

---

### Task 6: Vuruş hissi

**Worker:** Opus 5.5 (subagent)

**Dosyalar:**
- Oluştur: `Assets/_Project/Scripts/Runtime/Feedback/HitFeedback.cs` (oyuncu prefab'ında)
- Oluştur: `Assets/_Project/Scripts/Runtime/Feedback/HitStop.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Feedback/DamageFlash.cs`
- Oluştur: `Assets/_Project/Scripts/Editor/FeedbackAssetBuilder.cs` (yer tutucu mermi/çarpma/telegraph görselleri: URP Particle System prefab'ları ve basit materyaller)
- Değiştir: `PlayerPrefabBuilder.cs`, `ArenaDevSceneBuilder.cs` (sanal kameraya `CinemachineImpulseListener`), `SpellAssetBuilder.cs` (görsel referansları)

**Arayüzler:**
- Tüketir: Task 4 `PlayerCombat.OnHitClient`, Task 5 `SpellWorld` görsel noktaları ve `SpellDefinition` görsel alanları.
- Üretir:
  - `HitFeedback : MonoBehaviour`: `OnHitClient`'ı dinler. Vurulan **ve** vuran oyuncunun ekranında:
    - Kamera sarsıntısı (`CinemachineImpulseSource`). Güç hasarla orantılı. Vuranda daha hafif.
    - `DamageFlash`: vurulan modelin materyali 0.08 s beyaza döner.
    - `HitStop`: vurulan modelin **görsel** nesnesi (Graphics) 0.06 s yerinde donar, sonra yumuşakça yetişir. Ağ konumuna, `Time.timeScale`'e ve tick'e dokunulmaz.
    - `Killed` sonucunda daha güçlü sarsıntı ve 0.12 s hit-stop.
  - Yer tutucu efektler: Ateş Topu mermisi (turuncu iz bırakan parçacık), çarpma (kısa patlama parçacığı), Patlama telegraph'ı (zemin dairesi) ve patlama.

- [ ] **Step 1:** Bileşenleri ve builder'ları yaz. Sahne ve asset'leri batch modda yeniden üret.
- [ ] **Step 2:** `tools/run-tests.ps1` → PASS.
- [ ] **Step 3: Doğrulama (elle, geliştiriciye).** Vuruşlar "hissediliyor" mu: sarsıntı, parlama ve donma görünür ama rahatsız edici değil. Gecikme açıkken de çalışıyor. Bu adım geliştiricinin yorumuna göre ayarlanır.
- [ ] **Step 4: Commit.** `feat: add local hit feedback and placeholder spell effects`

---

### Task 7: Geliştirici HUD'u ve son bağlantılar

**Worker:** `unity-implementer` (Sonnet)

**Dosyalar:**
- Oluştur: `Assets/_Project/Scripts/Runtime/UI/DevHud.cs` (IMGUI, geçici; gerçek HUD Plan 5'te)
- Oluştur: `Assets/_Project/Scripts/Runtime/UI/Crosshair.cs`
- Değiştir: `ArenaDevSceneBuilder.cs` (HUD nesnesi), `README.md` (kontroller bölümü), `CREDITS.md` (yeni dış kaynak varsa)

**Arayüzler:**
- Tüketir: Task 4 `PlayerCombat` (sahibin `Health`, `Stocks`, `IsProtected`), `PlayerSpawner.OnLocalEliminated`, Task 5 `PlayerCaster.CooldownRemaining(int slot)` ve `SpellLoadout` + `SpellCatalog` (slot adları için).
- Üretir:
  - `DevHud`: sol altta can çubuğu ve sayı (`Can 80/100`), hak simgeleri (`♥ ♥ ♡`), iki slotun adı ve kalan bekleme süresi, doğma korumasında "Korumalı", ölünce "Yeniden doğuluyor… 3", elenince ortada büyük **"Elendin"**.
  - `Crosshair`: ekran ortasında küçük artı. İmleç serbestken gizlenir.

- [ ] **Step 1:** `DevHud` ve `Crosshair` yaz, sahne builder'ına ekle, sahneyi yeniden üret.
- [ ] **Step 2:** `tools/run-tests.ps1` → PASS.
- [ ] **Step 3:** README'ye kontroller tablosunu ekle (WASD, fare, Space/Shift, sol tık, sağ tık/Q, Esc).
- [ ] **Step 4: Doğrulama (elle, 3 oyuncu).** Tam bir maç: herkes savaşır, HUD değerleri doğru güncellenir, iki oyuncu elenir, kalan oyuncu ayakta kalır. Elenen oyuncular "Elendin" görür ve oyun çökmez.
- [ ] **Step 5: Commit.** `feat: add developer HUD and crosshair`

---

## Plan sonunda elde edilen

Arkadaşlarınla iki büyüyle savaşabildiğin, can ve haklarla son ayakta kalanı belirleyen oynanabilir bir arena. Plan 3 bunun üstüne durumları, element tepkimelerini ve komboları ekleyecek. Maç sonu ekranı ve izleyici kamerası Plan 5'te gelecek.
