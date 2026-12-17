using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Properties;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// The values the HUD's labels and bars show, as a data source for UI Toolkit runtime binding.
    /// UXML binds to these by name, so the layout can change in UI Builder without touching code.
    /// Raising propertyChanged plus a view hash means a binding only updates when its value actually changed.
    /// </summary>
    public sealed class HudModel : INotifyBindablePropertyChanged, IDataSourceViewHashProvider
    {
        private long version;

        private string moneyText = "";
        private string reputationText = "";
        private string dayText = "";
        private string outsideTemperatureText = "";
        private float dayProgress;
        private string inspectorTitle = "";
        private string inspectorDetail = "";
        private float growth;
        private float water;
        private float light;
        private float happiness;

        public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

        [CreateProperty] public string MoneyText { get => moneyText; set => Set(ref moneyText, value); }
        [CreateProperty] public string ReputationText { get => reputationText; set => Set(ref reputationText, value); }
        [CreateProperty] public string DayText { get => dayText; set => Set(ref dayText, value); }
        [CreateProperty] public string OutsideTemperatureText { get => outsideTemperatureText; set => Set(ref outsideTemperatureText, value); }

        /// <summary>0 to 100, for a ProgressBar.</summary>
        [CreateProperty] public float DayProgress { get => dayProgress; set => Set(ref dayProgress, value); }

        [CreateProperty] public string InspectorTitle { get => inspectorTitle; set => Set(ref inspectorTitle, value); }
        [CreateProperty] public string InspectorDetail { get => inspectorDetail; set => Set(ref inspectorDetail, value); }

        /// <summary>Inspector bars, each 0 to 100.</summary>
        [CreateProperty] public float Growth { get => growth; set => Set(ref growth, value); }
        [CreateProperty] public float Water { get => water; set => Set(ref water, value); }
        [CreateProperty] public float Light { get => light; set => Set(ref light, value); }
        [CreateProperty] public float Happiness { get => happiness; set => Set(ref happiness, value); }

        public long GetViewHashCode() => version;

        private void Set<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return;

            field = value;
            version++;
            propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(propertyName));
        }
    }
}
