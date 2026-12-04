# Plan 4 — Maç İçi Level, XP, Seçimler, Büyük Arena ve Test Kuklaları: Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Hedef:** Oyuncular maç içinde XP kazanıp 10 levele kadar çıkar. Level 3'te hasar açılır, level 8'de tempo sıçrar, level 10'da son büyü (R) gelir. Aradaki levellerde iki seçenekten biri seçilir: bir büyüye yeni bir tarz ya da boş slota yeni bir büyü. Level farkı küçüktür; taban level sayesinde geride kalan oyuncu umutsuz kalmaz. Arena 70×70 m'ye büyür ve tek başına test için kuklalar gelir.

**Mimari:**
- **Kurallar saf C#'ta:** XP eğrisi, level istatistikleri, taban level, yakalama bonusu, ödül avı, seçim defteri ve büyü çözümleme Unity'den bağımsızdır. EditMode testleriyle doğrulanır.
- **Sayılar veri dosyasında:** `ProgressionSettings` (level tablosu, XP kaynakları), `SpellModifier` (seçenekler) ve kitlerdeki seçim tabloları ScriptableObject'tir ve builder ile üretilir.
- **Her şeye sunucu karar verir:** XP, level, taban level ve seçimler sunucudaki `ProgressionLedger`'da tutulur. Level, XP, güç leveli ve seçimler oyuncu nesnesinde `SyncVar` ile görünür. Ölünce kaybolmaz, çünkü defter oyuncu nesnesinde değil `PlayerSpawner`'dadır.
- **Hareket tahminine dokunulmaz:** Level yürüyüş hızını ve kaçınmayı değiştirmez. Tempo yalnızca büyü bekleme süresi ve mermi hızındadır. Böylece Plan 1–3'ün tahmin ve reconcile düzeni aynen kalır.

**Teknoloji:** Plan 1–3 ile aynı. Yeni paket yok.

**Spec:** `docs/superpowers/specs/2026-11-29-buyucu-arena-design.md` (bölüm 3.4 ve altındaki "Maç içi level kararları")

## Global Kısıtlar

Plan 1–3'ün kısıtları geçerli (`CLAUDE.md` → Conventions). Ek olarak:

**Level tablosu.** Sayılar oyuncunun **güç leveline** göre okunur. Güç leveli = max(gerçek level, maçtaki en yüksek level − 2), 1–10 aralığında.

| Level | Toplam XP | Hasar çarpanı | Can | Bekleme çarpanı | Mermi hızı çarpanı | Olay |
|---|---|---|---|---|---|---|
| 1 | 0 | 0.5 | 150 | 1.0 | 1.0 | Başlangıç |
| 2 | 40 | 0.6 | 150 | 1.0 | 1.0 | Seçim 1 |
| 3 | 100 | 1.0 | 150 | 1.0 | 1.0 | **Hasar açılır** |
| 4 | 200 | 1.04 | 155 | 1.0 | 1.0 | Seçim 2 |
| 5 | 330 | 1.08 | 160 | 1.0 | 1.0 | Seçim 3 |
| 6 | 490 | 1.12 | 165 | 0.97 | 1.0 | Seçim 4 |
| 7 | 680 | 1.16 | 170 | 0.95 | 1.0 | Seçim 5 |
| 8 | 900 | 1.22 | 180 | 0.80 | 1.15 | **Tempo sıçrar** |
| 9 | 1150 | 1.26 | 185 | 0.78 | 1.15 | Seçim 6 |
| 10 | 1450 | 1.30 | 190 | 0.75 | 1.20 | **Son büyü (R)** |

- `CombatSettings.MaxHealth` artık kullanılmaz. Can, güç levelinin tablosundan gelir.
- Hasar çarpanı saldıranın güç levelinden alınır ve oyuncu kaynaklı her hasara uygulanır: büyü, tepkime bonusu, tepkime alanı ve periyodik hasar. Sonuç en yakın tamsayıya yuvarlanır (0.5 yukarı). Taban hasarı 0'dan büyükse sonuç en az 1 olur. Çevresel hasar (saldıran `-1`) çarpılmaz.
- Güç leveli yükselip can tavanı artınca mevcut can da artış kadar yükselir. Tavan düşerse mevcut can yeni tavana kırpılır; bu kırpma kimseyi öldürmez (en az 1 kalır).

**XP kaynakları** (`ProgressionSettings`, hepsi sunucuda):

| Kaynak | XP |
|---|---|
| Verilen hasar | Gerçekten düşülen can puanı başına 1 |
| Kill | 60 + ödül avı |
| Asist | 30 |
| Tepkime tetiklemek | 15 (yalnızca birincil isabet, alan isabetleri değil) |
| Pasif | Saniyede 1, maçta olan ve elenmemiş herkese (ölüyken de) |

- **Ödül avı:** Kendinden yüksek levelli birini öldürmek, level farkı başına +30 XP verir. Örnek: level 4, level 7'yi öldürürse 60 + 90 = 150 XP.
- **Yakalama bonusu:** Pasif dışındaki XP, `1 + 0.25 × (ortalama level − kendi levelin)` ile çarpılır. Çarpan 1'in altına düşmez, 2'nin üstüne çıkmaz. Ortalamaya maçta olan ve elenmemiş oyuncular girer; kuklalar girmez.
- Kesirli XP kaybolmaz: defter her oyuncu için kesirli birikimi tutar.
- Level ve XP ölünce korunur. Oyundan çıkan oyuncunun kaydı silinir; geri gelirse level 1'den başlar (taban level onu korur).
- En yüksek level ve ortalama, oyuncu katıldığında, ayrıldığında, elendiğinde ve level atladığında yeniden hesaplanır. Etkilenen herkesin güç leveli ve can tavanı aynı tick'te güncellenir.

