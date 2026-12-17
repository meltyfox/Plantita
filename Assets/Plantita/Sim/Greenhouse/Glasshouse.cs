using System;
using System.Collections.Generic;
using System.Linq;
using Plantita.Sim.Plants;

namespace Plantita.Sim.Greenhouse
{
    /// <summary>
    /// The benches everything grows on: which tray or mother plant is in which slot, the player's bench actions,
    /// and growing them all under the day's conditions. Sales live in the Nursery, which takes plants from here.
    /// </summary>
    public sealed class Glasshouse
    {
        private readonly BenchSlot[] slots;
        private readonly List<Zone> zones = new List<Zone>();
        private readonly IGrowthSettings growthSettings;
        private readonly Random germinationRandom;

        public Glasshouse(int width, int depth, Zone zone, IGrowthSettings growthSettings, int germinationSeed = 0)
        {
            if (width < 1)
                throw new ArgumentOutOfRangeException(nameof(width));
            if (depth < 1)
                throw new ArgumentOutOfRangeException(nameof(depth));

            this.growthSettings = growthSettings ?? throw new ArgumentNullException(nameof(growthSettings));
            zones.Add(zone ?? throw new ArgumentNullException(nameof(zone)));
            germinationRandom = new Random(germinationSeed);

            Width = width;
            Depth = depth;
            slots = new BenchSlot[width * depth];
            for (var z = 0; z < depth; z++)
            for (var x = 0; x < width; x++)
                slots[z * width + x] = new BenchSlot(new SlotCoord(x, z), zone, 1);
        }

        public int Width { get; }
        public int Depth { get; }
        public IReadOnlyList<BenchSlot> Slots => slots;
        public IReadOnlyList<Zone> Zones => zones;

        /// <summary>Pays for stock and pots. Null makes everything free.</summary>
        public IStockSupplier Supplier { get; set; }

        /// <summary>Raised after a slot gains, loses or changes what it holds, including a tray's count changing.</summary>
        public event Action<BenchSlot> SlotContentsChanged;

        /// <summary>Raised after watering, so views can show it at once rather than on the next tick.</summary>
        public event Action<BenchSlot> Watered;

        /// <summary>Raised when a tray on the benches moves on to a new growth stage, by growing or by potting on.</summary>
        public event Action<Tray> TrayStageReached;

        public bool Contains(SlotCoord coord) => coord.X >= 0 && coord.X < Width && coord.Z >= 0 && coord.Z < Depth;

        public BenchSlot GetSlot(SlotCoord coord) => Contains(coord) ? slots[coord.Z * Width + coord.X] : null;

        public int CountEmptySlots()
        {
            var count = 0;
            foreach (var slot in slots)
                if (slot.IsEmpty)
                    count++;
            return count;
        }

        /// <summary>Grows everything for a step under today's weather.</summary>
        public void Grow(double days, double outsideTemperature, double daylight, double dryingRate)
        {
            if (days <= 0)
                return;

            foreach (var slot in slots)
            {
                var needs = slot.Needs;
                if (needs == null)
                    continue;

                needs.Conditions = new GrowingConditions(
                    daylight * slot.LightFactor,
                    slot.Zone.GetTemperature(outsideTemperature, daylight),
                    dryingRate);
                slot.Tray?.Grow(days);
                slot.Mother?.Grow(days);
            }
        }

        public SlotActionResult TryStartTray(SlotCoord coord, ISpeciesDefinition species, PropagationSource source)
        {
            var slot = GetSlot(coord);
            if (slot == null)
                return SlotActionResult.OutOfBounds;
            if (species == null)
                return SlotActionResult.NothingSelected;
            if (!slot.IsEmpty)
                return SlotActionResult.SlotOccupied;
            if (source == PropagationSource.Cutting || !species.CanPropagateFrom(source))
                return SlotActionResult.NotAvailable;

            var stage = source == PropagationSource.Plug ? GrowthStage.Liner : GrowthStage.Propagating;
            var count = Math.Max(1, species.GetPlantsPerSlot(stage));

            // Paid only once the slot is known to be free, so a tap on an occupied slot never costs money.
            var purchase = Supplier?.TryBuyTrayStock(species, source, count) ?? StockPurchase.Bought;
            if (purchase != StockPurchase.Bought)
                return ToResult(purchase);

            var failedSeed = source == PropagationSource.Seed ? RollFailedSeed(species, count) : 0;
            Place(slot, new Tray(species, source, count, growthSettings, failedSeed));
            return SlotActionResult.TrayStarted;
        }

