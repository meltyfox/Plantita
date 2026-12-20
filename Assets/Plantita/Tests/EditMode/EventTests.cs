using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Plantita.Sim;
using Plantita.Sim.Economy;
using Plantita.Sim.Events;
using Plantita.Sim.Greenhouse;
using Plantita.Sim.Plants;
using Plantita.Sim.Progression;
using Plantita.Sim.Timing;

namespace Plantita.Tests.EditMode
{
    public class EventTests
    {
        private Simulation sim;
        private FakeEconomySettings settings;
        private FakeClimateSettings climate;
        private FakeSpecies pothos;
        private FakeSpecies snake;
        private FakeTier hobby;
        private FakeTier market;

        [SetUp]
        public void Create()
        {
            sim = new Simulation();
            pothos = new FakeSpecies { Name = "Pothos", SpeciesTier = 1 };
            snake = new FakeSpecies { Name = "Snake", SpeciesTier = 2 };
            settings = new FakeEconomySettings { Money = 100_000, DayLength = 3, Starter = pothos };
            climate = new FakeClimateSettings();
            hobby = new FakeTier(1);
            market = new FakeTier(2, opensSupermarkets: true, new ReputationAtLeast(ReputationTrack.Customer, 1000));
        }

        private Nursery CreateNursery(params IEventDefinition[] events) =>
            new Nursery(sim, 4, 3, settings, climate, new ISpeciesDefinition[] { pothos, snake }, seed: 1,
                null, new ITierDefinition[] { hobby, market }, events);

        private void RunDays(double days) => sim.Clock.RunTicks((int)(days * settings.DayLength * SimClock.TicksPerSecond));

        private static EventEffect Effect(EventEffectKind kind, double amount = 0, int days = 0) =>
            new EventEffect(kind, amount, days);

        private FakeEvent OfficeClearance(int trays = 2) => new FakeEvent("office",
            new FakeChoice("Claim", 0, new EventEffect(EventEffectKind.FreeTrays, 0.3, count: trays,
                species: new ISpeciesDefinition[] { snake }, stage: GrowthStage.Finished)));

        private FakeEvent Boiler() => new FakeEvent("boiler",
            new FakeChoice("Pay for the repair", 15_000),
            new FakeChoice("Do without", 0, Effect(EventEffectKind.HeatingBreakdown, days: 14)))
        {
            Mood = EventMood.Bad,
            TimeoutDays = 7,
            MissedEffects = new[] { Effect(EventEffectKind.HeatingBreakdown, days: 14) },
        };

        private static void FillEveryEmptySlot(Nursery nursery, ISpeciesDefinition species)
        {
            foreach (var slot in nursery.Glasshouse.Slots.Where(s => s.IsFree).ToList())
                nursery.Glasshouse.TryPlaceFreeTray(slot.Coord, species, PropagationSource.Plug, 1);
        }

        // ---- Choices ----

        [Test]
        public void ClaimingFreePlants_PlacesGrownTraysInEmptySlots_AtLowStars()
        {
            var nursery = CreateNursery();
            var empty = nursery.Glasshouse.CountEmptySlots();
            var offered = nursery.Events.Offer(OfficeClearance());

            Assert.That(nursery.Events.Active, Has.Member(offered));
            Assert.That(offered.PlantsFrom(0), Is.EqualTo(new[] { snake, snake }));
            Assert.That(offered.SlotsNeeded(0), Is.EqualTo(2));
            Assert.That(nursery.Events.TryChoose(offered, 0), Is.EqualTo(EventChoiceResult.Done));

            var arrived = nursery.Glasshouse.Slots.Where(s => s.Tray?.Species == snake).Select(s => s.Tray).ToList();
            Assert.That(arrived, Has.Count.EqualTo(2));
            Assert.That(arrived.All(t => t.Stage == GrowthStage.Finished && t.Count == snake.PlantsPerSlot[2]), Is.True);
            Assert.That(arrived.All(t => t.QualityStars == 1), Is.True, "Neglected plants start at one star.");
            Assert.That(nursery.Glasshouse.CountEmptySlots(), Is.EqualTo(empty - 2));
            Assert.That(offered.State, Is.EqualTo(ActiveEventState.Chosen));
            Assert.That(nursery.Events.Active, Has.No.Member(offered));
        }

        [Test]
        public void FreePlants_NeedOneEmptySlot_AndWhatDoesntFitIsLeft()
        {
            var nursery = CreateNursery();
            var offered = nursery.Events.Offer(OfficeClearance(trays: 3));
            FillEveryEmptySlot(nursery, pothos);

            Assert.That(nursery.Events.HasRoomFor(offered, 0), Is.False);
            Assert.That(nursery.Events.TryChoose(offered, 0), Is.EqualTo(EventChoiceResult.NoRoom));
            Assert.That(offered.IsOpen, Is.True);

            var freed = nursery.Glasshouse.Slots.First(s => s.Tray != null && s.Tray.Species == pothos && s.Tray.Count == 1);
            nursery.Glasshouse.RemovePlants(freed, 1);
            Assert.That(nursery.Events.TryChoose(offered, 0), Is.EqualTo(EventChoiceResult.Done));
            Assert.That(nursery.Glasshouse.Slots.Count(s => s.Tray?.Species == snake), Is.EqualTo(1));
        }

