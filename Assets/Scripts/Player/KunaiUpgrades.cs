using UnityEngine;

namespace OniWake
{
    public enum KunaiBranch { Triple, Pierce, Lightning }

    public sealed class KunaiUpgrades
    {
        public const int MaxLevel = 3;
        private readonly int[] levels = new int[3];
        public int Pending { get; private set; }
        public int Level(KunaiBranch branch) => levels[(int)branch];
        public int Triple => Level(KunaiBranch.Triple);
        public int Pierce => Level(KunaiBranch.Pierce);
        public int Lightning => Level(KunaiBranch.Lightning);

        public void QueueLevel(int level)
        {
            int available = MaxLevel * levels.Length - Triple - Pierce - Lightning;
            if (Pending < available) Pending++;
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
