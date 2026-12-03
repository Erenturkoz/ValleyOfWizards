# Plan 3 — Durumlar, Element Tepkimeleri ve Kombolar: Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Hedef:** Büyüler hedefte ve zeminde **durum** bırakır: yanıyor, ıslak, üşümüş, donmuş, sersem. Bir durumun üstüne uygun elementten büyü gelince **tepkime** olur ve tepkime oyuncular arasında da çalışır. Class kombolar aynı altyapıyla, hedefin durumuna bakılarak tetiklenir. Donmuş ve sersem oyuncu hareket edemez ve büyü atamaz.

**Mimari:**
- **Kurallar saf C#'ta:** durum seti, tepkime çözücü, zemin alanları ve asist takibi Unity'den bağımsızdır ve EditMode testleriyle doğrulanır.
- **Veri ScriptableObject'te:** durumlar, tepkimeler ve zemin alanları veri dosyası olarak tanımlanır (spec 5.2). Saf kurallar bu dosyalardan üretilen düz `struct`'larla çalışır.
- **Her şeye sunucu karar verir:** durum, tepkime, periyodik hasar ve zemin alanları yalnızca sunucuda hesaplanır. İstemciler sonucu görür: durumlar `SyncVar` maskesiyle, zemin alanları `SyncList` ile (geç katılan da görür), tepkimeler RPC ile.
- **Hareket kısıtları tahmin sistemine dahil:** donma, sersemleme ve yavaşlama, geri savrulmayla aynı yolu izler. Sunucu bekleyen etkiyi kuyruğa koyar, `Simulate` içinde gerçek bir sunucu tick'inde tüketir. Kalan süre tick sayısı olarak `ReconcileData`'da taşınır.
- **Test kitleri:** 3 class'ın ilk hali olarak üç test kiti vardır: Ateş, Buz, Fırtına. **1 / 2 / 3** tuşlarıyla değiştirilir. Gerçek class seçimi Plan 5'te lobiye, son büyü listesi Plan 6'ya kalır.

**Teknoloji:** Plan 1–2 ile aynı. Yeni paket yok.

**Spec:** `docs/superpowers/specs/2026-11-29-buyucu-arena-design.md` (bölüm 3.3, 3.2.1, 5.1, 5.2, 5.3)

## Global Kısıtlar

Plan 1–2'nin kısıtları geçerli (`CLAUDE.md` → Conventions). Ek olarak:

**Elementler (5):** Ateş, Buz, Yıldırım, Rüzgâr, Su. Spec en fazla 4–5 element diyor.

**Durumlar (5).** Süreler yeniden uygulanınca tazelenir, birikmez.

| Durum | Süre | Etki |
|---|---|---|
| Yanıyor | 3 s | 0.5 s'de bir 2 hasar (saniyede 4) |
| Islak | 5 s | Kendi başına etkisi yok |
| Üşümüş | 3 s | Hareket hızı ×0.7 |
| Donmuş | 1.5 s | Hareket, kaçınma ve büyü yok |
| Sersem | 1.0 s | Hareket, kaçınma ve büyü yok |

- **Kontrol kilidi bağışıklığı:** Donmuş ya da Sersem bittikten (veya erken kaldırıldıktan) sonra **1.0 s** boyunca yeni kontrol kilidi uygulanmaz. İki oyuncu sırayla dondurup sersemleterek birini sonsuza kadar kilitleyemez.

**Tepkimeler.** 4 element tepkimesi ve 2 class kombo. Spec'in "3–4 tepkime" hedefine kombolar ayrıca eklendi. Tablodaki sıra önceliktir: bir isabette **en fazla bir tepkime** olur, ilk eşleşen kazanır.

| # | Ad | Koşul | Sonuç |
|---|---|---|---|
| 1 | **Parçalanma** (kombo) | Donmuş + `Shatters` etiketli büyü | +25 hasar, geri savrulma 14, Donmuş kalkar |
| 2 | **Erime** | Donmuş + Ateş | +15 hasar, Donmuş kalkar, Islak uygulanır |
| 3 | **Dondurma** (kombo) | Üşümüş + Buz | Donmuş 1.5 s, Üşümüş kalkar |
| 4 | **Elektrik Çarpması** | Islak + Yıldırım | +10 hasar, Sersem 1.0 s, Islak kalkar |
| 5 | **Buhar Patlaması** | Yanıyor + Buz | Hedefe +15 hasar ve Islak; hedef merkezli 3 m içindeki diğerlerine 15 hasar ve Islak; Yanıyor kalkar |
| 6 | **Alev Fırtınası** | Yanan Zemin alanı + Rüzgâr büyüsünün patlama noktası alanın içinde | Alan Alev Fırtınası olur: yarıçap ×1.5, saniyede 12 hasar, süre 4 s'ye tazelenir, sahibi tetikleyen oyuncu |

- **Tepkime olunca** büyünün kendi durumu uygulanmaz; yalnızca tepkimenin sonucu uygulanır. Tepkime olmazsa büyünün durumu uygulanır.

