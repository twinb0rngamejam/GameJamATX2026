using UnityEngine;

namespace Barebones
{
    [DisallowMultipleComponent]
    public sealed class GameHud : MonoBehaviour
    {
        [Header("Scene References")]
        public Platformer game;
        public PlayerController player;
        public Font hudFont;
        public Texture2D fishTexture;

        private static readonly Color PanelBackground = new Color(0.055f, 0.047f, 0.11f, 0.86f);
        private static readonly Color PanelBorder = new Color(1f, 0.78f, 0.42f, 0.55f);
        private static readonly Color Ivory = new Color32(244, 235, 212, 255);
        private static readonly Color Gold = new Color32(255, 200, 96, 255);
        private static readonly Color Accent = new Color32(255, 132, 50, 255);
        private static readonly Color Dim = new Color(0.68f, 0.67f, 0.76f, 0.62f);
        private static readonly Color HeartRed = new Color32(220, 66, 46, 255);
        private static readonly Color HeartEmpty = new Color(1f, 1f, 1f, 0.14f);

        private Texture2D pixel;
        private GUIStyle titleStyle;
        private GUIStyle smallStyle;
        private GUIStyle smallRightStyle;
        private GUIStyle dialogueStyle;
        private GUIStyle speakerStyle;
        private GUIStyle promptStyle;
        private GUIStyle bigStyle;
        private GUIStyle centerStyle;
        private GUIStyle captionStyle;
        private GUIStyle toastStyle;
        private float styleScale = -1f;

        private void Awake()
        {
            if (game == null) game = GetComponent<Platformer>();
            if (player == null && game != null) player = game.playerController;
        }

        private void OnDestroy()
        {
            if (pixel != null) Destroy(pixel);
        }

        private void EnsurePixel()
        {
            if (pixel != null) return;
            pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            pixel.SetPixel(0, 0, Color.white);
            pixel.Apply();
        }

        private void EnsureStyles(float scale)
        {
            if (titleStyle != null && Mathf.Approximately(styleScale, scale)) return;
            styleScale = scale;
            titleStyle = MakeStyle(Mathf.RoundToInt(18f * scale), FontStyle.Bold, TextAnchor.MiddleLeft, false, true);
            smallStyle = MakeStyle(Mathf.RoundToInt(12f * scale), FontStyle.Normal, TextAnchor.MiddleLeft, false, false);
            smallRightStyle = MakeStyle(Mathf.RoundToInt(12f * scale), FontStyle.Normal, TextAnchor.MiddleRight, false, false);
            dialogueStyle = MakeStyle(Mathf.RoundToInt(19f * scale), FontStyle.Normal, TextAnchor.UpperLeft, true, false);
            speakerStyle = MakeStyle(Mathf.RoundToInt(14f * scale), FontStyle.Bold, TextAnchor.MiddleLeft, false, true);
            promptStyle = MakeStyle(Mathf.RoundToInt(12f * scale), FontStyle.Bold, TextAnchor.MiddleRight, false, false);
            bigStyle = MakeStyle(Mathf.RoundToInt(62f * scale), FontStyle.Bold, TextAnchor.MiddleCenter, false, true);
            centerStyle = MakeStyle(Mathf.RoundToInt(21f * scale), FontStyle.Normal, TextAnchor.MiddleCenter, true, false);
            captionStyle = MakeStyle(Mathf.RoundToInt(32f * scale), FontStyle.Bold, TextAnchor.MiddleCenter, false, true);
            toastStyle = MakeStyle(Mathf.RoundToInt(15f * scale), FontStyle.Bold, TextAnchor.MiddleCenter, true, false);
        }

        private GUIStyle MakeStyle(int size, FontStyle fontStyle, TextAnchor anchor, bool wrap, bool useCustomFont)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.font = useCustomFont && hudFont != null ? hudFont : GUI.skin.font;
            style.fontSize = size;
            style.fontStyle = fontStyle;
            style.alignment = anchor;
            style.wordWrap = wrap;
            style.richText = false;
            style.padding = new RectOffset(0, 0, 0, 0);
            style.margin = new RectOffset(0, 0, 0, 0);
            return style;
        }

