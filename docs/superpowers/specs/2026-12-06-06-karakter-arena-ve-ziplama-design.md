# Plan 6 — Karakterler, zindan arenası ve çift zıplama

Tarih: 2026-12-06 · Önceki: Plan 5 (`2026-12-05-05-lobi-ve-mac-akisi-design.md`, §9 bu planın kararlarını kaydetmişti)

## 1. Niyet

Geliştirici, oyunu arkadaşlarıyla Steam'de oynamadan önce kapsüller yerine gerçek karakterler ve gerçek görünümlü bir arena istiyor. İlk arkadaş testinin çıtası bu. Test **oyunun kendisini** ölçecek; bu yüzden oynanış, çarpışma ve denge mümkün olduğunca aynı kalır. Tek yeni oynanış özelliği **zıplama ve çift zıplama**.

## 2. Hedefler

1. Oyuncular KayKit **Mage** modeli; elinde asa; şapka ve cübbe class renginde (Ateş `#E5533D`, Buz `#4FA3E8`, Fırtına `#F2C94C`).
2. Mage animasyonlu: durma, yürüme/koşma, zıplama (başla, havada, iniş), çift zıplama (kısa takla/dönüş), büyü atma, darbe alma, ölme, doğma.
3. Eğitim kuklaları KayKit **iskeletleri** (Minion, Warrior, Rogue, Mage — her kukla rastgele biri); darbe ve ölme animasyonlu.
4. Arena aynı boyut ve düzende (70 × 70 m, aynı engel yerleri) KayKit **Dungeon Pack** parçalarıyla giydirilir: taş zemin, zindan duvarları, engeller yerine sandık/sütun/duvar parçaları, kenarlarda meşale, varil, bayrak.
5. **Zıplama:** Space ile zıpla, havadayken bir kez daha Space ile çift zıplama. **Atılma Shift'e** taşınır.
6. Lobi evresinde arenada oyuncuların büyücüleri kendi class renklerinde yan yana durur (Plan 5 §9 "3D sahne lobisi"); 2D lobi paneli önde kalır.
7. Kullanılan her paket `CREDITS.md`'de (hepsi CC0).

## 3. Hedef olmayanlar

- Yeni harita tasarımı (geliştirici: "daha sonra farklı birkaç map tasarlarız"). Engellerin yeri ve çarpışma boyutları değişmez.
- Vuruş kutusu değişikliği: oyuncunun kapsül çarpışma şekli ve büyülerin isabet alanları aynı kalır; model yalnız görüntüdür.
- Büyü VFX'lerinin yeniden yapılması, ses, yeni büyüler.
- Kemiğe bağlı isabet (kafa vuruşu vb.).

## 4. Anti-hedefler (çalışsa bile başarısızlık sayılır)

- Kendi karakterinde animasyonun girdiye gecikmeli ya da titrek tepki vermesi.
- Zıplamanın tahmin/düzeltme sisteminde geri sarma (rubber-band) yapması veya sunucu ile istemcinin yükseklikte ayrışması.
- Modelin kapsülden belirgin büyük/küçük durması, ayakların yere gömülmesi ya da havada kalması (vuruşlar "ıska" gibi görünür).
- Zindan süslerinin görüşü kapatıp oyunu zorlaştırması veya kare hızını düşürmesi.
- Hit-flash, donma/yavaşlama renkleri, kafa üstü adlar, duvar arkası gizleme gibi mevcut geri bildirimlerin kaybolması.

## 5. Kısıtlar

- Unity 6.3, URP, FishNet 4.7.4; sunucu yetkili + istemci tahmini. **Tahmin edilen durum yalnız `[Replicate]` içinde değişir, `[Reconcile]`'da geri yüklenir** (CLAUDE.md).
- Sahneler ve prefab'lar builder'larla üretilir; `.unity/.prefab` elle düzenlenmez. Model içe aktarma ayarları da kodla (AssetPostprocessor ya da builder) verilir.
- Paketlerden yalnız kullanılan dosyalar projeye kopyalanır (`Assets/ThirdParty/KayKit/...`); `CREDITS.md`'ye yazılır.
- Paketler: `%USERPROFILE%\Downloads\KayKit_Adventurers_2.0_FREE`, `KayKit_Skeletons_1.1_FREE`, `KayKit_Dungeon_Pack_1.1_FREE`, `KayKit Character Animations 1.2` (zaten açılmış klasörler). Unity için `fbx(unity)` sürümleri varsa onlar tercih edilir.
- Karakter ve iskeletler aynı **Rig_Medium** iskeletini ve aynı animasyon dosyalarını (`Rig_Medium_General.fbx`, `Rig_Medium_MovementBasic.fbx`) paylaşır.
- Kare hızı: 8 oyuncu + süsler, mevcut seviyenin altına düşmemeli (statik süsler static batching, gölge yalnız gerekli ışıklarda).

