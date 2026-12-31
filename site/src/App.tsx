import {
  useEffect,
  useRef,
  useState,
  type CSSProperties,
  type KeyboardEvent as ReactKeyboardEvent,
} from "react";
import {
  ArrowDown,
  ArrowRight,
  ArrowUp,
  ArrowUpRight,
  Download,
  ExternalLink,
  Eye,
  Gamepad2,
  Globe,
  Heart,
  Keyboard,
  Layers,
  Menu,
  Monitor,
  Moon,
  Music,
  Play,
  Smartphone,
  Snowflake,
  Sun,
  Wind,
  X,
} from "lucide-react";

type ControlMode = "keyboard" | "gamepad" | "mobile";
type Lang = "tr" | "en";
type LevelTier = "warm" | "medium" | "hard" | "final";
type BuildState = "checking" | "ready" | "missing";
type BuildInfo = { state: BuildState; size: number | null };

const HERO_SRC = "/media/hero.jpg";
const LOGO_SRC = "/media/logo.png";
const SPONSOR_LINE =
  "Sponsored by Tahaland, Developed by developers from Alpland and Tahaland";

const CONTROLS_BY_LANG: Record<Lang, Record<ControlMode, { key: string; desc: string }[]>> = {
  tr: {
    keyboard: [
      { key: "A / D", desc: "Sağa ve sola yönlendirme (ok tuşları dahil)" },
      { key: "W / ↑", desc: "Eğilerek hızlanma (tuck) ve havada burun indirme" },
      { key: "S / ↓", desc: "Fren yapma ve havada burun kaldırma" },
      { key: "Space", desc: "Basılı tutarak güç yükle, bırakınca zıpla" },
      { key: "C / V", desc: "1. ve 3. şahıs kamera geçişi" },
      { key: "R / Esc", desc: "Yeniden başlatma ve duraklatma" },
    ],
    gamepad: [
      { key: "Sol Analog", desc: "Hassas yönlendirme ve havada dönüş" },
      { key: "RT", desc: "Eğilerek hızlanma" },
      { key: "LT", desc: "Fren yapma" },
      { key: "A / X", desc: "Zıplama ve onaylama" },
      { key: "Y / △", desc: "1. ve 3. şahıs kamera geçişi" },
      { key: "Start / Select", desc: "Duraklatma ve yeniden başlatma" },
    ],
    mobile: [
      { key: "◀ / ▶", desc: "Ekran sol altındaki dokunmatik yön tuşları" },
      { key: "HIZLAN", desc: "Eğilerek maksimum hıza çıkma" },
      { key: "FREN", desc: "Viraj öncesi hız kesme" },
      { key: "ZIPLA", desc: "Taşların üstünden atlamak için bas-bırak" },
      { key: "GÖR", desc: "Sağ üstten 1. / 3. şahıs kamera geçişi" },
      { key: "EĞME", desc: "Menüden telefon eğme kontrolünü aç/kapat" },
    ],
  },
  en: {
    keyboard: [
      { key: "A / D", desc: "Steer left and right (arrow keys supported)" },
      { key: "W / ↑", desc: "Tuck for speed and pitch nose down in air" },
      { key: "S / ↓", desc: "Brake and pitch nose up in air" },
      { key: "Space", desc: "Hold to charge, release to jump" },
      { key: "C / V", desc: "Toggle 1st and 3rd person camera" },
      { key: "R / Esc", desc: "Restart and pause" },
    ],
    gamepad: [
      { key: "Left Stick", desc: "Precision steering and mid-air rotation" },
      { key: "RT", desc: "Tuck to accelerate" },
      { key: "LT", desc: "Brake" },
      { key: "A / X", desc: "Jump and confirm" },
      { key: "Y / △", desc: "Toggle 1st and 3rd person camera" },
      { key: "Start / Select", desc: "Pause and restart" },
    ],
    mobile: [
      { key: "◀ / ▶", desc: "Touch steering buttons at bottom left" },
      { key: "TUCK", desc: "Tuck to reach top speed" },
      { key: "BRAKE", desc: "Slow down before tight turns" },
      { key: "JUMP", desc: "Hold and release to clear rocks" },
      { key: "CAM", desc: "Switch 1st / 3rd person view at top right" },
      { key: "TILT", desc: "Toggle tilt steering in the menu" },
    ],
  },
};

type Surface = {
  name: string;
  tag: string;
  tone: "packed" | "powder" | "ice";
  friction: number;
  grip: number;
  spray: number;
};

const SURFACES_BY_LANG: Record<Lang, Surface[]> = {
  tr: [
    { name: "Ezilmiş Kar", tag: "Packed", tone: "packed", friction: 0.05, grip: 1.3, spray: 1.0 },
    { name: "Pudra Kar", tag: "Powder", tone: "powder", friction: 0.08, grip: 1.0, spray: 2.2 },
    { name: "Buz", tag: "Ice", tone: "ice", friction: 0.025, grip: 0.55, spray: 0.35 },
  ],
  en: [
    { name: "Packed Snow", tag: "Packed", tone: "packed", friction: 0.05, grip: 1.3, spray: 1.0 },
    { name: "Powder Snow", tag: "Powder", tone: "powder", friction: 0.08, grip: 1.0, spray: 2.2 },
    { name: "Ice", tag: "Ice", tone: "ice", friction: 0.025, grip: 0.55, spray: 0.35 },
  ],
};

const NAV_IDS = ["oyna", "indir", "ozellikler", "yuzeyler", "seviyeler", "kontroller"] as const;

