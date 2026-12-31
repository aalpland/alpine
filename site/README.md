# Alpine Descent — Web Sitesi

TahaDev'in **Alpine Descent** oyunu için Vite + React + TypeScript + Tailwind CSS ile yazılmış tanıtım sitesi. Bu sürüm, sitenin baştan tasarlanmış **"gece pisti / saha defteri"** arayüzüdür ve artık ana sitedir.

- Geliştirme: `npm run dev`
- Üretim derlemesi: `npm run build` (çıktı: `dist/`)
- Derlenmiş çıktıyı önizleme: `npm run preview -- --port 4173` → http://localhost:4173/

Tasarımın ilk çalışma kopyası, tasarım notları ve aynı ekran görüntüleri `redesign/` klasöründe yedek olarak durur.

## Tasarım

- **Palet:** gece laciverti (`#060D15`), kayakçının montundan gelen sinyal turuncusu (`#FF5A36`) ve buz mavisi.
- **Tipografi:** Archivo (değişken genişlik), Instrument Serif (italik vurgular), JetBrains Mono (teknik etiketler). Fontlar `public/fonts/` altında self-host edilir; Google Fonts'a çalışma zamanı isteği yoktur. Latin + latin-ext (Türkçe dahil) alt kümeleri ve OFL lisans metinleri dahildir.
- **Doku:** topoğrafya kontur çizgileri, hairline çerçeveler, hafif grain, büyük editoryal başlıklar, kayan turuncu şerit, scroll-reveal animasyonları.
- **Temalar:** koyu (varsayılan) / açık; açık temada hero sinematik olarak koyu kalır, diğer bölümler açık yüzeye geçer. Tema tercihi `localStorage` (`alpine_theme`) ve `<html data-theme>` ile korunur.
- **Navigasyon:** masaüstünde sabit header, aktif bölüm göstergesi ve kaydırma ilerleme çubuğu; mobilde tam ekran menü.

## Bölümler

1. **Dil kapısı** — iki dilli tam ekran karşılama; seçim `alpine_lang` olarak saklanır.
2. **Hero** — "Sade, hızlı, saf alp inişi." + çerçeveli oyun kartı + istatistik şeridi (25 seviye / 3 yüzey / 3 can / 2 kamera).
3. **Web'de Oyna** — koyu player çerçevesi, büyük oynat düğmesi, WebGL hazır olunca tam kare iframe; "Tam Ekran" yeni sekmede açar, "Kapat" oynatıcıyı kapatır.
4. **İndir** — Windows ve Android kartları. Dosyaların varlığı `HEAD` isteğiyle kontrol edilir, boyut `Content-Length`'ten okunur (41,0 MB / 41,8 MB).
5. **Özellikler** — 1./3. şahıs kamera (`C` / `V` / `GÖR`), 3 can sistemi, konfeti & Jingle Bells finali.
6. **Yüzeyler** — Ezilmiş Kar / Pudra Kar / Buz; sürtünme, kenar tutuşu ve kar spreyi değerleri ölçek çubuklarıyla.
7. **Seviyeler** — 1–25 kaydırıcısı, renk segmentli pist, büyük seviye numarası ve canlı hesaplanan pist uzunluğu / süre limiti / buz olasılığı / geçit genişliği.
8. **Kontroller** — Klavye / Gamepad / Mobil sekmeleri; ok tuşları, Home/End ile klavyeden gezinme.
9. **Footer** — outline wordmark, sponsor satırı, başa dön bağlantısı.

## Korunan işlevler

- TR/EN dil değişimi ve ilk ziyaret dil kapısı (`alpine_lang`).
- WebGL oyunu `/game/index.html` üzerinden iframe'de; "kontrol ediliyor" ve "eksik" durumları korunur.
- İndirme yolları: `/builds/AlpineDescent-Windows.zip`, `/builds/AlpineDescent-Android.apk`.
- Seviye hesapları orijinal formüllerle birebir aynı:
  `finishZ = lerp(500, 1150, t)`, `limit = finishZ / lerp(7, 17, t)`, `iceChance = max(0, t - 0.15) * 0.75`, `gap = lerp(11, 5, t)`.
- Kontrol listeleri, özellik metinleri ve sponsor satırı korundu.
- Erişilebilirlik: "içeriğe geç" bağlantısı, `aria-*` etiketleri, görünür odak halkaları, `prefers-reduced-motion` desteği, yazdırmada reveal yedeği.

## WebGL kabuğu

`public/game/index.html` şablonuna yalnızca koyu, tam kare oynatıcı için bir `<style>` bloğu eklendi (`html`/`body` arka planı `#050b12`, `#unity-container` %100 × %100, Unity'nin alt bilgi çubuğu gizli). **Oyun derlemesi (`Build/`, `StreamingAssets/`) değiştirilmedi.**

## Dosya yapısı

```
site/
├─ index.html                 → başlık, meta, favicon, kayıtlı tema/dil ön yüklemesi
├─ src/
│  ├─ App.tsx                 → tüm içerik (COPY / SURFACES_BY_LANG / CONTROLS_BY_LANG) ve bileşen
│  ├─ index.css               → tasarım sistemi (token'lar, @font-face, bölüm stilleri, responsive)
│  └─ main.tsx
├─ public/
│  ├─ media/                  → logo.png, hero.jpg (base64'ten çıkarıldı)
│  ├─ fonts/                  → self-host woff2 dosyaları + OFL lisans metinleri
│  ├─ game/                   → Unity WebGL çıktısı (index.html'e koyu kabuk stili eklendi)
│  └─ builds/                 → Windows .zip, Android .apk
├─ screenshots/               → masaüstü/mobil vitrin görüntüleri
├─ redesign/                  → ilk çalışma kopyası (yedek: aynı kaynak + kendi node_modules/dist'i)
└─ dist/                      → son üretim derlemesi
```

İçerik değiştirmek için `src/App.tsx` içindeki `COPY` (TR/EN metinler), `SURFACES_BY_LANG` (yüzey değerleri) ve `CONTROLS_BY_LANG` (kontrol listeleri) nesnelerini düzenlemek yeterlidir.

## Doğrulama

- `npm run build` (tsc + Vite) başarılı.
- Headless Edge (CDP) ile 1440×1000, 390×844, 360×780 ve 320×700 test edildi.
- TR/EN dil değişimi, dil kapısı, açık/koyu tema, mobil menü, WebGL iframe yüklemesi, seviye 25 değerleri (1150 m / 68 sn / %64 / 5.0 m), kontrol sekmeleri ve indirme kartları çalışıyor.
- 390/360/320px'te yatay taşma yok; header ve footer wordmark'ı kapsayıcıya sığıyor.
- Konsol hatası / yakalanmamış istisna yok.
- Fontların tamamı `document.fonts` üzerinden yüklendi olarak doğrulandı.
