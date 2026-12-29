using UnityEngine;
namespace EmberArena
{
    public sealed class CentipedeSegment : MonoBehaviour
    {
        public bool Alive;
        public void SetAlive(bool alive){Alive=alive;gameObject.SetActive(alive);}
    }
}
