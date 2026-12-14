using UnityEngine;
using UnityEngine.UI;

namespace OniWake
{
    public sealed partial class ArenaHud
    {
        private RectTransform choices;
        private bool wide;
        private int shownLevel;

        private void ShowChoices()
        {
            bool landscape = lastSafeArea.width >= lastSafeArea.height * 1.35f;
            int level = waves.Experience.Level - waves.Upgrades.Pending + 1;
            if (choices && wide == landscape && level == shownLevel) return;
            CloseChoices();
            wide = landscape;
            shownLevel = level;
            choices = Box(safeArea, "Kunai Upgrades", 0, 0, 1, 1);
            choices.gameObject.AddComponent<Image>().color = new Color32(6, 11, 25, 220);
            var panel = Box(choices, "Cards", .5f, .5f, .5f, .5f);
            panel.anchoredPosition = new Vector2(0, -35);
            int count = 0;
            foreach (KunaiBranch branch in System.Enum.GetValues(typeof(KunaiBranch)))
                if (waves.Upgrades.Level(branch) < KunaiUpgrades.MaxLevel) count++;

            float height = wide ? 348 : 88 + count * 136;
            panel.sizeDelta = new Vector2(wide ? 840 : 556, height);
            var title = Box(panel, "Title", 0, 1, 1, 1);
            title.sizeDelta = new Vector2(0, 76);
            title.anchoredPosition = new Vector2(0, -38);
            Label(title, $"NÍVEL {level}", 21, Gold, .57f, 1);
            Label(title, "Escolha uma melhoria", 32, Color.white, 0, .6f);

            int index = 0;
            foreach (KunaiBranch branch in System.Enum.GetValues(typeof(KunaiBranch)))
            {
                int current = waves.Upgrades.Level(branch);
                if (current >= KunaiUpgrades.MaxLevel) continue;
                var slot = Box(panel, branch.ToString(), .5f, 1, .5f, 1);
                slot.sizeDelta = wide ? new Vector2(264, 252) : new Vector2(556, 122);
                slot.anchoredPosition = wide
                    ? new Vector2((index - (count - 1) * .5f) * 280, -215)
                    : new Vector2(0, -149 - index * 136);
                AddChoice(slot, branch, current);
                index++;
            }
        }

        private void AddChoice(RectTransform slot, KunaiBranch branch, int current)
        {
            int next = current + 1;
            string name, effect;
            Color accent;
            switch (branch)
            {
                case KunaiBranch.Triple:
                    name = "Kunai Tripla";
                    accent = Gold;
                    int damage = KunaiUpgrades.ProjectileDamage(player.GetComponent<KunaiLauncher>().BaseDamage, next);
                    effect = $"3 kunais em leque, com {damage} de dano cada.";
                    break;
                case KunaiBranch.Pierce:
                    name = "Kunai Perfurante";
                    accent = Coral;
                    effect = $"Cada kunai atinge até {next + 1} onis em linha.";
                    break;
                default:
                    name = "Kunai Relâmpago";
                    accent = new Color32(94, 225, 238, 255);
                    string targets = next == 1 ? "1 oni próximo" : $"até {next} onis próximos";
                    effect = $"Raio causa {KunaiLauncher.LightningDamage} de dano em {targets}.";
                    break;
            }
            var image = slot.gameObject.AddComponent<Image>();
            image.color = new Color32(42, 52, 78, 255);
            var button = slot.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                if (!slot.gameObject.activeInHierarchy) return;
                CloseChoices();
                waves.Choose(branch);
            });
            Box(slot, "Accent", 0, .96f, 1, 1).gameObject.AddComponent<Image>().color = accent;
            Label(slot, name, 25, accent, wide ? .64f : .58f, .94f);
            Label(slot, $"Nv. {current}  →  Nv. {next}", 20, Color.white, wide ? .48f : .34f, wide ? .65f : .61f);
            var text = Label(slot, effect, 20, Color.white, .04f, wide ? .46f : .36f);
            text.rectTransform.sizeDelta = new Vector2(-24, 0);
        }

        private void CloseChoices()
        {
            if (!choices) return;
            choices.gameObject.SetActive(false);
            Destroy(choices.gameObject);
            choices = null;
        }
    }
}
