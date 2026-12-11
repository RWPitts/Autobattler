namespace Autobattler.Run
{
    /// <summary>An earned face card an elite reward or the merchant offers, and the gold it costs (0 at an elite reward). Taking it adds the face to the spare faces (a Gilded one of the class the player picks).</summary>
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
