using System;
using System.Collections;
using UnityEngine;

namespace Barebones
{
    [Flags]
    public enum Equipment
    {
        None = 0,
        Boots = 1,
        Gloves = 2,
        Cloak = 4,
        Sword = 8,
        Greaves = 16,
        All = Boots | Gloves | Cloak | Sword | Greaves
    }

    public enum GameState
    {
        Playing,
        Dialogue,
        Fading,
        Won
    }

    public enum Anim
    {
        Idle = 0,
        Run = 1,
        Attack = 2,
        Kick = 3,
        Jump = 4,
        Hurt = 5,
        Guard = 6,
        Down = 7,
        Fall = 8,
        DoubleJump = 9,
        WallCling = 10
    }

    [Serializable]
    public struct EquipmentInfo
    {
        public Equipment flag;
        public string itemName;
        public string abilityName;

        public EquipmentInfo(Equipment flag, string itemName, string abilityName)
        {
            this.flag = flag;
            this.itemName = itemName;
            this.abilityName = abilityName;
        }
    }

    [Serializable]
    public class EnemyEntry
    {
        public Transform target;
        public float patrolRange = 1.6f;
        public float moveSpeed = 1.8f;
    }

    public static class EquipmentCatalog
    {
        public static readonly Equipment[] StripOrder =
        {
            Equipment.Cloak, Equipment.Greaves, Equipment.Gloves, Equipment.Sword, Equipment.Boots
        };

        public static readonly EquipmentInfo[] Items =
        {
            new EquipmentInfo(Equipment.Boots, "Second-Step Boots", "Double Jump"),
            new EquipmentInfo(Equipment.Gloves, "Grave-Grip Gloves", "Wall Jump"),
            new EquipmentInfo(Equipment.Cloak, "Tattered Air Cloak", "Air Dash"),
            new EquipmentInfo(Equipment.Sword, "Chipped Bone Sword", "Attack"),
            new EquipmentInfo(Equipment.Greaves, "Iron Greaves", "Down-Kick Pogo")
        };

        public static EquipmentInfo Info(Equipment flag)
        {
            for (int i = 0; i < Items.Length; i++)
            {
                if (Items[i].flag == flag) return Items[i];
            }
            return new EquipmentInfo(Equipment.None, "Nothing", "Bare Bones");
        }

        public static Equipment NextToStrip(Equipment owned)
        {
            for (int i = 0; i < StripOrder.Length; i++)
            {
                if ((owned & StripOrder[i]) != 0) return StripOrder[i];
            }
            return Equipment.None;
        }

        public static int OwnedCount(Equipment owned)
        {
            int count = 0;
            for (int i = 0; i < Items.Length; i++)
            {
                if ((owned & Items[i].flag) != 0) count++;
            }
            return count;
        }
    }

    [DisallowMultipleComponent]
    public sealed class Platformer : MonoBehaviour
    {
        [Header("Scene References")]
        public Transform player;
        public PlayerController playerController;
        public Transform cameraTransform;
        public Camera viewCamera;
        public Transform gatekeeper;
        public EnemyEntry[] enemies;
        public Transform[] spikes;

        [Header("Level Flow")]
        public float startX = -1.5f;
        public float startY = 0.02f;
        public float topTriggerY = 31.05f;
        public float topTriggerX = -6.9f;
        public float topTriggerHalfWidth = 2.6f;
        public float fadeDuration = 0.35f;
        public float deathResetDelay = 1.1f;
        public int totalClimbs = 6;

        [Header("Camera")]
        public float cameraVerticalOffset = 1.2f;
        public float cameraMinY = 2.6f;
        public float cameraMaxY = 28.4f;
        public float cameraMinX = -9.6f;
        public float cameraMaxX = 9.6f;
        public float cameraSmoothTime = 0.12f;

        [Header("Music")]
        public AudioSource musicSource;
        public AudioClip[] waveMusic;
        public AudioClip titleMusic;
        [Range(0f, 1f)] public float musicVolume = 0.7f;

        private const float CharsPerSecond = 46f;

        private GameState state;
        private int climb;

