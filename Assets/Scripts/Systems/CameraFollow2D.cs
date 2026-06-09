using UnityEngine;

namespace LittleBag.Systems
{
    /// <summary>
    /// Плавное слежение камеры за целью (жуком) с опциональными границами уровня.
    /// Вешается на основную камеру. Работает в LateUpdate, чтобы не было дрожания.
    /// </summary>
    public class CameraFollow2D : MonoBehaviour
    {
        public Transform target;

        [Header("Слежение")]
        [Tooltip("Сглаживание (меньше = резче, больше = плавнее)")]
        public float smoothTime = 0.15f;

        [Tooltip("Смещение камеры относительно цели")]
        public Vector3 offset = new Vector3(0f, 1f, -10f);

        [Header("Границы уровня (опционально)")]
        public bool useBounds = false;
        public Vector2 minBounds;
        public Vector2 maxBounds;

        private Vector3 _velocity = Vector3.zero;

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 desired = target.position + offset;

            if (useBounds)
            {
                desired.x = Mathf.Clamp(desired.x, minBounds.x, maxBounds.x);
                desired.y = Mathf.Clamp(desired.y, minBounds.y, maxBounds.y);
            }

            // z держим из offset, чтобы камера не "въезжала" в сцену
            Vector3 smoothed = Vector3.SmoothDamp(transform.position, desired, ref _velocity, smoothTime);
            smoothed.z = desired.z;
            transform.position = smoothed;
        }

        private void OnDrawGizmosSelected()
        {
            if (!useBounds) return;
            Gizmos.color = Color.yellow;
            Vector3 center = new Vector3((minBounds.x + maxBounds.x) / 2f, (minBounds.y + maxBounds.y) / 2f, 0f);
            Vector3 size = new Vector3(maxBounds.x - minBounds.x, maxBounds.y - minBounds.y, 0f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
