# HUD ve Lobi Araştırması (2026-12-10)

Kapsam: Büyücü Arena HUD'ı (can barı, 6 büyü slotu, XP/seviye, kill feed, crosshair, geri sayım, skill tree) ve lobi / maç öncesi / parti ekranları için referans taraması.

Not, dürüst durum: Araştırma sırasında gameuidatabase.com, interfaceingame.com'un oyun sayfaları, Overwatch/VGC, Mobalytics, UX Design ve Behance 403 (erişim engeli) döndürdü. Bu nedenle birçok oyun için yalnızca arama özetlerine dayanan bilgi var; bunlar "arama özeti" olarak işaretli. Ekran görüntüsü (image) karşılaştırması için aşağıdaki linkleri açıp kendiniz bakmanızı öneririm. Ayrıca Spellbreak, Wizard of Legend, Magicka 2, Realm Royale, Fall Guys ve Brawlhalla için HUD düzeni hakkında güvenilir bir kaynak bulunamadı.

---

## 1. Özet: HUD ve lobiyi en çok iyileştirecek 10 örüntü

1. **Ekranı bölgelere ayır, her bölgeye tek iş ver.** Sol-alt sağlık/XP, alt-orta büyü barı, üst-orta zamanlayıcı, sağ-üst kill feed. Her şey her yerde olmasın (Smite, Diablo IV ve Battlerite hepsi bu mantıkla bölgelenmiş).
2. **Büyü barı ekranın en büyük ve en merkezi UI öğesi olsun.** Diablo IV ve Smite'ta yetenek barı alt bölgede, sağlık/kaynak ile birlikte okunuyor. Ultimate (R) slotu görsel olarak diğerlerinden ayrışmalı.
3. **Kaynak (mana/enerji) ile cooldown'ı aynı yerde ama farklı dille göster.** Battlerite'ta enerji barları EX/Ultimate'ı fonlar; Diablo IV'te cooldown bitince ikon "hazır" olur. Bizde cooldown sweep + "hazır" parlaması yeterli.
4. **Düşmanların sağlığını yalnızca gerektiğinde göster.** 8 kişilik FFA'da her düşmanın kalıcı can barı ekranı boğar. Diablo IV'te düşman can barları seviye/elite bilgisini taşıyor, ama kalıcı değil; bizde "son 3 saniyede hasar alan" kuralı önerilir.
5. **Takım/rakip bilgisi portre şeklinde, kompakt olsun.** Battlerite'ta takım ve rakip portreleri yan yana, üst barda tur bilgisi ile birlikte. 8 oyuncu için tek satır yeterli.
6. **Skor tablosu basılı tutulunca açılsın (hold-to-show).** Tab ile skill tree çakışıyor; skill tree başka tuşa taşınmalı (bkz. Bölüm 3).
7. **Geri bildirim üç katmanlı olsun:** kendi vurduğun hedefte kısa hit marker, öldürmede belirgin "kill" işareti, kendine gelen hasarda yön göstergesi. Hepsi tek merkezde değil, ayrı kanallarda.
8. **Lobide oyuncu kartları eşit ağırlıkta, hazır durumu net ve renk + ikon ile ayrı okunur.** Valorant topluluk tasarımlarında kilitlenen ajan durumunun netleştirilmesi istendi; hazır/bekliyor/seçiyor durumları ayrı ikonla gösterilmeli.
9. **Lobide 3D showcase ana odak olmalı, liste yan tarafta kalmalı.** Valorant'ın Patch 5.03 ile yaptığı değişiklikte ajan modelleri 2D key art'a çevrildi ve arka plan renkleri güncellendi; Deadlock'ta hero seçimi görsel olarak yeniden kuruldu. Showcase için tam 3D modelin yanında "poz + arka plan ışığı" kadrajı kritik.
10. **Geçişler kısa ve tek yönlü olsun.** Lobi → maç geçişi, bir kamera hareketi + geri sayım + "yükleniyor" ile tek bir akış oluştur; kullanıcı ekranın ne zaman değiştiğini hep bilsin. Deadlock'un yeni lobisi (Hideout) ve Valorant'ın Patch 5.03 "lobi sadeleşmesi" bu yönde.

