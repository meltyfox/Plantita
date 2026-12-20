using Plantita.Game.Greenhouse;
using Plantita.Sim.Plants;
using UnityEngine;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.PlantStatus
{
    /// <summary>
    /// The popup that opens beside a tapped tray or mature plant: name and quality, a status line, age and water icons,
    /// light lozenges, a temperature track and the actions. It follows the tray on screen and closes when the slot empties.
    /// </summary>
    public sealed class PlantStatusView
    {
        private const string HiddenClass = "hidden";

        // Visibility rather than display, so the dragged action icon keeps its pointer capture while the popup is out of the way.
        private const string DraggingClass = "plant-status--dragging";
        private const float OpenSeconds = 0.35f;

        // Gap between the tray's screen point and the popup's near edge, in panel units.
        private const float SideGap = 36;

        // Above the compost surface, about where the plants' middles are.
        private static readonly Vector3 AnchorOffset = new Vector3(0, 0.4f, 0);

        private readonly Camera viewCamera;
        private readonly UiPalette palette;
        private readonly Label title;
        private readonly Label statusLine;
        private readonly VisualElement stars;
        private int shownStars = -1;

        public PlantStatusView(VisualElement element, Camera viewCamera, UiPalette palette)
        {
            Element = element;
            this.viewCamera = viewCamera;
            this.palette = palette;
            title = element.Q<Label>("plant-status-title");
            statusLine = element.Q<Label>("plant-status-line");
            stars = element.Q("plant-status-stars");
            Age = element.Q<AgeLeafIcon>("age-icon");
            Water = element.Q<WaterDropIcon>("water-icon");
            Light = element.Q<LightLozenges>("light-lozenges");
            Temperature = element.Q<TemperatureTrack>("temperature-track");

            // Printed in the record card's inks: forest green for a good reading, copper for too much, brick red when dry.
            Water.FillColor = palette.SoftSlateBlue;
            Light.HeartColor = palette.Primary;
            Light.EmptyColor = WithAlpha(palette.Ink, 0.14f);
            Temperature.ColdColor = palette.MutedLavenderGrey;
            Temperature.HotColor = palette.Attention;
            Temperature.TickColor = palette.Ink;
        }

        public VisualElement Element { get; }
        public AgeLeafIcon Age { get; }
        public WaterDropIcon Water { get; }
        public LightLozenges Light { get; }
        public TemperatureTrack Temperature { get; }
        public BenchSlotView Slot { get; private set; }
        public bool IsOpen => Slot != null;
        public string Title => title.text;
        public string StatusLine => statusLine.text;

        public void Open(BenchSlotView slot)
        {
            if (slot == null || slot.Slot.IsEmpty)
            {
                Close();
                return;
            }

            if (slot == Slot)
                return;

            Slot = slot;
            Element.RemoveFromClassList(HiddenClass);
            Refresh();
            ScaleIn.Play(Element, OpenSeconds, Easing.OutBack);
        }

        public void Close()
        {
            Slot = null;
            Element.AddToClassList(HiddenClass);
            Element.RemoveFromClassList(DraggingClass);
        }

        public bool IsHiddenForDrag => Element.ClassListContains(DraggingClass);

        /// <summary>Gets the popup out of the way while one of its actions is dragged over the greenhouse.</summary>
        public void HideForDrag() => Element.AddToClassList(DraggingClass);

        /// <summary>After a drag: the popup springs back beside the slot the action ended on.</summary>
        public void ReopenAfterDrag(BenchSlotView slot)
        {
            Close();
            Open(slot);
        }

        /// <summary>Called every frame while open: readings change with the sim, position with the camera.</summary>
        public void Refresh()
        {
            if (Slot == null)
                return;

            var slot = Slot.Slot;
            if (slot.IsEmpty)
            {
                Close();
                return;
            }

            if (slot.Tray != null)
                ShowTray(slot.Tray);
            else
                ShowMature(slot.Mother);

            var species = slot.Tray?.Species ?? slot.Mother.Species;
            ShowWater(slot.Needs);
            ShowLight(species, slot.Needs.Conditions.Light);
            ShowTemperature(species, slot.Needs.Conditions.Temperature);
            Position();
        }

        /// <summary>Colour for a growth stage: sage while young, glasshouse green once finished, ochre when overgrown.</summary>
        public static Color StageColor(UiPalette palette, GrowthStage stage) => stage switch
        {
            GrowthStage.Finished => palette.Primary,
            GrowthStage.Overgrown => palette.DriedOliveOchre,
            _ => palette.Secondary,
        };

        /// <summary>0 to 1 through rooting, young plants and finished growth; full once ready or overgrown.</summary>
        public static float AgeFill(Tray tray)
        {
            if (tray.Stage == GrowthStage.Overgrown)
                return 1;

            var growingStages = (float)GrowthStage.Overgrown;
            return Mathf.Clamp01(((int)tray.Stage + (float)tray.StageProgress) / growingStages);
        }

        private void ShowTray(Tray tray)
        {
            title.text = $"{tray.Species.DisplayName} ×{tray.Count}";
            statusLine.text = HudText.TrayStatus(tray);
            ShowStars(tray.QualityStars);
            Age.Fill = AgeFill(tray);
            Age.StagesReached = (int)tray.Stage + 1;
            Age.StageColor = StageColor(palette, tray.Stage);
        }

        private void ShowMature(MotherPlant mature)
        {
            title.text = $"{mature.Species.DisplayName} mature plant";
            statusLine.text = mature.HasCuttingsReady ? $"{mature.CuttingsReady} cuttings ready" : "Growing cuttings";
            ShowStars(0);
            Age.Fill = 1;
            Age.StagesReached = (int)GrowthStage.Finished + 1;
            Age.StageColor = StageColor(palette, GrowthStage.Finished);
        }

        private void ShowWater(PlantNeeds needs)
        {
            Water.Fill = (float)needs.WaterReserve;
            Water.OutlineColor = needs.IsDry ? palette.Urgent : palette.SoftSlateBlue;
        }

        private void ShowLight(ISpeciesDefinition species, double light)
        {
            Light.Filled = LightBands.FilledFor(light);
            Light.Preferred = LightBands.PreferredBand(species);
            Light.FillColor = LightBands.Judge(species, light) switch
            {
                LightFit.TooLittle => palette.MutedLavenderGrey,
                LightFit.TooMuch => palette.Attention,
                _ => palette.Primary,
            };
        }

        private void ShowTemperature(ISpeciesDefinition species, double celsius)
        {
            Temperature.Temperature = (float)celsius;
            Temperature.IdealMin = (float)species.Temperature.ComfortMin;
            Temperature.IdealMax = (float)species.Temperature.ComfortMax;
        }

        private void ShowStars(int count)
        {
            if (shownStars == count)
                return;

            shownStars = count;
            stars.style.display = count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            StarRow.Show(stars, count);
        }

        private static Color WithAlpha(Color colour, float alpha) => new Color(colour.r, colour.g, colour.b, alpha);

        private void Position()
        {
            var panel = Element.panel;
            if (panel == null || viewCamera == null)
                return;

            var panelSize = panel.visualTree.layout.size;
            var size = Element.layout.size;
            if (float.IsNaN(size.x) || size.x <= 0)
                return;

            // Through the viewport rather than screen pixels, as the bubbles do, so it holds when the camera renders to a texture.
            var viewport = viewCamera.WorldToViewportPoint(Slot.transform.position + AnchorOffset);
            var anchor = new Vector2(viewport.x * panelSize.x, (1 - viewport.y) * panelSize.y);

            // Beside the tray, so the popup never covers the tray it describes: on the left, unless there's no room there.
            var opensRight = anchor.x - SideGap - size.x < 0;
            var left = opensRight ? anchor.x + SideGap : anchor.x - SideGap - size.x;
            var top = Mathf.Clamp(anchor.y - size.y / 2, 0, Mathf.Max(0, panelSize.y - size.y));

            Element.style.left = Mathf.Max(0, left);
            Element.style.top = top;
            Element.style.transformOrigin = new TransformOrigin(opensRight ? Length.Percent(0) : Length.Percent(100), Length.Percent(50));
        }
    }
}