        public SlotActionResult TryPlaceMotherPlant(SlotCoord coord, ISpeciesDefinition species)
        {
            var slot = GetSlot(coord);
            if (slot == null)
                return SlotActionResult.OutOfBounds;
            if (species == null)
                return SlotActionResult.NothingSelected;
            if (!slot.IsEmpty)
                return SlotActionResult.SlotOccupied;
            if (!species.CanPropagateFrom(PropagationSource.Cutting))
                return SlotActionResult.NotAvailable;

            var purchase = Supplier?.TryBuyMotherPlant(species) ?? StockPurchase.Bought;
            if (purchase != StockPurchase.Bought)
                return ToResult(purchase);

            Place(slot, new MotherPlant(species, growthSettings));
            return SlotActionResult.MotherPlaced;
        }

        /// <summary>Fills an empty slot with as many of a mother plant's ready cuttings as a propagation tray holds.</summary>
        public SlotActionResult TryTakeCuttings(SlotCoord motherCoord, SlotCoord targetCoord)
        {
            var motherSlot = GetSlot(motherCoord);
            var target = GetSlot(targetCoord);
            if (motherSlot == null || target == null)
                return SlotActionResult.OutOfBounds;
            if (motherSlot.Mother == null)
                return SlotActionResult.NotAvailable;
            if (!motherSlot.Mother.HasCuttingsReady)
                return SlotActionResult.NoCuttingsReady;
            if (!target.IsEmpty)
                return SlotActionResult.SlotOccupied;

            var mother = motherSlot.Mother;
            var taken = mother.TakeCuttings(Math.Max(1, mother.Species.GetPlantsPerSlot(GrowthStage.Propagating)));
            Place(target, new Tray(mother.Species, PropagationSource.Cutting, taken, growthSettings));
            return SlotActionResult.CuttingsTaken;
        }

        /// <summary>Takes cuttings from the mother into the nearest empty slot.</summary>
        public SlotActionResult TryTakeCuttingsToNearestFreeSlot(SlotCoord motherCoord)
        {
            var motherSlot = GetSlot(motherCoord);
            if (motherSlot == null)
                return SlotActionResult.OutOfBounds;
            if (motherSlot.Mother == null)
                return SlotActionResult.NotAvailable;
            if (!motherSlot.Mother.HasCuttingsReady)
                return SlotActionResult.NoCuttingsReady;

            var target = FindNearestEmptySlots(motherCoord, 1);
            return target.Count == 0 ? SlotActionResult.NoFreeSlot : TryTakeCuttings(motherCoord, target[0].Coord);
        }

        public SlotActionResult TryWater(SlotCoord coord)
        {
            var slot = GetSlot(coord);
            if (slot == null)
                return SlotActionResult.OutOfBounds;
            if (slot.IsEmpty)
                return SlotActionResult.SlotEmpty;

            slot.Needs.Water();
            Watered?.Invoke(slot);
            return SlotActionResult.Watered;
        }

        /// <summary>
        /// Moves a ready liner tray into sale pots. Bigger pots can fit fewer per slot, so the plants that no longer fit
        /// go to the nearest empty slots; with too few free, nothing happens.
        /// </summary>
        public SlotActionResult TryPotOn(SlotCoord coord)
        {
            var slot = GetSlot(coord);
            if (slot == null)
                return SlotActionResult.OutOfBounds;
            if (slot.Tray == null)
                return slot.IsEmpty ? SlotActionResult.SlotEmpty : SlotActionResult.NotAvailable;

            var tray = slot.Tray;
            if (!tray.IsReadyToPotOn)
                return SlotActionResult.NotReady;

            var perSlot = Math.Max(1, tray.Species.GetPlantsPerSlot(GrowthStage.Finished));
            var overflow = Math.Max(0, tray.Count - perSlot);
            var overflowSlots = FindNearestEmptySlots(coord, (overflow + perSlot - 1) / perSlot);
            if (overflowSlots.Count * perSlot < overflow)
                return SlotActionResult.NoFreeSlot;

            var purchase = Supplier?.TryPayForPottingOn(tray.Species, tray.Count) ?? StockPurchase.Bought;
            if (purchase != StockPurchase.Bought)
                return ToResult(purchase);

            // Split before potting on: the split trays copy this one's stage, and PotOn moves each to Finished.
            foreach (var target in overflowSlots)
            {
                var split = tray.SplitOff(Math.Min(perSlot, tray.Count - perSlot));
                split.PotOn(split.Count);
                Place(target, split);
            }

            tray.PotOn(tray.Count);
            return SlotActionResult.PottedOn;
        }

