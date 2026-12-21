using System;
using UnityEngine;

namespace Barebones
{
    [Serializable]
    public sealed class AnimationClipSet
    {
        public Sprite[] idle;
        public Sprite[] run;
        public Sprite[] jump;
        public Sprite[] fall;
        public Sprite[] doubleJump;
        public Sprite[] wallCling;
        public Sprite[] attack;
        public Sprite[] dash;
        public Sprite[] kick;
        public Sprite[] hurt;
        public Sprite[] guard;
        public Sprite[] down;
    }

    [DisallowMultipleComponent]
    public sealed class PlayerAnimator : MonoBehaviour
    {
        [Header("Scene References")]
        public SpriteRenderer targetRenderer;

        [Header("Sprite Sets")]
        public AnimationClipSet bare = new AnimationClipSet();
        public AnimationClipSet sword = new AnimationClipSet();
        public bool swordEquipped = true;

        [Header("Clip Speed")]
        public float runFps = 16f;
        public float doubleJumpFps = 10f;
        public float attackFps = 20f;
        public float kickFps = 18f;
        public float hurtFps = 18f;
        public float downFps = 10f;

        private static readonly Sprite[] Empty = new Sprite[0];
        private Sprite[][] clips;
        private Anim currentClip = Anim.Idle;
        private int currentFrame;
        private float frameTimer;

        private void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponentInChildren<SpriteRenderer>();
            RebuildClips();
            ApplyFrame();
        }

        public void SetSwordEquipped(bool equipped)
        {
            if (clips != null && swordEquipped == equipped) return;
            swordEquipped = equipped;
            RebuildClips();
            currentFrame = 0;
            frameTimer = 0f;
            ApplyFrame();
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

        private void ApplyFrame()
        {
            if (targetRenderer == null || clips == null) return;
            Sprite[] frames = clips[(int)currentClip];
            if (frames == null || frames.Length == 0) return;
            if (currentFrame >= frames.Length) currentFrame = frames.Length - 1;
            targetRenderer.sprite = frames[currentFrame];
        }

        private void RebuildClips()
        {
            AnimationClipSet main = swordEquipped ? sword : bare;
            AnimationClipSet alt = swordEquipped ? bare : null;
            clips = new Sprite[Enum.GetValues(typeof(Anim)).Length][];
            for (int i = 0; i < clips.Length; i++)
            {
                Anim clip = (Anim)i;
                Sprite[] frames = NonEmpty(Frames(main, clip));
                if (frames == null && alt != null) frames = NonEmpty(Frames(alt, clip));
                if (frames == null && (clip == Anim.DoubleJump || clip == Anim.Dash))
                {
                    frames = NonEmpty(main.jump);
                    if (frames == null && alt != null) frames = NonEmpty(alt.jump);
                }
                clips[i] = frames ?? Empty;
            }
        }

        private static Sprite[] NonEmpty(Sprite[] frames)
        {
            return frames != null && frames.Length > 0 ? frames : null;
        }

        private static Sprite[] Frames(AnimationClipSet set, Anim clip)
        {
            switch (clip)
            {
                case Anim.Idle: return set.idle;
                case Anim.Run: return set.run;
                case Anim.Attack: return set.attack;
                case Anim.Dash: return set.dash;
                case Anim.Kick: return set.kick;
                case Anim.Jump: return set.jump;
                case Anim.Hurt: return set.hurt;
                case Anim.Guard: return set.guard;
                case Anim.Down: return set.down;
                case Anim.Fall: return set.fall;
                case Anim.DoubleJump: return set.doubleJump;
                case Anim.WallCling: return set.wallCling;
            }
            return null;
        }

        private float FpsFor(Anim clip)
        {
            switch (clip)
            {
                case Anim.Run: return runFps;
                case Anim.DoubleJump: return doubleJumpFps;
                case Anim.Attack: return attackFps;
                case Anim.Kick: return kickFps;
                case Anim.Hurt: return hurtFps;
                case Anim.Down: return downFps;
            }
            return 12f;
        }

        private static bool Loops(Anim clip)
        {
            return clip == Anim.Idle || clip == Anim.Run || clip == Anim.Jump || clip == Anim.Fall || clip == Anim.WallCling || clip == Anim.Guard;
        }
    }
}
