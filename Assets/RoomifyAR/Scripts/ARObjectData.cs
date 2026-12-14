using UnityEngine;

namespace Roomify
{
    public enum FurnitureCategory { Furniture, Decor }

    /// <summary>Описание одного товара каталога: модель, превью, категория, размеры.</summary>
    [CreateAssetMenu(menuName = "Roomify/Object Data")]
    public class ARObjectData : ScriptableObject
    {
        public string id;
        public string displayName;
        public string englishName;
        public FurnitureCategory category;
        public GameObject prefab;
        public Sprite thumbnail;
        [Tooltip("Габариты Ш × Г × В в сантиметрах (для карточки каталога)")]
        public Vector3 dimensionsCm;
        [Range(0.3f, 1f)] public float minScale = 0.5f;
        [Range(1f, 3f)] public float maxScale = 2f;

        public string CategoryName => category == FurnitureCategory.Furniture ? "Мебель" : "Декор";
        public string DimensionsText => $"{dimensionsCm.x:0} × {dimensionsCm.y:0} × {dimensionsCm.z:0} см";
    }
}
