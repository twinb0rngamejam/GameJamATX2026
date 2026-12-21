using UnityEngine;

namespace Barebones
{
    [DisallowMultipleComponent]
    public sealed class GameHud : MonoBehaviour
    {
        [Header("Scene References")]
        public Platformer game;
        public PlayerController player;
        public Texture2D fishTexture;
        public Texture2D bootsIcon;
        public Texture2D glovesIcon;
        public Texture2D cloakIcon;
        public Texture2D swordIcon;
        public Texture2D greavesIcon;

        private Texture2D pixel;
        private GUIStyle labelStyle;
        private GUIStyle titleStyle;
        private GUIStyle rightStyle;
        private GUIStyle dialogueStyle;
        private GUIStyle bigStyle;
        private GUIStyle centerStyle;
        private GUIStyle captionStyle;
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
            if (labelStyle != null && Mathf.Approximately(styleScale, scale)) return;
            styleScale = scale;
            labelStyle = MakeStyle(Mathf.RoundToInt(13f * scale), TextAnchor.MiddleLeft, false);
            titleStyle = MakeStyle(Mathf.RoundToInt(16f * scale), TextAnchor.MiddleLeft, false);
            rightStyle = MakeStyle(Mathf.RoundToInt(13f * scale), TextAnchor.MiddleRight, false);
            dialogueStyle = MakeStyle(Mathf.RoundToInt(18f * scale), TextAnchor.UpperLeft, true);
            bigStyle = MakeStyle(Mathf.RoundToInt(56f * scale), TextAnchor.MiddleCenter, false);
            centerStyle = MakeStyle(Mathf.RoundToInt(18f * scale), TextAnchor.MiddleCenter, false);
            captionStyle = MakeStyle(Mathf.RoundToInt(28f * scale), TextAnchor.MiddleCenter, false);
        }

        private static GUIStyle MakeStyle(int size, TextAnchor anchor, bool wrap)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.fontSize = size;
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

