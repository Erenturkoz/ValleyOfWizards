# Plan 1 — Temel ve Ağ Hareketi: Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Hedef:** İki ya da daha fazla oyuncunun (önce aynı bilgisayarda, sonra Steam üzerinden arkadaşlarla) aynı arenada üçüncü şahıs kamerayla koşup dodge atabildiği, sunucu otoriteli ve tahminli hareket altyapısı.

**Mimari:** Oyun mantığı (hareket hesabı, dodge zamanlaması) Unity'den bağımsız saf C# sınıflarında durur ve EditMode testleriyle doğrulanır. Ağ katmanı Fish-Networking'in tahmin sistemiyle (Replicate/Reconcile) bu saf sınıfları çağırır: istemci girdisini anında tahmin eder, sunucu aynı kodu çalıştırıp otoriter sonucu geri yollar. Taşıma katmanı değiştirilebilir: geliştirmede yerel UDP (Tugboat), arkadaşlarla Steam (FishySteamworks).

**Teknoloji:** Unity 6 LTS (URP), C#, Fish-Networking 4.x, Input System, Cinemachine 3, Multiplayer Play Mode, Steamworks.NET, FishySteamworks, Unity Test Framework, Git + Git LFS.

**Spec:** `docs/superpowers/specs/2026-11-29-buyucu-arena-design.md`

## Plan serisi (1. aşama — arkadaş sürümü)

1. **Temel ve ağ hareketi** ← bu plan
2. Büyü sistemi: veri odaklı büyüler, mermi/alan, hasar, can, hak, yeniden doğma, vuruş hissi
3. Durumlar, element tepkimeleri ve class içi kombolar
4. Maç içi level, skill ağacı, yakalama bonusu ve ödül avı
5. Lobi ve maç akışı: özel lobi ayarları, süre/eşitlik kuralları, izleyici, maç sonu ekranı, HUD
6. İçerik: 3 class (Ateş, Buz, Fırtına), arena haritası, efektler, sesler, karakter animasyonları

Her plan bir önceki bittikten sonra, o anki koda bakılarak yazılır.

## Global Kısıtlar

