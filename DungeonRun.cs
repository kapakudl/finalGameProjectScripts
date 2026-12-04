using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SoulDungeon
{
    public class DungeonRun : MonoBehaviour
    {
        public Hero hero;
        public Camera roomCamera;
        public DungeonRoom[] rooms;
        public enum Outcome { Playing, Defeat, Victory }
        public Outcome State { get; private set; }
        public int Souls { get; private set; }
        public int CurrentIndex { get; private set; }
        public DungeonRoom Current => rooms[CurrentIndex];

        void Start()
        {
            foreach (DungeonRoom room in rooms) room.gameObject.SetActive(false);
            Enter(0);
        }

        void Enter(int index)
        {
            CurrentIndex = index;
            DungeonRoom room = Current;
            hero.Warp(room.spawn.position);
            Vector3 center = room.transform.position;
            roomCamera.transform.position = new Vector3(center.x, center.y, -10f);
            room.gameObject.SetActive(true);
            room.Refresh(Souls);
        }

        public void Collect()
        {
            if (State != Outcome.Playing) return;
            Souls++;
            Current.Refresh(Souls);
        }

        public void Cross(DungeonRoom source)
        {
            if (State != Outcome.Playing || source != Current || Souls < source.cost ||
                CurrentIndex + 1 >= rooms.Length) return;

            Souls -= source.cost;
            source.gameObject.SetActive(false);
            Enter(CurrentIndex + 1);
        }

        public void Finish(Outcome result)
        {
            if (State != Outcome.Playing) return;
            State = result;
            hero.StopMoving();
            if (Current.boss != null) Current.boss.StopAttacks();
        }

        void Update()
        {
            if (State == Outcome.Playing || Keyboard.current == null ||
                !Keyboard.current.rKey.wasPressedThisFrame) return;
            Scene scene = gameObject.scene;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }

        void OnGUI()
        {
            if (rooms == null || rooms.Length == 0 || hero == null) return;
            DungeonRoom room = Current;
            string objective = room.boss == null
                ? $"Souls {Souls}/{room.cost}   |   " + (Souls >= room.cost ? "Enter the green gate" : "Collect the gold souls")
                : $"Boss HP {room.boss.HP}/{room.boss.maxHP}   |   Hit the exposed cyan target";
            GUI.Box(new Rect(8, 8, Mathf.Min(Screen.width - 16, 650), 48),
                $"{room.title}   |   HP {hero.HP}/{hero.maxHP}   |   {hero.WeaponName}\n{objective}");
            if (State != Outcome.Playing)
                GUI.Box(new Rect(Screen.width / 2f - 115, Screen.height / 2f - 35, 230, 70),
                    (State == Outcome.Victory ? "Dungeon cleared" : "Game over") + "\nPress R to restart");
        }
    }
}
