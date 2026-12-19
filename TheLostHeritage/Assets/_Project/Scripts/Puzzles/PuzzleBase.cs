using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Shared puzzle window: parchment panel, title, progress, countdown timer, and ? / Pause / Close buttons.
    /// Timer rules: turns red under 10 seconds with a tick sound each second; pauses while Help or Pause is open;
    /// when time runs out the puzzle closes, one mistake is counted, and it reshuffles on the next try.
    /// Points = 500 + 5 for every second left + 200 if there were no mistakes in this level.
    /// </summary>
    public abstract class PuzzleBase : MonoBehaviour
    {
        protected LevelScreen level;
        protected RectTransform panel;
        protected RectTransform content;

        RectTransform root;
        Text timerText, progressText;
        float timeLeft;
        int lastWhole;
        bool running;
        System.Action<int> onSolved;
        System.Action onClosed;

        protected abstract string Title { get; }
        protected abstract void BuildPuzzle();

        protected bool IsRunning
        {
            get { return running; }
        }

        public void Begin(LevelScreen owner, RectTransform canvas, int seconds, System.Action<int> solved, System.Action closed)
        {
            level = owner;
            onSolved = solved;
            onClosed = closed;
            timeLeft = seconds;
            lastWhole = seconds;
            running = true;

            root = UIKit.Node(canvas, Title);
            UIKit.Stretch(root);
            var dim = UIKit.NewImage(root, "Dim", null, new Color(0f, 0f, 0f, 0.6f), false, true);
            UIKit.Stretch(dim.rectTransform);
            var window = UIKit.Panel(root, "Window", UIKit.Parchment, UIKit.ParchmentEdge, 18, 3, true);
            panel = window.rectTransform;
            UIKit.Place(panel, UIKit.Center, UIKit.Center, Vector2.zero, new Vector2(1500f, 880f));

            var title = UIKit.NewText(panel, "Title", Title, UIKit.FontTitle, 42, UIKit.Brown);
            UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -26f), new Vector2(640f, 64f));
            progressText = UIKit.NewText(panel, "Progress", "", UIKit.FontMono, 30, UIKit.Brown, TextAnchor.MiddleCenter);
            UIKit.Place(progressText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(60f, -26f), new Vector2(200f, 64f));

            float x = -28f;
            x = TopButton("Close", UIKit.Style.Secondary, Close, x);
            x = TopButton("Pause", UIKit.Style.Pill, OpenPause, x);
            x = TopButton("?", UIKit.Style.Pill, OpenHelp, x);
            timerText = UIKit.NewText(panel, "Timer", "", UIKit.FontMono, 34, UIKit.Brown, TextAnchor.MiddleRight);
            UIKit.Place(timerText.rectTransform, Vector2.one, Vector2.one, new Vector2(x - 8f, -26f), new Vector2(150f, 64f));

            content = UIKit.Node(panel, "Content");
            UIKit.Stretch(content, 48f, 40f, 48f, 120f);
            BuildPuzzle();
            UpdateTimer();
        }

        float TopButton(string label, UIKit.Style style, System.Action onClick, float x)
        {
            var b = UIKit.NewButton(panel, label, style, onClick, 24, 60f, 60f);
            var rt = (RectTransform)b.transform;
            UIKit.Anchor(rt, Vector2.one, Vector2.one, new Vector2(x, -28f));
            return x - rt.sizeDelta.x - 12f;
        }

        void OpenPause()
        {
            level.OpenPause();
        }

        void OpenHelp()
        {
            level.OpenHelp();
        }

        protected void SetProgress(int done, int total)
        {
            progressText.text = done + "/" + total;
        }

        void Update()
        {
            if (!running || level == null) return;
            if (level.IsMenuOpen) return;     // Help or Pause is open: the timer waits
            timeLeft -= Time.deltaTime;
            int whole = Mathf.CeilToInt(timeLeft);
            if (whole != lastWhole)
            {
                lastWhole = whole;
                if (whole > 0 && whole <= 10) Sound.I.Play("tick");
            }
            UpdateTimer();
            if (timeLeft <= 0f) TimeUp();
        }

        void UpdateTimer()
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(timeLeft));
            timerText.text = (s / 60) + ":" + (s % 60).ToString("00");
            timerText.color = s <= 10 ? UIKit.Red : UIKit.Brown;
        }

        void TimeUp()
        {
            running = false;
            Game.I.MistakesThisLevel++;
            Sound.I.Play("wrong");
            level.Say("Time is up. Inspect the " + level.Data.displayName + " to try again.", 4f);
            Teardown();
            if (onClosed != null) onClosed();
        }

        /// <summary>Counts a mistake (no 200-point bonus for this level) and shows an optional message.</summary>
        protected void Mistake(string message)
        {
            Game.I.MistakesThisLevel++;
            Sound.I.Play("wrong");
            if (!string.IsNullOrEmpty(message)) level.Say(message, 3f);
        }

        protected void Solve()
        {
            if (!running) return;
            running = false;
            int left = Mathf.Max(0, Mathf.CeilToInt(timeLeft));
            int points = 500 + 5 * left + (Game.I.MistakesThisLevel == 0 ? 200 : 0);
            Sound.I.Play("success");
            StartCoroutine(FinishAfterPause(points));
        }

        IEnumerator FinishAfterPause(int points)
        {
            yield return new WaitForSeconds(0.6f);
            Teardown();
            if (onSolved != null) onSolved(points);
        }

        public void Close()
        {
            running = false;
            Teardown();
            if (onClosed != null) onClosed();
        }

        void Teardown()
        {
            if (root != null) Destroy(root.gameObject);
            Destroy(this);
        }
    }
}