---

## 2. Oyun bazında notlar

### Spellbreak
- Arama özetine göre (sayfa açılmadı): büyüler mana ile, güçlü "Sorcery"ler cooldown ile çalışıyor. HUD'ın hem mana hem cooldown'ı göstermesi gerekiyor.
- Gauntlet değişiminde Sorcery cooldown'larının sıfırlanması, "yeniden silah seçimi" kararını etkiliyor.
- Görsel düzen ve slot tasarımı hakkında güvenilir bir kaynak bulunamadı.
- Kaynak: Spellbreak Fandom wiki (arama sonucu, açılmadı) — https://spellbreak.fandom.com/wiki/Spells_%26_Sorceries_(Patch_3.1)

### Magicka 2
- Arama özetine göre (açılmadı): ekranda en fazla 5 elementlik "Spell bar" var; elementler yüz tuşlarına eşlenmiş; oyun cooldown'lu bir hotbar'a sadeleşmiş.
- Element sırası ve kombinasyon görünürlüğü, bizim "6 slot + kombinasyon" düşüncemiz için ilham olabilir (ama sayfa açılamadığı için görsel düzen doğrulanmadı).
- Kaynak: https://pcgamer.com/magicka-2-preview-its-still-fun-but-hard-to-control-a-wizard (arama sonucu, açılmadı)

### Battlerite (Battlerite Royale)
- Açılan sayfa: GamePressure kullanıcı arayüzü rehberi. Üst bar: tur süresi, kazanılan tur noktaları (mavi/kırmızı), takım toplam can yüzdesi. Sol/sağ: kendi ve rakip portreleri, yanlarında Battlerite yetenekleri (talent).
- Alt bar: EX ve Ultimate'ı fonlayan enerji barları. Karakterin üstünde can, altında enerji barı.
- Pozisyonlar numaralı callout'larla verilmiş; kesin köşe konumu sayfada yok.
- Çıkarım: Üst-orta tur/skor, sol-sağ takım portresi, alt bar yetenek. Bizim 8 kişilik FFA'ya kadar ölçeklenmesi için "portre + kısa bilgi" kompakt tutulabilir.
- Kaynak: https://www.gamepressure.com/battlerite/user-interface-and-controls/z19611
- Not: gameuidatabase.com'da Battlerite girişi var mı, erişilemediği için doğrulanamadı.

### Wizard of Legend
- Arama sonucu ilgisiz çıktı; oyunun HUD'ı hakkında kaynak bulunamadı. Kendi gözlemle (oyunu oynayarak) veya Interface In Game'in "HUD" filtresinden bakılmalı.

### Smite (ve Smite 2)
- Açılan sayfa (Smite 1 odaklı, güncel değil): sol alt bar (can/mana, portre + seviye, yetenek ve eşya paneli, iksirler); orta-üst bar (oyun süresi, takım altını, toplam kill); minimap (sol alt köşe benzeri konum); takım paneli; skor tablosu; uyarı (ping) paneli.
- Smite 2 notu (arama özeti): HUD Editor ile ölçek, opaklık ve konum ayarlanabiliyor. 8 oyunculu kaotik ekranlar için "HUD düzenleme" bizim için de öncelikli bir özellik olmalı.
- Kaynak: https://www.gamepressure.com/smite/interface-of-the-game/z57176
- Ayrıca lobi alt paneli (profil, seviye/XP barı, parti, arkadaş, sohbet ortada, sağ altta parti/arkadaş/uyarı ikonları) — lobi için tasarım referansı: https://www.gamepressure.com/smite/the-players-bottom-panel/z17172

