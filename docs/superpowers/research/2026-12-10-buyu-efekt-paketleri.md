# Büyü Efekt Paketleri: Ücretsiz Kaynak Araştırması

Tarih: 2026-12-10
Hedef: Kenney particle texture'larının yerini alacak, stilize low-poly karakterlere (KayKit, karanlık zindan) uyan, ücretsiz VFX kaynakları.
Kapsam: ateş, buz, şimşek, rüzgâr, su, toprak, patlama, mermi + iz, yere AoE daire, impact burst, aura, kalkan.

Not: Bu rapor için hiçbir şey indirilmedi. Aşağıdaki bilgiler yalnızca Asset Store / itch.io sayfaları açılarak doğrulandı. Açılamayan sayfalar "doğrulanamadı" olarak işaretlendi.

## 1. Sıralı tablo (ücretsiz adaylar)

Sıralama: görsel kalite × stilize low-poly uyumu × element kapsamı × lisans güvenliği.

| Sıra | Paket | Yayıncı | Fiyat | Lisans | Pipeline (sayfada yazan) | Shuriken / VFX Graph | Kapsam | Stil | Boyut |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Cartoon FX Remaster Free | Jean Moreno | Ücretsiz | Unity Asset Store EULA | Built-in ve URP "Compatible" (2021.3 / 2020.3). HDRP "Not compatible" | Sayfada yazmıyor, JMO paketleri genelde Shuriken; doğrulanamadı | Ateş, su, elektrik (şimşek), duman, patlama, impact. Buz, rüzgâr, toprak açık değil | Cartoon, stilize: low-poly ile en uyumlu | 12.8 MB, R 1.5.1 (18 Ara 2025) |
| 2 | Magic Effects FREE | Hovl Studio | Ücretsiz | Unity Asset Store EULA (Extension Asset) | Built-in, URP, HDRP "Compatible" (2021.3.15 ve 2022.3.12) | Sayfada yazmıyor; doğrulanamadı | Magic circle, aura, hit, portal, slash, kıvılcım, patlama, AoE. Element bazlı değil, efekt tipi bazlı | Yarı-gerçekçi/fantezi; stilize değil ama low-poly sahnede kabul edilebilir | 36.4 MB, v1.6 (4 Haz 2025) |
| 3 | Kenney Particle Pack | Kenney | Ücretsiz | CC0 (sayfada "CC0 License") | Pipeline bağımsız (2D sprite) | Sprite texture paketi, VFX sistemi değil | Hazır sprite: yumuşak parçacık, kıvılcım, duman. Element efekti değil, texture kaynağı | Düz, temiz; kendi büyülerinizi kurmak için temel | ~80 sprite |
| 4 | Brackeys' VFX Bundle | Brackeys | "Name your own price" (sayfa "Free" da listeliyor) | CC0 ("Attribution is not required") | Belirtilmemiş | Belirtilmemiş; sayfa Godot bağlamında | Particle texture, flipbook, spritesheet. Hazır spell değil | Brackeys tarzı, genel amaçlı | 26 MB |
| 5 | Unity Game VFX - Magic Circle (Free) | Eric VFX Studio | "Name your own price" (indirilebilir) | Lisans adı yok. Sayfada yalnız "You can use it for commercial purposes" | URP (Unity 2022.3.45f1 ile), Built-in ve HDRP de çalışır denmiş | Unity Particle System (Shuriken) | 4 magic circle prefab. Yerde AoE dairesi için doğrudan uygun | Stilize magic circle | Belirtilmemiş |
| 6 | FREE Magic Aura Construction Kit | Aural Space | Ücretsiz (paid kitin örneği) | Unity Asset Store EULA | Belirtilmemiş; orijinal sürüm 2018.4 | Belirtilmemiş | Yalnız aura. Kit tam değil, örnek | Aura için uygun | Belirtilmemiş |

