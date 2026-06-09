using System;
using UnityEngine;

namespace LittleBag.Systems
{
    /// <summary>
    /// Станция строительства домика-пенька. Жук подходит, и если хватает ресурсов —
    /// нажимает E (или просто подходит, если autoBuild) и достраивает следующий этап.
    /// Каждый этап подставляет/добавляет листья поверх пенька — домик растёт.
    ///
    /// Вешается на объект-пенёк с триггер-коллайдером (зона рядом). Спрайт пенька — на нём же
    /// или на дочернем SpriteRenderer; листья этапов спавнятся как дочерние объекты.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class HouseBuilder : MonoBehaviour
    {
        [Serializable]
        public class BuildStage
        {
            public string title = "Этап";
            public int dewCost;
            public int seedCost;
            public int leafCost;
            [Tooltip("Куда поставить листья этого этапа (локальные смещения от пенька)")]
            public Vector3[] leafOffsets;
            [Tooltip("Размер листьев этого этапа, ед.")]
            public float leafWorldSize = 0.7f;
        }

        public string playerTag = "Player";
        public bool autoBuild = false;          // строить сразу при наличии ресурсов
        public KeyCode buildKey = KeyCode.E;

        [Header("Спрайты для визуала домика")]
        public Sprite leafSprite;
        public Sprite flowerSprite;             // ставится на крышу финальным этапом

        [Header("Этапы строительства")]
        public BuildStage[] stages;

        /// <summary>Событие при завершении этапа (индекс достроенного этапа).</summary>
        public event Action<int> OnStageBuilt;

        private int _currentStage;
        private bool _inRange;
        private TextMesh _prompt;

        private void Awake()
        {
            var col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
            CreatePrompt();
        }

        private void Update()
        {
            UpdatePrompt();
            if (!_inRange || _currentStage >= stages.Length) return;

            var stage = stages[_currentStage];
            bool canAfford = GameManager.Instance != null &&
                             GameManager.Instance.CanAfford(stage.dewCost, stage.seedCost, stage.leafCost);

            if (canAfford && (autoBuild || Input.GetKeyDown(buildKey)))
            {
                Build();
            }
        }

        private void Build()
        {
            var stage = stages[_currentStage];
            if (GameManager.Instance == null) return;
            if (!GameManager.Instance.TrySpend(stage.dewCost, stage.seedCost, stage.leafCost)) return;

            // визуал: добавляем листья этапа поверх пенька
            if (stage.leafOffsets != null)
            {
                foreach (var off in stage.leafOffsets)
                {
                    var sprite = leafSprite;
                    // финальный этап ставит цветок на крышу, если задан
                    bool isLast = _currentStage == stages.Length - 1;
                    if (isLast && flowerSprite != null && off == stage.leafOffsets[stage.leafOffsets.Length - 1])
                        sprite = flowerSprite;
                    SpawnPiece(sprite, off, stage.leafWorldSize);
                }
            }

            int built = _currentStage;
            _currentStage++;
            OnStageBuilt?.Invoke(built);
        }

        private void SpawnPiece(Sprite sprite, Vector3 localOffset, float worldSize)
        {
            if (sprite == null) return;
            var go = new GameObject($"HousePiece_{_currentStage}");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localOffset;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 6;
            float h = sprite.bounds.size.y;
            go.transform.localScale = Vector3.one * (worldSize / Mathf.Max(0.0001f, h));
        }

        private void CreatePrompt()
        {
            var go = new GameObject("BuildPrompt");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 2f, 0f);
            _prompt = go.AddComponent<TextMesh>();
            _prompt.anchor = TextAnchor.LowerCenter;
            _prompt.alignment = TextAlignment.Center;
            _prompt.characterSize = 0.12f;
            _prompt.fontSize = 64;
            _prompt.color = new Color(0.2f, 0.2f, 0.15f);
            _prompt.text = "";
            go.GetComponent<MeshRenderer>().sortingOrder = 20;
        }

        private void UpdatePrompt()
        {
            if (_prompt == null) return;

            if (_currentStage >= stages.Length)
            {
                _prompt.text = "Домик достроен! :)";
                return;
            }
            if (!_inRange)
            {
                _prompt.text = "";
                return;
            }

            var s = stages[_currentStage];
            bool can = GameManager.Instance != null &&
                       GameManager.Instance.CanAfford(s.dewCost, s.seedCost, s.leafCost);
            string cost = $"{s.dewCost} росы / {s.seedCost} семян / {s.leafCost} листьев";
            _prompt.text = can
                ? (autoBuild ? $"Строю: {s.title}" : $"[{buildKey}] Строить: {s.title}\n({cost})")
                : $"{s.title}\nнужно: {cost}";
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag(playerTag)) _inRange = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag(playerTag)) _inRange = false;
        }
    }
}
