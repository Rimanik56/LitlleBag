using UnityEngine;

namespace LittleBag.Systems
{
    /// <summary>
    /// Чекпоинт-цветок. Когда жук касается — сохраняет точку респауна в GameManager.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        public string playerTag = "Player";

        [Tooltip("Смещение точки респауна относительно цветка")]
        public Vector3 respawnOffset = new Vector3(0f, 0.5f, 0f);

        [Header("Визуал (опционально)")]
        public Sprite activatedSprite;

        private bool _activated;
        private SpriteRenderer _sprite;

        private void Awake()
        {
            _sprite = GetComponent<SpriteRenderer>();
            var col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_activated || !other.CompareTag(playerTag)) return;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetCheckpoint(transform.position + respawnOffset);
            }

            _activated = true;
            if (activatedSprite != null && _sprite != null)
            {
                _sprite.sprite = activatedSprite;
            }
        }
    }
}
