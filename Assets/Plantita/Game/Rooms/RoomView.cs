using System.Collections.Generic;
using Plantita.Game.Economy;
using Plantita.Game.Greenhouse;
using Plantita.Game.Plants;
using Plantita.Sim;
using Plantita.Sim.Plants;
using Plantita.Sim.Rooms;
using UnityEngine;

namespace Plantita.Game.Rooms
{
    /// <summary>Which room a RoomView shows.</summary>
    public enum RoomKind
    {
        StockRoom,
        PlantShop,
    }

    /// <summary>
    /// The stock room or the plant shop beside the glasshouse. Shows each tray on the room's shelves at one of its
    /// anchors, using the species' model for the tray's stage, and, for the shop, swaps between the closed and open
    /// dressing as the shop is bought or mothballed. Tapping the room opens its page in the Sell drawer; its colliders
    /// are what taps hit, so they sit on the same layer as the benches.
    /// </summary>
    public sealed class RoomView : MonoBehaviour
    {
        [SerializeField] private RoomKind kind;

        [Tooltip("Where trays stand, in shelf order. A tray beyond the last anchor isn't shown.")]
        [SerializeField] private Transform[] trayAnchors;

        [Tooltip("Shown while the shop is trading; hidden otherwise. Unused for the stock room.")]
        [SerializeField] private GameObject openDressing;

        [Tooltip("Shown while the shop isn't bought or is mothballed. Unused for the stock room.")]
        [SerializeField] private GameObject closedDressing;

        private readonly List<GameObject> shown = new List<GameObject>();
        private Nursery nursery;
        private Shelves shelves;
        private bool? shownTrading;

        public RoomKind Kind => kind;

        /// <summary>The tray models currently standing on the shelves, in shelf order.</summary>
        public IReadOnlyList<GameObject> ShownTrays => shown;

        private void Start()
        {
            var runner = FindAnyObjectByType<NurseryRunner>();
            if (runner != null && runner.Nursery != null)
                Bind(runner.Nursery);
        }

        public void Bind(Nursery boundNursery)
        {
            Unbind();
            nursery = boundNursery;
            shelves = kind == RoomKind.StockRoom ? nursery.StockRoom : nursery.Shop.Shelves;
            shelves.Changed += Refresh;
            nursery.Calendar.DayStarted += Refresh;
            nursery.Shop.MothballChanged += Refresh;
            nursery.Upgrades.Bought += OnUpgradeBought;
            Refresh();
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            if (nursery == null)
                return;
            shelves.Changed -= Refresh;
            nursery.Calendar.DayStarted -= Refresh;
            nursery.Shop.MothballChanged -= Refresh;
            nursery.Upgrades.Bought -= OnUpgradeBought;
            nursery = null;
        }

        private void OnUpgradeBought(Sim.Upgrades.IUpgradeDefinition upgrade, int bench) => Refresh();

        /// <summary>Rebuilds the tray models and the shop's dressing from the sim.</summary>
        public void Refresh()
        {
            if (nursery == null)
                return;

            if (kind == RoomKind.PlantShop)
            {
                var trading = nursery.Shop.IsTrading;
                if (shownTrading != trading)
                {
                    shownTrading = trading;
                    if (openDressing != null)
                        openDressing.SetActive(trading);
                    if (closedDressing != null)
                        closedDressing.SetActive(!trading);
                }
            }

            foreach (var model in shown)
                Destroy(model);
            shown.Clear();

            var trays = shelves.Trays;
            for (var i = 0; i < trays.Count && i < trayAnchors.Length; i++)
            {
                var model = ModelFor(trays[i], trayAnchors[i]);
                if (model != null)
                    shown.Add(model);
            }
        }

        private static GameObject ModelFor(Tray tray, Transform anchor)
        {
            if (anchor == null || !(tray.Species is SpeciesDefinition species))
                return null;
            var prefab = species.GetVisualPrefab(tray.Stage);
            if (prefab == null)
                return null;
            var model = Instantiate(prefab, anchor, worldPositionStays: false);
            BenchSlotView.ShowPlantCount(model.transform, tray.Count);
            return model;
        }
    }
}
