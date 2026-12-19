using UnityEngine;

namespace Barebones
{
    [DisallowMultipleComponent]
    public sealed class PlayerAnimator : MonoBehaviour
    {
        [Header("Scene References")]
        public SpriteRenderer targetRenderer;
        public Texture2D spriteSheet;

        [Header("Sprite Sheet")]
        public bool useSpriteSheet = true;
        public int sheetColumns = 6;
        public int sheetRows = 8;
        public float pixelsPerUnit = 32f;
        public bool pointFilter = true;

        [Header("Clip Speed")]
        public float idleFps = 6f;
        public float runFps = 14f;
        public float attackFps = 20f;
        public float kickFps = 18f;
        public float jumpFps = 12f;
        public float hurtFps = 18f;
        public float guardFps = 8f;
        public float downFps = 10f;

        private Sprite[][] clips;
        private Anim currentClip = Anim.Idle;
        private int currentFrame;
        private float frameTimer;

        private void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponent<SpriteRenderer>();
            if (!useSpriteSheet) return;
            if (spriteSheet == null) spriteSheet = Resources.Load<Texture2D>("Marrow_SpriteSheet");
            if (spriteSheet != null) clips = SliceSheet(spriteSheet, sheetColumns, sheetRows, pixelsPerUnit, pointFilter);
        }

        public void Play(Anim clip, bool restart = false)
        {
            if (clips == null) return;
            int index = (int)clip;
            if (index < 0 || index >= clips.Length) return;
            if (index != (int)currentClip || restart)
            {
                currentClip = clip;
                currentFrame = 0;
                frameTimer = 0f;
                ApplyFrame();
            }
        }

        public void Advance(float dt)
        {
            if (clips == null) return;
            Sprite[] frames = clips[(int)currentClip];
            if (frames == null || frames.Length == 0) return;
            float fps = FpsFor(currentClip);
            if (fps <= 0f) return;
            frameTimer += dt;
            float step = 1f / fps;
            while (frameTimer >= step)
            {
                frameTimer -= step;
                if (currentFrame + 1 < frames.Length) currentFrame++;
                else if (Loops(currentClip)) currentFrame = 0;
            }
            ApplyFrame();
        }

        public Sprite RunFrameAt(float time)
        {
            if (clips == null) return null;
            Sprite[] frames = clips[(int)Anim.Run];
            if (frames == null || frames.Length == 0) return null;
            return frames[Mathf.FloorToInt(time * runFps) % frames.Length];
        }

        private void ApplyFrame()
        {
            if (targetRenderer == null || clips == null) return;
            Sprite[] frames = clips[(int)currentClip];
            if (frames == null || frames.Length == 0) return;
            if (currentFrame >= frames.Length) currentFrame = frames.Length - 1;
            targetRenderer.sprite = frames[currentFrame];
        }

        private float FpsFor(Anim clip)
        {
            switch (clip)
            {
                case Anim.Idle: return idleFps;
                case Anim.Run: return runFps;
                case Anim.Attack: return attackFps;
                case Anim.Kick: return kickFps;
                case Anim.Jump: return jumpFps;
                case Anim.Hurt: return hurtFps;
                case Anim.Guard: return guardFps;
                case Anim.Down: return downFps;
            }
            return 12f;
        }

        private static bool Loops(Anim clip)
        {
            return clip == Anim.Idle || clip == Anim.Run || clip == Anim.Jump || clip == Anim.Guard;
        }

        private static Sprite[][] SliceSheet(Texture2D sheet, int columns, int rows, float ppu, bool point)
        {
            if (sheet == null) return null;
            sheet.filterMode = point ? FilterMode.Point : FilterMode.Bilinear;
            columns = Mathf.Max(1, columns);
            rows = Mathf.Max(1, rows);
            int cellW = sheet.width / columns;
            int cellH = sheet.height / rows;
            if (cellW <= 0 || cellH <= 0) return null;
            Color32[] pixels = null;
            if (sheet.isReadable)
            {
                try { pixels = sheet.GetPixels32(); } catch { pixels = null; }
            }
            Sprite[][] result = new Sprite[rows][];
            for (int row = 0; row < rows; row++)
            {
                int rectY = sheet.height - (row + 1) * cellH;
                int frames = pixels != null ? DetectFrames(pixels, sheet.width, columns, cellW, cellH, rectY) : columns;
                result[row] = new Sprite[frames];
                for (int col = 0; col < frames; col++)
                {
                    Sprite sprite = Sprite.Create(sheet, new Rect(col * cellW, rectY, cellW, cellH), new Vector2(0.5f, 0f), ppu, 0, SpriteMeshType.FullRect);
                    sprite.name = "Marrow_" + (Anim)row + "_" + (col + 1);
                    result[row][col] = sprite;
                }
            }
            return result;
        }

        private static int DetectFrames(Color32[] pixels, int texW, int columns, int cellW, int cellH, int rectY)
        {
            for (int col = columns - 1; col >= 0; col--)
            {
                bool visible = false;
                for (int y = rectY; y < rectY + cellH && !visible; y++)
                {
                    int rowOffset = y * texW;
                    for (int x = col * cellW; x < (col + 1) * cellW; x++)
                    {
                        if (pixels[rowOffset + x].a > 8) { visible = true; break; }
                    }
                }
                if (visible) return col + 1;
            }
            return 0;
        }
    }
}