**Seçimler.**
- Seçim levelleri 2, 4, 5, 6, 7 ve 9'dur. Her seçimde iki seçenek vardır; HUD'da **Z** soldaki, **X** sağdaki seçeneği seçer.
- Seçimler sırayla yapılır ve her kit için ayrı saklanır. Bir kitte bekleyen seçim sayısı = gerçek levelin açtığı seçim sayısı − o kitte yapılmış seçim sayısı.
- Seçim yalnızca yaşarken yapılır (doğma 3 s sürer; ölü oyuncu nesnesi Plan 2 düzeninde kaybolur). Sunucu, seçimi oyuncunun **sunucudaki** aktif kiti için kaydeder.
- Bir seçenek ya bir slottaki büyünün sayılarını değiştirir ya da boş slota yeni bir büyü koyar. Aynı büyüye birden fazla seçenek gelirse çarpanlar çarpılır; mermi sayısı ve yayılma açısı için en büyük değer alınır.
- Mermi sayısı 1'den büyükse mermiler nişan yönü etrafında yayılma açısına eşit aralıklarla dağılır. Her mermi ayrı bir isabettir.
- Seçimler level 10 oyuncuları arasında toplam gücü değiştirmez: her seçenek bir şey kazandırıp bir şey kaybettirir.

**Seçim tablosu.** Çarpanlar seçeneğin hedef büyüsüne uygulanır. "Q ← X", boş Q slotuna X büyüsünü koyar.

| Kit | Level | Z seçeneği | X seçeneği |
|---|---|---|---|
| Ateş | 2 | **Hızlı Ateş:** Ateş Topu hız ×1.4, hasar ×0.85 | **İri Ateş:** Ateş Topu yarıçap ×1.8, hız ×0.8 |
| Ateş | 4 | **Geniş Patlama:** Patlama yarıçap ×1.4, hasar ×0.8 | **Ani Patlama:** Patlama gecikme ×0.5, yarıçap ×0.85 |
| Ateş | 5 | **Rüzgâr Ustası:** Q ← Rüzgâr Darbesi | **Buz Kıvılcımı:** Q ← Buz Mızrağı |
| Ateş | 6 | **Saçma Ateş:** Ateş Topu 3 mermi, yayılma 10°, hasar ×0.45, menzil ×0.6 | **Uzun Menzil:** Ateş Topu menzil ×1.5, hız ×1.2, bekleme ×1.15 |
| Ateş | 7 | **Sarsıcı Patlama:** Patlama savrulma ×1.6, hasar ×0.85 | **Kısa Fitil:** Patlama bekleme ×0.75, hasar ×0.8 |
| Ateş | 9 | **Saf Alev:** Ateş Topu durum yok, hasar ×1.15 | **Q Ustalığı:** Q büyüsü bekleme ×0.8 |
| Buz | 2 | **İnce Mızrak:** Buz Mızrağı hız ×1.3, yarıçap ×0.7, hasar ×1.1 | **Kalın Mızrak:** Buz Mızrağı yarıçap ×1.6, hız ×0.85 |
| Buz | 4 | **Parça Yağmuru:** Parçala 3 mermi, yayılma 14°, hasar ×0.5 | **Ağır Parça:** Parçala savrulma ×1.8, menzil ×1.3 |
| Buz | 5 | **Bulut Çağır:** Q ← Yağmur Bulutu | **Kış Şimşeği:** Q ← Yıldırım |
| Buz | 6 | **Çift Mızrak:** Buz Mızrağı 2 mermi, yayılma 6°, hasar ×0.55 | **Uzak Mızrak:** Buz Mızrağı menzil ×1.4, bekleme ×1.1 |
| Buz | 7 | **Seri Parça:** Parçala bekleme ×0.75, hasar ×0.8 | **Ağır Darbe:** Parçala hasar ×1.25, bekleme ×1.25 |
| Buz | 9 | **Q Ustalığı:** Q büyüsü bekleme ×0.8 | **Islak Mızrak:** Buz Mızrağı element Su, durum Islak |
| Fırtına | 2 | **Seri Şimşek:** Yıldırım bekleme ×0.8, hasar ×0.8 | **Ağır Şimşek:** Yıldırım hasar ×1.25, bekleme ×1.25 |
| Fırtına | 4 | **Geniş Bulut:** Yağmur Bulutu yarıçap ×1.4, gecikme ×1.4 | **Ani Sağanak:** Yağmur Bulutu gecikme ×0.5, yarıçap ×0.8 |
| Fırtına | 5 | **Sert Rüzgâr:** Rüzgâr Darbesi savrulma ×1.4, yarıçap ×0.8 | **Geniş Rüzgâr:** Rüzgâr Darbesi yarıçap ×1.35, savrulma ×0.8 |
| Fırtına | 6 | **Çatallı Şimşek:** Yıldırım 3 mermi, yayılma 12°, hasar ×0.45, menzil ×0.6 | **Uzun Şimşek:** Yıldırım hız ×1.3, menzil ×1.3 |
| Fırtına | 7 | **Sık Bulut:** Yağmur Bulutu bekleme ×0.75 | **Soğuk Yağmur:** Yağmur Bulutu element Buz, durum Üşümüş |
| Fırtına | 9 | **Seri Rüzgâr:** Rüzgâr Darbesi bekleme ×0.75, savrulma ×0.85 | **Kesici Rüzgâr:** Rüzgâr Darbesi hasar ×2, savrulma ×0.8 |

**Son büyüler (R, gerçek level 10).** Üçü de mevcut zemin alanı türündedir; bekleme süresi 25 s ve tempo çarpanından etkilenir.

