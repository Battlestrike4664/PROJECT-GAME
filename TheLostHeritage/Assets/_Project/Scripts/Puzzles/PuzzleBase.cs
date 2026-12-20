using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Shared parchment puzzle window matching design.pdf pp. 5-6:
    /// Cream parchment shell (UIKit.NewWindow), icon + Cinzel uppercase title on left,
    /// Pua Red progress (0/3) centered or beside timer, clock timer pill turning Urgency Red <=10s with tick SFX,
    /// and Help (?) / Pause / Pua Red Close (X) buttons on the right.
    /// Points = 500 + 5 * secondsLeft + (200 if zero mistakes in this level).
    /// </summary>
    public abstract class PuzzleBase : MonoBehaviour
    {
        protected LevelScreen level;
        protected RectTransform panel;
        protected RectTransform content;

        RectTransform root;
        Image timerBg, timerIcon;
        Text timerText, progressText;
        float timeLeft;
        int totalSeconds;
        int lastWhole;
        bool running;
        bool urgentVisual;
        System.Action<int> onSolved;
        System.Action onClosed;

        protected abstract string Title { get; }
        protected virtual string IconName { get { return null; } }
        protected virtual Vector2 WindowSize { get { return new Vector2(1420f, 820f); } }
        protected virtual bool ShowHeaderProgress { get { return true; } }
        protected virtual bool CenterProgress { get { return false; } }

        /// <summary>False once the puzzle is solved, timed out or closed.</summary>
        public bool IsRunning { get { return running; } }
        protected float TimeLeft { get { return timeLeft; } }
        protected int TotalSeconds { get { return totalSeconds; } }

        protected abstract void BuildPuzzle();
        protected virtual void OnTick() { }

        public void Begin(LevelScreen owner, RectTransform canvas, int seconds, System.Action<int> solved, System.Action closed)
        {
            level = owner;
            onSolved = solved;
            onClosed = closed;
            totalSeconds = Mathf.Max(1, seconds);
            timeLeft = seconds;
            lastWhole = seconds;
            running = true;
            urgentVisual = false;

            var w = UIKit.NewWindow(canvas, Title, Title.ToUpperInvariant(), WindowSize, IconName, false, true);
            root = w.Root;
            panel = w.Panel;
            content = w.Body;

            // Right-to-left header cluster: Close (Pua Red), Pause, Help (?), Timer Pill, optional Progress
            UIKit.HeaderButton(w, "close", UIKit.Style.Close, Close, 52f, "X");
            UIKit.HeaderButton(w, "pause", UIKit.Style.Paper, OpenPause, 52f, "II");
            UIKit.HeaderButton(w, "help", UIKit.Style.Paper, OpenHelp, 52f, "?");

            var timerSlot = UIKit.HeaderSlot(w, 134f, 52f);
            timerBg = UIKit.Panel(timerSlot, "Timer Pill", UIKit.Paper, UIKit.ParchmentEdge, 10, 2, false);
            UIKit.Stretch(timerBg.rectTransform);
            timerIcon = UIKit.NewIcon(timerBg.transform, "clock", UIKit.Ink, 24f);
            if (timerIcon != null)
                UIKit.Anchor(timerIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f));
            timerText = UIKit.NewText(timerBg.transform, "Timer", seconds + "s", UIKit.FontMono, 25, UIKit.Ink, TextAnchor.MiddleCenter);
            UIKit.Anchors(timerText.rectTransform, Vector2.zero, Vector2.one, new Vector2(36f, 0f), new Vector2(-10f, 0f));

            if (ShowHeaderProgress)
            {
                if (CenterProgress)
                {
                    progressText = UIKit.NewText(w.Header, "Progress", "", UIKit.FontMono, 27, UIKit.PuaRed, TextAnchor.MiddleCenter);
                    UIKit.Place(progressText.rectTransform, UIKit.Center, UIKit.Center, Vector2.zero, new Vector2(160f, 52f));
                }
                else
                {
                    var progSlot = UIKit.HeaderSlot(w, 76f, 52f);
                    progressText = UIKit.NewText(progSlot, "Progress", "", UIKit.FontMono, 26, UIKit.PuaRed, TextAnchor.MiddleRight);
                    UIKit.Stretch(progressText.rectTransform);
                }
            }

            BuildPuzzle();
            UpdateTimer();
            OnTick();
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
            if (progressText != null) progressText.text = done + "/" + total;
        }

        void Update()
        {
            if (!running || level == null) return;
            if (level.IsMenuOpen) return;     // Help or Pause is open: countdown freezes
            timeLeft -= Time.deltaTime;
            int whole = Mathf.CeilToInt(timeLeft);
            if (whole != lastWhole)
            {
                lastWhole = whole;
                if (whole > 0 && whole <= 10) Sound.I.Play("tick");
            }
            UpdateTimer();
            OnTick();
            if (timeLeft <= 0f) TimeUp();
        }

        void UpdateTimer()
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(timeLeft));
            timerText.text = s + "s";
            bool urgent = s <= 10;
            if (urgent != urgentVisual)
            {
                urgentVisual = urgent;
                timerBg.sprite = Art.Rounded(urgent ? UIKit.Urgency : UIKit.Paper, urgent ? UIKit.Urgency : UIKit.ParchmentEdge, 10, 2);
                timerBg.type = Image.Type.Sliced;
                timerText.color = urgent ? UIKit.Cream : UIKit.Ink;
                if (timerIcon != null) timerIcon.color = urgent ? UIKit.Cream : UIKit.Ink;
            }
        }

        void TimeUp()
        {
            running = false;
            Game.I.MistakesThisLevel++;
            Sound.I.Play("wrong");
            Teardown();
            if (onClosed != null) onClosed();
            // After closing, so the message uses the room position instead of covering the HUD plaque
            level.Say("Time is up. Inspect the " + level.Data.displayName + " to try again.", 4f);
        }

        /// <summary>Counts a mistake (forfeits the 200-point clean-run bonus) and displays feedback.</summary>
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
            yield return new WaitForSeconds(0.55f);
            Teardown();
            if (onSolved != null) onSolved(points);
        }

        public void Close()
        {
            if (!running) return;     // already solved: let FinishAfterPause award the level
            running = false;
            Teardown();
            if (onClosed != null) onClosed();
        }

        void Teardown()
        {
            if (root != null)
            {
                root.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(root.gameObject);
                else DestroyImmediate(root.gameObject);
            }
            if (Application.isPlaying) Destroy(this);
        }
    }
}
