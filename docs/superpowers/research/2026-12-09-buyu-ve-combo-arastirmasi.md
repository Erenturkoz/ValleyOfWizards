# Büyü ve Combo Araştırması

Tarih: 2026-12-09. Amaç: daha fazla büyü seçeneği ve büyüler arası daha fazla combo. Kaynak notu: dış oyunların bilgisi bilinen mekaniklerden derlendi, aşağıdaki bağlantılar resmî wiki/sayfalardır (bu oturumda tek tek yeniden açılmadı, tasarım kararından önce göz atılmalı).

## 1. Kısa özet: combo neden eğlenceli?

- **Okunabilir durum + net tepki.** Divinity: Original Sin 2'de zemin/durum (ıslak, yağ, kan) üstüne gelen element sonucu herkes görür ve tahmin eder ([wiki](https://divinity.fandom.com/wiki/Surfaces_(Original_Sin_2))). Bizde Islak + Yıldırım zaten böyle.
- **Az kural, çok kombinasyon.** Magicka 8 elementle (karıştırarak) yüzlerce sonuç verir ([wiki](https://magicka.fandom.com/wiki/Elements)); Spellbreak'te sadece ateş/buz/şimşek/zehir/rüzgâr/taş arası etkileşimler yeter ([wiki](https://spellbreak.fandom.com/wiki/Elemental_Interactions)). Çarpan etkisi: her yeni element mevcut her elementle konuşur.
- **Büyü, büyüye de etki eder.** Spellbreak'te ateş topu şimşek bulutundan geçince değişir; Noita'da değiştirici (modifier) büyüler bir sonrakini değiştirir ([wiki](https://noita.wiki.gg/wiki/Spells)). Oyuncu "ne ile ne yaparım" diye deneyerek keşfeder.
- **Sıra ve zamanlama becerisi.** Invoker'da üç küre karışımı 10 büyü verir ve ustalık "doğru sırayı" bulmaktır ([wiki](https://dota2.fandom.com/wiki/Invoker)). FFA'da bunun karşılığı: "önce kimi, neyle ıslatayım?".
- **Zemin alanı = harita kontrolü.** Alan bırakan büyüler (Divinity, Spellbreak) oyuncuyu hareket etmeye zorlar; alanı dönüştürmek/çalmak ek oyun yaratır.
- **Savunma ve hareket de büyü.** Wizard of Legend'de dash/kalkan/zincir ([wiki](https://wizardoflegend.fandom.com/wiki/Arcana)) saldırı kadar kombo parçasıdır; Battlerite'ta kısa bekleme + kontrol (sersem, yavaşlatma) + bitirici deseni savaşı akıcı tutar ([wiki](https://battlerite.fandom.com/wiki/Battlerite_Wiki)).
- **Kolay öğrenme, derin ustalık.** League magelerinde (Lux, Syndra, Anivia) tek bir büyü diğerinin patlatıcısıdır; "kurulum -> patlatma" iki adım olduğu için öğrenilir ama oynaması zordur.
- **FFA için kritik:** combo hasarı kimin tetiklediği yazılmalı (zaten yazılıyor), ve kimse tek combo ile bir anda ölmemeli (kontrol bağışıklığı var, korunmalı).

## 2. Mevcut durum

**Elementler:** Ateş, Buz, Şimşek, Rüzgâr, Su (5).
**Büyü türleri (SpellKind):** yalnızca `Projectile` ve `GroundArea`. Çoklu mermi ve zemin bırakma bunların seçenekleri.

| Durum | Süre | Etki |
|---|---|---|
| Yanıyor | 3 sn | 2 hasar / 0,5 sn |
| Islak | 5 sn | etkisi yok (sadece tepkime işaretçisi) |
| Üşümüş | 3 sn | hız x0,7 |
| Donmuş | 1,5 sn | kontrol kilidi |
| Sersem | 1 sn | kontrol kilidi |

| Tepkime | Koşul | Sonuç |
|---|---|---|
| Parçalanma | Donmuş + "Parçalar" etiketi | +25 hasar, savurma, Donmuş biter |
| Erime | Donmuş + Ateş | +15, Islak olur |
| Dondurma | Üşümüş + Buz | Donmuş |
| Elektrik Çarpması | Islak + Şimşek | +10, Sersem |
| Buhar Patlaması | Yanıyor + Buz | +15, 3 m alan 15 hasar + Islak |
| Alev Fırtınası | Yanan Zemin + Rüzgâr | zemin 1,5x büyür, "Alev Fırtınası" zemini |

**Zeminler:** Yanan Zemin (3 m, 3 hasar), Alev Fırtınası (4,5 m, 6 hasar).
**Büyüler (16):** Ateş Topu, Patlama, Buz Mızrağı, Parçala, Yağmur Bulutu, Yıldırım, Rüzgâr Darbesi, Kıvılcım, Lav Gölü, Kar Fırtınası, Buz Saçması, Hortum, Statik Yağmur + R: Meteor, Buzul Çağı, Kasırga.

**Boşluklar**
1. Üç class'ın üç fiili tek bir şablon: "mermi at" veya "yere alan bırak". Hareket, savunma, kontrol, engel yok. Büyü çeşitliliği hisse değil sayıya dayanıyor.
2. Sadece 1 zemin türü etkileşir (Yanan Zemin + Rüzgâr). Su/Buz/Şimşek zeminleri yok.
3. Islak'ın kendi etkisi yok (iletkenlik, ateşi söndürme yok); Yanıyor sadece hasar.
4. Büyü-büyüye etkileşim yok (mermi zeminden geçince değişmez).
5. Savunma ve konumlanma yok: kalkan, duvar, ışınlanma Plan 8'de planlı.
6. Combo "durum -> bitirici" tek yönlü; zincirleme (tepkime yeni durum bırakır, o da tepkime tetikler) yalnızca Erime/Buhar'da var.
7. Rakibin zemin/durumunu *çalmak veya dönüştürmek* yok (FFA'ya özgü fırsat).

## 3. Yeni büyü önerileri

Boyut: S = mevcut tür ve veri, M = küçük yeni sistem, L = yeni tür + ağ senkronu. Ağ riski: D düşük / O orta / Y yüksek.

### Ateş (baskı, yakma, alan yasaklama)
| Büyü | Tür | Ne yapar | Combo | Maliyet / risk |
|---|---|---|---|---|
| **Alev Duvarı** (Plan 8) | yeni: Duvar (zemin şeridi, kalıcı hacim) | 6 m şerit, 5 sn, içinden geçen yanar; engel değil | Mermi duvardan geçerse ateş kazanır (Madde 4); Rüzgâr ile büyür | L / O |
| **Alev Sıçrayışı** (Plan 8) | yeni: Atılma | İleri 8 m hızlı kayış, çıkış noktasında yanan iz | Kaçış + alan; Buz Duvarı ile erime | M / O (tahmin içinde hareket) |
| **Ateş Kalkanı** (Plan 8) | yeni: Kalkan (süreli) | 3 sn, gelen hasarın %40'ı azalır, yakına gelen yanar | Mermi emilince Yanıyor ver | M / D |
| **Yanık Mührü** | Mermi + yeni durum "Mühürlü" | İsabet edeni 4 sn işaretler, o sürede aldığı her ateş %30 fazla | Kıvılcım/Lav ile patlatma | S-M / D |
| **Kızgın Dalga** | Işın/koni (yeni) | Kısa koni, Islak olanı buharlaştırır (+hasar, Islak biter) | Islak -> Buhar tepkimesi | M / D |

### Buz (keskin nişancı, yavaşlatma, savunma)
| Büyü | Tür | Ne yapar | Combo | Maliyet / risk |
|---|---|---|---|---|
| **Buz Duvarı** (Plan 8) | Duvar | 4 sn engel (mermi durdurur), Ateşle erir | Yıldırım ile kırılır; üstünden geçen mermi Buz kazanır | L / Y (engel çarpışması tahminde) |
| **Buz Bloğu** (Plan 8) | Kalkan (kendine) | 2 sn dokunulmaz ama hareketsiz, bitince Üşümüş çevre | Kaçış değil, savunma kararı | M / D |
| **Buz Tuzağı** (Plan 8) | Tuzak (görünmez alan) | Basan Donmuş olur; sahibi bilir | Parçala ile bitir | M / O (görünürlük kararı sunucuda) |
| **Buz Kayışı** (Plan 8) | Atılma + buz yolu | Arkada kaygan zemin, rakip kayar | Kar Fırtınası + kayma = Dondurma | M / O |
| **Don Dokunuşu** | Mermi, yavaş ama delen | Delip geçer, ilk isabette Üşümüş, ikincide Donmuş | Çok hedefli Dondurma | S / D |

### Fırtına (hareket, çekme-itme)
| Büyü | Tür | Ne yapar | Combo | Maliyet / risk |
|---|---|---|---|---|
| **Zincir Şimşek** (Plan 8) | Zincir (anlık hedef) | İlk hedeften 8 m içinde en fazla 2 oyuncuya atlar | Islak olanlar Sersem (zincir tepkimesi) | M-L / O (sunucuda hedef seçimi) |
| **Şimşek Adımı** (Plan 8) | Atılma | İleri ışınlanma 10 m, çıkış ve varışta küçük şok | Islak zemini iletir | M / O |
| **Rüzgâr Kalkanı** (Plan 8) | Kalkan | Gelen mermileri saptırır (yön değişimi) | Saptırılan mermi sahibine dönmez, sadece yön değişir | M / Y |
| **Statik Mayın** (Plan 8) | Tuzak | Yakınlık patlaması, Sersem | Islak zeminde menzil iki kat | M / O |
| **Fırtına Çağrısı** | Zemin | Üzerinde Islak+Şimşek dönüşümlü zemin | Yağmur Bulutu ile "elektrikli su" | S-M / D |

*Not:* "Misafir" büyüler (başka class'tan Q seçenekleri) zaten var ve combo çeşitliliğini ucuza artırır: Ateş'e Buz, Buz'a Şimşek gibi.

## 4. Combo sistemleri

### 4.1 Yeni element tepkimeleri
Mevcut altyapı (`ReactionRule`) veri ile genişler; kod değişikliği az (S).

| A + B | Sonuç |
|---|---|
| Islak + Ateş | Buhar: Islak biter, 1 sn görüş kısıtı (alan) ve küçük hasar (Yanıyor *tutmaz*, Ateş'in Islak'a karşı bedeli) |
| Yanıyor + Su (Yağmur) | Yanıyor söner (savunma tepkimesi, Islak'a geçer) |
| Üşümüş + Şimşek | "İletken Don": +hasar ve Sersem 0,5 sn (Frost+Storm combo) |
| Yanıyor + Rüzgâr | Alev yayılır: 3 m içindeki başka oyuncuya Yanıyor |
| Islak + Rüzgâr | Üşümüş (soğuk rüzgâr) |
| Donmuş + Yıldırım | Parçalanma gibi, +hasar, buz kırılır (Parçala etiketine alternatif) |
| Sersem + Rüzgâr | Savurma x2 (kontrolde bitiş) |

Kural önerisi: her class en az **iki** kendi combosuna ve **bir** misafir combosuna sahip olsun.

### 4.2 Zemin ve alan etkileşimleri
- **Islak Zemin** (Yağmur Bulutu bırakır): üstündekini Islak yapar; Şimşek zemine çarparsa *tüm zemin* Elektrikli olur (kısa süre herkese Sersem) = Divinity'nin elektrikli su deseni.
- **Buz Yüzeyi** (Kar Fırtınası/Buz Kayışı): üstündeki kayar (hızlanma, dönüş kısıtı); Ateş ile Islak Zemin'e dönüşür.
- **Zemin dönüşümü:** `ReactionTarget.Zone` zaten var: Yanan Zemin + Su -> Buhar Bulutu; Islak Zemin + Buz -> Buz Yüzeyi; Islak Zemin + Şimşek -> Elektrikli Zemin.
- Sınır: bir noktada en fazla 2 zemin üst üste; yoksa performans ve okunabilirlik zarar görür.

### 4.3 Büyü-büyü etkileşimleri
Mermi, bir alana ya da duvara girdiğinde **elementini ekler** (Spellbreak'in en sevilen kısmı):
- Mermi + Alev Duvarı -> "Ateşli" mermi (+hasar, Yanıyor).
- Mermi + Buz Duvarı -> Buz Mızrağı gibi Üşümüş uygular.
- Mermi + Yağmur Bulutu alanı -> Islak uygular.
- Mermi + Elektrikli Zemin üstü -> +Sersem şansı.
Uygulama: sunucu mermi hareketinde zemin/duvar listesini tarar (S-M). İstemci tahmini için mermi elementi **sunucu doğruladığında** değişir; tahmin etkilenmez (görsel gecikme tolere edilir).

### 4.4 FFA'ya özgü çapraz combolar
- **Zemin çalma:** başkasının Yanan Zemin'ine Rüzgâr atan, Alev Fırtınası'nı *kendi adına* yazdırır (XP ve hasar tetikleyene gider; mevcut kural). Bunu bilerek ödüllendir.
- **Işaretleme:** Yanık Mührü gibi işaretler kime ait olursa olsun *herkes* patlatabilir; "başkasının çalışmasını bitir" oyunu (kill çalma) doğar. Asist kuralı zaten var.
- **Savunma karşılıkları:** Buz Duvarı ateşle erir, Ateş Duvarı rüzgârla yayılır: her class diğerine karşı bir fırsat bulur, tek bir "çözülmez" büyü yok.
- **Kendine zarar yok** kuralı (tasarım 3.3) korunur; kendi duvarın/zeminin seni etkilemez.

### 4.5 Skill ağacı combo düğümleri
Her büyü sütununda iki seçenekli basamağa *combo ağırlıklı* seçenekler:
- "Yanıkta Kıvılcım": Kıvılcım Yanan hedefte +%30.
- "Islak Mızrak": Buz Mızrağı Su'ya geçer (zaten var, Frost_9_X) -> Şimşek'le combo.
- "Elektrikli Bulut": Yağmur Bulutu Şimşek uygulayan zemin bırakır.
- "Kırılgan Buz": Donmuş süresi uzar ama Parçalanma bonusu azalır (kontrol vs hasar).
- "Duvar Ustası": duvarlar ikinci element taşır (ateş duvarı + rüzgâr).
Kural: çıkış değiştiren seçenekler (Frost_9_X gibi) mevcut 5 sn değişim bekleme süresine uyar.

## 5. Önerilen kapsam: sonraki büyü planı

Sıralama: eğlence / maliyet. "Ucuz" olanlar mevcut altyapıyı kullanır.

| # | Öğe | Maliyet | Risk | Neden |
|---|---|---|---|---|
| 1 | Yeni tepkimeler (4.1'den 4-5 tanesi) | S | D | Veri işi, anında combo çeşitliliği |
| 2 | Islak Zemin + Elektrikli Zemin dönüşümü | S-M | D | Divinity deseni; Yağmur+Şimşek combo'su görselleşir |
| 3 | Mermi + alan/duvar element kazanımı | M | D | Spellbreak'in cazibesi, her yeni alan otomatik combo kaynağı |
| 4 | Zincir Şimşek | M | O | Fırtına'ya ilk "yeni his"; Islak combo'su güçlü |
| 5 | Şimşek / Alev / Buz atılma (3 class, 1 mekanik) | M | O | Tek altyapı, üç büyü; hareket beceri ekler |
| 6 | Kalkanlar (Ateş/Buz Bloğu/Rüzgâr), önce Ateş + Buz | M | D-Y | Savunma karşılığı olmadan FFA'da öldürmek çok kolay; Rüzgâr Kalkanı (saptırma) sona kalsın |
| 7 | Duvarlar (Alev + Buz) | L | O-Y | En çok yeni oyun yaratan ama en pahalı: engel çarpışması tahmine girer |
| 8 | Tuzaklar (Buz Tuzağı, Statik Mayın) | M | O | Görünürlük sunucuda, rakibe gizli tutulur; tek tür olarak ikisini birden çıkarır |
| 9 | İşaret (Yanık Mührü) + çapraz bitirme | S-M | D | FFA'ya özgü kill çalma combo'su |
| 10 | Combo ağırlıklı skill düğümleri (4.5) | S | D | Mevcut ağaç yapısı; bedelsiz derinlik |

**Önerilen paket (Plan 8):** 1-3, 4, 5, 6 (yalnız Ateş ve Buz kalkanı) ve 9 + 10. Yaklaşık dört yeni tür (Atılma, Zincir, Kalkan, mermi-alan etkileşimi) ve çok sayıda veri.

**Dışarıda bırak**
- **Duvarlar** (7): tahmin/çarpışma riski yüksek. Plan 9'a bırak, atılmalar oturduktan sonra.
- **Rüzgâr Kalkanı** (mermi saptırma): sunucuda mermi yönü değişir, tahmin uyumsuzluğu çıkarır.
- Magicka tarzı serbest element karıştırma ve Invoker tarzı sıra girdisi: tuş geçmişi gerektirir, tasarım 3.3'ün "durum üstünden tetikle, tuş geçmişi tutma" kararına aykırı.
- Noita tarzı büyü zincirleme/programlama: FFA'da okunabilirlik ve denge çok bozulur.
- 6'dan fazla yeni element: tasarım "en çok 4-5 element, 6-8 tepkime" der; şu an 5 element var, tepkime sayısı 8'e kadar çıkarılabilir, daha fazlası dengesizlik riskidir.

**Genel güvenlik kuralı:** her yeni kontrol (Sersem/Donma) kontrol bağışıklığı penceresine (1 sn) tabi kalmalı; combo bitirici hasarı level farkı kuralı (güç farkı yaratmama) ile uyumlu sayılarla verilmeli.
