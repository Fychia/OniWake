using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OniWake
{
    // Read health after attacks and contact damage have both resolved.
    [DefaultExecutionOrder(100)]
    public sealed partial class ArenaHud : MonoBehaviour
    {
        [SerializeField] private PlayerHealth player = null;
        [SerializeField] private ArenaWaves waves = null;
        private Text progressLabel;
        private int displayedKills = -1;
        private Text xpLabel;
        private RectTransform xpFill;
        private int displayedLevel;
        private int displayedXp;
        private int displayedCost;

        private static readonly Color Gold = new Color32(255, 193, 87, 255);
        private static readonly Color Coral = new Color32(255, 108, 105, 255);
        private static readonly Color Ink = new Color32(21, 23, 39, 245);
        private RectTransform safeArea;
        private CanvasScaler scaler;
        private bool finished;
        private Font font;
        private HealthBar playerBar;
        private HealthBar enemyBar;
        private HealthBar bossBar;
        private Text[] partLabels;
        private int[] shownHealth;
        private Rect lastSafeArea;
        private Vector2 screenSize;

        private void Start()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvas = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule))
                .transform.SetParent(transform, false);
            safeArea = Box(canvas.transform, "Safe Area", 0, 0, 1, 1);
            FitScreen();
            playerBar = new HealthBar(this, "Jogador", Gold, false);
            enemyBar = new HealthBar(this, "Onis", Coral, true);
            var progress = Box(safeArea, "Progress", .5f, 1, .5f, 1);
            progress.sizeDelta = new Vector2(164, 60);
            progress.anchoredPosition = new Vector2(0, -52);
            progress.gameObject.AddComponent<Image>().color = Ink;
            progressLabel = Label(progress, "", 20, Gold, .55f, 1);
            progressLabel.resizeTextForBestFit = true;
            progressLabel.resizeTextMaxSize = 20;
            xpLabel = Label(progress, "", 17, Color.white, .17f, .59f);
            xpLabel.resizeTextForBestFit = true;
            xpLabel.resizeTextMinSize = 11;
            xpLabel.resizeTextMaxSize = 17;
            var track = Box(progress, "XP", .05f, .06f, .95f, .16f);
            track.gameObject.AddComponent<Image>().color = new Color32(64, 67, 85, 255);
            xpFill = Box(track, "Fill", 0, 0, 1, 1);
            xpFill.gameObject.AddComponent<Image>().color = new Color32(96, 224, 213, 255);
        }

        public static float HeaderHeight(Rect area) =>
            84f * Mathf.Min(area.width, area.height) / 640f;

        private void FitScreen()
        {
            Rect area = Screen.safeArea;
            Vector2 size = new Vector2(Screen.width, Screen.height);
            if (area.width <= 0 || area.height <= 0 || (area == lastSafeArea && size == screenSize))
                return;

            screenSize = size;
            lastSafeArea = area;
            // Scale the HUD against usable space, excluding cutouts and system bars.
            scaler.scaleFactor = Mathf.Min(area.width, area.height) / 640f;
            safeArea.anchorMin = area.min / size;
            safeArea.anchorMax = area.max / size;
        }

        private void LateUpdate()
        {
            FitScreen();
            if (finished)
                return;

            playerBar.Show(player.CurrentHealth, player.MaxHealth);
            ShowExperience(waves.Experience);
            if (displayedKills != waves.Defeated)
            {
                displayedKills = waves.Defeated;
                progressLabel.text = $"Abates {displayedKills}/{waves.Total}";
            }
            if (waves.Health > 0)
                enemyBar.Show(waves.Health, waves.MaxHealth);
            else
                enemyBar.Hide();

            if (waves.Boss != null)
            {
                var boss = waves.Boss;
                bossBar ??= new HealthBar(this, "Chefe", new Color32(203, 133, 255, 255), true);
                bossBar.Show(boss.CurrentHealth, boss.MaxHealth, boss.Charging);
                ShowParts(boss.Parts);
            }

            if (waves.Choosing)
            {
                ShowChoices();
                return;
            }
            if (player.CurrentHealth <= 0 || waves.Won)
                Finish(player.CurrentHealth > 0);
        }

        private void ShowParts(EnemyHealth[] parts)
        {
            if (partLabels == null)
            {
                partLabels = new Text[parts.Length];
                shownHealth = new int[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                {
                    var label = Label(safeArea, "", 25, i == 0 ? Gold : Color.white, 0, 0);
                    label.name = $"HP {parts[i].name}";
                    var outline = label.gameObject.AddComponent<Outline>();
                    outline.effectColor = new Color32(24, 8, 33, 255);
                    outline.effectDistance = new Vector2(2, -2);
                    partLabels[i] = label;
                }
            }

            // The playable field excludes the header. Keep text upright as the body turns.
            Rect field = waves.Field;
            float height = waves.PlayArea.height / lastSafeArea.height;
            for (int i = 0; i < parts.Length; i++)
            {
                var label = partLabels[i];
                int hp = parts[i].CurrentHealth;
                if (hp <= 0)
                {
                    if (label.gameObject.activeSelf) label.gameObject.SetActive(false);
                    continue;
                }
                if (shownHealth[i] != hp)
                {
                    label.text = hp.ToString();
                    shownHealth[i] = hp;
                }
                Vector2 anchor = Rect.PointToNormalized(field, parts[i].transform.position);
                anchor.y *= height;
                var rect = label.rectTransform;
                rect.anchorMin = rect.anchorMax = anchor;
                rect.sizeDelta = new Vector2(110, 36);
                rect.anchoredPosition = i == 0 ? Vector2.down * 25f : Vector2.zero;
            }
        }

        private void ShowExperience(PlayerExperience experience)
        {
            if (displayedLevel == experience.Level && displayedXp == experience.CurrentXp &&
                displayedCost == experience.RequiredXp) return;

            displayedLevel = experience.Level;
            displayedXp = experience.CurrentXp;
            displayedCost = experience.RequiredXp;
            xpLabel.text = $"Nv. {displayedLevel}  XP {displayedXp}/{displayedCost}";
            xpFill.anchorMax = new Vector2((float)displayedXp / displayedCost, 1);
        }

        private void Finish(bool won)
        {
            waves.Boss?.Finish();
            player.GetComponent<PlayerAttack>().enabled = false;
            player.GetComponent<KunaiLauncher>().enabled = false;
            foreach (var enemy in waves.Enemies)
            {
                enemy.GetComponent<EnemyChase>().enabled = false;
                enemy.GetComponent<EnemyContactDamage>().enabled = false;
            }

            var overlay = Box(safeArea, "Result", 0, 0, 1, 1);
            overlay.SetAsFirstSibling();
            overlay.gameObject.AddComponent<Image>().color = new Color32(9, 11, 23, 190);
            var panel = Box(overlay, "Panel", .5f, .5f, .5f, .5f);
            panel.sizeDelta = new Vector2(436, 216);
            panel.gameObject.AddComponent<Image>().color = Ink;
            Label(panel, won ? "Vitória!" : "Derrota", 42, won ? Gold : Coral, .51f, .96f);

            var button = Box(panel, "Replay", .13f, .13f, .87f, .44f);
            var image = button.gameObject.AddComponent<Image>();
            image.color = Gold;
            var replay = button.gameObject.AddComponent<Button>();
            replay.targetGraphic = image;
            replay.transition = Selectable.Transition.None;
            Label(button, "Jogar novamente", 25, Ink, 0, 1);
            replay.onClick.AddListener(() =>
            {
                replay.interactable = false;
                SceneManager.LoadScene(gameObject.scene.buildIndex);
            });
            finished = true;
        }

        private static RectTransform Box(Transform parent, string name,
            float left, float bottom, float right, float top)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        private Text Label(Transform parent, string value, int size, Color color, float bottom, float top)
        {
            var label = Box(parent, "Label", 0, bottom, 1, top).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.text = value;
            label.raycastTarget = false;
            return label;
        }

        private sealed class HealthBar
        {
            private readonly RectTransform panel;
            private readonly RectTransform fill;
            private readonly Text label;
            private readonly string title;
            private int previous = -1;
            private int maximum;
            private bool warning;

            public HealthBar(ArenaHud hud, string name, Color color, bool right)
            {
                title = name;
                float edge = right ? 1 : 0;
                panel = Box(hud.safeArea, name, edge, 1, edge, 1);
                panel.pivot = new Vector2(edge, 1);
                panel.sizeDelta = new Vector2(214, 60);
                panel.anchoredPosition = new Vector2(right ? -16 : 16, -22);
                panel.gameObject.AddComponent<Image>().color = Ink;
                label = hud.Label(panel, "", 21, Color.white, .24f, 1);
                label.resizeTextForBestFit = true;
                label.resizeTextMaxSize = 21;
                var track = Box(panel, "Track", .05f, .14f, .95f, .26f);
                track.gameObject.AddComponent<Image>().color = new Color32(64, 67, 85, 255);
                fill = Box(track, "Fill", 0, 0, 1, 1);
                fill.gameObject.AddComponent<Image>().color = color;
            }

            public void Show(int current, int max, bool charging = false)
            {
                if (!panel.gameObject.activeSelf)
                    panel.gameObject.SetActive(true);
                if (current == previous && max == maximum && warning == charging)
                    return;
                previous = current;
                maximum = max;
                warning = charging;
                label.color = warning ? Gold : Color.white;
                label.text = $"{(warning ? "RAIO!" : title)}   {current} / {max}";
                fill.anchorMax = new Vector2((float)current / max, 1);
            }

            public void Hide() => panel.gameObject.SetActive(false);
        }
    }
}
