using System;
using UnityEngine;

namespace Barebones
{
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Scene References")]
        public Platformer game;
        public Rigidbody2D body;
        public BoxCollider2D bodyCollider;
        public SpriteRenderer spriteRenderer;
        public PlayerAnimator animator;

        [Header("Movement")]
        public float moveSpeed = 7.5f;
        public float jumpSpeed = 13f;
        public float gravityScale = 3f;
        public float maxFallSpeed = 20f;
        public float coyoteTime = 0.1f;
        public float jumpBufferTime = 0.12f;
        public float killY = -8f;
        public int groundMask = 64;

        [Header("Abilities")]
        public float doubleJumpSpeed = 12.5f;
        public float wallSlideSpeed = 2.5f;
        public float wallJumpHorizontalSpeed = 9.5f;
        public float wallJumpVerticalSpeed = 15.5f;
        public float wallJumpControlLock = 0.16f;
        public float airDashSpeed = 18f;
        public float airDashDuration = 0.15f;
        public float airDashCooldown = 0.15f;
        public float attackDuration = 0.26f;
        public float attackCooldown = 0.34f;
        public Vector2 attackBoxSize = new Vector2(1.15f, 1.1f);
        public float attackBoxForward = 0.78f;
        public float attackBoxCenterY = 0.8f;
        public float pogoDiveSpeed = 18f;
        public float pogoBounceSpeed = 15.5f;
        public float pogoDuration = 0.6f;
        public Vector2 pogoBoxSize = new Vector2(0.9f, 0.7f);

        [Header("Health")]
        public int maxHearts = 3;
        public float hurtInvulnerability = 1f;
        public float hurtKnockbackX = 5.5f;
        public float hurtKnockbackY = 7.5f;
        public Color hurtFlashColor = new Color(1f, 0.45f, 0.45f, 1f);

        private Equipment equipment;
        private int hearts;
        private int facing = 1;
        private bool inputEnabled = true;
        private bool dead;
        private bool grounded;
        private bool wasGrounded;
        private int wallDir;
        private int airJumpsRemaining;
        private bool airDashAvailable;
        private bool pogoActive;
        private float pogoTimer;
        private float dashTimer;
        private float dashDir;
        private float dashCooldownTimer;
        private float coyoteTimer;
        private float jumpBufferTimer;
        private float controlLockTimer;
        private float attackTimer;
        private float attackCooldownTimer;
        private float hurtTimer;
        private float invulnTimer;
        private float safeTimer;
        private Vector2 lastSafePos;
        private float inputX;
        private bool downHeld;
        private bool jumpPressQueued;
        private bool dashPressQueued;
        private bool attackPressQueued;
        private bool deathPending;
        private float deathTimer;
        private float doubleJumpTimer;
        private bool wallSliding;
        private float runSfxTimer;

        public event Action Died;

        public Equipment Equipment { get { return equipment; } }
        public int Hearts { get { return hearts; } }
        public int MaxHearts { get { return maxHearts; } }
        public bool IsDead { get { return dead; } }
        public bool IsGrounded { get { return grounded; } }

        public bool Has(Equipment flag)
        {
            return (equipment & flag) != 0;
        }

        public Bounds HurtBounds
        {
            get
            {
                Bounds b = bodyCollider.bounds;
                return new Bounds(new Vector3(b.center.x, b.center.y, 0f), new Vector3(b.size.x * 0.8f, b.size.y * 0.92f, 1f));
            }
        }

        private void Awake()
        {
            if (game == null) game = FindFirstObjectByType<Platformer>();
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (bodyCollider == null) bodyCollider = GetComponent<BoxCollider2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (animator == null) animator = GetComponent<PlayerAnimator>();
            equipment = Equipment.All;
            hearts = maxHearts;
            if (animator != null) animator.SetSwordEquipped(Has(Equipment.Sword));
        }

