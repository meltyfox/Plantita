using System;
using System.Collections.Generic;
using System.Linq;
using Plantita.Sim;
using Plantita.Sim.Economy;
using Plantita.Sim.Progression;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Progression
{
    /// <summary>
    /// The Nursery drawer's two pages. Progress shows the current tier and the checklist for the next one, each line
    /// ticked once met or with how far along it is, and ends with the Fresh Start button. Reputation shows the four
    /// tracks and how to raise each.
    /// </summary>
    public sealed class NurseryProgressView
    {
        private const string MetClass = "requirement--met";

        private readonly Nursery nursery;
        private readonly Func<string, string> upgradeName;
        private readonly Label tierLine;
        private readonly Label nextLine;
        private readonly VisualElement checklist;
        private readonly List<(IRequirement requirement, VisualElement line, Label progress, VisualElement fill, GlyphIcon tick)> lines =
            new List<(IRequirement, VisualElement, Label, VisualElement, GlyphIcon)>();
        private readonly Dictionary<ReputationTrack, Label> reputationValues = new Dictionary<ReputationTrack, Label>();
        private ITierDefinition shownNext;
        private bool built;

        public NurseryProgressView(VisualElement progressPage, VisualElement reputationPage, Nursery nursery, Func<string, string> upgradeName)
        {
            this.nursery = nursery;
            this.upgradeName = upgradeName;
            var progress = progressPage is ScrollView scroll ? scroll.contentContainer : progressPage;
            progress.Clear();

            tierLine = new Label { name = "tier-name" };
            tierLine.AddToClassList("record-card__title");
            tierLine.AddToClassList("tier__name");
            progress.Add(tierLine);
            nextLine = new Label { name = "tier-next" };
            nextLine.AddToClassList("tier__next");
            progress.Add(nextLine);
            checklist = new VisualElement { name = "tier-checklist" };
            checklist.AddToClassList("tier__checklist");
            progress.Add(checklist);

            var rule = new VisualElement { pickingMode = PickingMode.Ignore };
            rule.AddToClassList("record-card__rule");
            rule.AddToClassList("fresh-start__rule");
            progress.Add(rule);
            FreshStartButton = new Button { name = "fresh-start-button", text = HudText.FreshStartButton, focusable = false };
            FreshStartButton.AddToClassList("fresh-start__button");
            progress.Add(FreshStartButton);

            var reputation = reputationPage is ScrollView repScroll ? repScroll.contentContainer : reputationPage;
            reputation.Clear();
            foreach (ReputationTrack track in Enum.GetValues(typeof(ReputationTrack)))
                reputation.Add(ReputationRow(track));

            Refresh();
        }

        /// <summary>Opens the Fresh Start card, which asks before anything is cleared.</summary>
        public Button FreshStartButton { get; }

        public string TierText => tierLine.text;
        public string NextText => nextLine.text;
        public int ChecklistCount => lines.Count;
        public int MetCount => lines.Count(l => l.line.ClassListContains(MetClass));
        public string ReputationText(ReputationTrack track) => reputationValues[track].text;

        public void Refresh()
        {
            var tiers = nursery.Tiers;
            var current = tiers.Current;
            tierLine.text = current == null ? "" : HudText.TierLine(current.Number, current.DisplayName);

            var next = tiers.Next;
            if (!built || next != shownNext)
                BuildChecklist(next);

            foreach (var (requirement, line, progressLabel, fill, tick) in lines)
            {
                var currentValue = requirement.Current(nursery);
                var met = requirement.IsMet(nursery);
                line.EnableInClassList(MetClass, met);
                tick.EnableInClassList("hidden", !met);
                progressLabel.text = met ? "" : HudText.RequirementProgress(requirement, currentValue);
                var fraction = requirement.Target <= 0 ? 1f : Math.Min(1f, Math.Max(0f, (float)currentValue / requirement.Target));
                fill.style.width = Length.Percent(fraction * 100);
            }

            foreach (var pair in reputationValues)
                pair.Value.text = nursery.Reputation[pair.Key].ToString();
        }

        private void BuildChecklist(ITierDefinition next)
        {
            built = true;
            shownNext = next;
            checklist.Clear();
            lines.Clear();

            nextLine.text = next == null ? HudText.TopTier : HudText.NextTier(next.DisplayName);
            if (next == null)
                return;

            foreach (var requirement in next.Requirements)
            {
                var text = HudText.Requirement(requirement, upgradeName);
                if (text == null)
                    continue;

                var line = new VisualElement();
                line.AddToClassList("requirement");
                var row = new VisualElement();
                row.AddToClassList("requirement__row");
                var tick = new GlyphIcon { Glyph = Glyph.Tick };
                tick.AddToClassList("requirement__tick");
                row.Add(tick);
                var label = new Label(text);
                label.AddToClassList("requirement__label");
                row.Add(label);
                var progressLabel = new Label();
                progressLabel.AddToClassList("requirement__progress");
                row.Add(progressLabel);
                line.Add(row);
                var bar = new VisualElement();
                bar.AddToClassList("requirement__bar");
                var fill = new VisualElement();
                fill.AddToClassList("requirement__fill");
                bar.Add(fill);
                line.Add(bar);
                checklist.Add(line);
                lines.Add((requirement, line, progressLabel, fill, tick));
            }
        }

        private VisualElement ReputationRow(ReputationTrack track)
        {
            var row = new VisualElement { name = $"reputation-{track.ToString().ToLowerInvariant()}" };
            row.AddToClassList("reputation-row");
            var icon = new GlyphIcon { Glyph = HudText.ReputationGlyph(track) };
            icon.AddToClassList("reputation-row__icon");
            row.Add(icon);
            var text = new VisualElement();
            text.AddToClassList("reputation-row__text");
            var name = new Label(HudText.ReputationTrack(track));
            name.AddToClassList("reputation-row__name");
            text.Add(name);
            var hint = new Label(HudText.ReputationHint(track));
            hint.AddToClassList("reputation-row__hint");
            text.Add(hint);
            row.Add(text);
            var value = new Label();
            value.AddToClassList("reputation-row__value");
            row.Add(value);
            reputationValues[track] = value;
            return row;
        }
    }
}
