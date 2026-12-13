# HUD ve Lobi stil rehberi (taslak, 2026-12-10)

Kaynak: `hud-a.html`, `hud-b.html`, `hud-scoreboard.html`, `lobby-a.html`, `lobby-b.html`. Tüm değerler `shared.css` içindeki değişkenlerle birebir aynıdır. Referans çözünürlük 1920x1080.

Önerilen yön: HUD A + Lobi A (bkz. `index.html`).

## 1. Palet

| Rol | Değişken | Hex | Not |
|---|---|---|---|
| Zemin (en koyu) | `--bg0` | `#0D0B12` | Lobi zemini |
| Panel | `--panel` | `#1A1622` | Kart / HUD paneli (HUD'da %84 opak) |
| Panel 2 (üst ton) | `--panel2` | `#231D2F` | Panel gradyanının üstü |
| Taş / pasif çerçeve | `--stone` / `--stone2` | `#3A3346` / `#52486A` | Pasif kenar |
| Altın (vurgu) | `--gold` | `#D4A548` | Çerçeve, XP, hazır, ana buton |
| Altın açık | `--gold-hi` | `#FFE9B8` | Başlıklar, parlama (mevcut `--ba-text-title` ile aynı) |
| Altın koyu | `--gold-lo` | `#7E5F26` | Çerçeve gölge ucu |
| Metin | `--text` | `#EDE3CC` | Parşömen |
| Soluk metin | `--muted` / `--dim` | `#A49BB5` / `#6E6680` | İkincil / kapalı |
| Can | `--hp` / `--hp-hi` | `#D9363E` / `#FF6B5B` | Can barı, kalp |
| Kalkan | `--shield` | `#BFE3FF` | Can barı üstünde ince şerit |
| İyi / kötü | `--good` / `--bad` | `#7ED492` / `#FF6B5B` | Hazır olmayan = `--bad` yazı |
| Ateş | `--fire` (koyu / açık) | `#FF782E` (`#A33826` / `#FFE4A0`) | Araştırma §2 |
| Buz | `--frost` | `#91CDFF` (`#355A91` / `#E5FAFF`) | |
| Fırtına | `--storm` | `#A678F2` (`#5E3AA8` / `#FFDE65`) | Araştırmadaki `#895BDB` biraz açıldı, koyu zeminde okunsun diye |
| Su (yakında) | `--water` | `#2BC6A5` (`#126D69` / `#BEFFE4`) | |
| Toprak (yakında) | `--earth` | `#C08E55` (`#67513E` / `#F1D6A2`) | Araştırmadaki `#D3A65F` altınla karışıyordu, kısıldı |

Kararlar ve riskler:
- Ana aksiyon rengi mevcut moru bırakıp **altına** geçiyor (Başlat, Hazırım hariç: yeşil "açık" durumu). Sebep: mor artık Fırtına'nın sınıf rengi. Kod tarafında `--ba-primary` yeniden eşlenmeli.
- Toprak (`#C08E55`) ile altın (`#D4A548`) hâlâ yakın. Sınıfı sadece renkle değil **simge şekli** (altıgen) ve ikon ile ayırt et. Renk körü ayrımı: ateş = damla, buz = yıldız, fırtına = şimşek, su = damla (yuvarlak), toprak = altıgen.
- Can rengi yeşilden kırmızıya döndü (tür standardı). Ateş turuncusundan ayrışması için can barı koyu kırmızıya, ateş ise sarıya yakın turuncuya çekili. Sayı her zaman bar üstünde yazılı.
- Metin / zemin oranı panelde >= 7:1 (`#EDE3CC` / `#1A1622` yaklaşık 12:1).

## 2. Yazı tipleri

| Kullanım | Yazı tipi | Lisans |
|---|---|---|
| Başlık, sınıf adı, butonlar, geri sayım | **Cinzel** (Google Fonts) | SIL OFL 1.1 |
| HUD sayıları, etiketler, kill feed, kart metni | **Barlow Condensed** (600/700) | SIL OFL 1.1 |
| Uzun metin / ipucu | **Barlow** | SIL OFL 1.1 |

Türkçe: Cinzel ve Barlow ailesinin Google Fonts sürümleri latin-ext içerir (ç ğ ı İ ö ş ü); yine de oyunda `İ ş ğ` ile bir deneme satırı bas ve dene. Lisans bilgisi genel bilgiden gelir, projeye eklemeden önce Google Fonts sayfasında teyit edin ve `CREDITS.md`'ye yazın.

Mevcut projeyle ilişki: projede zaten **Cinzel Decorative Bold** (başlık), **Alegreya Sans** (gövde) ve **Inter SemiBold** (sayı) var ve hepsi OFL. Tavsiye: yeni yazı tipi eklemeden önce mevcutlarla dene. Barlow Condensed'in tek kazancı dar sayılar ve etiketler. İlk tur için Cinzel Decorative + Inter (sayı) + Alegreya Sans ile mockup'a çok yakın görünür; Barlow Condensed sonradan eklenebilir.

Boyutlar (1080p, en az): HUD sayı 30-46, etiket 19-24, anahtar tuş 18, slot süre 34, başlık 28-40, geri sayım 360.

## 3. Aralık ölçeği

4 / 8 / 12 / 16 / 24 / 32 / 48 px. Kart arası 14, satır arası 6-8, slot arası 24 (A) ya da yay üzerinde, ekran kenar boşluğu 28-44. Merkezin %60'ı boş.

## 4. Çerçeve dili

- Kırpılmış (chamfer) köşe: slot 10 px, kart ve düğme 12-14 px, büyük panel 20 px. Yuvarlak köşe yok (HUD B yuvarlak slotlar istisna).
- İki katman: dış 2 px **altın gradyan** (`gold-hi → gold → gold-lo`), iç koyu taş gradyanı (`panel2 → panel`).
- Sınıf çerçevesi: aynı yapı ama gradyan `ch → cc → cd` (element renkleri). Seçili / hazır = altın, element parlama (glow) 8-18 px.
- Pasif: çerçeve `#5A4F70 → #2A2436`, glow yok. Boş kart: çizgili (kesikli) kenar.
- Küçük rün çizgisi: panel sol üstünde 46x3 px altın.
- Nihai büyü (R): daha büyük (104-128), üstünde taç, altın + element karışık çerçeve.
- Durum simgesi şekilleri: buff kare, debuff üçgen (renk körü).

## 5. Hareket

| Olay | Süre | Easing |
|---|---|---|
| Hover / buton | 100 ms | ease-out |
| Panel aç / kapa | 200 / 140 ms | ease-out / ease-in |
| Kart durum değişimi (hazır) | 150 ms | ease-out |
| Sınıf seçimi (kart yükselir, model değişir) | 180 ms | ease-out |
| Cooldown süpürme | süre kadar | linear |
| Hazır parlaması | 150 ms yükselir, 600 ms söner, sonra durağan | ease-out |
| Yetenek puanı rozeti | 1.6 s nabız | ease-in-out |
| Can gecikme şeridi | 400 ms bekle, 500 ms kay | ease-out |
| Hasar sayısı | 400 ms yukarı süzül, kritik 1.2x | ease-out |
| Kill feed satırı | 150 ms girer, 5 s sonra 300 ms soluk | ease-out |
| Geri sayım rakamı | 800 ms (ölçek 1.3 → 1) | ease-out |
| Lobi → maç | 600-900 ms | ease-in-out |

Çoğu kural: azaltılmış hareket ayarı açıksa nabız ve süzülmeyi kapat.

## 6. Unity UI Toolkit (USS) notu

Dürüst uyarı: bunları bu oturumda Unity'de denemedim; aşağıdaki "kolay / zor" ayrımı USS bilgime dayanıyor. Uygularken küçük bir prototiple doğrulayın (özellikle 6.3'te hangi özelliklerin gelmiş olduğunu).

