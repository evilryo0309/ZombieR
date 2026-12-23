namespace ZombieR
{
    /// <summary>What sets one kind of zombie apart from another. Lengths are in metres and times in seconds.</summary>
    public sealed class Breed
    {
        public string Name { get; private set; }
        /// <summary>How many shots in the body it takes. A shot in the head counts for two.</summary>
        public int Health { get; private set; }
        public int Points { get; private set; }
        public float Speed { get; private set; }
        public float Radius { get; private set; }
        public float Height { get; private set; }
        /// <summary>How high the middle of its head is.</summary>
        public float HeadHeight { get; private set; }
        public float HeadRadius { get; private set; }

        public static readonly Breed Walker = new Breed
        {
            Name = "walker", Health = 2, Points = 100, Speed = 1.5f, Radius = 0.38f, Height = 1.6f, HeadHeight = 1.78f, HeadRadius = 0.24f,
        };

        public static readonly Breed Runner = new Breed
        {
            Name = "runner", Health = 1, Points = 150, Speed = 4f, Radius = 0.34f, Height = 1.55f, HeadHeight = 1.74f, HeadRadius = 0.21f,
        };

        public static readonly Breed Brute = new Breed
        {
            Name = "brute", Health = 8, Points = 400, Speed = 1.15f, Radius = 0.62f, Height = 2.05f, HeadHeight = 2.3f, HeadRadius = 0.3f,
        };
    }
}
