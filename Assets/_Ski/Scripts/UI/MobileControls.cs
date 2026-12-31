using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AlpineSki
{
    /// <summary>Dokunmatik düğmeler, isteğe bağlı eğme ile yönlendirme ve mobil ayarlar.</summary>
    public class MobileControls : MonoBehaviour
    {
        public static float Steer { get; private set; }
        public static bool Tuck { get; private set; }
        public static bool Brake { get; private set; }
        public static bool Jump { get; private set; }

        const string TiltKey = "tilt";
        GameManager game;
        HoldButton left, right, tuck, brake, jump;
        GameObject playRoot, tiltButton;
        TextMeshProUGUI tiltLabel;
        RectTransform safe;
        bool useTilt;

        public void Init(GameManager manager)
        {
            game = manager;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
            useTilt = PlayerPrefs.GetInt(TiltKey, 0) == 1;

            var canvas = new GameObject("TouchCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            var c = canvas.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 10;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            safe = Full(canvas.transform, "Safe");
            playRoot = Full(safe, "Play").gameObject;
            Transform p = playRoot.transform;
            var bl = Vector2.zero;
            var br = new Vector2(1f, 0f);
            left = Hold(p, "<", bl, new Vector2(40f, 40f), new Vector2(230f, 230f));
            right = Hold(p, ">", bl, new Vector2(300f, 40f), new Vector2(230f, 230f));
            jump = Hold(p, "ZIPLA", br, new Vector2(-40f, 40f), new Vector2(250f, 250f));
            brake = Hold(p, "FREN", br, new Vector2(-320f, 40f), new Vector2(200f, 180f));
            tuck = Hold(p, "HIZLAN", br, new Vector2(-40f, 320f), new Vector2(250f, 160f));

            var pause = Box(p, new Vector2(1f, 1f), new Vector2(-40f, -170f), new Vector2(110f, 90f), "II");
            pause.AddComponent<Button>().onClick.AddListener(game.TogglePause);

            var camBtn = Box(p, new Vector2(1f, 1f), new Vector2(-170f, -170f), new Vector2(110f, 90f), "GÖR");
            camBtn.AddComponent<Button>().onClick.AddListener(() =>
            {
                if (Camera.main != null && Camera.main.TryGetComponent(out SkiCameraRig rig))
                    rig.ToggleView();
            });

            tiltButton = Box(safe, bl, new Vector2(40f, 40f), new Vector2(380f, 90f), "");
            tiltLabel = tiltButton.GetComponentInChildren<TextMeshProUGUI>();
            tiltButton.AddComponent<Button>().onClick.AddListener(ToggleTilt);
            ApplyTilt();
        }

        void Update()
        {
            if (game == null) return;
            ApplySafeArea(safe);
            bool playing = game.State == GameState.Playing || game.State == GameState.Countdown;
            playRoot.SetActive(playing);
            tiltButton.SetActive(game.State == GameState.Menu && game.CanStartFromInput);

            float target = 0f;
            if (left.Held) target -= 1f;
            if (right.Held) target += 1f;
            if (useTilt && Accelerometer.current != null && target == 0f)
                target = Mathf.Clamp(Accelerometer.current.acceleration.ReadValue().x / 0.35f, -1f, 1f);
            Steer = playing ? Mathf.MoveTowards(Steer, target, 7f * Time.unscaledDeltaTime) : 0f;
            Tuck = tuck.Held;
            Brake = brake.Held;
            Jump = jump.Held;
        }

        void ToggleTilt()
        {
            useTilt = !useTilt;
            PlayerPrefs.SetInt(TiltKey, useTilt ? 1 : 0);
            ApplyTilt();
        }

        void ApplyTilt()
        {
            if (Accelerometer.current != null)
            {
                if (useTilt) InputSystem.EnableDevice(Accelerometer.current);
                else InputSystem.DisableDevice(Accelerometer.current);
            }
            tiltLabel.text = useTilt ? "EĞME: AÇIK" : "EĞME: KAPALI";
        }

        void OnDisable() { Steer = 0f; Tuck = Brake = Jump = false; }

        /// <summary>Çentik ve yuvarlak köşelerden kaçınır.</summary>
        public static void ApplySafeArea(RectTransform rt)
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            Rect a = Screen.safeArea;
            rt.anchorMin = new Vector2(a.xMin / Screen.width, a.yMin / Screen.height);
            rt.anchorMax = new Vector2(a.xMax / Screen.width, a.yMax / Screen.height);
        }

        static RectTransform Full(Transform parent, string name)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static GameObject Box(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label)
        {
            var go = new GameObject("Touch", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(0.08f, 0.2f, 0.35f, 0.45f);

            var labelRect = Full(go.transform, "Label");
            labelRect.offsetMin = new Vector2(10f, 4f);
            labelRect.offsetMax = new Vector2(-10f, -4f);
            var text = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = label;
            text.fontSize = 44;
            text.enableAutoSizing = true;
            text.fontSizeMin = 20f;
            text.fontSizeMax = 44f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return go;
        }

        static HoldButton Hold(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size)
            => Box(parent, anchor, pos, size, label).AddComponent<HoldButton>();
    }
}
