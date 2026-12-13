using LuHanh.Core;
using LuHanh.Level;
using LuHanh.Player;
using LuHanh.Upgrades;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LuHanh.UI
{
    /// <summary>
    /// Bang nang cap o tho ren (dung bang code). Mo tu <see cref="BlacksmithNpc"/> (onAccepted -> <see cref="Open"/>),
    /// dong thi goi <see cref="BlacksmithNpc.EndTalk"/>. Game dung trong luc mo (<see cref="HitStop.Hold"/>), UI dem
    /// thoi gian thuc. Len/xuong chon, E / Space / J / Enter mua (cung bo phim xac nhan voi ChoiceDialog), Esc dong.
    /// Danh sach lay tu UpgradeCatalog cua UpgradeSystem.
    /// </summary>
    public class UpgradeShopUI : MonoBehaviour
    {
        [SerializeField] BlacksmithNpc npc;
        [SerializeField] Font font;
        [SerializeField] string title = "Upgrades";

        [Header("Mau")]
        [SerializeField] Color dimColor = new(0f, 0f, 0f, 0.6f);
        [SerializeField] Color panelColor = new(0.047f, 0.039f, 0.078f, 0.95f);   // #0C0A14
        [SerializeField] Color borderColor = new(0.95f, 0.96f, 0.97f, 0.85f);     // #F2F4F8
        [SerializeField] Color textColor = new(0.95f, 0.96f, 0.97f);
        [SerializeField] Color mutedColor = new(0.55f, 0.55f, 0.62f);
        [SerializeField] Color accentColor = new(0.72f, 1f, 0.94f);               // #B8FFF0 (co loi)
        [SerializeField] Color warnColor = new(0.92f, 0.4f, 0.28f);               // #EA6547
        [Tooltip("Bo cuc cua hang kieu Hollow Knight (do tu video): bang den nua phai man hinh, khung vien manh, " +
                 "dong dang chon co duong ke tren/duoi, don sac trang nga. Bat thi bo qua mau ben tren.")]
        [SerializeField] bool hollowKnightStyle = true;

        UpgradeDefinition[] items;
        GameObject root;
        Text[] rowTexts;
        Text detailName, detailDesc, detailLevel, detailNow, detailNext, detailCost, shardsText, messageText;
        Image detailIcon;
        int selected;
        bool open, waitRelease;
        float lastMoveSign, messageTimer, punchTimer;
        InputAction move, closeAction;
        InputAction[] buys = new InputAction[0];

        public bool IsOpen => open;
        static int openCount;
        public static bool AnyOpen => openCount > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOpenCount() => openCount = 0;

        void Start()
        {
            var sys = FindAnyObjectByType<UpgradeSystem>();
            items = sys && sys.Catalog ? sys.Catalog.upgrades : null;
            if (!npc) npc = GetComponent<BlacksmithNpc>();
            var p = GameObject.FindWithTag("Player");
            var input = p ? p.GetComponent<PlayerInput>() : null;
            if (input)
            {
                move = input.actions.FindAction("Move");
                buys = new[]
                {
                    input.actions.FindAction("Interact"), input.actions.FindAction("Jump"),
                    input.actions.FindAction("Attack"), input.actions.FindAction("UI/Submit")
                };
                closeAction = input.actions.FindAction("UI/Cancel");
            }
            Build();
        }

        void OnDisable()
        {
            if (open) Close();
        }

        /// <summary>Mo bang (goi tu BlacksmithNpc.onAccepted).</summary>
        public void Open()
        {
            if (open) return;
            if (items == null || items.Length == 0)
            {
                Debug.LogWarning("UpgradeShopUI: khong co nang cap (thieu UpgradeSystem / UpgradeCatalog).", this);
                if (npc) npc.EndTalk();
                return;
            }
            open = true;
            openCount++;
            selected = 0;
            waitRelease = true;   // phim vua bam o khung thoai: doi nha ra
            lastMoveSign = 0f;
            messageTimer = 0f;
            // Esc / Enter thuoc map UI: map Player dang bat khong tu bat cac action nay.
            closeAction?.Enable();
            foreach (var a in buys) if (a != null && !a.enabled) a.Enable();
            root.SetActive(true);
            HitStop.Hold();
            Refresh();
        }

        void Close()
        {
            if (!open) return;
            open = false;
            openCount--;
            root.SetActive(false);
            HitStop.Unhold();
            if (npc) npc.EndTalk();
        }

        void Update()
        {
            if (!open) return;
            float dt = Time.unscaledDeltaTime;
            if (messageTimer > 0f) { messageTimer -= dt; if (messageTimer <= 0f) messageText.text = ""; }
            if (punchTimer > 0f)
            {
                punchTimer -= dt;
                float k = Mathf.Max(0f, punchTimer) / 0.18f;
                rowTexts[selected].transform.localScale = Vector3.one * (1f + 0.12f * k);
            }

            bool held = IsHeld(closeAction);
            foreach (var a in buys) if (IsHeld(a)) held = true;
            if (waitRelease) { if (!held) waitRelease = false; else return; }

            if (Pressed(closeAction)) { Close(); return; }

            float y = move != null ? move.ReadValue<Vector2>().y : 0f;
            float sign = Mathf.Abs(y) > 0.5f ? Mathf.Sign(y) : 0f;
            if (sign != 0f && sign != lastMoveSign)
            {
                rowTexts[selected].transform.localScale = Vector3.one;
                selected = (selected - (int)sign + items.Length) % items.Length; // len = giam chi so
                Refresh();
            }
            lastMoveSign = sign;

            foreach (var a in buys) if (Pressed(a)) { TryBuy(); break; }
        }

        static bool Pressed(InputAction a) => a != null && a.WasPressedThisFrame();
        static bool IsHeld(InputAction a) => a != null && a.IsPressed();

        void TryBuy()
        {
            var def = items[selected];
            var r = PlayerUpgrades.TryBuy(def);
            switch (r)
            {
                case PlayerUpgrades.BuyResult.Ok:
                    Sfx.Play(SfxId.UpgradeBuy);
                    ShowMessage(def.displayName + " upgraded!", accentColor);
                    punchTimer = 0.18f;
                    break;
                case PlayerUpgrades.BuyResult.NotEnoughShards:
                    Sfx.Play(SfxId.UpgradeDenied);
                    ShowMessage("Not enough Shards", warnColor);
                    break;
                case PlayerUpgrades.BuyResult.Maxed:
                    Sfx.Play(SfxId.UpgradeDenied);
                    ShowMessage("Already at max level", mutedColor);
                    break;
            }
            Refresh();
        }

        void ShowMessage(string text, Color color)
        {
            messageText.text = text;
            messageText.color = color;
            messageTimer = 1.6f;
        }

        void Refresh()
        {
            for (int i = 0; i < rowTexts.Length; i++)
            {
                var row = rowTexts[i];
                bool has = i < items.Length && items[i];
                row.gameObject.SetActive(has);
                if (!has) continue;
                var def = items[i];
                int lv = PlayerUpgrades.Level(def);
                row.text = hollowKnightStyle ? def.displayName + "   " + Pips(lv, def.MaxLevel)
                                             : (i == selected ? "> " : "   ") + def.displayName + "   " + Pips(lv, def.MaxLevel);
                row.color = i == selected ? (hollowKnightStyle ? textColor : accentColor) : (hollowKnightStyle ? mutedColor : textColor);
            }

            if (hollowKnightStyle && selRuleTop)
            {
                // Duong ke tren/duoi dong dang chon (cho shop_select_rule trong PROMPT_VE_UI.md).
                var y = rowTexts[selected].rectTransform.anchoredPosition.y;
                selRuleTop.rectTransform.anchoredPosition = new Vector2(RowX, y + 30f);
                selRuleBottom.rectTransform.anchoredPosition = new Vector2(RowX, y - 30f);
            }

            var d = items[selected];
            int level = PlayerUpgrades.Level(d);
            bool maxed = PlayerUpgrades.IsMaxed(d);
            int cost = PlayerUpgrades.NextCost(d);
            detailName.text = d.displayName;
            detailDesc.text = d.description;
            detailLevel.text = "Level " + level + " / " + d.MaxLevel;
            detailNow.text = "Now:  " + EffectText(d, level);
            detailNext.text = maxed ? "Next:  -" : "Next:  " + EffectText(d, level + 1);
            if (maxed) { detailCost.text = "MAX"; detailCost.color = mutedColor; }
            else
            {
                detailCost.text = "Cost:  " + cost + " Shards";
                detailCost.color = ShardWallet.Count >= cost ? (hollowKnightStyle ? textColor : accentColor) : warnColor;
            }
            shardsText.text = "Shards:  " + ShardWallet.Count;
            detailIcon.enabled = d.icon;
            detailIcon.sprite = d.icon;
        }

        static string Pips(int level, int max)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < max; i++) sb.Append(i < level ? '●' : '○'); // ● ○
            return sb.ToString();
        }

        /// <summary>Tong hieu ung cua <paramref name="level"/> cap, dang de doc (vd "+2 damage", "-28% attack recovery").</summary>
        static string EffectText(UpgradeDefinition d, int level)
        {
            if (level <= 0) return "none";
            string what = d.stat switch
            {
                PlayerStat.AttackDamage => "damage",
                PlayerStat.AttackCooldown => "attack recovery",
                PlayerStat.MaxMasks => "max masks",
                _ => d.stat.ToString()
            };
            if (d.mode == UpgradeDefinition.Mode.Add) return "+" + (d.valuePerLevel * level).ToString("0.##") + " " + what;
            float pct = (Mathf.Pow(d.valuePerLevel, level) - 1f) * 100f;
            return (pct >= 0f ? "+" : "") + pct.ToString("0") + "% " + what;
        }

        // ---------- Dung giao dien ----------

        const float RowX = -230f;
        Image selRuleTop, selRuleBottom;

        // Cua hang kieu Hollow Knight: bang den o nua phai, ca nua trai van thay canh game.
        void BuildHollowKnight()
        {
            dimColor = new Color(0f, 0f, 0f, 0.25f);
            panelColor = new Color(0.02f, 0.02f, 0.03f, 0.94f);
            borderColor = new Color(0.95f, 0.93f, 0.89f, 0.8f);   // #F2EEE4
            textColor = new Color(0.95f, 0.93f, 0.89f);
            mutedColor = new Color(0.55f, 0.53f, 0.5f);

            root = new GameObject("UpgradeShop", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            UIBuild.SetupOverlay(root, 70);

            var dim = MakeImage("Dim", root.transform, dimColor, Vector2.zero);
            var drt = dim.rectTransform; drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.sizeDelta = Vector2.zero;

            var panel = MakeImage("Panel", root.transform, panelColor, new Vector2(940f, 800f));
            panel.rectTransform.anchoredPosition = new Vector2(430f, 0f);
            var pt = panel.transform;
            // Khung vien manh + hinh thoi giua canh tren/duoi (cho panel_shop trong PROMPT_VE_UI.md).
            void Line(Vector2 pos, Vector2 size) => MakeImage("Frame", pt, borderColor, size).rectTransform.anchoredPosition = pos;
            Line(new Vector2(0f, 392f), new Vector2(900f, 2f));
            Line(new Vector2(0f, -392f), new Vector2(900f, 2f));
            Line(new Vector2(-452f, 0f), new Vector2(2f, 760f));
            Line(new Vector2(452f, 0f), new Vector2(2f, 760f));
            foreach (var y in new[] { 392f, -392f })
            {
                var gem = MakeImage("Gem", pt, borderColor, new Vector2(16f, 16f));
                gem.rectTransform.anchoredPosition = new Vector2(0f, y);
                gem.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }

            var titleText = Label("Title", pt, 50, textColor, new Vector2(0f, 330f), new Vector2(860f, 70f), TextAnchor.MiddleCenter);
            titleText.supportRichText = true;
            titleText.text = UIBuild.SmallCaps(title, 62);
            Line(new Vector2(0f, 285f), new Vector2(560f, 1f));

            rowTexts = new Text[6];
            for (int i = 0; i < rowTexts.Length; i++)
                rowTexts[i] = Label("Row" + i, pt, 34, mutedColor, new Vector2(RowX, 200f - i * 72f), new Vector2(400f, 56f), TextAnchor.MiddleCenter);
            selRuleTop = MakeImage("SelectTop", pt, borderColor, new Vector2(380f, 1f));
            selRuleBottom = MakeImage("SelectBottom", pt, borderColor, new Vector2(380f, 1f));

            var divider = MakeImage("Divider", pt, new Color(borderColor.r, borderColor.g, borderColor.b, 0.2f), new Vector2(1f, 520f));
            divider.rectTransform.anchoredPosition = new Vector2(0f, -10f);

            detailIcon = MakeImage("Icon", pt, Color.white, new Vector2(96f, 96f));
            detailIcon.rectTransform.anchoredPosition = new Vector2(230f, 190f);
            detailName = Label("Name", pt, 40, textColor, new Vector2(230f, 110f), new Vector2(400f, 56f), TextAnchor.MiddleCenter);
            detailLevel = Label("Level", pt, 28, mutedColor, new Vector2(230f, 70f), new Vector2(400f, 40f), TextAnchor.MiddleCenter);
            detailDesc = Label("Desc", pt, 28, textColor, new Vector2(230f, -15f), new Vector2(380f, 120f), TextAnchor.UpperLeft);
            detailDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailNow = Label("Now", pt, 30, mutedColor, new Vector2(230f, -105f), new Vector2(380f, 40f), TextAnchor.MiddleLeft);
            detailNext = Label("Next", pt, 30, textColor, new Vector2(230f, -145f), new Vector2(380f, 40f), TextAnchor.MiddleLeft);
            detailCost = Label("Cost", pt, 34, textColor, new Vector2(230f, -210f), new Vector2(380f, 46f), TextAnchor.MiddleLeft);
            shardsText = Label("Shards", pt, 30, mutedColor, new Vector2(230f, -255f), new Vector2(380f, 40f), TextAnchor.MiddleLeft);

            messageText = Label("Message", pt, 30, accentColor, new Vector2(0f, -315f), new Vector2(860f, 40f), TextAnchor.MiddleCenter);
            var leave = Label("Leave", pt, 26, mutedColor, new Vector2(-300f, -360f), new Vector2(300f, 36f), TextAnchor.MiddleLeft);
            leave.text = "Esc  -  Leave";
            var buy = Label("Buy", pt, 26, mutedColor, new Vector2(300f, -360f), new Vector2(300f, 36f), TextAnchor.MiddleRight);
            buy.text = "J / Enter  -  Buy";

            root.SetActive(false);
        }

        void Build()
        {
            if (hollowKnightStyle) { BuildHollowKnight(); return; }
            root = new GameObject("UpgradeShop", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            UIBuild.SetupOverlay(root, 70);

            var dim = MakeImage("Dim", root.transform, dimColor, Vector2.zero);
            var drt = dim.rectTransform; drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.sizeDelta = Vector2.zero;

            var border = MakeImage("Border", root.transform, borderColor, new Vector2(1240f, 660f));
            var panel = MakeImage("Panel", border.transform, panelColor, new Vector2(1232f, 652f));
            var pt = panel.transform;

            var titleText = Label("Title", pt, 52, accentColor, new Vector2(0f, 270f), new Vector2(1100f, 70f), TextAnchor.MiddleCenter);
            titleText.supportRichText = true;
            titleText.text = UIBuild.SmallCaps(title, 64);

            rowTexts = new Text[6];
            for (int i = 0; i < rowTexts.Length; i++)
                rowTexts[i] = Label("Row" + i, pt, 38, textColor, new Vector2(-320f, 160f - i * 70f), new Vector2(520f, 60f), TextAnchor.MiddleLeft);

            var divider = MakeImage("Divider", pt, new Color(borderColor.r, borderColor.g, borderColor.b, 0.25f), new Vector2(2f, 440f));
            divider.rectTransform.anchoredPosition = new Vector2(-30f, -10f);

            detailIcon = MakeImage("Icon", pt, Color.white, new Vector2(96f, 96f));
            detailIcon.rectTransform.anchoredPosition = new Vector2(70f, 150f);
            detailName = Label("Name", pt, 44, textColor, new Vector2(340f, 170f), new Vector2(460f, 60f), TextAnchor.MiddleLeft);
            detailLevel = Label("Level", pt, 32, mutedColor, new Vector2(340f, 120f), new Vector2(460f, 44f), TextAnchor.MiddleLeft);
            detailDesc = Label("Desc", pt, 32, textColor, new Vector2(290f, 40f), new Vector2(560f, 100f), TextAnchor.UpperLeft);
            detailDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailNow = Label("Now", pt, 34, textColor, new Vector2(290f, -50f), new Vector2(560f, 44f), TextAnchor.MiddleLeft);
            detailNext = Label("Next", pt, 34, accentColor, new Vector2(290f, -100f), new Vector2(560f, 44f), TextAnchor.MiddleLeft);
            detailCost = Label("Cost", pt, 38, accentColor, new Vector2(290f, -170f), new Vector2(560f, 50f), TextAnchor.MiddleLeft);
            shardsText = Label("Shards", pt, 34, textColor, new Vector2(290f, -220f), new Vector2(560f, 44f), TextAnchor.MiddleLeft);

            messageText = Label("Message", pt, 34, accentColor, new Vector2(0f, -275f), new Vector2(1100f, 44f), TextAnchor.MiddleCenter);
            var hint = Label("Hint", root.transform, 28, mutedColor, new Vector2(0f, -370f), new Vector2(1240f, 40f), TextAnchor.MiddleCenter);
            hint.text = "Up / Down  -  Select        J / Enter  -  Buy        Esc  -  Leave";

            root.SetActive(false);
        }

        Text Label(string name, Transform parent, int size, Color color, Vector2 pos, Vector2 box, TextAnchor anchor)
        {
            var t = UIBuild.MakeText(name, parent, font, size, color);
            t.alignment = anchor;
            t.rectTransform.sizeDelta = box;
            t.rectTransform.anchoredPosition = pos;
            return t;
        }

        static Image MakeImage(string name, Transform parent, Color color, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            img.rectTransform.sizeDelta = size;
            return img;
        }
    }
}