- Unity sürümü: güncel **Unity 6 LTS**, şablon **Universal 3D (URP)**. Scripting backend: **Mono** (IL2CPP'ye gerek yok).
- Proje yolu yalnızca ASCII karakter içerir: **`C:\Dev\BuyucuArena`**. Mevcut klasördeki "ş" bazı Unity araçlarında sorun çıkarabilir, bu yüzden `docs/` klasörü oraya taşınır.
- Tüm oyun kodu `Assets/_Project/` altında, namespace **`BuyucuArena`** ile başlar.
- **Sunucu otoriteli:** Konum, dodge ve sonraki planlarda isabet/hasar yalnızca sunucuda kesinleşir. İstemci yalnızca girdi gönderir.
- Oyun mantığı mümkün olduğunca `MonoBehaviour`'dan bağımsız saf C# sınıflarında tutulur ve EditMode testleriyle doğrulanır.
- Geliştirme sırasında Steam App ID **480** (Valve test uygulaması) kullanılır.
- Kullanılan her dış kaynak (paket, model, ses) lisansıyla birlikte `CREDITS.md`'ye yazılır.
- Kod portfolyo kalitesinde olmalı: anlamlı isimler, küçük ve tek sorumluluklu dosyalar, gerekmedikçe yorum yok.
- Kod ve commit mesajları İngilizce; kullanıcıya dönük oyun metinleri Türkçe.

## Review Focus

- **Host oyundan çıkarsa:** İstemciler çökmez, "Bağlantı koptu" mesajıyla ana menüye döner. (Görev 4)
- **Geç katılan oyuncu:** Diğerleri hareket halindeyken katılan oyuncu herkesi doğru yerde görür, diğerleri de onu görür. (Görev 4)
- **Gecikme ve paket kaybı:** 150 ms gecikme ve %2 paket kaybında kendi karakterin titremeden hareket eder, diğerleri akıcı görünür. (Görev 4)
- **Dodge spam'i:** Bekleme süresi dolmadan basılan dodge sunucuda da reddedilir. İstemci hile yapsa bile sunucu ikinci dodge'u kabul etmez. (Görev 3 testleri + Görev 4)
- **Steam kapalıyken oyunu açmak:** Oyun çökmez. "Steam çalışmıyor" uyarısı verir ve yerel (Tugboat) moda düşer. (Görev 5)

---

### Görev 1: Proje kurulumu, sürüm kontrolü ve test altyapısı

Bu görevin bir kısmını kullanıcı Unity arayüzünde elle yapar. Claude her adımda hangi menüye tıklanacağını söyler.

**Dosyalar:**
- Oluştur: `C:\Dev\BuyucuArena\` (Unity projesi, repo kökü)
- Taşı: `docs/` → `C:\Dev\BuyucuArena\docs\`
- Oluştur: `.gitignore` (Unity için standart: `Library/`, `Temp/`, `Obj/`, `Build/`, `Builds/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.sln`, `.vs/`)
- Oluştur: `.gitattributes` (LFS: `*.fbx *.png *.psd *.wav *.mp3 *.ogg *.tga *.exr`; `*.unity *.prefab *.asset` için `merge=unityyamlmerge eol=lf`)
- Oluştur: `Assets/_Project/Scripts/Runtime/BuyucuArena.Runtime.asmdef`
- Oluştur: `Assets/_Project/Tests/EditMode/BuyucuArena.Tests.EditMode.asmdef` (Editor platformu, `BuyucuArena.Runtime` ve test assembly'lerine referans)
- Oluştur: `Assets/_Project/Tests/EditMode/SmokeTests.cs`
- Oluştur: `tools/run-tests.ps1`
- Oluştur: `README.md`, `CREDITS.md`

**Arayüzler:**
- Üretir: `BuyucuArena.Runtime` assembly'si (sonraki tüm runtime kodu), `BuyucuArena.Tests.EditMode` assembly'si, `tools/run-tests.ps1` (tüm görevlerin test komutu).

- [ ] **Adım 1 (kullanıcı):** Unity Hub'ı kur, güncel Unity 6 LTS sürümünü yükle (Windows Dedicated Server Build Support modülünü de işaretle; 2. aşamada lazım olacak). Hub'da **New Project → Universal 3D**, isim `BuyucuArena`, konum `C:\Dev`. Proje açılınca kapat.
- [ ] **Adım 2:** `docs/` klasörünü `C:\Dev\BuyucuArena\docs\` altına taşı. Claude oturumun çalışma klasörünü `C:\Dev\BuyucuArena` olarak değiştirir.
- [ ] **Adım 3:** `git init`, `git lfs install`, `.gitignore` ve `.gitattributes` dosyalarını yaz.
- [ ] **Adım 4:** İki asmdef dosyasını ve şu smoke testi yaz:

```csharp
[Test] public void TestRunner_Works() => Assert.Pass();
```

- [ ] **Adım 5:** `tools/run-tests.ps1` dosyasını yaz. Script, Hub'ın kurduğu `Unity.exe`'yi `C:\Program Files\Unity\Hub\Editor\<sürüm>\Editor\` altında bulur ve şunu çalıştırır: `-batchmode -nographics -projectPath <repo> -runTests -testPlatform EditMode -testResults <repo>\Logs\test-results.xml -logFile <repo>\Logs\test-run.log`. Ardından XML'deki `total/passed/failed` değerlerini yazdırır ve başarısızlıkta exit code 1 döner. Unity editörü bu proje açıkken batch mode çalışmaz; script bunu tespit edip "Önce Unity'yi kapat" mesajı verir.
- [ ] **Adım 6: Doğrulama.** Çalıştır: `powershell -File tools/run-tests.ps1` → Beklenen: `total=1 passed=1 failed=0`, exit code 0.
- [ ] **Adım 7:** `README.md` (oyunun bir paragraflık tanıtımı, nasıl açılır, testler nasıl çalışır) ve `CREDITS.md` (şimdilik başlık + Unity) yaz.
- [ ] **Adım 8: Commit.** `chore: create Unity project with test infrastructure`

---

### Görev 2: Ağ paketleri ve bağlantı sahnesi

**Dosyalar:**
- Değiştir: `Packages/manifest.json`. Eklenecekler: `com.unity.inputsystem`, `com.unity.cinemachine` (3.x), `com.unity.multiplayer.playmode`, Fish-Networking (Asset Store'dan ücretsiz, ya da `https://github.com/FirstGearGames/FishNet.git?path=Assets/FishNet` git URL'si; kurulan sürüm README'ye yazılır).
- Oluştur: `Assets/_Project/Scenes/Arena_Dev.unity` (zemin düzlemi, birkaç küp engel, 4 spawn noktası, `NetworkManager` + Tugboat + LatencySimulator)
- Oluştur: `Assets/_Project/Scripts/Runtime/Networking/ConnectionMenu.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Networking/DisconnectHandler.cs`

**Arayüzler:**
- Tüketir: Görev 1'deki asmdef. `BuyucuArena.Runtime.asmdef` artık `FishNet.Runtime`, `Unity.InputSystem` ve `Unity.Cinemachine` assembly'lerine referans verir.
- Üretir: `ConnectionMenu` (`StartHost()`, `StartClient(string address)`, `Disconnect()`), `DisconnectHandler` (istemci bağlantısı kopunca menüyü tekrar gösterir ve "Bağlantı koptu" yazar).

- [ ] **Adım 1 (kullanıcı, Claude yönlendirir):** Paketleri kur. Player Settings → Active Input Handling = **Input System Package (New)**.
- [ ] **Adım 2:** `ConnectionMenu.cs` dosyasını yaz. Basit UI Toolkit ya da uGUI paneli: "Host", "Katıl" (adres alanı, varsayılan `localhost`) ve "Ayrıl" düğmeleri. FishNet'in `ServerManager.StartConnection()` / `ClientManager.StartConnection(address)` çağrılarını sarar.
- [ ] **Adım 3:** `DisconnectHandler.cs` dosyasını yaz. `ClientManager.OnClientConnectionState` dinlenir; `Stopped` durumunda menüyü gösterir.
- [ ] **Adım 4 (kullanıcı, Claude yönlendirir):** `Arena_Dev` sahnesini kur. Window → Multiplayer Play Mode'dan 1 sanal oyuncu ekle.
- [ ] **Adım 5: Doğrulama (elle).** Play'e bas. Ana pencerede **Host**, sanal oyuncuda **Katıl**. Beklenen: FishNet konsolunda iki bağlantı görünür. Host'ta **Ayrıl**: sanal oyuncu "Bağlantı koptu" mesajıyla menüye döner, konsolda hata yok.
- [ ] **Adım 6:** `CREDITS.md`'ye FishNet'i (lisansıyla) ekle. `run-tests.ps1` hâlâ geçiyor.
- [ ] **Adım 7: Commit.** `feat: add FishNet connection scene with host/join menu`

---

### Görev 3: Hareket ve dodge mantığı (saf C#, testli)

**Dosyalar:**
- Oluştur: `Assets/_Project/Scripts/Runtime/Movement/MovementSettings.cs` (ScriptableObject)
- Oluştur: `Assets/_Project/Scripts/Runtime/Movement/MovementMath.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Movement/DodgeState.cs`
- Test: `Assets/_Project/Tests/EditMode/Movement/MovementMathTests.cs`
- Test: `Assets/_Project/Tests/EditMode/Movement/DodgeStateTests.cs`

**Arayüzler:**
- Üretir:
  - `MovementSettings : ScriptableObject` alanları: `float MoveSpeed = 6f`, `float Gravity = -20f`, `float DodgeDistance = 5f`, `float DodgeDuration = 0.2f`, `float DodgeCooldown = 1.5f`. *(Değerler Claude'un başlangıç tahmini; spec bunları builder'a bırakıyor, oynanırken ayarlanacak.)*
  - `static Vector3 MovementMath.PlanarVelocity(Vector2 input, float cameraYawDegrees, float moveSpeed)`: Girdiyi kameranın baktığı yöne göre XZ düzlemine çevirir. Uzunluğu 1'i geçen girdi normalize edilir (çapraz hareket daha hızlı olmaz).
  - `sealed class DodgeState` (tick tabanlı, `MonoBehaviour` değil):
    - `DodgeState(float durationSeconds, float cooldownSeconds, float tickDelta)`
    - `bool TryStart(Vector3 direction, uint tick)`: Bekleme süresi dolmamışsa ya da yön sıfırsa `false` döner.
    - `bool IsActive(uint tick)`
    - `Vector3 DodgeVelocity(uint tick, float distance)`: Aktifken `direction.normalized * distance / duration`, değilse `Vector3.zero`.
    - `uint CooldownEndsAtTick { get; }`, `uint StartTick { get; }`, `Vector3 Direction { get; }`: Reconcile verisine yazılabilsin diye.
    - `void Restore(uint startTick, Vector3 direction)`: Sunucu düzeltmesinde durumu geri yükler.

- [ ] **Adım 1: Başarısız testleri yaz.**

```csharp
// MovementMathTests
[Test] public void Forward_WithYaw0_MovesAlongPositiveZ()
{ var v = MovementMath.PlanarVelocity(new Vector2(0,1), 0f, 6f);
  Assert.That(v.x, Is.EqualTo(0).Within(1e-4)); Assert.That(v.z, Is.EqualTo(6).Within(1e-4)); }

[Test] public void Forward_WithYaw90_MovesAlongPositiveX()
{ var v = MovementMath.PlanarVelocity(new Vector2(0,1), 90f, 6f);
  Assert.That(v.x, Is.EqualTo(6).Within(1e-4)); Assert.That(v.z, Is.EqualTo(0).Within(1e-4)); }

[Test] public void Diagonal_IsNotFasterThanMoveSpeed()
{ var v = MovementMath.PlanarVelocity(new Vector2(1,1), 0f, 6f);
  Assert.That(v.magnitude, Is.EqualTo(6).Within(1e-4)); }

[Test] public void NoInput_ReturnsZero()
  => Assert.That(MovementMath.PlanarVelocity(Vector2.zero, 45f, 6f), Is.EqualTo(Vector3.zero));

// DodgeStateTests  (tickDelta = 1/60f, duration 0.2s = 12 tick, cooldown 1.5s = 90 tick)
[Test] public void TryStart_WhenReady_ReturnsTrue_AndIsActive()
[Test] public void TryStart_DuringCooldown_ReturnsFalse()        // tick 10 başla, tick 50'de tekrar dene → false
[Test] public void TryStart_AtExactCooldownEnd_ReturnsTrue()     // tick 10 başla, tick 100'de dene → true
[Test] public void IsActive_FalseAfterDuration()                 // tick 10 başla → tick 21 aktif, tick 22 değil
[Test] public void DodgeVelocity_CoversDistanceOverDuration()    // hız büyüklüğü = 5 / 0.2 = 25
[Test] public void TryStart_WithZeroDirection_ReturnsFalse()
[Test] public void Restore_ReproducesSameState()                 // Restore sonrası IsActive/CooldownEndsAtTick aynı
```

- [ ] **Adım 2:** `tools/run-tests.ps1` çalıştır → Beklenen: derleme hatası ya da yeni testler FAIL.
- [ ] **Adım 3:** `MovementSettings`, `MovementMath` ve `DodgeState` sınıflarını yukarıdaki imzalarla yaz. Tick sayıları `Mathf.CeilToInt(seconds / tickDelta)` ile hesaplanır.
- [ ] **Adım 4:** `tools/run-tests.ps1` → Beklenen: tüm testler PASS.
- [ ] **Adım 5: Commit.** `feat: add pure movement and dodge logic with tests`

---

### Görev 4: Ağda tahminli oyuncu hareketi ve kamera

**Dosyalar:**
- Oluştur: `Assets/_Project/Input/PlayerControls.inputactions` (Move: WASD, Look: fare, Dodge: Space ve Shift)
- Oluştur: `Assets/_Project/Scripts/Runtime/Player/PlayerInputReader.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Player/NetworkPlayerMotor.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Player/PlayerCameraBinder.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Networking/PlayerSpawner.cs`
- Oluştur: `Assets/_Project/Prefabs/Player.prefab` (kapsül + yön göstergesi, `NetworkObject`, `CharacterController`, yukarıdaki bileşenler, `NetworkTransform` YOK; konumu tahmin sistemi taşır)

**Arayüzler:**
- Tüketir: Görev 3'teki `MovementSettings`, `MovementMath.PlanarVelocity`, `DodgeState`. Görev 2'deki `NetworkManager` sahnesi.
- Üretir:
  - `PlayerInputReader : MonoBehaviour`: `Vector2 Move`, `float CameraYaw`, `bool ConsumeDodgePressed()` (basışı bir kez döndürür, tick'e kadar saklar).
  - `NetworkPlayerMotor : NetworkBehaviour`, FishNet tahmin API'siyle:
    - `struct MoveData : IReplicateData { Vector2 Move; float CameraYaw; bool Dodge; }`
    - `struct ReconcileData : IReconcileData { Vector3 Position; float VerticalVelocity; uint DodgeStartTick; Vector3 DodgeDirection; }`
    - `[Replicate] void Simulate(MoveData data, ReplicateState state = ReplicateState.Invalid, Channel channel = Channel.Unreliable)`
    - `[Reconcile] void Reconcile(ReconcileData data, Channel channel = Channel.Unreliable)`
    - `TimeManager.OnTick` içinde sahip girdi toplar ve `Simulate` çağırır; `CreateReconcile()` içinde sunucu durumu yollar.
    - Dodge aktifken normal hareket yerine `DodgeState.DodgeVelocity` uygulanır. Dodge yönü girdi yönüdür, girdi yoksa karakterin baktığı yöndür.
    - *(FishNet tahmin API'sinin tam imzaları sürüme göre değişebilir. Builder kurulu sürümün dokümanına ve örnek sahnelerine göre uyarlar; davranış ve veri içeriği yukarıdaki gibi kalır.)*
  - `PlayerCameraBinder : NetworkBehaviour`: `OnStartClient` içinde yalnızca `IsOwner` ise sahnedeki Cinemachine kamerasını (`CinemachineCamera` + `CinemachineThirdPersonFollow`, omuz üstü ofset) bu oyuncuya bağlar ve imleci kilitler. Esc imleci serbest bırakır.
  - `PlayerSpawner : NetworkBehaviour`: Sunucuda, bağlanan her istemci için `Player.prefab`'ı en az kullanılmış spawn noktasında doğurur; ayrılınca yok eder.

- [ ] **Adım 1:** `PlayerControls.inputactions` ve `PlayerInputReader` yaz.
- [ ] **Adım 2:** `NetworkPlayerMotor` yaz.
- [ ] **Adım 3:** `PlayerCameraBinder` ve `PlayerSpawner` yaz. Prefab ve sahne bağlantılarını kullanıcıya adım adım yaptır.
- [ ] **Adım 4:** `tools/run-tests.ps1` → önceki testler hâlâ PASS.
- [ ] **Adım 5: Doğrulama (elle, Multiplayer Play Mode ile 3 oyuncu).** Beklenenler:
  - Her oyuncu kendi karakterini WASD ile kameraya göre hareket ettirir, fareyle kamerayı çevirir, Space ile dodge atar.
  - Herkes diğerlerini doğru yerde ve akıcı görür.
  - Dodge 1.5 saniye dolmadan tekrar atılamaz.
  - Üçüncü oyuncu, diğer ikisi koşarken katılır ve herkesi doğru yerde görür (Review Focus: geç katılan).
  - LatencySimulator'da 150 ms gecikme + %2 paket kaybı: kendi karakterin titremez, diğerleri akıcı (Review Focus: gecikme).
  - Host **Ayrıl** dediğinde diğerleri "Bağlantı koptu" ile menüye döner (Review Focus: host çıkışı).
- [ ] **Adım 6: Commit.** `feat: add predicted networked player movement with dodge and third-person camera`

---

### Görev 5: Steam ile arkadaşlarla bağlantı

**Dosyalar:**
- Değiştir: `Packages/manifest.json`. Eklenecek: Steamworks.NET (`https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net`)
- Ekle: FishySteamworks transport (FishNet'in resmi Steam transport'u; kurulan sürüm README'ye)
- Oluştur: `steam_appid.txt` (repo kökünde, içerik `480`; build klasörüne de kopyalanır)
- Oluştur: `Assets/_Project/Scripts/Runtime/Steam/SteamBootstrap.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Steam/SteamLobbyService.cs`
- Oluştur: `Assets/_Project/Scripts/Runtime/Networking/TransportSelector.cs`
- Değiştir: `Assets/_Project/Scripts/Runtime/Networking/ConnectionMenu.cs`

**Arayüzler:**
- Tüketir: Görev 2'deki `ConnectionMenu`, `NetworkManager`.
- Üretir:
  - `SteamBootstrap : MonoBehaviour`: `static bool IsReady`. `SteamAPI.Init()` başarısızsa çökmez, `IsReady=false` yapar ve uyarı gösterir.
  - `TransportSelector : MonoBehaviour`: `enum TransportMode { Local, Steam }`. `IsReady` ise varsayılan Steam, değilse Local (Tugboat). Menüde elle de değiştirilebilir.
  - `SteamLobbyService`:
    - `void CreateFriendsLobby(int maxPlayers = 8)`: Steam lobisi kurar (FriendsOnly), host'u başlatır, lobi verisine host'un SteamID'sini yazar.
    - `void OpenInviteOverlay()`: Steam'in arkadaş davet penceresini açar.
    - `GameLobbyJoinRequested_t` geri çağrısı: Daveti kabul eden lobiye katılır, host'un SteamID'sini okuyup istemci olarak bağlanır.
    - `void Leave()`
  - `ConnectionMenu`: Steam modunda "Lobi kur" ve "Arkadaş davet et" düğmeleri; Local modda eski Host/Katıl.

- [ ] **Adım 1:** Paketleri kur. `steam_appid.txt` yaz. Build sonrası bu dosyayı build klasörüne kopyalayan bir editor script'i ekle (`Assets/_Project/Scripts/Editor/CopySteamAppId.cs`, `IPostprocessBuildWithReport`).
- [ ] **Adım 2:** `SteamBootstrap`, `TransportSelector` ve `SteamLobbyService` yaz. `ConnectionMenu`'yü güncelle.
- [ ] **Adım 3: Doğrulama (elle, Steam kapalı).** Steam'i kapat, oyunu editörde aç. Beklenen: çökme yok, "Steam çalışmıyor, yerel modda" uyarısı, Local mod çalışır (Review Focus: Steam kapalı).
- [ ] **Adım 4: Doğrulama (elle, iki bilgisayar).** Windows build al, arkadaşına gönder (ikinizde de Steam açık, farklı hesaplar). Sen **Lobi kur → Arkadaş davet et**, arkadaşın daveti Steam'den kabul eder. Beklenen: arkadaşın arenaya düşer, ikiniz de birbirinizi görüp hareket edebilirsiniz. Sağ üstte Steam overlay'inde "Spacewar" görünmesi normal (test App ID'si).
- [ ] **Adım 5:** `CREDITS.md`'ye Steamworks.NET ve FishySteamworks'ü ekle. README'ye "Arkadaşlarla nasıl oynanır" bölümü yaz.
- [ ] **Adım 6: Commit.** `feat: add Steam lobby and invite flow with local fallback`

---

## Plan sonunda elde edilen

Arkadaşınla Steam üzerinden aynı arenaya girip koşabildiğin, dodge atabildiğin, gecikmeye dayanıklı bir ağ altyapısı. Henüz büyü yok; Plan 2 bunun üstüne kurulacak.
