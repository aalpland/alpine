using UnityEngine;

namespace AlpineSki
{
    /// <summary>Kayakçı taşın içinden geçer; her taş 1 can götürür. Üstünden zıplanabilir.</summary>
    public class RockObstacle : MonoBehaviour
    {
        bool hit;

        void OnTriggerEnter(Collider other)
        {
            if (hit) return;
            var skier = other.GetComponentInParent<SkiController>();
            if (skier == null) return;
            hit = true;
            skier.HitObstacle();
        }
    }
}
