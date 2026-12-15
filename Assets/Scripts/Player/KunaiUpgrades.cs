using UnityEngine;

namespace OniWake
{
    public enum KunaiBranch { Triple, Pierce, Lightning, Speed, Giant, Scatter, Volley }

    public sealed class KunaiUpgrades
    {
        public const int MaxLevel = 3;
        private readonly int[] levels = new int[System.Enum.GetValues(typeof(KunaiBranch)).Length];
        public int Pending { get; private set; }
        public int Level(KunaiBranch branch) => levels[(int)branch];
        public int Triple => Level(KunaiBranch.Triple);
        public int Pierce => Level(KunaiBranch.Pierce);
        public int Lightning => Level(KunaiBranch.Lightning);

        public int Scatter => Level(KunaiBranch.Scatter);
        public int Volley => Level(KunaiBranch.Volley);
        public int Giant => Level(KunaiBranch.Giant);
        public int Speed => Level(KunaiBranch.Speed);

        public void QueueReward() => Pending++;

        public static float Size(int giant) => 1f + giant * .25f;
        public static float Velocity(float speed, int level) => speed * (1f + .25f * level);

        public KunaiBranch[] DrawChoices()
        {
            var pool = new System.Collections.Generic.List<KunaiBranch>();
            foreach (KunaiBranch branch in System.Enum.GetValues(typeof(KunaiBranch)))
                if (Level(branch) < MaxLevel) pool.Add(branch);

            int count = Mathf.Min(3, pool.Count);
            var result = new KunaiBranch[count];
            for (int i = 0; i < count; i++)
            {
                int pick = Random.Range(0, pool.Count);
                result[i] = pool[pick];
                pool.RemoveAt(pick);
            }
            return result;
        }

        public bool Choose(KunaiBranch branch)
        {
            if (Pending == 0 || Level(branch) >= MaxLevel) return false;
            levels[(int)branch]++;
            Pending--;
            return true;
        }

        public static int ProjectileDamage(int damage, int triple, int giant, int volley)
        {
            // Share damage across parallel lanes, then apply level bonuses so
            // rounding cannot erase a Giant or Triple level.
            float fan = triple == 0 ? 1f : .5f;
            int shared = Mathf.RoundToInt(damage * fan / (1f + .55f * volley));
            return Mathf.Max(1, shared) + giant + Mathf.Max(0, triple - 1);
        }
    }
}