        private Vector3[] enemyStart;
        private int[] enemyDir;
        private bool[] enemyAlive;
        private Bounds[] spikeBounds;
        private Vector3 cameraVelocity;

        private string[] dialogueLines = new string[0];
        private int dialogueIndex;
        private float dialogueLineTimer;
        private Action onDialogueComplete;
        private float fadeAlpha;
        private float toastTimer;
        private string toastText = "";

        public GameState State { get { return state; } }
        public int Climb { get { return climb; } }
        public int TotalClimbs { get { return totalClimbs; } }
        public float FadeAlpha { get { return fadeAlpha; } }
        public string ToastText { get { return toastText; } }
        public float ToastTimer { get { return toastTimer; } }
        public int DialogueIndex { get { return dialogueIndex; } }
        public int DialogueLineCount { get { return Mathf.Max(1, dialogueLines.Length); } }
        public bool DialogueLineFullyRevealed { get { return DialogueLine.Length == 0 || dialogueLineTimer * CharsPerSecond >= DialogueLine.Length; } }
        public string DialogueVisibleText
        {
            get
            {
                string line = DialogueLine;
                return line.Substring(0, Mathf.Clamp(Mathf.FloorToInt(dialogueLineTimer * CharsPerSecond), 0, line.Length));
            }
        }

        private string DialogueLine
        {
            get { return dialogueLines.Length == 0 ? "" : dialogueLines[Mathf.Clamp(dialogueIndex, 0, dialogueLines.Length - 1)]; }
        }

        private void Awake()
        {
            if (playerController == null && player != null) playerController = player.GetComponent<PlayerController>();
            if (player == null && playerController != null) player = playerController.transform;
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            if (viewCamera == null && cameraTransform != null) viewCamera = cameraTransform.GetComponent<Camera>();
            if (playerController != null) playerController.Died += OnPlayerDied;

            int count = enemies != null ? enemies.Length : 0;
            enemyStart = new Vector3[count];
            enemyDir = new int[count];
            enemyAlive = new bool[count];
            for (int i = 0; i < count; i++)
            {
                if (enemies[i] == null || enemies[i].target == null) continue;
                enemyStart[i] = enemies[i].target.position;
                enemyDir[i] = 1;
                enemyAlive[i] = true;
            }

            if (spikes != null)
            {
                spikeBounds = new Bounds[spikes.Length];
                for (int i = 0; i < spikes.Length; i++)
                {
                    Transform s = spikes[i];
                    if (s == null) continue;
                    Vector3 scale = s.lossyScale;
                    float w = scale.x;
                    float h = scale.y * 0.5f;
                    spikeBounds[i] = new Bounds(s.position + new Vector3(0f, -h * 0.05f, 0f), new Vector3(w * 0.94f, h * 0.85f, 1f));
                }
            }

            climb = 1;
            state = GameState.Playing;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            if (playerController != null) playerController.RevivePlayer(startX, startY, true);
            SnapCamera();
            ShowToast("Climb the spire. Reach the gatekeeper at the top.", 4f);
            PlayWaveMusic(climb);
        }

        private void OnDestroy()
        {
            if (playerController != null) playerController.Died -= OnPlayerDied;
        }

        private void OnPlayerDied()
        {
            if (state != GameState.Playing) return;
            StartCoroutine(FadeResetRoutine(ResetAfterDeath));
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (toastTimer > 0f) toastTimer -= Time.unscaledDeltaTime;

            if (state == GameState.Playing)
            {
                if (playerController != null && !playerController.IsDead && playerController.IsGrounded && player != null
                    && player.position.y >= topTriggerY && Mathf.Abs(player.position.x - topTriggerX) <= topTriggerHalfWidth)
                {
                    BeginGatekeeper();
                }
            }
            else if (state == GameState.Dialogue)
            {
                dialogueLineTimer += Time.unscaledDeltaTime;
                if (AdvancePressed()) AdvanceDialogue();
            }
            else if (state == GameState.Won)
            {
                if (Input.GetKeyDown(KeyCode.R)) StartCoroutine(FadeResetRoutine(RestartFromScratch));
            }

            UpdateEnemies(dt);
            UpdateSpikes();
        }

