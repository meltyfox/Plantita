using Plantita.Sim;
using Plantita.Sim.Economy;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Ledger
{
    /// <summary>
    /// The weekly accounts, dropping down from the money in the ledger strip: the last week's money in and out by
    /// reason, its net, and the balance now. Opened by tapping the money.
    /// </summary>
    public sealed class AccountsCardView
    {
        private const string HiddenClass = "hidden";
        private const string LineClass = "ledger-card__line";
        private const string LabelClass = "ledger-card__label";
        private const string ValueClass = "ledger-card__value";
        private const string InClass = "ledger-card__value--in";
        private const string OverdrawnClass = "ledger-card__value--overdrawn";

        private readonly Nursery nursery;
        private readonly IRunningCostSettings settings;
        private readonly Label title;
        private readonly VisualElement lines;
        private readonly Label net;
        private readonly Label balance;
        private readonly Label note;

        public AccountsCardView(VisualElement element, Nursery nursery, IRunningCostSettings settings)
        {
            Element = element;
            this.nursery = nursery;
            this.settings = settings;
            title = element.Q<Label>("accounts-title");
            lines = element.Q("accounts-lines");
            net = element.Q<Label>("accounts-net");
            balance = element.Q<Label>("accounts-balance");
            note = element.Q<Label>("accounts-note");
        }

        public VisualElement Element { get; }
        public bool IsOpen => !Element.ClassListContains(HiddenClass);

        /// <summary>The lines shown, for tests: each reason's label and amount, in order.</summary>
        public VisualElement Lines => lines;

        public void Open()
        {
            Refresh();
            Element.RemoveFromClassList(HiddenClass);
        }

        public void Close() => Element.AddToClassList(HiddenClass);

        public void Toggle()
        {
            if (IsOpen)
                Close();
            else
                Open();
        }

        public void Refresh()
        {
            var report = nursery.LastWeek;
            lines.Clear();

            if (report == null)
            {
                title.text = "Accounts";
                net.text = "";
            }
            else
            {
                title.text = HudText.AccountsTitle(report.WeekNumber);
                foreach (var reason in report.Reasons)
                    lines.Add(Line(HudText.MoneyReason(reason), report[reason]));
                SetAmount(net, report.Net);
            }

            var wallet = nursery.Wallet;
            balance.text = HudText.Money(wallet.Balance);
            balance.EnableInClassList(OverdrawnClass, wallet.IsOverdrawn);

            note.text = wallet.IsOverdrawn ? HudText.Overdrawn(settings.OverdraftWeeklyInterest)
                : report == null ? HudText.NoAccountsYet
                : "";
            note.EnableInClassList(HiddenClass, string.IsNullOrEmpty(note.text));
        }

        private static VisualElement Line(string label, int pence)
        {
            var line = new VisualElement();
            line.AddToClassList(LineClass);
            var name = new Label(label);
            name.AddToClassList(LabelClass);
            var amount = new Label();
            amount.AddToClassList(ValueClass);
            SetAmount(amount, pence);
            line.Add(name);
            line.Add(amount);
            return line;
        }

        private static void SetAmount(Label label, int pence)
        {
            label.text = HudText.SignedPrice(pence);
            label.EnableInClassList(InClass, pence > 0);
        }
    }
}
