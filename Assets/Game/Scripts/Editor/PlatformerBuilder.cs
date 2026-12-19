using System.Collections.Generic;
using System.IO;
using System.Linq;
using Barebones;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Barebones.EditorTools
{
    public static class PlatformerBuilder
    {
        private const string GameScenePath = "Assets/Scenes/01_Game.unity";
        private const string ArtFolder = "Assets/Game/Art/Platformer";
        private const string SheetPath = "Assets/Game/Resources/Marrow_SpriteSheet.png";
        private const string FontPath = "Assets/Imports/BeatEmUp_GameTemplate3D/Fonts/DCC - Ash.otf";
        private const string RootName = "Platformer";
        private const int GroundLayer = 6;
        private const int PlayerLayer = 7;

        private static readonly string[] LegacyRoots =
        {
            "LevelInit", "EnemyWaveSystem", "LevelColliders", "Environment", "Items", "PlayerSpawnPoint"
        };

        private static readonly Color PlatformColor = new Color32(107, 118, 168, 255);
        private static readonly Color FloorColor = new Color32(78, 88, 133, 255);
        private static readonly Color WallColor = new Color32(46, 53, 88, 255);
        private static readonly Color BackdropColor = new Color32(27, 23, 56, 255);
        private static readonly Color SpikeColor = new Color32(232, 93, 117, 255);
        private static readonly Color CameraBackground = new Color32(18, 16, 42, 255);

        private struct PlatformSpec
        {
            public string name;
            public float left, right, top, thickness;
            public PlatformSpec(string name, float left, float right, float top, float thickness = 0.4f)
            {
                this.name = name; this.left = left; this.right = right; this.top = top; this.thickness = thickness;
            }
        }

        private struct SpikeSpec
        {
            public string name;
            public float left, right, top, height;
            public SpikeSpec(string name, float left, float right, float top, float height)
            {
                this.name = name; this.left = left; this.right = right; this.top = top; this.height = height;
            }
        }

        private struct EnemySpec
        {
            public string name;
            public float x, y, range, speed;
            public EnemySpec(string name, float x, float y, float range, float speed)
            {
                this.name = name; this.x = x; this.y = y; this.range = range; this.speed = speed;
            }
        }

        private static readonly PlatformSpec[] Platforms =
        {
            new PlatformSpec("P01", -8.7f, -4.3f, 2.4f),
            new PlatformSpec("P02", -2.2f, 2.2f, 4.8f),
            new PlatformSpec("P03", 4.3f, 8.7f, 7.2f),
            new PlatformSpec("P04", -2.4f, 2.0f, 9.6f),
            new PlatformSpec("P05", -8.6f, -4.2f, 12.0f),
            new PlatformSpec("P06", -1.8f, 2.6f, 14.5f),
            new PlatformSpec("P07", 4.2f, 8.6f, 16.9f),
            new PlatformSpec("P08", -2.4f, 2.0f, 19.3f),
            new PlatformSpec("P09", -8.7f, -4.3f, 21.7f),
            new PlatformSpec("P10", -1.8f, 2.6f, 24.1f),
            new PlatformSpec("P11", 4.2f, 8.6f, 26.5f),
            new PlatformSpec("P12", -2.4f, 2.0f, 28.9f),
            new PlatformSpec("P13 Top Arena", -9.2f, -4.6f, 31.5f, 0.6f)
        };

        private static readonly SpikeSpec[] Spikes =
        {
            new SpikeSpec("Spikes Pit", 1.0f, 4.6f, -1.0f, 0.45f),
            new SpikeSpec("Spikes P03", 7.0f, 8.5f, 7.2f, 0.4f),
            new SpikeSpec("Spikes P09", -8.4f, -6.9f, 21.7f, 0.4f)
        };

        private static readonly EnemySpec[] EnemySpecs =
        {
            new EnemySpec("Enemy 01", 0f, 4.8f, 1.6f, 1.6f),
            new EnemySpec("Enemy 02", -6.4f, 12.0f, 1.6f, 1.8f),
            new EnemySpec("Enemy 03", 6.4f, 16.9f, 1.6f, 2.0f),
            new EnemySpec("Enemy 04", 0.4f, 24.1f, 1.6f, 2.2f)
        };

        private const float StartX = -1.5f;
        private const float StartY = 0.02f;
        private const float GatekeeperX = -6.9f;
        private const float GatekeeperY = 31.5f;

        private static Sprite whiteboxSprite;
        private static Sprite spikeSprite;
        private static Sprite gatekeeperSprite;
        private static Texture2D fishTexture;

        [MenuItem("Tools/Barebones/Platformer/Build In 01_Game")]
        public static void BuildInGameScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before building the platformer level.");
                return;
            }
            if (!File.Exists(GameScenePath))
            {
                Debug.LogError("Game scene not found at " + GameScenePath);
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            BuildInOpenScene();
        }

        [MenuItem("Tools/Barebones/Platformer/Build In Open Scene")]
        public static void BuildInOpenScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before building the platformer level.");
                return;
            }
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.isLoaded)
            {
                Debug.LogError("No scene is open.");
                return;
            }

            EnsureArt();
            ConfigureSheet(false);
            Texture2D sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(SheetPath);
            if (sheet == null) Debug.LogWarning("No Marrow sprite sheet at " + SheetPath + ".");
            Font hudFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);

            foreach (GameObject sceneRoot in scene.GetRootGameObjects().ToArray())
            {
                if (sceneRoot.name == RootName || sceneRoot.name == "Skeleton Sprite Overlay Bootstrap")
                {
                    Undo.DestroyObjectImmediate(sceneRoot);
                    continue;
                }
                if (LegacyRoots.Contains(sceneRoot.name) && sceneRoot.activeSelf)
                {
                    Undo.RecordObject(sceneRoot, "Park legacy template root");
                    sceneRoot.SetActive(false);
                }
            }

            GameObject root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Build platformer level");
            Transform rootTransform = root.transform;

            Transform tower = NewChild("Tower", rootTransform).transform;
            List<Transform> spikeTransforms = BuildTower(tower);
            Transform gatekeeper = tower.Find("Gatekeeper");

            GameObject playerGo = BuildPlayer(rootTransform);
            Rigidbody2D playerBody = playerGo.GetComponent<Rigidbody2D>();
            BoxCollider2D playerCollider = playerGo.GetComponent<BoxCollider2D>();
            SpriteRenderer playerRenderer = playerGo.GetComponentInChildren<SpriteRenderer>();
            PlayerController playerController = playerGo.AddComponent<PlayerController>();
            PlayerAnimator playerAnimator = playerGo.AddComponent<PlayerAnimator>();
            playerAnimator.useSpriteSheet = false;
            playerAnimator.targetRenderer = playerRenderer;
            playerAnimator.spriteSheet = sheet;
            playerController.body = playerBody;
            playerController.bodyCollider = playerCollider;
            playerController.spriteRenderer = playerRenderer;
            playerController.animator = playerAnimator;

            GameObject cameraGo = BuildCamera(rootTransform, playerGo.transform);
            Camera camera = cameraGo.GetComponent<Camera>();

            List<EnemyEntry> enemyEntries = new List<EnemyEntry>();
            Transform enemyRoot = NewChild("Enemies", rootTransform).transform;
            for (int i = 0; i < EnemySpecs.Length; i++)
            {
                EnemySpec spec = EnemySpecs[i];
                GameObject enemyGo = NewChild(spec.name, enemyRoot);
                enemyGo.transform.localPosition = new Vector3(spec.x, spec.y + 0.67f, 0f);
                enemyGo.transform.localScale = new Vector3(0.75f, 1.3f, 1f);
                SpriteRenderer sr = enemyGo.AddComponent<SpriteRenderer>();
                sr.sprite = whiteboxSprite;
                sr.sortingOrder = 5;
                sr.color = Color.white;
                enemyEntries.Add(new EnemyEntry { target = enemyGo.transform, patrolRange = spec.range, moveSpeed = spec.speed });
            }

            GameObject gameGo = NewChild("Game", rootTransform);
            Platformer game = gameGo.AddComponent<Platformer>();
            game.player = playerGo.transform;
            game.playerController = playerController;
            game.cameraTransform = cameraGo.transform;
            game.viewCamera = camera;
            game.gatekeeper = gatekeeper;
            game.enemies = enemyEntries.ToArray();
            game.spikes = spikeTransforms.ToArray();
            game.startX = StartX;
            game.startY = StartY;
            game.topTriggerY = GatekeeperY - 0.45f;
            game.topTriggerX = GatekeeperX;
            game.topTriggerHalfWidth = 2.6f;
            game.totalClimbs = 6;
            game.cameraVerticalOffset = 1.2f;
            game.cameraMinY = 4.2f;
            game.cameraMaxY = 28.4f;
            game.cameraSmoothTime = 0.12f;
            playerController.game = game;

            GameHud hud = gameGo.AddComponent<GameHud>();
            hud.game = game;
            hud.player = playerController;
            hud.hudFont = hudFont;
            hud.fishTexture = fishTexture;

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root;
            Debug.Log("Built the Bare Bones platformer in '" + scene.name + "'. Saved: " + saved + ".");
        }

        [MenuItem("Tools/Barebones/Platformer/Reimport Marrow Sprite Sheet")]
        public static void ReimportMarrowSheet()
        {
            ConfigureSheet(true);
            Debug.Log("Reimported Marrow sprite sheet.");
        }

        private static List<Transform> BuildTower(Transform tower)
        {
            GameObject backdrop = NewChild("Backdrop", tower);
            backdrop.transform.localPosition = new Vector3(0f, 16f, 0f);
            AddSprite(backdrop, whiteboxSprite, BackdropColor, -50, 24f, 42f);

            Transform structure = NewChild("Structure", tower).transform;
            CreateBlock("Floor Left", structure, -9.6f, 1.0f, 0f, 1.2f, FloorColor, -2, true);
            CreateBlock("Floor Right", structure, 4.6f, 9.6f, 0f, 1.2f, FloorColor, -2, true);
            CreateBlock("Pit Base", structure, 0.6f, 5.0f, -1.0f, 0.5f, WallColor, -3, true);
            CreateBlock("Wall Left", structure, -10.4f, -9.6f, 36f, 40f, WallColor, -5, true);
            CreateBlock("Wall Right", structure, 9.6f, 10.4f, 36f, 40f, WallColor, -5, true);

            Transform platformRoot = NewChild("Platforms", tower).transform;
            for (int i = 0; i < Platforms.Length; i++)
            {
                PlatformSpec p = Platforms[i];
                CreateBlock(p.name, platformRoot, p.left, p.right, p.top, p.thickness, PlatformColor, 0, true);
            }

            Transform spikeRoot = NewChild("Spikes", tower).transform;
            List<Transform> spikeTransforms = new List<Transform>();
            for (int i = 0; i < Spikes.Length; i++)
            {
                SpikeSpec s = Spikes[i];
                spikeTransforms.Add(CreateSpike(s.name, spikeRoot, s.left, s.right, s.top, s.height).transform);
            }

            GameObject gatekeeper = NewChild("Gatekeeper", tower);
            gatekeeper.transform.localPosition = new Vector3(GatekeeperX, GatekeeperY + 0.9f, 0f);
            gatekeeper.transform.localScale = new Vector3(1f, 1.8f, 1f);
            SpriteRenderer gatekeeperRenderer = gatekeeper.AddComponent<SpriteRenderer>();
            gatekeeperRenderer.sprite = whiteboxSprite;
            gatekeeperRenderer.sortingOrder = 3;
            gatekeeperRenderer.color = Color.white;
            return spikeTransforms;
        }

        private static GameObject BuildPlayer(Transform parent)
        {
            GameObject go = NewChild("Player", parent);
            go.transform.localPosition = new Vector3(StartX, StartY, 0f);
            go.layer = PlayerLayer;
            GameObject visual = NewChild("Visual", go.transform);
            visual.transform.localPosition = new Vector3(0f, 0.675f, 0f);
            visual.transform.localScale = new Vector3(0.5f, 1.35f, 1f);
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = whiteboxSprite;
            sr.sortingOrder = 10;
            sr.color = Color.white;
            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 3f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            BoxCollider2D collider = go.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.5f, 1.35f);
            collider.offset = new Vector2(0f, 0.675f);
            return go;
        }

        private static GameObject BuildCamera(Transform parent, Transform playerTarget)
        {
            GameObject go = NewChild("Platformer Camera", parent);
            go.tag = "MainCamera";
            go.transform.localPosition = new Vector3(0f, 4.2f, -10f);
            Camera camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = CameraBackground;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 50f;
            camera.depth = 0f;
            go.AddComponent<AudioListener>();
            return go;
        }

        private static GameObject NewChild(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static SpriteRenderer AddSprite(GameObject go, Sprite sprite, Color color, int sortingOrder, float scaleX, float scaleY)
        {
            go.transform.localScale = new Vector3(scaleX, scaleY, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        private static GameObject CreateBlock(string name, Transform parent, float left, float right, float topY, float height, Color color, int sortingOrder, bool collider)
        {
            GameObject go = NewChild(name, parent);
            go.transform.localPosition = new Vector3((left + right) * 0.5f, topY - height * 0.5f, 0f);
            AddSprite(go, whiteboxSprite, color, sortingOrder, right - left, height);
            go.layer = GroundLayer;
            if (collider)
            {
                BoxCollider2D box = go.AddComponent<BoxCollider2D>();
                box.size = Vector2.one;
            }
            return go;
        }

        private static GameObject CreateSpike(string name, Transform parent, float left, float right, float topY, float height)
        {
            GameObject go = NewChild(name, parent);
            go.transform.localPosition = new Vector3((left + right) * 0.5f, topY + height * 0.5f, 0f);
            AddSprite(go, spikeSprite, SpikeColor, 2, right - left, height / 0.5f);
            return go;
        }

        private static void EnsureArt()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Game/Art")) AssetDatabase.CreateFolder("Assets/Game", "Art");
            if (!AssetDatabase.IsValidFolder(ArtFolder))
            {
                AssetDatabase.CreateFolder("Assets/Game/Art", "Platformer");
                AssetDatabase.Refresh();
            }
            WritePngIfMissing(ArtFolder + "/Whitebox.png", BuildWhiteboxTexture());
            WritePngIfMissing(ArtFolder + "/Spike.png", BuildSpikeTexture());
            WritePngIfMissing(ArtFolder + "/Gatekeeper.png", BuildGatekeeperTexture());
            WritePngIfMissing(ArtFolder + "/Fish.png", BuildFishTexture());
            ConfigureSprite(ArtFolder + "/Whitebox.png", 16f, false, true);
            ConfigureSprite(ArtFolder + "/Spike.png", 16f, false, true);
            ConfigureSprite(ArtFolder + "/Gatekeeper.png", 32f, true, true);
            ConfigureSprite(ArtFolder + "/Fish.png", 16f, false, false);
            whiteboxSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/Whitebox.png");
            spikeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/Spike.png");
            gatekeeperSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/Gatekeeper.png");
            fishTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtFolder + "/Fish.png");
        }

        private static void WritePngIfMissing(string assetPath, Texture2D texture)
        {
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            if (!File.Exists(fullPath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
                File.WriteAllBytes(fullPath, texture.EncodeToPNG());
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }
            UnityEngine.Object.DestroyImmediate(texture);
        }

        private static void ConfigureSprite(string assetPath, float ppu, bool bottomPivot, bool asSprite)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            bool changed = false;
            TextureImporterType targetType = asSprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (importer.textureType != targetType) { importer.textureType = targetType; changed = true; }
            if (asSprite)
            {
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (!Mathf.Approximately(importer.spritePixelsPerUnit, ppu)) { importer.spritePixelsPerUnit = ppu; changed = true; }
                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                int alignment = (int)(bottomPivot ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
                if (settings.spriteAlignment != alignment) { settings.spriteAlignment = alignment; importer.SetTextureSettings(settings); changed = true; }
                if (settings.spriteMeshType != (int)SpriteMeshType.FullRect) { settings.spriteMeshType = (int)SpriteMeshType.FullRect; importer.SetTextureSettings(settings); changed = true; }
            }
            if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }
            if (changed) importer.SaveAndReimport();
        }

        [InitializeOnLoadMethod]
        private static void ConfigureSheetOnLoad()
        {
            ConfigureSheet(false);
        }

        private static void ConfigureSheet(bool force)
        {
            TextureImporter importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
            if (importer == null) return;
            bool needs = importer.textureType != TextureImporterType.Default || !importer.sRGBTexture || importer.alphaSource != TextureImporterAlphaSource.FromInput
                || !importer.alphaIsTransparency || importer.mipmapEnabled || !importer.isReadable || importer.filterMode != FilterMode.Point
                || importer.textureCompression != TextureImporterCompression.Uncompressed || importer.npotScale != TextureImporterNPOTScale.None || importer.wrapMode != TextureWrapMode.Clamp;
            if (!needs && !force) return;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.isReadable = true;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        private static Texture2D BuildWhiteboxTexture()
        {
            const int size = 16;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    byte value = (x == 0 || y == 0 || x == size - 1 || y == size - 1) ? (byte)196 : (byte)255;
                    pixels[y * size + x] = new Color32(value, value, value, 255);
                }
            return MakeTexture(size, size, pixels);
        }

        private static Texture2D BuildSpikeTexture()
        {
            const int width = 16, height = 8;
            Color32[] pixels = new Color32[width * height];
            for (int spike = 0; spike < 2; spike++)
            {
                int offsetX = spike * 8;
                for (int x = 0; x < 8; x++)
                {
                    int columnHeight = Mathf.Clamp(Mathf.RoundToInt((1f - Mathf.Abs(x - 3.5f) / 4f) * 8f), 2, 8);
                    for (int y = 0; y < columnHeight; y++) pixels[y * width + offsetX + x] = new Color32(255, 255, 255, 255);
                }
            }
            return MakeTexture(width, height, pixels);
        }

        private static Texture2D BuildGatekeeperTexture()
        {
            const int width = 32, height = 48;
            Color32 clear = new Color32(0, 0, 0, 0), gold = new Color32(255, 224, 140, 255), goldDim = new Color32(214, 170, 86, 255);
            Color32 ivory = new Color32(244, 235, 212, 255), eye = new Color32(22, 18, 40, 255), robe = new Color32(196, 192, 222, 255), robeDark = new Color32(126, 124, 168, 255);
            Color32[] pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float hx = (x - 16f) / 8f, hy = (y - 40f) / 2.8f;
                    float d = Mathf.Sqrt(hx * hx + hy * hy);
                    if (d >= 0.65f && d <= 1.05f) pixels[y * width + x] = gold;
                }
            for (int y = 0; y <= 27; y++)
            {
                int half = Mathf.RoundToInt(5f + (27 - y) / 27f * 6f);
                for (int x = 16 - half; x <= 16 + half; x++) pixels[y * width + x] = (x == 16 - half || x == 16 + half) ? robeDark : robe;
            }
            for (int y = 25; y <= 27; y++)
            {
                int half = Mathf.RoundToInt(5f + (27 - y) / 27f * 6f);
                for (int x = 16 - half + 1; x <= 16 + half - 1; x++) pixels[y * width + x] = goldDim;
            }
            for (int y = 3; y <= 24; y++) { pixels[y * width + 15] = gold; pixels[y * width + 16] = gold; }
            for (int y = 26; y <= 36; y++)
                for (int x = 11; x <= 21; x++)
                {
                    float dx = x - 16f, dy = y - 31f;
                    if (dx * dx + dy * dy <= 20.5f) pixels[y * width + x] = ivory;
                }
            for (int y = 31; y <= 32; y++)
            {
                for (int x = 13; x <= 14; x++) pixels[y * width + x] = eye;
                for (int x = 17; x <= 18; x++) pixels[y * width + x] = eye;
            }
            return MakeTexture(width, height, pixels);
        }

        private static Texture2D BuildFishTexture()
        {
            const int width = 24, height = 16;
            Color32 clear = new Color32(0, 0, 0, 0), orange = new Color32(255, 132, 50, 255), stripe = new Color32(220, 90, 36, 255);
            Color32 gold = new Color32(255, 220, 130, 255), fin = new Color32(232, 100, 40, 255), eye = new Color32(22, 18, 40, 255);
            Color32[] pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float bx = (x - 10f) / 6.5f, by = (y - 8f) / 4.2f;
                    if (bx * bx + by * by <= 1f)
                    {
                        Color32 c = orange;
                        if (x == 9 || x == 12) c = stripe;
                        if (y <= 6 && bx * bx + ((y - 7.5f) / 2.4f) * ((y - 7.5f) / 2.4f) <= 1f && x > 5 && x < 14) c = gold;
                        pixels[y * width + x] = c;
                    }
                    if (x >= 15 && x <= 23 && Mathf.Abs(y - 8f) <= (x - 15) / 8f * 6f) pixels[y * width + x] = fin;
                    if (y >= 12 && y <= 14 && x >= 8 && x <= 13 && Mathf.Abs(x - 10.5f) <= (15 - y)) pixels[y * width + x] = fin;
                }
            for (int y = 9; y <= 10; y++)
                for (int x = 6; x <= 7; x++) pixels[y * width + x] = eye;
            pixels[10 * width + 6] = new Color32(255, 255, 255, 255);
            return MakeTexture(width, height, pixels);
        }

        private static Texture2D MakeTexture(int width, int height, Color32[] pixels)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