            if (game.FadeAlpha > 0.001f) Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, game.FadeAlpha));
        }

        private void DrawStatusPanel(float scale)
        {
            float pad = 16f * scale;
            Rect panel = new Rect(pad, pad, 252f * scale, 88f * scale);
            GUI.Box(panel, GUIContent.none);
            GUI.Label(new Rect(panel.x + 12f * scale, panel.y + 8f * scale, panel.width - 24f * scale, 26f * scale),
                "CLIMB " + game.Climb + " / " + game.TotalClimbs, titleStyle);
            GUI.Label(new Rect(panel.x + 12f * scale, panel.y + 44f * scale, panel.width - 24f * scale, 24f * scale),
                "BONES  " + player.Hearts + " / " + player.MaxHearts, labelStyle);
        }

        private void DrawEquipmentPanel(float scale)
        {
            float pad = 16f * scale;
            float panelW = 336f * scale;
            float panelH = 212f * scale;
            Rect panel = new Rect(Screen.width - panelW - pad, pad, panelW, panelH);
            GUI.Box(panel, GUIContent.none);
            GUI.Label(new Rect(panel.x + 12f * scale, panel.y + 8f * scale, panel.width - 24f * scale, 26f * scale), "EQUIPMENT", titleStyle);
            float iconSize = 22f * scale;
            float nameX = panel.x + 40f * scale;
            float abilityX = panel.x + 210f * scale;
            float y = panel.y + 40f * scale;
            for (int i = 0; i < EquipmentCatalog.Items.Length; i++)
            {
                EquipmentInfo info = EquipmentCatalog.Items[i];
                bool owned = (player.Equipment & info.flag) != 0;
                Texture2D icon = IconFor(info.flag);
                if (icon != null)
                {
                    Color previous = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, owned ? 1f : 0.22f);
                    GUI.DrawTexture(new Rect(panel.x + 12f * scale, y, iconSize, iconSize), icon, ScaleMode.ScaleToFit, true);
                    GUI.color = previous;
                }
                GUI.Label(new Rect(nameX, y, abilityX - nameX - 4f * scale, 22f * scale),
                    (owned ? "[x] " : "[ ] ") + info.itemName, labelStyle);
                GUI.Label(new Rect(abilityX, y, panel.x + panel.width - abilityX - 12f * scale, 22f * scale),
                    info.flag == Equipment.Greaves ? "" : info.abilityName, rightStyle);
                y += 25f * scale;
            }
            int ownedCount = EquipmentCatalog.OwnedCount(player.Equipment);
            string footer = ownedCount == 0 ? "BARE BONES - RUN AND JUMP ONLY" : ownedCount + " OF 5 PIECES CARRIED";
            GUI.Label(new Rect(panel.x + 12f * scale, panel.y + panelH - 28f * scale, panel.width - 24f * scale, 20f * scale), footer, labelStyle);
        }

        private Texture2D IconFor(Equipment flag)
        {
            switch (flag)
            {
                case Equipment.Boots: return bootsIcon;
                case Equipment.Gloves: return glovesIcon;
                case Equipment.Cloak: return cloakIcon;
                case Equipment.Sword: return swordIcon;
                case Equipment.Greaves: return greavesIcon;
            }
            return null;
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
            GUI.Box(panel, GUIContent.none);
            float y = panel.y + 8f * scale;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] == null) continue;
                GUI.Label(new Rect(panel.x + 12f * scale, y, panel.width - 24f * scale, lineH), lines[i], labelStyle);
                y += lineH;
            }
        }

        private void DrawToast(float scale)
        {
            if (game.ToastTimer <= 0f || string.IsNullOrEmpty(game.ToastText)) return;
            float alpha = Mathf.Clamp01(game.ToastTimer / 0.4f);
            float width = Mathf.Min(Screen.width - 32f * scale, 680f * scale);
            Rect rect = new Rect((Screen.width - width) * 0.5f, 22f * scale, width, 44f * scale);
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Box(rect, GUIContent.none);
            GUI.Label(new Rect(rect.x + 8f * scale, rect.y, rect.width - 16f * scale, rect.height), game.ToastText, centerStyle);
            GUI.color = previous;
        }

        private void DrawDialogue(float scale)
        {
            float boxW = Mathf.Min(Screen.width - 64f * scale, 780f * scale);
            float boxH = 150f * scale;
            Rect box = new Rect((Screen.width - boxW) * 0.5f, Screen.height - boxH - 26f * scale, boxW, boxH);
            GUI.Box(box, GUIContent.none);
            GUI.Label(new Rect(box.x + 16f * scale, box.y + 10f * scale, boxW - 32f * scale, 24f * scale), "GATEKEEPER", titleStyle);
            GUI.Label(new Rect(box.x + 16f * scale, box.y + 36f * scale, boxW - 32f * scale, 76f * scale), game.DialogueVisibleText, dialogueStyle);
            GUI.Label(new Rect(box.x + 16f * scale, box.y + boxH - 30f * scale, 120f * scale, 20f * scale),
                (game.DialogueIndex + 1) + " / " + game.DialogueLineCount, labelStyle);
            GUI.Label(new Rect(box.x + 120f * scale, box.y + boxH - 30f * scale, boxW - 136f * scale, 20f * scale),
                game.DialogueLineFullyRevealed ? "[SPACE] / CLICK  >>" : "...", rightStyle);
        }

        private void DrawWinScreen(float scale)
        {
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.92f));
            float cx = Screen.width * 0.5f;
            float top = Screen.height * 0.09f;
            GUI.Label(new Rect(cx - 320f * scale, top, 640f * scale, 86f * scale), "Eskullate", bigStyle);
            GUI.Label(new Rect(cx - 340f * scale, top + 92f * scale, 680f * scale, 34f * scale), "The gate opens. You are reborn as...", centerStyle);
            float fishW = 260f * scale;
            float fishH = 180f * scale;
            if (fishTexture != null)
            {
                Color previous = GUI.color;
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(cx - fishW * 0.5f, top + 138f * scale, fishW, fishH), fishTexture, ScaleMode.ScaleToFit, true);
                GUI.color = previous;
            }
            else
            {
                GUI.Label(new Rect(cx - 340f * scale, top + 150f * scale, 680f * scale, 120f * scale), ">_<><  >_<><", bigStyle);
            }
            GUI.Label(new Rect(cx - 320f * scale, top + 330f * scale, 640f * scale, 46f * scale), "a fish.", captionStyle);
            GUI.Label(new Rect(cx - 320f * scale, top + 398f * scale, 640f * scale, 28f * scale), "Press R to climb again", centerStyle);
        }

        private void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, pixel);
            GUI.color = previous;
        }
    }
}
