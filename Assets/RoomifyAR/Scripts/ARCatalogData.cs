using System.Collections.Generic;
using UnityEngine;

namespace Roomify
{
    /// <summary>Каталог моделей Roomify AR (10 позиций).</summary>
    [CreateAssetMenu(menuName = "Roomify/Catalog")]
    public class ARCatalogData : ScriptableObject
    {
        public List<ARObjectData> items = new List<ARObjectData>();

        public ARObjectData Find(string id) => items.Find(i => i != null && i.id == id);
    }

    /// <summary>Передача выбранного в меню товара в AR-сцену.</summary>
    public static class RoomifySession
    {
        public static string PendingItemId;
    }
}
