# Plan 7 — Skill Ağacı, Level 20, Yeni Slotlar ve HUD: Tasarım

Tarih: 2026-12-07. Ana tasarım: `2026-11-29-buyucu-arena-design.md` §3.4. Bu belge Plan 4'ün seçim sistemini değiştirir.

## 1. Amaç ve neden
Bugün level 2, 4, 5, 6, 7, 9'da Z/X ile iki seçenekten biri seçiliyor ve seçim kilitleniyor. Geliştirici bunu sabit ve sıkıcı buluyor: oyuncu **denemek ve fikrini değiştirmek** istiyor, level aldıkça **birden fazla büyü kullanabilmeli**. Ayrıca HUD yetersiz görünüyor.

## 2. Hedefler / kapsam dışı / istenmeyenler
**Hedefler**
- Level sınırı **20**. Level 2'den itibaren her level **1 skill puanı** (toplam 19). Puanlar her şeye **yetmez**; oyuncu bir "build" kurar.
- **Skill ağacı ekranı** (Tab ile aç/kapa). Puanla büyü ve güçlendirme açılır; açılan bir basamak geri bırakılabilir, puan iade edilir.
- **Değiştirme kuralı (geliştiricinin seçimi: B):** her an değiştirilebilir; **değişen büyü 5 saniye bekleme süresine girer**.
- **Slotlar:** Sol tık ve Sağ tık baştan açık; **Q level 3**, **E level 7**, **F level 12**'de açılır. **R (son büyü) level 15'te otomatik** gelir (Meteor / Buzul Çağı / Kasırga), ağaçta puan harcanmaz.
- Her class için bir ağaç. Plan 7 yalnızca **mevcut büyü türleriyle** (mermi, yer alanı, zemin alanı, çoklu mermi, durum, element) yapılabilen yeni büyüleri ekler: her class'a 2–3 yeni büyü.
- **Yeni HUD:** 6 slot (ikon, tuş, bekleme süresi), level ve XP, harcanmamış puan rozeti, can, hak, kalan oyuncu, kill akışı. Ağaç ekranı HUD ile aynı görsel dilde.