        private void SampleInput()
        {
            inputX = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) inputX -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) inputX += 1f;
            downHeld = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) jumpPressQueued = true;
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) || Input.GetKeyDown(KeyCode.K)) dashPressQueued = true;
            if (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.X)) attackPressQueued = true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            SampleInput();
            if (animator != null) animator.Advance(dt);
            if (spriteRenderer != null)
            {
                if (dead || invulnTimer <= 0f) spriteRenderer.color = Color.white;
                else spriteRenderer.color = Color.Lerp(Color.white, hurtFlashColor, Mathf.PingPong(Time.time * 16f, 1f));
            }

            if (deathPending && (game == null || game.State == GameState.Playing))
            {
                deathTimer -= Time.unscaledDeltaTime;
                if (deathTimer <= 0f)
                {
                    deathPending = false;
                    Action handler = Died;
                    if (handler != null) handler();
                }
            }
        }

        private void FixedUpdate()
        {
            if (body == null || bodyCollider == null) return;
            float dt = Time.fixedDeltaTime;
            Vector2 velocity = body.linearVelocity;
            bool jumpPressed = jumpPressQueued;
            bool dashPressed = dashPressQueued;
            bool attackPressed = attackPressQueued;
            jumpPressQueued = false;
            dashPressQueued = false;
            attackPressQueued = false;

            grounded = CheckGrounded();
            wallDir = grounded ? 0 : CheckWall();
            wallSliding = false;

            if (jumpBufferTimer > 0f) jumpBufferTimer -= dt;
            if (controlLockTimer > 0f) controlLockTimer -= dt;
            if (attackCooldownTimer > 0f) attackCooldownTimer -= dt;
            if (dashCooldownTimer > 0f) dashCooldownTimer -= dt;
            if (hurtTimer > 0f) hurtTimer -= dt;
            if (invulnTimer > 0f) invulnTimer -= dt;
            if (doubleJumpTimer > 0f) doubleJumpTimer -= dt;

            bool canControl = inputEnabled && !dead && (game == null || game.State == GameState.Playing);

            if (grounded && dashTimer <= 0f)
            {
                coyoteTimer = coyoteTime;
                if (!wasGrounded)
                {
                    airJumpsRemaining = Has(Equipment.Boots) ? 1 : 0;
                    airDashAvailable = Has(Equipment.Cloak);
                    pogoActive = false;
                    pogoTimer = 0f;
                }
                if (velocity.y <= 0.2f && attackTimer <= 0f && hurtTimer <= 0f && !pogoActive)
                {
                    safeTimer += dt;
                    if (safeTimer >= 0.2f) lastSafePos = transform.position;
                }
                else
                {
                    safeTimer = 0f;
                }
            }
            else
            {
                if (coyoteTimer > 0f) coyoteTimer -= dt;
                safeTimer = 0f;
            }

            if (!canControl)
            {
                if (dashTimer > 0f)
                {
                    dashTimer = 0f;
                    body.gravityScale = gravityScale;
                }
                pogoActive = false;
                attackTimer = 0f;
                if (velocity.y < -maxFallSpeed) velocity.y = -maxFallSpeed;
                if (hurtTimer <= 0f) velocity.x = Mathf.MoveTowards(velocity.x, 0f, 60f * dt);
                body.linearVelocity = velocity;
                wasGrounded = grounded;
                UpdatePlayerAnim();
                CheckKillPlane();
                return;
            }

            if (jumpPressed) jumpBufferTimer = jumpBufferTime;

            if (hurtTimer > 0f)
            {
                if (velocity.y < -maxFallSpeed) velocity.y = -maxFallSpeed;
                body.linearVelocity = velocity;
                wasGrounded = grounded;
                UpdatePlayerAnim();
                CheckKillPlane();
                return;
            }

            if (dashTimer > 0f)
            {
                dashTimer -= dt;
                velocity.x = dashDir * airDashSpeed;
                velocity.y = 0f;
                if (dashTimer <= 0f)
                {
                    body.gravityScale = gravityScale;
                    velocity.x = dashDir * moveSpeed;
                }
                body.linearVelocity = velocity;
                wasGrounded = grounded;
                UpdatePlayerAnim();
                CheckKillPlane();
                return;
            }

            if (controlLockTimer <= 0f && inputX != 0f) facing = inputX > 0f ? 1 : -1;

            if (dashPressed && Has(Equipment.Cloak) && !grounded && airDashAvailable && dashCooldownTimer <= 0f)
            {
                airDashAvailable = false;
                dashDir = inputX != 0f ? Mathf.Sign(inputX) : facing;
                facing = dashDir > 0f ? 1 : -1;
                dashTimer = airDashDuration;
                dashCooldownTimer = airDashDuration + airDashCooldown;
                body.gravityScale = 0f;
                velocity.x = dashDir * airDashSpeed;
                velocity.y = 0f;
                Play(Anim.Dash, true);
                if (game != null) game.PlaySfx(game.airDashSfx, 0.6f);
                body.linearVelocity = velocity;
                wasGrounded = grounded;
                UpdatePlayerAnim();
                CheckKillPlane();
                return;
            }

            if (controlLockTimer <= 0f) velocity.x = inputX * moveSpeed;

            if (jumpBufferTimer > 0f)
            {
                if (grounded || coyoteTimer > 0f)
                {
                    velocity.y = jumpSpeed;
                    grounded = false;
                    coyoteTimer = 0f;
                    jumpBufferTimer = 0f;
                    Play(Anim.Jump, true);
                    if (game != null) game.PlaySfxRandom(game.jumpSfx, 0.6f);
                }
                else if (wallDir != 0 && Has(Equipment.Gloves))
                {
                    velocity.y = wallJumpVerticalSpeed;
                    velocity.x = -wallDir * wallJumpHorizontalSpeed;
                    facing = wallDir > 0 ? -1 : 1;
                    controlLockTimer = wallJumpControlLock;
                    jumpBufferTimer = 0f;
                    Play(Anim.Jump, true);
                    if (game != null) game.PlaySfxRandom(game.wallJumpSfx, 0.6f);
                }
                else if (airJumpsRemaining > 0 && Has(Equipment.Boots))
                {
                    airJumpsRemaining--;
                    velocity.y = doubleJumpSpeed;
                    jumpBufferTimer = 0f;
                    doubleJumpTimer = 0.24f;
                    Play(Anim.DoubleJump, true);
                    if (game != null) game.PlaySfx(game.doubleJumpSfx, 0.6f);
                }
            }

            if (!grounded && wallDir != 0 && inputX == wallDir && Has(Equipment.Gloves) && controlLockTimer <= 0f && velocity.y < -wallSlideSpeed)
            {
                velocity.y = -wallSlideSpeed;
                wallSliding = true;
            }

            if (attackPressed && attackCooldownTimer <= 0f)
            {
                if (!grounded && downHeld && Has(Equipment.Greaves))
                {
                    pogoActive = true;
                    pogoTimer = pogoDuration;
                    attackCooldownTimer = pogoDuration + 0.1f;
                    velocity.x = 0f;
                    velocity.y = -pogoDiveSpeed;
                    Play(Anim.Kick, true);
                }
                else if (Has(Equipment.Sword))
                {
                    attackTimer = attackDuration;
                    attackCooldownTimer = attackCooldown;
                    Play(Anim.Attack, true);
                    if (game != null) game.PlaySfxRandom(game.swordSwingSfx, 0.5f);
                    TrySwordHit();
                }
            }

            if (pogoActive)
            {
                pogoTimer -= dt;
                velocity.x = 0f;
                velocity.y = -pogoDiveSpeed;
                if (TryPogoHit())
                {
                    pogoActive = false;
                    pogoTimer = 0f;
                    velocity.y = pogoBounceSpeed;
                    airJumpsRemaining = Has(Equipment.Boots) ? 1 : 0;
                    airDashAvailable = Has(Equipment.Cloak);
                    Play(Anim.Jump, true);
                }
                else if (pogoTimer <= 0f || grounded)
                {
                    pogoActive = false;
                    if (grounded) velocity.y = 0f;
                }
            }

            if (attackTimer > 0f) attackTimer -= dt;
            if (velocity.y < -maxFallSpeed) velocity.y = -maxFallSpeed;
            body.linearVelocity = velocity;
            wasGrounded = grounded;
            UpdatePlayerAnim();
            UpdateFootsteps(dt);
            CheckKillPlane();
        }

        private bool CheckGrounded()
        {
            Vector2 feet = (Vector2)transform.position + new Vector2(bodyCollider.offset.x, bodyCollider.offset.y - bodyCollider.size.y * 0.5f - 0.02f);
            return Physics2D.OverlapBox(feet, new Vector2(bodyCollider.size.x * 0.85f, 0.1f), 0f, groundMask) != null;
        }

        private int CheckWall()
        {
            Vector2 center = (Vector2)transform.position + new Vector2(bodyCollider.offset.x, bodyCollider.offset.y);
            Vector2 size = new Vector2(0.1f, bodyCollider.size.y * 0.7f);
            if (Physics2D.BoxCast(center, size, 0f, Vector2.right, 0.22f, groundMask).collider != null) return 1;
            if (Physics2D.BoxCast(center, size, 0f, Vector2.left, 0.22f, groundMask).collider != null) return -1;
            return 0;
        }

        private void CheckKillPlane()
        {
            if (dead) return;
            if (transform.position.y < killY)
            {
                invulnTimer = 0f;
                TakeHit(transform.position, 1, true);
            }
        }

        public void SetEquipment(Equipment value)
        {
            equipment = value;
            if (animator != null) animator.SetSwordEquipped(Has(Equipment.Sword));
            if (!Has(Equipment.Boots)) airJumpsRemaining = 0;
            if (!Has(Equipment.Cloak))
            {
                airDashAvailable = false;
                if (dashTimer > 0f)
                {
                    dashTimer = 0f;
                    body.gravityScale = gravityScale;
                }
            }
            if (!Has(Equipment.Sword)) attackTimer = 0f;
            if (!Has(Equipment.Greaves)) pogoActive = false;
        }

        public void StripEquipment(Equipment flag)
        {
            equipment &= ~flag;
            if (animator != null) animator.SetSwordEquipped(Has(Equipment.Sword));
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
            if (enabled) return;
            jumpBufferTimer = 0f;
            pogoActive = false;
            attackTimer = 0f;
            jumpPressQueued = false;
            dashPressQueued = false;
            attackPressQueued = false;
            if (dashTimer > 0f)
            {
                dashTimer = 0f;
                body.gravityScale = gravityScale;
            }
            Vector2 v = body.linearVelocity;
            body.linearVelocity = new Vector2(0f, Mathf.Min(v.y, 0f));
        }

        public void RevivePlayer(float x, float y, bool restoreHearts)
        {
            dead = false;
            if (restoreHearts) hearts = maxHearts;
            transform.position = new Vector3(x, y, 0f);
            body.linearVelocity = Vector2.zero;
            body.gravityScale = gravityScale;
            pogoActive = false;
            pogoTimer = 0f;
            dashTimer = 0f;
            dashCooldownTimer = 0f;
            attackTimer = 0f;
            attackCooldownTimer = 0f;
            hurtTimer = 0f;
            invulnTimer = 0.6f;
            controlLockTimer = 0f;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            safeTimer = 0f;
            jumpPressQueued = false;
            dashPressQueued = false;
            attackPressQueued = false;
            grounded = false;
            wasGrounded = false;
            wallDir = 0;
            wallSliding = false;
            doubleJumpTimer = 0f;
            facing = 1;
            lastSafePos = new Vector2(x, y);
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
                spriteRenderer.flipX = false;
                spriteRenderer.color = Color.white;
            }
            Play(Anim.Idle, true);
        }

        public void TakeHit(Vector2 sourcePosition, int damage, bool hazard)
        {
            if (dead || pogoActive || invulnTimer > 0f || (game != null && game.State != GameState.Playing)) return;
            hearts = Mathf.Max(0, hearts - damage);
            if (game != null) game.PlaySfx(game.hurtSfx, 0.7f, hearts <= 0 ? 0.78f : 1f);
            if (hearts <= 0)
            {
                dead = true;
                pogoActive = false;
                dashTimer = 0f;
                attackTimer = 0f;
                body.gravityScale = gravityScale;
                body.linearVelocity = new Vector2(0f, Mathf.Min(body.linearVelocity.y, 0f));
                Play(Anim.Down, true);
                if (game != null) game.SpawnPlayerDeath();
                if (spriteRenderer != null) spriteRenderer.enabled = false;
                if (!deathPending)
                {
                    deathPending = true;
                    deathTimer = game != null ? game.deathResetDelay : 1.1f;
                }
                return;
            }
            attackTimer = 0f;
            pogoActive = false;
            dashTimer = 0f;
            body.gravityScale = gravityScale;
            if (hazard)
            {
                transform.position = new Vector3(lastSafePos.x, lastSafePos.y + 0.02f, 0f);
                body.linearVelocity = Vector2.zero;
                hurtTimer = 0.18f;
                controlLockTimer = 0f;
                grounded = false;
                wasGrounded = false;
                safeTimer = 0f;
            }
            else
            {
                float dir = transform.position.x >= sourcePosition.x ? 1f : -1f;
                body.linearVelocity = new Vector2(dir * hurtKnockbackX, hurtKnockbackY);
                hurtTimer = 0.22f;
                controlLockTimer = 0.22f;
                grounded = false;
            }
            invulnTimer = hurtInvulnerability;
            Play(Anim.Hurt, true);
        }

        private void UpdatePlayerAnim()
        {
            if (spriteRenderer == null) return;
            Anim clip;
            if (dead) clip = Anim.Down;
            else if (hurtTimer > 0f) clip = Anim.Hurt;
            else if (pogoActive) clip = Anim.Kick;
            else if (attackTimer > 0f) clip = Anim.Attack;
            else if (dashTimer > 0f) clip = Anim.Dash;
            else if (!grounded) clip = AirClip();
            else if (Mathf.Abs(body.linearVelocity.x) > 0.4f) clip = Anim.Run;
            else clip = Anim.Idle;
            Play(clip);
            spriteRenderer.flipX = clip == Anim.WallCling ? wallDir > 0 : facing < 0;
        }

        private Anim AirClip()
        {
            if (wallSliding) return Anim.WallCling;
            if (doubleJumpTimer > 0f) return Anim.DoubleJump;
            return body.linearVelocity.y > 0.1f ? Anim.Jump : Anim.Fall;
        }

        private void UpdateFootsteps(float dt)
        {
            if (runSfxTimer > 0f) runSfxTimer -= dt;
            if (runSfxTimer > 0f || game == null || !grounded || attackTimer > 0f || pogoActive) return;
            if (Mathf.Abs(body.linearVelocity.x) < 1.5f) return;
            game.PlaySfxRandom(game.runSfx, 0.35f);
            runSfxTimer = Mathf.Max(0.08f, game.runSfxInterval);
        }

        private void Play(Anim clip, bool restart = false)
        {
            if (animator != null) animator.Play(clip, restart);
        }

        private void TrySwordHit()
        {
            if (game == null) return;
            Vector3 center = transform.position + new Vector3(facing * attackBoxForward, attackBoxCenterY, 0f);
            Bounds hit = new Bounds(center, new Vector3(attackBoxSize.x, attackBoxSize.y, 1f));
            game.HitEnemies(hit, false);
        }

        private bool TryPogoHit()
        {
            if (game == null) return false;
            Bounds hit = new Bounds(transform.position + new Vector3(0f, 0.1f, 0f), new Vector3(pogoBoxSize.x, pogoBoxSize.y, 1f));
            return game.HitEnemies(hit, true);
        }
    }
}
