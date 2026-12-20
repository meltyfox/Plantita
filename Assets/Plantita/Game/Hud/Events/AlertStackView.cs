using System.Collections.Generic;
using Plantita.Sim.Events;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Events
{
    /// <summary>
    /// The alert stack down the right edge: one icon card per open event, newest on top, with a "+N" tab past the most
    /// it shows. Each card's ring empties as its time runs out, and the card jiggles once a real second when a third is
    /// left. An answered card fills green with a tick and fades; a missed one just fades. Timings live in the USS.
    /// </summary>
    public sealed class AlertStackView
    {
        public const int MostShown = 6;

        // How long a card shows its tick, then how long it takes to fade, before it leaves the stack.
        private const long TickMs = 500;
        private const long FadeMs = 350;

        // The part of each real second a card that needs attention spends jiggling.
        private const float JiggleSeconds = 0.25f;

        private readonly VisualElement stack;
        private readonly Label more;
        private readonly EventDirector director;
        private readonly System.Func<IEventDefinition, Glyph> iconFor;
        private readonly System.Action<ActiveEvent> open;
        private readonly Dictionary<ActiveEvent, AlertCard> cards = new Dictionary<ActiveEvent, AlertCard>();
        private readonly List<AlertCard> order = new List<AlertCard>();

        public AlertStackView(VisualElement stack, EventDirector director, System.Func<IEventDefinition, Glyph> iconFor,
            System.Action<ActiveEvent> open)
        {
            this.stack = stack;
            this.director = director;
            this.iconFor = iconFor;
            this.open = open;

            more = new Label();
            more.AddToClassList("alert-stack__more");
            stack.Add(more);

            foreach (var offered in director.Active)
                Add(offered);
            director.Offered += Add;
            director.Ended += OnEnded;
            Refresh(0);
        }

        /// <summary>Cards in the stack, newest first, including any still fading out.</summary>
        public IReadOnlyList<AlertCard> Cards => order;

        public AlertCard CardFor(ActiveEvent offered) => cards.TryGetValue(offered, out var card) ? card : null;

        public int HiddenCount => Mathf.Max(0, OpenCount - MostShown);

        public string MoreText => more.text;

        private int OpenCount
        {
            get
            {
                var count = 0;
                foreach (var card in order)
                    if (card.Event.IsOpen)
                        count++;
                return count;
            }
        }

        public void Unsubscribe()
        {
            director.Offered -= Add;
            director.Ended -= OnEnded;
        }

        /// <summary>Called every frame with real (unscaled) seconds, so the jiggle keeps time whatever the game speed.</summary>
        public void Refresh(float realSeconds)
        {
            var now = director.Now;
            var jiggling = realSeconds - Mathf.Floor(realSeconds) < JiggleSeconds;
            var shown = 0;
            foreach (var card in order)
            {
                if (!card.Event.IsOpen)
                    continue;
                var left = (float)card.Event.TimeLeft(now);
                card.TimeLeft = left;
                card.EnableInClassList(AlertCard.JiggleClass, jiggling && !card.Event.IsWarning && left <= 1f / 3);
                card.EnableInClassList("hidden", shown >= MostShown);
                shown++;
            }

            var hidden = HiddenCount;
            more.text = hidden > 0 ? $"+{hidden}" : "";
            more.EnableInClassList("hidden", hidden == 0);
        }

        private void Add(ActiveEvent offered)
        {
            if (cards.ContainsKey(offered))
                return;
            var card = new AlertCard(offered, iconFor(offered.Definition));
            card.clicked += () =>
            {
                if (card.Event.IsOpen)
                    open(card.Event);
            };
            cards.Add(offered, card);
            order.Insert(0, card);
            stack.Insert(0, card);
        }

        private void OnEnded(ActiveEvent offered)
        {
            if (!cards.TryGetValue(offered, out var card))
                return;
            card.SetEnabled(false);
            card.RemoveFromClassList(AlertCard.JiggleClass);
            if (offered.State == ActiveEventState.Missed)
            {
                FadeOut(card);
                return;
            }
            card.AddToClassList(AlertCard.DoneClass);
            card.MarkDirtyRepaint();
            card.schedule.Execute(() => FadeOut(card)).StartingIn(TickMs);
        }

        private void FadeOut(AlertCard card)
        {
            card.AddToClassList(AlertCard.GoneClass);
            card.schedule.Execute(() => Remove(card)).StartingIn(FadeMs);
        }

        private void Remove(AlertCard card)
        {
            cards.Remove(card.Event);
            order.Remove(card);
            card.RemoveFromHierarchy();
        }
    }
}
