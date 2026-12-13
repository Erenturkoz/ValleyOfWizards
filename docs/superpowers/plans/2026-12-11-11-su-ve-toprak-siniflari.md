# Plan 11 — Su ve Toprak sınıfları (kısa plan)

> Geliştirici 2026-12-11: "Yeni classları da ekle, bana soru sorma, kararları kendin al; ekledikten sonra test ederim." Otonom koşu: kararlar ledger'a `Ruling:` olarak yazılır, main'e merge yok.

**Hedef:** Lobide kilitli duran Su (kit 3) ve Toprak (kit 4) seçilebilir, oynanabilir, kendi ağaçları, ikonları, efektleri, sesleri ve cüppe renkleriyle gelsin.

**Kaynak tasarım:** `docs/superpowers/research/2026-12-10-5-sinif-kombo-ve-gorsel-arastirma.md` §2 (Su, Toprak) ve §5 (S maliyetli öncelikler). Ağaç kuralları: `docs/superpowers/specs/2026-12-07-07-skill-agaci-ve-hud-design.md`.

**Branch:** `plan-11-yeni-siniflar` (`plan-10-hud-lobi` üstünden).

## Kapsam kararları (conductor)
- Yalnız mevcut büyü türleri: Projectile ve GroundArea (gecikme, yarıçap, itme, durum, zemin). Yeni tür yok → **Taş Kabuk (kalkan) ertelendi**; yerine Toprak'a mevcut türle bir büyü.
- **Toprak yeni element** (`ElementKind.Earth`, enum sonuna eklenir → mevcut byte değerleri değişmez). Toprak "Parçalar" etiketini taşır (Donmuş + Toprak = Parçalanma); Islak hedefe Toprak isabeti hafif yavaşlatma yerine **ek savurma** yapmaz — yeni tepkime eklenmez, mevcut tepkime tablosu korunur (S maliyet).
- Su sınıfı mevcut `Water` elementini kullanır; Islak + Şimşek gibi mevcut tepkimeler otomatik çalışır.
- Çekiş (Ters Akıntı): GroundArea'da negatif itme gücü merkeze çeker; motor bunu desteklemiyorsa sunucu tarafında yön tersine çevrilir (tahmin değişmez — itme zaten sunucu kaynaklı).
- Sığlık: Lav Gölü'nün zemin altyapısıyla Islak uygulayan zemin (hasarsız).
- Büyü listesi (her sınıf 7 büyü + ağaç, mevcut sınıflarla aynı slot düzeni: Sol, Sağ, Q, E, F, R):
  - **Su:** Su Boncuğu (sol, P, Islak), Ters Akıntı (sağ, A, çekiş), Sığlık (A, Islak zemini), Köpük Halkası (A, gecikmeli dışa itiş), Gelgit (R, A, geniş gecikmeli itiş + Islak); ağaç misafirleri: Yağmur Bulutu, Yıldırım.
  - **Toprak:** Çakıl (sol, P, hızlı hafif), Kaya Çekici (sağ, P, yavaş ağır, Parçalar), Fay Vuruşu (A, gecikmeli ağır), Moloz Yağmuru (P, 3 taş yayı), Çökme (A, küçük hızlı alan, kısa savurma; Taş Kabuk'un yerine), Yer Sarsıntısı (R, A, geniş gecikmeli savurma); ağaç misafirleri: Kar Fırtınası, Buz Mızrağı.
  - Sayılar mevcut 16 büyünün güç bandına göre (küçük/orta/ulti); denge sonra oyun testinde.
- Renkler: Su `#2BC6A5` (koyu `#126D69`, açık `#BEFFE4`), Toprak `#C08E55` (koyu `#67513E`, açık `#F1D6A2`) — style.md.
- İkonlar: GPT Astra görsel üretimi (10 büyü + 2 amblem), mevcut ikon stiliyle; olmazsa mevcut ikonların renk kaydırması.
- Sesler: MagicSpellSFX Water/Earth klasörlerinden büyü gücüne göre.
- Efektler: mevcut paket hattı (CFXR/Hovl) + büyü başına atış imzası.

## Görevler
1. **Oynanış ve veri (GPT Sol 6.1):** Earth elementi, 11 yeni SpellDefinition (Su 5, Toprak 6) (SpellAssetBuilder), iki yeni kit ve ağaç (SkillTreeBuilder/KitSetup), `ClassPalette.KitCount = 5`, lobi seçenekleri açılır, sunucu kit doğrulaması, ClassPalette ad/renk, ağaç ve HUD'un 5 kiti göstermesi; EditMode testleri.
2. **İkonlar (GPT Astra):** 10 büyü ikonu + 2 amblem → `Assets/_Project/UI/Icons/...` (1. görevle paralel, ayrı dosyalar).
3. **Görünüm (Sonnet 5.5):** 10 büyünün atış/mermi/isabet/alan efektleri, sesleri (AudioAssetBuilder + SPELL_SOUNDS.md), ClassTextureBuilder ile 5 cüppe rengi; VfxSnapshot ile kontrol.
4. **Doğrulama:** builder'lar, testler, Windows derlemesi, her görevden sonra code-reviewer, sonda bütün dal incelemesi; geliştiriciye oyun testi listesi.