## 6. Yaklaşımlar

### Animasyonların ağda eşlenmesi
- **A — Zaten eşlenen durumdan türetmek (seçildi).** Her istemci modeli o karakterin bildiği durumdan oynatır: düzlem hızı ve yerde olma → yürüme/koşma/zıplama; büyü atma anı, vurulma, ölme, doğma → zaten var olan olaylar. Ek ağ trafiği yok, tahmin sistemine dokunmaz; kendi karakterin anında tepki verir, diğerleri yumuşatılmış konumlarından oynar.
- **B — FishNet NetworkAnimator.** Kurulumu kolay ama kendi karakterinde gecikme/titreme riski ve ek trafik. Reddedildi.

### Class rengi
- **Seçildi:** Builder, Mage dokusundan her class için şapka ve cübbe bölgesi boyanmış üç doku kopyası ve üç malzeme üretir; yüz, eller, asa değişmez. Plan 5'teki "class başına paylaşılan malzeme" düzeni (`PlayerAppearance` + `classMaterials`) aynen kullanılır; hit-flash ve durum renkleri o düzende zaten doğru çalışıyor. (Alternatif: maske dokulu özel shader — gereksiz karmaşıklık.)

### Arena
- **Seçildi (geliştirici: A):** Bugünkü arenayı giydirmek; boyut, engel yerleri ve çarpışma kutuları aynı. Reddedilen B: yeni zindan haritası (denge değişir; sonraya).

## 7. Geliştiricinin kararları

- Karakter Mage + asa; kukla iskeletler; arena Dungeon Pack (Plan 5 §9).
- Arena: mevcut düzen giydirilir; yeni haritalar sonraki plan(lar)da.
- Zıplama + çift zıplama; ikinci zıplamada kısa animasyon.
- Tuşlar: **Space = zıpla / çift zıpla, Shift = atılma.**
- Zıplama değerleri (oyun testinde ayarlanır): ilk zıplama ≈ 1,2 m, ikincisi ≈ 1,0 m; havada yön kontrolü biraz azalır ama var; havada **bir kez** atılma yapılabilir; büyüler havada atılabilir.
- Animasyon eşleme yaklaşımı A.
- **Alçak siperler (1,2 m) zıplanarak aşılabilir ve üstlerine çıkılabilir**; harita değişmez. Yüksek sütunlar (3–4 m) aşılamaz.

### Şefin kararları (geliştirici değiştirebilir)

- Büyüler zaten nişangâha doğru 3B gidiyor (`AimMath`, `CastOrigin` = konum + 1,4 m yukarı); büyü koduna dokunulmaz. Havadaki oyuncunun atış noktası da onunla birlikte yükselir.
- **Havada atılma:** yatay; atılma süresince dikey hız 0'da tutulur, bitince düşüş sürer. Hava atılma hakkı yalnız yere değince yenilenir. `ServerDodgeGate` bekleme süresi aynen geçerli.
- **Tolerans:** kenardan düştükten sonra ve inişten hemen önce basılan zıplama için birkaç tiklik (≈0,1 s) pay; tik sayısıyla, `[Replicate]` içinde, sunucu ve istemcide aynı hesap. Yer kontrolü mevcut `CharacterController` yöntemiyle; tolerans sayaçları `ReconcileData`'ya girer.
- **Kilitli/donmuşken havada:** zıplama ve atılma yok, yerçekimi sürer.
- **Diğer oyuncular:** çift zıplama ve atılma animasyonu, yumuşatılmış hız değişiminden çıkarılır (dikey hızda havada ani artış = çift zıplama; yatay hızda ani artış = atılma). Ek ağ verisi yok.
- **Eksik klip:** paket bir hareketi içermiyorsa en yakın klip kullanılır (ör. çift zıplama için zıplama başlangıcı + model pivotunda kısa dönüş).
- **Performans:** 8 oyuncuyla mevcut kare hızı korunur; meşale ışıkları gölgesiz, en fazla ~6 adet; süsler statik.
- **Lobi büyücüleri:** Lobby evresinde görünür, Countdown sonunda kaybolur; yerlerine gerçek oyuncular doğar. İzleyici genel görünüm kamerası 8 kişiyi kadrajlayacak şekilde dizilir.

## 8. Teknik yön

