using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Video;

namespace AlpineSki
{
    /// <summary>HUD ve menüleri kodla kurar; prefab gerekmez. TMP Essentials gerekir.</summary>
    public class HUDController : MonoBehaviour
    {
        public GameManager game;
        [Tooltip("Higgsfield'dan indirilen menü döngü videosu (opsiyonel)")]
        public VideoClip menuVideo;
        [Tooltip("Bitiş ekranı videosu (opsiyonel)")]
        public VideoClip finishVideo;

        [Tooltip("Editörde dokunmatik düğmeleri denemek için işaretle")]
        public bool forceMobileUI;
        bool mobile;

        TextMeshProUGUI speed, slope, distance, timer, score, combo, center, result;
        TextMeshProUGUI startBtnText, quitBtnText, langBtnText, menuMusicBtnText;
        TextMeshProUGUI resumeBtnText, restartBtnText, pauseMainMenuBtnText, pauseMusicBtnText;
        TextMeshProUGUI retryBtnText, nextBtnText, finishMainMenuBtnText;
        Image balanceFill;
        GameObject hud, menu, pause, finish, nextButton, languagePanel;
        bool languageOpen;
        VideoPlayer player;
        RawImage videoImage;
        RenderTexture texture;
        GameState shown = (GameState)(-1);

