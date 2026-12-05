# Plan 5 — Lobi, maç akışı ve gerçek arayüz: Tasarım

Ana tasarım: `docs/superpowers/specs/2026-11-29-buyucu-arena-design.md` (bu belge onun §3.1, §3.5 ve §5.3 maddelerini somutlaştırır).
Tarih: 2026-12-05. Önceki plan: Plan 4 (level ve ilerleme), oynanarak test edildi.

## 1. Amaç ve neden

Plan 4 sonunda oyunun sistemleri çalışıyor ve geliştirici oynayınca "her şey güzel görünüyor" dedi. Arkadaşlarla ilk gerçek test için eksik olan: **oyun gibi görünen bir akış ve arayüz**. Bugün IMGUI bir bağlantı menüsü ve geliştirici HUD'u var. Bağlanan oyuncu hemen doğuyor, maç hiç bitmiyor, element 1/2/3 ile maç içinde değişiyor.

Plan 5 bir akşamlık arkadaş oturumunu baştan sona oynanabilir yapar: ana menü → Steam lobisi ve davet → class seçimi → süreli maç → kazanan ve skor tablosu → lobiye dönüş → yeni maç. Karakter ve arena görselleri **Plan 6**'dadır (§9). Plan 5 sonunda iki bilgisayarlı Steam testi yapılır.

## 2. Hedefler, kapsam dışı, istenmeyenler

**Hedefler**
- Ana menü, lobi, maç, maç sonu ve lobiye dönüş döngüsü; host bir akşam boyunca tekrar tekrar maç başlatabilir.
- Lobide class seçimi (Ateş, Buz, Fırtına) ve hazır olma; host'un hak ve süre ayarı.
- Süre sınırı ve net kazanan kuralı.
- Elenen ve maç ortasında gelen oyuncu için izleyici kamerası.
- UI Toolkit ile gerçek HUD, kill akışı, ESC menüsü, maç sonu ekranı.
- Oyuncu adları kafanın üstünde, levelin yanında.

**Kapsam dışı (bu plan)**
- KayKit karakter modeli, animasyonlar, iskelet kuklalar, Dungeon Pack arena (Plan 6).
- 3D sahne lobisi (layout B). Geliştirici bunu karakterler geldikten sonra istiyor; Plan 6 veya sonrası.
- Ses, hızlı maç, dedicated server, hesap leveli.

**İstenmeyenler (çalışsa bile başarısızlık sayılır)**
- Maç ortasında gelen ya da çıkan bir oyuncunun süren maçı bozması (hak dolması, kazananın yanlış ilan edilmesi, maçın takılı kalması).
- Lobiye dönüşte önceki maçtan kalan mermi, zemin alanı, durum, XP ya da yeniden doğma zamanlayıcısı.
- Hareket tahmininin (prediction) ya da büyü/hasar kurallarının bu plan yüzünden değişmesi.
- Geliştiricinin bir şeyi editörde elle kurmak zorunda kalması.

## 3. Yaklaşımlar

| Yol | Ne | Artısı / eksisi |
|---|---|---|
| **1. İki plan, önce lobi ve akış** *(seçilen)* | Plan 5: menü, lobi, maç akışı, HUD. Plan 6: karakter ve arena görselleri. | En riskli iş (ağ, Steam, maç sıfırlama) önce yapılır; Plan 5 sonunda Steam testi yapılabilir. Görseller kurallara dokunmaz. |
| 2. İki plan, önce görseller | Önce KayKit ve arena, sonra lobi. | Oyun hemen güzel görünür ama Steam ile arkadaş testi bir plan gecikir, ağ sürprizleri geç çıkar. |
| 3. Tek büyük plan | Hepsi birden. | Hepsi bitmeden test edilecek bir şey çıkmaz, ortada sorun çıkarsa geri dönmek pahalı. |

Geliştirici 1'i seçti ("1 iyidir itirazım yok").

## 4. Geliştiricinin kararları

