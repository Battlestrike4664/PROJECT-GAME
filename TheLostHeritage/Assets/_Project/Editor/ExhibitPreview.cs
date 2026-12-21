using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Kind = LostHeritage.ExhibitMarker.Kind;

namespace LostHeritage.EditorTools
{
    /// <summary>Scene view signs and read-only previews. No gameplay or save data is created.</summary>
    public sealed class ExhibitPreview : PopupWindowContent
    {
        const string VisibilityKey = "LostHeritage.ShowExhibitMarkers";
        public static bool Visible
        {
            get => SessionState.GetBool(VisibilityKey, true);
            set { SessionState.SetBool(VisibilityKey, value); SceneView.RepaintAll(); }
        }

        [InitializeOnLoadMethod]
        static void Register() => SceneView.duringSceneGui += DrawMarkers;

        static void DrawMarkers(SceneView view)
        {
            if (Application.isPlaying || !view.in2DMode || !Visible) return;
            var scene = SceneManager.GetActiveScene();
            if (!scene.isLoaded || scene.path != ProjectAutomation.ScenePath) return;

            Handles.BeginGUI();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!root.TryGetComponent<MuseumRoom>(out var room) || !room.isActiveAndEnabled) continue;
                DrawSign(view, room, room.guardian, Kind.Guardian);
                DrawSign(view, room, room.clue, Kind.Clue);
                DrawSign(view, room, room.display, Kind.Display);
            }
            Handles.EndGUI();
        }

        static void DrawSign(SceneView view, MuseumRoom room, SpriteRenderer target, Kind kind)
        {
            if (!target || !target.sprite || !target.enabled || !target.gameObject.activeInHierarchy) return;
            var bounds = target.bounds;
            Vector2 point = HandleUtility.WorldToGUIPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
            float spacing = HandleUtility.WorldToGUIPoint(bounds.center + Vector3.right * 10f).x -
                HandleUtility.WorldToGUIPoint(bounds.center).x;
            if (spacing < 45f) return;
            bool compact = spacing < 160f;
            string title = ExhibitMarker.Title(kind, room.LevelIndex);
            Color accent = ExhibitMarker.Accent(kind);
            var style = new GUIStyle(EditorStyles.boldLabel) { fontSize = 12, alignment = TextAnchor.MiddleLeft };
            style.normal.textColor = UIKit.Cream;
            float width = compact ? 32f : Mathf.Ceil(style.CalcSize(new GUIContent(title)).x) + 48f;
            var rect = new Rect(Mathf.Round(point.x - width / 2f), Mathf.Round(point.y - 51f), width, 32f);
            if (rect.yMax < 0 || rect.xMax < 0 || rect.y > view.position.height || rect.x > view.position.width) return;

            var icon = Art.Icon(ExhibitMarker.Icon(kind));
            var square = new Rect(rect.x + 4, rect.y + 4, 24, 24);
            Fill(rect, accent, 8);
            Fill(new Rect(rect.x + 1, rect.y + 1, width - 2, rect.height - 2), UIKit.WoodDeep, 7);
            Fill(square, accent, 5);
            if (icon) GUI.DrawTexture(new Rect(square.x + 3, square.y + 3, 18, 18), icon.texture, ScaleMode.ScaleToFit, true, 0, UIKit.Ink, 0, 0);
            else
            {
                style.normal.textColor = UIKit.Ink;
                style.alignment = TextAnchor.MiddleCenter;
                GUI.Label(square, kind == Kind.Guardian ? "?" : kind == Kind.Clue ? "i" : ">", style);
                style.normal.textColor = UIKit.Cream;
                style.alignment = TextAnchor.MiddleLeft;
            }
            if (!compact) GUI.Label(new Rect(rect.x + 34, rect.y, width - 36, rect.height), title, style);
            var pivot = new Vector2(rect.center.x, rect.yMax + 6);
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, pivot);
            EditorGUI.DrawRect(new Rect(pivot.x - 3, pivot.y - 3, 6, 6), accent);
            GUI.matrix = matrix;
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.Link);
            if (GUI.Button(rect, new GUIContent("", "Preview " + title), GUIStyle.none))
                PopupWindow.Show(rect, new ExhibitPreview(room.LevelIndex, kind));
        }

        static void Fill(Rect rect, Color color, float radius) =>
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);

        readonly string title, body;
        readonly Color accent;
        Texture2D screenshot;

        ExhibitPreview(int index, Kind kind)
        {
            var data = Content.Levels[index];
            accent = ExhibitMarker.Accent(kind);
            title = ExhibitMarker.Title(kind, index);
            if (kind == Kind.Guardian)
            {
                body = data.hint + "\n\nAsking the guardian counts as a hint.";
                return;
            }
            string imageName;
            if (kind == Kind.Clue)
            {
                body = data.clueText + "\n\nNext goal  ·  " + data.goalPuzzle;
                if (index != 0) return;
                imageName = "07b_level1_map_summary.png";
            }
            else
            {
                title += "   /   " + data.timerSeconds + " sec";
                body = "Start at the " + data.clueName + ". Then walk to the " + data.displayName + " and press E or tap the gold sign.";
                imageName = index == 0 ? "08_level1_journal_puzzle.png" :
                    index == 1 ? "11_level2_slide_puzzle.png" : "13_level3_terabai_puzzle.png";
            }

            // Saved captures are optional and stay outside Assets and the Android build.
            var path = Path.Combine(Application.dataPath, "..", "..", "Deliverables", "Screenshots", imageName);
            if (!File.Exists(path)) return;
            screenshot = new Texture2D(2, 2) { hideFlags = HideFlags.HideAndDontSave };
            if (!screenshot.LoadImage(File.ReadAllBytes(path), true)) OnClose();
        }

        public override Vector2 GetWindowSize() => screenshot ? new Vector2(480, 412) : new Vector2(362, 158);

        public override void OnGUI(Rect rect)
        {
            EditorGUI.DrawRect(rect, UIKit.WoodDeep);
            var heading = new GUIStyle(EditorStyles.boldLabel) { fontSize = 16, normal = { textColor = accent } };
            GUI.Label(new Rect(16, 10, rect.width - 32, 26), title, heading);
            var copy = new GUIStyle(EditorStyles.wordWrappedLabel) { fontSize = 13, normal = { textColor = UIKit.Cream } };
            GUI.Label(new Rect(16, 44, rect.width - 32, rect.height - 50), body, copy);
            if (!screenshot) return;
            GUI.Label(new Rect(16, 106, 220, 20), "Saved gameplay preview", EditorStyles.miniLabel);
            GUI.DrawTexture(new Rect(16, 132, 448, 252), screenshot, ScaleMode.ScaleToFit);
        }

        public override void OnClose()
        {
            if (screenshot) Object.DestroyImmediate(screenshot);
            screenshot = null;
        }
    }
}