Sıra notu: 1 ve 2 en güçlü adaylar. Kapsam açısından Hovl daha geniş, stil açısından Cartoon FX daha uygun. Kenney ve Brackeys texture kaynağı, hazır efekt değil. Magic Circle Free görsel olarak iyi ama lisans net değil, bu yüzden 5. sırada.

## 2. Aday detayları

**1. Cartoon FX Remaster Free (Jean Moreno)**
- Asset Store sayfası: https://assetstore.unity.com/packages/p/cartoon-fx-remaster-free-109565 (sayfayı açılamadı, SSL hatası). Açılan adres: https://assetstore.unity.com/packages/slug/109565
- Ücretsiz, 12.8 MB, R 1.5.1. URP "quick and easy to customize" diye tanıtılıyor. Stilize low-poly sahneye en yakın görünüm.
- Eksik: buz, rüzgâr, toprak. Bunlar için ek kaynak gerekir.

**2. Magic Effects FREE (Hovl Studio)**
- https://assetstore.unity.com/packages/vfx/particles/spells/magic-effects-free-247933
- Ücretsiz, 36.4 MB, 61 yorum, 3.924 favori. Yayıncı sayfada Hovl Studio olarak doğrulandı.
- Magic circle, aura, portal, hit, slash, kıvılcım, patlama içerir. Efekt sayısı sayfada yok.
- Stil: stilize değil, daha gerçekçi/fantezi. Kalkan ve aura için değerli.

**3. Kenney Particle Pack**
- https://kenney.nl/assets/particle-pack
- CC0, ~80 sprite. Yeniden kullanım için attribution gerekmez; bağış opsiyonel.
- Ateş/buz/şimşek hazır değil; kendi shader ve Shuriken sisteminizde texture olarak kullanılır. Ücretsiz texture kaynağı olarak en güvenli seçim.

**4. Brackeys' VFX Bundle**
- https://brackeysgames.itch.io/brackeys-vfx-bundle
- CC0, 26 MB, flipbook ve spritesheet. Unity uyumluluğu belirtilmemiş (Godot odaklı). Kullanmadan önce Unity'de test edin.

**5. Unity Game VFX - Magic Circle (Free) (Eric VFX Studio)**
- https://wangray0110.itch.io/unity-game-vfx-magic-circlefree
- 4 prefab, Shuriken (Unity Particle System), URP ile test edilmiş (Unity 2022.3.45f1). Yerde AoE daire için uygun.
- Lisans riski: "name your own price" ve yazılı lisans yok. Ticari kullanım cümlesi var ama lisans metni yok. Oyunu yayınlamadan önce yazarla yazılı onay alın.

**6. FREE Magic Aura Construction Kit (Aural Space)**
- https://assetstore-fallback.unity.com/packages/vfx/particles/spells/free-magic-aura-construction-kit-154136 (asset store canonical URL'si: https://assetstore.unity.com/packages/vfx/particles/spells/free-magic-aura-construction-kit-154136 açılmadı; yukarıdaki açıldı)
- Yalnız aura, ücretsiz örnek. Pipeline bilgisi yok, 2018.4 tabanlı. Eski sürüm riski var.

## 3. Ücretsiz değil, elenen adaylar (fiyat doğrulandı)

Bunlar ücretsiz istenen kriteri karşılamadığı için sıralamaya alınmadı. Yine de iyi olanları ileride bütçe kararı için not ediyorum.