        private void LateUpdate()
        {
            if (cameraTransform == null || player == null) return;
            cameraTransform.position = Vector3.SmoothDamp(cameraTransform.position, CameraTarget(), ref cameraVelocity, cameraSmoothTime);
        }

        private Vector3 CameraTarget()
        {
            float halfHeight = viewCamera != null ? viewCamera.orthographicSize : 3.4f;
            float halfWidth = viewCamera != null ? halfHeight * Mathf.Max(0.1f, viewCamera.aspect) : halfHeight * 16f / 9f;
            float minX = cameraMinX + halfWidth;
            float maxX = cameraMaxX - halfWidth;
            float x = minX <= maxX ? Mathf.Clamp(player.position.x, minX, maxX) : (cameraMinX + cameraMaxX) * 0.5f;
            float y = Mathf.Clamp(player.position.y + cameraVerticalOffset, cameraMinY, cameraMaxY);
            return new Vector3(x, y, cameraTransform.position.z);
        }

        private void SnapCamera()
        {
            if (cameraTransform == null || player == null) return;
            cameraTransform.position = CameraTarget();
            cameraVelocity = Vector3.zero;
        }

        private void UpdateEnemies(float dt)
        {
            if (enemies == null || state != GameState.Playing) return;
            for (int i = 0; i < enemies.Length; i++)
            {
                if (!enemyAlive[i] || enemies[i] == null || enemies[i].target == null) continue;
                Transform t = enemies[i].target;
                float left = enemyStart[i].x - enemies[i].patrolRange;
                float right = enemyStart[i].x + enemies[i].patrolRange;
                Vector3 p = t.position;
                p.x += (enemyDir[i] > 0 ? 1f : -1f) * enemies[i].moveSpeed * dt;
                if (p.x >= right) { p.x = right; enemyDir[i] = -1; }
                else if (p.x <= left) { p.x = left; enemyDir[i] = 1; }
                t.position = p;
                if (playerController != null && !playerController.IsDead && playerController.HurtBounds.Intersects(EnemyHurtBounds(i)))
                {
                    playerController.TakeHit(t.position, 1, false);
                }
            }
        }

        private Bounds EnemyHurtBounds(int index)
        {
            Vector3 center = enemies[index].target.position;
            return new Bounds(center, new Vector3(0.55f, 1.3f, 1f));
        }

        public bool HitEnemies(Bounds hit, bool firstOnly)
        {
            if (enemies == null) return false;
            bool any = false;
            for (int i = 0; i < enemies.Length; i++)
            {
                if (!enemyAlive[i] || enemies[i] == null || enemies[i].target == null) continue;
                if (!EnemyHurtBounds(i).Intersects(hit)) continue;
                DefeatEnemy(i);
                any = true;
                if (firstOnly) return true;
            }
            return any;
        }

        private void DefeatEnemy(int index)
        {
            enemyAlive[index] = false;
            if (enemies[index].target != null) enemies[index].target.gameObject.SetActive(false);
        }

