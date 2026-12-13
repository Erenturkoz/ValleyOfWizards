# Tasarım: Akıcı hareket, denge, enerji ve iksirler, sınıf dash'leri, dallanan ağaç

Tarih: 2026-12-13. Durum: geliştiricinin onayını bekliyor. `[Claude]` işaretli satırlar Claude'un kararıdır ve değiştirilebilir. Bütün sayılar ilk oyun testine kadar başlangıç değeridir.

## 1. Amaç

Su ve Toprak testinden sonra geliştirici şunları istedi:

- Karakterler can yenileyen büyü kullanmasın. İtme, çekme, dondurma ve sersemletme **kalsın ama dengeli** olsun.
- Her oyuncunun enerjisi olsun; haritada can ve enerji iksirleri bulunsun (modeller Dungeon Pack'ten).
- Etrafta az XP veren kutular olsun.
- Karakter hareketi ve dönüşü akıcı olsun.
- Her sınıf kendine özgü dash atsın.
- Yetenek ağacı Path of Exile tarzında dallansın.

**Hedef olmayanlar:** Yeni büyü, yeni sınıf, kalkan, yeni element tepkimesi, maçlar arası kalıcı gelişim.

**Kaçınılacaklar:** Oyuncunun uzun süre kontrolünü kaybetmesi; enerji bitince yapacak bir şeyi kalmaması; kutu toplamanın dövüşmekten kârlı olması; kararların istemcide verilmesi.

## 2. Sıra

Dört ayrı plan. Her biri tek başına oynanabilir ve test edilebilir biter; her planın sonunda oyun testi yapılır.

| Plan | İçerik |
|---|---|
| 12 | Akıcı hareket ve kontrol etkilerinin dengesi |
| 13 | Enerji, iksirler, kutular |
| 14 | Sınıfa özel dash'ler |
| 15 | Dallanan yetenek ağacı |

## 3. Plan 12: Akıcı hareket ve denge

### 3.1 Hareket

Bugün karakter her yön değişiminde o yöne anında dönüyor ve tam hıza anında çıkıyor (`NetworkPlayerMotor.Simulate`).

- Dönüş saniyede 720° ile sınırlanır (arkaya tam dönüş 0,25 sn).
- Yerde tam hıza 0,10 sn'de çıkılır, 0,08 sn'de durulur. En yüksek hız 6 m/sn olarak kalır.
- Dash yönü gecikmesizdir: basıldığı an istenen yöne gider.
- Büyü atarken karakter nişan yönüne döner ve 0,4 sn o yöne bakar. Yürüyüş yönü değişmez.
- Merminin çıkış noktası karakterin baktığı yöne değil, nişan yönüne göre hesaplanır. Böylece dönüş bitmeden atılan büyü arkadan çıkmaz.

### 3.2 Kontrol etkileri

Savurma mesafesi = hız² / 24.

| Kural | Bugün | Yeni |
|---|---|---|
| Donma / Dondurma tepkimesi / Buzul Çağı | 1,5 sn | 1,2 sn |
| Sersemleme | 1 sn | 0,8 sn |
| Kontrol kaybından sonra bağışıklık | 1 sn | 3 sn |
| Aynı anda gelen savurmalar | Toplanır | Yalnız en güçlüsü uygulanır |
| Güçlü savurma (≥ 8) sonrası 1,5 sn | Etkisiz | Sonraki savurma ve çekmeler yarı güçte |

| Savurma gücü | Bugün | Yeni |
|---|---|---|
| Kasırga, Gelgit | 16 (10,7 m) | 13 (7,0 m) |
| Yer Sarsıntısı | 14 | 12 |
| Parçalanma tepkimesi | 14 | 11 |
| Köpük Halkası | 13 | 10 |
| Rüzgâr Darbesi | 12 | 10 |

- Diğer savurmalar ve Yavaşlama (%30) aynı kalır.
- Ağaç bonuslarıyla birlikte savurma gücü 13'ü geçemez. `[Claude]`
- Savrulurken dash atılabilir ve kalan savrulmayı bitirir. Donmuş ya da sersemken dash atılamaz. `[Claude]`
- Yağmur Bulutu ve Sığlık ilk isabette 6 hasar verir; Sığlık birikintisi hasarsız kalır. `[Claude]`
- Hiçbir büyü ya da ağaç düğümü can yenilemez. Can yalnız can iksirinden ve yeniden doğunca dolar. Bunu bir test korur.

## 4. Plan 13: Enerji, iksirler, kutular

### 4.1 Enerji

- En fazla 100; saniyede 10 dolar; doğunca tam dolar.
- Büyü anında harcanır. Yetmiyorsa büyü atılmaz, bekleme süresi başlamaz.

| Büyü | Enerji |
|---|---|
| Sol tık büyüleri | 6 |
| Diğer normal büyüler | 20 |
| Ulti | 45 |

- Sol tık enerjiyi yaklaşık sabit tutar; enerjiyi asıl art arda atılan güçlü büyüler bitirir.
- Dash enerji harcamaz. `[Claude]`
- Kararı sunucu verir. İstemci kendi enerjisini bekleme süreleriyle aynı yoldan tahmin eder. Rakipler enerjini görmez.
- HUD'da can barının altında mavi enerji barı bulunur. Enerjisi yetmeyen büyünün ikonu soluk mavi olur; basılırsa kısa bir "boş" sesi çıkar.

### 4.2 İksirler

| İksir | Etki | Nokta | Yeniden gelme |
|---|---|---|---|
| Can (kırmızı) | 40 can | 4 | 25 sn |
| Enerji (mavi) | 50 enerji | 5 | 15 sn |

- Can iksirleri merkeze yakın ve açıkta, enerji iksirleri daha dışarıda durur. Bir enerji iksiri merkezdedir. `[Claude]`
- Üstünden geçince alınır; barı dolu olan alamaz. Aynı anda iki kişi değerse ilkini sunucu seçer.
- İksir döner ve hafifçe yükselip alçalır, altında renkli ışık olur, uzaktan belli olur. Alınca kısa efekt ve ses çıkar.
- Modeller Dungeon Pack 1.1'in şişeleridir (CC0). Pakette kırmızı ve mavi yok; renkler kopya malzemeyle verilir.

### 4.3 Kırılan kutular

- Arenada kasa ve fıçılardan 12 tane bulunur. Hareket eden oyuncuyu ve mermileri durdurur; duvar ve sütun diplerine konur, geçişleri kapatmaz.
- Herhangi bir büyü isabeti kırar. Kıran oyuncu **5 XP** alır (öldürme 60 XP). Geride kalma çarpanı uygulanmaz.
- %20 olasılıkla yarı etkili bir iksir düşürür (20 can ya da 25 enerji); almazsan 10 sn sonra kaybolur.
- 60 sn sonra, üstünde oyuncu yoksa geri gelir.
- 12 kutunun hepsini tek kişi toplasa bile saniyede 1 XP eder; bu, herkesin zaten aldığı pasif XP kadardır.

## 5. Plan 14: Sınıf dash'leri

| Sınıf | Hareket | Süre | Bekleme | Özellik |
|---|---|---|---|---|
| Ateş | 5 m | 0,20 sn | 2,0 sn | 1,5 sn kalan ateş izi; içindekini yakar |
| Buz | 7,5 m | 0,40 sn | 2,2 sn | Uzun kayış; kayarken yön hafifçe değiştirilebilir |
| Fırtına | 4,5 m | Anında | 2,4 sn | Işınlanma; duvardan geçmez, önünde durur |
| Su | 3,5 m | 0,20 sn | Hak başına 2,4 sn | Art arda iki hak |
| Toprak | 3,5 m | 0,25 sn | 2,5 sn | Bitişte 2,5 m içine 12 hasar ve hafif (5) savurma |

- Hiçbir dash hasar almayı engellemez; kaçış hareketin kendisidir.
- Ateş izi sahibini yakmaz ve sürekli hasar kuralı gereği XP vermez. Toprak darbesi normal isabet gibi XP verir.
- Havada bir dash kuralı sürer; Su'nun ikinci hakkı havada kullanılamaz.
- Hareketi istemci tahmin eder, sunucu doğrular. İz ve darbeye yalnız sunucu karar verir. Dash verisi sınıf başına tek bir ayar dosyasındadır.
- Her dash'in kendi efekti, sesi ve animasyonu olur. HUD'daki dash göstergesi sınıfın beklemesini, Su için iki hakkı gösterir.

## 6. Plan 15: Dallanan yetenek ağacı

### 6.1 Yapı

- Her sınıfta 48 düğümlü bir ağaç: merkezden çıkan üç dal, dal başına 16 düğüm.

| Düğüm | Dal başına | Örnek |
|---|---|---|
| Küçük | 10 | +4 can, +%2 hasar, +5 enerji, +%3 enerji dolumu |
| Büyük | 4 | Tek bir büyüyü değiştirir: fazladan mermi, geniş alan |
| Ana yetenek | 2 | Oynanışı değiştirir, bir bedeli vardır |

- Üç dalın ortak teması: **Yıkım** (hasar), **Akış** (enerji, hız, dash), **Element** (kombolar ve kontrol). Düğümlerin içeriği ve dalların adları sınıfa göre değişir.
- Dallar yol ortasında çatallanır; komşu dallar arasında birer köprü vardır.
- Bir düğüm, merkeze ya da alınmış bir düğüme bağlıysa alınabilir.
- Level 20'de 19 puan olur, yani ağacın yaklaşık %40'ı. Bir ana yeteneğe en az 7 puanla ulaşılır; en fazla iki tane alınabilir.

Örnek ana yetenekler:

- **Ateş:** Ateş Topu iki mermi atar, her biri %35 az hasar verir.
- **Su:** Dash üç hakka çıkar, en fazla can 20 azalır.
- **Toprak:** Verdiğin savurma %30 azalır, hasarın %12 artar.

### 6.2 Büyü seçimi

Bugün Q, E, F büyüleri ağaçta puan harcıyor. Yeni ağaçta merkezdeki üç yuvadan **puansız** seçilir; level 3, 7 ve 12'de açılır. Seçmeyen oyuncuya ilk seçenek verilir. Böylece hangi dala gidilirse gidilsin kimse büyüsüz kalmaz. `[Claude]`

### 6.3 Kurallar

- Puan maç içinde geri alınabilir; ama geri alınca merkezden kopan düğüm kalacaksa izin verilmez. Değişiklikten etkilenen büyülerin 5 sn kilidi sürer.
- Toplam sınır: ağaçtan hasar en fazla +%25, can +40, bekleme süresi −%20, en fazla enerji +40.
- Her değişikliği sunucu doğrular. 48 düğüm ve üç büyü seçimi bugünkü ağ verisine (iki 64 bit alan) sığar.

### 6.4 Ekran

- K tuşu tam ekran ağacı açar. Fareyle sürüklenir, tekerlekle yaklaşılır; açılışta bütün ağaç görünür.
- Alınmış, alınabilir ve kapalı düğümler renk **ve** biçimle ayrılır; alınmış yol ışıklı çizgiyle gösterilir.
- Üstüne gelince ad, etki ve bedel çıkar. Uzak bir düğümün üstünde oraya giden en kısa yol ve puanı gösterilir.
- Oyun arkada sürer. Düğüm tek tıkla alınır, sağ tıkla bırakılır.

## 7. Değerlendirilen yaklaşımlar

**Hareketi yumuşatma**
1. **Simülasyonda yumuşatma (seçildi):** Herkes aynı dönüşü görür ve nişanla uyuşur; tahmin koduna dokunur.
2. Yalnız görsel modeli yumuşatma: kolay, ama model ile gerçek yön ayrışır ve ani hızlanma hissi kalır.

**Kontrol etkileri**
1. Tamamen kaldırma: en sade, ama geliştirici istemedi; Su ve Fırtına kimliğini kaybeder.
2. **Süre, güç ve tekrar sınırı (seçildi):** Etkiler kalır, zincirleme kilitlenme önlenir.

**Ağaç**
1. **Sınıf başına 48 düğüm (seçildi):** Dallanma hissi verir, dengelenebilir, ağ verisi değişmez.
2. Bütün sınıflara ortak dev ağaç: Path of Exile'a daha yakın, ama 19 puanla çoğu boş kalır ve maç içinde okunamaz.
3. Mevcut sütunlara yan dal ekleme: en ucuzu, ama istenen hissi vermez.

Geliştirici yönleri ve sırayı konuşmada gördü ve kontrol etkileri için "kalsın ama dengeli" dedi. Hareket ve ağaçtaki seçimler Claude'un önerisidir ve bu belgeyle onaya sunulur.

## 8. Doğrulama

- Kurallar sade C# olarak yazılır ve EditMode testleriyle korunur: dönüş ve hızlanma, savurma sınırı, bağışıklık, enerji, iksir ve kutu zamanlayıcıları, dash hakları, ağacın bağlılığı ve sınırları.
- Her ağaç için: 48 düğüm, hepsine ulaşılabilir, ana yetenek en az 7 puan uzakta.
- Ağ kodu (tahmin, sunucu doğrulaması) kıdemli iş sayılır; `CLAUDE.md` yönlendirmesine uyulur ve her görevden sonra inceleme yapılır.
- Her planın sonunda oyun testi: önce tek başına, sonra iki bilgisayarla gecikme altında.

## 9. Yapanlara bırakılanlar

İksir ve kutuların tam konumu, efekt ve seslerin ayrıntısı, düğümlerin tam listesi ve adları (Plan 15 yazılırken tablo hâlinde çıkarılır), ağacın ekran yerleşimi.
