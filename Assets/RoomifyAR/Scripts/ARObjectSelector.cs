using System;
using ARPractice.Common;
using UnityEngine;

namespace Roomify
{
    /// <summary>
    /// Выбор размещённых предметов касанием. Касание сначала проверяется лучом Physics.Raycast
    /// по коллайдерам предметов; если предмет не задет и в каталоге выбран товар — касание
    /// передаётся в ARPlacementManager для установки; иначе выбор снимается.
    /// </summary>
    public class ARObjectSelector : MonoBehaviour
    {
        public GestureInput gestures;
        public ARPlacementManager placement;
        public Camera arCamera;
        public AudioSource sfx;
        public AudioClip selectClip;

        public PlacedFurniture Selected { get; private set; }
        public event Action<PlacedFurniture> SelectionChanged;

        void OnEnable()
        {
            gestures.Tap += OnTap;
            placement.ObjectPlaced += Select;
        }

        void OnDisable()
        {
            gestures.Tap -= OnTap;
            placement.ObjectPlaced -= Select;
        }

        void OnTap(Vector2 screenPos)
        {
            var hitObject = PickAt(screenPos);
            if (hitObject != null)
            {
                Select(hitObject);
                return;
            }
            if (placement.PendingItem != null)
            {
                placement.TryPlace(screenPos); // выбор нового объекта — через событие ObjectPlaced
                return;
            }
            Select(null);
        }

        /// <summary>Луч из камеры через точку экрана — попадание в коллайдер размещённого предмета.</summary>
        public PlacedFurniture PickAt(Vector2 screenPos)
        {
            var ray = arCamera.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out var hit, 30f))
                return hit.collider.GetComponentInParent<PlacedFurniture>();
            return null;
        }

        public void Select(PlacedFurniture pf)
        {
            if (Selected == pf) return;
            if (Selected != null) Selected.SetSelected(false);
            Selected = pf;
            if (Selected != null)
            {
                Selected.SetSelected(true);
                if (sfx != null && selectClip != null) sfx.PlayOneShot(selectClip);
            }
            SelectionChanged?.Invoke(Selected);
        }

        public void DeleteSelected()
        {
            if (Selected == null) return;
            var pf = Selected;
            Select(null);
            placement.RemoveWithUndo(pf);
        }

        void Update()
        {
            // объект мог быть удалён очисткой сцены
            if (Selected == null && !ReferenceEquals(Selected, null))
            {
                Selected = null;
                SelectionChanged?.Invoke(null);
            }
        }
    }
}
