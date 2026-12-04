using UnityEngine;
using UnityEngine.InputSystem;

namespace SoulDungeon
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Hero : MonoBehaviour
    {
        [Header("Scene References")]
        public DungeonRun run;
        public GameShot shotPrefab;
        public Transform aimMarker;
        public SpriteRenderer visual;

        [Header("Directional Sprites")]
        [SerializeField] private Sprite faceUp;
        [SerializeField] private Sprite faceDown;
        [SerializeField] private Sprite faceLeft;
        [SerializeField] private Sprite faceRight;

        [Header("Player Settings")]
        public float moveSpeed = 5f;
        public int maxHP = 3;
        public float hitGrace = 1f;

        public int HP { get; private set; }

        [System.Serializable]
        public class Weapon
        {
            public string label;

            [Min(0.01f)] public float interval;
            [Min(1)] public int pellets;
            [Min(1)] public int damage;
            [Range(0f, 90f)] public float spread;
            [Min(0.1f)] public float speed;

            public Weapon(string label, float interval, int pellets,
                int damage, float spread, float speed)
            {
                this.label = label;
                this.interval = interval;
                this.pellets = pellets;
                this.damage = damage;
                this.spread = spread;
                this.speed = speed;
            }
        }

        [Header("Weapons")]
        public Weapon r870 = new Weapon("R870", 0.80f, 7, 3, 32f, 9f);
        public Weapon aa12 = new Weapon("AA12", 0.28f, 6, 1, 16f, 10f);
        public Weapon minigun = new Weapon("Minigun", 0.07f, 1, 1, 8f, 14f);

        private Rigidbody2D body;
        private Weapon equipped;
        private Vector2 movement;
        private Vector2 facing = Vector2.right;
        private float readyAt;
        private float vulnerableAt;

        public string WeaponName => equipped == null ? r870.label : equipped.label;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            HP = maxHP;
            equipped = r870;
            UpdateFacingSprite(facing);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (run.State != DungeonRun.Outcome.Playing || keyboard == null)
            {
                StopMoving();
                return;
            }

            float x = keyboard.dKey.ReadValue() - keyboard.aKey.ReadValue();
            float y = keyboard.wKey.ReadValue() - keyboard.sKey.ReadValue();
            movement = Vector2.ClampMagnitude(new Vector2(x, y), 1f);

            // While walking diagonally, face the most recently pressed axis.
            if (x != 0f && (y == 0f || keyboard.aKey.wasPressedThisFrame ||
                            keyboard.dKey.wasPressedThisFrame))
            {
                facing = new Vector2(x, 0f);
            }
            else if (y != 0f && (x == 0f || keyboard.wKey.wasPressedThisFrame ||
                                 keyboard.sKey.wasPressedThisFrame))
            {
                facing = new Vector2(0f, y);
            }

            // Holding an arrow lets you aim independently while moving.
            Vector2 aim = facing;

            if (keyboard.upArrowKey.isPressed)
                aim = Vector2.up;
            else if (keyboard.downArrowKey.isPressed)
                aim = Vector2.down;
            else if (keyboard.leftArrowKey.isPressed)
                aim = Vector2.left;
            else if (keyboard.rightArrowKey.isPressed)
                aim = Vector2.right;

            aimMarker.localPosition = aim * 0.46f;
            UpdateFacingSprite(aim);

            if (keyboard.digit1Key.wasPressedThisFrame) equipped = r870;
            if (keyboard.digit2Key.wasPressedThisFrame) equipped = aa12;
            if (keyboard.digit3Key.wasPressedThisFrame) equipped = minigun;

            if (keyboard.spaceKey.isPressed && Time.time >= readyAt)
                Fire(aim);

            visual.color = Time.time < vulnerableAt ? Color.gray : Color.white;
        }

        private void UpdateFacingSprite(Vector2 direction)
        {
            Sprite nextSprite;

            if (direction.y > 0f)
                nextSprite = faceUp;
            else if (direction.y < 0f)
                nextSprite = faceDown;
            else if (direction.x < 0f)
                nextSprite = faceLeft;
            else
                nextSprite = faceRight;

            // An empty direction slot keeps the current sprite visible.
            if (nextSprite != null)
                visual.sprite = nextSprite;
        }

        private void FixedUpdate()
        {
            body.linearVelocity = movement * moveSpeed;
        }

        private void Fire(Vector2 aim)
        {
            float halfSpread = equipped.spread * 0.5f;
            Vector2 origin = body.position + aim * 0.2f;

            for (int i = 0; i < equipped.pellets; i++)
            {
                float angle;

                if (equipped.pellets == 1)
                    angle = Random.Range(-halfSpread, halfSpread);
                else
                    angle = Mathf.Lerp(-halfSpread, halfSpread, i / (equipped.pellets - 1f));

                Vector2 direction = Quaternion.Euler(0f, 0f, angle) * aim;

                GameShot shot = Instantiate(
                    shotPrefab, origin, Quaternion.identity, run.Current.transform);

                shot.Launch(run, direction, equipped.speed, equipped.damage);
            }

            readyAt = Time.time + equipped.interval;
        }

        public void Warp(Vector2 position)
        {
            body.position = position;
            transform.position = position;
            StopMoving();
        }

        public void StopMoving()
        {
            movement = Vector2.zero;
            body.linearVelocity = Vector2.zero;
        }

        public void Hurt()
        {
            if (run.State != DungeonRun.Outcome.Playing || Time.time < vulnerableAt)
                return;

            HP--;
            vulnerableAt = Time.time + hitGrace;

            if (HP <= 0)
                run.Finish(DungeonRun.Outcome.Defeat);
        }
    }
}