**Kapsam dışı**
- Yeni büyü türleri: duvar, kalkan, ışınlanma/atılma büyüsü, zincir şimşek, tuzak, ışın (Plan 8). Ağaçta yerleri şimdiden "yakında" olarak görünebilir ya da hiç görünmez (builder'ın kararı).
- Ses (Plan 9). Hesap leveli.

**İstenmeyenler**
- Level farkının güç farkına dönüşmesi (ana tasarımın kuralı). Level başına güç artışı yarıya iner; taban level kuralı korunur.
- Dövüşte anlık "karşı büyü" takası: 5 sn bekleme süresi bunu engeller; bu süre hiçbir yoldan atlanamamalı (aç-kapa, aynı büyüyü geri alma, slot değiştirme).
- Seçimlerin istemcide kararlaştırılması. Ağaç durumu sunucuda tutulur, istemci yalnızca istek gönderir.
- Ağaç ekranı açıkken oyuncunun savunmasız kalması: karakter yürümeye devam eder (yalnız nişan ve büyü atma durur).

## 3. Kararlaştırılanlar
- **Ağaç şekli:** her slot bir sütun. Sol ve Sağ sütunlarında o büyünün güçlendirme basamakları; Q, E, F sütunlarında önce slota konacak büyü seçilir (her sütunda en az 2 aday), sonra o büyünün basamakları. Her basamakta iki seçenek vardır, biri alınır; alt basamak için üst basamak alınmış olmalı. Bir büyü aynı anda tek slotta olabilir.
- **Malzeme:** Plan 4'ün 36 seçeneği (`SpellModifier`) güçlendirme basamaklarına dağıtılır; "Q ← X" seçenekleri slot adayı olur. Yeni büyüler ve yeni basamaklar eklenir.
- **Geri bırakma:** bir basamak bırakılınca altındaki basamaklar da bırakılır, puanları iade edilir. Bir slotun büyüsü değişirse o slotun basamakları sıfırlanır.
- **Değişen büyü:** sayıları ya da slottaki büyüsü değişen her slot 5 sn bekleme süresine girer (mevcut bekleme süresi daha uzunsa o kalır).
- **Ölünce** level, puan ve ağaç korunur (Plan 4 kuralı). Ölüyken de ağaç düzenlenebilir.

## 4. Class'ların büyü havuzu
Kalın olanlar Plan 8'e kalır (yeni tür gerektirir). Plan 7'de her Q/E/F sütununda en az 2 aday mevcut veya Plan 7'de yapılan büyülerden olmalı.

| Class | Sol / Sağ | Q, E, F adayları |
|---|---|---|
| Ateş — baskı, yakma, alan yasaklama | Ateş Topu / Patlama | Kıvılcım (seri küçük ateş, çoklu mermi), Lav Gölü (Yanan Zemin bırakan alan), Rüzgâr Darbesi (misafir), Buz Mızrağı (misafir), **Alev Duvarı**, **Alev Sıçrayışı**, **Ateş Kalkanı** |
| Buz — keskin nişancı, yavaşlatma, savunma | Buz Mızrağı / Parçala | Kar Fırtınası (Üşümüş uygulayan alan), Buz Saçması (çoklu mermi), Yağmur Bulutu (misafir), Yıldırım (misafir), **Buz Duvarı**, **Buz Bloğu**, **Buz Tuzağı**, **Buz Kayışı** |
| Fırtına — hareket, çekme-itme | Yıldırım / Rüzgâr Darbesi | Yağmur Bulutu, Hortum (içe çeken alan: negatif savrulma), Statik Yağmur (Sersemletme uygulayan gecikmeli alan), **Zincir Şimşek**, **Şimşek Adımı**, **Rüzgâr Kalkanı**, **Statik Mayın** |

Sayılar (hasar, bekleme, yarıçap) builder'a bırakılır; her yeni büyü mevcut büyülerin aralığında kalır ve "bir şey kazan, bir şey kaybet" kuralına uyar.

## 5. Teknik yön (Claude'un önerisi, düzeltilebilir)
- Kurallar saf C#: `SkillTree` (düğümler, ön koşul, puan, bırakma zinciri), `SkillLoadout` (slot → büyü + güçlendirmeler), değişen slotları bulan fark fonksiyonu. EditMode testleri.
- Ağaç tanımları ScriptableObject, builder ile üretilir (mevcut `SpellKit`, `SpellModifier` desenini genişletir).
- Ağ: ağaç durumu oyuncu nesnesinde bit maskesi `SyncVar`; istek `ServerRpc` (düğüm al / bırak), sunucu doğrular, değişen slotlara 5 sn bekleme yazar. Mevcut Z/X seçim RPC'si kaldırılır.
- Level 20: `ProgressionSettings` tabloları 20 elemana çıkar; XP eğrisi normal bir maçta (varsayılan süre) en iyi oyuncunun 18–20'ye ulaşacağı şekilde ayarlanır; güç adımları yarıya iner; taban level farkı builder'a.
- Slot sayısı 4'ten 6'ya: girdi (E, F), sunucu büyü çözümleme, bekleme dizileri, HUD.
- HUD ve ağaç ekranı UI Toolkit, mevcut `Common.uss` dili; görsel tasarım Opus + ui-ux-pro-max. Büyü ikonları GPT Astra ile üretilir (CC değil, projeye ait).

## 6. Builder'a bırakılanlar
- Her ağacın tam düğüm listesi ve sayıları, yeni büyülerin değerleri.
- XP eğrisi ve level tablosunun 20'ye genişletilmiş sayıları.
- Ağaç ekranının yerleşimi ve HUD'un ayrıntılı görünümü.
- Plan 8 büyülerinin ağaçta görünüp görünmeyeceği.