| Id | Ad | Kit | Element | Hasar | Yarıçap | Menzil | Gecikme | Savrulma | Durum / alan |
|---|---|---|---|---|---|---|---|---|---|
| 8 | Meteor | Ateş | Ateş | 45 | 6 | 30 | 1.2 | 10 | Yanıyor, Yanan Zemin bırakır |
| 9 | Buzul Çağı | Buz | Buz | 20 | 7 | 30 | 0.8 | 4 | Donmuş (bağışıklık kuralı geçerli) |
| 10 | Kasırga | Fırtına | Rüzgâr | 25 | 6 | 30 | 0.5 | 16 | Islak |

**Kontroller:** Sol tık slot 0, sağ tık slot 1, Q slot 2, **R slot 3 (son büyü)**. **Z / X** seçim yapar. 1 / 2 / 3 kit değiştirir (değişmedi).

**Arena (`Arena_Dev`):**
- 70×70 m zemin. Çevresi 4 m yüksekliğinde, 1 m kalınlığında duvarlarla kapalıdır.
- 14 engel vardır, karışık yükseklikte (1.2 m alçak siper ve 3–4 m sütun). Merkez açıktır.
- 8 doğma noktası, duvarlardan en az 6 m içeride.
- Kuzeybatı köşesinde **Test Alanı** vardır. Alanda 6 kukla yeri (`DummyAnchor_1..6`) ve kuklalara 8 / 14 / 20 / 26 m uzaklıkta yere çizili mesafe işaretleri bulunur. Hiçbir doğma noktası Test Alanı'nda değildir.

