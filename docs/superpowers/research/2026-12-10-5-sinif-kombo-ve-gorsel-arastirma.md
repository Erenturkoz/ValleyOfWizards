# Büyücü Arena | Beş sınıf, ortak kombo dili
10 Aralık 2026 · Tasarım ve görsel üretim önerisi

## 1. Özet

- **Su ve Toprak** beşliyi tamamlasın. Su oyuncusu çatışmanın yerini değiştirir ve ateşli geçitleri açar. Toprak oyuncusu rakibin kaçacağı noktayı seçer, yavaş ama ağır vurur.
- Su, mevcut Islak durumunu ve Yağmur Bulutu’nu paylaşır. Toprak için altıncı teknik element gerekir. Beş sınıfın altı element taşımasının nedeni Fırtına’nın hem Şimşek hem Rüzgâr kullanmasıdır.
- 16 büyüyü koruyan beş havuz öneriyorum. Oyuncu aynı anda altı büyü taşır. Misafir büyüler tek başına kombo kurmayı, ortak yüzeyler rakibin hazırlığını kullanmayı sağlar.
- İlk sürümde altı mevcut tepkimeye iki zemin dönüşümü ekleyin. Diğer komboları savurma, çekme, mermi zamanlaması ve mevcut Parçalar etiketiyle üretin.
- Toprak için ilk prototip **Kaya Çekici** olsun. Rakibin dondurduğu hedefi tek ağır taşla parçalamak, yeni sınıfı mevcut savaşa bir büyüyle bağlar.
- Su için ilk prototip **Sığlık → Sazlık Çamuru** olsun. Aynı geçit, rakibin tercihine bağlı olarak yıldırım hazırlığına veya yavaşlatan bir bölgeye dönüşür.
- Karanlık taş döşemede tehlikenin gerçek dış sınırı ve vuruş anı her uzaklıkta görünmeli. Buz dik ve sivri, Su yatay ve yuvarlak okunmalı.
- Sıradan isabet bir vurgu alır. Tepkimede önce hazırlayan şekil kırılır veya söner, ardından bitiren şekil çıkar. Sekiz oyuncuda bile kimin kimi hazırladığı dünya üzerinde takip edilebilir.
- Aşağıdaki süreler ve efekt bütçeleri prototip hedefidir. Mevcut büyülerin savaş değerleri ayrıca belirtilmiştir. Unity’de performans veya denge ölçümü yapılmadı.

### Oyunlardan hangi kararı alıyoruz?

