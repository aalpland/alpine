using UnityEngine;

namespace AlpineSki
{
    /// <summary>Carving, hava süresi ve spin puanları; ardışık hareketlerde kombo.</summary>
    public class ScoreSystem : MonoBehaviour
    {
        public SkiController skier;
        public float comboWindow = 5f;
        public int Score { get; private set; }
        public int Combo { get; private set; } = 1;
        public string LastTrick { get; private set; } = "";
        float comboTimer, carveTime, carveBuffer;

        void OnEnable() { skier.Landed += OnLanded; skier.Fell += OnFell; }
        void OnDisable() { skier.Landed -= OnLanded; skier.Fell -= OnFell; }

        void Update()
        {
            if (!skier.ControlEnabled) return;
            if ((comboTimer -= Time.deltaTime) <= 0f) { Combo = 1; LastTrick = ""; }

            if (skier.Grounded && skier.Carve > 0.5f && skier.SpeedKmh > 35f)
            {
                carveTime += Time.deltaTime;
                carveBuffer += skier.SpeedKmh * Time.deltaTime * Combo * 0.5f;
                int whole = (int)carveBuffer;
                Score += whole;
                carveBuffer -= whole;
                if (carveTime > 1f) { AddTrick(25, "CARVE"); carveTime = 0f; }
            }
            else carveTime = 0f;
        }

        void OnLanded(float air, float spin, bool clean)
        {
            if (!clean || air < 0.5f) return;
            int halfTurns = Mathf.RoundToInt(spin / 180f);
            int points = Mathf.RoundToInt(air * 100f) + halfTurns * 150;
            AddTrick(points, halfTurns > 0 ? $"{halfTurns * 180} SPIN" : "BIG AIR");
        }

        void AddTrick(int points, string name)
        {
            Score += points * Combo;
            LastTrick = $"{name} +{points * Combo}";
            Combo = Mathf.Min(Combo + 1, 8);
            comboTimer = comboWindow;
        }

        void OnFell() { Combo = 1; comboTimer = 0f; LastTrick = "DÜŞTÜN!"; }
    }
}