- **Akış A:** Maç bitince herkes lobiye döner; class değiştirilebilir, yeni gelen katılabilir, host "Başlat"a basar.
- **Lobi yerleşimi A (liste lobisi)** şimdi; 3D sahne lobisine (B) sonra geçilecek.
- **Süre dolunca:** en çok hakkı kalan kazanır; eşitlikte en çok kill; yine eşitlikte en çok verilen hasar. ("A mantıklı, daha sonra değişebilir zaten" → kural ayar olarak tutulur.) Bu, ana tasarımdaki "ani ölüm turu" önerisinin yerini alır.
- **Karakterler:** Herkes aynı büyücü; şapka ve cübbe class rengini alır (Ateş kırmızı, Buz mavi, Fırtına sarı). "Zorlama durmasın." (Model Plan 6'da; Plan 5'te kapsül bu rengi alır.)
- **Kafa üstü etiket:** oyuncu adı levelin yanında: `Eren · Lv 6`.
- **HUD yerleşimi:** geliştirici seçimi bana bıraktı → A, ortada aksiyon barı (§6.3).
- **Yaklaşım 1** ve aşağıdaki teknik yön: itiraz yok.

## 5. Teknik yön *[Claude'un kararları]*

- **Arayüz:** Unity **UI Toolkit** (UXML + USS + C#). Ekranlar metin dosyası olarak yazılır; editörde elle kurulum yok. IMGUI `ConnectionMenu` ve `DevHud` bu planda yerini yeni arayüze bırakır. `OverheadLabels` dünya üzerinde çizildiği için mevcut yöntemle kalır, sadece içeriği değişir.
- **Sahneler:** Yeni `MainMenu` sahnesi (çevrimdışı) ve mevcut `Arena_Dev` (çevrimiçi). FishNet'in `DefaultScene` bileşeni bağlanınca arenayı, bağlantı bitince menüyü yükler; `NetworkManager` menü sahnesinde yaşar ve sahneler arası korunur. Build listesinde ilk sahne `MainMenu` olur; artık kullanılmayan `Assets/Scenes/SampleScene.unity` listeden çıkar. Her iki sahne builder ile üretilir.
- **Lobi arenanın içinde bir durumdur**, ayrı sahne değil. Lobi ile maç arasında sahne yüklemesi olmaz; geçiş hızlı ve sağlam olur.
- **Maç durumu sunucuda**, düz C# kurallar sınıfında (EditMode testli); ince bir sahne `NetworkBehaviour`'u (`MatchDirector`) durumu SyncVar ve RPC ile istemcilere taşır. Mevcut `PlayerSpawner`, `MatchRoster`, `MatchEvents` bu yapıya bağlanır.

## 6. Tasarım

### 6.1 Ana menü (`MainMenu` sahnesi)

Arka planda arenaya benzer basit bir görüntü veya koyu bir zemin; ortada oyun adı **Büyücü Arena**.

Steam modunda butonlar: **Lobi kur** · **Ayarlar** · **Çık**, altında "Katılmak için Steam'den gelen daveti kabul et." yazısı.
Yerel modda (editörde ya da Steam başlatılamadığında; bugünkü `TransportSelector` davranışı aynen kalır, build'i Steam açıkken yerel moda zorlayan ek bir anahtar yok *[Claude'un kararı]*): **Host** · adres kutusu + **Katıl** · **Ayarlar** · **Çık**, ve mevcut "Steam çalışmıyor, yerel modda" mesajı.

