using LittleBag.Collectibles;
using LittleBag.Player;
using UnityEngine;
using UnityEngine.UI;

namespace LittleBag.Systems
{
    /// <summary>
    /// Собирает первый игровой срез — локацию «Газон» — прямо в рантайме.
    /// Не нужно вручную расставлять объекты в сцене: создай пустой GameObject,
    /// повесь этот скрипт, перетащи 6 спрайтов в поля и нажми Play.
    ///
    /// Что строит: землю с коллайдером, жука (с управлением и анимацией),
    /// камеру-слежение, росинки/семена/листья, цветок-чекпоинт, лужу-опасность и HUD.
    /// Когда будешь готов — то же самое можно расставить руками в сцене,
    /// а этот скрипт удалить.
    /// </summary>
    public class LevelBootstrap : MonoBehaviour
    {
        [Header("Спрайты (перетащи из Assets/Art/Sprites)")]
        public Sprite bugSprite;
        public Sprite groundSprite;
        public Sprite dewdropSprite;
        public Sprite seedSprite;
        public Sprite leafSprite;
        public Sprite flowerSprite;

        [Header("Размеры мира")]
        public float groundLeft = -12f;
        public float groundRight = 24f;
        public float groundTopY = 0f;
        public float tileSize = 1f;

        [Header("Прочее")]
        public Color skyColor = new Color(0.69f, 0.86f, 0.93f); // мягкое небо
        public float cameraSize = 4.5f;

        // встроенные слои Unity, чтобы не настраивать руками:
        private const int LayerDefault = 0;       // земля
        private const int LayerIgnoreRaycast = 2; // жук (исключаем из проверки земли)

        private void Start()
        {
            EnsureGameManager();
            BuildGround();
            var player = BuildPlayer(new Vector3(groundLeft + 2f, groundTopY + 1.5f, 0f));
            SetupCamera(player.transform);
            BuildCollectibles();
            BuildCheckpoint(new Vector3(groundRight - 4f, groundTopY + 0.7f, 0f));
            BuildHazard(new Vector3(6f, groundTopY + 0.15f, 0f));
            BuildHud();
        }

        // ---------- Системы ----------
        private void EnsureGameManager()
        {
            if (GameManager.Instance == null)
            {
                var go = new GameObject("GameManager");
                go.AddComponent<GameManager>();
            }
            GameManager.Instance.SetCheckpoint(new Vector3(groundLeft + 2f, groundTopY + 1.5f, 0f));
        }

        // ---------- Земля ----------
        private void BuildGround()
        {
            float width = groundRight - groundLeft;
            float centerX = (groundLeft + groundRight) / 2f;

            var ground = new GameObject("Ground");
            ground.layer = LayerDefault;
            ground.transform.position = new Vector3(centerX, groundTopY - 0.5f, 0f);
            var box = ground.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, 1f);

            // визуальные тайлы поверх коллайдера
            if (groundSprite != null)
            {
                float spriteWorld = SpriteWorldSize(groundSprite).x;
                float scale = tileSize / Mathf.Max(0.0001f, spriteWorld);
                int count = Mathf.CeilToInt(width / tileSize) + 1;
                for (int i = 0; i < count; i++)
                {
                    var t = new GameObject($"GroundTile_{i}");
                    t.transform.SetParent(ground.transform);
                    t.transform.position = new Vector3(groundLeft + i * tileSize, groundTopY, 0.1f);
                    t.transform.localScale = Vector3.one * scale;
                    var sr = t.AddComponent<SpriteRenderer>();
                    sr.sprite = groundSprite;
                    sr.sortingOrder = 0;
                }
            }
        }

        // ---------- Жук ----------
        private BugController2D BuildPlayer(Vector3 pos)
        {
            var player = new GameObject("Bug");
            player.tag = "Player";
            player.layer = LayerIgnoreRaycast; // чтобы проверка земли не цеплялась за самого жука
            player.transform.position = pos;

            var rb = player.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = player.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.8f, 0.7f);

