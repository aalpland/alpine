using UnityEngine;

namespace AlpineSki
{
    public enum SnowType { Packed, Powder, Ice }

    /// <summary>Bir kar yüzeyinin fizik, ses ve efekt ayarları.</summary>
    [CreateAssetMenu(menuName = "AlpineSki/Surface Profile")]
    public class SurfaceProfile : ScriptableObject
    {
        public SnowType type = SnowType.Packed;
        [Tooltip("Kayma sürtünme katsayısı")] public float friction = 0.05f;
        [Tooltip("Kenar tutuşu (g cinsinden en yüksek yanal ivme)")] public float edgeGrip = 1.3f;
        [Tooltip("Dönüş tepkisi çarpanı")] public float turnResponse = 1f;
        [Tooltip("Hızla doğrusal artan batma direnci (1/s)")] public float plowDrag = 0f;
        [Tooltip("Yan kayma (skid) direnci")] public float skidResistance = 0.6f;
        [Tooltip("Hockey stop fren katsayısı")] public float brakeFriction = 0.75f;
        public float sprayMultiplier = 1f;
        public float cameraRoughness = 1f;
    }
}