        void Start()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem))
                    .AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = canvas.transform;

            BuildVideo(root);

            hud = Panel(root, "HUD", Color.clear);
            speed = Text(hud.transform, new Vector2(1f, 0f), new Vector2(-50f, 52f), 80, TextAlignmentOptions.BottomRight, 460f);
            slope = Text(hud.transform, new Vector2(0f, 0f), new Vector2(50f, 98f), 32, TextAlignmentOptions.BottomLeft, 480f);
            distance = Text(hud.transform, new Vector2(0f, 0f), new Vector2(50f, 48f), 32, TextAlignmentOptions.BottomLeft, 480f);
            timer = Text(hud.transform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), 54, TextAlignmentOptions.Top, 420f);
            score = Text(hud.transform, new Vector2(1f, 1f), new Vector2(-50f, -30f), 44, TextAlignmentOptions.TopRight, 460f);
            combo = Text(hud.transform, new Vector2(1f, 1f), new Vector2(-50f, -104f), 30, TextAlignmentOptions.TopRight, 520f);
            Box(hud.transform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(360f, 10f), new Color(0, 0, 0, 0.4f));
            balanceFill = Box(hud.transform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(360f, 10f), Color.white);

            menu = Panel(root, "Menu", new Color(0.02f, 0.05f, 0.1f, 0.35f));
            var menuTitle = Text(menu.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), 110, TextAlignmentOptions.Center, 1400f);
            menuTitle.text = "ALPINE DESCENT";
            startBtnText = ButtonLabel(menu.transform, "", 40f, game.StartRace);
            langBtnText = ButtonLabel(menu.transform, "", -50f, () => SetLanguageOpen(true));
            menuMusicBtnText = ButtonLabel(menu.transform, "", -140f, ToggleMusic);
            if (!Application.isMobilePlatform) quitBtnText = ButtonLabel(menu.transform, "", -230f, Application.Quit);

            pause = Panel(root, "Pause", new Color(0, 0, 0, 0.6f));
            resumeBtnText = ButtonLabel(pause.transform, "", 135f, game.TogglePause);
            restartBtnText = ButtonLabel(pause.transform, "", 45f, game.Restart);
            pauseMusicBtnText = ButtonLabel(pause.transform, "", -45f, ToggleMusic);
            pauseMainMenuBtnText = ButtonLabel(pause.transform, "", -135f, game.MainMenu);

            finish = Panel(root, "Finish", new Color(0, 0, 0, 0.55f));
            result = Text(finish.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 210f), 46, TextAlignmentOptions.Center, 1100f);
            result.rectTransform.sizeDelta = new Vector2(1100f, 290f);
            result.textWrappingMode = TextWrappingModes.Normal;
            retryBtnText = ButtonLabel(finish.transform, "", -30f, game.Restart);
            nextButton = Button(finish.transform, "", -120f, game.NextLevel, out nextBtnText);
            finishMainMenuBtnText = ButtonLabel(finish.transform, "", -210f, game.MainMenu);

            // Dil seçimi ekranı (ilk açılışta otomatik görünür, menüden tekrar açılabilir)
            languagePanel = Panel(root, "LanguageSelect", new Color(0.02f, 0.05f, 0.12f, 0.92f));
            var langTitle = Text(languagePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), 58, TextAlignmentOptions.Center, 1400f);
            langTitle.text = "DİL SEÇİN  /  SELECT LANGUAGE";
            Button(languagePanel.transform, "TÜRKÇE", 95f, () => ChooseLanguage(AppLanguage.TR));
            Button(languagePanel.transform, "ENGLISH", 5f, () => ChooseLanguage(AppLanguage.EN));
            Button(languagePanel.transform, "DEUTSCH", -85f, () => ChooseLanguage(AppLanguage.DE));
            Button(languagePanel.transform, "ESPAÑOL", -175f, () => ChooseLanguage(AppLanguage.ES));

            center = Text(root, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), 120, TextAlignmentOptions.Center, 600f);

            mobile = forceMobileUI || Application.isMobilePlatform;
            if (mobile)
            {
                // Alt köşeler düğmelere kalsın: hız ve bilgiler sol üste çakışmayacak aralıklarla taşınır.
                TopLeft(speed, -24f, TextAlignmentOptions.TopLeft);
                TopLeft(slope, -138f, TextAlignmentOptions.TopLeft);
                TopLeft(distance, -188f, TextAlignmentOptions.TopLeft);
                gameObject.AddComponent<MobileControls>().Init(game);
            }

            GameLanguage.Changed += RefreshTexts;
            RefreshTexts();
            SetLanguageOpen(!GameLanguage.HasSelected);
        }

        void Update()
        {
            if (game.State != shown) Show(game.State);
            var k = game.skier;
            if (mobile) MobileControls.ApplySafeArea((RectTransform)hud.transform);

            speed.text = $"{k.SpeedKmh:0}<size=40%> {GameLanguage.T("speed_unit")}</size>";
            slope.text = $"{GameLanguage.T("slope")} {k.SlopeAngle:0}°";
            distance.text = $"{GameLanguage.T("distance")} {game.Distance:0} m";
            timer.text = Format(game.RaceTime);
            score.text = game.score.Score.ToString("N0");
            combo.text = game.score.Combo > 1 ? $"x{game.score.Combo}  {game.score.LastTrick}" : game.score.LastTrick;
            balanceFill.rectTransform.sizeDelta = new Vector2(360f * Mathf.Clamp01(k.Balance), 10f);
            balanceFill.color = Color.Lerp(Color.red, Color.white, k.Balance);
            center.text = game.State == GameState.Countdown ? Mathf.CeilToInt(game.Countdown).ToString() : "";
        }

        void Show(GameState state)
        {
            shown = state;
            bool celebrating = state == GameState.Finished && !game.Failed;
            hud.SetActive(state != GameState.Menu && !celebrating);
            menu.SetActive(state == GameState.Menu && !languageOpen);
            pause.SetActive(state == GameState.Paused);
            finish.SetActive(state == GameState.Finished && game.Failed);
            if (languagePanel != null) languagePanel.SetActive(state == GameState.Menu && languageOpen);
            game.CanStartFromInput = !languageOpen;

            VideoClip clip = state == GameState.Menu ? menuVideo : (state == GameState.Finished && game.Failed) ? finishVideo : null;
            if (videoImage != null)
            {
                videoImage.gameObject.SetActive(clip != null);
                if (clip != null) { player.clip = clip; player.Play(); } else player.Stop();
            }

            if (state == GameState.Finished && game.Failed)
            {
                RefreshFinishText();
                nextButton.SetActive(game.HasNextLevel);
            }
        }

        void SetLanguageOpen(bool open)
        {
            languageOpen = open;
            game.CanStartFromInput = !open;
            if (languagePanel != null) languagePanel.SetActive(open && game.State == GameState.Menu);
            if (menu != null) menu.SetActive(!open && game.State == GameState.Menu);
        }

        void ChooseLanguage(AppLanguage lang)
        {
            GameLanguage.Set(lang);
            SetLanguageOpen(false);
        }

        void ToggleMusic()
        {
            if (AtariMusicPlayer.Instance != null)
                AtariMusicPlayer.Instance.ToggleMute();
            RefreshMusicLabels();
        }

        void RefreshTexts()
        {
            if (startBtnText != null) startBtnText.text = GameLanguage.T("start");
            if (quitBtnText != null) quitBtnText.text = GameLanguage.T("quit");
            if (langBtnText != null) langBtnText.text = GameLanguage.T("lang_btn");
            if (resumeBtnText != null) resumeBtnText.text = GameLanguage.T("resume");
            if (restartBtnText != null) restartBtnText.text = GameLanguage.T("restart");
            if (pauseMainMenuBtnText != null) pauseMainMenuBtnText.text = GameLanguage.T("main_menu");
            if (retryBtnText != null) retryBtnText.text = GameLanguage.T("retry");
            if (nextBtnText != null) nextBtnText.text = GameLanguage.T("next_level");
            if (finishMainMenuBtnText != null) finishMainMenuBtnText.text = GameLanguage.T("main_menu");
            RefreshMusicLabels();
            if (game != null && game.State == GameState.Finished && game.Failed) RefreshFinishText();
        }

        void RefreshMusicLabels()
        {
            bool muted = AtariMusicPlayer.Instance != null && AtariMusicPlayer.Instance.IsMuted;
            string label = GameLanguage.T(muted ? "music_off" : "music_on");
            if (menuMusicBtnText != null) menuMusicBtnText.text = label;
            if (pauseMusicBtnText != null) pauseMusicBtnText.text = label;
        }

        void RefreshFinishText()
        {
            string title = GameLanguage.T(game.OutOfLives ? "out_of_lives" : "time_up");
            string best = game.BestTime > 0f ? Format(game.BestTime) : "--:--.--";
            result.text = $"{title}\n{Format(game.RaceTime)}\n{GameLanguage.T("score")} {game.score.Score:N0}\n{GameLanguage.T("best")} {best}";
        }

        static void TopLeft(TextMeshProUGUI t, float y, TextAlignmentOptions align)
        {
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(40f, y);
            t.alignment = align;
        }

        static string Format(float t) => $"{(int)t / 60:00}:{t % 60f:00.00}";

        void BuildVideo(Transform root)
        {
            if (menuVideo == null && finishVideo == null) return;
            var go = new GameObject("Video", typeof(RectTransform), typeof(RawImage));
            var rt = (RectTransform)go.transform;
            rt.SetParent(root, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            videoImage = go.GetComponent<RawImage>();
            videoImage.raycastTarget = false;
            texture = new RenderTexture(1920, 1080, 0);
            videoImage.texture = texture;
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = true;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = texture;
        }

        void OnDestroy()
        {
            GameLanguage.Changed -= RefreshTexts;
            if (texture != null) { texture.Release(); Destroy(texture); }
        }

        static GameObject Panel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = color.a > 0f;
            return go;
        }

        static Image Box(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject("Box", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        static TextMeshProUGUI Text(Transform parent, Vector2 anchor, Vector2 pos, int size, TextAlignmentOptions align, float width = 900f)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(width, size * 1.4f);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.fontSize = size;
            t.enableAutoSizing = true;
            t.fontSizeMin = Mathf.Max(16f, size * 0.55f);
            t.fontSizeMax = size;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        static GameObject Button(Transform parent, string label, float y, UnityEngine.Events.UnityAction action)
            => Button(parent, label, y, action, out _);

        static TextMeshProUGUI ButtonLabel(Transform parent, string label, float y, UnityEngine.Events.UnityAction action)
        {
            Button(parent, label, y, action, out var text);
            return text;
        }

        static GameObject Button(Transform parent, string label, float y, UnityEngine.Events.UnityAction action, out TextMeshProUGUI text)
        {
            var image = Box(parent, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(460f, 72f),
                            new Color(0.08f, 0.2f, 0.35f, 0.9f));
            var button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.onClick.AddListener(action);
            var go = new GameObject("Label", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(image.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(20f, 6f);
            rt.offsetMax = new Vector2(-20f, -6f);
            text = go.AddComponent<TextMeshProUGUI>();
            text.text = label;
            text.fontSize = 34;
            text.enableAutoSizing = true;
            text.fontSizeMin = 18f;
            text.fontSizeMax = 34f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return image.gameObject;
        }
    }
}