**Zemin alanları:**
- **Yanan Zemin:** Patlama'nın patlama noktasında bırakılır. Yarıçap 3 m, süre 4 s. İçindekilere saniyede 6 hasar verir (vuruş başına 3) ve onları Yanıyor yapar.
- **Alev Fırtınası:** süre 4 s, saniyede 12 hasar (vuruş başına 6), Yanıyor uygular. Yarıçapı yükseltilen alanın ×1.5'idir.
- Alanlar **0.5 s'de bir** vurur.

**Sahiplik ve kimin hasarı (spec 3.3):**
- Her durum ve alan onu bırakanın client id'sini tutar.
- Tepkimenin hasarı ve kill'i **tetikleyene** yazılır.
- Yanıyor'un periyodik hasarı onu uygulayana, alan hasarı alanın sahibine yazılır.
- **Kendine hasar yok:** oyuncu kendi büyüsünden, kendi tetiklediği tepkimeden, kendi alanından ve kendi uyguladığı Yanıyor'dan hasar almaz ve bunlardan durum da almaz. Başkasınınkinden alır.
- **Asist:** Kurbanın son 10 s'sinde ona hasar veren ya da tüketilen bir durumu bırakmış olan, katil dışındaki her oyuncu asist alır.

**Periyodik hasar ve alan vuruşları:**
- Geri savrulma yok.
- Tepkime tetiklemez.
- Kamera sarsıntısı ve donma yok, yalnızca hafif parlama olur.
- Doğma koruması durum ve periyodik hasar dahil her şeyi engeller.

**Test büyüleri.** Mevcut iki büyüye element eklenir, beş yeni büyü gelir.

| Id | Ad | Tür | Element | Hasar | Hız | Yarıçap | Menzil | Bekleme | Gecikme | Savrulma | Durum / etiket |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Ateş Topu | Mermi | Ateş | 20 | 25 | 0.3 | 40 | 0.6 | — | 4 | Yanıyor |
| 2 | Patlama | Alan | Ateş | 30 | — | 3 | 25 | 4 | 0.6 | 9 | Yanan Zemin bırakır |
| 3 | Buz Mızrağı | Mermi | Buz | 12 | 30 | 0.3 | 35 | 0.8 | — | 2 | Üşümüş |
| 4 | Parçala | Mermi | Buz | 10 | 22 | 0.5 | 15 | 3 | — | 3 | `Shatters` |
| 5 | Yağmur Bulutu | Alan | Su | 0 | — | 4 | 25 | 5 | 0.5 | 0 | Islak |
| 6 | Yıldırım | Mermi | Yıldırım | 14 | 45 | 0.25 | 35 | 1.0 | — | 2 | — |
| 7 | Rüzgâr Darbesi | Alan | Rüzgâr | 6 | — | 3.5 | 18 | 4 | 0.2 | 12 | — |

**Test kitleri ve kontroller:**

| Kit | Sol tık | Sağ tık | Q |
|---|---|---|---|
| Ateş | Ateş Topu | Patlama | boş |
| Buz | Buz Mızrağı | Parçala | boş |
| Fırtına | Yıldırım | Yağmur Bulutu | Rüzgâr Darbesi |

- **1 / 2 / 3** tuşları kiti değiştirir. Değişimden sonra tüm slotlar **1 s** bekler. Ölü ya da kilitliyken kit değişmez.
- Sağ tık artık yalnızca slot 1'dir. Q, slot 2 olur (Plan 2'de sağ tıkla aynıydı).

## Görev Yönlendirmesi (orkestrasyon)

