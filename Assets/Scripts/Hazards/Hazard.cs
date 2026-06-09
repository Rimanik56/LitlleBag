using LittleBag.Systems;
using UnityEngine;

namespace LittleBag.Hazards
{
    /// <summary>
    /// Опасность (лужа, паутина и т.п.). При касании "мягко" возвращает жука к последнему чекпоинту.
    /// Не убивает насовсем — это уютная игра.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hazard : MonoBehaviour
    {
        public string playerTag = "Player";

        [Tooltip("Небольшая задержка перед телепортом (для анимации 'промок')")]
        public float respawnDelay = 0.2f;

        private void Awake()
        {
            var col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag(playerTag)) return;
            StartCoroutine(RespawnRoutine(other.transform, other.attachedRigidbody));
        }

        private System.Collections.IEnumerator RespawnRoutine(Transform player, Rigidbody2D rb)
        {
            if (rb != null) rb.velocity = Vector2.zero;
            yield return new WaitForSeconds(respawnDelay);

            Vector3 target = GameManager.Instance != null
                ? GameManager.Instance.CurrentCheckpoint
                : player.position;

            player.position = target;
            if (rb != null) rb.velocity = Vector2.zero;
        }
    }
}
