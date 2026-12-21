using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using LostHeritage;

namespace LostHeritage.EditorTools
{
    public static class ProjectAutomation
    {
        internal const string ScenePath = "Assets/Scenes/SampleScene.unity";

        // Deliverables/ sits next to the Unity project folder, wherever the repository was cloned
        static string DeliverablesDir { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Deliverables")); } }
        static string ScreenshotDir { get { return Path.Combine(DeliverablesDir, "Screenshots"); } }
        static string ApkOutputPath { get { return Path.Combine(DeliverablesDir, "03_Android_APK", "TheLostHeritage_SilverArrow.apk"); } }

        static readonly string[] ExpectedArtPaths =
        {
            "Art/Backgrounds/intro_1", "Art/Backgrounds/intro_2", "Art/Backgrounds/intro_3",
            "Art/Backgrounds/outro_1", "Art/Backgrounds/outro_2", "Art/Backgrounds/outro_3",
            "Art/Backgrounds/bg_menu", "Art/Backgrounds/bg_entrance", "Art/Backgrounds/bg_textile",
            "Art/Backgrounds/bg_shield", "Art/Backgrounds/bg_exit",
            "Art/Characters/player_idle",
            "Art/Characters/player_walk_1", "Art/Characters/player_walk_2", "Art/Characters/player_walk_3",
            "Art/Characters/player_walk_4", "Art/Characters/player_walk_5", "Art/Characters/player_walk_6",
            "Art/Characters/guardian",
            "Art/Objects/clue_map", "Art/Objects/clue_label", "Art/Objects/clue_switch",
            "Art/Objects/journal", "Art/Objects/case_pua", "Art/Objects/case_terabai", "Art/Objects/terabai",
            "Art/Puzzles/pua_motif", "Art/Puzzles/terabai_card",
            "Art/UI/crest", "Art/UI/emblem_pua", "Art/UI/emblem_terabai", "Art/UI/passage_door",
            "Art/UI/medal_gold", "Art/UI/medal_silver", "Art/UI/medal_bronze",
            "Art/UI/Icons/arrow_left", "Art/UI/Icons/arrow_right", "Art/UI/Icons/book", "Art/UI/Icons/bulb",
            "Art/UI/Icons/check", "Art/UI/Icons/clock", "Art/UI/Icons/close", "Art/UI/Icons/gear",
            "Art/UI/Icons/grid", "Art/UI/Icons/hand", "Art/UI/Icons/help", "Art/UI/Icons/home",
            "Art/UI/Icons/lock", "Art/UI/Icons/medal", "Art/UI/Icons/pause", "Art/UI/Icons/play",
            "Art/UI/Icons/refresh", "Art/UI/Icons/shield", "Art/UI/Icons/socket", "Art/UI/Icons/socket_lit",
            "Art/UI/Icons/speaker", "Art/UI/Icons/speaker_off", "Art/UI/Icons/trophy"
        };

        static readonly string[] ExpectedFonts =
        {
            "Fonts/Cinzel-Bold",
            "Fonts/PlusJakartaSans-Regular",
            "Fonts/PlusJakartaSans-SemiBold",
            "Fonts/JetBrainsMono-Medium"
        };

        static readonly string[] ExpectedAudioPaths =
        {
            "Audio/Music/menu", "Audio/Music/level_1", "Audio/Music/level_2",
            "Audio/Music/level_3", "Audio/Music/ending",
            "Audio/SFX/tap", "Audio/SFX/page", "Audio/SFX/slide", "Audio/SFX/success",
            "Audio/SFX/wrong", "Audio/SFX/door", "Audio/SFX/tick", "Audio/SFX/reward"
        };

        [MenuItem("The Lost Heritage/1. Configure Project & Verify Assets")]
        public static void ConfigureAndImport()
        {
            Debug.Log("[ProjectAutomation] === ConfigureAndImport START ===");

            EnsureAndroidToolPaths();
            ConfigureAllImporters();
            EnsureSampleScene();
            ConfigurePlayerSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            VerifyAllResources();

            // Sync .csproj/.sln for Antigravity IDE / VS Code
            try
            {
                Unity.CodeEditor.CodeEditor.CurrentEditor.SyncAll();
                Debug.Log("[ProjectAutomation] Synced C# project files (.sln / .csproj).");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ProjectAutomation] CodeEditor.SyncAll skipped: " + ex.Message);
            }

            Debug.Log("[ProjectAutomation] === ConfigureAndImport COMPLETE ===");
        }

