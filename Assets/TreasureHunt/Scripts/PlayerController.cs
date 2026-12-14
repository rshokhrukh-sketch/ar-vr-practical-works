using System;
using System.Collections.Generic;
using UnityEngine;

namespace TreasureHunt
{
    /// <summary>
    /// Робот-путешественник. Получает очередь целей (предметы), едет к каждой по поверхности
    /// острова, объезжая ящики-препятствия, и собирает предмет по прибытии.
    /// Процедурные анимации: idle (дыхание, покачивание головы, антенна), езда (наклон,
    /// подпрыгивание, вращение колёс), радость (прыжок) — без Animator, дёшево для мобильных.
    /// Все расчёты — в локальных координатах острова, поэтому работают при любом масштабе мира.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public Transform body, head, antenna, wheelL, wheelR;
        public float speed = 0.16f;              // м/с в локальных единицах острова
        public float turnSpeed = 540f;
        public float islandRadius = 0.26f;
        public List<Vector3> obstacles = new List<Vector3>();   // x,z — центр, y — радиус

        public bool IsMoving => _current != null;
        public event Action<CollectibleItem> Arrived;

        readonly Queue<CollectibleItem> _queue = new Queue<CollectibleItem>();
        CollectibleItem _current;
        readonly List<Vector3> _path = new List<Vector3>();
        Vector3 _home;
        Quaternion _homeRot;
        float _hop, _stepTimer;
        Vector3 _bodyBase, _headBase;

        void Awake()
        {
            _home = transform.localPosition;
            _homeRot = transform.localRotation;
            if (body != null) _bodyBase = body.localPosition;
            if (head != null) _headBase = head.localPosition;
        }

        public void ResetToHome()
        {
            _queue.Clear();
            _current = null;
            _path.Clear();
            transform.localPosition = _home;
            transform.localRotation = _homeRot;
            _hop = 0;
        }

        public void Enqueue(CollectibleItem item)
        {
            if (item == null || item.IsCollected) return;
            _queue.Enqueue(item);
            if (_current == null) NextTarget();
        }

        void NextTarget()
        {
            _current = null;
            while (_queue.Count > 0 && _current == null)
            {
                var c = _queue.Dequeue();
                if (c != null && !c.IsCollected) _current = c;
            }
            if (_current != null) BuildPath(_current.transform.localPosition);
        }

        /// <summary>
        /// Простейший обход препятствий: если отрезок пути проходит слишком близко к ящику,
        /// добавляем промежуточную точку сбоку от него (с той стороны, где отклонение меньше).
        /// </summary>
        void BuildPath(Vector3 target)
        {
            _path.Clear();
            var from = transform.localPosition;
            target.y = from.y;
            var cur = from;
            for (int pass = 0; pass < 3; pass++)
            {
                bool detoured = false;
                foreach (var o in obstacles)
                {
                    var c = new Vector3(o.x, from.y, o.z);
                    float clear = o.y + 0.03f;
                    var seg = target - cur;
                    float len = seg.magnitude;
                    if (len < 1e-4f) continue;
                    var dir = seg / len;
                    float t = Vector3.Dot(c - cur, dir);
                    if (t <= 0 || t >= len) continue;
                    var closest = cur + dir * t;
                    var off = closest - c;
                    if (off.magnitude >= clear) continue;
                    if (Vector3.Distance(target, c) < clear) continue;   // цель у самого ящика — подъезжаем как есть
                    var side = off.sqrMagnitude > 1e-6f ? off.normalized : Vector3.Cross(Vector3.up, dir);
                    var wp = c + side * (clear + 0.01f);
                    _path.Add(wp);
                    cur = wp;
                    detoured = true;
                    break;
                }
                if (!detoured) break;
            }
            _path.Add(target);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_current != null)
            {
                if (_current == null || _current.IsCollected) { NextTarget(); return; }
                var goal = _path[0];
                var pos = transform.localPosition;
                var to = goal - pos; to.y = 0;
                float stopDist = _path.Count == 1 ? 0.028f : 0.006f;
                if (to.magnitude <= stopDist)
                {
                    _path.RemoveAt(0);
                    if (_path.Count == 0)
                    {
                        var arrived = _current;
                        _hop = 1f;
                        Arrived?.Invoke(arrived);
                        NextTarget();
                    }
                }
                else
                {
                    var dir = to.normalized;
                    var targetRot = Quaternion.LookRotation(dir, Vector3.up);
                    transform.localRotation = Quaternion.RotateTowards(transform.localRotation, targetRot, turnSpeed * dt);
                    // едем, только когда почти развернулись к цели
                    float facing = Vector3.Dot(transform.localRotation * Vector3.forward, dir);
                    if (facing > 0.6f)
                    {
                        var next = pos + dir * Mathf.Min(speed * dt, to.magnitude);
                        var flat = new Vector2(next.x, next.z);
                        if (flat.magnitude > islandRadius) { flat = flat.normalized * islandRadius; next.x = flat.x; next.z = flat.y; }
                        transform.localPosition = next;
                        _stepTimer -= dt;
                        if (_stepTimer <= 0) { _stepTimer = 0.22f; AudioManager.Instance?.Play(Sfx.Step, 0.35f); }
                    }
                }
            }
            Animate(dt);
        }

        void Animate(float dt)
        {
            float time = Time.time;
            bool moving = _current != null;
            _hop = Mathf.MoveTowards(_hop, 0f, dt * 3.2f);
            float hopY = Mathf.Sin(_hop * Mathf.PI) * 0.025f;

            if (body != null)
            {
                float bob = moving ? Mathf.Abs(Mathf.Sin(time * 16f)) * 0.004f : Mathf.Sin(time * 2.4f) * 0.0015f;
                body.localPosition = _bodyBase + Vector3.up * (bob + hopY);
                float lean = moving ? 10f : 0f;
                body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(lean, 0, 0), dt * 8f);
            }
            if (head != null)
            {
                float yaw = moving ? 0f : Mathf.Sin(time * 0.9f) * 18f;
                float tilt = moving ? 0f : Mathf.Sin(time * 1.7f) * 5f;
                head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(tilt, yaw, 0), dt * 6f);
            }
            if (antenna != null)
                antenna.localRotation = Quaternion.Euler(Mathf.Sin(time * (moving ? 14f : 3f)) * (moving ? 12f : 6f), 0, Mathf.Cos(time * 2.3f) * 5f);
            if (moving)
            {
                float spin = speed / 0.008f * Mathf.Rad2Deg * dt;
                if (wheelL != null) wheelL.Rotate(Vector3.right, spin, Space.Self);
                if (wheelR != null) wheelR.Rotate(Vector3.right, spin, Space.Self);
            }
        }

        public void Celebrate() => _hop = 1f;
    }
}