        /// <summary>
        /// The one-tap action. Empty: start the chosen stock. Mother plant: take ready cuttings to the nearest free slot,
        /// else water. Tray: pot on when ready, else water. Selling a ready tray is the Nursery's part of the tap.
        /// </summary>
        public SlotActionResult Tend(SlotCoord coord, StockChoice choice)
        {
            var slot = GetSlot(coord);
            if (slot == null)
                return SlotActionResult.OutOfBounds;

            if (slot.IsEmpty)
                return StartChosenStock(coord, choice);

            if (slot.Mother != null)
                return slot.Mother.HasCuttingsReady ? TryTakeCuttingsToNearestFreeSlot(coord) : TryWater(coord);

            return slot.Tray.IsReadyToPotOn ? TryPotOn(coord) : TryWater(coord);
        }

        /// <summary>Takes plants out of a tray, clearing the slot when none are left. Used by sales.</summary>
        internal void RemovePlants(BenchSlot slot, int count)
        {
            slot.Tray.RemovePlants(count);
            if (slot.Tray.Count > 0)
                return;

            slot.Tray = null;
            SlotContentsChanged?.Invoke(slot);
        }

        /// <summary>Places a tray without paying, for starter stock and free plants.</summary>
        public bool TryPlaceFreeTray(SlotCoord coord, ISpeciesDefinition species, PropagationSource source, int count)
        {
            var slot = GetSlot(coord);
            if (slot == null || !slot.IsEmpty || species == null || count < 1)
                return false;

            Place(slot, new Tray(species, source, count, growthSettings));
            return true;
        }

        /// <summary>Places a mother plant without paying, for starter stock and free plants.</summary>
        public bool TryPlaceFreeMotherPlant(SlotCoord coord, ISpeciesDefinition species)
        {
            var slot = GetSlot(coord);
            if (slot == null || !slot.IsEmpty || species == null)
                return false;

            Place(slot, new MotherPlant(species, growthSettings));
            return true;
        }

        /// <summary>Up to max empty slots, nearest first; ties go front to back, then left to right.</summary>
        public List<BenchSlot> FindNearestEmptySlots(SlotCoord from, int max)
        {
            if (max <= 0)
                return new List<BenchSlot>();

            // OrderBy is stable, so equal distances keep slot order.
            return slots.Where(slot => slot.IsEmpty)
                .OrderBy(slot => slot.Coord.DistanceTo(from))
                .Take(max)
                .ToList();
        }

        /// <summary>Takes cuttings from the mother of this species with the most ready, into an empty slot.</summary>
        private SlotActionResult TakeCuttingsFromAnyMother(SlotCoord target, ISpeciesDefinition species)
        {
            BenchSlot best = null;
            foreach (var slot in slots)
                if (slot.Mother != null && slot.Mother.Species == species && slot.Mother.HasCuttingsReady &&
                    (best == null || slot.Mother.CuttingsReady > best.Mother.CuttingsReady))
                    best = slot;

            return best == null ? SlotActionResult.NoCuttingsReady : TryTakeCuttings(best.Coord, target);
        }

        private SlotActionResult StartChosenStock(SlotCoord coord, StockChoice choice)
        {
            if (choice.IsNone)
                return SlotActionResult.NothingSelected;

            return choice.Kind switch
            {
                StockKind.MotherPlant => TryPlaceMotherPlant(coord, choice.Species),
                StockKind.Cutting => TakeCuttingsFromAnyMother(coord, choice.Species),
                _ => TryStartTray(coord, choice.Species, StockChoice.ToSource(choice.Kind)),
            };
        }

        private int RollFailedSeed(ISpeciesDefinition species, int count)
        {
            var minRate = Math.Max(0, Math.Min(1, species.MinGerminationRate));
            var rate = minRate + germinationRandom.NextDouble() * (1 - minRate);
            var comingUp = Math.Max(1, (int)Math.Round(count * rate, MidpointRounding.AwayFromZero));
            return count - Math.Min(count, comingUp);
        }

        private void Place(BenchSlot slot, Tray tray)
        {
            slot.Tray = tray;
            tray.StageChanged += t => TrayStageReached?.Invoke(t);
            tray.CountChanged += t =>
            {
                // A tray emptied by a sale is cleared by RemovePlants, which raises its own change.
                if (t.Count > 0 && slot.Tray == t)
                    SlotContentsChanged?.Invoke(slot);
            };
            SlotContentsChanged?.Invoke(slot);
        }

        private void Place(BenchSlot slot, MotherPlant mother)
        {
            slot.Mother = mother;
            mother.CuttingsChanged += _ => SlotContentsChanged?.Invoke(slot);
            SlotContentsChanged?.Invoke(slot);
        }

        private static SlotActionResult ToResult(StockPurchase purchase) => purchase switch
        {
            StockPurchase.NotEnoughMoney => SlotActionResult.NotEnoughMoney,
            StockPurchase.Locked => SlotActionResult.NotUnlocked,
            _ => SlotActionResult.NotAvailable,
        };
    }
}
