using UnityEngine;
using UnityEngine.UI;

namespace OniWake
{
    public sealed partial class ArenaHud
    {
        private RectTransform choices;
        private int shownOffer;

        private void ShowChoices()
        {
            int offer = waves.RewardsEarned - waves.Upgrades.Pending + 1;
            if (choices && offer == shownOffer) return;
            CloseChoices();
            shownOffer = offer;
            choices = Box(safeArea, "Kunai Upgrades", 0, 0, 1, 1);
            choices.gameObject.AddComponent<Image>().color = new Color32(6, 11, 25, 220);
            var panel = Box(choices, "Cards", .5f, .5f, .5f, .5f);
            panel.anchoredPosition = Vector2.zero;
            var options = waves.Upgrades.DrawChoices();
            panel.sizeDelta = new Vector2(556, 88 + options.Length * 136);
            var title = Box(panel, "Title", 0, 1, 1, 1);
            title.sizeDelta = new Vector2(0, 76);
            title.anchoredPosition = new Vector2(0, -38);
            Label(title, $"MELHORIA  {offer}/{waves.RewardCount}", 21, new Color32(112, 213, 255, 255), .57f, 1);
            Label(title, "Escolha uma melhoria", 32, Color.white, 0, .6f);

            int index = 0;
            foreach (var branch in options)
            {
                int current = waves.Upgrades.Level(branch);
                var slot = Box(panel, branch.ToString(), .5f, 1, .5f, 1);
                slot.sizeDelta = new Vector2(556, 122);
                slot.anchoredPosition = new Vector2(0, -149 - index * 136);
                AddChoice(slot, branch, current);
                index++;
            }
        }

        private void AddChoice(RectTransform slot, KunaiBranch branch, int current)
        {
            int next = current + 1;
            string name, effect;
            Color accent;
            var launcher = player.GetComponent<KunaiLauncher>();
            var upgrades = waves.Upgrades;
            int damage = KunaiUpgrades.ProjectileDamage(launcher.BaseDamage,
                branch == KunaiBranch.Triple ? next : upgrades.Triple,
                branch == KunaiBranch.Giant ? next : upgrades.Giant,
                branch == KunaiBranch.Volley ? next : upgrades.Volley);
            switch (branch)
            {
                case KunaiBranch.Triple:
                    name = "Kunai Tripla";
                    accent = Gold;
                    effect = $"Leque de 3 direções. Dano por kunai: {damage}.";
                    break;
                case KunaiBranch.Pierce:
                    name = "Kunai Perfurante";
                    accent = Coral;
                    effect = $"Atravessa {next} e segue até o próximo alvo.";
                    break;
                case KunaiBranch.Speed:
                    name = "Velocidade da Kunai";
                    accent = new Color32(132, 227, 168, 255);
                    effect = $"Velocidade: {KunaiUpgrades.Velocity(launcher.BaseSpeed, next):0.##} unidades/s.";
                    break;
                case KunaiBranch.Giant:
                    name = "Kunai Gigante";
                    accent = new Color32(240, 163, 255, 255);
                    effect = $"Tamanho: {KunaiUpgrades.Size(next):0.##}×. Dano por kunai: {damage}.";
                    break;
                case KunaiBranch.Scatter:
                    name = "Kunai Dispersora";
                    accent = new Color32(173, 169, 255, 255);
                    effect = $"Saltos para novos fragmentos: {next}.";
                    break;
                case KunaiBranch.Volley:
                    name = "Rajada de Adagas";
                    accent = new Color32(255, 163, 87, 255);
                    effect = $"{next + 1} paralelas por direção. Dano por kunai: {damage}.";
                    break;
                default:
                    name = "Kunai Relâmpago";
                    accent = new Color32(94, 225, 238, 255);
                    effect = $"Saltos do raio: {next}. Dano por alvo: {KunaiLauncher.LightningDamage}.";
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
            Label(slot, name, 25, accent, .58f, .94f);
            Label(slot, $"Nv. {current}  →  Nv. {next}", 20, Color.white, .34f, .61f);
            var text = Label(slot, effect, 20, Color.white, .04f, .36f);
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