            // спрайт — дочерний объект (контроллер ищет SpriteRenderer в детях)
            var spriteGo = new GameObject("Sprite");
            spriteGo.transform.SetParent(player.transform);
            spriteGo.transform.localPosition = Vector3.zero;
            var sr = spriteGo.AddComponent<SpriteRenderer>();
            sr.sprite = bugSprite;
            sr.sortingOrder = 10;
            if (bugSprite != null)
            {
                float h = SpriteWorldSize(bugSprite).y;
                spriteGo.transform.localScale = Vector3.one * (1.1f / Mathf.Max(0.0001f, h));
            }

            // точка проверки земли — под ногами
            var gc = new GameObject("GroundCheck");
            gc.transform.SetParent(player.transform);
            gc.transform.localPosition = new Vector3(0f, -0.4f, 0f);

            var ctrl = player.AddComponent<BugController2D>();
            ctrl.groundCheck = gc.transform;
            ctrl.groundLayer = 1 << LayerDefault;
            ctrl.groundCheckRadius = 0.18f;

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
            follow.offset = new Vector3(2f, 1f, -10f);
            follow.useBounds = true;
            follow.minBounds = new Vector2(groundLeft + 6f, groundTopY + 2f);
            follow.maxBounds = new Vector2(groundRight - 6f, groundTopY + 4f);
        }

        // ---------- Сборы ----------
        private void BuildCollectibles()
        {
            // росинки — дорожка
            for (int i = 0; i < 5; i++)
                SpawnCollectible(dewdropSprite, ResourceType.DewDrop,
                    new Vector3(groundLeft + 4f + i * 1.5f, groundTopY + 1.2f + (i % 2) * 0.4f, 0f), 0.5f);

            // семена
            SpawnCollectible(seedSprite, ResourceType.Seed, new Vector3(9f, groundTopY + 1.3f, 0f), 0.55f);
            SpawnCollectible(seedSprite, ResourceType.Seed, new Vector3(13f, groundTopY + 1.6f, 0f), 0.55f);

            // листья
            SpawnCollectible(leafSprite, ResourceType.Leaf, new Vector3(16f, groundTopY + 1.4f, 0f), 0.6f);
            SpawnCollectible(leafSprite, ResourceType.Leaf, new Vector3(19f, groundTopY + 1.8f, 0f), 0.6f);
        }

        private void SpawnCollectible(Sprite sprite, ResourceType type, Vector3 pos, float worldSize)
        {
            var go = new GameObject($"Collectible_{type}");
            go.tag = "Untagged";
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 5;
            if (sprite != null)
            {
                float h = SpriteWorldSize(sprite).y;
                go.transform.localScale = Vector3.one * (worldSize / Mathf.Max(0.0001f, h));
            }
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            // радиус в локальных единицах спрайта (компенсируем масштаб)
            col.radius = 0.5f * SpriteWorldSize(sprite).y / Mathf.Max(0.0001f, worldSize);

            var c = go.AddComponent<Collectible>();
            c.type = type;
            c.amount = 1;

            go.AddComponent<Bobbing>(); // лёгкое покачивание
        }

        // ---------- Чекпоинт ----------
        private void BuildCheckpoint(Vector3 pos)
        {
            var go = new GameObject("Checkpoint_Flower");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = flowerSprite;
            sr.sortingOrder = 4;
            if (flowerSprite != null)
            {
                float h = SpriteWorldSize(flowerSprite).y;
                go.transform.localScale = Vector3.one * (1.3f / Mathf.Max(0.0001f, h));
            }
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = SpriteWorldSize(flowerSprite) / go.transform.localScale.x;
            go.AddComponent<Checkpoint>();
        }

        // ---------- Опасность (лужа) ----------
        private void BuildHazard(Vector3 pos)
        {
            var go = new GameObject("Hazard_Puddle");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = dewdropSprite; // временно — синяя капля как «лужа»
            sr.color = new Color(0.4f, 0.6f, 1f, 0.7f);
            sr.sortingOrder = 1;
            go.transform.localScale = new Vector3(1.6f, 0.5f, 1f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            go.AddComponent<Hazards.Hazard>();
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

        // ---------- helpers ----------
        private static Vector2 SpriteWorldSize(Sprite s)
        {
            if (s == null) return Vector2.one;
            return new Vector2(s.bounds.size.x, s.bounds.size.y);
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