### Valorant (ajan seçimi)
- Riot resmi yazısı (açıldı): Patch 5.03 ile "Agent Browser" yenilendi; ajan modelleri 2D key art'a çevrildi, arka plan renkleri güncellendi. Lobide dekoratif öğeler kaldırıldı, kontrast ve renk yoğunluğu artırıldı, şekiller sadeleştirildi. Oyuncu kartı net bir "çağrı" (CTA) olarak öne çıkarıldı. Yükleme ve maç sonu ekranları okunabilirlik için yeniden tasarlandı. Yüz-yüze (faceoff) ekranında harita kaldırılıp takım bannerları ekranı doldurdu; "VS" metni eklendi.
- Açıklanan hedefler: UX/UI ve sanat kalitesini yeniden değerlendirmek, hareket tasarımı (motion) eklemek, tutarlı görsel dil kurmak.
- Arama özeti (sayfa açılmadı): Patch 9.02 yeni ajan listesi ve takım seçimi sütununu değiştirdi; oyuncular bir kısmı "dağınık ve karanlık" buldu.
- Kaynak: https://playvalorant.com/en-us/news/game-updates/preview-the-future-of-valorant-s-interface/

### Overwatch (Overwatch 2)
- Arama özeti (VGC sayfası 403 verdi): Blizzard 2026 Sezon 1 ile menülerin büyük bölümünü yeniden tasarlıyor (kahraman galerisi, sosyal panel, ana menü, bildirim merkezi); hedef "daha hızlı gezinme". Oyunun adından "2" çıkarılıyor.
- Arama özeti: Hero select ekranında kahraman seçimine ek olarak rozet/çerçeve bilgisi portre altında gösteriliyor. Hero bans akışı: önce "Preferred Hero", sonra ban oylaması.
- Konsept (Behance, açılamadı): kahramanın yeteneklerinin seçim ekranında hover ile gösterilmesi; rol kilidinden sonra yalnızca uygun kahramanların listelenmesi. Bu "gereksiz seçeneği gösterme" ilkesi bizim lobi için önemli.
- Kaynaklar (açılamadı, arama sonucu): https://www.videogameschronicle.com/news/overwatch-is-dropping-the-2-adding-10-new-heroes-and-coming-to-switch-2-in-major-revamp

### Deadlock (Valve)
- Açılan sayfa (GosuGamers): Güncellemeyle pre-game lobi "Hideout" olarak yeniden kuruldu; arkadaş daveti, antrenman alanı ve hero oylaması burada. Hero seçim ekranı görsel olarak yenilendi; yeni kahramanlar kademeli açılıyor.
- Arama özeti: Ekran, Persona tarzı stilize menülerden ilham alıyor (PCGamesN); PC Gamer ise dövüş oyunu hissi diyor. Hero ikonları üstte, yetenekler alt kısımda (ilk sızıntılar).
- Kaynak: https://www.gosugamers.net/entertainment/news/76847-deadlock-adds-six-new-heroes-new-pre-game-lobby-and-more-in-slick-new-update
- Ekran görüntüsü için (açılmadı): https://deadlock.wiki/File:Roster_leak.png (sızıntı, resmi değil)

### Diablo IV (HUD referansı)
- Açılan sayfa: Sol-alt ve sağ-alt küreler (can + sınıf kaynağı), ortada alt bölgede yetenek barı ve cooldown bitince hazır olan ikonlar, XP barı, sağ-üst saat/zorluk, minimap, sol-üst görev takipçisi, enemy can barları (seviye, elite etiketi).
- Önemli: iksir sayacı küçük sayıyla yetenek barı yanında; cooldown sayısal değil, ikon üzerinde.
- Kaynak: https://www.gamepressure.com/diablo-iv/interface/z0109a5