const COPY = {
  tr: {
    langOverlayHint: "Devam etmek için dilini seç.",
    themeAria: "Temayı değiştir",
    langToggleAria: "Dili değiştir",
    menuAria: "Menüyü aç",
    closeMenuAria: "Menüyü kapat",
    navAria: "Bölümler",
    navPlay: "Web'de Oyna",
    navDownload: "İndir",
    navFeatures: "Özellikler",
    navSurfaces: "Yüzeyler",
    navLevels: "Seviyeler",
    navControls: "Kontroller",
    heroKicker: "TahaDev sunar",
    heroLead: "Sade, hızlı,",
    heroAccent: "saf alp inişi.",
    heroDesc:
      "Üç farklı kar fiziği, 1. ve 3. şahıs kamera geçişi, 25 artan zorlukta seviye ve bitişte konfeti altında Jingle Bells kutlaması.",
    heroCtaPlay: "Web'de Oyna",
    heroCtaExplore: "Özellikleri Keşfet",
    heroOverlayLeft: "Seviye 1–25 • Gerçek zamanlı kar fiziği",
    heroScroll: "Kaydır",
    heroTag: "Gerçek zamanlı kar fiziği",
    heroCardMeta: "by TahaDev — 25 pist",
    stats: ["Seviye", "Kar Yüzeyi", "Can Hakkı", "Kamera Açısı"],
    ticker: [
      "25 SEVİYE",
      "3 KAR YÜZEYİ",
      "3 CAN HAKKI",
      "1. VE 3. ŞAHIS KAMERA",
      "KONFETİ & JINGLE BELLS FİNALİ",
      "WEB · WINDOWS · ANDROID",
    ],
    playKicker: "Tarayıcı Sürümü",
    playTitle: "Web'de Oyna",
    playNote: "Tek tıkla tarayıcıda. Kurulum yok, indirme yok.",
    playBarSpec: "Kurulum yok",
    playBarLive: "Canlı",
    previewDesc: "Tarayıcıda anında başla. İlk yükleme birkaç saniye sürebilir.",
    playerHints: [
      "Kurulum gerekmez",
      "Klavye, gamepad ve dokunmatik destek",
      "Tam ekran desteği",
    ],
    fullscreen: "Tam Ekran",
    close: "Kapat",
    missingTitle: "Henüz Unity WebGL build dosyası bulunamadı",
    missingDescPre: "Unity'de WebGL çıktısını ",
    missingDescPost:
      " klasörüne aldığında oyun burada açılır. Dosyalar yokken Vite, aynı siteyi geri döndürdüğü için iç içe site açılmasın diye engellendi.",
    back: "Geri Dön",
    checking: "Oyun kontrol ediliyor…",
    dlKicker: "Kurulum Paketleri",
    dlTitle: "İndir",
    dlDesc: "Masaüstünde ya da cebinde. İndir, aç, pistte ol.",
    winSub: "PC • 64-bit (.zip)",
    androidSub: "Telefon & Tablet (.apk)",
    dlBtn: "İndir",
    notYet: "Henüz yok",
    dlChecking: "Kontrol ediliyor…",
    readyBadge: "Hazır",
    pendingBadge: "Bekleniyor",
    featKicker: "Öne Çıkanlar",
    featTitle: "Gereksiz kalabalık yok, sadece akış.",
    featNote: "Sade bir oynanış, belirgin bir kimlik. Her detay akış için var.",
    feat1Title: "1. ve 3. Şahıs Kamera",
    feat1DescPre: "Tek tuşla (",
    feat1DescMid: " veya mobilde ",
    feat1DescKey: "GÖR",
    feat1DescPost: ") göz hizasına in ya da klasik takip kamerasına geç.",
    feat2Title: "Akıcı 3 Can Sistemi",
    feat2Desc:
      "Taşlara çarpıp takılmak yok; içlerinden akıcı şekilde geçilir ve her taş 1 can götürür. Üstünden zıplayarak sıfır hasarla in.",
    feat3TitlePre: "Konfeti & ",
    feat3TitleKey: "Jingle Bells",
    feat3Desc:
      "Bitiş çizgisini geçtiğinde kırmızı, mavi, yeşil, siyah ve beyaz kıyafetli 5 sörfçü konfeti altında Jingle Bells eşliğinde dans eder.",
    surfKicker: "Fizik Profilleri",
    surfTitle: "Üç farklı kar hissiyatı",
    surfDescPre: "Değerler doğrudan ",
    surfDescPost: " ayarlarından alınmıştır.",
    friction: "Sürtünme",
    grip: "Kenar Tutuşu",
    spray: "Kar Spreyi",
    lvlKicker: "Seviye Önizleyici",
    lvlTitle: "Seviyeni seç.",
    lvlLabel: "Seviye",
    lvlTotal: "/ 25",
    lvlSliderAria: "Seviye seç",
    lvlBadges: [
      "Alışma Parkuru (Taş Yok)",
      "Orta Zorluk • Taşlar Aktif",
      "Yüksek Hız • Yoğun Sis & Buz",
      "Final Seviyesi",
    ],
    lvlStats: ["Pist Uzunluğu", "Süre Limiti", "Buz Olasılığı", "Geçit Genişliği"],
    lvlSec: "sn",
    lvlHint: "Seviyeyi değiştirmek için kaydırıcıyı sürükle.",
    ctrlKicker: "Kontroller",
    ctrlTitle: "Her platformda sezgisel sürüş",
    ctrlAria: "Kontrol şeması seç",
    ctrlTabs: { keyboard: "Klavye", gamepad: "Gamepad", mobile: "Mobil" },
    footerTech: "Unity 6 • URP • Web, Windows & Android",
    backToTop: "Başa dön",
    copyright: "© 2026 TahaDev",
  },
  en: {
    langOverlayHint: "Pick a language to continue.",
    themeAria: "Toggle theme",
    langToggleAria: "Switch language",
    menuAria: "Open menu",
    closeMenuAria: "Close menu",
    navAria: "Sections",
    navPlay: "Play on Web",
    navDownload: "Download",
    navFeatures: "Features",
    navSurfaces: "Surfaces",
    navLevels: "Levels",
    navControls: "Controls",
    heroKicker: "Presented by TahaDev",
    heroLead: "Clean, fast,",
    heroAccent: "pure alpine descent.",
    heroDesc:
      "Three distinct snow physics profiles, 1st & 3rd person camera toggle, 25 escalating levels, and a Jingle Bells confetti finale.",
    heroCtaPlay: "Play on Web",
    heroCtaExplore: "Explore Features",
    heroOverlayLeft: "Levels 1–25 • Real-time snow physics",
    heroScroll: "Scroll",
    heroTag: "Real-time snow physics",
    heroCardMeta: "by TahaDev — 25 runs",
    stats: ["Levels", "Snow Surfaces", "Lives", "Camera Views"],
    ticker: [
      "25 LEVELS",
      "3 SNOW SURFACES",
      "3 LIVES",
      "1ST & 3RD PERSON CAMERA",
      "CONFETTI & JINGLE BELLS FINALE",
      "WEB · WINDOWS · ANDROID",
    ],
    playKicker: "Browser Edition",
    playTitle: "Play on Web",
    playNote: "One click in your browser. No install, no download.",
    playBarSpec: "No install",
    playBarLive: "Live",
    previewDesc: "Start instantly in your browser. First load may take a few seconds.",
    playerHints: [
      "No install required",
      "Keyboard, gamepad & touch support",
      "Fullscreen support",
    ],
    fullscreen: "Fullscreen",
    close: "Close",
    missingTitle: "Unity WebGL build not found yet",
    missingDescPre: "Place your Unity WebGL export inside ",
    missingDescPost:
      " and the game will load right here. Blocked when missing to prevent Vite's SPA fallback from nesting the site.",
    back: "Go Back",
    checking: "Checking game files…",
    dlKicker: "Installers",
    dlTitle: "Download",
    dlDesc: "On desktop or in your pocket. Download, open, hit the slope.",
    winSub: "PC • 64-bit (.zip)",
    androidSub: "Phone & tablet (.apk)",
    dlBtn: "Download",
    notYet: "Not yet",
    dlChecking: "Checking…",
    readyBadge: "Ready",
    pendingBadge: "Pending",
    featKicker: "Highlights",
    featTitle: "No clutter, just flow.",
    featNote: "Simple play, clear identity. Every detail exists for flow.",
    feat1Title: "1st & 3rd Person Camera",
    feat1DescPre: "Switch anytime with a single key (",
    feat1DescMid: " or ",
    feat1DescKey: "CAM",
    feat1DescPost: ") between eye-level view and classic chase camera.",
    feat2Title: "Smooth 3-Life System",
    feat2Desc:
      "No awkward rock snags; pass smoothly through rocks at the cost of 1 life each. Jump over them for a clean run.",
    feat3TitlePre: "Confetti & ",
    feat3TitleKey: "Jingle Bells",
    feat3Desc:
      "Cross the finish line and 5 skiers in red, blue, green, black, and white dance under confetti to Jingle Bells.",
    surfKicker: "Physics Profiles",
    surfTitle: "Three distinct snow feels",
    surfDescPre: "Values are pulled directly from ",
    surfDescPost: " settings.",
    friction: "Friction",
    grip: "Edge Grip",
    spray: "Snow Spray",
    lvlKicker: "Level Previewer",
    lvlTitle: "Pick your line.",
    lvlLabel: "Level",
    lvlTotal: "/ 25",
    lvlSliderAria: "Select level",
    lvlBadges: [
      "Warm-Up Run (No Rocks)",
      "Medium • Rocks Active",
      "High Speed • Heavy Fog & Ice",
      "Final Level",
    ],
    lvlStats: ["Slope Length", "Time Limit", "Ice Chance", "Gate Width"],
    lvlSec: "s",
    lvlHint: "Drag the slider to preview each level's tuning.",
    ctrlKicker: "Controls",
    ctrlTitle: "Intuitive control on every platform",
    ctrlAria: "Choose control scheme",
    ctrlTabs: { keyboard: "Keyboard", gamepad: "Gamepad", mobile: "Mobile" },
    footerTech: "Unity 6 • URP • Web, Windows & Android",
    backToTop: "Back to top",
    copyright: "© 2026 TahaDev",
  },
} as const;

