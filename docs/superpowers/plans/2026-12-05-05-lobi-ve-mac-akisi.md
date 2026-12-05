# Plan 5 — Lobi, Maç Akışı ve Gerçek Arayüz: Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Hedef:** Bir akşamlık arkadaş oturumu baştan sona oynanabilir olur: ana menü → Steam lobisi → class seçimi ve hazır → 3-2-1 → süreli maç → kazanan ve skor tablosu → lobiye dönüş → yeni maç. IMGUI menü ve geliştirici HUD'u yerini UI Toolkit arayüzüne bırakır.

**Mimari:**
- **Kurallar saf C#'ta** (`BuyucuArena.Match`): lobi listesi, maç evreleri ve süreleri, kazanan ve sıralama, maç içi sayaçlar. EditMode testli.
- **İki sahne:** `MainMenu` (çevrimdışı; kalıcı `NetworkManager`, taşıma seçimi, Steam, bağlantı servisi) ve `Arena_Dev` (çevrimiçi; spawner, kuklalar, maç yöneticisi, dünya nesneleri). FishNet `DefaultScene` bağlanınca arenayı, kopunca menüyü yükler.
- **Lobi arenanın bir evresidir.** `MatchDirector` (sahne `NetworkBehaviour`'u) evreyi, ayarları, lobi listesini ve sonuçları SyncVar/SyncList ile taşır; istemci istekleri `ServerRpc` ile gelir ve sunucuda doğrulanır.
- **Hareket tahminine dokunulmaz.** Maç dışı evrelerde sunucu büyü ve hasarı reddeder; istemci girdiyi sıfırlar.

**Teknoloji:** Plan 1–4 ile aynı (Unity 6.3, URP, FishNet 4.7.4, Steamworks.NET + FishySteamworks). Arayüz için Unity'nin yerleşik UI Toolkit'i. Yeni paket yok.

**Spec:** `docs/superpowers/specs/2026-12-05-05-lobi-ve-mac-akisi-design.md` (ana tasarım: `docs/superpowers/specs/2026-11-29-buyucu-arena-design.md`).

**Dal:** `plan-5-lobi-ve-mac-akisi`, `plan-4-progression`'dan açılır (Plan 1–4 henüz main'e birleşmedi).

## Global Kısıtlar

Plan 1–4'ün kısıtları geçerli (`CLAUDE.md` → Conventions). Ek olarak:

**Maç ayarları ve süreler**

| Değer | Sayı |
|---|---|
| Oyuncu sınırı | 8 |
| Hak seçenekleri | 1, 2, 3, 4, 5 (varsayılan 3) |
| Süre seçenekleri | 300, 480, 600, 900 s (5 / 8 / 10 / 15 dk; varsayılan 480) |
| Geri sayım | 3 s |
| Maç sonu ekranı | 10 s, sonra otomatik lobi |
| Kill akışı | en fazla 5 satır, satır başına 6 s |
| Oyuncu adı | en fazla 16 karakter; boşsa `Oyuncu N` (N = ClientId + 1) |

**Kurallar** (spec §6):
- Başlat yalnız host'ta; şart: host hariç herkes hazır. Tek başına başlatmak serbest.
- Geri sayım ve maç süresince class ve hazır değişmez; host ayarları yalnız lobide değişir.
- Maç **en az 2 oyuncuyla başladıysa** hakkı kalan oyuncu sayısı ≤ 1 olunca hemen biter. Her maç süre dolunca ya da host "Maçı bitir" deyince biter.
- **Kazanan:** hakkı kalanlar arasında en çok hak → en çok kill → en çok verilen hasar; hepsi eşitse birlikte kazanırlar. Hakkı kalan kimse yoksa en son elenen(ler) kazanır.
- **Sıralama:** kazananlar; sonra hakkı kalanlar kazanan sırasıyla; sonra elenenler (en geç elenen önce); ayrılanlar en sonda (en geç ayrılan önce).
- **Verilen hasar** = gerçekten düşen can, yalnız oyuncu kurbanlarda.
- Maç ortasında gelen oyuncu doğmaz, izler; lobi listesinde görünür. Maç ortasında ayrılan elenmiş sayılır (sıralamada "ayrıldı").
- **Kuklalar yalnız tek kişiyle başlayan maçta** doğar, lobiye dönünce kaldırılır.
- Class maç boyunca sabit; 1/2/3 kit değiştirme kaldırılır. Kit numaraları: 0 Ateş, 1 Buz, 2 Fırtına.

**Class renkleri** (tek yerde, `ClassPalette`): Ateş `#E5533D`, Buz `#4FA3E8`, Fırtına `#F2C94C`.

**Oyuncuya görünen metinler** (aynen):

