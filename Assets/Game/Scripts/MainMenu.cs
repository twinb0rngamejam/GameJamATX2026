using UnityEngine;
using UnityEngine.SceneManagement;

namespace Barebones
{
    [DisallowMultipleComponent]
    public sealed class MainMenu : MonoBehaviour
    {
        [Header("Scene References")]
        public AudioSource musicSource;
        public AudioClip titleMusic;

        [Header("Menu")]
        public string gameScene = "01_Game";
        [Range(0f, 1f)] public float musicVolume = 0.7f;

        private GUIStyle titleStyle;
        private GUIStyle promptStyle;
        private GUIStyle smallStyle;
        private float styleScale = -1f;
        private bool starting;

        private void Awake()
        {
            if (musicSource == null) musicSource = GetComponent<AudioSource>();
            if (musicSource == null || titleMusic == null) return;
            musicSource.clip = titleMusic;
            musicSource.loop = true;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }

        private void Update()
        {
            if (starting) return;
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)
                || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.E)
                || Input.GetMouseButtonDown(0))
            {
                starting = true;
                SceneManager.LoadScene(gameScene);
            }
        }

        private void OnGUI()
        {
            float scale = Mathf.Max(1f, Screen.height / 720f);
            EnsureStyles(scale);
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;

            GUI.Label(new Rect(cx - 420f * scale, cy - 160f * scale, 840f * scale, 130f * scale), "Eskullate", titleStyle);
            GUI.Label(new Rect(cx - 320f * scale, cy + 4f * scale, 640f * scale, 36f * scale), "PRESS SPACE / ENTER / CLICK TO START", promptStyle);
            GUI.Label(new Rect(cx - 320f * scale, Screen.height - 54f * scale, 640f * scale, 24f * scale), "A / D  MOVE     SPACE / W  JUMP", smallStyle);
        }

        private void EnsureStyles(float scale)
        {
            if (titleStyle != null && Mathf.Approximately(styleScale, scale)) return;
            styleScale = scale;
            titleStyle = MakeStyle(Mathf.RoundToInt(72f * scale), TextAnchor.MiddleCenter);
            promptStyle = MakeStyle(Mathf.RoundToInt(18f * scale), TextAnchor.MiddleCenter);
            smallStyle = MakeStyle(Mathf.RoundToInt(14f * scale), TextAnchor.MiddleCenter);
        }

        private static GUIStyle MakeStyle(int size, TextAnchor anchor)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.fontSize = size;
            style.alignment = anchor;
            style.padding = new RectOffset(0, 0, 0, 0);
            style.margin = new RectOffset(0, 0, 0, 0);
            return style;
        }
    }
}
