using LittleBag.Collectibles;
using LittleBag.Player;
using UnityEngine;
using UnityEngine.UI;

namespace LittleBag.Systems
{
    /// <summary>
    /// Собирает большой игровой срез «Газон» прямо в рантайме: землю с провалами,
    /// площадки на разных высотах, стебли для лазанья, много сборов, лужу-опасность,
    /// HUD и в конце — пенёк-домик, который можно достраивать (HouseBuilder).
    ///
    /// Использование: пустой GameObject → повесить этот скрипт → перетащить спрайты → Play.
    /// Когда захочешь — можно расставить всё руками в сцене, а скрипт удалить.
    /// </summary>
    public class LevelBootstrap : MonoBehaviour
    {
        [Header("Спрайты (из Assets/Art/Sprites)")]
        public Sprite bugSprite;
        public Sprite groundSprite;
        public Sprite dewdropSprite;
        public Sprite seedSprite;
        public Sprite leafSprite;
        public Sprite flowerSprite;
        public Sprite stumpSprite; // пенёк-домик (stump_home)

        [Header("Внешний вид")]
        public Color skyColor = new Color(0.69f, 0.86f, 0.93f);
        public float cameraSize = 5f;
        public float tileSize = 1f;

        // встроенные слои Unity, чтобы не настраивать руками:
        private const int LayerDefault = 0;       // земля и площадки
        private const int LayerIgnoreRaycast = 2; // жук (исключаем из проверки земли)
        private const int LayerWater = 4;         // стебли (climbable)

        private Transform _worldRoot;
        private float _levelMinX = -12f;
        private float _levelMaxX = 60f;

        private void Start()
        {
            _worldRoot = new GameObject("World").transform;
            EnsureGameManager(new Vector3(-10f, 1.5f, 0f));

            BuildLevelGeometry();
            var player = BuildPlayer(new Vector3(-10f, 1.5f, 0f));
            SetupCamera(player.transform);
            BuildCollectibles();
            BuildCheckpoints();
            BuildHazards();
            BuildHouse(new Vector3(52f, 0f, 0f));
            BuildHud();
        }

        // ---------- Геометрия уровня: сегменты, провалы, площадки, лестницы, стебли ----------
        private void BuildLevelGeometry()
        {
            // Земля с провалами (между сегментами надо перепрыгивать)
            BuildGround(-12f, 2f, 0f);
            BuildGround(4f, 14f, 0f);
            BuildGround(17f, 30f, 0f);
            BuildGround(33f, 44f, 0f);
            BuildGround(47f, 60f, 0f);   // финальная зона с домиком

            // Парящие площадки на разной высоте
            BuildPlatform(8f, 3f, 2.4f);
            BuildPlatform(12f, 2.5f, 4.2f);
            BuildPlatform(21f, 2.5f, 1.8f);   // ступень
            BuildPlatform(24f, 2.5f, 3.4f);   // ступень выше
            BuildPlatform(27f, 2.5f, 5.0f);   // вершина горки
            BuildPlatform(38f, 3f, 2.6f);

            // Стебли для лазанья (механика climb): ведут на высокие площадки
            BuildStem(30.5f, 0f, 5.2f);   // к вершине над сегментом 17..30
            BuildStem(44.5f, 0f, 3.0f);   // на площадку 38 области
            // площадки-«насесты» на вершинах стеблей, чтобы было куда встать
            BuildPlatform(30.5f, 2f, 5.2f);
            BuildPlatform(44.5f, 2f, 3.0f);
        }

        private void BuildGround(float xStart, float xEnd, float topY)
        {
            float width = xEnd - xStart;
            float centerX = (xStart + xEnd) / 2f;

            var ground = new GameObject("Ground");
            ground.layer = LayerDefault;
            ground.transform.SetParent(_worldRoot);
            ground.transform.position = new Vector3(centerX, topY - 0.5f, 0f);
            var box = ground.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, 1f);

            TileVisual(ground.transform, xStart, xEnd, topY, 0);
        }

        private void BuildPlatform(float centerX, float width, float topY)
        {
            var plat = new GameObject("Platform");
            plat.layer = LayerDefault;
            plat.transform.SetParent(_worldRoot);
            plat.transform.position = new Vector3(centerX, topY - 0.25f, 0f);
            var box = plat.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, 0.5f);

