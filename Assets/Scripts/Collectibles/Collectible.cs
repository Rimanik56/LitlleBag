using LittleBag.Systems;
using UnityEngine;

namespace LittleBag.Collectibles
{
    /// <summary>
    /// Собираемый предмет (росинка, семечко, лист). Вешается на объект с триггер-коллайдером.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Collectible : MonoBehaviour
    {
        [Tooltip("Тип ресурса, который даёт предмет")]
        public ResourceType type = ResourceType.DewDrop;

        [Tooltip("Сколько единиц ресурса даёт")]
        public int amount = 1;

        [Tooltip("Тег объекта игрока")]
        public string playerTag = "Player";

        [Header("Эффекты (опционально)")]
        public AudioClip pickupSound;
        public GameObject pickupVfx;

        private void Reset()
        {
            // По умолчанию делаем коллайдер триггером
            var col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag(playerTag)) return;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddResource(type, amount);
            }

            if (pickupSound != null)
            {
                AudioSource.PlayClipAtPoint(pickupSound, transform.position);
            }

            if (pickupVfx != null)
            {
                Instantiate(pickupVfx, transform.position, Quaternion.identity);
            }

            Destroy(gameObject);
        }
    }
}