        private void OnGUI()
        {
            if (game == null || player == null) return;
            EnsurePixel();
            float scale = Mathf.Max(1f, Screen.height / 720f);
            EnsureStyles(scale);

            if (game.State == GameState.Won)
            {
                DrawWinScreen(scale);
                return;
            }

            DrawStatusPanel(scale);
            DrawEquipmentPanel(scale);
            if (game.State == GameState.Playing) DrawControls(scale);
            DrawToast(scale);
            if (game.State == GameState.Dialogue) DrawDialogue(scale);

            if (game.FadeAlpha > 0.001f) Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.02f, 0.015f, 0.05f, game.FadeAlpha));
        }

        private void DrawStatusPanel(float scale)
        {
            float pad = 16f * scale;
            Rect panel = new Rect(pad, pad, 252f * scale, 92f * scale);
            DrawPanel(panel, scale);
            Label(new Rect(panel.x + 14f * scale, panel.y + 10f * scale, panel.width - 28f * scale, 28f * scale),
                "CLIMB " + game.Climb + " / " + game.TotalClimbs, titleStyle, Gold);
            Label(new Rect(panel.x + 14f * scale, panel.y + 46f * scale, 110f * scale, 22f * scale), "BONES", smallStyle, Dim);
            float cellW = 24f * scale;
            float startX = panel.x + panel.width - 14f * scale - player.MaxHearts * cellW;
            for (int i = 0; i < player.MaxHearts; i++)
            {
                Rect cell = new Rect(startX + i * cellW, panel.y + 50f * scale, 18f * scale, 14f * scale);
                Fill(cell, i < player.Hearts ? HeartRed : HeartEmpty);
            }
        }

        private void DrawEquipmentPanel(float scale)
        {
            float pad = 16f * scale;
            float panelW = 286f * scale;
            float panelH = 212f * scale;
            Rect panel = new Rect(Screen.width - panelW - pad, pad, panelW, panelH);
            DrawPanel(panel, scale);
            Label(new Rect(panel.x + 14f * scale, panel.y + 10f * scale, panel.width - 28f * scale, 28f * scale), "EQUIPMENT", titleStyle, Gold);
            float y = panel.y + 42f * scale;
            for (int i = 0; i < EquipmentCatalog.Items.Length; i++)
            {
                EquipmentInfo info = EquipmentCatalog.Items[i];
                bool owned = (player.Equipment & info.flag) != 0;
                Fill(new Rect(panel.x + 16f * scale, y + 7f * scale, 8f * scale, 8f * scale), owned ? Gold : new Color(1f, 1f, 1f, 0.16f));
                Label(new Rect(panel.x + 32f * scale, y, 145f * scale, 22f * scale), info.itemName, smallStyle, owned ? Ivory : Dim);
                Label(new Rect(panel.x + 160f * scale, y, panel.width - 174f * scale, 22f * scale), info.abilityName, smallRightStyle, owned ? Accent : Dim);
                y += 25f * scale;
            }
            int ownedCount = EquipmentCatalog.OwnedCount(player.Equipment);
            string footer = ownedCount == 0 ? "BARE BONES - RUN AND JUMP ONLY" : ownedCount + " OF 5 PIECES CARRIED";
            Label(new Rect(panel.x + 14f * scale, panel.y + panelH - 28f * scale, panel.width - 28f * scale, 20f * scale), footer, smallStyle, ownedCount == 0 ? Accent : Dim);
        }

        private void DrawControls(float scale)
        {
            string[] lines =
            {
                "A / D  MOVE     SPACE / W  JUMP",
                player.Has(Equipment.Boots) ? "BOOTS: jump again in mid-air" : null,
                player.Has(Equipment.Gloves) ? "GLOVES: push into a wall, then jump off it" : null,
                player.Has(Equipment.Cloak) ? "CLOAK: SHIFT / K  air dash" : null,
                player.Has(Equipment.Sword) ? "SWORD: J / X  attack" : null,
                player.Has(Equipment.Greaves) ? "GREAVES: hold S + J / X in air  down-kick pogo" : null
            };
            int count = 0;
            for (int i = 0; i < lines.Length; i++) if (lines[i] != null) count++;
            float pad = 16f * scale;
            float lineH = 20f * scale;
            float height = count * lineH + 16f * scale;
            Rect panel = new Rect(pad, Screen.height - height - pad, 360f * scale, height);
            DrawPanel(panel, scale);
            float y = panel.y + 8f * scale;
            int row = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] == null) continue;
                Label(new Rect(panel.x + 14f * scale, y, panel.width - 28f * scale, lineH), lines[i], smallStyle, row == 0 ? Ivory : Dim);
                y += lineH;
                row++;
            }
        }

        private void DrawToast(float scale)
        {
            if (game.ToastTimer <= 0f || string.IsNullOrEmpty(game.ToastText)) return;
            float alpha = Mathf.Clamp01(game.ToastTimer / 0.4f);
            float width = Mathf.Max(240f * scale, Screen.width - 620f * scale);
            Rect rect = new Rect((Screen.width - width) * 0.5f, 22f * scale, width, 52f * scale);
            Color c = Gold;
            c.a = alpha;
            LabelShadow(rect, game.ToastText, toastStyle, c, 1.5f * scale);
        }

        private void DrawDialogue(float scale)
        {
            float boxW = Mathf.Min(Screen.width - 64f * scale, 780f * scale);
            float boxH = 150f * scale;
            Rect box = new Rect((Screen.width - boxW) * 0.5f, Screen.height - boxH - 26f * scale, boxW, boxH);
            DrawPanel(box, scale);
            Label(new Rect(box.x + 22f * scale, box.y + 12f * scale, boxW - 44f * scale, 24f * scale), "GATEKEEPER", speakerStyle, Gold);
            Label(new Rect(box.x + 22f * scale, box.y + 40f * scale, boxW - 44f * scale, 74f * scale), game.DialogueVisibleText, dialogueStyle, Ivory);
            Label(new Rect(box.x + 22f * scale, box.y + boxH - 30f * scale, 120f * scale, 20f * scale),
                (game.DialogueIndex + 1) + " / " + game.DialogueLineCount, smallStyle, Dim);
            Label(new Rect(box.x + 120f * scale, box.y + boxH - 30f * scale, boxW - 142f * scale, 20f * scale),
                game.DialogueLineFullyRevealed ? "[SPACE] / CLICK  >>" : "...", promptStyle, Dim);
        }

        private void DrawWinScreen(float scale)
        {
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.035f, 0.03f, 0.08f, 0.95f));
            float cx = Screen.width * 0.5f;
            float top = Screen.height * 0.09f;
            Label(new Rect(cx - 320f * scale, top, 640f * scale, 86f * scale), "BARE BONES", bigStyle, Gold);
            Label(new Rect(cx - 340f * scale, top + 92f * scale, 680f * scale, 34f * scale), "The gate opens. You are reborn as...", centerStyle, Ivory);
            float fishW = 260f * scale;
            float fishH = 180f * scale;
            if (fishTexture != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(cx - fishW * 0.5f, top + 138f * scale, fishW, fishH), fishTexture, ScaleMode.ScaleToFit, true);
            }
            else
            {
                Label(new Rect(cx - 340f * scale, top + 150f * scale, 680f * scale, 120f * scale), ">_<><  >_<><", bigStyle, Accent);
            }
            Label(new Rect(cx - 320f * scale, top + 330f * scale, 640f * scale, 46f * scale), "a fish.", captionStyle, Accent);
            Label(new Rect(cx - 320f * scale, top + 398f * scale, 640f * scale, 28f * scale), "Press R to climb again", centerStyle, Dim);
        }

        private void DrawPanel(Rect rect, float scale)
        {
            Fill(rect, PanelBackground);
            float t = Mathf.Max(1f, Mathf.Round(1.5f * scale));
            Fill(new Rect(rect.x, rect.y, rect.width, t), PanelBorder);
            Fill(new Rect(rect.x, rect.yMax - t, rect.width, t), PanelBorder);
            Fill(new Rect(rect.x, rect.y, t, rect.height), PanelBorder);
            Fill(new Rect(rect.xMax - t, rect.y, t, rect.height), PanelBorder);
        }

        private void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, pixel);
            GUI.color = previous;
        }

        private void Label(Rect rect, string text, GUIStyle style, Color color)
        {
            Color previous = GUI.contentColor;
            GUI.contentColor = color;
            GUI.Label(rect, text, style);
            GUI.contentColor = previous;
        }

        private void LabelShadow(Rect rect, string text, GUIStyle style, Color color, float offset)
        {
            Color shadow = new Color(0f, 0f, 0f, color.a * 0.85f);
            Label(new Rect(rect.x + offset, rect.y + offset, rect.width, rect.height), text, style, shadow);
            Label(rect, text, style, color);
        }
    }
}
