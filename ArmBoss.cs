using System.Collections;
using UnityEngine;

namespace SoulDungeon
{
    public class ArmBoss : MonoBehaviour, IShotTarget
    {
        public DungeonRoom room;
        public int maxHP = 65;
        public int HP { get; private set; }
        [Min(.1f)] public float warningTime = .95f, recoveryTime = 1.55f;
        public Transform[] shoulders, arms;
        public SpriteRenderer[] fists, zones;
        public BoxCollider2D[] weakSpots;
        private readonly Vector2[] rest = new Vector2[2];
        private readonly Color idle = new Color(.63f, .42f, .72f);
        private int hand;
        private bool exposed;

        void OnEnable()
        {
            HP = maxHP;
            for (int i = 0; i < 2; i++) rest[i] = fists[i].transform.position;
            HideZones();
            StartCoroutine(Fight());
        }

        void LateUpdate()
        {
            for (int i = 0; i < 2; i++)
            {
                Vector2 start = shoulders[i].position;
                Vector2 end = fists[i].transform.position;
                Vector2 offset = end - start;
                arms[i].position = (start + end) * .5f;
                arms[i].rotation = Quaternion.Euler(0, 0, Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg);
                arms[i].localScale = new Vector3(offset.magnitude, .48f, 1);
            }
        }

        IEnumerator Fight()
        {
            yield return new WaitForSeconds(1);
            while (room.run.State == DungeonRun.Outcome.Playing)
            {
                yield return Slam();
                yield return Sweep();
                yield return Eruption();
            }
        }

        Vector2 LocalHero => room.run.hero.transform.position - room.transform.position;
        Vector2 World(float x, float y) => (Vector2)room.transform.position + new Vector2(x, y);

        IEnumerator Slam()
        {
            Vector2 player = LocalHero;
            Vector2 target = World(Mathf.Clamp(player.x, -6.5f, 6.5f), Mathf.Clamp(player.y, -3, 2));
            Vector2 size = new Vector2(2.1f, 2.1f);
            Zone(0, target, size, false);
            yield return Travel(hand, rest[hand] + Vector2.up * .65f, warningTime);
            yield return Travel(hand, target, .15f);
            yield return ActiveZone(target, size, .25f);
            yield return Recover();
        }

        IEnumerator Sweep()
        {
            float y = Mathf.Clamp(LocalHero.y, -2.7f, 1.8f);
            float side = hand == 0 ? -1 : 1;
            Vector2 start = World(6.4f * side, y);
            Vector2 end = World(-6.4f * side, y);
            Zone(0, World(0, y), new Vector2(14f, 1.35f), false);
            yield return Travel(hand, start, warningTime);
            HideZones();
            // Only the moving fist deals damage during the sweep.
            fists[hand].color = new Color(1, .2f, .15f);
            float elapsed = 0;
            while (elapsed < 1.05f)
            {
                elapsed += Time.deltaTime;
                Vector2 point = Vector2.Lerp(start, end, elapsed / 1.05f);
                fists[hand].transform.position = point;
                Zone(0, point, Vector2.one * 1.35f, true);
                DamageInside(point, Vector2.one * 1.35f);
                yield return null;
            }
            yield return Recover();
        }

        IEnumerator Eruption()
        {
            // Three narrow strips leave walkable gaps along the length of the room.
            Vector2 size = new Vector2(1.4f, 7.6f);
            for (int i = 0; i < 3; i++) Zone(i, World((i - 1) * 4, 0), size, false);
            yield return new WaitForSeconds(warningTime);
            float ends = Time.time + .7f;
            while (Time.time < ends)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector2 point = World((i - 1) * 4, 0);
                    Zone(i, point, size, true);
                    DamageInside(point, size);
                }
                yield return null;
            }
            yield return Recover();
        }

        IEnumerator ActiveZone(Vector2 point, Vector2 size, float duration)
        {
            Zone(0, point, size, true);
            float ends = Time.time + duration;
            while (Time.time < ends)
            {
                DamageInside(point, size);
                yield return null;
            }
        }

        void DamageInside(Vector2 point, Vector2 size)
        {
            Vector2 player = room.run.hero.transform.position;
            Rect area = new Rect(point - size * .5f, size);
            // Compare the player circle to the hazard rectangle, including its corners.
            Vector2 closest = new Vector2(Mathf.Clamp(player.x, area.xMin, area.xMax),
                                          Mathf.Clamp(player.y, area.yMin, area.yMax));
            var circle = room.run.hero.GetComponent<CircleCollider2D>();
            if ((player - closest).sqrMagnitude <= circle.bounds.extents.x * circle.bounds.extents.x)
                room.run.hero.Hurt();
        }

        IEnumerator Recover()
        {
            HideZones();
            exposed = true;
            fists[hand].color = Color.cyan;
            weakSpots[hand].enabled = true;
            yield return new WaitForSeconds(recoveryTime);
            exposed = false;
            weakSpots[hand].enabled = false;
            fists[hand].color = idle;
            yield return Travel(hand, rest[hand], .4f);
            hand = 1 - hand;
            yield return new WaitForSeconds(.35f);
        }

        IEnumerator Travel(int index, Vector2 end, float duration)
        {
            Vector2 start = fists[index].transform.position;
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                fists[index].transform.position = Vector2.Lerp(start, end, elapsed / duration);
                yield return null;
            }
        }

        void Zone(int i, Vector2 point, Vector2 size, bool active)
        {
            if (room.run.State != DungeonRun.Outcome.Playing) return;
            var zone = zones[i];
            zone.enabled = true;
            zone.transform.position = point;
            zone.transform.localScale = new Vector3(size.x, size.y, 1);
            zone.color = active ? new Color(1, .15f, .1f, .8f) : new Color(1, .7f, .12f, .45f);
        }

        void HideZones()
        {
            foreach (var zone in zones) zone.enabled = false;
        }

        public void TakeHit(int amount)
        {
            if (!exposed || room.run.State != DungeonRun.Outcome.Playing) return;
            HP = Mathf.Max(0, HP - amount);
            if (HP == 0) room.run.Finish(DungeonRun.Outcome.Victory);
        }

        public void StopAttacks()
        {
            StopAllCoroutines();
            exposed = false;
            HideZones();
            foreach (var spot in weakSpots) spot.enabled = false;
            foreach (var fist in fists) fist.color = idle;
        }
    }
}
