using System;
using ARPractice.Common;
using UnityEngine;

namespace TreasureHunt
{
    /// <summary>
    /// Взаимодействие с игровыми объектами: касание экрана (не по UI) → луч из AR-камеры →
    /// Physics.Raycast по коллайдерам → предмет становится целью робота. Касание робота — «радость».
    /// </summary>
    public class ARGameController : MonoBehaviour
    {
        public GestureInput gestures;
        public Camera arCamera;
        public GameStateController state;
        public LayerMask mask = ~0;

        public event Action<Vector2> TapEmpty;
        PlayerController _player;

        public void Bind(PlayerController player) => _player = player;

        void OnEnable() => gestures.Tap += OnTap;
        void OnDisable() => gestures.Tap -= OnTap;

        void OnTap(Vector2 screenPos)
        {
            if (!state.Is(GameState.Playing) || _player == null) { TapEmpty?.Invoke(screenPos); return; }
            var ray = arCamera.ScreenPointToRay(screenPos);
            // небольшой «допуск» по касанию: SphereCast вместо тонкого луча — проще попасть по мелким предметам
            if (Physics.SphereCast(ray, 0.008f, out var hit, 20f, mask, QueryTriggerInteraction.Collide) ||
                Physics.Raycast(ray, out hit, 20f, mask, QueryTriggerInteraction.Collide))
            {
                var item = hit.collider.GetComponentInParent<CollectibleItem>();
                if (item != null && !item.IsCollected && !item.IsTargeted)
                {
                    item.MarkTargeted();
                    _player.Enqueue(item);
                    AudioManager.Instance?.Play(Sfx.Tap);
                    return;
                }
                var p = hit.collider.GetComponentInParent<PlayerController>();
                if (p != null) { p.Celebrate(); AudioManager.Instance?.Play(Sfx.Tap); return; }
            }
            TapEmpty?.Invoke(screenPos);
        }
    }
}
