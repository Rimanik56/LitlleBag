using System;
using UnityEngine;

namespace LittleBag.Systems
{
    public enum ResourceType
    {
        DewDrop,  // росинки — "монетки"
        Seed,     // семена
        Leaf      // обрывки листьев
    }

    /// <summary>
    /// Простой синглтон-менеджер игры: хранит счётчики ресурсов и точку респауна (чекпоинт).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Ресурсы")]
        public int dewDrops;
        public int seeds;
        public int leaves;

        /// <summary>Текущая точка респауна (последний чекпоинт-цветок).</summary>
        public Vector3 CurrentCheckpoint { get; private set; }

        /// <summary>Событие при изменении любого ресурса — на него подписывается UI.</summary>
        public event Action OnResourcesChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void AddResource(ResourceType type, int amount = 1)
        {
            switch (type)
            {
                case ResourceType.DewDrop: dewDrops += amount; break;
                case ResourceType.Seed: seeds += amount; break;
                case ResourceType.Leaf: leaves += amount; break;
            }
            OnResourcesChanged?.Invoke();
        }

        public void SetCheckpoint(Vector3 position)
        {
            CurrentCheckpoint = position;
        }

        public int GetResource(ResourceType type)
        {
            return type switch
            {
                ResourceType.DewDrop => dewDrops,
                ResourceType.Seed => seeds,
                ResourceType.Leaf => leaves,
                _ => 0
            };
        }

        /// <summary>Хватает ли ресурсов на указанную стоимость.</summary>
        public bool CanAfford(int dewCost, int seedCost, int leafCost)
        {
            return dewDrops >= dewCost && seeds >= seedCost && leaves >= leafCost;
        }

        /// <summary>Пытается списать ресурсы. Возвращает true, если хватило и списали.</summary>
        public bool TrySpend(int dewCost, int seedCost, int leafCost)
        {
            if (!CanAfford(dewCost, seedCost, leafCost)) return false;
            dewDrops -= dewCost;
            seeds -= seedCost;
            leaves -= leafCost;
            OnResourcesChanged?.Invoke();
            return true;
        }
    }
}