- **Magic Particle Effects (gw1p)**: https://gw1p.itch.io/magic-particle-effects. Minimum £2.99. 30+ efekt, arcane / fire / ice / light / nature. Lisans ve Unity sürümü belirtilmemiş. Buz ve doğa (toprak/rüzgâr benzeri) için en uygun paid aday.
- **Stylized Water Spell VFX (FlexUnit)**: https://flexunit.itch.io/water-spell-vfx. Minimum $4.99, CC BY 4.0 (atıf zorunlu). Yalnız su.
- **Magic Circle Spells VFX Pack (FlexUnit)**: https://flexunit.itch.io/magic-circle-spells-vfx-pack. Minimum $19.99. 14 efekt, Shuriken + Shader Graph, Built-in/URP/HDRP. Lisans belirtilmemiş.
- **Fantasy RPG Magic Spell Pack (Piloto Studio)**: https://assetstore.unity.com/packages/vfx/fantasy-rpg-stylized-spell-pack-220687. $15. Sayfa başlığı "Fantasy RPG Magic Spell Pack" olarak geldi (URL'de "stylized" var). Built-in/URP/HDRP compatible. Açıklama boş, efekt sayısı yok. Etiketler ateş, su, hortum içeriyor.
- **Magic Arsenal (Archanor VFX)**: https://assetstore-fallback.unity.com/packages/vfx/particles/spells/magic-arsenal-20869. $30. URP compatible (2022.3.21f1). Shuriken iddiası arama özetinde var, sayfada yok.
- **Magic Spells & Particles (Magic Pig Games / Infinity PBR)**: https://assetstore.unity.com/packages/vfx/particles/spells/magic-spells-particles-14330. $4.99. Pipeline ve efekt sayısı belirtilmemiş.
- **Polygon Arsenal**: Asset Store'da $40 (resmi ücretsiz sürüm bulunamadı). Üçüncü taraf "ücretsiz" kopya sitede "NOT FOR COMMERCIAL PURPOSES" yazıyor. Kullanmayın.
- **Epic Toon FX**: Asset Store'da $40. Üçüncü taraf ücretsiz kopya "NOT FOR COMMERCIAL PURPOSES". Kullanmayın.
- **Gabriel Aguiar, Unique Magic Abilities Vol.1**: https://gabrielaguiarprod.itch.io/unique-magic-abilities-vol1. Fiyat sayfada yok, lisans belirtilmemiş. HDRP ve LWRP destekli yazıyor (URP için LWRP eski adıdır, doğrulama gerekir). 32 büyü. Ücretsiz olup olmadığı doğrulanamadı.

Açılamadan kalan adaylar (sonuçlarda çıktı, sayfası açılmadı):
- Spell VFX Pack - Magic FX Effects (191207), SSL hatası nedeniyle açılamadı; fiyatı doğrulanamadı.
- Arama özetinde görülen OpenGameArt CC0 büyü paketleri (StarsteelGaming ateş/buz/şimşek; ansimuz Magic Pack 9). OpenGameArt sayfası 403 döndürdü, açılamadı. Sprite sheet olarak değerli olabilir, ancak doğrudan kanıtlanamadı.
- Unity'nin resmi ücretsiz URP VFX örneği bulunamadı. Shader Graph Examples | VFX Sample Project arama özetinde ücretsiz görünüyor ama açılmadı.

## 4. Önerilen kombinasyon

Hedef: 6 element + patlama, mermi+iz, AoE, impact, aura, kalkan. Hepsi ücretsiz ve lisansı açık olsun.

**Kombinasyon A (önerilen, tamamen ücretsiz):**
1. **Cartoon FX Remaster Free**: ateş, su, şimşek, duman, patlama, impact, mermi izi. Stilize ana sistem.
2. **Magic Effects FREE (Hovl)**: magic circle (AoE), aura, kalkan/hit, portal, slash. Boşluk: buz, rüzgâr, toprak.
3. **Kenney Particle Pack (CC0)**: buz, rüzgâr, toprak için texture. Shuriken ile kendi spell prefab'larınızı kurarsınız.

Bu kombinasyonla ateş, şimşek, su, patlama, AoE, aura, kalkan hazır olur. Buz, rüzgâr ve toprak için Kenney texture'ları ve kendi emitter'larınız gerekir. Bu, gerçek bir kalite farkı yaratabilir ama tam "hazır" değildir.

**Kombinasyon B (buz/toprak/rüzgâr için bütçe gerekir):** Kombinasyon A + **Magic Particle Effects (gw1p)** (£2.99+, buz ve doğa efektleri, 30+ efekt). Lisansını yazarla netleştirmeden kullanmayın. Bu, kullanıcı onayı gerektiren bir satın alımdır.

