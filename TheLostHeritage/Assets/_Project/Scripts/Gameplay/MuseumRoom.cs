using UnityEngine;

namespace LostHeritage
{
    /// <summary>One editable gallery. Play uses a fresh copy each time the player enters it.</summary>
    [DisallowMultipleComponent]
    public class MuseumRoom : MonoBehaviour
    {
        [SerializeField] int levelIndex;
        public int LevelIndex => levelIndex;
        public SpriteRenderer background, explorer, guardian, clue, display;
        public bool HasArt => background && background.sprite && explorer && explorer.sprite &&
            guardian && guardian.sprite && clue && clue.sprite && display && display.sprite;

        public static MuseumRoom Create(int index)
        {
            var room = new GameObject($"{index + 1:00} - {Content.Levels[index].shortName}").AddComponent<MuseumRoom>();
            room.levelIndex = index;
            return room;
        }

        // Both the scene builder and the code-only game use the same initial layout.
        // Leave authored transforms and assigned sprites alone on subsequent loads.
        public void FillMissingArt(bool allowStandIns)
        {
            var data = Content.Levels[levelIndex];
            if (background == null) background = Art.NewSprite(transform, "Backdrop", null, -20);
            if (background.sprite == null)
            {
                var path = "Art/Backgrounds/" + data.background;
                background.sprite = allowStandIns ? Art.Load(path) : Resources.Load<Sprite>(path);
                if (background.sprite != null)
                    Art.FitBox(background.transform, background.sprite, LevelScreen.WorldWidth, LevelScreen.WorldHeight,
                        new Vector2(LevelScreen.WorldWidth, LevelScreen.WorldHeight) / 2f);
            }

            const float floor = LevelScreen.FloorY;
            Place(ref explorer, "Explorer", "Art/Characters/player_idle", 6, 1.5f, floor, 3.4f,
                () => Art.Load("Art/Characters/player_walk_1", Art.StandInExplorer));
            Place(ref guardian, "Museum Guardian", "Art/Characters/guardian", 4, 5.5f, floor, 3.7f, Art.StandInGuardian);
            Place(ref clue, data.clueName, "Art/Objects/" + data.clueSprite, 2, 15.5f,
                levelIndex == 0 ? 3.6f : levelIndex == 1 ? floor : 4f,
                levelIndex == 0 ? 2.3f : levelIndex == 1 ? 2.4f : 1.7f,
                () => levelIndex == 0 ? Art.StandInMap() : levelIndex == 1 ? Art.StandInLabel() : Art.StandInSwitch());
            Place(ref display, data.displayName, "Art/Objects/" + data.displaySprite, 2, 31f, floor,
                levelIndex == 2 ? 3.9f : 3.3f,
                () => levelIndex == 0 ? Art.StandInJournal() : levelIndex == 1 ? Art.StandInCasePua() : Art.StandInCaseTerabai());

            void Place(ref SpriteRenderer picture, string label, string path, int order, float x, float y, float height,
                System.Func<Sprite> fallback)
            {
                if (picture == null) picture = Art.NewSprite(transform, label, null, order);
                if (picture.sprite != null) return;
                picture.sprite = allowStandIns ? Art.Load(path, fallback) : Resources.Load<Sprite>(path);
                if (picture.sprite != null)
                    Art.FitBottom(picture.transform, picture.sprite, height, new Vector2(x, y));
            }
        }
    }
}
