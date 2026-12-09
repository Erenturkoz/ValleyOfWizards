# Alan büyülerinde basılı tutup nişan alma — kısa tasarım

**Neden:** Geliştirici yere düşen büyülerin nereye ineceğini atmadan önce görmek istiyor; tek tıkla atma da kalmalı.

**Davranış (onaylandı, 2026-12-09):**
- Yalnız `SpellKind.GroundArea` büyüleri (Lav Gölü, Kar Fırtınası, Hortum, Statik Yağmur, Yağmur Bulutu, Yıldırım, Meteor, Buzul Çağı, Kasırga vb.). Mermiler değişmez.
- Kısa basış (< 0,15 sn): bırakınca nişangâhın yerine anında atılır (bugünkü his).
- Basılı tutma (≥ 0,15 sn): yerde büyünün gerçek yarıçapında, element renginde hedef dairesi çıkar, nişangâhı izler, menzille sınırlanır; bırakınca dairenin olduğu yere atılır.
- Tutarken yürüme serbest. **Esc** basılı tutmayı iptal eder (büyü atılmaz, bekleme süresi başlamaz). Ağaç açılırsa, ölünürse veya slot beklemede ise daire gösterilmez / atış iptal.
- Bekleme süresindeki bir slotta basılı tutunca daire gri gösterilebilir (builder'ın kararı).

**Teknik:** Atış isteği basışta değil bırakışta kuyruğa girer (yalnız alan büyüsü slotları); ağ mesajı, tahmin ve sunucu doğrulaması değişmez — `CastData` yine bırakış anındaki nişan noktasıyla gider. Daire yalnız yerel istemcide çizilen bir görsel (mevcut telegraph görselinden türetilir). Saf C# karar mantığı (tap/hold/iptal) EditMode testli.

**Yaklaşımlar:** (A, seçilen) bırakışta at + yerel önizleme — ağa dokunmaz. (B) basılıyken sunucuya nişan göndermek — gereksiz trafik, elendi.