### 8.1 Zıplama (senior netcode — Astra)
- `MovementSettings`'e zıplama ayarları: ilk zıplama yüksekliği, ikinci zıplama yüksekliği, havada hareket çarpanı; yerçekimi mevcut değerle uyumlu.
- `MoveData`'ya zıplama basışı (`Jump`) eklenir; `ConsumeJumpPressed()` `PlayerInputReader`'da (Plan 5'teki girdi engeli kurallarına uyar: engelliyken false).
- Tahmin edilen durum: dikey hız (zaten var), kullanılan hava zıplaması sayısı, havada atılma kullanıldı mı. Hepsi `ReconcileData`'ya girer.
- Sunucu doğrulaması: havada en fazla 1 ek zıplama ve 1 atılma; yere değince sıfırlanır. Mevcut atılma kapısı (`ServerDodgeGate`) korunur.
- Saf kurallar (hava zıplama hakkı, hava atılma hakkı, iniş sıfırlaması) düz C# sınıfında, EditMode testli.
- Girdi eylemleri: `Jump` (Space) eklenir, `Dodge` Shift'e taşınır.
- Durum etkileri: kilitli (donma vb.) iken zıplama yok; yavaşlama yatay hızı etkiler, zıplama yüksekliğini etkilemez (builder kararı, değiştirilebilir).

### 8.2 Model ve animasyon
- `PlayerPrefabBuilder`: kapsül görseli kalkar, `Graphics/Model` altına Mage + sağ ele bağlı asa. Kapsül collider ve `CameraTarget` aynı yerde. Model ölçeği kapsül boyuna (≈2 m) oturtulur, ayaklar zeminde.
- `Body` adı değişir: `PlayerAppearance.body`, `DamageFlash.renderers`, `StatusVisuals.tintRenderers` Mage'in renderer'larına bağlanır (birden çok renderer olabilir: gövde ve asa ayrı; class malzemesi yalnız gövdeye).
- Animator Controller builder tarafından kodla oluşturulur (Humanoid değil, Generic; Rig_Medium klipleri). Durumlar: Idle, Locomotion (hız blend), JumpStart/Air/Land, DoubleJump, Cast (üst gövde katmanı ya da kısa tam gövde), Hit, Death, Spawn.
- `PlayerAnimationDriver` (ince MonoBehaviour): motor/combat/caster'dan okur, Animator parametrelerini ayarlar. Yerel oyuncu tahmin edilen durumdan, uzak oyuncular yumuşatılmış durumdan okur. Atılma için ayrı bir hareket yoksa kısa öne eğilme/koşu yeterli.
- Mevcut `FeedbackAssetBuilder.ConfigurePlayer` (Model pivot, squash/lean) yeni hiyerarşiyle uyumlu kalır.

### 8.3 Kuklalar
- `TrainingDummy` prefab'ı iskelet modeli kullanır; dört tipten biri sunucuda seçilir ve bir SyncVar ile tüm istemcilere aynı görünür. Darbe ve ölme animasyonu; kendi hit-flash'ı.

### 8.4 Arena
- `ArenaDevSceneBuilder`: zemin taş karolarla, duvarlar zindan duvar parçalarıyla (çarpışma için mevcut görünmez kutular kalabilir), engeller aynı ölçüde zindan parçalarıyla (sütun, duvar bloğu, sandık yığını). Kenarlarda meşale (nokta ışık, az sayıda), varil, bayrak. Işık ve ortam rengi zindan havasına çekilir, okunabilirlik korunur.
- Duvar arkası isim gizleme (Plan 5) zindan parçalarıyla çalışmaya devam etmeli (aynı katman).

### 8.5 Lobi sahnesi
- Lobi evresinde arenanın bir köşesinde (ya da genel görünüm kamerasının önünde) her lobi üyesi için bir Mage, kendi class renginde, durma animasyonuyla dizilir; class değişince renk anında değişir. Bunlar ağ nesnesi değil, `MatchDirector.LobbyEntries`'ten istemcide üretilen görsellerdir. İzleyici genel görünüm kamerası onları kadrajlar.

### 8.6 İsteğe bağlı
- Character Animations 1.2'den dash/zafer hareketlerini Rig_Medium'a aktarma denenir; yarım günde olmazsa atlanır.

## 9. Builder'a bırakılanlar

Klip–durum eşlemesinin ayrıntıları, blend eşikleri, model ölçeği, meşale sayısı ve yerleri, süs yoğunluğu, doku boyama yöntemi (renk aralığı/maske), lobi dizilim yeri, iskelet tipinin seçim yöntemi.
