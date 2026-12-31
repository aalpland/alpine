using UnityEngine;

namespace AlpineSki
{
    [RequireComponent(typeof(BoxCollider))]
    public class FinishLine : MonoBehaviour
    {
        public GameManager game;

        void Reset() => GetComponent<BoxCollider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<SkiController>() != null) game.Finish();
        }
    }
}
