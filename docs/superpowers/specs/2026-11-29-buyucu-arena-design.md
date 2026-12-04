# Büyücü Arena — Tasarım Dokümanı

*Tarih: 2026-11-29 · Çalışma adı: "Büyücü Arena" (isim henüz belirlenmedi)*

## 1. Amaç ve neden

Online, 3D, üçüncü şahıs kameralı bir **herkes herkese karşı (FFA) büyücü arena** oyunu. Oyuncular lobilere girer, class'larına özgü büyülerle savaşır ve son ayakta kalan kazanır.

- **Neden:** Eğlenmek ve geliştiricinin CV'sine/portfolyosuna koyup kendini gösterebileceği bir proje çıkarmak. Önce arkadaşlarla oynanacak, uzun vadede Steam'de yayınlanacak. Bütçe ve son tarih yok.
- **Portfolyo etkisi:** Kod okunabilir ve iyi yapılandırılmış olmalı, çünkü işverenlerin bakacağı bir şey. Repo açık (public) olabilecek şekilde tutulur: README, mimari açıklaması ve kısa oynanış videosu/GIF. Sunucu otoriteli ağ kodu ve veri odaklı büyü sistemi, projenin öne çıkan teknik başarıları olarak sunulur.
- **Oyunun özü:** Büyüler *gerçek bir darbe gibi hissettirmeli*. Güzel efektler, güçlü vuruş hissi ve kombinasyonlarla derinleşen, beceri isteyen bir savaş.
- **Geliştirici:** Şimdilik tek kişi (ileride +1 olabilir, şu an hesaba katılmıyor). Unity'yi daha önce kullanmış ama arayüzü hatırlamıyor. Claude adım adım yönlendirecek ve kodun büyük kısmını birlikte yazacaklar.

## 2. Hedefler, kapsam dışı olanlar, istenmeyenler

**Hedefler**
- Nişan alınan ve kaçılabilen büyülerle, beceriye dayalı savaş.
- Güçlü vuruş hissi: efekt + hit-stop + ekran sarsıntısı + geri savrulma + ses.
- Class kimliği güçlü: her class'ın kendi elementi, büyüleri ve komboları var.
- Element tepkimeleri, oyuncular arasında da çalışan kaotik ve eğlenceli anlar yaratır.
- Mimari baştan Steam yayınına uygun kurulur. 1. aşamadan 2. aşamaya geçerken oyun baştan yazılmaz.

**Kapsam dışı (şimdilik)**
- Takım modları, PvE, açık dünya, hikâye.
- 1. aşamada eşleştirme sistemi, hesap sistemi ve dedicated sunucular.

**İstenmeyenler (teknik olarak çalışsa bile başarısızlık sayılır)**
- Level ya da hesap ilerlemesinin **güç farkı** yaratması. Yeni oyuncunun "hiç şansım yok" hissetmesi.
- Büyülerin "boş" hissettirmesi: vuruş anında geri bildirimin olmaması.
- Dengelenemeyecek kadar çok element ya da tepkime eklemek.
- İsabet ve hasar kararlarının istemcide verilmesi. Bu hem hileye açık olur hem de Steam aşamasında yeniden yazım gerektirir.

## 3. Oyun tasarımı (kararlaştırılanlar)

