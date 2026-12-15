using UnityEngine;

namespace OniWake
{
    public enum KunaiBranch { Triple, Pierce, Lightning }

    public sealed class KunaiUpgrades
    {
        public const int MaxLevel = 3;
        public const int TargetLimit = 3;
        private readonly int[] levels = new int[3];
        public int Pending { get; private set; }
        public int Level(KunaiBranch branch) => levels[(int)branch];
        public int Triple => Level(KunaiBranch.Triple);
        public int Pierce => Level(KunaiBranch.Pierce);
        public int Lightning => Level(KunaiBranch.Lightning);

        public void QueueReward() => Pending++;

        public static int Bonus(int level) => Mathf.Max(0, level - TargetLimit);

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

        public static int ProjectileDamage(int damage, int triple) =>
            triple == 0 ? damage : Mathf.Max(1, Mathf.RoundToInt(damage * (0.4f + triple * 0.1f)));
    }
}