        private void ResetEnemies()
        {
            if (enemies == null) return;
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] == null || enemies[i].target == null) continue;
                enemyAlive[i] = true;
                enemyDir[i] = 1;
                enemies[i].target.position = enemyStart[i];
                enemies[i].target.gameObject.SetActive(true);
            }
        }

        private void UpdateSpikes()
        {
            if (spikeBounds == null || state != GameState.Playing || playerController == null || playerController.IsDead) return;
            Bounds hb = playerController.HurtBounds;
            for (int i = 0; i < spikeBounds.Length; i++)
            {
                if (hb.Intersects(spikeBounds[i]))
                {
                    playerController.TakeHit(spikeBounds[i].center, 1, true);
                    return;
                }
            }
        }

        private static bool AdvancePressed()
        {
            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)
                || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.E)
                || Input.GetMouseButtonDown(0);
        }

        private void BeginGatekeeper()
        {
            state = GameState.Dialogue;
            dialogueIndex = 0;
            dialogueLineTimer = 0f;
            if (playerController != null) playerController.SetInputEnabled(false);
            if (playerController != null && playerController.Equipment != Equipment.None)
            {
                dialogueLines = new[]
                {
                    "Another one crawls out of the bone sea.",
                    "You stand before the gate carrying far too much baggage.",
                    "Nothing heavy may pass. Leave something behind, and climb again."
                };
                onDialogueComplete = ConcludeWithLoss;
            }
            else
            {
                dialogueLines = new[]
                {
                    "You return with nothing at all.",
                    "No armor. No weapon. No borrowed power.",
                    "Bare bones. Only bone. You may pass."
                };
                onDialogueComplete = ConcludeWithAscension;
            }
        }

        private void AdvanceDialogue()
        {
            if (state != GameState.Dialogue) return;
            if (!DialogueLineFullyRevealed)
            {
                dialogueLineTimer = 999f;
                return;
            }
            dialogueIndex++;
            dialogueLineTimer = 0f;
            if (dialogueIndex >= dialogueLines.Length)
            {
                Action callback = onDialogueComplete;
                onDialogueComplete = null;
                if (callback != null) callback();
            }
        }

        private void ConcludeWithLoss()
        {
            Equipment stripped = playerController != null ? EquipmentCatalog.NextToStrip(playerController.Equipment) : Equipment.None;
            if (stripped == Equipment.None)
            {
                ConcludeWithAscension();
                return;
            }
            playerController.StripEquipment(stripped);
            climb++;
            EquipmentInfo info = EquipmentCatalog.Info(stripped);
            string message = "Lost " + info.itemName + " (" + info.abilityName + ").  Climb " + climb + " of " + totalClimbs + ".";
            StartCoroutine(FadeResetRoutine(() => ResetClimb(message)));
        }

        private void ConcludeWithAscension()
        {
            state = GameState.Won;
            if (playerController != null) playerController.SetInputEnabled(false);
            PlayTitleMusic();
        }

        private IEnumerator FadeResetRoutine(Action midpointAction)
        {
            state = GameState.Fading;
            if (playerController != null) playerController.SetInputEnabled(false);
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                fadeAlpha = Mathf.Clamp01(t / fadeDuration);
                yield return null;
            }
            fadeAlpha = 1f;
            if (midpointAction != null) midpointAction();
            yield return null;
            t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                fadeAlpha = 1f - Mathf.Clamp01(t / fadeDuration);
                yield return null;
            }
            fadeAlpha = 0f;
            state = GameState.Playing;
            if (playerController != null) playerController.SetInputEnabled(true);
        }

        private void ResetClimb(string message)
        {
            if (playerController != null)
            {
                playerController.SetEquipment(playerController.Equipment);
                playerController.RevivePlayer(startX, startY, true);
            }
            ResetEnemies();
            SnapCamera();
            ShowToast(message, 5f);
            PlayWaveMusic(climb);
        }

        private void ResetAfterDeath()
        {
            if (playerController != null)
            {
                playerController.SetEquipment(playerController.Equipment);
                playerController.RevivePlayer(startX, startY, true);
            }
            ResetEnemies();
            SnapCamera();
            ShowToast("You crumble... and rise at the bottom.  Climb " + climb + " of " + totalClimbs + ".", 4.5f);
            PlayWaveMusic(climb);
        }

        private void RestartFromScratch()
        {
            if (playerController != null)
            {
                playerController.SetEquipment(Equipment.All);
                playerController.RevivePlayer(startX, startY, true);
            }
            climb = 1;
            ResetEnemies();
            SnapCamera();
            ShowToast("Climb the spire. Reach the gatekeeper at the top.", 4f);
            PlayWaveMusic(climb);
        }

        private void PlayWaveMusic(int wave)
        {
            if (waveMusic == null || waveMusic.Length == 0) return;
            PlayMusicClip(waveMusic[Mathf.Clamp(wave - 1, 0, waveMusic.Length - 1)]);
        }

        private void PlayTitleMusic()
        {
            PlayMusicClip(titleMusic);
        }

        private void PlayMusicClip(AudioClip clip)
        {
            if (musicSource == null || clip == null) return;
            if (musicSource.clip == clip && musicSource.isPlaying) return;
            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }

        private void ShowToast(string message, float seconds)
        {
            toastText = message;
            toastTimer = seconds;
        }
    }
}
