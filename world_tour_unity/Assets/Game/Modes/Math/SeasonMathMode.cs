using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WorldTour.Core.Maths.Gen;
using WorldTour.Game.Map;
using WorldTour.Game.Show;
using WorldTour.Game.Ui;

namespace WorldTour.Game.Modes
{
    /// <summary>
    /// 12X.3: the seasonal math question (one of math_season.json, a Problem of kind "xmas"). Whatever skill's show it turns up in, it is the same plain screen:
    /// a desk with a row of wrapped gifts on the left, the prompt card and the shared keypad on the right, the usual hint ladder (the problem's three steps) and
    /// the usual three tries. Rules: <see cref="TypedMathRound"/>. Keyboard: the number keys and Enter, as every typed math song.
    /// Logs "WT_MATH mode=season kind=xmas skill= level= seed= answer=" and "WT_MATH_SUBMIT val= result= tries=".
    /// </summary>
    public sealed class SeasonMathMode : MonoBehaviour, ISongMode
    {
        public const string Tag = "holiday math", PromptLabel = "a holiday question", Intro = "a holiday question! work it out and type your answer.";

        private SongContext _ctx;
        private MathSongHost _song;
        private RectTransform _desk;
        private ShowButton _next;

        public Problem Problem { get; private set; }
        public TypedMathRound Round { get; private set; }
        public MathKeypad Pad { get; private set; }

        public void Render(SongContext ctx)
        {
            _ctx = ctx;
            Problem p = Problem = ctx.Problem;
            _song = new MathSongHost(ctx, "season", () => _desk);
            Debug.Log("WT_MATH mode=season kind=" + p.Kind + " skill=" + p.Skill + " level=" + p.Level + " seed=" + p.Seed + " answer=" + TypedMathRound.KeyedAnswer(p.Answer));
            MathUi.Columns(ctx.Area, out RectTransform left, out RectTransform right);
            _desk = MathUi.Desk(left, Tag);
            Gifts(_desk);
            _next = MathUi.Controls(ctx, left, out _);
            MathUi.PromptCard(right, p.Prompt, PromptLabel);
            Pad = MathKeypad.Make(right, p.Answer.Type, "check it", () => MathUi.ShowNext(_ctx, _next));
            Round = new TypedMathRound(_song, p, Pad, s => ctx.Next(s));
            Pad.Submitted += text =>
            {
                TypedMathResult r = Round.Submit(text);
                Debug.Log("WT_MATH_SUBMIT val=" + text + " result=" + r.ToString().ToLowerInvariant() + " tries=" + _ctx.Tries);
            };
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);   // Enter goes to the pad
            ctx.Later(() => _song.Say(Intro, "idle"), .01f);
            ctx.Later(() => { if (Pad != null) Pad.LogPositions(); }, .45f);
        }

        /// <summary>A row of five wrapped gifts, drawn from plain boxes and ribbons in the theme colours.</summary>
        static void Gifts(RectTransform desk)
        {
            RectTransform row = SpellingUi.Row(desk, "Gifts", 14f, 96f);
            ColorRole[] bodies = { ColorRole.Accent, ColorRole.Accent2, ColorRole.PaperDeep, ColorRole.Accent, ColorRole.Accent2 };
            float[] heights = { 74f, 92f, 64f, 84f, 70f };
            for (int i = 0; i < bodies.Length; i++)
            {
                RectTransform g = SpellingUi.Box("Gift " + (i + 1), row, 96f, heights[i]);
                Image body = UiKit.Box(g, "Box", bodies[i]);
                UiKit.Stretch(body.rectTransform);
                Image tall = UiKit.Box(g, "Ribbon", ColorRole.Card);
                tall.rectTransform.anchorMin = new Vector2(.5f, 0f); tall.rectTransform.anchorMax = new Vector2(.5f, 1f);
                tall.rectTransform.sizeDelta = new Vector2(12f, 0f); tall.rectTransform.anchoredPosition = Vector2.zero;
                Image flat = UiKit.Box(g, "Band", ColorRole.Card);
                flat.rectTransform.anchorMin = new Vector2(0f, .5f); flat.rectTransform.anchorMax = new Vector2(1f, .5f);
                flat.rectTransform.sizeDelta = new Vector2(0f, 12f); flat.rectTransform.anchoredPosition = Vector2.zero;
            }
        }
    }
}