- **Oyuncu adı:** Steam modunda Steam adı kullanılır. Yerel modda menüde bir ad kutusu olur (varsayılan "Oyuncu"), `PlayerPrefs`'e kaydedilir.
- **Ayarlar** (menüde ve ESC menüsünde aynı panel, `PlayerPrefs`'e kaydedilir): fare hassasiyeti, Y eksenini ters çevir, tam ekran / pencere. Ses yok, ses ayarı da yok.
- Bağlantı hataları (bağlanılamadı, bağlantı koptu, ev sahibi ayrıldı, lobi dolu) menüye dönünce mesaj olarak görünür.

### 6.2 Lobi (arenadaki `Lobby` durumu)

Bağlanan oyuncu **doğmaz**. Kamera arenayı yavaşça dönerek gösterir; üstünde lobi paneli (onaylanan liste lobisi taslağı):

```
LOBİ — Erenin odası (4/8)
Oyuncular                         | Class'ın
🔥 Eren — Ateş · Hazır  (host)    | [🔥 Ateş] [❄️ Buz] [⚡ Fırtına]
❄️ Ali — Buz · Hazır              | Sol tık: Ateş Topu · Sağ tık: ... · Q: Lv 5 · R: Lv 10
⚡ Can — Fırtına · Bekliyor       |
[+ Arkadaş davet et] (Steam'de)   |
Hak: [3 ▾]  Süre: [8 dk ▾]        [Hazırım] [Başlat (yalnız host)] [Ayrıl]
```

- **Class seçimi:** üç kart. Seçili kartın altında o class'ın slotları ve hangi levelde açıldıkları görünür. Varsayılan: Ateş. Seçim maç başlayana kadar değişebilir; seçim lobi boyunca ve sonraki maçlarda korunur.
- **Hazır:** her oyuncu Hazırım'a basar (tekrar basınca geri alır). Class değiştirmek hazır durumunu bozmaz.
- **Host ayarları:** hak 1–5 (varsayılan 3), süre 5 / 8 / 10 / 15 dk (varsayılan 8). Diğerleri değerleri görür, değiştiremez.
- **Başlat:** yalnız host görür. Etkin olma şartı: host hariç herkes hazır. Tek başına başlatmak serbesttir (geliştirici tek başına kuklalarla test ediyor).
- **Oyuncu sınırı 8.** Steam lobisi zaten 8 kişilik; yerel modda 9. bağlantı "Lobi dolu" ile reddedilir.
- **Başlat'a basınca:** 3 saniyelik geri sayım (ekranın ortasında 3-2-1), sonra herkes doğar ve maç başlar. Geri sayım sırasında class ve hazır değiştirilemez; bu sırada biri ayrılırsa geri sayım sürer.

### 6.3 Maç

**Kurallar**
- Herkes lobide seçtiği class ile, host'un hak sayısıyla doğar. Class maç boyunca sabittir; **1/2/3 ile element değiştirme kaldırılır** (girdi eylemi silinir, sunucu da kabul etmez).
- Plan 4'ün level, XP ve seçim sistemi aynen çalışır; seçimler zaten kit başına tutuluyor, artık tek kit kullanılır.
- Süre üst ortada geri sayar.
- **Maçın bitişi:**
  - Maç **2 veya daha fazla oyuncuyla başladıysa**: hakkı kalan tek oyuncu kalınca (ya da hiç kalmayınca) hemen biter.
  - Süre dolunca biter. Kazanan: en çok hak → en çok kill → en çok verilen hasar. Hepsi eşitse eşitler birlikte kazanır ("Berabere").
  - Tek başına başlatılan maç yalnız süre dolunca ya da host bitirince biter.
- **Test kuklaları yalnız tek kişilik maçta doğar** (geliştiricinin kararı: "Sadece tek kişilikte"). Maç 2 veya daha fazla oyuncuyla başladıysa kukla yoktur, arena tamamen oyunculara kalır. Lobide de kukla yoktur; tek kişilik maç başlayınca doğar, lobiye dönünce kaldırılır. Bugün sunucu açılınca doğmaları bu kurala göre değişir.
- **Verilen hasar** sunucuda oyuncu başına toplanır: gerçekten düşen can (Plan 4'teki hasar XP'siyle aynı sayı). Kuklaya verilen hasar sayılmaz.
- **Maç ortasında gelen oyuncu** doğmaz, izleyici olur; maç bitince lobide herkesle birlikte olur. Bugünkü "gelen hemen doğar" davranışı değişir.
- **Maç ortasında çıkan oyuncu** elenmiş sayılır (kazanan hesabına girer); kill akışında "Ali ayrıldı" görünür.
- **Host çıkarsa** herkes ana menüye döner, "Ev sahibi ayrıldı" mesajıyla (FishNet host modeli, devretme yok).
- Host ESC menüsünde ek olarak **Maçı bitir** butonu görür (maç sonu ekranına geçer, o anki duruma göre kazanan hesaplanır).

**HUD (yerleşim A, ortada aksiyon barı)**

```
                 5:42                         🔥 Eren ➜ ❄️ Ali
            Kalan: 6 oyuncu                   ⚡ Can ➜ 🔥 Mert
                                               ❄️ Ali ayrıldı

                    +                          [Z] Üçlü Ateş Topu
                                               [X] Hızlı Ateş Topu

            Lv 6 · ❤❤🤍            142 / 180
            [██████████████████░░░░░] can
            [████████░░░░░░░░░░░░░░░] XP
               [🔥 Sol] [💥 2.1 Sağ] [🌋 Q] [☄️ R · Lv10]
```

- Alt orta: level, kalan haklar (kalp), can barı ve sayısı, XP barı, 4 büyü slotu (kilitli slot soluk ve açılacağı level yazılı; bekleme süresi saniye olarak ve kararan dolguyla).
- Sağ orta: seçim kartları (Z/X), yalnız seçim beklerken; imleç serbestken gösterilen ipucu Plan 4'teki gibi.
- Üst orta: kalan süre ve hakkı kalan oyuncu sayısı.
- Sağ üst: **kill akışı.** En fazla 5 satır, her satır 6 saniye sonra solar. Satırlar: `Öldüren ➜ Ölen` (class rengi ve simgesiyle), son hakkını kaybedende ek olarak "elendi", kendi kendine ya da çevreden ölümde `Ali öldü`, ayrılanda `Ali ayrıldı`. Kill akışı sunucudan herkese RPC ile gelir.
- Ortada nişangah, ölünce "3 sn sonra doğacaksın", elenince "Elendin — izliyorsun" yazıları; level atlama yazısı (Plan 4) korunur.
- Plan 4'te `DevHud`'da olan her bilgi yeni HUD'da yer alır; `DevHud` ve `ConnectionMenu` silinir.

**Kafa üstü etiket:** `Eren · Lv 6`, class renginde; Plan 4'teki gibi duvar arkasında gizlenir. Kendi etiketin görünmez. Kukla etiketleri değişmez.

**Class rengi (Plan 5'te geçici görünüm):** oyuncunun kapsülü class rengine boyanır: Ateş kırmızı, Buz mavi, Fırtına sarı. Kill akışı, lobi listesi ve etiketler aynı renkleri kullanır. Renkler tek bir yerde tanımlanır; Plan 6'daki model de onları kullanır.

**ESC menüsü:** Devam · Ayarlar · (host) Maçı bitir · Ayrıl. Menü açıkken imleç serbesttir, karakter girdi almaz; oyun durmaz.

### 6.4 İzleyici kamerası

- Elenen ya da maç ortasında gelen oyuncunun kamerası hakkı kalan bir oyuncuyu üçüncü şahıs takip eder.
- Sol tık / sağ tık: sonraki / önceki oyuncu. Takip edilen ölürse veya ayrılırsa kamera bir sonrakine geçer; o oyuncu yeniden doğana kadar beklemez.
- HUD'da büyü barı yerine "İzleniyor: Ali · Lv 7" ve takip edilenin can barı görünür; süre ve kill akışı görünmeye devam eder.
- Takip edilecek kimse yoksa arenayı yukarıdan gösteren genel kamera.

### 6.5 Maç sonu ve lobiye dönüş

- Maç bitince herkesin karakteri durur (girdi kapanır), ekranda büyük harflerle **"Eren kazandı!"** (ya da "Berabere: Eren, Ali") ve altında tablo:

  | Sıra | Oyuncu | Kill | Asist | Ölüm | Hasar | Level |
  |---|---|---|---|---|---|---|

- **Sıralama:** kazanan(lar) 1.; sonra hakkı kalanlar kazanan kuralıyla sıralanır; sonra elenenler, en geç elenen önce. Ayrılanlar tablonun sonunda "ayrıldı" işaretiyle.
- 10 saniye sonra herkes otomatik olarak lobiye döner (geri sayım ekranda görünür).
- **Lobiye dönüşte sıfırlanan her şey:** oyuncu nesneleri despawn, bekleyen yeniden doğmalar iptal, havadaki mermiler ve zemin alanları temizlenir, durumlar biter, roster ve level/XP defteri sıfırlanır, tek kişilik maçın kuklaları kaldırılır, herkesin hazır durumu kalkar. **Korunan:** class seçimleri ve host ayarları.

## 7. Kısıtlar

- Unity 6.3 LTS, URP, FishNet 4.7.4, Steamworks.NET + FishySteamworks; yeni paket yok. UI Toolkit Unity'nin içinde gelir.
- Oyun kararı sunucuda; istemci yalnızca istek gönderir (class seçimi, hazır, ayar, başlat, maçı bitir, seçim). Sunucu her isteği doğrular: host olmayan ayar değiştiremez, oyun sürerken class değişmez, aralık dışı değer reddedilir.
- Tahmin edilen durum yalnız `[Replicate]` içinde değişir; bu plan hareket tahminine dokunmaz.
- Sahneler ve prefablar builder'larla üretilir; `.unity` / `.prefab` elle düzenlenmez. UXML ve USS dosyaları metin olarak yazılır.
- Kod `Assets/_Project/`, isim alanı `BuyucuArena.*`, kod ve commit İngilizce, oyuncuya görünen metin Türkçe.
- Kurallar düz C# ve EditMode testli; MonoBehaviour / NetworkBehaviour'lar ince.

## 8. Builder'a bırakılanlar

- Panellerin renk, yazı boyutu, köşe yuvarlaklığı gibi görsel ayrıntıları (koyu yarı saydam paneller, class renkleri; tarza uygun yazı tipi Plan 6'da gelebilir, Plan 5 varsayılan yazı tipiyle çalışır).
- Kod içinde sınıf ve dosya adları, maç durumunun hangi SyncVar/RPC'lerle taşınacağı.
- Lobi sırasında oyuncunun hiç nesnesi olmaması nedeniyle oyuncu adı ve class gibi oyuncu başı verinin nerede tutulacağı (sahne nesnesindeki senkron liste önerilir).
- Kill akışı simgeleri (emoji yerine basit renkli işaretler olabilir).

## 9. Sonraki plan (Plan 6) için alınmış kararlar

Kaydolsun diye; Plan 6 kendi tasarım konuşmasını yapacak.

- **Karakter:** KayKit Adventurers 2.0 (CC0) içindeki **Mage**; elinde asa. Şapka ve cübbe class rengine boyanır. Paketle gelen animasyonlar: durma, yürüme, koşma, zıplama, darbe alma, ölme, fırlatma (büyü atma), doğma.
- **Test kuklaları:** KayKit Skeletons 1.1 (CC0).
- **Arena:** KayKit Dungeon Pack 1.1 (CC0) parçalarıyla döşenir (duvar, sütun, varil, sandık, meşale).
- **İsteğe bağlı:** KayKit Character Animations 1.2 farklı bir iskelet kullanıyor; dash, zafer ve yenilgi hareketleri Humanoid aktarımıyla denenecek, olmazsa atlanacak.
- Paketler geliştiricinin `Downloads` klasöründe: `KayKit_Adventurers_2.0_FREE.zip`, `KayKit_Skeletons_1.1_FREE.zip`, `KayKit_Dungeon_Pack_1.1_FREE.zip`, `KayKit Character Animations 1.2.zip`. Yalnız kullanılan dosyalar projeye alınır ve `CREDITS.md`'ye yazılır.
- 3D sahne lobisi (layout B) bu modellerle yapılır.
