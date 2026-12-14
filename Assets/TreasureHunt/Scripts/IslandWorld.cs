using UnityEngine;

namespace TreasureHunt
{
    /// <summary>Корень игрового мира (префаб острова): ссылки на точки появления, игрока, сундук.</summary>
    public class IslandWorld : MonoBehaviour
    {
        public Transform island;       // покачивающийся «парящий» остров
        public Transform spawnPoints;
        public Transform itemsParent;
        public PlayerController player;
        public ChestController chest;
        public Transform chestPoint;
        public float islandRadius = 0.26f;
        public float topHeight = 0.12f;
    }
}
