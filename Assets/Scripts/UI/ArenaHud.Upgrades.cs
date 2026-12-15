using UnityEngine;
using UnityEngine.UI;

namespace OniWake
{
    public sealed partial class ArenaHud
    {
        private RectTransform choices;
        private int shownChest;
        private Sprite chestSprite;

        private void ShowChoices()
        {
            int chest = waves.RewardsEarned - waves.Upgrades.Pending + 1;
            if (choices && chest == shownChest) return;
            CloseChoices();
            shownChest = chest;
            choices = Box(safeArea, "Kunai Upgrades", 0, 0, 1, 1);
            choices.gameObject.AddComponent<Image>().color = new Color32(6, 11, 25, 220);
            var panel = Box(choices, "Cards", .5f, .5f, .5f, .5f);
            panel.anchoredPosition = new Vector2(0, -35);
            var options = waves.Upgrades.DrawChoices();
            panel.sizeDelta = new Vector2(556, 88 + options.Length * 136);
            var icon = Box(panel, "Blue Chest", .5f, 1, .5f, 1);
            icon.sizeDelta = new Vector2(120, 90);
            icon.anchoredPosition = new Vector2(0, 57);
            if (!chestSprite) chestSprite = CreateChest();
            icon.gameObject.AddComponent<Image>().sprite = chestSprite;
            var title = Box(panel, "Title", 0, 1, 1, 1);
            title.sizeDelta = new Vector2(0, 76);
            title.anchoredPosition = new Vector2(0, -38);
            Label(title, $"BAÚ AZUL  {chest}/{waves.RewardCount}", 21, new Color32(112, 213, 255, 255), .57f, 1);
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
            switch (branch)
            {
                case KunaiBranch.Triple:
                    name = "Kunai Tripla";
                    accent = Gold;
                    int damage = KunaiUpgrades.ProjectileDamage(player.GetComponent<KunaiLauncher>().BaseDamage, next)
                        + KunaiUpgrades.Bonus(waves.Upgrades.Pierce);
                    effect = $"3 kunais em leque, com {damage} de dano cada.";
                    break;
                case KunaiBranch.Pierce:
                    name = "Kunai Perfurante";
                    accent = Coral;
                    effect = $"Cada kunai atinge até {next + 1} partes em linha.";
                    break;
                default:
                    name = "Kunai Relâmpago";
                    accent = new Color32(94, 225, 238, 255);
                    string jumps = next == 1 ? "1 salto" : $"até {next} saltos";
                    int power = KunaiLauncher.LightningDamage + KunaiUpgrades.Bonus(next);
                    effect = $"Raio com {jumps} e {power} de dano por alvo.";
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

        // Pixel-art reward icon, shared by the chests in this run.
        private static Sprite CreateChest()
        {
            string[] rows = {
                ".........#######........",
                "....#####GGGGGGG####....",
                "..##GGGGGYYYYYYYGGGG##..",
                ".#GYG#CCWWWWWWWWCC#GYG#.",
                ".#GYG#BBBBBBBBBBBB#GYG#.",
                "#GYG#BBBLLLLLLLLBBB#GYG#",
                "#GYG#LLLLLLLLLLLLLL#GYG#",
                "#GGG#####GGGGGG#####GGG#",
                "#YYYYYYYGYWWWWYGYYYYYYY#",
                "#GGGGGGGGY####YGGGGGGGG#",
                ".#GYG#CCGY#DD#YGCC#GYG#.",
                ".#GYG#BBGYG##GYGBB#GYG#.",
                ".#GYG#BBBYYYYYYBBB#GYG#.",
                ".#GYG#LLL######LLL#GYG#.",
                ".#GYG#DDLLLLLLLLDD#GYG#.",
                ".#GGGGGGGGGGGGGGGGGGGG#.",
                "..####################..",
                "...###............###..."
            };
            var texture = new Texture2D(24, 18, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                texture.SetPixel(x, 17-y, rows[y][x] switch
                {
                    '#' => new Color32(20, 13, 41, 255),
                    'G' => new Color32(217, 118, 35, 255),
                    'Y' => new Color32(255, 217, 84, 255),
                    'C' => new Color32(100, 226, 255, 255),
                    'B' => new Color32(31, 150, 255, 255),
                    'L' => new Color32(36, 80, 211, 255),
                    'D' => new Color32(25, 43, 123, 255),
                    'W' => Color.white,
                    _ => Color.clear
                });
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, 24, 18), Vector2.one * .5f);
        }

        private void OnDestroy()
        {
            if (!chestSprite) return;
            Destroy(chestSprite.texture);
            Destroy(chestSprite);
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