        [Test]
        public void AChoiceWithACost_NeedsTheMoney_AndPaysUnderEvents()
        {
            settings.Money = 10_000;
            var nursery = CreateNursery();
            var offered = nursery.Events.Offer(Boiler());

            Assert.That(nursery.Events.CanAfford(offered, 0), Is.False);
            Assert.That(nursery.Events.TryChoose(offered, 0), Is.EqualTo(EventChoiceResult.NotEnoughMoney));

            nursery.Wallet.Earn(10_000);
            Assert.That(nursery.Events.TryChoose(offered, 0), Is.EqualTo(EventChoiceResult.Done));
            Assert.That(nursery.Wallet.Money, Is.EqualTo(5_000));
            Assert.That(nursery.Glasshouse.Zones[0].HeatingWorks, Is.True, "The repair keeps the heating on.");

            RunDays(7);
            Assert.That(nursery.LastWeek[MoneyReason.Events], Is.EqualTo(-15_000));
        }

        [Test]
        public void AnUnansweredEvent_TimesOut_AndItsMissedEffectsHappen()
        {
            var nursery = CreateNursery();
            var zone = nursery.Glasshouse.Zones[0];
            zone.HeatTarget = 30;
            var ended = new List<ActiveEvent>();
            nursery.Events.Ended += ended.Add;
            var offered = nursery.Events.Offer(Boiler());

            RunDays(3);
            Assert.That(offered.TimeLeft(nursery.Events.Now), Is.EqualTo(4.0 / 7).Within(0.01));

            RunDays(4.1);
            Assert.That(offered.State, Is.EqualTo(ActiveEventState.Missed));
            Assert.That(ended, Is.EqualTo(new[] { offered }));
            Assert.That(zone.HeatingWorks, Is.False);
            Assert.That(zone.GetTemperature(nursery.OutsideTemperature, 0), Is.EqualTo(zone.GetUnheatedTemperature(nursery.OutsideTemperature, 0)));
            Assert.That(nursery.Costs.HeatingPerDay(nursery.OutsideTemperature, 0), Is.Zero, "A broken boiler burns nothing.");

            RunDays(14);
            Assert.That(zone.HeatingWorks, Is.True);
        }

        [Test]
        public void AWarning_ActsOnArrival_AndGoesWhenRead()
        {
            var nursery = CreateNursery();
            var frost = new FakeEvent("frost")
            {
                Mood = EventMood.Bad,
                TimeoutDays = 3,
                ArrivalEffects = new[] { Effect(EventEffectKind.OutsideTemperature, -8, 3) },
            };
            var offered = nursery.Events.Offer(frost);

            Assert.That(offered.IsWarning, Is.True);
            Assert.That(nursery.OutsideTemperature, Is.EqualTo(nursery.Weather.OutsideTemperature - 8).Within(1e-9));
            Assert.That(nursery.Events.Acknowledge(offered), Is.True);
            Assert.That(offered.State, Is.EqualTo(ActiveEventState.Acknowledged));
            Assert.That(nursery.Events.Active, Is.Empty);

            RunDays(3.1);
            Assert.That(nursery.OutsideTemperature, Is.EqualTo(nursery.Weather.OutsideTemperature).Within(1e-9));
        }

        [Test]
        public void TimedEffects_ChangeDryingPlugPricesAndEnergy()
        {
            var nursery = CreateNursery();
            var heatwave = new FakeEvent("heatwave")
            {
                ArrivalEffects = new[]
                {
                    Effect(EventEffectKind.Drying, 2, 7),
                    Effect(EventEffectKind.PlugDiscount, 0.5, 7),
                    Effect(EventEffectKind.EnergyPriceRise, days: 10),
                },
            };
            var fullPrice = nursery.Supplier.TrayStockCost(pothos, PropagationSource.Plug, 10);

            nursery.Events.Offer(heatwave);

            Assert.That(nursery.DryingRate, Is.EqualTo(nursery.Weather.DryingRate * 2).Within(1e-9));
            Assert.That(nursery.Supplier.TrayStockCost(pothos, PropagationSource.Plug, 10), Is.EqualTo(Pricing.RoundToPounds(fullPrice / 2.0)));
            Assert.That(nursery.Energy.PriceRiseWeeksLeft, Is.EqualTo(2), "Ten days is two weeks of price rise.");
            Assert.That(nursery.Effects.DaysLeft(EventEffectKind.Drying), Is.EqualTo(7));

            RunDays(7.1);
            Assert.That(nursery.DryingRate, Is.EqualTo(nursery.Weather.DryingRate).Within(1e-9));
            Assert.That(nursery.Supplier.TrayStockCost(pothos, PropagationSource.Plug, 10), Is.EqualTo(fullPrice));
        }