**Kolay (USS ile doğrudan):**
- Renk değişkenleri (`:root { --ba-... }`), boşluk, flex yerleşim, ızgara olmadan satır / sütun.
- Kenarlık rengi ve kalınlığı, sabit yarıçap, `scale` / `translate` / `background-color` geçişleri (`transition`).
- Yazı: dış çizgi (`-unity-text-outline`), `text-shadow`, harf aralığı, `-unity-font-definition`.
- Sınıf renkleri: `.class-fire` vb. zaten var; yeni sınıf = iki satır USS.
- Kill feed, skor tablosu, kart listeleri, kalp sayacı (şimdiki `.hud-heart`).

**Orta (sprite / küçük kod gerekir):**
- Kırpılmış (chamfer) çerçeve: USS'te `clip-path` yok. En temizi: 9-dilim (`-unity-slice-*`) PNG çerçeve sprite'ı üretip tint ile boyamak (altın, taş, sınıf rengi için tek beyaz sprite). Alternatif: `generateVisualContent` + `Painter2D` ile çokgen çizmek.
- Gradyanlar (altın kenar, bar dolgusu): USS'te CSS gradyanı yok. Küçük gradyan dokusu (PNG) ya da Painter2D. Bar dolgusu için basit ince "ışık şeridi" üst yarıya ikinci bir yarı saydam element.
- Glow / dış parlama: `box-shadow` desteğine güvenme. Önceden hazırlanmış yumuşak glow sprite'ı (tint ile sınıf rengi) çerçeve arkasına `position:absolute` ve opaklık geçişi.
- Can barı gecikme şeridi: iki üst üste dolgu, ikincisi `transition: width 0.5s` ile geç kayar (mevcut `.bar__fill` yapısına uyar).
- `color-mix()` yok: sınıf başına açık/koyu/orta üçlüsünü USS değişkeni olarak elle yaz (`--ba-fire-d`, `--ba-fire-h`).

**Zor / emek isteyen:**
- Dairesel cooldown süpürmesi ve XP halkası (HUD B): `conic-gradient` yok. `generateVisualContent` + `Painter2D.Arc` ile özel `VisualElement` yazılmalı (HudSlotView'in şu anki dikey karartmasının yerine). Radyal maske de benzer.
- Yuvarlak / kırpılmış maskeli portre küresi: `overflow:hidden` + yuvarlak `border-radius` çalışır, ama içeride dolgu seviyesi ve parlama için ek öğeler gerekir.
- `backdrop-filter` bulanıklığı yok (mockup'taki `glass` etkisi): yarı saydam koyu panel yeterli.
- 3D showcase üzerinde UI: `LobbyShowcase` render texture'ı arka planda; kart ve sütunlar onun üstünde yarı saydam. Parlayan zemin halkası için ayrı sprite ya da 3D sahnede ışık / decal daha iyi.
- Mockup'taki animasyonlu nabız / parıltı: USS `transition` tek yönlü; döngü için kodda sınıf aç-kapa (mevcut `.hud-points--pulse` gibi) gerekir.

Önerilen uygulama sırası (HUD A için): (1) `Common.uss` renk / yazı değişkenlerini yeni palete uydur; (2) 9-dilim çerçeve sprite'ları ve glow sprite'ını `UiAssetBuilder` ile üret; (3) slot, bar, rozet USS'i; (4) `Painter2D` cooldown halkası ya da (basit) mevcut dikey süpürmeyi koru; (5) skor tablosu (yeni `UXML`); (6) lobi kartları. Her adım için ekran görüntüsü karşılaştırması gelişim sırasında yapılmalı.
