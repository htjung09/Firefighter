using System;
using UnityEngine;

namespace Firefighter
{
    internal sealed class WorldButton : MonoBehaviour
    {
        private WorldWidgets widgets;
        private GameObject plate;
        private WorldText label;
        private Action pressed;

        public void Initialize(WorldWidgets factory, GameObject surface, WorldText text, Action action)
        {
            widgets = factory;
            plate = surface;
            label = text;
            pressed = action;
        }

        public void Highlight(bool hover) => widgets.SetColor(plate, hover ? WorldWidgets.Border : WorldWidgets.Card);
        public void SetLabel(string text) => label.Set(text);
        public void Press() => pressed?.Invoke();
    }
}