            TileVisual(plat.transform, centerX - width / 2f, centerX + width / 2f, topY, 2);
        }

        private void TileVisual(Transform parent, float xStart, float xEnd, float topY, int sortOrder)
        {
            if (groundSprite == null) return;
            float spriteWorld = groundSprite.bounds.size.x;
            float scale = tileSize / Mathf.Max(0.0001f, spriteWorld);
            int count = Mathf.CeilToInt((xEnd - xStart) / tileSize) + 1;
            for (int i = 0; i < count; i++)
            {
                float x = xStart + i * tileSize;
                if (x > xEnd + 0.01f) break;
                var t = new GameObject("Tile");
                t.transform.SetParent(parent);
                t.transform.position = new Vector3(x, topY, 0.1f);
                t.transform.localScale = Vector3.one * scale;
                var sr = t.AddComponent<SpriteRenderer>();
                sr.sprite = groundSprite;
                sr.sortingOrder = sortOrder;
            }
        }

        private void BuildStem(float x, float baseY, float height)
        {
            var stem = new GameObject("Stem");
            stem.layer = LayerWater; // climbable
            stem.transform.SetParent(_worldRoot);
            stem.transform.position = new Vector3(x, baseY + height / 2f, 0f);

            var col = stem.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.6f, height);

            // визуал: зелёный стебель из тайла, растянутый и подкрашенный
            if (groundSprite != null)
            {
                var vis = new GameObject("StemVisual");
                vis.transform.SetParent(stem.transform);
                vis.transform.localPosition = Vector3.zero;
                var sr = vis.AddComponent<SpriteRenderer>();
                sr.sprite = groundSprite;
                sr.color = new Color(0.45f, 0.7f, 0.35f);
                sr.sortingOrder = 1;
                vis.transform.localScale = new Vector3(
                    0.35f / groundSprite.bounds.size.x,
                    height / groundSprite.bounds.size.y, 1f);
            }

            // листики на вершине стебля
            if (leafSprite != null)
            {
                var leaf = new GameObject("StemTop");
                leaf.transform.SetParent(stem.transform);
                leaf.transform.localPosition = new Vector3(0f, height / 2f, 0f);
                var sr = leaf.AddComponent<SpriteRenderer>();
                sr.sprite = leafSprite;
                sr.sortingOrder = 2;
                leaf.transform.localScale = Vector3.one * (0.8f / leafSprite.bounds.size.y);
            }
        }

        // ---------- Системы ----------
        private void EnsureGameManager(Vector3 spawn)
        {
            if (GameManager.Instance == null)
                new GameObject("GameManager").AddComponent<GameManager>();
            GameManager.Instance.SetCheckpoint(spawn);
        }

        // ---------- Жук ----------
        private BugController2D BuildPlayer(Vector3 pos)
        {
            var player = new GameObject("Bug");
            player.tag = "Player";
            player.layer = LayerIgnoreRaycast;
            player.transform.position = pos;

            var rb = player.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = player.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.8f, 0.7f);

            var spriteGo = new GameObject("Sprite");
            spriteGo.transform.SetParent(player.transform);
            spriteGo.transform.localPosition = Vector3.zero;
            var sr = spriteGo.AddComponent<SpriteRenderer>();
            sr.sprite = bugSprite;
            sr.sortingOrder = 10;
            if (bugSprite != null)
                spriteGo.transform.localScale = Vector3.one * (1.1f / bugSprite.bounds.size.y);

            var gc = new GameObject("GroundCheck");
            gc.transform.SetParent(player.transform);
            gc.transform.localPosition = new Vector3(0f, -0.4f, 0f);

            var ctrl = player.AddComponent<BugController2D>();
            ctrl.groundCheck = gc.transform;
            ctrl.groundLayer = 1 << LayerDefault;
            ctrl.groundCheckRadius = 0.18f;
            ctrl.climbableLayer = 1 << LayerWater;

            var anim = spriteGo.AddComponent<BugSpriteAnimator>();
            anim.controller = ctrl;
            if (bugSprite != null) anim.idleFrames = new[] { bugSprite };

            return ctrl;
        }

        // ---------- Камера ----------
        private void SetupCamera(Transform target)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = cameraSize;
            cam.backgroundColor = skyColor;
            cam.clearFlags = CameraClearFlags.SolidColor;

            var follow = cam.GetComponent<CameraFollow2D>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow2D>();
            follow.target = target;
            follow.offset = new Vector3(2f, 1.5f, -10f);
            follow.useBounds = true;
            follow.minBounds = new Vector2(_levelMinX + 8f, 2.5f);
            follow.maxBounds = new Vector2(_levelMaxX - 8f, 6f);
        }

        // ---------- Сборы ----------
        private void BuildCollectibles()
        {
            // росинки — дорожки по земле и на площадках (главная «валюта»)
            float[] dewX = { -9f, -7.5f, -6f, -4.5f, 5f, 6.5f, 18f, 19.5f, 34f, 35.5f, 48f, 49.5f };
            foreach (var x in dewX)
                SpawnCollectible(dewdropSprite, ResourceType.DewDrop, new Vector3(x, 1.2f, 0f), 0.5f);
            // росинки на парящих площадках
            SpawnCollectible(dewdropSprite, ResourceType.DewDrop, new Vector3(8f, 3.1f, 0f), 0.5f);
            SpawnCollectible(dewdropSprite, ResourceType.DewDrop, new Vector3(12f, 4.9f, 0f), 0.5f);
            SpawnCollectible(dewdropSprite, ResourceType.DewDrop, new Vector3(38f, 3.3f, 0f), 0.5f);

            // семена — чуть труднее достать
            SpawnCollectible(seedSprite, ResourceType.Seed, new Vector3(21f, 2.6f, 0f), 0.55f);
            SpawnCollectible(seedSprite, ResourceType.Seed, new Vector3(24f, 4.2f, 0f), 0.55f);
            SpawnCollectible(seedSprite, ResourceType.Seed, new Vector3(40f, 1.3f, 0f), 0.55f);

            // листья — награда за вершины и лазанье
            SpawnCollectible(leafSprite, ResourceType.Leaf, new Vector3(27f, 5.8f, 0f), 0.65f);   // вершина горки
            SpawnCollectible(leafSprite, ResourceType.Leaf, new Vector3(30.5f, 5.4f, 0f), 0.65f); // верх стебля
            SpawnCollectible(leafSprite, ResourceType.Leaf, new Vector3(44.5f, 3.2f, 0f), 0.65f); // верх стебля 2
            SpawnCollectible(leafSprite, ResourceType.Leaf, new Vector3(13f, 1.3f, 0f), 0.65f);
        }

        private void SpawnCollectible(Sprite sprite, ResourceType type, Vector3 pos, float worldSize)
        {
            if (sprite == null) return;
            var go = new GameObject($"Collectible_{type}");
            go.transform.SetParent(_worldRoot);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 5;
            float h = sprite.bounds.size.y;
            go.transform.localScale = Vector3.one * (worldSize / Mathf.Max(0.0001f, h));
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.5f * h / Mathf.Max(0.0001f, worldSize);

            var c = go.AddComponent<Collectible>();
            c.type = type;
            c.amount = 1;
            go.AddComponent<Bobbing>();
        }

        // ---------- Чекпоинты ----------
        private void BuildCheckpoints()
        {
            SpawnCheckpoint(new Vector3(10f, 0.7f, 0f));
            SpawnCheckpoint(new Vector3(28f, 0.7f, 0f));
            SpawnCheckpoint(new Vector3(42f, 0.7f, 0f));
        }

        private void SpawnCheckpoint(Vector3 pos)
        {
            var go = new GameObject("Checkpoint_Flower");
            go.transform.SetParent(_worldRoot);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = flowerSprite;
            sr.sortingOrder = 4;
            if (flowerSprite != null)
                go.transform.localScale = Vector3.one * (1.2f / flowerSprite.bounds.size.y);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            if (flowerSprite != null)
                col.size = new Vector2(flowerSprite.bounds.size.x, flowerSprite.bounds.size.y);
            go.AddComponent<Checkpoint>();
        }

        // ---------- Опасности (лужи) ----------
        private void BuildHazards()
        {
            SpawnPuddle(new Vector3(20f, 0.2f, 0f), 2f);
            SpawnPuddle(new Vector3(36f, 0.2f, 0f), 1.6f);
        }

        private void SpawnPuddle(Vector3 pos, float width)
        {
            var go = new GameObject("Hazard_Puddle");
            go.transform.SetParent(_worldRoot);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = dewdropSprite;
            sr.color = new Color(0.4f, 0.6f, 1f, 0.7f);
            sr.sortingOrder = 1;
            go.transform.localScale = new Vector3(width, 0.5f, 1f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            go.AddComponent<Hazards.Hazard>();
        }

        // ---------- Домик (пенёк) ----------
        private void BuildHouse(Vector3 groundPos)
        {
            var root = new GameObject("HouseStation");
            root.transform.SetParent(_worldRoot);
            root.transform.position = groundPos;

            // визуал пенька — дочерний (root не масштабируем, чтобы смещения этапов были в мире)
            float stumpHeight = 2.8f;
            if (stumpSprite != null)
            {
                var vis = new GameObject("StumpVisual");
                vis.transform.SetParent(root.transform);
                float scale = stumpHeight / stumpSprite.bounds.size.y;
                vis.transform.localScale = Vector3.one * scale;
                vis.transform.localPosition = new Vector3(0f, stumpHeight / 2f, 0f);
                var sr = vis.AddComponent<SpriteRenderer>();
                sr.sprite = stumpSprite;
                sr.sortingOrder = 3;
            }

            var range = root.AddComponent<BoxCollider2D>();
            range.isTrigger = true;
            range.offset = new Vector2(0f, 1.5f);
            range.size = new Vector2(4.5f, 3.5f);

            var hb = root.AddComponent<HouseBuilder>();
            hb.leafSprite = leafSprite;
            hb.flowerSprite = flowerSprite;
            hb.stages = new[]
            {
                new HouseBuilder.BuildStage {
                    title = "Фундамент", dewCost = 3, seedCost = 0, leafCost = 0, leafWorldSize = 0.7f,
                    leafOffsets = new[]{ new Vector3(-0.7f,0.5f,-0.1f), new Vector3(0.7f,0.5f,-0.1f) } },
                new HouseBuilder.BuildStage {
                    title = "Стены", dewCost = 0, seedCost = 2, leafCost = 3, leafWorldSize = 0.75f,
                    leafOffsets = new[]{ new Vector3(-0.8f,1.4f,-0.1f), new Vector3(0.8f,1.4f,-0.1f), new Vector3(0f,1.4f,-0.1f) } },
                new HouseBuilder.BuildStage {
                    title = "Крыша", dewCost = 5, seedCost = 0, leafCost = 3, leafWorldSize = 0.8f,
                    leafOffsets = new[]{ new Vector3(-0.5f,2.3f,-0.1f), new Vector3(0.5f,2.3f,-0.1f), new Vector3(0f,3.0f,-0.2f) } },
            };
        }

        // ---------- HUD ----------
        private void BuildHud()
        {
            var canvasGo = new GameObject("HUD_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();

            Font font = null;
            try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (font == null) { try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }

            var hud = canvasGo.AddComponent<UI.HudController>();
            hud.dewDropsText = MakeLabel(canvas.transform, font, "Росинки: x0", new Vector2(20, -20));
            hud.seedsText = MakeLabel(canvas.transform, font, "Семена: x0", new Vector2(20, -50));
            hud.leavesText = MakeLabel(canvas.transform, font, "Листья: x0", new Vector2(20, -80));
        }

        private Text MakeLabel(Transform parent, Font font, string text, Vector2 anchoredPos)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = 22;
            t.color = new Color(0.2f, 0.2f, 0.15f);
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(260, 28);
            rt.anchoredPosition = anchoredPos;
            return t;
        }
    }

    /// <summary>Лёгкое вертикальное покачивание собираемых предметов.</summary>
    public class Bobbing : MonoBehaviour
    {
        public float amplitude = 0.12f;
        public float speed = 2f;
        private Vector3 _start;
        private float _phase;

        private void Start()
        {
            _start = transform.position;
            _phase = Random.value * 6.28f;
        }

        private void Update()
        {
            var p = _start;
            p.y += Mathf.Sin(Time.time * speed + _phase) * amplitude;
            transform.position = p;
        }
    }
}
