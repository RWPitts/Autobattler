namespace Autobattler.Run
{
    /// <summary>A special face card an elite reward or the merchant offers, and the gold it costs (0 at an elite reward). Taking it opens a face placement.</summary>
    public sealed class FaceOffer
    {
        internal FaceOffer(FaceKind kind, int price)
        {
            Kind = kind;
            Price = price;
        }

        public FaceKind Kind { get; }

        public int Price { get; }
    }
}
