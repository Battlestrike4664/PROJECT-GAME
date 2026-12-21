using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LostHeritage.EditorTools
{
    [CustomEditor(typeof(MuseumRoom))]
    public class MuseumRoomEditor : Editor
    {
        [MenuItem("The Lost Heritage/Open Museum", false, 0)]
        static void OpenMuseum()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ProjectAutomation.ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(ProjectAutomation.ScenePath);
            }

            var rooms = RoomsIn(scene);
            for (int i = 0; i < rooms.Length; i++)
            {
                if (rooms[i] == null)
                {
                    var room = MuseumRoom.Create(i);
                    room.transform.localPosition = Vector3.down * (i * 20f);
                    room.FillMissingArt(false);
                    Undo.RegisterCreatedObjectUndo(room.gameObject, "Add museum room");
                    rooms[i] = room;
                }
                else if (!rooms[i].HasArt)
                {
                    // A code-only checkout can receive the optional Resources art later.
                    Undo.RegisterFullObjectHierarchyUndo(rooms[i].gameObject, "Link museum art");
                    rooms[i].FillMissingArt(false);
                }
            }
            FrameRoom(rooms[0]);
        }

        [MenuItem("The Lost Heritage/Open Museum", true)]
        static bool CanOpenMuseum() => !EditorApplication.isPlayingOrWillChangePlaymode;

        static MuseumRoom[] RoomsIn(Scene scene)
        {
            var rooms = new MuseumRoom[Content.Levels.Length];
            foreach (var root in scene.GetRootGameObjects())
                if (root.TryGetComponent<MuseumRoom>(out var room)) rooms[room.LevelIndex] = room;
            return rooms;
        }

        static void FrameRoom(MuseumRoom room)
        {
            Selection.activeGameObject = room.gameObject;
            var view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            view.Focus();
            view.in2DMode = true;
            view.showGrid = false;
            view.sceneViewState.showSkybox = false;
            var center = room.transform.position + new Vector3(LevelScreen.WorldWidth, LevelScreen.WorldHeight) * 0.5f;
            float aspect = view.camera.aspect;
            float height = Mathf.Max(LevelScreen.WorldHeight + 2f, (LevelScreen.WorldWidth + 4f) / aspect);
            view.LookAtDirect(center, Quaternion.identity, height * 0.5f * Mathf.Min(aspect, 1f));
            view.Repaint();
        }

        public override void OnInspectorGUI()
        {
            var room = (MuseumRoom)target;
            var data = Content.Levels[room.LevelIndex];
            var banner = EditorGUILayout.GetControlRect(false, 64);
            EditorGUI.DrawRect(banner, new Color(0.16f, 0.10f, 0.07f));
            EditorGUI.DrawRect(new Rect(banner.x, banner.y, 3, banner.height), UIKit.Gold);
            var heading = new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = UIKit.Gold } };
            GUI.Label(new Rect(banner.x + 12, banner.y + 8, banner.width - 18, 18),
                $"GALLERY  {room.LevelIndex + 1:00}     /     {data.timerSeconds} SEC", heading);
            heading.fontSize = 16;
            heading.normal.textColor = UIKit.Cream;
            GUI.Label(new Rect(banner.x + 12, banner.y + 27, banner.width - 18, 26), data.shortName, heading);

            if (!Application.isPlaying)
            {
                var rooms = RoomsIn(room.gameObject.scene);
                using (new EditorGUILayout.HorizontalScope())
                {
                    string[] labels = { "Entrance", "Textile", "Shield" };
                    for (int i = 0; i < rooms.Length; i++)
                        if (rooms[i] != null && GUILayout.Button(labels[i], GUILayout.Height(26))) FrameRoom(rooms[i]);
                }
                bool show = EditorGUILayout.ToggleLeft("Show interaction markers", ExhibitPreview.Visible);
                if (show != ExhibitPreview.Visible) ExhibitPreview.Visible = show;
                if (show) EditorGUILayout.LabelField("Click a sign in the Scene view to preview it.", EditorStyles.miniLabel);
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Objectives", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("1.  " + data.goalClue);
            EditorGUILayout.LabelField("2.  " + data.goalPuzzle);
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Room objects", EditorStyles.boldLabel);
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script", "levelIndex");
            serializedObject.ApplyModifiedProperties();
            EditorGUILayout.HelpBox("Move the explorer, guardian, clue or display in the Scene view. Play uses their positions when you enter this room.", MessageType.Info);
        }
    }
}