Brackeys VFX Bundle (CC0) yedek texture kaynağı olarak eklenebilir, ama önce Unity'de uyumluluğu test edilmeli.

## 5. Lisans ve CREDITS.md notları

- Unity Asset Store ücretsiz paketleri (Cartoon FX Remaster Free, Magic Effects FREE, Magic Aura Construction Kit FREE) "Standard Unity Asset Store EULA" altında. Bu EULA, paketi oyununuzda ürünün parçası olarak yayınlamaya izin verir; ham asset'leri yeniden dağıtmaya (repo, zip, başka satış) izin vermez. Bu, Asset Store sayfalarındaki lisans başlığından çıkan genel bilgidir; EULA metnini açmadım, kesin hükümler için https://unity.com/legal adresindeki metne bakın.
- Repo'ya Asset Store paketlerinin ham dosyalarını koymayın. `.gitignore` ile dışarıda tutun ya da yalnız üretilen prefab'ları kullanın. Bu, proje kuralı olan "every third-party asset goes in CREDITS.md" ile birlikte uygulanmalı.
- CREDITS.md'ye yazılacak alanlar: paket adı, yayıncı, URL, lisans, kullanım tarihi. Örnek:
  - Cartoon FX Remaster Free, Jean Moreno, https://assetstore.unity.com/packages/p/cartoon-fx-remaster-free-109565, Unity Asset Store EULA
  - Magic Effects FREE, Hovl Studio, https://assetstore.unity.com/packages/vfx/particles/spells/magic-effects-free-247933, Unity Asset Store EULA
  - Kenney Particle Pack, Kenney, https://kenney.nl/assets/particle-pack, CC0 1.0
- Brackeys VFX Bundle kullanılırsa CC0; atıf zorunlu değil ama CREDITS.md'ye yazılması önerilir.
- Eric VFX Studio Magic Circle Free: lisans belirsiz. Yazılı onay almadan oyunda kullanmayın.
- Asset Store'da ücretsiz paketler için Unity hesabıyla giriş gerekir: Unity Editor > Window > Package Manager > sağ üst "Unity Registry" > "My Assets" > paketi "Download" ve "Import". Bu adım sizin tarafınızdan yapılmalıdır (oturum açma ve indirme).
- Kenney indirme sayfasında bağış isteyen bir ekran var; "Continue without donating" ile devam edilebilir.

## 6. Teknik notlar (doğrulama gerekenler)

- Unity 6000.3 ile test edilen hiçbir sayfa yok. Hovl ve Cartoon FX en son 2021.3 / 2022.3 için listelenmiş. Import sonrası URP Renderer'da Depth Texture ve Opaque Texture açık olmalı (soft particles için). Bu, arama özetindeki bir kullanıcı yorumundan geliyor, sayfa açılmadı.
- Shuriken mi VFX Graph mı: ücretsiz adayların hiçbirinde VFX Graph gerekliliği görülmedi. Kontrol: import sonrası Particle System bileşeni mi yoksa Visual Effect bileşeni mi var.
- Windows build öncesi tüm efektler Built-in shader mı URP shader mı kullanıyor, Renderer > Materials kontrol edilmeli (pink material riski).

## 7. Sonuç

Ücretsiz ve lisansı güvenli en iyi üç seçenek:
1. Cartoon FX Remaster Free: https://assetstore.unity.com/packages/slug/109565
2. Magic Effects FREE (Hovl Studio): https://assetstore.unity.com/packages/vfx/particles/spells/magic-effects-free-247933
3. Kenney Particle Pack (CC0): https://kenney.nl/assets/particle-pack

Buz, rüzgâr ve toprak için tam ücretsiz kaynak bulunamadı. Bu üç element için Magic Particle Effects (gw1p) gibi küçük bir ücretli paket veya kendi texture+Shuriken setiniz gerekir. Ücretli satın alma için sizden açık onay istenecek.
