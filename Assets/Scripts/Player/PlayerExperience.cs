using UnityEngine;

namespace OniWake
{
    public sealed class PlayerExperience : MonoBehaviour
    {
        [SerializeField, Min(1)] private int firstLevelCost = 30;
        [SerializeField, Min(1)] private int costIncrease = 10;

        public int Level { get; private set; } = 1;
        public int CurrentXp { get; private set; }
        public int RequiredXp => firstLevelCost + (Level - 1) * costIncrease;
        public event System.Action<int> LevelUp;

        public void Gain(int amount)
        {
            if (amount <= 0) return;

            CurrentXp += amount;
            while (CurrentXp >= RequiredXp)
            {
                CurrentXp -= RequiredXp;
                Level++;
                LevelUp?.Invoke(Level);
            }
        }
    }
}