        [Test]
        public void AFreeMotherPlant_GoesInAnEmptySlot()
        {
            var nursery = CreateNursery();
            var moving = new FakeEvent("moving", new FakeChoice("Take it", 0,
                new EventEffect(EventEffectKind.FreeMotherPlant, species: new ISpeciesDefinition[] { snake })));
            var offered = nursery.Events.Offer(moving);

            Assert.That(nursery.Events.TryChoose(offered, 0), Is.EqualTo(EventChoiceResult.Done));
            Assert.That(nursery.Glasshouse.Slots.Count(s => s.Mother?.Species == snake), Is.EqualTo(1));
        }

        // ---- Director ----

        [Test]
        public void TheDirector_OffersOnMondays_ByChance()
        {
            settings.EventChance = 1;
            var nursery = CreateNursery(OfficeClearance());
            var offered = new List<ActiveEvent>();
            nursery.Events.Offered += offered.Add;

            RunDays(6.5);
            Assert.That(offered, Is.Empty, "Nothing until the next Monday.");

            RunDays(1);
            Assert.That(offered, Has.Count.EqualTo(1));
            Assert.That(nursery.Calendar.Weekday, Is.EqualTo(Weekday.Monday));
        }

        [Test]
        public void TheDirector_SkipsEventsAboveTheTier_OpenOnes_AndOnesCoolingDown()
        {
            settings.EventChance = 1;
            var office = OfficeClearance();
            office.CooldownWeeks = 4;
            var later = new FakeEvent("later") { Tier = 2 };
            var nursery = CreateNursery(office, later);

            RunDays(7.1);
            Assert.That(nursery.Events.Active.Select(a => a.Definition), Is.EqualTo(new[] { office }));
            Assert.That(nursery.Events.CanHappen(later), Is.False, "Tier 2 events wait for tier 2.");
            Assert.That(nursery.Events.CanHappen(office), Is.False, "Already in the stack.");

            nursery.Events.TryChoose(nursery.Events.Active[0], 0);
            Assert.That(nursery.Events.CanHappen(office), Is.False, "Cooling down.");
            RunDays(28);
            Assert.That(nursery.Events.CanHappen(office) || nursery.Events.Active.Any(a => a.Definition == office), Is.True);

            nursery.Tiers.Reach(2);
            Assert.That(nursery.Events.CanHappen(later), Is.True);
        }

        [Test]
        public void TheDirector_FavoursFreePlantsWhenStruggling_AndHardTimesWhenComfortable()
        {
            settings.Struggling = 1_000_000;
            settings.StrugglingWeight = 3;
            settings.ComfortableWeight = 2;
            var office = OfficeClearance();
            var boiler = Boiler();
            var nursery = CreateNursery(office, boiler);

            Assert.That(nursery.Events.IsStruggling, Is.True);
            Assert.That(nursery.Events.WeightOf(office), Is.EqualTo(3));
            Assert.That(nursery.Events.WeightOf(boiler), Is.EqualTo(1));

            settings.Struggling = 0;
            settings.Comfortable = 0;
            Assert.That(nursery.Events.WeightOf(office), Is.EqualTo(1));
            Assert.That(nursery.Events.WeightOf(boiler), Is.EqualTo(2));
        }

        [Test]
        public void TheDirector_IsRepeatableForASeed()
        {
            settings.EventChance = 0.5;
            var events = new IEventDefinition[] { OfficeClearance(), Boiler(), new FakeEvent("frost") { TimeoutDays = 3 } };

            List<string> Run()
            {
                sim = new Simulation();
                var nursery = CreateNursery(events);
                var ids = new List<string>();
                nursery.Events.Offered += a => ids.Add($"{nursery.Calendar.WeekNumber}:{a.Definition.Id}");
                RunDays(Calendar.DaysPerYear);
                return ids;
            }

            var first = Run();
            Assert.That(Run(), Is.EqualTo(first));
            Assert.That(first.Count, Is.GreaterThan(5));
        }

        [Test]
        public void EventsOnlyHappenInTheirSeasons()
        {
            var winterOnly = new FakeEvent("frost") { Seasons = EventSeasons.Winter };
            var nursery = CreateNursery(winterOnly);

            Assert.That(nursery.Calendar.Season, Is.EqualTo(Season.Spring));
            Assert.That(nursery.Events.CanHappen(winterOnly), Is.False);
            RunDays(Calendar.DaysPerSeason * 3 + 1);
            Assert.That(nursery.Calendar.Season, Is.EqualTo(Season.Winter));
            Assert.That(nursery.Events.CanHappen(winterOnly), Is.True);
        }
    }
}
