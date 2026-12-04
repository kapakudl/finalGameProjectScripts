using UnityEngine;

namespace SoulDungeon
{
    public class SoulGate : MonoBehaviour
    {
        public DungeonRoom room;
        public BoxCollider2D blocker;
        public SpriteRenderer visual;

        public void SetOpen(bool open)
        {
            blocker.enabled = !open;
            visual.color = open ? Color.green : new Color(0.7f, 0.2f, 0.45f);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<Hero>() == room.run.hero) room.run.Cross(room);
        }
    }
}