| Oyun ve gözlenen mekanik | Büyücü Arena’ya çıkarım |
|---|---|
| **Magicka** elementleri birleştirir. Kılavuz Kayayı mermi, Yaşamı ışın gibi atış biçimleriyle ilişkilendirir. [Oyun kılavuzu, s. 10–13](https://cdn.akamai.steamstatic.com/steam/apps/42910/manuals/Magicka%20manual%20body%20--%20English.pdf#page=10) | Bir taş ateş kazandığında iri ve köşeli gövdesini korusun. Oyuncu uçuş biçimini şekilden, ek etkisini çatlaklardan okusun. |
| **Spellbreak**’te alev duvarından geçen kaya havada tutuşur. Etkileşim mermi hedefe varmadan görülebilir. [Proletariat’ın gösterimi](https://news.xbox.com/en-us/2020/09/03/master-the-elements-spellbreak-xbox-one/) | Büyü değiştiği noktada kısa bir kor izi çıkar. Hedef oyuncu yaklaşan merminin değiştiğini de görür. |
| **Divinity: Original Sin 2** yağmurla ateşi söndürür, oluşan suyu elektriklendirmeye izin verir. [Oyun kılavuzu, Surfaces](https://dlassets-ssl.xboxlive.com/public/content/6778dff3-8d6c-4615-a8a3-1f1770057d09/GameManual/9e540603-b9bb-44a0-83cd-bb98f1d40b32/nb-NO/index.html) | Sıra tabanlı oyundaki inceleme zamanını burada dış kontur sağlar. Tür değiştiği anda eski zeminin deseni kalkmalı. |
| **Wizard of Legend** hızlı hareketle art arda atışları bağlar. Geliştiriciler dövüş oyunu temposunu örnek verir. [Contingent99](https://wizardoflegend.com/press/wizard_of_legend/index.html) | Hortum ile Meteor bir nişan ve zamanlama kombosu olsun. Rakip kaçarsa ikinci atış boşa gider. |
| **Dota 2**’de Invoker üç bileşenden on büyü üretir. Storm Spirit yıldırım biçiminde konum alır, yüklü saldırıyla devam eder. [Invoker](https://www.dota2.com/datafeed/herodata?hero_id=74&language=english) · [Storm Spirit](https://www.dota2.com/datafeed/herodata?hero_id=17&language=english) | İlkinden az sayıda yeniden kullanılan işaret, ikincisinden hareketin ardından okunur bir takip vuruşu alın. Şimşek Adımı’nın çıkış ve varışını ayrı gösterin. |
| **League of Legends**’ta Lux’ın büyüsü hedefi işaretler, düz saldırı işareti tüketir. Riot isabet alanı, görsel önem sırası ve silueti okunabilirlik ölçütü sayar. [Lux](https://www.leagueoflegends.com/en-us/champions/lux/) · [Riot’un görsel ilkeleri](https://www.leagueoflegends.com/en-us/news/dev/clarity-in-league/) | Donmuş kabuğun parçalanması hem bonusun geldiğini hem de hedefin yeniden hareket edebileceğini anlatmalı. |
| **Battlerite**’ta Shen Rao’nun Dragon Roar darbesi aynı noktaya iki kez iner. İkinci alan daha geniştir ve farklı bir kontrol etkisi taşır. [Stunlock’ın yetenek dökümü](https://blog.stunlock.com/battlerite-arena-patch-1-10/) | İkinci darbenin sınırını ilk anda çizmek, oyuncuya ilk vuruşu yese bile ikinciye cevap verme şansı verir. |
| **Smite**’ta Agni gaz bulutunu yere kurar, başka bir yeteneğiyle patlatarak içindekileri sersemletir. [Noxious Fumes yetenek metni](https://www.smitefire.com/smite/skill/noxious-fumes-88) | Üçüncü şahıs kamerasında alçak bir zemin işareti hazırlığı hatırlatır. Dikey patlamayı yalnız tetikleme anında kullanın. |
| **Noita**’da çevre yanar, donar, erir ve buharlaşır. Oyuncu büyülerini kendisi kurar. [Nolla Games](https://noitagame.com/) | Deneyin sonucunu çevrede gösterin. Bizde su damlalarının kile gömülmesi, yavaşlatan zemini tek bakışta açıklayabilir. |

## 2. Beş sınıfın büyü havuzları

**P** mevcut `Projectile`, **A** mevcut `GroundArea` türüdür. **Atılma**, **Kalkan** ve **Zincir** yeni tür gerektirir. Parantezlerde mevcut büyünün taban **hasarı / bekleme süresi (sn)** var. Üçlü atışta hasar mermi başınadır. **Yeni** işaretli satırlar öneridir. Yeni bir zemin veya mermi davranışı, mevcut atış türüyle bile ek kod gerektirebilir.

### Ateş · geçidi kapat, kaçanı baskıla

Kor kırmızısı **#A33826**, turuncu **#FF782E**, sıcak çekirdek **#FFE4A0**. İleri eğik damla, yükselen sivri diller, kömürleşmiş kenar.

| Büyü | Tür | Karar ve devamı |
|---|---|---|
| Ateş Topu (20 / 0,6) | P | 25 m/sn hızla yakar. Buz takipçisi Buhar Patlaması çıkarabilir. |
| Patlama (30 / 4) | A | 0,6 sn sonra 3 m alanı vurup savurur, Yanan Zemin bırakır. Rüzgârla büyüt. |
| Kıvılcım (10 / 1) | P | 10° yayda üç ateş parçası yakar. Yakında yanma kur, misafir Buz Mızrağı ile bitir. |
| Lav Gölü (15 / 6) | A | 0,8 sn sonra 4 m vurur, merkezde 3 m Yanan Zemin bırakır. Rakibi koridordan çıkarır. |
| Rüzgâr Darbesi (6 / 4, misafir) | A | Yanan Zemini Alev Fırtınası’na çevirir. Rakibin ateş alanında da çalışır. |
| Buz Mızrağı (12 / 0,8, misafir) | P | Yanıyor durumunu tüketerek yakındaki oyuncuları da ıslatır. |
| Meteor (45 / 25, R) | A | 6 m, 1,2 sn uyarı, yanma ve Yanan Zemin. Başka oyuncunun Hortum’una zamanla. |

### Buz · nişanla, sabitle, kır

Gölge **#355A91**, buz mavisi **#91CDFF**, beyaz **#E5FAFF**. Uzun üçgenler, düz yüzeyler, donmada dikey kafes.

| Büyü | Tür | Karar ve devamı |
|---|---|---|
| Buz Mızrağı (12 / 0,8) | P | 30 m/sn mızrak Üşümüş bırakır. Sonraki buz isabeti dondurur. |
| Parçala (10 / 3) | P | 15 m menzilde Donmuş hedefe +25 hasar ve güçlü savurma. Yaklaşmak gerekir. |
| Kar Fırtınası (10 / 6) | A | 5 m alan 0,8 sn sonra üşütür. Dışarı çıkan tek hedefi mızrakla yakala. |
| Buz Saçması (10 / 3) | P | 14° yayda üç parça. Üşümüş hedefte dondurma için geniş isabet açısı verir. |
| Yağmur Bulutu (0 / 5, misafir) | A | Hedefi ıslatır. Misafir Yıldırım’la mesafe koruyarak bitir. |
| Yıldırım (14 / 1, misafir) | P | Islak hedefte +10 ve Sersem. Islak Mızrak dalıyla da kurulabilir. |
| Buzul Çağı (20 / 25, R) | A | 0,8 sn sonra 7 m içinde dondurur. Parçala için tek hedef seç. |

### Fırtına · kalabalığın yerini değiştir

Mor **#895BDB**, elektrik sarısı **#FFDE65**, rüzgâr lilası **#D7CDF5**. Şimşek köşeli ve kesik, rüzgâr uzun açık yay.

| Büyü | Tür | Karar ve devamı |
|---|---|---|
| Yıldırım (14 / 1) | P | 45 m/sn düz atış. Yağmur Bulutu’nun Islak durumunu tüketir. |
| Rüzgâr Darbesi (6 / 4) | A | 0,2 sn sonra 3,5 m alanı iter. Hedefi rakibin alanına sür. |
| Yağmur Bulutu (0 / 5) | A | 0,5 sn sonra 4 m içinde Islak uygular. Elektrik için hazırlık. |
| Hortum (6 / 6) | A | 0,6 sn sonra 4 m içindeki hedefleri merkeze çeker (savurma −9). Gecikmeli vuruşla kesiştir. |
| Statik Yağmur (10 / 7) | A | 1 sn sonra 4 m alanda Sersem uygular. Islak hedefte elektrik tepkimesini açar. |
| Şimşek Adımı (yeni) | Atılma | Kısa düz atılmayla açı değiştir, ardından Yıldırım at. Hasarı takip atışı verir. |
| Zincir Şimşek (yeni) | Zincir | İlk nişan isabetinden en yakın ikinci rakibe bir kez sıçrar. Islak’ı yalnız ilk hedefte tüketir. |
| Kasırga (25 / 25, R) | A | 0,5 sn sonra 6 m alanı savurup ıslatır. Ayrılan rakiplerden birini Yıldırım’la seç. |

### Su · geçit aç, akıntıyla rakibi yeniden konumlandır

Petrol yeşili **#126D69**, turkuaz **#2BC6A5**, köpük **#BEFFE4**. Yatay hilal, yassı halka, yuvarlak damla. FFA’da rakibi kendi kurduğu ateşten çıkarıp başka bir oyuncunun nişanına sürer. Hazır su sesleri ve Islak durumu sınıfın giriş maliyetini azaltır.

| Büyü | Tür | Karar ve devamı |
|---|---|---|
| Su Boncuğu (yeni, sol) | P | Tek damla Islak bırakır. Elektrik kullanan rakip de işareti değerlendirebilir. |
| Ters Akıntı (yeni, sağ) | A | Küçük alanda merkeze tek çekiş. Rakibi Sığlık’a sürükler. |
| Sığlık (yeni) | A | 3 m su birikintisi, 3 sn boyunca yarım saniyede bir Islak uygular. Toprakla çamura dönüşür. |
| Yağmur Bulutu (0 / 5, ortak) | A | Zeminsiz, geniş ıslatma. Yanan Zemin merkezine atılırsa önerilen Söndürme çalışır. |
| Köpük Halkası (yeni) | A | Kısa uyarıdan sonra dışa iter. Arkandaki rakibi yaklaşan Meteor’un içine itebilirsin. |
| Yıldırım (14 / 1, misafir) | P | Su Boncuğu’nu tek başına bitirme seçeneği. |
| Gelgit (yeni, R) | A | Geniş dairede gecikmeli tek dışa itiş ve Islak. Kenarda Sığlık hazırlayan oyuncuya hedef taşır. |

### Toprak · kaçış yolunu oku, ağır vuruşa yatırım yap

Koyu toprak **#67513E**, sarı kil **#D3A65F**, kırık yüzey **#F1D6A2**. Basık çokgenler, küt parçalar, açılan çatlaklar. Altıncı teknik element için ayrılan bütçenin karşılığı, dar geçitlerde konum oyunu ve KayKit taşlarına uyan opak bir mermi siluetidir. Asit/Zehir’in sürekli alan hasarı Ateş’le örtüşür. Karanlık ve Işık daha sonra işaretleme veya savunma ağırlıklı bir kit için değerlendirilebilir.

| Büyü | Tür | Karar ve devamı |
|---|---|---|
| Çakıl (yeni, sol) | P | Hızlı, hafif taş. Önerilen Kor Taşı düğümüyle havada tutuşur. |
| Kaya Çekici (yeni, sağ) | P | Yavaş, kısa menzilli kaya Parçalar etiketi taşır. Donmuş kabuğu tek vuruşta tüketir. |
| Fay Vuruşu (yeni) | A | Dairesel çatlak kapanınca ağır vurur. Sığlık merkezine inerse Sazlık Çamuru oluşturur. |
| Moloz Yağmuru (yeni) | P | Üç hafif taş, dar yay. Hortum’dan çıkan hedefi yakalar. |
| Taş Kabuk (yeni) | Kalkan | İlk doğrudan vuruşu hafifletir, kırılınca biter. Kaya Çekici menziline yaklaşma fırsatı verir. |
| Kar Fırtınası (10 / 6, misafir) | A | Üşütür. Misafir Buz Mızrağıyla dondurup Çekiç’le bitir. |
| Buz Mızrağı (12 / 0,8, misafir) | P | İki isabetle kendi Parçalanma fırsatını kur. |
| Yer Sarsıntısı (yeni, R) | A | Geniş tek gecikmeli darbe dışa savurur. Çamur çıkışına nişanla. |

## 3. Kombo matrisi ve sahiplik

**Satır hazırlayan, sütun bitiren sınıfın ana elementidir.** Fırtına hücresinde tetikleyici açıkça belirtilir. Misafir büyü hangi sınıftan atılırsa atılsın kendi elementini taşır. **•** olağan isabet demektir. İtme ve nişanla kurulan diziler ilave hasar kuralı gerektirmez.

| Hazırlık ↓ / takip → | Ateş | Buz | Fırtına | Su | Toprak |
|---|---|---|---|---|---|
| **Ateş** | Lav çıkışına Ateş Topu | Yanıyor → Buhar Patlaması | Yanan Zemin + Rüzgâr → Alev Fırtınası | Yanan Zemin + su alanı → Söndürme | Çakıl kor üstünden geçerse Kor Taşı (düğüm) |
| **Buz** | Donmuş → Erime | Üşümüş → Dondurma, Donmuş + Parçala → Parçalanma | Rüzgârla rakibi Kar Fırtınası’na it | Ters Akıntı ile kar alanına çek | Donmuş + Kaya Çekici → Parçalanma |
| **Fırtına** | Hortum merkezine Meteor | Hortum merkezine Kar Fırtınası | Kasırga’nın ıslattığı hedef + Şimşek → Elektrik Çarpması | İtilenin çıkışına Sığlık | Çekilen hedefe Fay Vuruşu |
| **Su** | • | • | Islak + Şimşek → Elektrik Çarpması | Ters Akıntı ile Sığlık’a çek | Sığlık + toprak alanı → Sazlık Çamuru |
| **Toprak** | Çamur çıkışına Patlama | Çamur çıkışına Buz Mızrağı | Rüzgâr Darbesi ile çamura it | Köpük Halkası ile çamura it | Çamurda yavaşlayana Kaya Çekici |

**Zemin kuralları.** Yanan Zemin bugün 3 m, Alev Fırtınası 4,5 m yarıçaplıdır. İkisi de 4 sn sürer, 0,5 sn aralıkla sırasıyla 3 ve 6 hasar verir. Önerilen Söndürme, su alanının merkezi Yanan Zemin içindeyse aynı izi Sığlık’a çevirir. Sığlık üzerinde toprak alanı patlarsa Sazlık Çamuru oluşur (3 sn, hareket ×0,8, hasarsız, kilitsiz). Çamur için bağımsız, kısa yenilenen bir yavaşlama gerekir. Alev Fırtınası ve çamur son biçimlerdir. Bir atış bir zemini dönüştürsün. Çakışan uygun zeminlerde en yeni kayıt seçilsin. Dönüşüm gerçekleştiğinde aynı atış oraya ikinci bir zemin bırakmasın.

**Büyü üstüne büyü.** Kor Taşı, Çakıl’ın uçuş parçası Yanan Zemin üzerindeki 1,5 m yüksekliğindeki hacmi ilk kez keserse oluşur. Kaya hızını ve çarpışma boyunu korur, ilk isabette Yanıyor uygular. Sunucu o adımda ilk duvar/hedef temasına kadarki yolu sınar. İstemci onayı mermi kimliğiyle eşler. İkinci pilot, Taş Kabuk ile rakibin mermisinin çarpışmasıdır. Kalkan ilk doğrudan isabette bir kez tüketilir, aynı yaylımın sonraki taşları normal vurur. Yön değiştirme gerektirmez.

**FFA örneği.** A, C’yi dondurur. B’nin Kaya Çekici önce gelirse Parçalanma B’ye yazılır, C’nin buz kafesi söner. A ancak C’ye hasar verdiyse asist alır. Aynı sunucu adımında ikinci çekiç normal vurur. Benzer biçimde B, A’nın lavını rüzgârla büyüttüğünde alanın sahibi B olur. B kendi alanından hasar almaz, A alabilir. Kontrol bağışıklığı 1 sn sürer. Çözümleyici ilk uygun kuralı seçer. Aynı yaylım aynı hedefte ikinci tepkime üretmemeli, alanın düzenli vuruşları yeniden kombo başlatmamalı.

**Ağaç seçimleri.** Seviye 20’de 19 puan, Q/E/F için 3/7/12, ücretsiz R için 15 eşiği korunur. Her aday yalnız bir slota takılır. Aşağıdakiler karşılıklı seçimdir. Değişen slotta bekleme en az 5 sn olur, daha uzun kalan süre korunur.

| Sınıf | Bir dal | Diğer dal |
|---|---|---|
| Ateş | **Saf Alev** doğrudan hasarı artırır, yakmayı kaldırır. | **Köz Taşıyıcı** yakmayı korur, daha yavaş ve geniş mermiyle Buhar kurar. |
| Buz | **Islak Mızrak** suya geçer, elektrik hazırlar. | **İnce Mızrak** buz olarak kalır, dondurma için daha dar ve hızlı atılır. |
| Fırtına | **Geniş Bulut** daha geç, geniş alanda ıslatır. | **Soğuk Yağmur** üşütür, Buz sınıfına hazırlık verir. |
| Su | **Sığ Yatak** daha geniş fakat kısa ömürlü su bırakır. | **Derin Yatak** dar geçitte uzun bir dönüşüm fırsatı bırakır. |
| Toprak | **Kor Taşı** Çakıl’a kor üzerinden yakma verir, taban hasarını düşürür. | **Yoğun Çakıl** ağır ve yavaş gider, doğrudan hasar kazanır. |

## 4. Görsel tasarım ve darbe hissi

**Shuriken üretim tarifi.** Her atışta okunur bir opak, az yüzlü çekirdek kullanın. Parlamayı çekirdeğin arkasında küçük bir toplamsal Kenney sprite’ına, kırıntıları tek seferlik parçacık salımına verin. Duman saydam ve ayak hizasında kalsın. Zemin desenini yüzeye oturan halkalı ağ ve basit URP Unlit shader ile çizin. Dış çizgi sabit, iç çizgi çarpma anına kadar dolsun. Dış çizgi sunucunun çözdüğü yarıçapa, dolum gerçek gecikmeye bağlı olsun. Örneğin Meteor 1.200 ms ve 6 m, ardından kalan yanık iz 3 m. İki sınırı aynı boyda çizmek oyuncuyu yanlış yöne kaçırır.

**Tablo okuması.** Süreler **hazırlık → darbe vurgusu → izin sönmesi** (ms). Mevcut mermilerde hazırlık uçuş sırasındaki görsel işarettir, atış gecikmesi eklemez. Anlık tepkimede hazırlık, tetik öncesi görülen durum veya mermidir. Kalıcı zeminde son sütundaki süre dönüşüm süsünü söndürür, tehlike konturu gerçek süre dolana kadar kalır. **Hafif / orta / güçlü** için başlangıç değerleri sırasıyla **0,12° / 0,3° / 0,5°** kamera dürtüsü (60/90/120 ms) ve **0/25/40 ms** yerel vuruş pozu tutmadır. Yalnızca vuran ve vurulan görür. Girdi, nişan yönü, hareket tahmini ve sunucu saati ilerler. Kamera sarsıntısı kapatılabilir.

| Sınıf için örnek | Çekirdek, parlama, parçacık ve duman | Zemindeki uyarı | ms · şiddet |
|---|---|---|---|
| Ateş / Patlama | Turuncu çekirdek basık küreden yukarı açılır, sarı iç kenar, altı kor, iki is tutamı | Kırık kömür halkası içten turuncuya dolar | 600 → 65 → 350 · orta |
| Buz / Kar Fırtınası | Mavi üç prizma, beyaz yüz parlaması, dört ince kıymık, ayakta tek soğuk buğu | Altı çentikli dairede sivri uçlar içe bakar | 800 → 55 → 280 · hafif |
| Fırtına / Rüzgâr Darbesi | İki lila şerit açılır, yay uçlarında mor ışık, üç çizgi parçacığı, kısa zemin tozu | Merkezden dışa bakan oklar, Hortum’da içe döner | 200 → 45 → 200 · orta |
| Su / Köpük Halkası | Yeşil hilal yassılaşır, açık köpük kenarı, altı iri damla, dumansız | İçi boş çemberin üstünde dışa kayan iki dalga | 450 → 70 → 250 · hafif |
| Toprak / Fay Vuruşu | Üç küt kil levhası bir karış kalkar, kum sarısı kırık yüz, beş taş, iki alçak toz | Çentikli çokgenin içinde çatlaklar merkeze yürür | 650 → 75 → 380 · güçlü |

### İlk on kombo için efekt reçeteleri

Her satırda renkler sınıf paletlerinden gelir. Normal vuruşta kısa temas parlaması ve tek ses vardır. Tepkimede ilk elementin sesi kesilir, ikinci ses darbe karesinde girer. Konum kombolarında ikinci vuruşun normal oyun etkisi korunur.

| Kombo | Sanatçı için katmanlar ve uyarı | ms · şiddet |
|---|---|---|
| **1. İki Buz Mızrağı → Kaya Çekici** | Dik mavi kafeste üç beyaz çatlak, ayakta üçgen işaret. Taş temasında kabuk dışa açılır, altın tozun içinden dört buz levhası uçar. | 120 uçuş → 55 → 300 · güçlü |
| **2. Sığlık → Fay Vuruşu** | Yeşil su halkasında sarı faylar yaklaşır. Basık kil plakaları suyu böler, üç damla ve bir toz tutamı sıçrar. Çamurun mat taralı kenarı kalır. | 650 → 70 → 350 · orta |
| **3. Lav Gölü → Yağmur Bulutu** | Yağmurun kesik halkası kor izini çevreler. Korlar merkezden söner, iki açık buhar kıvrımı çıkar. Su halkası netleşir. | 500 → 80 → 300 · sarsıntı ve tutma yok |
| **4. Su Boncuğu → Yıldırım** | Hedefin ayağındaki iki yeşil dalga büzülür. Sarı zikzak damlaya bağlanır, üç mor kıvılcım çıkar. Duman yok. Tek hedef olduğu için alan çemberi çizilmez. | 80 uçuş → 40 → 180 · orta |
| **5. Patlama → Rüzgâr Darbesi** | Yanık kenarın dışında yeni 4,5 m sınırı görünür. İki lila şerit koru yana yatırır, turuncu spiral ve üç kıvılcım büyüyen izi izler. İs aşağıda kalır. | 200 → 70 → 420 · orta (isabette) |
| **6. Kıvılcım → Buz Mızrağı** | Hedefteki turuncu diller mızrakla kapanır. Temasta alçak beyaz halka 3 m’ye vurur, dört damla ve iki buğu şeridi dağılır. Bu ani alanın ön işareti hedefin yanmasıdır. | 100 uçuş → 65 → 260 · orta |
| **7. Buzul Çağı → Ateş Topu** | Ayaktaki kafesin altı turuncu parlar. Mermi değince buz aşağı çöker, üç damla seker, kısa buğu kalkar. Yerdeki Islak simgesi sonraki fırsatı gösterir. | 100 uçuş → 60 → 260 · orta |
| **8. Lav Gölü → Çakıl** | Taş kor hacmini kesince alt yüzünde turuncu damar yanar, arkasında iki kor kalır. Uçuşta duman yok. Alıcıya doğru giden taşın silueti ve yerdeki yanık konturu korunur. | 60 geçiş → 45 → 180 (temas izi) · hafif |
| **9. Hortum → Meteor** | 6 m kömür halkası önce açılır, 4 m lila iç oklar sonra gelir. Çekiş şeridi biterken merkezde sıcak taş parlar. Dört kor ve iki is tutamı kalkar. | 1.200 toplam, ilk 600 içinde çekişi başlat → 80 → 400 · güçlü |
| **10. Sığlık → Ters Akıntı → Zincir Şimşek** | Su hilali birikintiye doğru kapanır. Islak simgesi görünce ilk isabet sarı bir dirsek çizer. İkinci hedefe tek ince mor dal, iki kıvılcım gider. Birikintinin tamamı parlamaz. | 100 uçuş → 45 → 180 · orta ilk, hafif ikinci |

**Sekiz kişilik sahne.** Kendi güvenli zemininin kenarını düz, zarar verebilen rakip zeminini dışa dişli çizin. Sahip değiştiği anda desen değişsin. Durumu hedefin ayak ve omuz hizasında küçük biçimlerle gösterin. Uzakta her büyünün çekirdeği, hareket yönü ve tehlike sınırı kalır. Önce dumanı, sonra seyrek kıvılcımları azaltın. Aynı karede kamera dürtülerinin en güçlüsünü oynatın. Süreli hasar vuruşlarında sarsıntı kullanmayın. Daha az efekt ayarında da tehlike uyarıları tam kalmalı.

**Kabul denemesi.** Zindan girişine sekiz büyücü yerleştirip iki Meteor, bir Sığlık ve çakışan bir Alev Fırtınası kaydedin. Sessiz ve gri tonlu tekrarda beş izleyiciden en az dördü ilk darbeden önce güvenli çıkışı, dönüşümden hemen sonra tehlikeli zemini gösterebilmeli. Sonra düşük efekt ayarında aynı denemeyi tekrarlayın. Başarısızlıkta önce zeminin sınırını, zamanlamayı ve silueti düzeltin.

## 5. Önerilen kapsam

Sıra oynanış getirisi / üretim maliyetine göredir. **S** mevcut tür ve veriyle, **M** sınırlı yeni davranışla, **L** yeni simülasyon veya tahmin çalışmasıyla çıkar. Ağ riski ayrıca verilmiştir.

| Öncelik | İlk oynanabilir teslim | Maliyet / ağ riski | Getiri ve teknik sınır |
|---|---|---|---|
| 1 | Parçalanma + Kaya Çekici | S / düşük | Yeni Toprak elementi ve mevcut Parçalar etiketi tek belirgin bitiriş üretir. |
| 2 | Su Boncuğu + Yıldırım | S / düşük | Bir mermiyle Su’nun temel döngüsü denenir. Islak ve Sersem hazır. |
| 3 | Beş siluet, gerçek alan sınırları, onaylı darbe | M / düşük | Her sınıfa yarar. Tahmini atışla sunucudan dönen isabette ses/efekt iki kez çalmamalı. |
| 4 | Ters Akıntı, Köpük Halkası, Gelgit | S / düşük | Mevcut alan ve işaretli savurma değerleriyle Su’ya konum oyunu ve R verir. |
| 5 | Çakıl, Moloz Yağmuru, Fay Vuruşu, Yer Sarsıntısı | S / düşük | Toprak’ın iki temel atışı, alan seçimi ve R’si tamamlanır. Saçma yaylımının hedef başına tepkime sınırını koru. |
| 6 | Sığlık ve Söndürme | M / orta | İlk kalıcı su izi ve rakip alanı temizleme. Aynı adımda dönüşüm ve yeni zemin üretimini tek sonuçta birleştir. |
| 7 | Sazlık Çamuru | M / orta | Su ve Toprak aynı geçit için yarışır. Yeni yavaşlamanın süresini sunucu uygular, çıkışta hareket tahminiyle eşleştirir. |
| 8 | İki yeni sınıfın seçimi, ağaçları ve HUD’u | M / orta | Beş sınıfı gerçek maçta seçilebilir kılar. Misafir adaylarıyla Q/E/F’yi doldur. Sınıf kimlikleri ve değişen slotların beklemesi sunucuda doğrulanır. |
| 9 | Kor Taşı dalı ve uçuşta dönüşüm | M / orta | İlk büyü-büyü prototipi. Hacim kesişimi duvarın arkasından güç vermemeli. |
| 10 | Tek sıçramalı Zincir Şimşek | M / orta | Sekiz kişilik FFA’ya kalabalık hedef seçimi ekler. Menzil, görüş hattı ve eşit mesafede sabit oyuncu kimliğiyle seçimi sunucu çözer. |

**Sonraya bırakılacaklar.** Şimşek Adımı (L / yüksek) dar koridorda varış ve tahmin düzeltmesi, Taş Kabuk (M / orta) eşzamanlı isabet sırası doğrulandıktan sonra gelsin. Oyuncuyu fiziksel olarak durduran duvarlar, yansıyan mermiler, sürekli ışın, çağrılan yardımcı, piksel düzeyinde sıvı ve zincirleme sersemletme bu paketin dışında. Böylece ilk oynanabilir sürümde on kombo için yalnız iki yeni zemin tepkimesi ve bir uçuş dönüşümü gerekir.

**Proje dayanakları.** [Ana tasarım](../specs/2026-11-29-buyucu-arena-design.md) · [Ağaç ve HUD](../specs/2026-12-07-07-skill-agaci-ve-hud-design.md) · [9 Aralık çalışması](2026-12-09-buyu-ve-combo-arastirmasi.md) · [16 büyünün taban değerleri](../../../Assets/_Project/Scripts/Editor/SpellAssetBuilder.cs) · [Mermi ve alan simülasyonu](../../../Assets/_Project/Scripts/Runtime/Spells/SpellWorld.cs) · [Tepkime seçimi](../../../Assets/_Project/Scripts/Runtime/Elements/ReactionResolver.cs) · [Zemin süresi ve sahipliği](../../../Assets/_Project/Scripts/Runtime/Elements/ZoneSet.cs)
