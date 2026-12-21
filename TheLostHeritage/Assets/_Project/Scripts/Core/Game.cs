using UnityEngine;
using UnityEngine.EventSystems;

namespace LostHeritage
{
    /// <summary>
    /// The game starts here. It creates itself when the scene loads, so there is nothing to drag into the scene.
    /// It keeps the score and progress, saves with PlayerPrefs and switches between the screens:
    /// Menu > Intro > Level 1 > Level 2 > Level 3 > Secret Exit > Outro > Reward > Credits.
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game I { get; private set; }

        [Header("Progress (shown in the Inspector while playing)")]
        public int Score;
        public int Artefacts;
        public int LevelIndex;
        public int HintsThisLevel;
        public int MistakesThisLevel;
        public int TotalHints;
        public float TotalTime;
        public bool ClueFound;
        public bool[] Cards = new bool[3];
        public string[] Badges = new string[3];
        public int BestScore;
        public float LevelStartTime;

        public Camera Cam { get; private set; }
        readonly MuseumRoom[] rooms = new MuseumRoom[Content.Levels.Length];
        GameObject current;

        const string KeySave = "lh_has_save", KeyScore = "lh_score", KeyArtefacts = "lh_artefacts",
            KeyContinue = "lh_continue", KeyHints = "lh_hints", KeyTime = "lh_time",
            KeyBadges = "lh_badges", KeyBest = "lh_best";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("The Lost Heritage");
            DontDestroyOnLoad(go);
            go.AddComponent<Game>();
        }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.fullScreen = true;
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.LandscapeLeft;
            gameObject.AddComponent<Sound>();
            // The scene shows all the rooms for editing. Only the current copy plays.
            foreach (var room in FindObjectsByType<MuseumRoom>(FindObjectsSortMode.None))
            {
                rooms[room.LevelIndex] = room;
                room.gameObject.SetActive(false);
            }
            SetupCamera();
            SetupEventSystem();
            BestScore = PlayerPrefs.GetInt(KeyBest, 0);
        }

        void Start()
        {
            ShowMenu();
        }

        public MuseumRoom CreateRoom(int index, Transform parent)
        {
            var template = rooms[index];
            var room = template != null ? Instantiate(template) : MuseumRoom.Create(index);
            room.transform.SetParent(parent, false);
            room.transform.localPosition = Vector3.zero;
            room.FillMissingArt(true);
            room.gameObject.SetActive(true);
            return room;
        }

        void SetupCamera()
        {
            Cam = Camera.main;
            if (Cam == null)
            {
                var camObject = new GameObject("Main Camera");
                camObject.tag = "MainCamera";
                Cam = camObject.AddComponent<Camera>();
                camObject.AddComponent<AudioListener>();
            }
            Cam.orthographic = true;
            Cam.orthographicSize = LevelScreen.WorldHeight / 2f;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = UIKit.BG;
            Cam.transform.position = new Vector3(9.6f, LevelScreen.WorldHeight / 2f, -10f);
        }

        void SetupEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem");
            es.transform.SetParent(transform, false);
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var module = es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        /// <summary>Removes the current screen and opens a new one.</summary>
        public T Open<T>() where T : Component
        {
            if (current != null)
            {
                current.SetActive(false);
                Destroy(current);
            }
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(transform, false);
            current = go;
            return go.AddComponent<T>();
        }

        // ---------- screen flow ----------

        public void ShowMenu()
        {
            Sound.I.Music("menu");
            Open<MenuScreen>().Build();
        }

        public void ShowIntro()
        {
            Sound.I.Music("menu");     // Play Again comes here from the ending music
            Open<StoryScreen>().Build(Content.Intro, "Enter Entrance Hall", NewGame, ShowMenu, false);
        }

        public void NewGame()
        {
            Score = 0;
            Artefacts = 0;
            TotalHints = 0;
            TotalTime = 0f;
            Cards = new bool[3];
            Badges = new string[3];
            DeleteSave();
            StartLevel(0);
        }

        public void StartLevel(int index)
        {
            LevelIndex = Mathf.Clamp(index, 0, Content.Levels.Length - 1);
            HintsThisLevel = 0;
            MistakesThisLevel = 0;
            ClueFound = false;
            LevelStartTime = Time.time;
            Open<LevelScreen>().Build(Content.Levels[LevelIndex], LevelIndex);
        }

        /// <summary>Called when the level's puzzle is solved.</summary>
        public void CompleteLevel(int points)
        {
            var level = Content.Levels[LevelIndex];
            Score += points;
            Cards[LevelIndex] = true;
            if (level.hasArtefact) Artefacts = Mathf.Min(Artefacts + 1, 2);
            Badges[LevelIndex] = (HintsThisLevel == 0 ? "Gold " : "Silver ") + level.badge;
            TotalTime += Time.time - LevelStartTime;
            TotalHints += HintsThisLevel;     // like TotalTime, a restarted attempt is not counted
            Save(LevelIndex + 1);
        }

        public void NextLevel()
        {
            if (LevelIndex < Content.Levels.Length - 1) StartLevel(LevelIndex + 1);
            else ShowEnding();
        }

        public void ShowEnding()
        {
            Sound.I.Music("ending");
            Open<EndingScreen>().Build();
        }

        public void ShowOutro()
        {
            Open<StoryScreen>().Build(Content.Outro, "See Your Reward", ShowReward, ShowReward, true);
        }

        public void ShowReward()
        {
            Open<RewardScreen>().Build();
        }

        public void ShowCredits()
        {
            Open<CreditsScreen>().Build();
        }

        // ---------- score and rank ----------

        public string Rank
        {
            get
            {
                if (Score >= Content.GoldScore) return "Gold";
                if (Score >= Content.SilverScore) return "Silver";
                return "Bronze";
            }
        }

        /// <summary>Saves the best score at the end of the game. Returns true if it is a new best.</summary>
        public bool RegisterFinalScore()
        {
            bool newBest = Score > BestScore;
            if (newBest)
            {
                BestScore = Score;
                PlayerPrefs.SetInt(KeyBest, BestScore);
            }
            Save(Content.Levels.Length);
            return newBest;
        }

        // ---------- saving (PlayerPrefs) ----------

        public bool HasSave
        {
            get { return PlayerPrefs.GetInt(KeySave, 0) == 1; }
        }

        /// <summary>continueLevel = the level Continue opens (3 means the Secret Exit).</summary>
        public void Save(int continueLevel)
        {
            PlayerPrefs.SetInt(KeySave, 1);
            PlayerPrefs.SetInt(KeyScore, Score);
            PlayerPrefs.SetInt(KeyArtefacts, Artefacts);
            PlayerPrefs.SetInt(KeyContinue, continueLevel);
            PlayerPrefs.SetInt(KeyHints, TotalHints);
            PlayerPrefs.SetFloat(KeyTime, TotalTime);
            PlayerPrefs.SetString(KeyBadges, string.Join("|", Badges));
            PlayerPrefs.Save();
        }

        public void Continue()
        {
            if (!HasSave)
            {
                ShowIntro();
                return;
            }
            Score = PlayerPrefs.GetInt(KeyScore, 0);
            Artefacts = PlayerPrefs.GetInt(KeyArtefacts, 0);
            TotalHints = PlayerPrefs.GetInt(KeyHints, 0);
            TotalTime = PlayerPrefs.GetFloat(KeyTime, 0f);
            int next = PlayerPrefs.GetInt(KeyContinue, 0);
            string[] parts = PlayerPrefs.GetString(KeyBadges, "").Split('|');
            Badges = new string[3];
            Cards = new bool[3];
            for (int i = 0; i < 3; i++)
            {
                Badges[i] = i < parts.Length ? parts[i] : "";
                Cards[i] = i < next;
            }
            if (next >= Content.Levels.Length)
            {
                LevelIndex = Content.Levels.Length - 1;
                ShowEnding();
            }
            else
            {
                StartLevel(next);
            }
        }

        public void DeleteSave()
        {
            string[] keys = { KeySave, KeyScore, KeyArtefacts, KeyContinue, KeyHints, KeyTime, KeyBadges };
            foreach (string key in keys) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Keyboard shortcuts for testing on a laptop. Works with both the old Input Manager and the new Input System.
    /// On phones the on-screen buttons are used instead.
    /// </summary>
    public static class Keys
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        static UnityEngine.InputSystem.Keyboard K { get { return UnityEngine.InputSystem.Keyboard.current; } }
        public static bool Left { get { return K != null && (K.aKey.isPressed || K.leftArrowKey.isPressed); } }
        public static bool Right { get { return K != null && (K.dKey.isPressed || K.rightArrowKey.isPressed); } }
        public static bool InteractDown { get { return K != null && (K.eKey.wasPressedThisFrame || K.spaceKey.wasPressedThisFrame); } }
        public static bool BackDown { get { return K != null && K.escapeKey.wasPressedThisFrame; } }
        public static bool NextDown { get { return K != null && (K.rightArrowKey.wasPressedThisFrame || K.enterKey.wasPressedThisFrame || K.spaceKey.wasPressedThisFrame); } }
        public static bool PrevDown { get { return K != null && K.leftArrowKey.wasPressedThisFrame; } }
        public static bool JournalDown { get { return K != null && K.jKey.wasPressedThisFrame; } }
        public static bool HelpDown { get { return K != null && K.hKey.wasPressedThisFrame; } }
#else
        public static bool Left { get { return Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow); } }
        public static bool Right { get { return Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow); } }
        public static bool InteractDown { get { return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space); } }
        public static bool BackDown { get { return Input.GetKeyDown(KeyCode.Escape); } }
        public static bool NextDown { get { return Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space); } }
        public static bool PrevDown { get { return Input.GetKeyDown(KeyCode.LeftArrow); } }
        public static bool JournalDown { get { return Input.GetKeyDown(KeyCode.J); } }
        public static bool HelpDown { get { return Input.GetKeyDown(KeyCode.H); } }
#endif
    }
}