### 3.1 Maç yapısı
- FFA. Lobi boyutu sabit değil. Hızlı maçta **6–10 oyuncu**, özel lobide oda sahibi belirler.
- Her oyuncunun **can barı** ve **3 hakkı** (stok) var. Can biterse bir hak gider.
- Ölen oyuncu **birkaç saniye sonra** haritada başka bir noktada yeniden doğar.
- 3 hakkı biten oyuncu **izleyici** olur.
- Haklarını en son kaybetmeyen kazanır.
- *[Claude'un kararı]* **Süre biterse:** en çok hakkı kalan kazanır. Eşitlikte en çok kill alan kazanır. Yine eşitlikte, eşit kalanlar arasında 1 canlık ani ölüm turu oynanır.

### 3.2 Savaş
- Büyüler **kameranın baktığı yere atılır** (skillshot). Mermi, alan ya da ışın olabilir.
- Oyuncuların **kaçış hareketi** (dodge/dash) var. Büyüler kaçılabilir.
- Her **class'ın** kendine özgü büyüleri, her büyünün kendi hasarı var.
- **Vuruş hissi:** her isabette efekt + kısa hit-stop + ekran sarsıntısı + geri savrulma + ses. Güçlü büyülerde ve kombo bitirişlerinde daha belirgin.

### 3.3 Kombinasyonlar
İki katmanlı sistem:

1. **Class içi kombo:** Bir class kendi büyülerini doğru sırayla bağlarsa bonus alır. Örnek: Buz büyücüsü önce dondurur, sonra parçalama büyüsü atar; ekstra hasar ve fırlatma olur.
   - *[Claude'un kararı]* Kombo, basılan tuşların sırasına göre değil, **hedefin durumuna** göre tetiklenir. "Parçala" büyüsü donmuş bir hedefe çarparsa kombo olur. Böylece sıra doğal olarak korunur, ağ tarafında tuş geçmişi tutmak gerekmez, ve sistem element tepkimeleriyle aynı altyapıyı kullanır (tepkimenin aynı elementli hali).
2. **Element tepkimeleri:** Büyüler düşmanda ya da zeminde **durum** bırakır (yanıyor, donmuş, ıslak, elektrikli…). Bir durumun üstüne başka bir elementten büyü gelirse **tepkime** olur. Örnekler: ıslak + elektrik = sersemleme; yanan alan + rüzgâr = alev fırtınası.
   - Tepkimeler **oyuncular arasında da** çalışır: A'nın ıslattığı düşmana B elektrik atabilir.
   - Dengelenebilir kalması için az ve net tutulur: başlangıçta en fazla 4–5 element ve 6–8 tepkime. Durumlar ve tepkimeler oyunda görsel olarak açıkça belli olur.
   - *[Claude'un kararı]* Her durum ve zemin alanı onu **kimin bıraktığını** kaydeder. Tepkimenin XP'si ve hasarı onu **tetikleyene** yazılır. Durumu bırakan oyuncu da hedefe hasar vermişse asist alır.
   - *[Claude'un kararı]* Oyuncu kendi büyülerinden ve kendi tetiklediği tepkimelerden hasar almaz. Başkasının tepkimesinden alır.

### 3.2.1 Vuruş hissi ve ağ *[Claude'un kararı]*
- **Hit-stop ve ekran sarsıntısı sadece görseldir.** Yalnızca vuran ve vurulan oyuncunun ekranında, yerel olarak oynatılır. Sunucuda zaman durmaz.
- **Geri savrulma gerçektir.** Sunucu hesaplar, hedefin konumunu değiştirir ve tahmin sistemiyle eşitlenir. Güçlü büyülerde ve kombo bitirişlerinde kısa bir sersemleme de gerçek oyun etkisidir.

### 3.4 İlerleme
- **Maç içi level:** Herkes maça level 1'de başlar. Hasar, kill ve tepkime yaptıkça XP kazanır. Her levelde class'ının skill ağacından bir seçim yapar (yeni büyü, güçlendirme ya da kombo bonusu). Maç sonunda sıfırlanır.
  - Ölünce level ve skill seçimleri **korunur**.
  - **Yakalama bonusu:** Ortalamanın gerisindeki oyuncular daha fazla XP kazanır.
  - **Ödül avı:** Kendinden yüksek leveldeki birini öldürmek ekstra XP verir. Önde olan oyuncu hedef haline gelir.
- **Maç içi level kararları (2026-12-04, Plan 4).** Ayrıntılı sayılar Plan 4'ün Global Kısıtlar bölümündedir.
  - **Amaç:** Level, oyuncuya güç kadar tempo da hissettirir. İki level 10 oyuncu eşittir ve aralarındaki maçı dodge ve isabet belirler.
  - **Level sınırı:** En yüksek level 10'dur.
  - **Evreler:**
    - **Level 1–2, ısınma:** Hasar düşüktür.
    - **Level 3:** Hasar açılır.
    - **Level 8:** Tempo sıçrar; bekleme süreleri kısalır, mermiler hızlanır.
    - **Level 10:** Her kit dördüncü slotta (R) bir son büyü kazanır.
    - Can da levelle birlikte biraz artar, böylece ölüm her levelde zor kalır.
  - **Level farkı:** Level başına üstünlük küçüktür. İki level fark "zorlanır ama durur" demektir.
  - **Taban level:** Bir oyuncunun sayıları (hasar, can, tempo), maçtaki en yüksek levelin 2 altından aşağı düşmez. Seçimler ise oyuncunun gerçek leveline bağlı kalır.
  - **Seçimler:** Level 2, 4, 5, 6, 7 ve 9'da iki seçenekten biri seçilir. Seçenekler bir büyüyü güçlendirmez, ona farklı bir tarz verir; boş slotlu kitlerde seçim yeni bir büyü de olabilir. Seçimler her kit için ayrı saklanır.
  - **Pasif XP:** Hiç savaşmayan oyuncu da yavaşça XP kazanır, böylece kimse ısınma evresinde takılı kalmaz.
- **Hesap leveli (kalıcı):** Oynadıkça artar. **Güç vermez, seçenek açar:** yeni class'lar, ağaçta alternatif dallar, kozmetikler ve büyü efekti renkleri.

### 3.5 Lobiler ve eşleştirme
- **Özel lobiler:** Oda kurulur, kod ya da Steam daveti ile katılınır. Oda sahibi oyuncu sayısını, hak sayısını (1–5), haritayı ve süreyi seçer. Özel maçlar beceri puanını etkilemez.
- **Hızlı maç (2. aşama):** **Görünmez beceri puanına** göre eşleşme. Level sınırı yok. İlk maçlarda **çaylak koruması** (yeniler birbirleriyle eşleşir). Bekleyen oyuncu sayısına göre lobi boyutu ve harita küçülebilir.

## 4. Yaklaşımlar (değerlendirilenler)

| Yaklaşım | Artısı | Eksisi |
|---|---|---|
| **Unity + Steam ağı (seçilen)** | C#, kodun neredeyse tamamı metin; Claude ile birlikte çalışmaya en uygun. Hazır online kütüphaneleri, Steam entegrasyonu ve bol büyü efekti paketi var. | Görsel kalite Unreal kadar hazır gelmiyor, emek istiyor. |
| Unreal Engine 5 | En iyi görseller. Yerleşik replikasyon ve yetenek sistemi (GAS). | Blueprint'ler ikili dosya, Claude düzenleyemez. Tek kişi için daha yavaş. Dedicated server için motoru kaynaktan derlemek gerekiyor. |
| Godot 4 | Ücretsiz, hafif, tamamen metin tabanlı. | 3D efekt ve online araçları daha zayıf. "Darbe hissi" hedefi için en çok emeği bu ister. |

Geliştiricinin aklında başta Unreal vardı. Tek kişi olması ve Claude ile kod yazacak olması nedeniyle **Unity seçildi**.

## 5. Teknik yön

### 5.1 Kararlaştırılanlar
- **Motor:** Unity.
- **Ağ mimarisi:** **Sunucu otoriteli.** İsabet, hasar, durumlar, tepkimeler, can ve hak sayısı yalnızca sunucuda hesaplanır. İstemci sadece girdi gönderir ve sonucu gösterir.
- **Aşamalı yol:**
  1. **Arkadaş sürümü:** Bir oyuncu hem oynar hem sunucu olur (host). Bağlantı Steam relay ağı üzerinden ve ücretsiz. Özel lobi ve Steam daveti ile katılım.
  2. **Steam yayını:** Aynı sunucu kodu bağımsız bir sunucu (dedicated server) olarak derlenip kiralık sunucularda çalışır. Hızlı maç, beceri puanı ve hesap leveli bu aşamada eklenir.

### 5.2 Claude'un önerdiği teknik kararlar (düzeltilebilir)
- **Unity sürümü:** Güncel Unity 6 LTS, **URP** (Universal Render Pipeline). Efektler için VFX Graph ve Particle System.
- **Ağ kütüphanesi:** **Fish-Networking.** Ücretsiz. Hızlı tempolu nişan-kaçış oyunu için gerekli olan istemci tahmini (client-side prediction) yerleşik geliyor. Steam transport'u var (FishySteamworks). Host ve dedicated server aynı kodla çalışıyor.
- **Steam:** Steamworks.NET. Geliştirme sırasında Valve'ın test uygulaması (App ID 480) kullanılır. Gerçek App ID (Steam Direct, ~100$) yayına yaklaşınca alınır.
- **Büyü verisi:** Büyüler, class'lar, durumlar ve tepkimeler **ScriptableObject** veri dosyaları olarak tanımlanır. Hasar ve süre gibi değerler kod değiştirmeden ayarlanabilir; dengeleme kolaylaşır.
- **Mermi ve isabet:** Sunucu mermiyi simüle eder ve isabete karar verir. İstemci kendi attığı mermiyi anında tahmini olarak gösterir (gecikme hissedilmesin diye), sonra sunucunun sonucuyla eşitler.
- **Sürüm kontrolü:** Git (+ büyük dosyalar için Git LFS).
- **Görsel kaynaklar — ücretsiz ya da ucuz:**
  - **Sanat yönü:** Stilize, low-poly görünüm. Ücretsiz paketler bu tarzda birbiriyle uyumlu ve tek kişinin yönetebileceği bir tarz. Gerçekçi görünüm hedeflenmez.
  - **Karakter ve animasyon:** Mixamo (ücretsiz karakter ve animasyon; büyü atma, dodge, ölme), Quaternius ve Kenney (CC0 low-poly karakterler ve ortam).
  - **Efektler:** Büyü efektleri büyük ölçüde **kendimiz yapılır** (Particle System / VFX Graph + Shader Graph, ücretsiz eğitimlerle). Portfolyo için de güçlü bir gösterge. Başlangıç için Asset Store'daki ücretsiz efekt paketleri.
  - **Ses:** Freesound (lisansı kontrol ederek), Sonniss'in her yıl ücretsiz dağıttığı GDC ses paketleri, Kenney ses paketleri.
  - **Ucuz seçenek:** Asset Store indirim dönemlerinde (yılda birkaç kez %50+) beğenilen paketler alınabilir. Zorunlu değil.
  - Kullanılan her kaynağın lisansı `CREDITS.md` dosyasına yazılır (Steam yayını ve açık repo için gerekli).

### 5.3 Arkadaş sürümü (1. aşama) kapsamı — önerilen
- 2–3 class. Örnek: Ateş, Buz, Fırtına. Her biri 3–4 büyü + dodge.
- 3–4 durum, 3–4 tepkime.
- 1 arena haritası.
- Özel lobi (Steam daveti), 2–8 oyuncu, ayarlanabilir hak sayısı.
- Maç içi level ve basit bir skill ağacı.
- Can barı, hak göstergesi, kill akışı, maç sonu ekranı, izleyici kamerası.

## 6. Builder'a bırakılanlar
- Class'ların, büyülerin ve tepkimelerin tam listesi ve sayısal değerleri (prototipte denenerek belirlenecek).
- Harita tasarımı.
- Kontrol şeması ve tuş atamaları (fare + klavye öncelikli).
- Arayüz görünümü.
- Yeniden doğma süresi, ölümsüzlük süresi, maç süresi gibi değerler.
- 2. aşamada sunucu sağlayıcısı ve backend seçimi.
