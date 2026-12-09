namespace WellPerks.Models
{
    public static class LevelHelper
    {
        // Change these numbers to make levels easier or harder
        private static readonly (string Name, int Min)[] Levels =
        {
            ("Starter", 500),
            ("Mover", 2000),
            ("Athlete", 10000),
            ("Champion", 50000)
        };

        public static (string Name, int Percent, int? PointsToNext, string? NextName) Get(int lifetimePoints)
        {
            int index = 0;
            for (int i = 0; i < Levels.Length; i++)
                if (lifetimePoints >= Levels[i].Min) index = i;

            if (index == Levels.Length - 1)
                return (Levels[index].Name, 100, null, null);

            var current = Levels[index];
            var next = Levels[index + 1];
            int percent = (lifetimePoints - current.Min) * 100 / (next.Min - current.Min);
            return (current.Name, percent, next.Min - lifetimePoints, next.Name);
        }
    }
}