**Test kuklaları:**
- 4 sabit kukla ve 2 gezgin kukla vardır. Gezgin kuklalar 6 m'lik bir hat üzerinde 3 m/s hızla gidip gelir; kilitliyken durur.
- Kuklalar hasar, durum, tepkime ve geri savrulma alır. Saldırmazlar ve büyü atmazlar.
- Kuklanın canı 150'dir. 4 s hasar almazsa can tamamen dolar. Can 0'a inince kukla kaybolmaz, anında tam cana döner ve durumları temizlenir.
- Kuklalar XP verir: hasar XP'si ve kill XP'si normal hesaplanır, ödül avı yoktur. Bu yalnızca `DummySpawner.GrantsXp` açıkken geçerlidir (`Arena_Dev`'de açık).
- Kuklalar roster'a, asist takibine, ortalama levele ve en yüksek levele girmez. Saldıran olamazlar.
- Kuklalar yalnızca sahnede `DummySpawner` varsa doğar; bu bileşen yalnızca `Arena_Dev`'e konur.

## Görev Yönlendirmesi (orkestrasyon)

| Task | İş | Worker | Dalga |
|---|---|---|---|
| 1 | Level, XP, taban level, seçim defteri ve büyü çözümleme kuralları (saf C# + testler) | GPT Sol 6.1 | 1 |
| 6 | Büyük arena, duvarlar, Test Alanı | `unity-implementer` (Sonnet) | 1 |
| 2 | İlerleme verisi, seçenekler, son büyüler, kit tabloları | GPT Sol 6.1 | 2 |
| 3 | Ağda XP, level, taban level, can ölçekleme, seçim RPC'si | GPT Astra | 2 |
| 4 | Çözümlenmiş büyülerle büyü atma: tempo, seçenekler, çoklu mermi, R slotu, Z/X | GPT Astra | 3 |
| 5 | Test kuklaları | GPT Astra | 3 |
| 7 | Level atlama, yüksek level aurası ve son büyü görselleri | Opus 5.5 | 4 |
| 8 | HUD: level, XP, seçim paneli, R slotu, kilometre taşı yazıları, baş üstü etiketler | `unity-implementer` (Sonnet) | 4 |

**Paralel çalışma** (Plan 3 ile aynı kurallar):
- Aynı dalgadaki görevler aynı anda yazılır ve dosya kümeleri ayrıktır. Unity'yi yalnızca şef çalıştırır.
- **Builder sahipleri:**
  - `ArenaDevSceneBuilder`: dalga 1'de Task 6, dalga 2'de Task 3, dalga 3'te Task 5.
  - `PlayerPrefabBuilder`: dalga 2'de Task 3, dalga 4'te Task 7.
  - `SpellAssetBuilder` ve `KitSetup`: Task 2.
  - `FeedbackAssetBuilder` / `ElementVisualsBuilder`: Task 7.
- Task 4 ve Task 5 aynı dalgada çalışır. Task 4 `PlayerCaster`, `SpellWorld`, `SpellCooldowns`, `PlayerInputReader` ve `PlayerControls.inputactions`'a dokunur. Task 5 bunlara dokunmaz.
- Her dalgadan sonra şef sahneyi ve prefab'ı yeniden üretir. Her görevden sonra şef diff'i okur ve testleri çalıştırır, ardından `code-reviewer` inceler. Elle yapılacak kontroller planın sonundaki **tek oyun testinde** toplanır.

## Review Focus

- **Ölüyken level atlamak:** Oyuncu ölüyken pasif XP ile level atlar ya da taban level değişir. Yeni can tavanı doğunca geçerli olmalı, ölü nesne iyileşmemeli, hata olmamalı. (Task 1 testi + Task 3)
- **Lider ayrılır ya da elenir:** En yüksek level düşer, herkesin güç leveli ve can tavanı yeniden hesaplanır. Can tavanı düşen oyuncu bu yüzden ölmemeli (en az 1 can). (Task 1 testi + Task 3)
- **Seçim sırasında kit değiştirmek:** Oyuncu Z'ye basıp hemen kit değiştirir. Seçim sunucudaki aktif kite yazılmalı, hiçbir kitte açılan sayıdan fazla seçim olmamalı. Geri dönünce eski kitin seçimleri yerinde durmalı. (Task 1 testi + Task 3 + Task 4)
- **Çoklu merminin aynı hedefe aynı tick'te çarpması:** Saçma Ateş'in üç mermisi Islak bir hedefe aynı anda çarpar. Her mermi ayrı hasar vermeli, ama tepkime en fazla bir kez olmalı. Tahmini görsellerin anahtarları çakışmamalı: bir mermi diğerinin görselini silmemeli. (Task 4)
- **Kukla kenar durumları:** Kukla 0 cana inince yok olmamalı ve tam cana dönmeli. Kukla kilitliyken zincir kilit kuralı onda da çalışmalı. Kuklaya hasar veren oyuncu XP almalı, ama kuklalar ortalama levele ya da en yüksek levele girmemeli. (Task 1 testi + Task 5)

---

### Task 1: Level, XP, taban level, seçim defteri ve büyü çözümleme kuralları (saf C#)

**Worker:** GPT Sol 6.1 · **Dalga 1**

**Dosyalar:**
- Oluştur (`Assets/_Project/Scripts/Runtime/Progression/`, namespace `BuyucuArena.Progression`): `LevelStats.cs`, `ProgressionRules.cs`, `ProgressionLedger.cs`, `PickBook.cs`, `ProgressionSettings.cs`
- Oluştur (`Assets/_Project/Scripts/Runtime/Spells/`): `SpellModifier.cs`, `ResolvedSpell.cs`, `SpellResolver.cs`
- Test: `Assets/_Project/Tests/EditMode/Progression/ProgressionRulesTests.cs`, `ProgressionLedgerTests.cs`, `PickBookTests.cs`, `Assets/_Project/Tests/EditMode/Spells/SpellResolverTests.cs`

**Arayüzler** (üretir):
- `readonly struct LevelStats { float DamageMultiplier; int MaxHealth; float CooldownMultiplier; float ProjectileSpeedMultiplier; }`
- `sealed class ProgressionRules`:
  - Kurucu `(int[] xpToReach, LevelStats[] stats, int[] pickLevels, int ultimateLevel, ProgressionXp xp)`. Dizi uzunlukları 10 olmalı ve XP kesin artmalı; değilse `ArgumentException`.
  - `const int MaxLevel = 10`
  - `int LevelForXp(int xp)`, `int XpToReach(int level)`, `LevelStats StatsFor(int powerLevel)` (1–10'a kırpılır)
  - `int PowerLevel(int level, int highestLevel)`
  - `float CatchUpMultiplier(int level, float averageLevel)`
  - `int KillXp(int killerLevel, int victimLevel)`
  - `int PicksUnlocked(int level)`, `int PickLevel(int pickIndex)`, `int PickCount`, `bool HasUltimate(int level)`
  - `ProgressionXp Xp { get; }`
- `readonly struct ProgressionXp { float PerDamage; int Kill; int Assist; int Reaction; float PassivePerSecond; float CatchUpPerLevel; float CatchUpMax; int BountyPerLevel; int PowerFloorGap; }`
- `sealed class ProgressionLedger(ProgressionRules rules)`. Kimlikler `int`'tir. Kuklalar deftere hiç girmez.
  - `void Join(int id)`, `void Leave(int id)`, `void SetEliminated(int id)` (ortalama ve en yüksekten çıkar, kaydı tutar)
  - `bool Contains(int id)`, `int LevelOf(int id)`, `int XpOf(int id)`, `int PowerLevelOf(int id)`
  - `int HighestLevel`, `float AverageLevel`
  - `void AddXp(int id, float baseXp)`: yakalama bonusu uygulanır.
  - `void AddPassive(float seconds)`: elenmemiş herkese, bonus olmadan.
  - `PickBook PicksOf(int id)`
  - `event Action Changed`: herhangi bir level, XP ya da güç leveli değişince bir kez çağrılır (aynı çağrı içinde birden çok değişiklik olsa da bir kez).
- `sealed class PickBook(int kitCount, int pickCount)`:
  - `int ChosenCount(int kit)`, `int OptionAt(int kit, int pick)` (seçilmemişse −1)
  - `bool TryChoose(int kit, int option, int picksUnlocked)`: option 0 ya da 1 olmalı.
  - `ushort Encode(int kit)`; `static int DecodeOption(ushort bits, int pick)`; `static int DecodeCount(ushort bits)`. Bit 2i = seçildi, bit 2i+1 = seçenek.
- `ProgressionSettings : ScriptableObject` (namespace `BuyucuArena.Progression`): Global Kısıtlar tablosundaki her sütun için 10 elemanlı dizi, XP kaynak alanları, `int[] PickLevels = {2,4,5,6,7,9}`, `int UltimateLevel = 10`. Varsayılan değerler tablodakilerdir. `ProgressionRules BuildRules()`.
- `SpellModifier : ScriptableObject` (namespace `BuyucuArena.Spells`), alanlar:
  - `string DisplayName`, `string Description` (Türkçe), `int TargetSlot` (0–2)
  - `byte GrantSpellId` (0 = yok)
  - `float DamageMultiplier = 1`, `CooldownMultiplier = 1`, `SpeedMultiplier = 1`, `RadiusMultiplier = 1`, `RangeMultiplier = 1`, `DelayMultiplier = 1`, `KnockbackMultiplier = 1`
  - `int ProjectileCount = 1`, `float SpreadDegrees = 0`
  - `ElementKind ElementOverride` (None = değişmez), `bool OverridesStatus`, `StatusKind StatusOverride`
- `readonly struct ResolvedSpell`: `byte SpellId`, `SpellKind Kind`, `int Damage`, `float CooldownSeconds`, `float Speed`, `float Radius`, `float Range`, `float DelaySeconds`, `float KnockbackStrength`, `int ProjectileCount`, `float SpreadDegrees`, `ElementKind Element`, `StatusKind AppliesStatus`, `SpellTags Tags`, `ZoneDefinition LeavesZone`
- `static class SpellResolver`:
  - `ResolvedSpell Resolve(SpellDefinition spell, IReadOnlyList<SpellModifier> modifiers, float cooldownMultiplier, float projectileSpeedMultiplier)`
  - Hasar seçenek çarpanlarıyla yuvarlanır. Taban hasarı 0'dan büyükse sonuç en az 1'dir; 0 ise 0 kalır. Level hasar çarpanı burada uygulanmaz (Task 3 uygular).
  - Mermi hızı çarpanı yalnızca `Projectile` türüne uygulanır.
  - `static Vector3 SpreadDirection(Vector3 forward, int index, int count, float spreadDegrees)`: yatay düzlemde, ortadaki mermi tam nişan yönündedir.

- [ ] **Step 1: Başarısız testleri yaz.** Değerler Global Kısıtlar tablosundandır; testler kuralları `ProgressionSettings` varsayılanlarından kurar.

```csharp
// ProgressionRulesTests
[Test] public void LevelForXp_UsesCumulativeTable()     // 0→1, 39→1, 40→2, 1449→9, 1450→10, 99999→10
[Test] public void StatsFor_ReadsTable_AndClamps()      // (1).Damage 0.5; (3).Damage 1.0; (8).Cooldown 0.8; (10).MaxHealth 190; (0)==(1); (11)==(10)
[Test] public void PowerLevel_FloorIsHighestMinusTwo()  // (3,7)→5; (6,7)→6; (1,2)→1; (9,10)→9
[Test] public void CatchUp_ClampedBetweenOneAndTwo()    // (3, 5f)→1.5; (1, 9f)→2.0; (6, 5f)→1.0
[Test] public void KillXp_AddsBountyOnlyUpward()        // (4,7)→150; (7,4)→60
[Test] public void Picks_AndUltimate_ByLevel()          // PicksUnlocked 1→0, 2→1, 4→2, 9→6, 10→6; HasUltimate 9 false, 10 true
[Test] public void Constructor_RejectsNonIncreasingXp()
// ProgressionLedgerTests
[Test] public void AddXp_AppliesCatchUpFromAverage()    // A,B join; B +330 → lv5; A +40 → avg 3 → ×1.5 = 60 → A lv2
[Test] public void AddPassive_KeepsFractions_NoCatchUp() // 0.4 s ×3 → XpOf 1 (1.2); behind player gets no bonus
[Test] public void PowerLevel_FollowsHighest_AndDropsWhenLeaderLeaves() // A lv7, B lv3 → B power 5; A Leave → B power 3
[Test] public void Eliminated_LeavesAverageAndHighest()
[Test] public void Changed_FiresOncePerLevelChange()
[Test] public void Leave_ThenJoin_StartsAtLevelOne()
// PickBookTests
[Test] public void TryChoose_RequiresUnlockedPick()     // unlocked 0 → false; unlocked 1 → true, OptionAt(0,0)==option; again with 1 → false
[Test] public void Kits_AreIndependent()
[Test] public void TryChoose_RejectsOptionOutsideZeroOne()
[Test] public void Encode_Decode_RoundTrips()           // 3 picks [1,0,1] → DecodeCount 3, options match
// SpellResolverTests  (Ateş Topu: 20 hasar, 0.6 s, hız 25, yarıçap 0.3, menzil 40)
[Test] public void NoModifiers_KeepsBaseValues()
[Test] public void Modifiers_Multiply_AndCountTakesMax() // Hızlı Ateş + Saçma Ateş, cd×0.8, speed×1.15 → dmg 8, speed 40.25, range 24, count 3, spread 10, cd 0.48
[Test] public void ElementAndStatusOverride_Apply()     // Islak Mızrak → Water, Wet; OverridesStatus with None → None
[Test] public void ZeroBaseDamage_StaysZero()
[Test] public void SpeedMultiplier_OnlyForProjectiles()
[Test] public void SpreadDirection_CenterIsForward_SidesSymmetric() // count 3, 10° → middle == forward; outer ±10°
```

- [ ] **Step 2:** `tools/run-tests.ps1` → derleme hatası (şef çalıştırır).
- [ ] **Step 3:** Sınıfları yukarıdaki imzalarla yaz. Ledger'da sık çağrılan metotlar (`AddXp`, `AddPassive`) bellek ayırmamalı.
- [ ] **Step 4:** `tools/run-tests.ps1` → tümü PASS.
- [ ] **Step 5: Commit.** `feat: add level, XP, pick and spell resolution rules`

---

### Task 6: Büyük arena, duvarlar ve Test Alanı

**Worker:** `unity-implementer` (Sonnet) · **Dalga 1**

**Dosyalar:**
- Değiştir: `Assets/_Project/Scripts/Editor/ArenaDevSceneBuilder.cs`

**Arayüzler:**
- Üretir:
  - Sahnede `TrainingArea` nesnesi ve altında `DummyAnchor_1..6` transform'ları. 1–4 sabit, 5–6 gezgin kukla yeridir. Gezgin kuklaların hattı, anchor'ın yerel X ekseninde ±3 m'dir.
  - Mesafe işaretleri: ince, düz küpler, collider'sız.
  - `public const string TrainingAreaName = "TrainingArea"`
- Ölçüler Global Kısıtlar → Arena bölümündedir.
- Duvarlar ve engeller mevcut engellerle aynı katmanda olmalı ki büyüler çarpsın.

- [ ] **Step 1:** Builder'ı güncelle. Sahne şef tarafından yeniden üretilir.
- [ ] **Step 2:** Şef sahneyi üretir ve testleri çalıştırır → PASS. Log'da hata olmamalı.
- [ ] **Step 3: Commit.** `feat: enlarge Arena_Dev with walls, more cover and a training area`

---

### Task 2: İlerleme verisi, seçenekler, son büyüler ve kit tabloları

**Worker:** GPT Sol 6.1 · **Dalga 2**

**Dosyalar:**
- Değiştir: `Assets/_Project/Scripts/Runtime/Spells/SpellKit.cs`, `Assets/_Project/Scripts/Editor/SpellAssetBuilder.cs`, `Assets/_Project/Scripts/Editor/KitSetup.cs`
- Oluştur: `Assets/_Project/Scripts/Editor/ProgressionAssetBuilder.cs`
- Test: `Assets/_Project/Tests/EditMode/Spells/SpellKitTests.cs`

**Arayüzler:**
- Tüketir: Task 1 (`SpellModifier`, `ProgressionSettings`).
- Üretir:
  - `SpellKit`: `SpellModifier[] PickOptions` (12 eleman; seçim i, seçenek o → indeks 2i+o), `byte UltimateSpellId`, `bool TryGetPickOption(int pick, int option, out SpellModifier modifier)`. `SpellIds` artık dizinin kopyasını döner (Plan 3'ten ertelenmiş küçük bulgu).
  - Asset'ler:
    - `Assets/_Project/Progression/ProgressionSettings.asset`
    - `Assets/_Project/Spells/Modifiers/<Kit>_<Level>_<Z|X>.asset` (36 adet, seçim tablosundan)
    - Son büyüler 8, 9, 10: `Meteor.asset`, `GlacialAge.asset`, `Cyclone.asset`. Bunlar `SpellCatalog`'a eklenir. Görselleri Task 7 bağlar.
  - `ProgressionAssetBuilder.Build()` menü öğesi; `SpellAssetBuilder.Build()` bunu da çağırır.
  - `public const string ProgressionSettingsPath`
- Builder tekrar çalıştırıldığında mevcut asset'leri günceller, kopya üretmez, görsel bağlantılarını korur (Plan 3 düzeni).

- [ ] **Step 1: Başarısız test yaz.** `SpellKitTests`: `TryGetPickOption` sınır dışı indekste `false`; `SpellIds` kopyası değiştirilince kit değişmez.
- [ ] **Step 2:** Sınıf ve builder'ları yaz.
- [ ] **Step 3:** Şef builder'ı batch modda çalıştırır, sonra testleri → PASS. Şef asset sayılarını kontrol eder: 36 seçenek, 3 son büyü, her kitte 12 seçenek dolu.
- [ ] **Step 4: Commit.** `feat: add progression data, pick options and ultimate spells`

---

### Task 3: Ağda XP, level, taban level, can ölçekleme ve seçim RPC'si

**Worker:** GPT Astra · **Dalga 2**

**Dosyalar:**
- Oluştur: `Assets/_Project/Scripts/Runtime/Player/PlayerProgression.cs`
- Değiştir: `Combat/Health.cs`, `Player/PlayerCombat.cs`, `Networking/PlayerSpawner.cs`, `Editor/PlayerPrefabBuilder.cs`, `Editor/ArenaDevSceneBuilder.cs`
- Test: `Assets/_Project/Tests/EditMode/Combat/HealthTests.cs` (mevcutsa genişlet)

**Arayüzler:**
- Tüketir: Task 1 (`ProgressionLedger`, `ProgressionRules`, `ProgressionSettings`).
- Üretir:
  - `Health.SetMax(int newMax)`: artışta mevcut can artış kadar yükselir. Düşüşte yeni tavana kırpılır ama ölü değilse en az 1 kalır. Ölüyken değişmez.
  - `PlayerProgression : NetworkBehaviour`:
    - `SyncVar<byte> Level`, `SyncVar<byte> PowerLevel`, `SyncVar<int> Xp`
    - Her kit için seçim bitleri: `ushort PicksOf(int kit)`, `event Action PicksChanged`
    - `LevelStats Stats`: güç levelinin istatistikleri, istemcide de okunabilir.
    - `int PendingPicks(int kit)`
    - `[ServerRpc] void RequestPick(byte option)`: sunucuda `PlayerCaster.Kit.Value` kiti için deftere yazar.
  - `PlayerSpawner`:
    - Defteri sahiplenir: katılma, ayrılma, eleme ve tick başına pasif XP.
    - `float ServerDamageMultiplierOf(int clientId)`: bilinmeyen kimlik için 1.
    - `void ServerAwardDamageXp(int attacker, int damageDealt)`, `ServerAwardReactionXp(int attacker)`.
    - Kill ve asist XP'si `ServerHandleDeath` içinde verilir.
    - `ServerAwardKillXp(int attacker, int victimLevel)`: Task 5 kukla kill'leri için.
    - `Changed` olayında yaşayan her oyuncunun `PlayerProgression` SyncVar'larını ve can tavanını günceller.
    - Doğarken `PlayerProgression` ve `Health` defterdeki değerlerle başlar (`PrepareServerSpawn` düzeni).
  - `PlayerCombat.ServerApplyHit`:
    - Saldıranın hasar çarpanı, Global Kısıtlar'daki yuvarlama kuralıyla toplam hasara (tepkime bonusu dahil) uygulanır.
    - Gerçekten düşülen can XP'ye çevrilir. Birincil isabette tepkime olursa tepkime XP'si verilir.
- Can tavanı `PlayerCombat` üzerinde `SyncVar<int> MaxHealth` ile istemciye gider (HUD bunu okur).

- [ ] **Step 1: Başarısız `HealthTests` yaz:** `SetMax_Increase_HealsByDifference` (100/150 → max 160 → 110), `SetMax_Decrease_ClampsButNeverKills` (10/150 → max 5 → 5; 3/150 → max 1 → 1), `SetMax_WhenDead_StaysDead`.
- [ ] **Step 2:** Uygula. `PlayerPrefabBuilder` prefab'a `PlayerProgression` ekler ve `ProgressionSettings` bağlar. `PlayerSpawner`'a `[SerializeField] ProgressionSettings` eklenir ve `ArenaDevSceneBuilder` bunu bağlar. Dalga 2'de `ArenaDevSceneBuilder`'ın başka sahibi yoktur.
- [ ] **Step 3:** `tools/run-tests.ps1` → PASS.
- [ ] **Step 4: Commit.** `feat: track match XP and levels on the server with power floor and scaled health`

---

### Task 4: Çözümlenmiş büyülerle büyü atma

**Worker:** GPT Astra · **Dalga 3**

**Dosyalar:**
- Değiştir: `Player/PlayerCaster.cs`, `Spells/SpellWorld.cs`, `Spells/SpellCooldowns.cs`, `Player/PlayerInputReader.cs`, `Assets/_Project/Input/PlayerControls.inputactions`
- Test: `Assets/_Project/Tests/EditMode/Spells/SpellCooldownsTests.cs` (genişlet)

**Arayüzler:**
- Tüketir: Task 1 (`SpellResolver`, `ResolvedSpell`), Task 2 (`SpellKit.PickOptions`, `UltimateSpellId`), Task 3 (`PlayerProgression`: `Stats`, `PicksOf`, `PicksChanged`, `Level`, `RequestPick`).
- Üretir:
  - `SpellCooldowns.SetCooldown(int slot, float seconds)`: son atış zamanını korur, yalnızca aralığı değiştirir.
  - `PlayerCaster`:
    - `SlotCount = 4`. Slot 3, gerçek level 10'da kitin son büyüsüdür.
    - Her kit ve slot için `ResolvedSpell`, seçim ya da güç leveli değişince yeniden çözülür (sunucu ve sahip istemci aynı veriden). Update'te bellek ayırmaz.
    - `string SlotName(int slot)` çözülmüş adı döner; `bool SlotUnlocked(int slot)`.
    - Z/X basışlarını tüketip `PlayerProgression.RequestPick` çağırır; kilitliyken de çalışır.
  - `SpellWorld`:
    - `ServerCast` ve `PlayLocalCast` `ResolvedSpell` alır.
    - Çoklu mermi `SpellResolver.SpreadDirection` ile dağılır. Tahmin anahtarı `(clientId, castSequence, projectileIndex)` olur.
    - RPC'ler görseller için hız, menzil ve yarıçapı taşır. Gözlemci, kendi katalog değerini değil bu değerleri kullanır.
    - İsabet, çözülmüş hasar, savrulma, element, durum ve etiketle yapılır. Zemin tepkimesi çözülmüş elementi kullanır.
  - `PlayerControls.inputactions`: `Cast3` = R, `PickLeft` = Z, `PickRight` = X. `PlayerInputReader.ConsumePickPressed(out int option)`.

- [ ] **Step 1: Başarısız test yaz.** `SetCooldown_KeepsLastCast_ChangesGap`: slot 0, 60 tick, 30'da atış → `SetCooldown(0, 0.25s=15 tick)` → 44'te false, 45'te true.
- [ ] **Step 2:** Uygula. Seçim yapılınca açık olan bekleme süresi sıfırlanmaz.
- [ ] **Step 3:** `tools/run-tests.ps1` → PASS.
- [ ] **Step 4: Commit.** `feat: cast resolved spells with picks, tempo, spreads and an ultimate slot`

---

### Task 5: Test kuklaları

**Worker:** GPT Astra · **Dalga 3**

**Dosyalar:**
- Oluştur: `Assets/_Project/Scripts/Runtime/Training/TrainingDummy.cs`, `DummySpawner.cs` (namespace `BuyucuArena.Training`), `Assets/_Project/Scripts/Editor/DummyPrefabBuilder.cs`
- Değiştir: `Player/PlayerCombat.cs`, gerekirse `Player/PlayerStatus.cs` ve `Player/NetworkPlayerMotor.cs`, `Editor/ArenaDevSceneBuilder.cs`
- Dokunma: `SpellWorld.cs`, `PlayerCaster.cs` (Task 4'ün)

**Arayüzler:**
- Tüketir: Task 3 (`PlayerSpawner.ServerAwardDamageXp`, `ServerAwardKillXp`, `ServerDamageMultiplierOf`), Task 6 (`TrainingArea`, `DummyAnchor_1..6`).
- Üretir:
  - Sunucu sahipli kukla prefab'ı `Assets/_Project/Prefabs/TrainingDummy.prefab`. `SpellWorld` onu `PlayerCombat` üzerinden bulur. Bu yüzden prefab `PlayerCombat` ve `PlayerStatus` taşır, böylece durum, tepkime ve savrulma oyuncularla aynı kodla çalışır.
  - `PlayerCombat.IsTrainingDummy`: ölüm `PlayerSpawner.ServerHandleDeath` yerine kuklanın sıfırlanmasına gider. Kukla isabetlerinde roster, asist ve ölüm bildirimi kullanılmaz. Kukla saldıran olarak hiçbir yerde sayılmaz.
  - Kukla davranışları Global Kısıtlar → Test kuklaları bölümündedir.
  - `DummySpawner`: sunucu başlayınca anchor'lara kuklaları doğurur, durunca temizler. `bool GrantsXp`.
  - `ArenaDevSceneBuilder` sahneye `DummySpawner` koyar ve anchor'ları bağlar.
- Hareket: kuklanın gövdesi sunucuda hareket eder ve gözlemcilere senkronlanır. Savrulma ve gezgin hareketi bunu kullanır. Bunun tahmin sistemiyle mi (sunucu sahipli replicate) yoksa ayrı, basit bir sunucu hareketiyle mi yapılacağını Astra seçer ve rapora gerekçesini yazar.

- [ ] **Step 1:** Uygula. Saf kısım varsa (sıfırlama zamanlayıcısı, gidip gelme yolu) EditMode testiyle gelsin: `Dummy_ResetsAfterFourSecondsWithoutDamage`, `Strafe_PingPongsWithinThreeMeters`.
- [ ] **Step 2:** Şef sahneyi ve prefab'ları üretir, testleri çalıştırır → PASS.
- [ ] **Step 3: Commit.** `feat: add training dummies to the training area`

---

### Task 7: Level atlama, yüksek level aurası ve son büyü görselleri

**Worker:** Opus 5.5 · **Dalga 4**

**Dosyalar:**
- Oluştur: `Assets/_Project/Scripts/Runtime/Feedback/LevelVisuals.cs`
- Değiştir: `Editor/FeedbackAssetBuilder.cs` ve/veya `Editor/ElementVisualsBuilder.cs`, `Editor/PlayerPrefabBuilder.cs`

**Arayüzler:**
- Tüketir: Task 3 (`PlayerProgression.Level`, `PowerLevel`), Task 2 (son büyü asset'leri).
- Üretir:
  - **Level atlayınca** herkesin gördüğü kısa bir halka ve ışık patlaması. Level 3, 8 ve 10'da daha büyük bir sürümü oynar.
  - **Gerçek level 8 ve üstü** oyuncularda herkesin gördüğü hafif, sürekli bir aura. Level 10'da aura güçlenir. Amaç önde olanın uzaktan tanınması (ödül avı).
  - **Meteor, Buzul Çağı ve Kasırga** için uyarı ve çarpma efektleri. Plan 3'teki havuzlu efekt düzeni kullanılır.
- Efektler kod ile üretilir (Plan 3 düzeni), elle prefab düzenlenmez.

- [ ] **Step 1:** Uygula. Şef builder'ları çalıştırır, testler → PASS.
- [ ] **Step 2: Commit.** `feat: add level-up, high-level aura and ultimate effects`

---

### Task 8: HUD

**Worker:** `unity-implementer` (Sonnet) · **Dalga 4**

**Dosyalar:**
- Değiştir: `Runtime/UI/DevHud.cs`, `README.md`
- Oluştur: `Runtime/UI/OverheadLabels.cs` (gerekiyorsa `Editor/HudSetup.cs` ile sahneye eklenir)

**Arayüzler:**
- Tüketir: Task 3 (`PlayerProgression`, `PlayerCombat.MaxHealth`), Task 4 (`SlotCount` 4, `SlotUnlocked`, `SlotName`), Task 2 (`SpellKit.TryGetPickOption` → seçenek adı ve açıklaması), Task 5 (`PlayerCombat.IsTrainingDummy`).
- Üretir:
  - **Level ve XP:** Can çubuğunun yanında `Lv 5` ve sonraki levele XP çubuğu. Güç leveli gerçek levelden yüksekse yanında `(güç 7)` yazar.
  - **Seçim paneli:** Bekleyen seçim varsa iki kart gösterilir: `[Z] Geniş Patlama — Patlama daha geniş, daha az hasar` ve `[X] Ani Patlama — …`. Seçim yapılınca sonraki bekleyen seçim gelir.
  - **R slotu:** Level 10 değilse soluk ve "Lv 10" yazılı görünür.
  - **Kilometre taşı yazısı:** Ekran ortasında 2 s: Level 3'te "Hasar açıldı!", level 8'de "Tempo arttı!", level 10'da "Son büyü hazır: R". Diğer level atlamalarda kısa bir "Level 5!".
  - **Baş üstü etiketler:** Diğer oyuncuların üstünde `Lv 7`; kuklaların üstünde can çubuğu ve aktif durumlar.
  - **README:** Kontroller (R, Z, X), level evreleri, seçim tablosu ve Test Alanı.

- [ ] **Step 1:** Uygula. Unity çalıştırılmaz.
- [ ] **Step 2:** Şef derler → PASS.
- [ ] **Step 3: Commit.** `feat: show level, XP, picks and overhead labels on the HUD`

---

## Plan sonu: tek oyun testi

Önce tek oyuncu, sonra Multiplayer Play Mode ile 3 oyuncu. Geliştiriciye adım adım verilir.

- [ ] Test Alanı'nda kuklalara her kitten büyü atılır. Hasar, durum, tepkime ve savrulma çalışır. Kukla 0 cana inince tam cana döner.
- [ ] Kuklalara vurarak level 3'e çıkılır. Level 1–2'de hasarın düşük, level 3'te belirgin şekilde yüksek olduğu görülür. "Hasar açıldı!" yazısı çıkar.
- [ ] Level 2'de seçim paneli çıkar; Z ve X ile seçim yapılır. Seçimin etkisi görülür (ör. Saçma Ateş'te üç mermi).
- [ ] Kit değiştirilince o kitin kendi seçimleri sorulur; geri dönünce eski seçimler durur.
- [ ] Level 8'de tempo farkı hissedilir. Level 10'da R ile son büyü atılır.
- [ ] Üç oyuncuyla: biri level 7'ye çıkar, diğeri level 3'te kalır. Geride kalanın HUD'unda `(güç 5)` görünür ve XP'si daha hızlı artar. Önde olanın aurası ve baş üstü leveli görülür.
- [ ] Arena büyümüştür, duvarlar dışarı düşmeyi engeller, büyüler duvar ve engellere çarpar.

## Plan sonunda elde edilen

Level 1'den 10'a ilerlenen, seçimlerle büyülerin tarz değiştirdiği, geride kalanın taban level ve yakalama bonusuyla oyunda kaldığı bir maç. Arena 70×70 m'dir ve tek başına test için kuklalı bir Test Alanı vardır. Plan 5 bunun üstüne lobi, class seçimi ve maç akışını (süre, maç sonu, sıfırlama) ekleyecek.
