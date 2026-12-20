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

        private static readonly Color Gold = new Color32(255, 200, 96, 255);
        private static readonly Color Ivory = new Color32(244, 235, 212, 255);
        private static readonly Color Dim = new Color(0.68f, 0.67f, 0.76f, 0.62f);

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

            Label(new Rect(cx - 420f * scale + 3f * scale, cy - 160f * scale + 3f * scale, 840f * scale, 130f * scale), "Eskullate", titleStyle, new Color(0f, 0f, 0f, 0.8f));
            Label(new Rect(cx - 420f * scale, cy - 160f * scale, 840f * scale, 130f * scale), "Eskullate", titleStyle, Gold);

            Color prompt = Ivory;
            prompt.a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.2f);
            Label(new Rect(cx - 320f * scale, cy + 4f * scale, 640f * scale, 36f * scale), "PRESS SPACE / ENTER / CLICK TO START", promptStyle, prompt);

            Label(new Rect(cx - 320f * scale, Screen.height - 54f * scale, 640f * scale, 24f * scale), "A / D  MOVE     SPACE / W  JUMP", smallStyle, Dim);
        }

        private void EnsureStyles(float scale)
        {
            if (titleStyle != null && Mathf.Approximately(styleScale, scale)) return;
            styleScale = scale;
            titleStyle = MakeStyle(Mathf.RoundToInt(88f * scale), FontStyle.Bold, TextAnchor.MiddleCenter);
            promptStyle = MakeStyle(Mathf.RoundToInt(18f * scale), FontStyle.Bold, TextAnchor.MiddleCenter);
            smallStyle = MakeStyle(Mathf.RoundToInt(13f * scale), FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private static GUIStyle MakeStyle(int size, FontStyle fontStyle, TextAnchor anchor)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.fontSize = size;
            style.fontStyle = fontStyle;
            style.alignment = anchor;
            style.padding = new RectOffset(0, 0, 0, 0);
            style.margin = new RectOffset(0, 0, 0, 0);
            return style;
        }

        private static void Label(Rect rect, string text, GUIStyle style, Color color)
        {
            Color previous = GUI.contentColor;
            GUI.contentColor = color;
            GUI.Label(rect, text, style);
            GUI.contentColor = previous;
        }
    }
}