function lerp(a: number, b: number, t: number) {
  return a + (b - a) * t;
}

function formatSize(bytes: number | null, lang: Lang) {
  if (!bytes) return null;
  const mb = bytes / (1024 * 1024);
  return `${new Intl.NumberFormat(lang === "tr" ? "tr-TR" : "en-US", {
    minimumFractionDigits: 1,
    maximumFractionDigits: 1,
  }).format(mb)} MB`;
}

function sprayText(value: number) {
  return `${(value < 1 ? value.toFixed(2) : value.toFixed(1))}×`;
}

export default function App() {
  const [dark, setDark] = useState<boolean>(() => {
    try {
      const saved = localStorage.getItem("alpine_theme");
      if (saved === "light") return false;
      if (saved === "dark") return true;
    } catch {
      // ignore storage errors
    }
    return true;
  });
  const [lang, setLang] = useState<Lang>(() => {
    try {
      const saved = localStorage.getItem("alpine_lang");
      return saved === "en" || saved === "tr" ? saved : "tr";
    } catch {
      return "tr";
    }
  });
  const [showLangScreen, setShowLangScreen] = useState<boolean>(() => {
    try {
      const saved = localStorage.getItem("alpine_lang");
      return saved !== "en" && saved !== "tr";
    } catch {
      return true;
    }
  });
  const [level, setLevel] = useState(1);
  const [mode, setMode] = useState<ControlMode>("keyboard");
  const [showPlayer, setShowPlayer] = useState(false);
  const [playerState, setPlayerState] = useState<"idle" | "checking" | "ready" | "missing">("idle");
  const [builds, setBuilds] = useState<{ windows: BuildInfo; android: BuildInfo }>({
    windows: { state: "checking", size: null },
    android: { state: "checking", size: null },
  });
  const [menuOpen, setMenuOpen] = useState(false);
  const [scrolled, setScrolled] = useState(false);
  const [activeSection, setActiveSection] = useState("");
  const progressRef = useRef<HTMLDivElement | null>(null);

  /* ---------------------------------------------------------------- theme */
  useEffect(() => {
    document.documentElement.dataset.theme = dark ? "dark" : "light";
    document
      .querySelector('meta[name="theme-color"]')
      ?.setAttribute("content", dark ? "#060D15" : "#F1F4F6");
    try {
      localStorage.setItem("alpine_theme", dark ? "dark" : "light");
    } catch {
      // ignore storage errors
    }
  }, [dark]);

  useEffect(() => {
    document.documentElement.lang = lang;
  }, [lang]);

  /* ------------------------------------------------------- body scroll lock */
  useEffect(() => {
    if (menuOpen || showLangScreen) {
      const prev = document.body.style.overflow;
      document.body.style.overflow = "hidden";
      return () => {
        document.body.style.overflow = prev;
      };
    }
    return undefined;
  }, [menuOpen, showLangScreen]);

  /* ------------------------------------------------------------ close on Esc */
  useEffect(() => {
    if (!menuOpen) return undefined;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "Escape") setMenuOpen(false);
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [menuOpen]);

  /* ------------------------------------------------------ scroll progress */
  useEffect(() => {
    let raf = 0;
    const update = () => {
      raf = 0;
      const doc = document.documentElement;
      const max = doc.scrollHeight - window.innerHeight;
      const p = max > 0 ? Math.min(1, Math.max(0, window.scrollY / max)) : 0;
      if (progressRef.current) progressRef.current.style.transform = `scaleX(${p})`;
      setScrolled(window.scrollY > 24);
      if (window.scrollY < 80) setActiveSection("");
    };
    const onScroll = () => {
      if (!raf) raf = window.requestAnimationFrame(update);
    };
    update();
    window.addEventListener("scroll", onScroll, { passive: true });
    window.addEventListener("resize", onScroll);
    return () => {
      window.removeEventListener("scroll", onScroll);
      window.removeEventListener("resize", onScroll);
      if (raf) window.cancelAnimationFrame(raf);
    };
  }, []);

  /* ------------------------------------------------------- active nav item */
  useEffect(() => {
    if (typeof IntersectionObserver === "undefined") return undefined;
    const els = NAV_IDS.map((id) => document.getElementById(id)).filter(
      (el): el is HTMLElement => el !== null,
    );
    if (els.length === 0) return undefined;
    const io = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (entry.isIntersecting) setActiveSection(entry.target.id);
        });
      },
      { rootMargin: "-42% 0px -52% 0px", threshold: 0 },
    );
    els.forEach((el) => io.observe(el));
    return () => io.disconnect();
  }, []);

  /* -------------------------------------------------------- scroll reveal */
  useEffect(() => {
    const els = Array.from(document.querySelectorAll<HTMLElement>("[data-reveal]"));
    const reduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    if (reduce || typeof IntersectionObserver === "undefined") {
      els.forEach((el) => el.classList.add("is-visible"));
      return undefined;
    }
    const io = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (entry.isIntersecting) {
            entry.target.classList.add("is-visible");
            io.unobserve(entry.target);
          }
        });
      },
      { threshold: 0.1, rootMargin: "0px 0px -6% 0px" },
    );
    els.forEach((el) => io.observe(el));
    return () => io.disconnect();
  }, []);

  /* ----------------------------------------------------- download detection */
  useEffect(() => {
    let cancelled = false;
    const checkBuild = async (url: string): Promise<BuildInfo> => {
      try {
        const res = await fetch(url, { method: "HEAD", cache: "no-store" });
        if (!res.ok) return { state: "missing", size: null };
        const type = res.headers.get("content-type") || "";
        // Vite SPA fallback index.html döndürdüğünde text/html gelir; gerçek build dosyası değildir.
        if (type.includes("text/html")) return { state: "missing", size: null };
        const len = Number(res.headers.get("content-length"));
        return { state: "ready", size: Number.isFinite(len) && len > 0 ? len : null };
      } catch {
        return { state: "missing", size: null };
      }
    };
    Promise.all([
      checkBuild("/builds/AlpineDescent-Windows.zip"),
      checkBuild("/builds/AlpineDescent-Android.apk"),
    ]).then(([windows, android]) => {
      if (!cancelled) setBuilds({ windows, android });
    });
    return () => {
      cancelled = true;
    };
  }, []);

  /* ------------------------------------------------------- webgl detection */
  useEffect(() => {
    if (!showPlayer) {
      setPlayerState("idle");
      return undefined;
    }
    let cancelled = false;
    setPlayerState("checking");
    fetch("/game/index.html", { cache: "no-store" })
      .then(async (res) => {
        if (!res.ok) return false;
        const html = await res.text();
        // Vite SPA fallback kök index.html döndürürse id="root" içerir; gerçek Unity WebGL çıktısı değildir.
        return !html.includes('id="root"');
      })
      .then((ok) => {
        if (!cancelled) setPlayerState(ok ? "ready" : "missing");
      })
      .catch(() => {
        if (!cancelled) setPlayerState("missing");
      });
    return () => {
      cancelled = true;
    };
  }, [showPlayer]);

  /* ------------------------------------------------------------- handlers */
  const handleSelectLang = (selected: Lang) => {
    setLang(selected);
    setShowLangScreen(false);
    try {
      localStorage.setItem("alpine_lang", selected);
    } catch {
      // ignore storage errors
    }
  };

  const toggleLang = () => {
    const next: Lang = lang === "tr" ? "en" : "tr";
    setLang(next);
    try {
      localStorage.setItem("alpine_lang", next);
    } catch {
      // ignore storage errors
    }
  };

  const onTabsKeyDown = (e: ReactKeyboardEvent<HTMLDivElement>) => {
    const order: ControlMode[] = ["keyboard", "gamepad", "mobile"];
    const current = order.indexOf(mode);
    let next: ControlMode | null = null;
    if (e.key === "ArrowDown" || e.key === "ArrowRight") next = order[(current + 1) % order.length];
    else if (e.key === "ArrowUp" || e.key === "ArrowLeft")
      next = order[(current + order.length - 1) % order.length];
    else if (e.key === "Home") next = order[0];
    else if (e.key === "End") next = order[order.length - 1];
    if (next) {
      e.preventDefault();
      setMode(next);
      document.getElementById(`ctrl-tab-${next}`)?.focus();
    }
  };

  /* ------------------------------------------------------------- derived */
  const c = COPY[lang];
  const SURFACES = SURFACES_BY_LANG[lang];
  const CONTROLS = CONTROLS_BY_LANG[lang];

  const t = (level - 1) / 24;
  const finishZ = lerp(500, 1150, t);
  const limit = finishZ / lerp(7, 17, t);
  const iceChance = Math.max(0, t - 0.15) * 0.75;
  const gap = lerp(11, 5, t);

  const tier: LevelTier = level < 4 ? "warm" : level < 15 ? "medium" : level < 25 ? "hard" : "final";
  const tierIndex: 0 | 1 | 2 | 3 = tier === "warm" ? 0 : tier === "medium" ? 1 : tier === "hard" ? 2 : 3;
  const levelBadge = { label: c.lvlBadges[tierIndex], tier };

  const navItems = [
    { id: "oyna", label: c.navPlay },
    { id: "indir", label: c.navDownload },
    { id: "ozellikler", label: c.navFeatures },
    { id: "yuzeyler", label: c.navSurfaces },
    { id: "seviyeler", label: c.navLevels },
    { id: "kontroller", label: c.navControls },
  ];

  const stats = [
    { value: "25", label: c.stats[0] },
    { value: "3", label: c.stats[1] },
    { value: "3", label: c.stats[2] },
    { value: "2", label: c.stats[3] },
  ];

  const levelStats = [
    { label: c.lvlStats[0], value: `${Math.round(finishZ)} m` },
    { label: c.lvlStats[1], value: `${Math.round(limit)} ${c.lvlSec}` },
    {
      label: c.lvlStats[2],
      value: lang === "tr" ? `%${Math.round(iceChance * 100)}` : `${Math.round(iceChance * 100)}%`,
    },
    { label: c.lvlStats[3], value: `${gap.toFixed(1)} m` },
  ];

  const downloads: {
    id: "windows" | "android";
    title: string;
    subtitle: string;
    href: string;
    fileName: string;
    icon: typeof Monitor;
  }[] = [
    {
      id: "windows",
      title: "Windows",
      subtitle: c.winSub,
      href: "/builds/AlpineDescent-Windows.zip",
      fileName: "AlpineDescent-Windows.zip",
      icon: Monitor,
    },
    {
      id: "android",
      title: "Android",
      subtitle: c.androidSub,
      href: "/builds/AlpineDescent-Android.apk",
      fileName: "AlpineDescent-Android.apk",
      icon: Smartphone,
    },
  ];

  const controlTabs: { id: ControlMode; icon: typeof Keyboard }[] = [
    { id: "keyboard", icon: Keyboard },
    { id: "gamepad", icon: Gamepad2 },
    { id: "mobile", icon: Smartphone },
  ];

  const headerSolid = scrolled || menuOpen;

  return (
    <div className="page" id="top">
      <a href="#main" className="skip-link">
        İçeriğe geç / Skip to content
      </a>

      {/* ------------------------------------------------------ language gate */}
      {showLangScreen && (
        <div
          className="lang-overlay"
          role="dialog"
          aria-modal="true"
          aria-label="Dil seçimi / Language selection"
        >
          <div className="lang-overlay-bg" aria-hidden="true">
            <img src={HERO_SRC} alt="" />
            <div className="lang-overlay-scrim" />
          </div>
          <div className="lang-inner">
            <div className="lang-brand">
              <img
                src={LOGO_SRC}
                alt="Alpine Descent"
                className="lang-logo"
                width={74}
                height={68}
              />
              <p className="lang-byline mono">
                TahaDev <span>/</span> <span lang="en">Unity 6</span>
              </p>
              <p className="lang-wordmark" lang="en">
                <span className="display">Alpine</span>
                <span className="serif">Descent</span>
              </p>
              <p className="lang-sponsor">{SPONSOR_LINE}</p>
            </div>

            <div className="lang-panel">
              <p className="lang-kicker mono">Dil Seçimi — Language</p>
              <h1 className="lang-title">
                <span className="display">Dil seçin</span>
                <span className="serif"> / choose language</span>
              </h1>
              <p className="lang-hint">
                {c.langOverlayHint} <span className="lang-hint-en">/ Pick a language to continue.</span>
              </p>

              <div className="lang-choices">
                <button type="button" className="lang-choice" onClick={() => handleSelectLang("tr")}>
                  <span className="lang-choice-code mono">TR</span>
                  <span className="lang-choice-body">
                    <span className="lang-choice-name display">Türkçe</span>
                    <span className="lang-choice-note">Türkçe olarak devam et</span>
                  </span>
                  <ArrowRight className="lang-choice-arrow" aria-hidden="true" />
                </button>
                <button type="button" className="lang-choice" onClick={() => handleSelectLang("en")}>
                  <span className="lang-choice-code mono">EN</span>
                  <span className="lang-choice-body">
                    <span className="lang-choice-name display" lang="en">
                      English
                    </span>
                    <span className="lang-choice-note" lang="en">
                      Continue in English
                    </span>
                  </span>
                  <ArrowRight className="lang-choice-arrow" aria-hidden="true" />
                </button>
              </div>

              <p className="lang-foot mono" lang="en">
                Alpine Descent — TahaDev
              </p>
            </div>
          </div>
        </div>
      )}

      {/* ---------------------------------------------------------------- header */}
      <header className={`site-header${headerSolid ? " is-solid" : ""}`}>
        <div className="scroll-progress" ref={progressRef} aria-hidden="true" />
        <div className="wrap header-inner">
          <a href="#top" className="brand" aria-label="Alpine Descent — TahaDev">
            <img src={LOGO_SRC} alt="" className="brand-logo" width={40} height={37} />
            <span className="brand-text">
              <span className="brand-name" lang="en">
                Alpine Descent
              </span>
              <span className="brand-sub">by TahaDev</span>
            </span>
          </a>

          <nav className="main-nav" aria-label={c.navAria}>
            {navItems.map((item) => (
              <a
                key={item.id}
                href={`#${item.id}`}
                className={`nav-link${activeSection === item.id ? " is-active" : ""}`}
                aria-current={activeSection === item.id ? "location" : undefined}
              >
                {item.label}
              </a>
            ))}
          </nav>

          <div className="header-actions">
            <button
              type="button"
              className="lang-btn"
              aria-label={c.langToggleAria}
              onClick={toggleLang}
            >
              <Globe aria-hidden="true" />
              <span>{lang.toUpperCase()}</span>
            </button>
            <button
              type="button"
              className="icon-btn"
              aria-label={c.themeAria}
              title={c.themeAria}
              onClick={() => setDark((d) => !d)}
            >
              {dark ? <Sun aria-hidden="true" /> : <Moon aria-hidden="true" />}
            </button>
            <a
              href="#oyna"
              className="btn btn-primary header-cta"
              onClick={() => setShowPlayer(true)}
            >
              <Play aria-hidden="true" />
              {c.navPlay}
            </a>
            <button
              type="button"
              className="icon-btn menu-btn"
              aria-label={menuOpen ? c.closeMenuAria : c.menuAria}
              aria-expanded={menuOpen}
              aria-controls="mobile-menu"
              onClick={() => setMenuOpen((v) => !v)}
            >
              {menuOpen ? <X aria-hidden="true" /> : <Menu aria-hidden="true" />}
            </button>
          </div>
        </div>
      </header>

      {/* ----------------------------------------------------------- mobile nav */}
      {menuOpen && (
        <div id="mobile-menu" className="mobile-menu" role="dialog" aria-modal="true" aria-label={c.navAria}>
          <nav className="mobile-nav">
            {navItems.map((item, i) => (
              <a
                key={item.id}
                href={`#${item.id}`}
                className="mobile-nav-link"
                onClick={() => setMenuOpen(false)}
              >
                <span className="mobile-nav-no mono" aria-hidden="true">
                  {String(i + 1).padStart(2, "0")}
                </span>
                <span className="mobile-nav-label display">{item.label}</span>
                <ArrowUpRight aria-hidden="true" />
              </a>
            ))}
          </nav>
          <div className="mobile-menu-foot">
            <a
              href="#oyna"
              className="btn btn-primary btn-lg"
              onClick={() => {
                setMenuOpen(false);
                setShowPlayer(true);
              }}
            >
              <Play aria-hidden="true" />
              {c.navPlay}
            </a>
            <p className="mono">{c.heroOverlayLeft}</p>
          </div>
        </div>
      )}

      <main id="main">
        {/* ------------------------------------------------------------- hero */}
        <section className="hero" aria-labelledby="hero-title">
          <div className="hero-bg" aria-hidden="true" />
          <div className="contours contours--hero" aria-hidden="true" />

          <div className="wrap hero-inner">
            <div className="hero-copy">
              <p className="hero-kicker mono">
                <span className="pulse-dot" aria-hidden="true" />
                {c.heroKicker}
                <span className="hero-kicker-sep" aria-hidden="true">
                  /
                </span>
                <span lang="en">Unity 6 · Web, PC &amp; Android</span>
              </p>

              <h1 id="hero-title" className="hero-title">
                <span className="hero-title-lead display">{c.heroLead}</span>
                <span className="hero-title-accent serif">{c.heroAccent}</span>
              </h1>

              <p className="hero-desc">{c.heroDesc}</p>

              <div className="hero-actions">
                <a
                  href="#oyna"
                  className="btn btn-primary btn-lg"
                  onClick={() => setShowPlayer(true)}
                >
                  <Play aria-hidden="true" />
                  {c.heroCtaPlay}
                </a>
                <a href="#ozellikler" className="btn btn-ghost btn-lg">
                  {c.heroCtaExplore}
                  <ArrowDown aria-hidden="true" />
                </a>
              </div>
            </div>

            <div className="hero-visual">
              <figure className="hero-card">
                <div className="hero-media">
                  <img
                    src={HERO_SRC}
                    alt={
                      lang === "tr"
                        ? "Alpine Descent oyun içi görüntüsü: kırmızı montlu bir kayakçı karlı dağların arasında"
                        : "Alpine Descent gameplay screenshot: a skier in a red jacket between snowy mountains"
                    }
                    width={1024}
                    height={551}
                    decoding="async"
                  />
                  <span className="hero-tag mono">
                    <span className="hero-tag-dot" aria-hidden="true" />
                    {c.heroTag}
                  </span>
                  <span className="hero-fps mono">60 FPS</span>
                  <span className="hero-caption mono">{c.heroOverlayLeft}</span>
                </div>
                <figcaption className="hero-card-foot">
                  <span className="hero-card-brand display" lang="en">
                    Alpine Descent
                  </span>
                  <span className="hero-card-meta mono">{c.heroCardMeta}</span>
                </figcaption>
              </figure>
            </div>
          </div>

          <div className="wrap hero-meta">
            <span className="hero-meta-left mono" lang="en">
              Web / Windows / Android
            </span>
            <a href="#oyna" className="hero-scroll mono">
              {c.heroScroll}
              <ArrowDown aria-hidden="true" />
            </a>
          </div>
        </section>

        {/* ------------------------------------------------------------ stats */}
        <div className="stats-band">
          <div className="wrap stats-grid">
            {stats.map((item) => (
              <div className="stat" key={item.label}>
                <span className="stat-value">{item.value}</span>
                <span className="stat-label">{item.label}</span>
              </div>
            ))}
          </div>
        </div>

        {/* ----------------------------------------------------------- ticker */}
        <div className="ticker" aria-hidden="true">
          <div className="ticker-track">
            {[0, 1].map((copyIndex) => (
              <div className="ticker-group" key={copyIndex}>
                {c.ticker.map((item) => (
                  <span className="ticker-item" key={item}>
                    {item}
                    <span className="ticker-star">✦</span>
                  </span>
                ))}
              </div>
            ))}
          </div>
        </div>

        {/* ----------------------------------------------------- play section */}
        <section id="oyna" className="section" aria-labelledby="play-title">
          <div className="wrap">
            <div className="section-head reveal" data-reveal>
              <div className="section-head-main">
                <p className="sec-kicker mono">
                  <span className="sec-no">01</span>
                  <span className="sec-slash">/</span>
                  {c.playKicker}
                </p>
                <h2 id="play-title" className="sec-title display">
                  {c.playTitle}
                </h2>
              </div>
              <p className="sec-note">{c.playNote}</p>
            </div>

            <div className="player-shell reveal" data-reveal>
              <div className="player-bar">
                <div className="player-bar-left mono">
                  <span className="player-dot" aria-hidden="true" />
                  <span lang="en">Unity WebGL</span>
                  <span className="player-bar-sep" aria-hidden="true">
                    /
                  </span>
                  <span>{showPlayer && playerState === "ready" ? c.playBarLive : c.playBarSpec}</span>
                </div>

                {showPlayer ? (
                  <div className="player-bar-actions">
                    <a
                      href="/game/index.html"
                      target="_blank"
                      rel="noopener noreferrer"
                      className="player-chip-link"
                    >
                      <ExternalLink aria-hidden="true" />
                      {c.fullscreen}
                    </a>
                    <button
                      type="button"
                      className="player-chip-link is-danger"
                      onClick={() => setShowPlayer(false)}
                    >
                      <X aria-hidden="true" />
                      {c.close}
                    </button>
                  </div>
                ) : (
                  <span className="player-bar-right mono" lang="en">
                    Unity 6 · URP
                  </span>
                )}
              </div>

              <div className="player-stage">
                {showPlayer ? (
                  playerState === "ready" ? (
                    <iframe
                      src="/game/index.html"
                      title="Alpine Descent WebGL"
                      allow="autoplay; fullscreen; gamepad"
                      allowFullScreen
                    />
                  ) : playerState === "missing" ? (
                    <div className="player-status">
                      <p className="player-status-title">{c.missingTitle}</p>
                      <p className="player-status-desc">
                        {c.missingDescPre}
                        <code>site/public/game/</code>
                        {c.missingDescPost}
                      </p>
                      <button
                        type="button"
                        className="player-chip-link"
                        onClick={() => setShowPlayer(false)}
                      >
                        {c.back}
                      </button>
                    </div>
                  ) : (
                    <div className="player-status" role="status">
                      <span className="loader-dots" aria-hidden="true">
                        <span />
                        <span />
                        <span />
                      </span>
                      <p className="player-status-title">{c.checking}</p>
                    </div>
                  )
                ) : (
                  <div className="player-idle">
                    <img src={HERO_SRC} alt="" />
                    <div className="player-idle-content">
                      <button
                        type="button"
                        className="play-orb"
                        aria-label={c.playTitle}
                        onClick={() => setShowPlayer(true)}
                      >
                        <Play aria-hidden="true" />
                      </button>
                      <p className="player-idle-title display">{c.playTitle}</p>
                      <p className="player-idle-desc">{c.previewDesc}</p>
                    </div>
                  </div>
                )}
              </div>
            </div>

            <div
              className="player-foot reveal"
              data-reveal
              style={{ "--d": "120ms" } as CSSProperties}
            >
              {c.playerHints.map((hint) => (
                <span className="player-hint" key={hint}>
                  {hint}
                </span>
              ))}
            </div>
          </div>
        </section>

        {/* ------------------------------------------------- downloads section */}
        <section
          id="indir"
          className="section section--tight-top"
          aria-labelledby="dl-title"
        >
          <div className="wrap">
            <div className="section-head reveal" data-reveal>
              <div className="section-head-main">
                <p className="sec-kicker mono">
                  <span className="sec-no">02</span>
                  <span className="sec-slash">/</span>
                  {c.dlKicker}
                </p>
                <h2 id="dl-title" className="sec-title display">
                  {c.dlTitle}
                </h2>
              </div>
              <p className="sec-note">{c.dlDesc}</p>
            </div>

            <div className="dl-grid">
              {downloads.map((item, i) => {
                const Icon = item.icon;
                const info = builds[item.id];
                const size = formatSize(info.size, lang);
                const statusLabel =
                  info.state === "ready"
                    ? c.readyBadge
                    : info.state === "missing"
                      ? c.notYet
                      : c.dlChecking;
                return (
                  <article
                    key={item.id}
                    className={`dl-card dl-card--${item.id} reveal`}
                    data-state={info.state}
                    data-reveal
                    style={{ "--d": `${i * 100}ms` } as CSSProperties}
                  >
                    <div className="dl-top">
                      <span className="dl-icon" aria-hidden="true">
                        <Icon />
                      </span>
                      <span className="dl-index mono">{String(i + 1).padStart(2, "0")}</span>
                    </div>

                    <div className="dl-body">
                      <h3 className="dl-name display" lang="en">
                        {item.title}
                      </h3>
                      <p className="dl-sub mono" lang={item.id === "windows" ? "en" : undefined}>
                        {item.subtitle}
                      </p>
                    </div>

                    <div className="dl-foot">
                      <div className="dl-file-wrap">
                        <span className="dl-file">{item.fileName}</span>
                        <span className="dl-meta mono">
                          <span
                            className={`dl-status${
                              info.state === "ready" ? " is-ok" : info.state === "checking" ? " is-checking" : ""
                            }`}
                          >
                            {statusLabel}
                          </span>
                          {size && <span>{size}</span>}
                        </span>
                      </div>

                      {info.state === "ready" ? (
                        <a
                          href={item.href}
                          download={item.fileName}
                          className="btn btn-primary dl-cta"
                        >
                          <Download aria-hidden="true" />
                          {c.dlBtn}
                          <ArrowUpRight aria-hidden="true" />
                        </a>
                      ) : (
                        <span className="dl-pending" aria-disabled="true">
                          {info.state === "checking" ? c.dlChecking : c.notYet}
                        </span>
                      )}
                    </div>
                  </article>
                );
              })}
            </div>
          </div>
        </section>

        {/* -------------------------------------------------- features section */}
        <section id="ozellikler" className="section section--tint" aria-labelledby="feat-title">
          <div className="wrap">
            <div className="section-head reveal" data-reveal>
              <div className="section-head-main">
                <p className="sec-kicker mono">
                  <span className="sec-no">03</span>
                  <span className="sec-slash">/</span>
                  {c.featKicker}
                </p>
                <h2 id="feat-title" className="sec-title display">
                  {c.featTitle}
                </h2>
              </div>
              <p className="sec-note">{c.featNote}</p>
            </div>

            <div className="feat-grid">
              <article className="feat-card reveal" data-reveal>
                <div className="feat-top">
                  <span className="feat-index mono">01</span>
                  <span className="feat-icon" aria-hidden="true">
                    <Eye />
                  </span>
                </div>
                <h3 className="feat-title">{c.feat1Title}</h3>
                <p className="feat-desc">
                  {c.feat1DescPre}
                  <kbd>C</kbd> / <kbd>V</kbd>
                  {c.feat1DescMid}
                  <strong>{c.feat1DescKey}</strong>
                  {c.feat1DescPost}
                </p>
              </article>

              <article
                className="feat-card reveal"
                data-reveal
                style={{ "--d": "90ms" } as CSSProperties}
              >
                <div className="feat-top">
                  <span className="feat-index mono">02</span>
                  <span className="feat-icon" aria-hidden="true">
                    <Heart />
                  </span>
                </div>
                <h3 className="feat-title">{c.feat2Title}</h3>
                <p className="feat-desc">{c.feat2Desc}</p>
              </article>

              <article
                className="feat-card reveal"
                data-reveal
                style={{ "--d": "180ms" } as CSSProperties}
              >
                <div className="feat-top">
                  <span className="feat-index mono">03</span>
                  <span className="feat-icon" aria-hidden="true">
                    <Music />
                  </span>
                </div>
                <h3 className="feat-title">
                  {c.feat3TitlePre}
                  <span lang="en">{c.feat3TitleKey}</span>
                </h3>
                <p className="feat-desc">{c.feat3Desc}</p>
              </article>
            </div>
          </div>
        </section>

        {/* -------------------------------------------------- surfaces section */}
        <section id="yuzeyler" className="section" aria-labelledby="surf-title">
          <div className="wrap">
            <div className="section-head reveal" data-reveal>
              <div className="section-head-main">
                <p className="sec-kicker mono">
                  <span className="sec-no">04</span>
                  <span className="sec-slash">/</span>
                  {c.surfKicker}
                </p>
                <h2 id="surf-title" className="sec-title display">
                  {c.surfTitle}
                </h2>
              </div>
              <p className="sec-note">
                {c.surfDescPre}
                <code className="inline-code">SurfaceProfile</code>
                {c.surfDescPost}
              </p>
            </div>

            <div className="surf-grid">
              {SURFACES.map((s, i) => {
                const SurfIcon = s.tone === "packed" ? Layers : s.tone === "powder" ? Wind : Snowflake;
                return (
                  <article
                    key={s.tag}
                    className={`surf-card surf-card--${s.tone} reveal`}
                    data-reveal
                    style={{ "--d": `${i * 90}ms` } as CSSProperties}
                  >
                    <div className="surf-top">
                      <span className="surf-tag mono" lang="en">
                        {s.tag}
                      </span>
                      <SurfIcon className="surf-glyph" aria-hidden="true" />
                    </div>

                    <h3 className="surf-name">{s.name}</h3>

                    <div className="surf-data">
                      <div className="surf-row">
                        <span className="surf-label mono">{c.friction}</span>
                        <span className="surf-value">{s.friction.toFixed(3)}</span>
                        <span className="surf-meter">
                          <span
                            className="surf-meter-fill"
                            style={
                              { "--v": `${Math.round((s.friction / 0.08) * 100)}%` } as CSSProperties
                            }
                          />
                        </span>
                      </div>
                      <div className="surf-row">
                        <span className="surf-label mono">{c.grip}</span>
                        <span className="surf-value">{s.grip.toFixed(2)} g</span>
                        <span className="surf-meter">
                          <span
                            className="surf-meter-fill"
                            style={
                              { "--v": `${Math.round((s.grip / 1.3) * 100)}%` } as CSSProperties
                            }
                          />
                        </span>
                      </div>
                      <div className="surf-row">
                        <span className="surf-label mono">{c.spray}</span>
                        <span className="surf-value">{sprayText(s.spray)}</span>
                        <span className="surf-meter">
                          <span
                            className="surf-meter-fill"
                            style={
                              { "--v": `${Math.round((s.spray / 2.2) * 100)}%` } as CSSProperties
                            }
                          />
                        </span>
                      </div>
                    </div>
                  </article>
                );
              })}
            </div>
          </div>
        </section>

        {/* ---------------------------------------------------- levels section */}
        <section id="seviyeler" className="section" aria-labelledby="lvl-title">
          <div className="wrap">
            <div className="section-head reveal" data-reveal>
              <div className="section-head-main">
                <p className="sec-kicker mono">
                  <span className="sec-no">05</span>
                  <span className="sec-slash">/</span>
                  {c.lvlKicker}
                </p>
                <h2 id="lvl-title" className="sec-title display">
                  {c.lvlTitle}
                </h2>
              </div>
              <p className="sec-note">{c.lvlHint}</p>
            </div>

            <div className="lvl-panel reveal" data-reveal>
              <div className="contours contours--lvl" aria-hidden="true" />

              <div className="lvl-top">
                <div className="lvl-number-wrap">
                  <span className="lvl-caption mono">{c.lvlLabel}</span>
                  <div className="lvl-number-row">
                    <span className="lvl-number" aria-hidden="true">
                      {String(level).padStart(2, "0")}
                    </span>
                    <span className="lvl-total" aria-hidden="true">
                      {c.lvlTotal}
                    </span>
                  </div>
                </div>
                <span className={`lvl-badge lvl-badge--${tier}`}>{levelBadge.label}</span>
              </div>

              <div className="lvl-slider-wrap">
                <input
                  type="range"
                  min={1}
                  max={25}
                  step={1}
                  value={level}
                  aria-label={c.lvlSliderAria}
                  aria-valuetext={`${c.lvlLabel} ${level} / 25 — ${levelBadge.label}`}
                  onChange={(e) => setLevel(Number(e.target.value))}
                  className="lvl-range"
                />
                <div className="lvl-ticks" aria-hidden="true">
                  <span>01</span>
                  <span>05</span>
                  <span>10</span>
                  <span>15</span>
                  <span>20</span>
                  <span>25</span>
                </div>
              </div>

              <div className="lvl-stats">
                {levelStats.map((stat) => (
                  <div className="lvl-stat" key={stat.label}>
                    <span className="lvl-stat-label mono">{stat.label}</span>
                    <span className="lvl-stat-value">{stat.value}</span>
                  </div>
                ))}
              </div>
            </div>
          </div>
        </section>

        {/* --------------------------------------------------- controls section */}
        <section id="kontroller" className="section" aria-labelledby="ctrl-title">
          <div className="wrap">
            <div className="ctrl-layout">
              <div className="ctrl-aside reveal" data-reveal>
                <p className="sec-kicker mono">
                  <span className="sec-no">06</span>
                  <span className="sec-slash">/</span>
                  {c.ctrlKicker}
                </p>
                <h2 id="ctrl-title" className="sec-title display">
                  {c.ctrlTitle}
                </h2>

                <div
                  className="ctrl-tabs"
                  role="tablist"
                  aria-label={c.ctrlAria}
                  onKeyDown={onTabsKeyDown}
                >
                  {controlTabs.map((tab, i) => {
                    const TabIcon = tab.icon;
                    const active = mode === tab.id;
                    return (
                      <button
                        key={tab.id}
                        id={`ctrl-tab-${tab.id}`}
                        type="button"
                        role="tab"
                        aria-selected={active}
                        aria-controls="ctrl-panel"
                        tabIndex={active ? 0 : -1}
                        className={`ctrl-tab${active ? " is-active" : ""}`}
                        onClick={() => setMode(tab.id)}
                      >
                        <TabIcon aria-hidden="true" />
                        <span>{c.ctrlTabs[tab.id]}</span>
                        <span className="ctrl-tab-no mono" aria-hidden="true">
                          0{i + 1}
                        </span>
                      </button>
                    );
                  })}
                </div>
              </div>

              <div
                className="ctrl-panel reveal"
                data-reveal
                role="tabpanel"
                id="ctrl-panel"
                aria-labelledby={`ctrl-tab-${mode}`}
              >
                <ul className="ctrl-list ctrl-panel-inner" key={mode}>
                  {CONTROLS[mode].map((item) => (
                    <li className="ctrl-row" key={item.key}>
                      <kbd className="keycap">{item.key}</kbd>
                      <span className="ctrl-desc">{item.desc}</span>
                    </li>
                  ))}
                </ul>
              </div>
            </div>
          </div>
        </section>
      </main>

      {/* ---------------------------------------------------------------- footer */}
      <footer className="site-footer">
        <div className="contours contours--footer" aria-hidden="true" />
        <div className="wrap">
          <div className="footer-top">
            <div className="footer-brand">
              <img src={LOGO_SRC} alt="" className="footer-logo" width={46} height={44} />
              <div>
                <p className="footer-brand-name">
                  TahaDev <span aria-hidden="true">|</span>{" "}
                  <span style={{ opacity: 0.7 }} lang="en">
                    Alpine Descent
                  </span>
                </p>
                <p className="footer-sponsor">{SPONSOR_LINE}</p>
              </div>
            </div>
            <a href="#top" className="footer-top-link mono">
              {c.backToTop}
              <ArrowUp aria-hidden="true" />
            </a>
          </div>

          <div className="footer-wordmark" aria-hidden="true" lang="en">
            Alpine Descent
          </div>

          <div className="footer-bottom mono">
            <span>{c.copyright}</span>
            <span lang="en">{c.footerTech}</span>
          </div>
        </div>
      </footer>
    </div>
  );
}
