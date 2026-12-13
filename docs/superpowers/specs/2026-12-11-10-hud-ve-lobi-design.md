# Plan 10 — HUD ve lobi yenileme (kısa tasarım)

## Neden
Geliştirici HUD'u ve lobiyi "ucuz" buluyor; arkadaş testinden önce premium, fantastik ve okunur bir arayüz istiyor. 8 oyunculu kaosta merkez temiz kalmalı.

## Seçilen yön (geliştirici, 2026-12-10)
**HUD A + Lobi A** — maketler: `docs/superpowers/mockups/hud-lobi/hud-a.html`, `hud-scoreboard.html`, `lobby-a.html`; değerler `style.md` ve `shared.css`.

Yaklaşımlar: A (alt orta tek panel, sahne ortada 4+4 kart) mevcut Unity yerleşimine en yakın ve USS ile en ucuz; B (portre küresi + yay slotlar, büyük sahne + liste) daha çok Painter2D/maske işi istiyor. Geliştirici A'yı seçti.

## Hedefler
- Tema: `style.md` §1 paleti USS değişkenlerine (Common.uss / BuyucuTheme.tss). Vurgu altın (`--ba-primary` yeniden eşlenir), can kırmızı, sınıf renkleri element renkleri.
- HUD A: alt ortada can (+kalkan şeridi, durum ikonları), 6 slot (tuş etiketi, radyal/dolgu cooldown + saniye, kilitli, yeni hazır parlaması), XP barı + seviye + harcanmamış puan rozeti; sağ üstte kill feed (element renkli büyü ikonu); sol üstte küçük maç bilgisi (süre / kill / sıra); hit marker ve hasar sayısı mevcut sistemlerle; "Tab: Skor" ipucu.
- Skor tablosu: **Tab basılı tut** = 8 oyunculu tablo (sıra, ad, sınıf rengi, seviye, kill, ölüm). Yetenek ağacı **K**'ya taşınır (Tab'dan çıkar); tablo açıkken OverheadLabels gizlenir (ağaçtaki gibi).
- Lobi A: ortada 3D sahne (mevcut LobbyShowcase), iki yanda 4+4 oyuncu kartı (sınıf rengi, seviye, hazır durumu, host tacı, boş kart "Davet et"), sınıf seçimi (3 sınıf + Su/Toprak "Yakında" kilitli), alt barda Ayrıl / Hazırım / Başlat (pasifse nedeni yazılı), lobi kodu + Steam daveti, geri sayım durumu.
- Çerçeve dili: altın ince kenar, kırpılmış köşe hissi, element parlamaları; hareket süreleri `style.md` §5.

## Kararlar (conductor)
- Yazı tipleri: yeni indirme yok. Projedeki `CinzelDecorative-Bold` başlık/buton/geri sayım, `AlegreyaSans` gövde ve sayılar, `Inter-SemiBold` küçük etiketler. Cinzel/Barlow istenirse ayrı onayla indirilir.
- Skor verisi sunucuda zaten tutulan kill/ölüm/seviye bilgisinden okunur; yeni ağ verisi gerekiyorsa en küçük SyncVar eklenir ve inceleme bunu ayrıca kontrol eder.
- Ekranlar mevcut UXML/USS + ince view-model desenini korur; mantık saf C# + EditMode testi.

## Hedef dışı
Yeni sınıfların oynanışı (Su/Toprak sadece "Yakında" kartı), sohbet, ses değişiklikleri, HUD B / Lobi B öğeleri.

## Doğrulama
Testler yeşil; `MenuCapture` ile HUD, skor tablosu ve lobi örnek görüntüleri alınıp maketlerle karşılaştırılır; geliştiriciye numaralı oyun testi.