### Hogwarts Legacy (combat HUD)
- Açılan sayfa (fan blogu): Sağ-alt köşe büyü "diamond"ları (her diamond 4 büyü, 4'e kadar açılıyor); can barı; "ancient magic" şarj çubuğu (düşmanlara vurarak dolar); sol-alt minimap; takım/araç slotu klavye tuşuna bağlı; Spell HUD, Tool Wheel HUD ve Enemy Info ayrı ayrı kapatılabiliyor.
- Dikkat çekici: büyü slotları "sayıya bağlı açılma" ile kademeli; ayrıca "HUD toggle" ile oyuncu kendi düzenini seçiyor.
- Kaynak: https://hogwartscentral.blogspot.com/2023/01/gui-and-hud.html

### Path of Exile 2
- Mobalytics rehberi açılamadı (403). Arama özetine göre: HUD'da can/mana küreleri, iksir kemeri (flask), yetenek barları ve buff/debuff; kullanıcılar tuşları ve barı yeniden yapılandırabiliyor. Tarzı: yoğun ama büyük ölçüde ayarlanabilir.
- Doğrudan görüntü linki açılamadığı için yalnızca arama özeti olarak kalıyor.

### Fall Guys (lobi / parti)
- Fan wiki özeti: Seçili gösteri sağ-alt köşede; parti üyeleri hepsi hazır olmadan kuyruk başlamaz. Gösteri/özel lobi ekranı 60 oyuncuya kadar.
- Lobi tasarımı (kadro, ayrıntılı) hakkında güvenilir kaynak bulunamadı.

### Brawlhalla (lobi)
- Açılan geliştirici notu (Eylül 2024): UI uzun süredir değişmemişti; ilk "UI yenileme" geçişi yapıldı. Legend seçimi splash art ile gösteriliyor, sağ üst oyuncu menüsü yenilendi, yeni fontlar ve butonlar getirildi. Lobi için özel bilgi verilmemiş; hareket/renk detayı yok.
- Kaynak: https://brawlhalla.com/news/development-update-september-10/

### Realm Royale ve Paladins
- Realm Royale için HUD/lobi kaynağı bulunamadı. PC Gamer incelemesi lobide 5 sınıf seçimini tarif ediyor; kaynak arama sonucu, açılmadı.
- Paladins için kaynak aranmadı (kapsam dışına taştı, zaman sınırlı).

---

## 3. HUD önerisi (1920x1080)

Tasarım ilkesi: her köşe bir iş. Ortadaki 60% alan (kamera ve dövüş) mümkün olduğunca boş kalmalı.

```
+--------------------------------------------------------------------------+
| [Kill feed - sağ üst, 4 satır]           [Zamanlayıcı + kalan oyuncu]    |
|                                           [  8 → 3 kişi   |  12:34 ]      |
|                                                                          |
|                       [Crosshair + hit marker]                           |
|                  [Hasar yön oku - ekran kenarı]                          |
|                                                                          |
|                                                                          |
|  [Minimap, isteğe bağlı,           [XP halkası/çubuğu, seviye]           |
|   sol-alt, küçük]                                                        |
|                                                                          |
| [Can küresi 120px]  [ 1 ][ 2 ][ 3 ] [ 4 ] [ 5 ][ R ]   [Kaynak / mana]   |
|  + can değeri        Q    E    F   (+2)  (+2)  ULT                       |
|  + iksir sayısı     (büyük R, ayrı çerçeve)                              |
|  (sol-alt)                 (alt-orta, 6 slot)            (sağ-alt)       |
+--------------------------------------------------------------------------+
```

### Bölge bölge içerik
- **Sol-alt:** Can küresi (büyük, sayısal değer ve yüzde), altında ince XP barı, yanında seviye rozeti. Minimap bu bölgenin üstünde küçük (≈ 220x220), kapatılabilir.
- **Alt-orta:** 6 büyü slotu. Q/E/F gibi standart slotlar 72px, R (ultimate) 96px ve ayrı çerçeve. Slot altında tuş etiketi, üstünde cooldown sweep (dairesel) ve bitince kısa parlama.
- **Sağ-alt:** Mana/enerji (kullanılıyorsa) veya büyü element kombinasyonu. Düşük kaynakta kırmızı nabız.
- **Üst-orta:** Kalan süre ve kalan canlı oyuncu sayısı. FFA'da "kill hedefi" (ör. 15/20) ayrı küçük sayaç.
- **Sağ-üst:** Kill feed, en fazla 4 satır, 5 saniye sonra soluklaşır. Kendi kill'in vurgulanır.
- **Sol-üst (isteğe bağlı):** Kısa bildirim/görev şeridi. Tek satır.
- **Merkez:** Crosshair. Vurunca kısa X işareti; öldürmede kırmızı X ve kısa "kill" vurgusu.
- **Kenar:** Hasar aldığında ekran kenarında kırmızı yay (yön).

### Slot tasarımı
- Kare, köşeleri kırpılmış (chamfer) çerçeve. Dolu ikon, altında tuş (Q/E/F/R/1/2), üstte cooldown.
- Cooldown: dairesel sweep + ortada saniye (≤ 3 sn'de 1 ondalık).
- Hazır: çerçeve altın parlar, 150 ms içinde sönümlenir.
- Yetersiz kaynak: slot gri, sadece ikon soluk, tıklama titremesi.

### Can ve XP
- Can küresi yerine dikdörtgen bar da olur; ama büyük kürede okunurluk yüksek ve sol-altta yerleşim daha temiz.
- Hasar aldığında "gecikmeli kırmızı" (eski can kısmı yavaş kayarak azalır) — bu, hasarın hissedilmesini sağlar.
- XP: seviye atlamada kısa altın dalga.

### Skor tablosu ve tuş çakışması
- Tab şu an skill tree ile çakışıyor. Öneri: **Tab basılı tut = skor tablosu** (Valorant ve Overwatch'ta yaygın bir kullanım, hızlı bakışa uygun). Skill tree **K** veya **B** tuşuna taşınır. Skill tree açıkken oyun duraklatılmaz ama hareket kilitlenir (ya da kısa bir "seçim penceresi").
- Skor tablosu: 8 satır, her satırda portre (küçük), isim, kill/ölüm, büyü seviyesi; kendi satırın vurgulu.

### Hit ve kill geri bildirimi (üç kanal)
1. **Vuruş (kendi):** Crosshair kısa büyür + hit marker sesi; hasar sayısı hedefin üstünde 0.4 sn yukarı süzülür (kritikte büyük).
2. **Öldürme:** Ekran ortasında kısa "KILL" banner'ı (0.4 sn giriş, 1.2 sn bekleme) + kill feed'e satır + tek bir öldürme sesi.
3. **Kendine hasar:** Ekran kenarında yön, kenarda kırmızı, ses.

### 8 kişilik kaos için sadeleştirme kuralları
- Düşman can barı: yalnızca son 3 sn içinde hasar aldıysa ve 25 m içindeyse görünür.
- Oyuncu adları: yalnızca yakın (15 m) ve düşman ise; kendi takım yok (FFA olduğu için her şey düşman).
- Aynı anda en fazla 3 bildirim (toast) ekranda; fazlası kuyrukta.
- Büyü tooltip'i yalnızca tuş basılı tutulunca açılır.
- Efektler: büyü patlamaları renk ile okunur; renk körü modu için şekil ayrımı (üçgen/daire/kare) eklenir.
- Büyük alanlı efektler UI'yi kaplamasın: Ekran kenar overlay'i en fazla %10 opaklık.
- Tüm HUD ölçek ve opaklık ayarlı (Smite 2'nin HUD Editor'ünden ilham).

---

## 4. Lobi önerisi (8 oyunculu, 1920x1080)

```
+--------------------------------------------------------------------------+
| [Harita / mod]  [Maç ayarları]                 [Lobi kodu / arkadaş davet]|
+--------------------------------------------------------------------------+
| [OYUNCULAR 1-4]     |                              | [OYUNCULAR 5-8]      |
| (sol sütun kart)    |    [ 3D SHOWCASE ]           | (sağ sütun kart)     |
| 1 [Portre][Sınıf]   |    karakter döner, ışık,     | 5 [Portre][Sınıf]    |
|   [HAZIR ✓ / ...]   |    sınıf adı büyük yazı       |   [HAZIR ✓ / ...]    |
| 2 ...               |                              | 6 ...                |
| 3 ...               |   [Sınıf seçici: 5 ikon,     | 7 ...                |
| 4 ...               |    seçili olan büyür]        | 8 (boş / bekliyor)   |
|                     |                              |                      |
+--------------------------------------------------------------------------+
| [Sohbet - isteğe bağlı, sol-alt, 280px, 3 satır görünür]  [HAZIR] [BAŞLAT]|
|                                                  [Geri sayım 00:12]      |
+--------------------------------------------------------------------------+
```

### Oyuncu kartı durumları
- **Boş:** Silik çerçeve, "Bekleniyor" metni.
- **Katıldı, seçim yapıyor:** Portre + "Seçiyor..." (nabız animasyonu).
- **Sınıf seçti:** Sınıf ikonu + isim.
- **Hazır:** Yeşil değil, altın çerçeve + "HAZIR" rozeti (renk körlüğü için ikon).
- **Bağlantı kesildi / ayrıldı:** Gri + "Ayrıldı".
- **Host:** Küçük taç ikonu.

Kart sıralaması: 1-8 sabit (katılım sırasına göre), böylece her oyuncu kendi konumunu tanır.

### Sınıf seçimi
- Alt ortada 5 (veya sınıf sayısı kadar) ikon. Seçili olan büyür ve 3D showcase değişir.
- Hover'da kısa tanıtım metni ve 3 temel büyü ikonu. Tüm yetenek listesi bir "Detay" butonunda.
- Kilitli sınıflar: soluk + kilit ikonu; açılma ipucu.

### Ana aksiyonlar
- **Hazır (herkes):** Sol-alt, büyük toggle.
- **Başlat (yalnızca host):** Sağ-alt. Pasif iken neden pasif olduğunu yazar ("3 oyuncu hazır değil"). Hazırlar tamamsa aktif olur.
- **Ayar (host):** Üst bar: harita, süre, kill hedefi.
- **Sohbet:** İsteğe bağlı. İlk sürümde atlanabilir; geri kalan hizmetlerle uyumlu hale gelir.

### Geçişler
1. Lobi → Başlat: Ekran kararır (300 ms), 3D showcase kamerası arena yönüne döner, "3 · 2 · 1" geri sayım (her biri 800 ms).
2. Geri sayım bitince büyük bir "BÜYÜ" animasyonu (600 ms), sonra oyun HUD'ı yumuşak fade-in (350 ms).
3. Maç sonu → lobi: aynı sistem ters yönde; oyuncu kartları kazananla birlikte vurgulanır.
4. Kart durum değişimi: 150 ms renk/çerçeve geçişi; hazır olma sesi kısa ve belirgin.

Not: Geri sayım ve geçişler Deadlock'un (Hideout + seçim ekranı) ve Valorant'ın (faceoff / yükleme) ekran akışlarıyla uyumlu bir ritim verir; ancak bu iki oyunun tam zamanlamaları bu araştırmada ölçülmedi.

---

## 5. Stil rehberi

### Palet (koyu fantazi büyücü, öneri)
| Rol | Hex | Kullanım |
|---|---|---|
| Arka plan (en koyu) | #0D0B12 | Menü ve lobi zemini |
| Panel | #1A1622 | Kartlar, HUD arka plan (%70 opak) |
| Metin | #EDE3CC | Parşömen rengi, okunur |
| Altın (vurgu, seviye, hazır) | #D4A548 | Çerçeve, XP, hazır |
| Ateş turuncu (ana aksiyon) | #E8782E | Başlat, kritik uyarı |
| Arkan turkuazı (mana) | #3FC9C0 | Mana, büyü sembolleri |
| Kan kırmızısı (hasar) | #B3262E | Can azalması, düşman |
| Kontrast kuralı | — | Metin/arka plan oranı ≥ 7:1 (HUD'da bilgi için) |

Renk körlüğü: kırmızı-yeşil ayrımına güvenme; düşman ile kendi ayrımı için şekil (açı/ikon) ekle.

### Tipografi
- **Başlıklar ve sınıf isimleri:** Cinzel (SIL OFL, Google Fonts). Büyük, sadece başlıklarda.
- **HUD sayıları ve etiketleri:** Barlow Condensed veya Rajdhani (SIL OFL, Google Fonts). Dar, okunur, sayılar için.
- **Uzun metin (tooltip, açıklama):** Barlow (SIL OFL) veya sistem sans.
- Lisans notu: Bu fontların OFL olduğu genel olarak bilinen bilgi; araştırmada sadece Cinzel ve Cormorant ailesinin OFL statüsünü arama özetlerinden doğruladım, diğerlerini indirmeden önce Google Fonts sayfasından teyit edin.
- Türkçe karakter kontrolü: Ş, Ğ, İ, Ö, Ü, Ç glifleri Cinzel'de bulunuyor mu, kendi projede test edin (büyük başlıkta İ/Ş genellikle sorun çıkarır). Sorun varsa başlık fontu yalnızca Latin ASCII kullanan kelimelerle sınırlanır, ya da Marcellus gibi alternatif denenir.

### Çerçeve dili
- Köşeleri kırpılmış (chamfer) kare; her panelin sol üst köşesinde küçük altın rün çizgisi.
- İç çerçeve 2 px, dış 1 px; iki katmanlı "taş oyma" görünümü.
- Aktif durum: çerçeve altın, iç gölge yerine dış parlama (glow) 8 px, %40 opaklık.
- Pasif durum: çerçeve #3A3346, glow yok.

### Hareket (süre önerisi)
| Olay | Süre | Easing |
|---|---|---|
| Hover / buton tepki | 80–120 ms | ease-out |
| Panel açılma | 180–250 ms | ease-out |
| Panel kapanma | 120–160 ms | ease-in |
| Cooldown sweep | Cooldown süresi, doğrusal | linear |
| Hazır parlaması | 150 ms | ease-out |
| Hasar flash (ekran kenarı) | 120 ms | ease-out |
| Hasar sayısı | 400 ms yukarı süzül | ease-out |
| Kill banner | 400 ms giriş + 1200 ms bekleme | ease-out |
| Lobi → maç geçiş | 600–900 ms | ease-in-out |
| Geri sayım rakamı | 800 ms | ease-out |

Bu süreler tasarım pratiği önerisidir; yukarıdaki oyunlardan doğrudan ölçülmemiştir. Oyun içinde yayınlanmış bir motion guide yoksa Unity'de tek bir "UI tween" sabit dosyası ile tutarlılığı sağla.

### İkonografi
- Tek bir çizgi kalınlığı (2 px @1080p) ve tek bir köşe yarıçapı.
- Element ikonları (ateş, buz, şimşek, toprak, ruh): her biri tek renk + tek sembol; renk tek başına anlam taşımaz.
- Ultimate ikonu: daha büyük, dış halka.
- Pasif yetenek / buff: kare; aktif büyü: daire; debuff: üçgen (renk körü için de ayrım).

### Ses ipuçları (genel tasarım pratiği, bu araştırmada doğrulanmadı)
- Vuruş: kısa tık; kill: ayrı ve belirgin "çan" tonu; hazır olma: kısa ve pozitif; kendi hasar: düşük vuruş.
- Sesler UI ile aynı ses bütçesinde dengelenmeli; kritik sesler (kill, hasar) bağımsız kanalda.

---

## 6. Sonraki adımlar (önerilen)
1. Açılamayan gameuidatabase ve interfaceingame oyun sayfalarını (Battlerite, Smite, Hogwarts Legacy, Deadlock, Valorant) kendi tarayıcınızda açıp ekran görüntülerini inceleyin; burada en çok HUD detayını bulacaksınız.
2. Valorant ve Deadlock lobi ekranlarını birer kez oynayıp zamanlamayı (geri sayım, hazır olma) not edin.
3. HUD bölgeleri için 1920x1080 tek bir Figma/çizim taslağı çıkarın; bu not dosyasının ASCII taslağı yerine geçebilir.
4. Tab / skill tree tuş değişikliğini oyuncu ayarlarında da yapılabilir hale getirin.