| Yer | Metin |
|---|---|
| Ana menü | `Büyücü Arena`, `Lobi kur`, `Host`, `Katıl`, `Ayarlar`, `Çık`, `Katılmak için Steam'den gelen daveti kabul et.`, ad kutusu etiketi `Adın` |
| Mesajlar | `Steam çalışmıyor, yerel modda`, `Bağlanılamadı`, `Bağlantı koptu`, `Ev sahibi ayrıldı`, `Lobi dolu`, `Lobi kurulamadı`, `Sunucu başlatılamadı` |
| Ayarlar | `Fare hassasiyeti`, `Y eksenini ters çevir`, `Tam ekran`, `Kapat` |
| Lobi | `LOBİ — {host adı}'nin odası ({n}/8)`, `Oyuncular`, `Class'ın`, `Ateş`, `Buz`, `Fırtına`, `Hazır`, `Bekliyor`, `(host)`, `Arkadaş davet et`, `Hak`, `Süre`, `{n} dk`, `Hazırım`, `Başlat`, `Ayrıl`, `Maçta — izliyor` (maç ortasında gelen) |
| Maç | `Kalan: {n} oyuncu`, `{n} sn sonra doğacaksın`, `Elendin — izliyorsun`, `İzleniyor: {ad} · Lv {n}`, kill akışı `{öldüren} ➜ {ölen}`, `{ad} elendi`, `{ad} öldü`, `{ad} ayrıldı` |
| ESC | `Devam`, `Ayarlar`, `Maçı bitir`, `Ayrıl` |
| Maç sonu | `{ad} kazandı!`, `Berabere: {ad}, {ad}`, sütunlar `Sıra`, `Oyuncu`, `Kill`, `Asist`, `Ölüm`, `Hasar`, `Level`, `ayrıldı`, `{n} sn sonra lobiye dönülüyor` |

**Dosya yerleri:** saf kurallar `Assets/_Project/Scripts/Runtime/Match/` (namespace `BuyucuArena.Match`); arayüz betikleri `Runtime/UI/` (`BuyucuArena.UI`); UXML/USS/PanelSettings `Assets/_Project/UI/`; testler `Assets/_Project/Tests/EditMode/Match/`.

## Görev Yönlendirmesi (orkestrasyon)

| Task | İş | Worker | Dalga |
|---|---|---|---|
| 1 | Maç kuralları: lobi listesi, evreler, kazanan, sıralama, sayaçlar (saf C# + test) | GPT Sol 6.1 | 1 |
| 2 | Sahne ayrımı: `MainMenu`, kalıcı `NetworkManager`, `DefaultScene`, bağlantı servisi | GPT Astra | 1 |
| 3 | UI Toolkit temeli: tema, panel ayarları, renk paleti, oyun ayarları ve Ayarlar paneli | Opus 5.5 (+ `ui-ux-pro-max`) | 1 |
| 4 | Sunucuda maç akışı: `MatchDirector`, spawner, kuklalar, sıfırlama, kill akışı, sonuçlar | GPT Astra | 2 |
| 5 | Oyuncu tarafı: kit kilidi, girdi kilidi, maç dışı hasar reddi, hasar sayacı, class rengi | GPT Sol 6.1 | 2 |
| 6 | Ana menü ekranı | `unity-implementer` (Sonnet) | 2 |
| 7 | Lobi, geri sayım ve maç sonu ekranları | `unity-implementer` (Sonnet) | 3 |
| 8 | Maç HUD'u, kill akışı, ESC menüsü, kafa üstü adlar | `unity-implementer` (Sonnet) | 3 |
| 9 | İzleyici kamerası | `unity-implementer` (Sonnet) | 3 |

**Paralel çalışma:**
- Aynı dalgadaki görevlerin dosya kümeleri ayrıktır; Unity'yi yalnız şef çalıştırır.
- **Builder sahipleri:** `MainMenuSceneBuilder` → dalga 1 Task 2, dalga 2 Task 6. `ArenaDevSceneBuilder` → dalga 1 Task 2, dalga 2 Task 4, dalga 3'te yalnız şef (Task 7/8/9 kendi `*UiSetup` sınıflarını yazar, şef builder'a tek satırla bağlar). `PlayerPrefabBuilder` → Task 5. `UiAssetBuilder` → Task 3.
- Dalga 3'te `PlayerCameraBinder` Task 8'e, `OverheadLabels` Task 8'e, `SpectatorCamera` Task 9'a aittir.
- Her görevden sonra şef diff'i okur, sahneleri üretir, testleri çalıştırır; ardından `code-reviewer`. Elle kontroller plan sonundaki oyun testinde toplanır.

## Review Focus

- **Geri sayım ya da maç sonu sırasında gelen oyuncu:** doğmamalı, süren maçın kazananını ya da sırasını etkilememeli; bir sonraki lobide normal üye olmalı. (Task 1 testi `Join_WhileLocked_IsSpectator` + Task 4)
- **Son iki oyuncu aynı tick'te elenir ya da son rakip ayrılır:** maç bir kez biter, kazanan en son elenen(ler)/kalan olur, maç takılı kalmaz. (Task 1 testi `Winners_NobodyLeft_LastEliminatedShare` + `Forfeit_CountsAsElimination` + Task 4)
- **Arka arkaya iki maç:** ikinci maç temiz başlar: herkes level 1 ve 0 XP, havada mermi ya da yerde alan yok, yeni hak ayarı geçerli, kuklalar yalnız tek kişilikse. (Task 1 testi `Flow_FullCycleTwice` + Task 4)
- **Host ayrılır:** istemciler ana menüye `Ev sahibi ayrıldı` ile döner (`Bağlantı koptu` değil), Steam lobisinden çıkılır, tekrar lobi kurulabilir. (Task 2 + Task 4)
- **FishNet ClientId'yi yeniden kullanır:** ayrılan oyuncunun kimliğiyle gelen yeni oyuncu eski adı, class'ı ya da maç sayaçlarını devralmamalı. (Task 1 testi `Leave_ThenRejoinSameId_StartsFresh` + Task 4)

