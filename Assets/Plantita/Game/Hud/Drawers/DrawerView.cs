using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Plantita.Game.Hud.Drawers
{
    /// <summary>
    /// A left-hand drawer opened by its button: tapping the button again closes it, and while open the button shows a
    /// close chevron instead of its own icon. Tabs along the top switch between its pages.
    /// </summary>
    public sealed class DrawerView
    {
        private const string HiddenClass = "hidden";
        private const string OpenButtonClass = "drawer-button--open";
        private const string TabSelectedClass = "drawer-tab--selected";

        // Visibility rather than display, so a card being dragged out keeps its pointer capture while the drawer is out of the way.
        private const string DraggingClass = "drawer--dragging";

        private readonly GlyphIcon buttonIcon;
        private readonly Glyph closedGlyph;
        private readonly Label title;
        private readonly List<(Button tab, VisualElement page, string name)> tabs = new List<(Button, VisualElement, string)>();

        public DrawerView(VisualElement element, Button button, Label title)
        {
            Element = element;
            Button = button;
            this.title = title;
            buttonIcon = button.Q<GlyphIcon>();
            closedGlyph = buttonIcon.Glyph;
            button.clicked += Toggle;
        }

        public VisualElement Element { get; }
        public Button Button { get; }
        public bool IsOpen { get; private set; }
        public int SelectedTab { get; private set; } = -1;
        public string Title => title.text;

        /// <summary>Raised after the drawer opens, so whatever else is open can close.</summary>
        public event Action<DrawerView> Opened;

        public Glyph ButtonGlyph => buttonIcon.Glyph;

        public void AddTab(Button tab, VisualElement page, string name)
        {
            var index = tabs.Count;
            tabs.Add((tab, page, name));
            tab.clicked += () => SelectTab(index);
            if (index == 0)
                SelectTab(0);
            else
                page.AddToClassList(HiddenClass);
        }

        public Button TabButton(int index) => tabs[index].tab;
        public VisualElement Page(int index) => tabs[index].page;

        public void SelectTab(int index)
        {
            SelectedTab = index;
            for (var i = 0; i < tabs.Count; i++)
            {
                tabs[i].tab.EnableInClassList(TabSelectedClass, i == index);
                tabs[i].page.EnableInClassList(HiddenClass, i != index);
            }
            title.text = tabs[index].name;
        }

        public void Toggle()
        {
            if (IsOpen)
                Close();
            else
                Open();
        }

        public void Open()
        {
            if (IsOpen)
                return;

            IsOpen = true;
            Element.RemoveFromClassList(HiddenClass);
            Element.RemoveFromClassList(DraggingClass);
            Button.AddToClassList(OpenButtonClass);
            buttonIcon.Glyph = Glyph.ChevronLeft;
            Opened?.Invoke(this);
        }

        public void Close()
        {
            IsOpen = false;
            Element.AddToClassList(HiddenClass);
            Element.RemoveFromClassList(DraggingClass);
            Button.RemoveFromClassList(OpenButtonClass);
            buttonIcon.Glyph = closedGlyph;
        }

        /// <summary>Gets the drawer out of the way while something dragged out of it is over the greenhouse.</summary>
        public void HideForDrag() => Element.AddToClassList(DraggingClass);

        public bool IsHiddenForDrag => Element.ClassListContains(DraggingClass);

        /// <summary>True if the element is part of this drawer or its button, so a tap on it shouldn't close the drawer.</summary>
        public bool Owns(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
                if (e == Element || e == Button)
                    return true;
            return false;
        }
    }
}
