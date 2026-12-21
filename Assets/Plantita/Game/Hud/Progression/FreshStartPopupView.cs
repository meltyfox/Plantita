using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Progression
{
    /// <summary>
    /// The card that offers a Fresh Start, either when the nursery goes bust or from the Nursery drawer. It says what is
    /// cleared and what is kept, and nothing happens until the player confirms. The game pauses while it's up.
    /// </summary>
    public sealed class FreshStartPopupView
    {
        private readonly VisualElement element;
        private readonly Label title;
        private readonly Label body;
        private readonly Label keeps;

        public FreshStartPopupView(VisualElement element)
        {
            this.element = element;
            title = element.Q<Label>("fresh-start-title");
            body = element.Q<Label>("fresh-start-body");
            keeps = element.Q<Label>("fresh-start-keeps");
            ConfirmButton = element.Q<Button>("fresh-start-confirm");
            ConfirmButton.text = HudText.FreshStartConfirm;
            ConfirmButton.clicked += Confirm;
            NotNowButton = element.Q<Button>("fresh-start-not-now");
            NotNowButton.clicked += Close;
        }

        public Button ConfirmButton { get; }
        public Button NotNowButton { get; }
        public bool IsOpen => !element.ClassListContains("hidden");
        public string BodyText => body.text;

        /// <summary>Raised when the player confirms, before the card closes.</summary>
        public event System.Action Confirmed;

        /// <summary>Raised after the card opens.</summary>
        public event System.Action Opened;

        /// <summary>Raised after the card closes, whether confirmed or not.</summary>
        public event System.Action Closed;

        /// <summary>Opens the card, worded for a nursery that has run out, one in debt, or one that is neither.</summary>
        public void Open(bool bust, bool inDebt, double reputationLoss)
        {
            title.text = HudText.FreshStartTitle;
            body.text = bust ? HudText.FreshStartBust : inDebt ? HudText.FreshStartInDebt : HudText.FreshStartAnyTime;
            keeps.text = HudText.FreshStartKeeps((int)System.Math.Round(reputationLoss * 100));
            element.RemoveFromClassList("hidden");
            Opened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen)
                return;
            element.AddToClassList("hidden");
            Closed?.Invoke();
        }

        private void Confirm()
        {
            Confirmed?.Invoke();
            Close();
        }
    }
}