---

### Task 1: Maç kuralları (saf C#)

**Worker:** GPT Sol 6.1 · **Dalga 1**

**Dosyalar:**
- Oluştur (`Runtime/Match/`): `MatchConfig.cs`, `MatchPhase.cs`, `MatchFlow.cs`, `LobbyRoster.cs`, `PlayerTally.cs`, `MatchRules.cs`
- Değiştir: `Runtime/Combat/MatchRoster.cs` (sayaçlar ve teslim)
- Test: `Tests/EditMode/Match/MatchFlowTests.cs`, `LobbyRosterTests.cs`, `MatchRulesTests.cs`; `Tests/EditMode/Combat/MatchRosterTests.cs`'e ekleme

**Arayüzler** (üretir):
- `readonly struct MatchConfig(int stocks, int durationSeconds)` ve `static class MatchOptions { int[] Stocks = {1,2,3,4,5}; int[] DurationsSeconds = {300,480,600,900}; MatchConfig Default /* (3,480) */; bool IsValid(MatchConfig) }`
- `enum MatchPhase : byte { Lobby, Countdown, Playing, Results }`, `enum MatchEndReason : byte { None, LastStanding, TimeUp, HostEnded }`
- `sealed class MatchFlow(float countdownSeconds = 3f, float resultsSeconds = 10f)`:
  - `MatchPhase Phase`, `float SecondsRemaining` (evrenin kalan süresi; Lobby'de 0), `MatchEndReason EndReason`
  - `bool TryStartCountdown(int matchDurationSeconds)` (yalnız Lobby'den), `bool TryEnd(MatchEndReason reason)` (yalnız Playing'den), `void Tick(float deltaSeconds)` (Countdown→Playing, süre dolunca `TryEnd(TimeUp)`, Results→Lobby)
  - `event Action<MatchPhase> PhaseChanged` (her geçişte bir kez)
- `sealed class LobbyMember { int ClientId; string Name; byte Kit; bool Ready; bool InMatch; }`
- `sealed class LobbyRoster`:
  - `const int MaxPlayers = 8`; `IReadOnlyList<LobbyMember> Members` (katılım sırası); `bool Locked { get; set; }`
  - `bool TryJoin(int clientId)` (dolu ya da varsa false; kilitliyken katılan `InMatch = false`), `void Leave(int clientId)`
  - `bool SetName(int clientId, string raw)`, `static string SanitizeName(string raw, int clientId)` (kontrol karakterleri atılır, kırpılır, 16 karakter, boşsa `Oyuncu {id+1}`)
  - `bool SetKit(int clientId, byte kit)` (kit < 3, kilitliyken false), `bool SetReady(int clientId, bool ready)` (kilitliyken false)
  - `bool CanStart(int hostClientId)`, `void ClearReady()`, `void MarkAllInMatch()` (maç başlarken üyeleri `InMatch = true` yapar), `bool TryGet(int clientId, out LobbyMember member)`
- `struct PlayerTally { int ClientId; int Stocks; int Kills; int Assists; int Deaths; int DamageDealt; int EliminationOrder; bool Left; }` (`EliminationOrder` 0 = elenmedi, sonra 1, 2, …)
- `static class MatchRules`:
  - `bool ShouldEndEarly(int startedWithPlayers, int playersWithStocks)`
  - `void DecideWinners(IReadOnlyList<PlayerTally> tallies, List<int> winnerIds)`
  - `void Rank(IReadOnlyList<PlayerTally> tallies, IReadOnlyList<int> winnerIds, List<PlayerTally> ranked)`
- `MatchRoster` eklemeleri: `void RecordDamage(int attackerClientId, int amount)`, `int DamageOf(int)`, `int DeathsOf(int)` (her `LoseStock` bir ölüm), `void Forfeit(int clientId)` (hakkı 0, `Left`, sıradaki eleme numarası; yoksa bir şey yapmaz), `int PlayersWithStocks`, `int ParticipantCount`, `void Snapshot(List<PlayerTally> into)`. Son hakkı kaybeden `LoseStock` da eleme numarası verir. Mevcut davranış ve testler korunur.

- [ ] **Step 1: Başarısız testleri yaz**

```csharp
// MatchFlowTests
[Test] public void StartCountdown_OnlyFromLobby()                // ikinci TryStartCountdown false; Playing'de false
[Test] public void Countdown_ThreeSeconds_ThenPlaying()          // Tick(2.9) Countdown; Tick(0.2) Playing, SecondsRemaining ≈ 480
[Test] public void TimeUp_EndsWithTimeUp_ThenTenSecondResults()  // Playing'de Tick(480) → Results, EndReason TimeUp; Tick(10) → Lobby
[Test] public void TryEnd_OnlyWhilePlaying_FiresOnce()           // iki TryEnd → bir PhaseChanged(Results)
[Test] public void Flow_FullCycleTwice()                         // Lobby→Countdown→Playing→Results→Lobby iki kez; ikinci turda süre yeni değerden

// LobbyRosterTests
[Test] public void Join_NinthPlayer_Rejected()
[Test] public void Join_WhileLocked_IsSpectator()                // Locked=true → TryJoin true, InMatch false; SetKit/SetReady false
[Test] public void CanStart_NeedsEveryoneButHostReady()          // tek host → true; host+2, biri hazır → false; ikisi hazır → true
[Test] public void SanitizeName_TrimsLimitsAndDefaults()         // "  Eren  "→"Eren"; 20 karakter → 16; "\n\t" → "Oyuncu 3" (id 2)
[Test] public void SetKit_RejectsOutOfRange_KeepsReady()         // kit 3 false; kit 1 true ve Ready değişmez
[Test] public void Leave_ThenRejoinSameId_StartsFresh()          // ad/kit/ready varsayılana döner

// MatchRulesTests
[Test] public void EndEarly_OnlyWhenStartedWithTwoOrMore()       // (1,1) false; (2,1) true; (3,2) false; (2,0) true
[Test] public void Winners_StocksThenKillsThenDamage()
[Test] public void Winners_FullTie_AllShare()
[Test] public void Winners_NobodyLeft_LastEliminatedShare()      // hepsi elendi; en büyük EliminationOrder kazanır, eşitse ikisi
[Test] public void Rank_WinnersAliveEliminatedThenLeft()

// MatchRosterTests (ek)
[Test] public void Forfeit_CountsAsElimination()                 // Left, Stocks 0, EliminationOrder sıradaki; PlayersWithStocks düşer
[Test] public void Damage_AndDeaths_AreTallied()
```

- [ ] **Step 2: Testleri çalıştır, derlenmediğini/başarısız olduğunu gör**
Run: `powershell -NoProfile -ExecutionPolicy Bypass -File tools/run-tests.ps1` (yalnız şef). Expected: yeni testler FAIL.
- [ ] **Step 3: Arayüzlerdeki tipleri uygula.** Aynı tick'teki iki eleme farklı numara alır (çağrı sırası); `DecideWinners` hakkı kalan yoksa yalnız en büyük numaraya sahip(ler)i seçer, `Left` olanlar dahil değildir. Hiç aday yoksa liste boş kalır.
- [ ] **Step 4: Testleri çalıştır.** Expected: hepsi PASS (186 eski test dahil).
- [ ] **Step 5: Commit** — `feat: add lobby roster, match flow and winner rules`

---

### Task 2: Sahne ayrımı ve bağlantı servisi

**Worker:** GPT Astra · **Dalga 1**

**Dosyalar:**
- Oluştur: `Editor/MainMenuSceneBuilder.cs`, `Runtime/Networking/ConnectionService.cs`, `Scenes/MainMenu.unity` (builder üretir)
- Değiştir: `Editor/ArenaDevSceneBuilder.cs` (NetworkManager, Bootstrap ve bağlantı bileşenleri çıkar; `ArenaSystems` nesnesi), `Runtime/Networking/ConnectionMenu.cs` (yalnız IMGUI çizim kalır, mantık servise geçer; Task 6 siler), `Runtime/Networking/DisconnectHandler.cs`, `Runtime/Training/DummySpawner.cs` (`RequireComponent(NetworkManager)` kalkar; `InstanceFinder` kullanır), `Runtime/Networking/PlayerSpawner.cs` (yalnız sahne değişikliğine uyum), `Editor/BuildScript.cs` gerekiyorsa

**Arayüzler** (üretir):
- `sealed class ConnectionService : MonoBehaviour` (NetworkManager nesnesinde, kalıcı):
  - `static ConnectionService Instance`
  - `void HostLocal()`, `void JoinLocal(string address)`, `void CreateSteamLobby()`, `void OpenInviteOverlay()`, `void Leave()`
  - `bool IsSteam` (`TransportSelector.Mode == Steam`), `bool IsConnected`, `bool IsHost`
  - `string PendingMessage` + `void SetPendingMessage(string)` + `string ConsumePendingMessage()` (menü sahnesi yüklenince gösterilir)
  - `static event Action BeforeHostStops`: host `Leave()` çağırınca önce bu tetiklenir, 0.25 s gerçek zaman beklenir, sonra sunucu durur (Task 4'ün `Ev sahibi ayrıldı` RPC'si gitsin diye).
  - `DisconnectHandler`: `PendingMessage` zaten doluysa `Bağlantı koptu`/`Bağlanılamadı` yazmaz.
- `MainMenu` sahnesi: `Bootstrap` (`SteamBootstrap`, `TransportSelector`), etkin değil kaydedilen `NetworkManager` (+ Tugboat, FishySteamworks, `SteamLobbyService`, `ConnectionService`, `DisconnectHandler`, geçici `ConnectionMenu`, `DefaultScene` offline=`MainMenu` online=`Arena_Dev`), kamera, ışık. NetworkManager sahneler arası korunur (FishNet varsayılanı); ikinci kez menüye dönüldüğünde kopya oluşmamalı.
- `Arena_Dev`: `ArenaSystems` nesnesinde `PlayerSpawner`, `DummySpawner`; mevcut `MatchEvents`, `ReactionEvents`, `ZoneWorld`, `SpellWorld` sahne nesneleri yerinde. Build listesi: `MainMenu` (0), `Arena_Dev` (1); `Assets/Scenes/SampleScene.unity` çıkar.
- Editörde Play her zaman `MainMenu`'den başlar: builder `EditorSceneManager.playModeStartScene`'i ayarlar.

- [ ] **Step 1: Builder'ları yaz ve çalıştır.** Run (şef): `Unity.exe -batchmode -nographics -quit -projectPath C:\Dev\BuyucuArena -executeMethod BuyucuArena.Editor.MainMenuSceneBuilder.Build -logFile Logs/build-menu.log`, ardından `ArenaDevSceneBuilder.Build`. Expected: iki sahne kaydedilir, logda hata yok.
- [ ] **Step 2: Testleri çalıştır.** Expected: PASS.
- [ ] **Step 3: Davranış bugünküyle aynı kalmalı** (oyuncular bağlanınca doğar; Task 4 değiştirecek). Şef MPPM ile kısa kontrol: Host → arena yüklenir, oyuncu doğar; Ayrıl → menüye dönülür; tekrar Host çalışır.
- [ ] **Step 4: Commit** — `feat: split main menu and arena scenes with a persistent connection service`

---

### Task 3: UI Toolkit temeli, oyun ayarları ve Ayarlar paneli

**Worker:** Opus 5.5 (`ui-ux-pro-max` ile görsel dil) · **Dalga 1**

**Dosyalar:**
- Oluştur: `Editor/UiAssetBuilder.cs`; `UI/BuyucuTheme.tss`, `UI/Common.uss`, `UI/SettingsPanel.uxml`, `UI/PanelSettings.asset` (builder üretir); `Runtime/UI/ClassPalette.cs`, `Runtime/UI/GameSettings.cs`, `Runtime/UI/SettingsPanel.cs`
- Test: `Tests/EditMode/UI/GameSettingsTests.cs`

**Arayüzler** (üretir):
- `static class ClassPalette { Color ColorOf(byte kit); string NameOf(byte kit); /* 0 Ateş, 1 Buz, 2 Fırtına; aralık dışı → gri, "?" */ string UssClassOf(byte kit); /* "class-fire" | "class-frost" | "class-storm" */ }`
- `static class GameSettings` (`PlayerPrefs`): `float MouseSensitivity` (0.25–3, varsayılan 1), `bool InvertY` (false), `bool Fullscreen` (true), `string PlayerName` (varsayılan `Oyuncu`), `void ApplyDisplay()`, `event Action Changed`. Değerler okunurken aralığa kırpılır.
- `UiAssetBuilder.Build()`: tema (`@import url("unity-theme://default");` + `Common.uss`) ve `PanelSettings` (Scale With Screen Size, 1920×1080 referans, eşleşme 0.5) üretir; `public const string PanelSettingsPath`.
- `Common.uss`: diğer ekranların kullanacağı sınıflar: `.panel` (koyu yarı saydam), `.title`, `.button`, `.button--primary`, `.button--disabled`, `.label-muted`, `.class-fire/.class-frost/.class-storm` (kenar ve yazı rengi), `.bar`, `.bar__fill`. Görsel dili bu görev belirler; diğer görevler yeni renk tanımlamaz.
- `sealed class SettingsPanel : MonoBehaviour` (bir `UIDocument` üzerinde değil; verilen `VisualElement`'e bağlanır): `static SettingsPanel Attach(VisualElement host)`, `void Show()`, `void Hide()`, `event Action Closed`. Kaydırıcı, iki onay kutusu, `Kapat`.

- [ ] **Step 1: Başarısız test yaz**

```csharp
[Test] public void Sensitivity_ClampedAndPersisted()   // 10 → 3; 0 → 0.25; yeniden okununca aynı
[Test] public void PlayerName_DefaultsToOyuncu()       // anahtar silinince "Oyuncu"
[Test] public void ClassPalette_KnownAndUnknownKits()  // NameOf(0)=="Ateş", (2)=="Fırtına", (7)=="?"
```
(Testler `PlayerPrefs` anahtarlarını `SetUp`/`TearDown`'da yedekleyip geri yükler.)
- [ ] **Step 2: Testleri çalıştır.** Expected: FAIL.
- [ ] **Step 3: Uygula; builder'ı çalıştır** (`-executeMethod BuyucuArena.Editor.UiAssetBuilder.Build`). Expected: `.tss`, `PanelSettings.asset` oluşur.
- [ ] **Step 4: Testler PASS.**
- [ ] **Step 5: Commit** — `feat: add UI Toolkit theme, class palette and settings panel`

---

### Task 4: Sunucuda maç akışı

**Worker:** GPT Astra · **Dalga 2**

**Dosyalar:**
- Oluştur: `Runtime/Match/MatchDirector.cs` (NetworkBehaviour), `Runtime/Match/LobbyEntry.cs`, `Runtime/Match/ResultRow.cs`, `Runtime/Match/KillFeedEntry.cs`, `Runtime/Networking/PlayerIdentity.cs`
- Değiştir: `Runtime/Networking/PlayerSpawner.cs`, `Runtime/Training/DummySpawner.cs`, `Runtime/Spells/SpellWorld.cs`, `Runtime/Elements/ZoneWorld.cs`, `Runtime/Combat/MatchEvents.cs`, `Editor/ArenaDevSceneBuilder.cs`

**Arayüzler:**
- Tüketir: Task 1'in tamamı; `ConnectionService.BeforeHostStops`, `SetPendingMessage` (Task 2); `GameSettings.PlayerName` (Task 3).
- Üretir:
  - `struct LobbyEntry { int ClientId; string Name; byte Kit; bool Ready; bool InMatch; }`, `struct ResultRow { int Rank; int ClientId; string Name; byte Kit; int Kills; int Assists; int Deaths; int DamageDealt; int Level; bool Winner; bool Left; }`, `struct KillFeedEntry { KillFeedKind Kind; string ActorName; byte ActorKit; string TargetName; byte TargetKit; bool Eliminated; }`, `enum KillFeedKind : byte { Kill, Died, Left }`
  - `sealed class MatchDirector : NetworkBehaviour`:
    - `static MatchDirector Instance`
    - SyncVar'lar: `MatchPhase Phase`, `byte Stocks`, `ushort DurationSeconds`, `int HostClientId`, `MatchEndReason EndReason`; `float SecondsRemaining { get; }` (istemcide en fazla 0.2 s sapma), `int PlayersWithStocks { get; }`
    - SyncList'ler: `LobbyEntries` (`LobbyEntry`), `Results` (`ResultRow`)
    - `bool TryGetEntry(int clientId, out LobbyEntry entry)`, `bool IsLocalHost`, `bool LocalIsSpectator` (yerel istemci maçta değil ya da elendi)
    - İstekler (yerel istemciden çağrılır, sunucuda doğrulanır): `RequestKit(byte kit)`, `RequestReady(bool ready)`, `RequestConfig(byte stocks, ushort durationSeconds)` (yalnız host, yalnız Lobby, `MatchOptions.IsValid`), `RequestStart()` (yalnız host, `CanStart`), `RequestEndMatch()` (yalnız host, yalnız Playing → `HostEnded`)
    - İstemci olayları (static): `event Action<KillFeedEntry> KillFeed`, `event Action PhaseChanged`, `event Action EntriesChanged`
  - `static class PlayerIdentity { string LocalName { get; } }`: Steam modunda `SteamFriends.GetPersonaName()`, değilse `GameSettings.PlayerName`. İstemci bağlanınca ad bir kez sunucuya gönderilir (`LobbyRoster.SetName`).
  - `PlayerSpawner`: bağlanınca otomatik doğurma kalkar. `void ServerStartMatch(IReadOnlyList<LobbyMember> members, MatchConfig config)`, `void ServerResetToLobby()`, `bool ServerMatchLive` (Phase == Playing), `void ServerRecordDamageDealt(int attackerClientId, int amount)`, `readonly struct DeathReport { int KillerClientId; int VictimClientId; bool Eliminated; }` ve `event Action<DeathReport> ServerDeath` (öldüren yoksa ya da kendisiyse `KillerClientId = -1` → kill akışında `Died`), `void ServerSnapshot(List<PlayerTally>)`, `int ServerLevelOf(int)` (var).
  - `DummySpawner`: sunucu açılınca kendiliğinden doğurmaz; `void ServerSpawnDummies()`, `void ServerClearDummies()`.
  - `SpellWorld.ServerClearAll()` ve `ZoneWorld.ServerClearAll()`: sunucu kayıtlarını siler ve istemci görsellerini bir `ObserversRpc` ile temizler.

**Davranış** (Global Kısıtlar'daki kurallar + aşağıdakiler):
- Bağlanan istemci `LobbyRoster.TryJoin`; dolu ise bir `TargetRpc` ile `Lobi dolu` mesajı gönderilir ve 0.5 s sonra bağlantı kesilir. İstemci bu mesajı `ConnectionService.SetPendingMessage` ile saklar.
- Başlat: `Countdown` (3 s; roster kilitli) → `Playing`: `ServerStartMatch` her üyeyi kendi kitiyle, ayarlanan hakla doğurur; tek üye varsa kuklalar doğar. Maç ortasında gelen izler.
- Ölüm ve ayrılış kill akışına `ObserversRpc` ile gider; ayrılan Playing'de `Forfeit` edilir.
- Bitiş (`ShouldEndEarly`, süre, host): girdi ve hasar kapanır, `Results` doldurulur (`DecideWinners` + `Rank`, ad/kit maç başındaki değerlerle), 10 s sonra `ServerResetToLobby`: oyuncular despawn, bekleyen doğmalar iptal, `SpellWorld`/`ZoneWorld` temizlenir, kuklalar kaldırılır, roster ve ilerleme defteri yeniden kurulur, `ClearReady`, kilit açılır; kit ve ayarlar korunur.
- Host `Leave` → `BeforeHostStops` → `ObserversRpc` → istemciler `SetPendingMessage("Ev sahibi ayrıldı")`.

- [ ] **Step 1:** Task 1 testleri bu görevin kurallarını taşır; ek EditMode testi gerekmiyor. Kodu yaz.
- [ ] **Step 2: Sahneyi üret** (`ArenaDevSceneBuilder.Build`, `MatchDirector` NetworkObject'li sahne nesnesi). Expected: hata yok.
- [ ] **Step 3: Testleri çalıştır.** Expected: PASS.
- [ ] **Step 4: Şef MPPM kontrolü:** lobi ekranı henüz yok (Task 7); bu adımda yalnız "bağlanınca kimse doğmuyor, konsolda hata yok" doğrulanır. Tam akış plan sonundaki testte.
- [ ] **Step 5: Commit** — `feat: run lobby and match flow on the server`

---

### Task 5: Oyuncu tarafı: kit kilidi, girdi kilidi, hasar reddi, sayaç, class rengi

**Worker:** GPT Sol 6.1 · **Dalga 2**

**Dosyalar:**
- Değiştir: `Runtime/Player/PlayerCaster.cs` (kit değiştirme `ServerRpc`'si ve tuşları kalkar; `ServerSetInitialKit` kalır), `Runtime/Player/PlayerInputReader.cs`, `Input/PlayerControls.inputactions` (`Kit0/1/2` silinir), `Runtime/Player/PlayerCombat.cs`
- Oluştur: `Runtime/Player/PlayerAppearance.cs`
- Değiştir: `Editor/PlayerPrefabBuilder.cs` (`PlayerAppearance` eklenir)

**Arayüzler:**
- Tüketir: `PlayerSpawner.ServerMatchLive`, `PlayerSpawner.ServerRecordDamageDealt` (Task 4 imzaları; aynı dalgada yazılır, şef birleştirir), `ClassPalette.ColorOf` (Task 3).
- Üretir:
  - `PlayerInputReader.SetBlocked(object owner, bool blocked)` (birden çok sahip; biri bile engelliyorsa `Move`/`Look` sıfır, tüm `Consume*` false) ve `static bool AnyLocalBlock`.
  - `PlayerCombat`: `ServerMatchLive` false iken her isabet `Ignored`; oyuncu kurbanda (`!IsTrainingDummy`) `damageDealt > 0` ise `ServerRecordDamageDealt(attacker, damageDealt)`.
  - `PlayerCaster`: `ServerMatchLive` false iken sunucu büyüyü reddeder.
  - `PlayerAppearance : NetworkBehaviour`: `Kit` SyncVar'ına göre `Graphics/Body` renderer'ını `MaterialPropertyBlock` ile `ClassPalette.ColorOf(kit)` rengine boyar (her istemcide, değişince).

- [ ] **Step 1:** Mevcut testlerde kit değiştirmeye dayanan varsa güncelle; yeni saf kural yok.
- [ ] **Step 2: Prefab ve sahneyi üret** (`PlayerPrefabBuilder` → `ArenaDevSceneBuilder`). Expected: hata yok.
- [ ] **Step 3: Testler PASS.**
- [ ] **Step 4: Commit** — `feat: lock class per match, gate combat outside play and tint by class`

---

### Task 6: Ana menü ekranı

**Worker:** `unity-implementer` (Sonnet) · **Dalga 2**

**Dosyalar:**
- Oluştur: `UI/MainMenu.uxml`, `UI/MainMenu.uss`, `Runtime/UI/MainMenuScreen.cs`, `Editor/MainMenuUiSetup.cs`
- Değiştir: `Editor/MainMenuSceneBuilder.cs` (`UIDocument` + `MainMenuScreen`), sil: `Runtime/Networking/ConnectionMenu.cs` (ve `DisconnectHandler`'ın ona bağımlılığı servise taşınır)

**Arayüzler:** Tüketir `ConnectionService` (Task 2), `GameSettings`, `SettingsPanel`, `PanelSettingsPath` (Task 3). Üretir: yok.

**Davranış:** Spec §6.1. Steam modunda `Lobi kur` / `Ayarlar` / `Çık` + davet yazısı; yerel modda `Adın` kutusu, `Host`, adres kutusu (varsayılan `localhost`) + `Katıl`, `Ayarlar`, `Çık`. `ConsumePendingMessage()` ve `Steam çalışmıyor, yerel modda` mesaj satırında. Bağlanırken butonlar pasif. Menüde imleç serbest.

- [ ] **Step 1: Sahneyi üret** (`MainMenuSceneBuilder.Build`). Expected: hata yok.
- [ ] **Step 2: Testler PASS.**
- [ ] **Step 3: Commit** — `feat: add the main menu screen`

---

### Task 7: Lobi, geri sayım ve maç sonu ekranları

**Worker:** `unity-implementer` (Sonnet) · **Dalga 3**

**Dosyalar:**
- Oluştur: `UI/Lobby.uxml`, `UI/Lobby.uss`, `UI/Results.uxml`, `UI/Results.uss`, `Runtime/UI/LobbyScreen.cs`, `Runtime/UI/CountdownView.cs`, `Runtime/UI/ResultsScreen.cs`, `Editor/LobbyUiSetup.cs` (`public static void ConfigureScene()`; şef `ArenaDevSceneBuilder`'a bağlar)

**Arayüzler:** Tüketir `MatchDirector` (Task 4), `ConnectionService.OpenInviteOverlay/Leave/IsSteam` (Task 2), `ClassPalette`, `Common.uss` (Task 3), `SpellLoadout`/`SpellKit` (slot adları ve açılış levelleri). Üretir: yok.

**Davranış:** Spec §6.2 ve §6.5. Lobi yalnız `Phase == Lobby`'de; host olmayanlarda hak/süre salt okunur ve `Başlat` görünmez; `Başlat` `CanStart` değilken pasif; `Arkadaş davet et` yalnız Steam'de. Maç ortasında gelen kişinin satırında `Maçta — izliyor`. Geri sayım ekranın ortasında büyük 3-2-1. Maç sonu: başlık, tablo (`Results` sırasıyla), kazanan satırı vurgulu, ayrılana `ayrıldı`, alt satırda kalan saniye. Lobi ve maç sonunda imleç serbest ve oyun girdisi engelli (`SetBlocked`).

- [ ] **Step 1: Şef sahneyi üretir.** Expected: hata yok.
- [ ] **Step 2: Testler PASS.**
- [ ] **Step 3: Commit** — `feat: add lobby, countdown and results screens`

---

### Task 8: Maç HUD'u, kill akışı, ESC menüsü, kafa üstü adlar

**Worker:** `unity-implementer` (Sonnet) · **Dalga 3**

**Dosyalar:**
- Oluştur: `UI/Hud.uxml`, `UI/Hud.uss`, `UI/PauseMenu.uxml`, `Runtime/UI/HudScreen.cs`, `Runtime/UI/KillFeedView.cs`, `Runtime/UI/PauseMenu.cs`
- Değiştir: `Editor/HudSetup.cs` (DevHud yerine HUD; `Crosshair` kalabilir ya da HUD'a taşınır), `Runtime/UI/OverheadLabels.cs` (`{ad} · Lv {n}`, class renginde), `Runtime/Player/PlayerCameraBinder.cs` (ESC artık `PauseMenu`'yu açar; hassasiyet ve Y tersleme `GameSettings`'ten)
- Sil: `Runtime/UI/DevHud.cs`

**Arayüzler:** Tüketir `MatchDirector` (süre, `PlayersWithStocks`, `KillFeed`, `TryGetEntry`, `RequestEndMatch`, `IsLocalHost`), `MatchEvents.OnLocalDied/OnLocalEliminated`, `PlayerInputReader.SetBlocked`, `ConnectionService.Leave`, `SettingsPanel`, mevcut `PlayerCaster`/`PlayerProgression`/`PlayerCombat` okuyucuları (DevHud'un kullandıkları). Üretir: `PauseMenu.IsOpen` (static bool).

**Davranış:** Spec §6.3, yerleşim A. DevHud'daki her bilgi yeni HUD'da: level, haklar, can, XP, 4 slot (kilitli slot soluk + açılış leveli, bekleme saniyesi ve dolgu), Z/X kartları ve imleç serbestken ipucu, level atlama ve kilometre taşı yazıları, ölüm/eleme yazıları. HUD yalnız `Phase == Playing` ve yerel oyuncu varken görünür; süre ve kill akışı izlerken de görünür. ESC: `Devam`, `Ayarlar`, host'ta `Maçı bitir`, `Ayrıl`; açıkken imleç serbest, girdi engelli, oyun durmaz.

- [ ] **Step 1: Şef sahneyi üretir.** Expected: hata yok.
- [ ] **Step 2: Testler PASS.**
- [ ] **Step 3: Commit** — `feat: add match HUD, kill feed, pause menu and name tags`

---

### Task 9: İzleyici kamerası

**Worker:** `unity-implementer` (Sonnet) · **Dalga 3**

**Dosyalar:**
- Oluştur: `Runtime/Player/SpectatorCamera.cs`, `UI/Spectator.uxml`, `Runtime/UI/SpectatorView.cs`, `Editor/SpectatorSetup.cs` (`ConfigureScene()`; şef bağlar)

**Arayüzler:** Tüketir `MatchDirector.LocalIsSpectator`, `Phase`, `TryGetEntry`; sahnedeki `CinemachineCamera`; oyuncu nesnelerinin `CameraTarget` alt nesnesi ve `PlayerProgression.Level`, `PlayerCombat` canı. Üretir: `SpectatorCamera.Target` (`NetworkObject`, null olabilir).

**Davranış:** Spec §6.4. Sol/sağ tık sonraki/önceki canlı oyuncu (kuklalar hariç); hedef ölür ya da kaybolursa hemen sıradakine geçer; kimse yoksa arenanın üstünde sabit genel görünüm. Lobi evresinde aynı genel görünüm yavaşça döner. Alt ortada `İzleniyor: {ad} · Lv {n}` ve hedefin can barı.

- [ ] **Step 1: Şef sahneyi üretir.** Expected: hata yok.
- [ ] **Step 2: Testler PASS.**
- [ ] **Step 3: Commit** — `feat: add spectator camera`

---

## Plan sonu: oyun testi

Şef: tüm builder'ları sırayla çalıştırır (`UiAssetBuilder` → `PlayerPrefabBuilder` → `ArenaDevSceneBuilder` → `MainMenuSceneBuilder`), testleri çalıştırır, `Arena_Dev` fileID oynamalarını geri alır, `code-reviewer` ile tüm dalı inceletir, Windows build alır. Geliştiriciye iki numaralı test listesi verilir:

1. **Tek bilgisayar (editör, MPPM 2 oyuncu):** menü → Host → lobi; ikinci oyuncu katılır, class seçer, hazır; host hak 2 / süre 5 dk ayarlar ve başlatır; geri sayım; kill akışı; ESC menüsü; birini iki kez öldür → izleyici kamerası; maç sonu tablosu; 10 s sonra lobi; ikinci maç temiz başlar; tek başına başlatınca kuklalar çıkar; host ayrılınca diğer oyuncu `Ev sahibi ayrıldı` görür.
2. **İki bilgisayar, Steam:** Lobi kur → Arkadaş davet et → davet kabul → aynı akış; arkadaşın adı Steam adıyla görünür.

## Plan sonunda elde edilen

Arkadaşlarla Steam üzerinden baştan sona oynanabilen bir akşam: menü, lobi, class seçimi, süreli maç, net kazanan, skor tablosu, izleyici kamerası ve tekrar. Karakterler hâlâ class rengine boyalı kapsül; KayKit görselleri Plan 6'da.