        static void EnsureAndroidToolPaths()
        {
            string baseDir = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");
            string sdk = Path.Combine(baseDir, "SDK");
            string ndk = Path.Combine(baseDir, "NDK");
            string jdk = Path.Combine(baseDir, "OpenJDK");

            if (Directory.Exists(sdk)) EditorPrefs.SetString("AndroidSdkRoot", sdk);
            if (Directory.Exists(ndk)) EditorPrefs.SetString("AndroidNdkRoot", ndk);
            if (Directory.Exists(jdk)) EditorPrefs.SetString("JdkPath", jdk);
            EditorPrefs.SetBool("SdkUseEmbedded", true);
            EditorPrefs.SetBool("NdkUseEmbedded", true);
            EditorPrefs.SetBool("JdkUseEmbedded", true);
            EditorPrefs.SetBool("GradleUseEmbedded", true);
        }

        static void ConfigureAllImporters()
        {
            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project" });
            int texCount = 0;
            foreach (string guid in texGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;

                bool isWideBg = path.Contains("bg_entrance") || path.Contains("bg_textile") || path.Contains("bg_shield");
                bool isMotif = path.Contains("pua_motif");
                bool isIcon = path.Contains("Art/Icons/");

                bool dirty = false;
                if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
                if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
                if (ti.npotScale != TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.None; dirty = true; }
                if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }

                int desiredMax = isWideBg ? 4096 : (isIcon ? 512 : 2048);
                if (ti.maxTextureSize != desiredMax) { ti.maxTextureSize = desiredMax; dirty = true; }
                if (isMotif && !ti.isReadable) { ti.isReadable = true; dirty = true; }

                var settings = new TextureImporterSettings();
                ti.ReadTextureSettings(settings);
                if (settings.spriteMeshType != SpriteMeshType.FullRect)
                {
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    ti.SetTextureSettings(settings);
                    dirty = true;
                }

                if (dirty)
                {
                    ti.SaveAndReimport();
                    texCount++;
                }
            }

            string[] audioGuids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Resources/Audio" });
            int audioCount = 0;
            foreach (string guid in audioGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ai = AssetImporter.GetAtPath(path) as AudioImporter;
                if (ai == null) continue;

                bool isMusic = path.Contains("/Music/");
                var ss = ai.defaultSampleSettings;
                var targetLoad = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                float targetQual = isMusic ? 0.7f : 0.85f;
                if (ss.loadType != targetLoad || ss.compressionFormat != AudioCompressionFormat.Vorbis || Mathf.Abs(ss.quality - targetQual) > 0.01f)
                {
                    ss.loadType = targetLoad;
                    ss.compressionFormat = AudioCompressionFormat.Vorbis;
                    ss.quality = targetQual;
                    ai.defaultSampleSettings = ss;
                    ai.SaveAndReimport();
                    audioCount++;
                }
            }

            Debug.Log($"[ProjectAutomation] Configured importers: {texCount} textures updated, {audioCount} audio clips updated.");
        }

        static void EnsureSampleScene()
        {
            if (!File.Exists(ScenePath)) CreateSampleScene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[ProjectAutomation] Registered " + ScenePath);
        }

