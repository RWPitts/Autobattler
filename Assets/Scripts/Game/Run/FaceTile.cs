using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// One die face drawn as a small cream tile (the <c>.carve-face</c> look): a Class face's band and class name, a Gilded
    /// face's band, gold frame and name, or a special face's picture and name.
    /// </summary>
    public sealed class FaceTile
    {
        private readonly VisualElement art;
        private readonly Label name;

        /// <param name="element">The element drawn as the tile: a Button to press, or a plain element to drag.</param>
        public FaceTile(VisualElement element)
        {
            Element = element;
            element.AddToClassList("carve-face");
            element.Add(Part("class-band"));
            art = Part("face-art");
            element.Add(art);
            name = new Label { pickingMode = PickingMode.Ignore };
            name.AddToClassList("carve-face-name");
            element.Add(name);
            element.Add(Part("face-frame"));
        }

        public VisualElement Element { get; }

        /// <summary>Draws a face on the tile.</summary>
        public void Show(DieFace face)
        {
            FaceLook.Show(Element, art, face);
            name.text = FaceText.NameOf(face);
        }

        private static VisualElement Part(string styleClass)
        {
            var part = new VisualElement { pickingMode = PickingMode.Ignore };
            part.AddToClassList(styleClass);
            return part;
        }
    }
}
