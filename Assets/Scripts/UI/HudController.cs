using LittleBag.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace LittleBag.UI
{
    /// <summary>
    /// Простой HUD: показывает количество собранных ресурсов.
    /// Подключите Text-поля в инспекторе (или используйте TMP, заменив тип).
    /// </summary>
    public class HudController : MonoBehaviour
    {
        public Text dewDropsText;
        public Text seedsText;
        public Text leavesText;

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnResourcesChanged += Refresh;
                Refresh();
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnResourcesChanged -= Refresh;
            }
        }

        private void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (dewDropsText != null) dewDropsText.text = $"x{gm.dewDrops}";
            if (seedsText != null) seedsText.text = $"x{gm.seeds}";
            if (leavesText != null) leavesText.text = $"x{gm.leaves}";
        }
    }
}