        static void CreateSampleScene()
        {
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = LevelScreen.WorldHeight / 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UIKit.BG;
            cam.transform.position = new Vector3(9.6f, LevelScreen.WorldHeight / 2f, -10f);
            camObj.AddComponent<AudioListener>();

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "Silver Arrow";
            PlayerSettings.productName = "The Lost Heritage";
            PlayerSettings.bundleVersion = "2.0.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.silverarrow.lostheritage");
            PlayerSettings.Android.bundleVersionCode = 2;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Icons/icon.png");
            if (iconTex != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);
                Debug.Log("[ProjectAutomation] Assigned Default Icon from Assets/_Project/Art/Icons/icon.png");
            }
            else
            {
                Debug.LogWarning("[ProjectAutomation] Icon not found at Assets/_Project/Art/Icons/icon.png");
            }

            // Use Legacy Input Manager (0) since com.unity.inputsystem is not required for Built-In 2D touch + keyboard
            string psPath = Path.GetFullPath("ProjectSettings/ProjectSettings.asset");
            if (File.Exists(psPath))
            {
                string text = File.ReadAllText(psPath);
                if (text.Contains("activeInputHandler: 2"))
                {
                    File.WriteAllText(psPath, text.Replace("activeInputHandler: 2", "activeInputHandler: 0"));
                }
            }
        }

        static void VerifyAllResources()
        {
            int missing = 0;
            foreach (string p in ExpectedArtPaths)
            {
                var s = Resources.Load<Sprite>(p);
                if (s == null)
                {
                    Debug.LogError("[VERIFY FAIL] Missing Sprite at Resources/" + p);
                    missing++;
                }
            }
            foreach (string p in ExpectedFonts)
            {
                var f = Resources.Load<Font>(p);
                if (f == null)
                {
                    Debug.LogError("[VERIFY FAIL] Missing Font at Resources/" + p);
                    missing++;
                }
            }
            foreach (string p in ExpectedAudioPaths)
            {
                var c = Resources.Load<AudioClip>(p);
                if (c == null)
                {
                    Debug.LogError("[VERIFY FAIL] Missing AudioClip at Resources/" + p);
                    missing++;
                }
            }

            if (missing > 0)
            {
                throw new Exception($"Resource verification failed: {missing} required assets missing!");
            }
            Debug.Log($"[VERIFY PASS] All {ExpectedArtPaths.Length} art sprites, {ExpectedFonts.Length} fonts, and {ExpectedAudioPaths.Length} audio clips loaded cleanly!");
        }

        [MenuItem("The Lost Heritage/2. Capture All 1920x1080 Screenshots")]
        public static void CaptureAllScreenshots()
        {
            // The capture plays through the game with sample scores, so put the real save and best score back afterwards
            var progress = BackupProgress();
            try { CaptureScreens(); }
            finally { RestoreProgress(progress); }
        }

        static readonly string[] ProgressKeys =
        {
            "lh_has_save", "lh_score", "lh_artefacts", "lh_continue", "lh_hints", "lh_best", "lh_time", "lh_badges"
        };

        static Dictionary<string, object> BackupProgress()
        {
            var saved = new Dictionary<string, object>();
            foreach (string key in ProgressKeys)
            {
                if (!PlayerPrefs.HasKey(key)) continue;
                if (key == "lh_time") saved[key] = PlayerPrefs.GetFloat(key);
                else if (key == "lh_badges") saved[key] = PlayerPrefs.GetString(key);
                else saved[key] = PlayerPrefs.GetInt(key);
            }
            return saved;
        }

        static void RestoreProgress(Dictionary<string, object> saved)
        {
            foreach (string key in ProgressKeys)
            {
                object value;
                if (!saved.TryGetValue(key, out value)) PlayerPrefs.DeleteKey(key);
                else if (value is float) PlayerPrefs.SetFloat(key, (float)value);
                else if (value is string) PlayerPrefs.SetString(key, (string)value);
                else PlayerPrefs.SetInt(key, (int)value);
            }
            PlayerPrefs.Save();
        }

        static void CaptureScreens()
        {
            Debug.Log("[ProjectAutomation] === CaptureAllScreenshots START ===");
            Directory.CreateDirectory(ScreenshotDir);

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            // Capture invokes Game.Awake in Edit Mode, which hides the authored rooms.
            var roomStates = new Dictionary<GameObject, bool>();
            foreach (var root in scene.GetRootGameObjects())
                if (root.TryGetComponent<MuseumRoom>(out _)) roomStates.Add(root, root.activeSelf);

            try { CaptureLoadedScene(); }
            finally
            {
                foreach (var room in roomStates)
                    if (room.Key != null) room.Key.SetActive(room.Value);
            }
        }

        static void CaptureLoadedScene()
        {
            var cam = Camera.main;
            cam.aspect = 16f / 9f;

            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 1;
            rt.Create();

            // Clean any previous Game instance
            var existing = GameObject.Find("The Lost Heritage");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

            var gameGo = new GameObject("The Lost Heritage");
            var game = gameGo.AddComponent<Game>();
            InvokePrivate(game, "Awake");
            var sound = gameGo.GetComponent<Sound>();
            if (sound != null) InvokePrivate(sound, "Awake");

            // 1. Main Menu (with BestScore visible & Continue active simulation? First clean no-save menu)
            game.DeleteSave();
            game.BestScore = 2580;
            SwitchScreen(game, () => game.ShowMenu());
            Snap(cam, rt, "01_main_menu.png");

            // 2. Settings Modal
            var menu = gameGo.GetComponentInChildren<MenuScreen>(true);
            InvokePrivate(menu, "OpenSettings");
            Snap(cam, rt, "02_settings_modal.png");
            InvokePrivate(menu, "CloseSettings");

            // 3. How to Play Modal
            InvokePrivate(menu, "OpenHowToPlay");
            Snap(cam, rt, "03_how_to_play_modal.png");
            InvokePrivate(menu, "CloseHowToPlay");

            // 4-6. Intro Panels 1, 2, 3
            SwitchScreen(game, () => game.ShowIntro());
            var story = gameGo.GetComponentInChildren<StoryScreen>(true);
            Snap(cam, rt, "04_intro_panel_1.png");
            SetField(story, "index", 1);
            InvokePrivate(story, "Show", false);
            Snap(cam, rt, "05_intro_panel_2.png");
            SetField(story, "index", 2);
            InvokePrivate(story, "Show", false);
            Snap(cam, rt, "06_intro_panel_3.png");

            // 7. Level 1 Entrance Hall (Explorer near Old Wall Map with golden glow & Examine prompt)
            game.Score = 0; game.Artefacts = 0; game.Cards = new bool[3]; game.Badges = new string[3];
            SwitchScreen(game, () => game.StartLevel(0));
            var lvl1 = gameGo.GetComponentInChildren<LevelScreen>(true);
            PositionPlayerForShot(lvl1, 13.8f);
            lvl1.Say("Level 1: Entrance Hall. The archive door locked behind you. Read the old map.", 10f);
            Snap(cam, rt, "07_level1_entrance_hall.png");

            // 7b. Level 1 Map Summary popup (after examining the Old Wall Map)
            InvokePrivate(lvl1, "Update");      // finds the map as the nearest exhibit
            InvokePrivate(lvl1, "Interact");
            Snap(cam, rt, "07b_level1_map_summary.png");
            InvokePrivate(lvl1, "CloseMapSummary");

            // 8. Level 1 Journal Puzzle
            game.ClueFound = true;
            InvokePrivate(lvl1, "OpenPuzzle");
            Snap(cam, rt, "08_level1_journal_puzzle.png");

            // 9. Level 1 Results Window
            var jp = lvl1.GetComponent<JournalPuzzle>();
            if (jp != null) { jp.Close(); ClearCanvasImmediate(lvl1, "puzzleCanvas"); UnityEngine.Object.DestroyImmediate(jp); }
            game.CompleteLevel(905);
            InvokePrivate(lvl1, "RefreshTracker");
            InvokePrivate(lvl1, "ShowResults", 905, 19.0f, 0);
            Snap(cam, rt, "09_level1_results.png");

            // 10. Level 2 Textile Exhibition
            SwitchScreen(game, () => game.StartLevel(1));
            var lvl2 = gameGo.GetComponentInChildren<LevelScreen>(true);
            game.ClueFound = true;
            InvokePrivate(lvl2, "RefreshTracker");
            PositionPlayerForShot(lvl2, 29.2f);
            lvl2.Say("Exhibit label: the Pua Kumbu is woven with the ikat tie-dye method. The case is open.", 10f);
            Snap(cam, rt, "10_level2_textile_room.png");

            // 11. Level 2 Slide Puzzle (3x3 Pua Kumbu)
            InvokePrivate(lvl2, "OpenPuzzle");
            Snap(cam, rt, "11_level2_slide_puzzle.png");
            var sp = lvl2.GetComponent<SlidePuzzle>();
            if (sp != null) { sp.Close(); ClearCanvasImmediate(lvl2, "puzzleCanvas"); UnityEngine.Object.DestroyImmediate(sp); }
            game.CompleteLevel(960);

            // 12. Level 3 Craft and Shield Exhibition (with Spotlight Lit)
            SwitchScreen(game, () => game.StartLevel(2));
            var lvl3 = gameGo.GetComponentInChildren<LevelScreen>(true);
            var darkness = GetField<SpriteRenderer>(lvl3, "darkness");
            var spotlight = GetField<SpriteRenderer>(lvl3, "spotlight");
            if (darkness != null) darkness.color = new Color(0f, 0f, 0f, 0.14f);
            if (spotlight != null) spotlight.color = new Color(1f, 0.85f, 0.55f, 0.55f);
            game.ClueFound = true;
            InvokePrivate(lvl3, "RefreshTracker");
            PositionPlayerForShot(lvl3, 29.2f);
            lvl3.Say("Click! The spotlight shines on the Terabai shield case.", 10f);
            Snap(cam, rt, "12_level3_shield_lit.png");

            // 13. Level 3 Terabai Classification Puzzle
            InvokePrivate(lvl3, "OpenPuzzle");
            Snap(cam, rt, "13_level3_terabai_puzzle.png");
            var mp = lvl3.GetComponent<MatchPuzzle>();
            if (mp != null) { mp.Close(); ClearCanvasImmediate(lvl3, "puzzleCanvas"); UnityEngine.Object.DestroyImmediate(mp); }
            game.CompleteLevel(895);
            InvokePrivate(lvl3, "RefreshTracker");

            // 14. Museum Journal Modal (showing 2/2 artefacts & all 3 Did You Know? cards)
            lvl3.OpenJournal();
            Snap(cam, rt, "14_museum_journal.png");
            InvokePrivate(lvl3, "CloseJournal");

            // 14b. Help (?) & Pause Modals
            lvl3.OpenHelp();
            Snap(cam, rt, "14b_help_modal.png");
            InvokePrivate(lvl3, "CloseHelp");
            lvl3.OpenPause();
            Snap(cam, rt, "14c_pause_modal.png");
            InvokePrivate(lvl3, "ClosePause");

            // 15. Secret Exit Chamber (Both Emblems Lit & Stone Door Raised)
            SwitchScreen(game, () => game.ShowEnding());
            var ending = gameGo.GetComponentInChildren<EndingScreen>(true);
            if (ending != null) ending.ForceOpenState();
            Snap(cam, rt, "15_secret_exit_chamber.png");

            // 16-18. Outro Panels 1, 2, 3
            SwitchScreen(game, () => game.ShowOutro());
            var outro = gameGo.GetComponentInChildren<StoryScreen>(true);
            Snap(cam, rt, "16_outro_panel_1.png");
            SetField(outro, "index", 1);
            InvokePrivate(outro, "Show", false);
            Snap(cam, rt, "17_outro_panel_2.png");
            SetField(outro, "index", 2);
            InvokePrivate(outro, "Show", false);
            Snap(cam, rt, "18_outro_panel_3.png");

            // 19. Final Reward Screen ("Heritage Keeper" Gold Rank)
            game.Score = 2760;
            game.TotalTime = 148f;
            game.TotalHints = 0;
            game.BestScore = 2400; // trigger "New best score!"
            game.Badges = new[] { "Gold Archive Explorer", "Gold Master Weaver", "Gold Shield Defender" };
            SwitchScreen(game, () => game.ShowReward());
            Snap(cam, rt, "19_final_reward_screen.png");

            // 20. Credits Screen
            SwitchScreen(game, () => game.ShowCredits());
            Snap(cam, rt, "20_credits_screen.png");

            // Clean up temporary capture objects
            UnityEngine.Object.DestroyImmediate(gameGo);
            cam.targetTexture = null;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);

            Debug.Log("[ProjectAutomation] === CaptureAllScreenshots COMPLETE (22 PNGs saved) ===");
        }

        [MenuItem("The Lost Heritage/3. Build Android APK")]
        public static void BuildAndroidApk()
        {
            Debug.Log("[ProjectAutomation] === BuildAndroidApk START ===");
            EnsureAndroidToolPaths();
            ConfigurePlayerSettings();

            Directory.CreateDirectory(Path.GetDirectoryName(ApkOutputPath));

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                Debug.Log("[ProjectAutomation] Switched active build target to Android: " + switched);
            }

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkOutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[ProjectAutomation] Build result: {report.summary.result}, errors: {report.summary.totalErrors}, warnings: {report.summary.totalWarnings}, size: {report.summary.totalSize} bytes, duration: {report.summary.totalTime}");

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception("Android APK build failed with result: " + report.summary.result);
            }

            Debug.Log("[ProjectAutomation] === BuildAndroidApk COMPLETE ===");
        }

        static void SwitchScreen(Game game, Action openAction)
        {
            var prev = GetField<GameObject>(game, "current");
            if (prev != null)
            {
                UnityEngine.Object.DestroyImmediate(prev);
                SetField(game, "current", null);
            }
            openAction();
        }

        static void ClearCanvasImmediate(LevelScreen lvl, string fieldName)
        {
            var rt = GetField<RectTransform>(lvl, fieldName);
            if (rt == null) return;
            for (int i = rt.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(rt.GetChild(i).gameObject);
        }

        static void PositionPlayerForShot(LevelScreen lvl, float x)
        {
            var player = GetField<Player>(lvl, "player");
            if (player != null)
            {
                var p = player.transform.position;
                p.x = x;
                player.transform.position = p;
            }
            InvokePrivate(lvl, "Update");
            InvokePrivate(lvl, "LateUpdate");
            // Boost glow alpha immediately for crisp visual capture
            var nearest = GetField<object>(lvl, "nearest");
            if (nearest != null)
            {
                var glowField = nearest.GetType().GetField("glow", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                var glowSr = glowField != null ? glowField.GetValue(nearest) as SpriteRenderer : null;
                if (glowSr != null)
                {
                    var c = glowSr.color;
                    c.a = 0.55f;
                    glowSr.color = c;
                }
            }
        }

        static void Snap(Camera cam, RenderTexture rt, string fileName)
        {
            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var c in canvases)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = 5f;
            }
            cam.aspect = (float)rt.width / rt.height;
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();

            // Exhibit signs are placed from the canvas size, so place them again at the capture size.
            foreach (var lvl in UnityEngine.Object.FindObjectsByType<LevelScreen>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                InvokePrivate(lvl, "LateUpdate");
            Canvas.ForceUpdateCanvases();

            cam.Render();

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;

            byte[] png = tex.EncodeToPNG();
            string outPath = Path.Combine(ScreenshotDir, fileName);
            File.WriteAllBytes(outPath, png);
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log("[Screenshot] Saved " + outPath);
        }

        static void InvokePrivate(object target, string methodName, params object[] args)
        {
            if (target == null) return;
            var mi = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (mi != null) mi.Invoke(target, args);
        }

        static T GetField<T>(object target, string fieldName)
        {
            if (target == null) return default(T);
            var fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (fi == null) return default(T);
            return (T)fi.GetValue(target);
        }

        static void SetField(object target, string fieldName, object value)
        {
            if (target == null) return;
            var fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (fi != null) fi.SetValue(target, value);
        }
    }
}