| Task | İş | Worker | Dalga |
|---|---|---|---|
| 1 | Element, durum, tepkime, alan ve asist kuralları (saf C# + testler) | GPT Sol 6.1 | 1 |
| 2 | Tahminli harekete kontrol kilidi ve yavaşlama | GPT Astra | 1 |
| 3 | Durum, tepkime ve alan verisi, yeni test büyüleri, kitler | GPT Sol 6.1 | 2 |
| 4 | Ağda durumlar, tepkimeler, periyodik hasar, asistler | GPT Astra | 3 |
| 5 | Test kitleri, üçüncü slot ve kit değiştirme | GPT Sol 6.1 | 3 |
| 6 | Zemin alanları ve Alev Fırtınası | GPT Astra | 4 |
| 7 | Durum, alan ve tepkime görselleri, yeni büyü efektleri, kombo vuruş hissi | Opus 5.5 | 4 |
| 8 | HUD: durumlar, kit, tepkime yazısı; README | `unity-implementer` (Sonnet) | 4 |

**Paralel çalışma:**
- Aynı dalgadaki görevler aynı anda yazılır; dosya kümeleri ayrıktır.
- Unity'yi yalnızca şef çalıştırır.
- Bir dalgada builder dosyalarının (`PlayerPrefabBuilder`, `ArenaDevSceneBuilder`, `SpellAssetBuilder`, `FeedbackAssetBuilder`) her birinin tek sahibi vardır. Diğer görevler bunun yerine statik `Configure*` metodu sunar ve şef bunları sonradan bağlar (Plan 2 R6 kararı).
- Her görevden sonra şef diff'i okur ve testleri çalıştırır, ardından `code-reviewer` inceler. Elle yapılacak bütün kontroller planın sonundaki **tek oyun testinde** toplanır.

## Review Focus

- **Zincirleme kilit:** Bir hedefi iki oyuncu sırayla dondurur ve sersemletir. Hedef her kilitten sonra en az 1 s hareket edebilmeli. (Task 1 testi + Task 4)
- **Aynı tick'te iki isabet:** Islak bir hedefe aynı tick'te iki Yıldırım çarpar. Yalnızca bir Elektrik Çarpması olmalı, çünkü ilki Islak'ı tüketir. (Task 1 testi + Task 4)
- **Ayrılan ya da ölen oyuncunun durumu:** Durumu bırakan veya tepkimeyi tetikleyen oyuncu öldü ya da oyundan çıktı. Periyodik hasar, alan ve asist sayılar olarak işlemeye devam etmeli, sunucu çökmemeli. (Task 1 testi + Task 4 + Task 6)
- **Donmuşken tuşa basmak:** Donmuş oyuncunun sahibi tuşlara basmaya devam eder. Kilit bitince birikmiş bir kaçınma ya da büyü patlamamalı, karakter ışınlanmamalı. (Task 2 + Task 5)
- **Kendi alanı ve tepkimesi:** Oyuncu kendi Yanan Zemin'ine girer ve kendi Buhar Patlaması'nın içinde kalır; hasar almamalı. Başkasınınkinde almalı. Geç katılan mevcut alanları ve durumları görmeli. (Task 1 testi + Task 4 + Task 6)

---

### Task 1: Element, durum, tepkime, alan ve asist kuralları (saf C#)

**Worker:** GPT Sol 6.1 · **Dalga 1**

**Dosyalar** (hepsi `Assets/_Project/Scripts/Runtime/Elements/`, namespace `BuyucuArena.Elements`):
- Oluştur: `ElementKind.cs`, `StatusKind.cs`, `StatusRule.cs`, `StatusSet.cs`, `ReactionRule.cs`, `ReactionResolver.cs`, `ZoneRule.cs`, `ZoneSet.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Combat/AssistTracker.cs`
- Test: `Assets/_Project/Tests/EditMode/Elements/StatusSetTests.cs`, `ReactionResolverTests.cs`, `ZoneSetTests.cs`
- Test: `Assets/_Project/Tests/EditMode/Combat/AssistTrackerTests.cs`

**Arayüzler:**
- Tüketir: `Common/TickMath.SecondsToTicks`.
- Üretir:
  - `enum ElementKind : byte { None, Fire, Frost, Lightning, Wind, Water }`
  - `[Flags] enum StatusKind : byte { None = 0, Burning = 1, Wet = 2, Chilled = 4, Frozen = 8, Stunned = 16 }`
  - `enum SpellTags : byte { None = 0, Shatters = 1 }` (`[Flags]`)
  - `readonly struct StatusRule`: `StatusKind Kind`, `uint DurationTicks`, `int PeriodicDamage`, `uint PeriodTicks`, `float MoveMultiplier` (1 = etkisiz), `bool LocksControl`.
  - `sealed class StatusSet(IReadOnlyList<StatusRule> rules, uint controlImmunityTicks)`:
    - `StatusKind Active`
    - `bool Has(StatusKind kind)`
    - `bool TryApply(StatusKind kind, int applierClientId, uint tick)`: kontrol kilitleyen bir durum bağışıklık süresinde gelirse `false` döner.
    - `void Remove(StatusKind kind, uint tick)`: kilitleyen bir durum kalkınca bağışıklık başlar.
    - `int ApplierOf(StatusKind kind)` (yoksa `HitInfo.NoAttacker`)
    - `bool IsControlLocked`, `float MoveMultiplier`
    - `uint RemainingTicks(StatusKind kind, uint tick)`
    - `void Tick(uint tick, List<PeriodicHit> hitsOut)`: süresi dolanları kaldırır, zamanı gelen periyodik hasarları `hitsOut`'a ekler.
    - `readonly struct PeriodicHit { StatusKind Kind; int ApplierClientId; int Damage; }`
  - `enum ReactionTarget : byte { Status, Zone }`
  - `readonly struct ReactionRule`: `byte Id`, `ReactionTarget Target`, `StatusKind RequiredStatus`, `byte RequiredZoneKind`, `ElementKind TriggerElement` (`None` = herhangi), `SpellTags RequiredTags`, `int BonusDamage`, `float KnockbackStrength`, `StatusKind ConsumesStatus`, `StatusKind ResultStatus`, `float AreaRadius`, `int AreaDamage`, `StatusKind AreaStatus`, `byte ResultZoneKind`, `float ZoneRadiusMultiplier` (1 = değişmez).
  - `static class ReactionResolver`:
    - `bool TryResolveStatus(IReadOnlyList<ReactionRule> rules, StatusKind active, ElementKind element, SpellTags tags, out ReactionRule rule)`: `Target == Status` olan kurallarda sırayla ilk eşleşeni döndürür.
    - `bool TryResolveZone(IReadOnlyList<ReactionRule> rules, byte zoneKind, ElementKind element, SpellTags tags, out ReactionRule rule)`
  - `readonly struct ZoneRule`: `byte Kind`, `float Radius`, `uint DurationTicks`, `int DamagePerHit`, `uint PeriodTicks`, `StatusKind AppliesStatus`.
  - `sealed class ZoneSet(IReadOnlyList<ZoneRule> rules)`:
    - `int Add(byte kind, Vector3 center, int ownerClientId, uint tick)`: zone id döner.
    - `bool TryFindAt(Vector3 point, byte kind, out int zoneId)`: en yeni eşleşen alanı döner, mesafe XZ düzleminde ölçülür.
    - `void Upgrade(int zoneId, byte newKind, int newOwner, float radiusMultiplier, uint tick)`: süre yeni türün `DurationTicks`'ine tazelenir.
    - `void Tick(uint tick, List<ZonePulse> pulsesOut, List<int> expiredOut)`
    - `bool TryGet(int zoneId, out ZoneState state)`
    - `ZoneState { int Id; byte Kind; Vector3 Center; float Radius; int Owner; uint EndsAtTick; }` ve `ZonePulse { int ZoneId; Vector3 Center; float Radius; int Owner; int Damage; StatusKind AppliesStatus; }`
  - `sealed class AssistTracker(uint windowTicks)` (namespace `BuyucuArena.Combat`):
    - `void RecordDamage(int victim, int attacker, uint tick)`
    - `void RecordConsumedStatus(int victim, int applier, uint tick)`
    - `IReadOnlyList<int> AssistsFor(int victim, int killer, uint tick)`: pencere içinde olan, katil, kurban ve `-1` dışındaki benzersiz oyuncular.
    - `void ClearVictim(int victim)`

- [ ] **Step 1: Başarısız testleri yaz.** tickDelta 1/60 alınır. Beklenen tick'ler: Yanıyor 180, Islak 300, Üşümüş 180, Donmuş 90, Sersem 60, bağışıklık 60, periyot 30. En az şu testler:

```csharp
// StatusSetTests
[Test] public void TryApply_SetsActiveAndApplier()                 // Burning by 7 → Has(Burning), ApplierOf==7
[Test] public void TryApply_Again_RefreshesDuration_NotStacks()    // apply t0, apply t100 → Remaining(t100)==180
[Test] public void Tick_RemovesExpired()                           // Wet at 0 → Tick(300) → !Has(Wet)
[Test] public void Tick_Burning_EmitsPeriodicHitEvery30Ticks()     // apply 0 → Tick 30,60,…,180 → 6 hits × 2 dmg, applier 7
[Test] public void Frozen_LocksControl_Chilled_Slows()             // IsControlLocked; MoveMultiplier 0.7 with Chilled
[Test] public void ControlLock_ImmunityAfterEnd_BlocksChainLock()  // Frozen 0 → expires 90 → Stunned at 100 false, at 150 true
[Test] public void Remove_LockingStatus_StartsImmunity()           // Frozen 0, Remove(Frozen,10) → Stunned at 30 false, at 70 true
// ReactionResolverTests  (kurallar Global Kısıtlar tablosu sırasıyla)
[Test] public void Frozen_PlusShattersTag_ResolvesShatter_BeforeMelt()
[Test] public void Frozen_PlusFire_ResolvesMelt()
[Test] public void Chilled_PlusFrost_ResolvesFreeze()
[Test] public void Wet_PlusLightning_ResolvesElectrocute()
[Test] public void Burning_PlusFrost_ResolvesSteam()
[Test] public void NoMatchingStatus_ReturnsFalse()                 // Wet + Fire → false
[Test] public void SecondHitSameTick_AfterConsume_NoReaction()     // Wet consumed by 1st → 2nd Lightning resolves nothing
[Test] public void BurningGroundZone_PlusWind_ResolvesFirestorm()
// ZoneSetTests
[Test] public void Add_ThenTryFindAt_InsideRadius_True_Outside_False()  // radius 3: (2.9,5,0) true (y yok sayılır), (3.1,0,0) false
[Test] public void Tick_PulsesEvery30Ticks_AndExpiresAt240()
[Test] public void Upgrade_ChangesKindOwnerRadius_AndResetsDuration()   // 3 → 4.5, owner 9, ends tick+240
// AssistTrackerTests (window 600)
[Test] public void Assists_IncludeDamagersInWindow_ExcludeKiller()
[Test] public void Assists_IncludeConsumedStatusApplier()
[Test] public void Assists_ExcludeOutsideWindow_SelfAndNoAttacker()
[Test] public void ClearVictim_ForgetsHistory()
```

- [ ] **Step 2:** `tools/run-tests.ps1` → derleme hatası (şef çalıştırır).
- [ ] **Step 3:** Sınıfları yukarıdaki imzalarla yaz. Per-tick çağrılan metotlar (`Tick`, `TryFindAt`) bellek ayırmamalı: çıktı listeleri çağıran tarafından verilir.
- [ ] **Step 4:** `tools/run-tests.ps1` → tümü PASS.
- [ ] **Step 5: Commit.** `feat: add element, status, reaction, zone and assist rules`

---

### Task 2: Tahminli harekete kontrol kilidi ve yavaşlama

**Worker:** GPT Astra · **Dalga 1** (Task 1 ile paralel; yalnızca motor dosyalarına dokunur)

**Dosyalar:**
- Değiştir: `Assets/_Project/Scripts/Runtime/Player/NetworkPlayerMotor.cs`

**Arayüzler:**
- Tüketir: Plan 2'deki geri savrulma kuyruğu düzeni (`_pendingKnockback`, `IsServerStarted && state.ContainsTicked() && !state.ContainsReplayed()`).
- Üretir (yalnızca sunucuda etkili, değilse no-op):
  - `void ServerSetControlLock(float seconds)`: kalan kilit = max(mevcut, yeni).
  - `void ServerClearControlLock()`
  - `void ServerSetSlow(float seconds, float moveMultiplier)`
- `ReconcileData`'ya `ushort LockTicksRemaining`, `ushort SlowTicksRemaining`, `float SlowMultiplier` eklenir. Bunlar reconcile'da geri yüklenir ve her `Simulate` tick'inde 1 azalır.
- Kilitliyken:
  - Düzlemsel hareket sıfırdır, kaçınma başlamaz ve yüz dönmez.
  - Geri savrulma ve yerçekimi çalışmaya devam eder.
  - O tick'te gelen kaçınma girdisi **atılır**, kuyruğa alınmaz.
- Yavaşlama yalnızca yürüyüş hızını çarpar, kaçınma hızına dokunmaz.

- [ ] **Step 1:** Üç metodu ve durumu ekle. Bekleyen değerler geri savrulma gibi yalnızca gerçek bir sunucu tick'inde tüketilir. Saniye→tick dönüşümü `TickMath` ile yapılır.
- [ ] **Step 2:** `tools/run-tests.ps1` → önceki testler PASS (şef).
- [ ] **Step 3: Commit.** `feat: add server-driven control lock and slow to predicted movement`
- Elle doğrulama planın sonundaki oyun testinde yapılır.

---

### Task 3: Durum, tepkime ve alan verisi, yeni test büyüleri, kitler

**Worker:** GPT Sol 6.1 · **Dalga 2**

**Dosyalar:**
- Değiştir: `Assets/_Project/Scripts/Runtime/Spells/SpellDefinition.cs`
  - Ekle: `ElementKind Element`, `StatusKind AppliesStatus`, `SpellTags Tags`, `ZoneDefinition LeavesZone`
- Oluştur (`Assets/_Project/Scripts/Runtime/Elements/`):
  - `StatusDefinition.cs`, `ReactionDefinition.cs`, `ZoneDefinition.cs` (ScriptableObject)
  - `ElementCatalog.cs` (ScriptableObject: durumlar, tepkimeler, alanlar; `IReadOnlyList<StatusRule> StatusRules`, `ReactionRules`, `ZoneRules`, `float ControlImmunitySeconds = 1`)
- Oluştur: `Assets/_Project/Scripts/Runtime/Spells/SpellKit.cs` (ScriptableObject: `string DisplayName`, `byte[] SpellIds`, en fazla 3)
- Değiştir: `Assets/_Project/Scripts/Editor/SpellAssetBuilder.cs`. Tüm büyüleri, durumları, tepkimeleri, alanları, `ElementCatalog.asset`'i ve `Kits/FireKit`, `FrostKit`, `StormKit` asset'lerini üretir ya da günceller. Görsel referanslar korunur.
- Test: `Assets/_Project/Tests/EditMode/Elements/ElementCatalogTests.cs`

**Arayüzler:**
- Tüketir: Task 1'deki tüm `struct`'lar ve enum'lar.
- Üretir:
  - `StatusDefinition`: `StatusKind Kind`, `string DisplayName` (Türkçe), `float DurationSeconds`, `int PeriodicDamage`, `float PeriodSeconds`, `float MoveMultiplier`, `bool LocksControl`, `Color Tint`, `GameObject Visual` (boş olabilir).
  - `ReactionDefinition`: `ReactionRule` alanlarının saniye/Inspector karşılıkları, ayrıca `string DisplayName` (Türkçe) ve `GameObject Visual`.
  - `ZoneDefinition`: `byte Kind`, `string DisplayName`, `float Radius`, `float DurationSeconds`, `int DamagePerHit`, `float PeriodSeconds`, `StatusKind AppliesStatus`, `GameObject Visual`.
  - `ElementCatalog`:
    - `BuildRules(float tickDelta)`: bir kez çağrılır, `StatusRules`, `ReactionRules`, `ZoneRules` listelerini doldurur.
    - `bool TryGetReaction(byte id, out ReactionDefinition def)`, `bool TryGetZone(byte kind, out ZoneDefinition def)`, `bool TryGetStatus(StatusKind kind, out StatusDefinition def)`
  - Zone kind değerleri: `1 = Yanan Zemin`, `2 = Alev Fırtınası`.
  - Tepkime id'leri: Global Kısıtlar tablosundaki sıra numaraları (1–6).
  - Asset yolları: `Assets/_Project/Elements/…`, `Assets/_Project/Spells/…`, `Assets/_Project/Spells/Kits/…`.

- [ ] **Step 1: Başarısız testleri yaz.**

```csharp
[Test] public void BuildRules_ConvertsSecondsToTicks()        // Burning 3 s, period 0.5 s at 1/60 → 180 / 30
[Test] public void ReactionRules_KeepCatalogOrder()           // ids in order 1..6
[Test] public void TryGetStatus_UnknownKind_ReturnsFalse()
```

- [ ] **Step 2:** FAIL (şef).
- [ ] **Step 3:** Sınıfları ve builder'ı yaz. Değerler birebir Global Kısıtlar'daki tablolardan alınır.
- [ ] **Step 4:** PASS. Şef builder'ı batch modda çalıştırır ve üretilen asset'lerdeki değerleri YAML'dan tabloyla karşılaştırır.
- [ ] **Step 5: Commit.** `feat: add status, reaction and zone data, test spells and kits`

---

### Task 4: Ağda durumlar, tepkimeler, periyodik hasar ve asistler

**Worker:** GPT Astra · **Dalga 3**

**Dosyalar:**
- Değiştir: `Assets/_Project/Scripts/Runtime/Combat/HitInfo.cs`
  - Ekle: `ElementKind Element`, `SpellTags Tags`, `StatusKind AppliesStatus`, `byte ReactionId`, `bool IsPeriodic`, yeni kurucu ve `Periodic(...)` fabrikası. Eski kurucu çalışmaya devam eder.
- Oluştur: `Assets/_Project/Scripts/Runtime/Player/PlayerStatus.cs` (NetworkBehaviour)
- Oluştur: `Assets/_Project/Scripts/Runtime/Elements/ReactionEvents.cs` (sahne NetworkBehaviour'u, `MatchEvents` gibi)
- Değiştir: `Player/PlayerCombat.cs`, `Networking/PlayerSpawner.cs` (asist kaydı), `Combat/MatchRoster.cs` (`RecordAssist`, `AssistsOf`), `Spells/SpellWorld.cs` (HitInfo'ya element, etiket ve durumu doldurur; Patlama'nın alan bırakma çağrısı Task 6'ya kalır). `PlayerCaster.cs`'e **dokunmaz** (Task 5'in).
- Değiştir: `PlayerPrefabBuilder.cs` (`PlayerStatus`), `ArenaDevSceneBuilder.cs` (`ReactionEvents` sahne nesnesi, scene id kontrolü dahil)
- Test: `Assets/_Project/Tests/EditMode/Combat/MatchRosterTests.cs` (asist testleri)

**Arayüzler:**
- Tüketir: Task 1 (`StatusSet`, `ReactionResolver`, `AssistTracker`), Task 2 (`ServerSetControlLock`, `ServerClearControlLock`, `ServerSetSlow`), Task 3 (`ElementCatalog`, `SpellDefinition.Element/AppliesStatus/Tags`).
- Üretir:
  - `PlayerStatus : NetworkBehaviour`:
    - `SyncVar<StatusKind> Active` (yalnızca sunucu yazar)
    - `bool IsControlLocked` (sunucuda `StatusSet`'ten, istemcide maskeden)
    - `[Server] bool ServerTryApply(StatusKind kind, int applier)`: motorda kilit ve yavaşlamayı ayarlar.
    - `[Server] void ServerRemove(StatusKind kind)`
    - `[Server] int ApplierOf(StatusKind kind)`
  - `PlayerCombat.ServerApplyHit` sırası:
    1. Kendine isabet ya da korumalı hedef → `Ignored`.
    2. Periyodik değilse tepkime çözülür. Durum tepkimesinde bonus hasar ve savrulma eklenir, `ConsumesStatus` kaldırılır ve tüketilen durumun sahibi `AssistTracker`'a yazılır, `ResultStatus` uygulanır. Alan sonucu (`AreaRadius > 0`) hedef merkezli `OverlapSphereNonAlloc` ile uygulanır: tetikleyen ve zaten vurulan hedef hariç herkese `AreaDamage` + `AreaStatus` gider, bu vuruşlar tepkime tetiklemez.
    3. Hasar uygulanır ve `AssistTracker.RecordDamage` çağrılır.
    4. Tepkime yoksa büyünün durumu uygulanır.
    5. Sonuç `ReactionId` ile birlikte `OnHitClient`'a gider.
  - Tepkime olunca `ReactionEvents.RpcReaction(byte reactionId, Vector3 point, int triggerer, int target)` → istemcide `static event Action<byte, Vector3, int, int> OnReaction`.
  - Periyodik hasar: `PlayerStatus` sunucu tick'inde `StatusSet.Tick` çağırır ve her `PeriodicHit` için `ServerApplyHit(HitInfo.Periodic(applier, dmg, kind))` uygular. Uygulayan kurbanın kendisiyse vuruş atlanır.
  - Kill olunca `PlayerSpawner` `AssistTracker.AssistsFor` sonucunu `MatchRoster.RecordAssist` ile kaydeder. `AssistTracker` oyuncu nesnesinde değil, `PlayerSpawner`'da tutulur.

- [ ] **Step 1: Başarısız testleri yaz:** `RecordAssist_CountsForAssister`, `RecordAssist_SelfOrUnknown_NotCounted`.
- [ ] **Step 2:** FAIL (şef).
- [ ] **Step 3:** Hepsini uygula. Prefab ve sahne builder'larını güncelle.
- [ ] **Step 4:** PASS. Şef sahneyi üretir ve scene id kontrolü geçmelidir.
- [ ] **Step 5: Commit.** `feat: add networked statuses, reactions, periodic damage and assists`

---

### Task 5: Test kitleri, üçüncü slot ve kit değiştirme

**Worker:** GPT Sol 6.1 · **Dalga 3** (Task 4 ile paralel; yalnızca aşağıdaki dosyalar)

**Dosyalar:**
- Değiştir: `Assets/_Project/Input/PlayerControls.inputactions`
  - `Cast1`: yalnızca `<Mouse>/rightButton`
  - `Cast2`: `<Keyboard>/q`
  - `Kit0/1/2`: `<Keyboard>/1`, `/2`, `/3`
- Değiştir: `Player/PlayerInputReader.cs` (`bool ConsumeKitPressed(out int kit)`), `Spells/SpellLoadout.cs` (kit listesi)
- Oluştur: `Assets/_Project/Scripts/Editor/KitSetup.cs` (`public static void ConfigurePlayer(GameObject root)`: kit asset'lerini `SpellLoadout`'a bağlar; şef prefab builder'a ekler)
- Değiştir: `Player/PlayerCaster.cs` (bu dalgada dosyanın tek sahibi Task 5).

**Arayüzler:**
- Tüketir: Task 3 (`SpellKit`, `SpellCatalog`), Task 4 (`PlayerStatus.IsControlLocked`; paralel yazılır, imza bu plandaki gibidir).
- Üretir:
  - `PlayerCaster.Kit : SyncVar<byte>` (yalnızca sunucu yazar)
  - `[ServerRpc] SelectKit(byte kit)`: ölü, kilitli ya da geçersiz kit → reddedilir. Kabul edilirse kit değişir, slotlar yeniden kurulur ve tüm slotlar 1 s bekler.
  - `string KitName`
  - `SlotCount`, `SlotName`, `CooldownRemaining` artık seçili kite göre çalışır.
  - Boş slot (Ateş ve Buz'da Q) sessizce hiçbir şey yapmaz.
  - Kontrol kilidi: kilitliyken `CastRequest` ve `SelectKit` sunucuda reddedilir. Sahip tarafta kilitliyken yerel görsel çizilmez ve basılan girdi atılır, kuyruğa alınmaz.

- [ ] **Step 1: Başarısız test yaz:** `SpellCooldownsTests.LockAll_BlocksEverySlotUntilTick`. `SpellCooldowns`'a `void LockAll(uint untilTick)` eklenir.
- [ ] **Step 2:** FAIL (şef).
- [ ] **Step 3:** Girdi, kit seçimi ve `KitSetup` yazılır.
- [ ] **Step 4:** PASS.
- [ ] **Step 5: Commit.** `feat: add test kits, third spell slot and kit switching`

---

### Task 6: Zemin alanları ve Alev Fırtınası

**Worker:** GPT Astra · **Dalga 4**

**Dosyalar:**
- Oluştur: `Assets/_Project/Scripts/Runtime/Elements/ZoneWorld.cs` (sahne NetworkBehaviour'u)
- Değiştir: `Spells/SpellWorld.cs`. Alan büyüsü patladığında:
  - `LeavesZone` varsa alanı bırakır.
  - Büyünün elementi bir alan tepkimesiyle eşleşiyorsa patlama noktasındaki alanı yükseltir.
- Değiştir: `ArenaDevSceneBuilder.cs` (`ZoneWorld` sahne nesnesi)

**Arayüzler:**
- Tüketir: Task 1 (`ZoneSet`, `ReactionResolver.TryResolveZone`), Task 3 (`ElementCatalog`, `ZoneDefinition`), Task 4 (`PlayerCombat.ServerApplyHit`, `HitInfo.Periodic`, `PlayerStatus.ServerTryApply`, `ReactionEvents.RpcReaction`).
- Üretir:
  - `ZoneWorld : NetworkBehaviour`:
    - `readonly SyncList<ZoneSnapshot> Zones`, burada `struct ZoneSnapshot { int Id; byte Kind; Vector3 Center; float Radius; }`. Geç katılan da mevcut alanları görür.
    - `[Server] void ServerAdd(byte kind, Vector3 center, int owner)`
    - `[Server] bool ServerTryReact(Vector3 point, ElementKind element, SpellTags tags, int triggerer)`
  - Her 0.5 s'de bir `ZonePulse` için `OverlapSphereNonAlloc` yapılır. İçindeki her oyuncuya (sahibi hariç) `HitInfo.Periodic(owner, Damage, …)` ve `AppliesStatus` uygulanır.
  - Alan yükseltmesinde `RpcReaction(6, center, triggerer, -1)` gönderilir.

- [ ] **Step 1:** `ZoneWorld`'ü ve `SpellWorld` bağlantısını yaz, sahne builder'ını güncelle.
- [ ] **Step 2:** `tools/run-tests.ps1` → PASS. Şef sahneyi üretir; scene id kontrolü geçmeli.
- [ ] **Step 3: Commit.** `feat: add ground zones and firestorm reaction`

---

### Task 7: Durum, alan ve tepkime görselleri; yeni büyü efektleri; kombo vuruş hissi

**Worker:** Opus 5.5 · **Dalga 4**

**Dosyalar:**
- Oluştur: `Assets/_Project/Scripts/Runtime/Feedback/StatusVisuals.cs` (oyuncu prefab'ında, `PlayerStatus.Active` değişince görselleri açar/kapar)
- Oluştur: `Feedback/ZoneVisuals.cs` (`ZoneWorld.Zones` listesini izler)
- Oluştur: `Feedback/ReactionVisuals.cs` (`ReactionEvents.OnReaction`)
- Değiştir: `Feedback/HitFeedback.cs`
  - `ReactionId != 0` → kombo bitirişi gibi daha güçlü sarsıntı ve 0.1 s hit-stop (spec 3.2)
  - `IsPeriodic` → sarsıntı ve donma yok, yalnızca hafif parlama
- Değiştir: `Editor/FeedbackAssetBuilder.cs`
  - Yeni efekt prefab'larını üretir ve büyü, durum, alan ve tepkime asset'lerine atar
  - `ConfigurePlayer`'a `StatusVisuals`'ı ekler
  - `ConfigureScene()` sunar: `ZoneVisuals` + `ReactionVisuals`; şef sahne builder'ına bağlar

**Arayüzler:**
- Tüketir: Task 3'teki `Visual` ve `Tint` alanları, Task 4'teki `PlayerStatus.Active`, `ReactionEvents.OnReaction` ve `HitInfo.ReactionId/IsPeriodic`, Task 6'daki `ZoneWorld.Zones`.
- Görsel hedefler (yer tutucu ama net okunur; spec: "durumlar ve tepkimeler oyunda görsel olarak açıkça belli olur"):
  - **Durumlar:** Yanıyor = turuncu alev parçacıkları; Islak = mavi damlalar; Üşümüş = açık mavi renk tonu; Donmuş = buz kabuğu ve yarı saydam açık mavi örtü; Sersem = baş üstünde dönen sarı yıldızlar.
  - **Büyüler:** Buz Mızrağı, Parçala, Yağmur Bulutu, Yıldırım, Rüzgâr Darbesi.
  - **Alanlar:** Yanan Zemin = zeminde turuncu kor dairesi; Alev Fırtınası = daha büyük, dönen alev hortumu.
  - **Tepkimeler:** her biri için kısa ve farklı bir patlama efekti.

- [ ] **Step 1:** Bileşenleri ve builder metotlarını yaz. Unity çalıştırılmaz.
- [ ] **Step 2:** Şef bağlar, derler, asset ve sahneyi üretir → PASS.
- [ ] **Step 3: Commit.** `feat: add status, zone and reaction visuals and new spell effects`

---

### Task 8: HUD — durumlar, kit ve tepkime yazısı

**Worker:** `unity-implementer` (Sonnet) · **Dalga 4**

**Dosyalar:**
- Değiştir: `Assets/_Project/Scripts/Runtime/UI/DevHud.cs`, `README.md` (kontroller ve tepkime tablosu)

**Arayüzler:**
- Tüketir: Task 4 (`PlayerStatus.Active`, `ReactionEvents.OnReaction`), Task 5 (`PlayerCaster.KitName`, üç slot), Task 3 (`ElementCatalog.TryGetStatus/TryGetReaction` → Türkçe adlar).
- Üretir:
  - Can çubuğunun üstünde aktif durumların Türkçe adları, renk tonlarıyla.
  - Slot bölümünde kit adı ve `1 Ateş · 2 Buz · 3 Fırtına` ipucu.
  - Yerel oyuncu bir tepkimeyi tetiklediğinde ya da tepkimeye uğradığında ekran ortasında 1 s boyunca tepkimenin adı, örneğin **"Elektrik Çarpması!"**.

- [ ] **Step 1:** HUD'u güncelle, README'ye kontroller ve tepkime tablosunu ekle. Unity çalıştırılmaz.
- [ ] **Step 2:** Şef derler → PASS.
- [ ] **Step 3: Commit.** `feat: show statuses, kit and reactions on the developer HUD`

---

## Plan sonu: tek oyun testi

Multiplayer Play Mode, 3 oyuncu, isteğe bağlı 150 ms gecikme. Geliştiriciye adım adım verilir:

- [ ] Her tepkime bir kez denenir: Parçalanma, Erime, Dondurma, Elektrik Çarpması, Buhar Patlaması, Alev Fırtınası. İki farklı oyuncunun birlikte yaptığı bir tepkime de denenir.
- [ ] Donmuş ve sersem oyuncu hareket edemez ve büyü atamaz; kilit bitince ışınlanma ya da birikmiş kaçınma olmaz.
- [ ] Zincirleme kilit denenir: dondur, hemen sersemlet. Arada en az 1 s hareket edilebilmeli.
- [ ] Kendi Yanan Zemin'ine girince hasar alınmaz, başkasınınkinde alınır.
- [ ] Durumlar ve alanlar görünür. Oyuna sonradan katılan oyuncu mevcut alanları görür.
- [ ] HUD'da durumlar, kit adı ve tepkime yazısı doğru görünür.

## Plan sonunda elde edilen

Üç test kitiyle durumların, element tepkimelerinin ve kombo bitirişlerinin oynanabildiği arena. Plan 4 bunun üstüne maç içi level, XP ve skill ağacını ekleyecek. Tepkime ve asist kayıtları XP'nin girdisi olacak.
