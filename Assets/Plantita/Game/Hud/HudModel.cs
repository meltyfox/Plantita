using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Properties;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud
{
    /// <summary>
    /// The values the HUD's status bar labels show, as a data source for UI Toolkit runtime binding.
    /// UXML binds to these by name, so the layout can change in UI Builder without touching code.
    /// Raising propertyChanged plus a view hash means a binding only updates when its value actually changed.
    /// </summary>
    public sealed class HudModel : INotifyBindablePropertyChanged, IDataSourceViewHashProvider
    {
        private long version;

        private string moneyText = "";
        private string weekText = "";
        private string outsideTemperatureText = "";

        public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

        /// <summary>The amount without a £, which the icon beside it shows.</summary>
        [CreateProperty] public string MoneyText { get => moneyText; set => Set(ref moneyText, value); }
        [CreateProperty] public string WeekText { get => weekText; set => Set(ref weekText, value); }
        [CreateProperty] public string OutsideTemperatureText { get => outsideTemperatureText; set => Set(ref outsideTemperatureText, value); }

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
