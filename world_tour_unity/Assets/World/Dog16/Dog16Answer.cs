using UnityEngine;
using WorldTour.Game.Modes;
using WorldTour.Game.Ui;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Dog16
{
    /// <summary>
    /// CR2: the typed (fill in) question on a touch tablet. The same answer box as the other typed games (<see cref="TypedField"/> with its page input,
    /// <see cref="DomLine"/>) sits on the club's card between the question and the buttons, so her finger raises the keyboard and Go submits.
    /// The box stays while the card is rebuilt, and goes (which closes the keyboard) when the question is over. A desk keeps the old typing.
    /// Off with <see cref="On"/>: typed questions are then left out on touch again.
    /// </summary>
    public static class Dog16Answer
    {
        public static bool On = true;
        const float Gap = 10f;
        static TypedField s_Box;

        /// <summary>A typed question is asked with the page's input box.</summary>
        public static bool Box { get { return On && DomLine.Wanted; } }
        /// <summary>A touch tablet with no way to type: rounds and ring walks draw no fill in question.</summary>
        public static bool LeaveOut(bool touch) { return touch && !Box; }
        public static bool Showing { get { return s_Box != null; } }
        /// <summary>What she has typed: the box's text when there is a box, else <paramref name="typed"/>.</summary>
        public static string Read(string typed) { return s_Box != null ? s_Box.Text : typed; }
        public static void Clear() { if (s_Box != null) s_Box.Text = ""; }

        /// <summary>Called after every card the club opens: on a typed question the box is made (once) and given room; on any other card it goes.</summary>
        public static void Fit(WorldUi ui, bool typing, System.Action<string> submitted)
        {
            if (!typing || !Box || ui == null) { Close(); return; }
            var card = ui.CanvasRect.Find("Dialog") as RectTransform;
            var row = card != null ? card.Find("Buttons") as RectTransform : null;
            if (row == null) return;
            if (s_Box == null)
            {
                s_Box = TypedField.Make(card, "", card.sizeDelta.x - 40f);
                s_Box.Input.characterLimit = 60;
                s_Box.Submitted += submitted;
            }
            float above = row.offsetMax.y + Gap;   // the buttons' top edge
            var rt = (RectTransform)s_Box.transform;
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 0f); rt.pivot = new Vector2(.5f, 0f);
            rt.offsetMin = new Vector2(20f, above); rt.offsetMax = new Vector2(-20f, above + TypedField.Height);
            card.sizeDelta += new Vector2(0f, TypedField.Height + Gap);
            float room = ui.CanvasRect.rect.height - 32f;
            if (card.sizeDelta.y * card.localScale.y > room) { float s = room / card.sizeDelta.y; card.localScale = new Vector3(s, s, 1f); }
        }

        public static void Close()
        {
            if (s_Box == null) return;
            var go = s_Box.gameObject;
            var line = s_Box.GetComponentInChildren<DomLine>(true);
            if (line != null) line.Release();   // closes the keyboard now, not at the end of the frame
            s_Box = null;
            if (Application.isPlaying) Object.Destroy(go); else Object.DestroyImmediate(go);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { s_Box = null; }
    }
}
