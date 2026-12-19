using System.Collections.Generic;
using UnityEngine;

namespace LostHeritage
{
    /// <summary>
    /// The explorer. Walks left and right along the museum floor (there is no jumping).
    /// Pictures (facing right): Resources/Art/Characters/player_idle and player_walk_1 ... player_walk_6.
    /// Without them a stand-in girl in a blue beanie is drawn.
    /// </summary>
    public class Player : MonoBehaviour
    {
        public static int Hold;       // set by the on-screen arrows: -1 left, 1 right, 0 none
        public bool Frozen;           // true while a panel or puzzle is open
        public float Speed = 4.2f;    // world units per second

        float minX, maxX, animTime;
        SpriteRenderer body;
        Sprite idle;
        Sprite[] walk;
        Vector3 basePosition;

        public float X
        {
            get { return transform.position.x; }
        }

        public void Setup(float height, float leftLimit, float rightLimit)
        {
            minX = leftLimit;
            maxX = rightLimit;
            var frames = new List<Sprite>();
            for (int i = 1; i <= 8; i++)
            {
                var frame = Art.Load("Art/Characters/player_walk_" + i);
                if (frame == null) break;
                frames.Add(frame);
            }
            walk = frames.ToArray();
            idle = Art.Load("Art/Characters/player_idle");
            if (idle == null) idle = walk.Length > 0 ? walk[0] : Art.StandInExplorer();

            var visual = new GameObject("Picture");
            visual.transform.SetParent(transform, false);
            body = visual.AddComponent<SpriteRenderer>();
            body.sprite = idle;
            body.sortingOrder = 6;
            Art.FitBottom(visual.transform, idle, height, Vector2.zero);
            basePosition = visual.transform.localPosition;
        }

        void Update()
        {
            if (body == null) return;
            float dir = 0f;
            if (!Frozen)
            {
                dir = Hold;
                if (Keys.Left) dir = -1f;
                if (Keys.Right) dir = 1f;
            }

            Transform picture = body.transform;
            if (dir != 0f)
            {
                Vector3 p = transform.position;
                p.x = Mathf.Clamp(p.x + dir * Speed * Time.deltaTime, minX, maxX);
                transform.position = p;
                body.flipX = dir < 0f;
                animTime += Time.deltaTime;
                if (walk.Length > 0)
                {
                    body.sprite = walk[(int)(animTime * 10f) % walk.Length];
                }
                else
                {
                    picture.localPosition = basePosition + new Vector3(0f, Mathf.Abs(Mathf.Sin(animTime * 9f)) * 0.08f, 0f);
                }
            }
            else
            {
                animTime = 0f;
                body.sprite = idle;
                picture.localPosition = basePosition;
            }
        }
    }
}
