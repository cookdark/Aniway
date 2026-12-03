using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>프레임 넘김 이펙트(동물 공격·스킬·습성): 그림 여러 장을 정한 빠르기(fps)로 차례로 보인다.
    /// 한 번 나오는 효과는 끝나면 꺼지고, 반복 효과는 Stop을 부를 때까지 처음으로 돌아가 계속 돈다.
    /// 재사용(오브젝트 풀링): 끝난 이펙트는 지우지 않고 꺼 두었다가, 같은 효과가 다시 필요하면 꺼 둔 것을 다시 켠다 →
    /// 기본 공격·적중처럼 자주 나오는 효과를 매번 새로 만들고 지우지 않는다. 이펙트는 모두 씬의 부모 하나('[동물 이펙트 풀]') 아래에 모인다.
    /// 따라가기: 대상(플레이어·투사체)을 주면 매 프레임 그 자리로 옮기고, 대상이 꺼지거나 사라지면 같이 멈춘다.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class FrameFx : MonoBehaviour
    {
        [SerializeField] Sprite[] _frames = new Sprite[0];
        [SerializeField, Min(1f)] float _fps = 20f;
        [Tooltip("켜면 Stop을 부를 때까지 반복한다(습성 준비·비행 같은 효과)")]
        [SerializeField] bool _loop;
        [SerializeField, Min(0)] int _loopStartFrame;

        // 효과(프리팹)마다 꺼 둔 이펙트 묶음
        static readonly Dictionary<FrameFx, Stack<FrameFx>> Pools = new Dictionary<FrameFx, Stack<FrameFx>>();
        const string RootName = "[동물 이펙트 풀]";
        static Transform _root;   // 이펙트를 모아 두는 부모(씬마다 하나)

        SpriteRenderer _renderer;
        FrameFx _source;       // 어느 효과(프리팹)에서 만들었나 — 돌려놓을 묶음
        Transform _follow;
        bool _followRotation;
        bool _following;       // 따라가는 중인가(대상이 지워지면 Unity에서 null처럼 보이므로 따로 기억한다)
        float _age, _duration, _speed = 1f;   // _age = 그림 시간(빠르기 배수만큼 빨리 흐른다)
        Vector2 _followOffset;
        bool _holdLastFrame, _playing, _unscaledTime;
        int _fixedFrame;

        internal float Duration => _frames.Length / _fps;
        /// <summary>그림 한 장의 가로(m, 배율 1). 이펙트를 원하는 크기로 맞출 때 쓴다.</summary>
        internal float Width => _frames.Length > 0 && _frames[0] != null ? _frames[0].bounds.size.x : 1f;

        internal static FrameFx SpawnInRadius(FxSlot slot, Vector2 at, float radius, float angle = 0f,
            Material materialOverride = null)
        {
            if (slot?.Prefab == null || radius <= 0f) return null;
            return Spawn(slot, at, angle, scaleMultiplier: 2f * radius / slot.Prefab.Width,
                materialOverride: materialOverride);
        }

        internal void Fit(Vector2 size)
        {
            if (_frames.Length == 0 || _frames[0] == null) return;
            Vector3 original = _frames[0].bounds.size;
            transform.localScale = new Vector3(size.x / original.x, size.y / original.y, 1f);
        }

        internal void MoveFollowOffset(Vector2 offset)
        {
            _followOffset = offset;
            transform.position = _follow.position + (Vector3)offset;
        }

        internal void SetOpacity(float opacity)
        {
            Color color = _renderer.color;
            color.a = opacity;
            _renderer.color = color;
        }

        internal void SortRelativeTo(SpriteRenderer body, int offset, Transform groupRoot = null)
        {
            if (groupRoot != null && transform.parent != groupRoot)
                transform.SetParent(groupRoot, true);
            _renderer.sortingLayerID = body.sortingLayerID;
            _renderer.sortingOrder = body.sortingOrder + offset;
        }

        internal Sprite FrameAt(float age)
        {
            if (_frames.Length == 0) return null;
            int index = Mathf.FloorToInt(Mathf.Max(0f, age) * _fps);
            if (index < _frames.Length) return _frames[index];
            if (!_loop) return _frames[_frames.Length - 1];
            int start = Mathf.Clamp(_loopStartFrame, 0, _frames.Length - 1);
            return _frames[start + (index - start) % (_frames.Length - start)];
        }

        // 도메인 리로드를 끈 설정에서도 지난 플레이의 묶음이 남지 않게
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPools()
        {
            Pools.Clear();
            _root = null;
        }

        // 부모가 없다 = 처음이거나, 씬을 다시 불러 부모와 그 아래 이펙트가 같이 지워졌다 → 묶음도 비우고 새 씬에 부모를 만든다
        static Transform Root()
        {
            if (_root != null) return _root;
            Pools.Clear();
            _root = new GameObject(RootName).transform;
            return _root;
        }

        /// <summary>slot의 효과를 at 자리에 angle(도)만큼 돌려 한 번 보인다(반복 효과면 Stop까지). 크기는 slot.Scale배.
        /// follow를 주면 그 대상을 따라간다. speed는 넘기는 빠르기 배수(1 = 원래 빠르기, 1보다 작으면 느리게). 효과가 비어 있으면 null.</summary>
        public static FrameFx Spawn(FxSlot slot, Vector2 at, float angle = 0f, Transform follow = null, bool flipX = false,
            float scaleMultiplier = 1f, float duration = 0f, Vector2 followOffset = default, bool holdLastFrame = false, float speed = 1f, Material materialOverride = null, Color? colorOverride = null, bool followRotation = false, bool unscaledTime = false)
        {
            if (slot == null || slot.Prefab == null) return null;
            FrameFx fx = Take(slot.Prefab);
            fx.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, angle));
            fx.transform.localScale = Vector3.one * (slot.Scale * scaleMultiplier);
            fx._renderer.flipX = flipX;
            if (fx._hasSkillPalette)
            {
                fx._renderer.SetPropertyBlock(null);
                fx._hasSkillPalette = false;
            }
            // 플레이어와 잡몹이 같은 풀을 쓰므로, 다시 꺼낼 때 원래 재질도 복원한다.
            var original = slot.Prefab.GetComponent<SpriteRenderer>();
            fx._renderer.sharedMaterial = materialOverride != null ? materialOverride : original.sharedMaterial;
            fx._renderer.color = colorOverride ?? original.color;
            fx._renderer.sortingLayerID = original.sortingLayerID;
            fx._renderer.sortingOrder = original.sortingOrder;
            fx._follow = follow;
            fx._following = follow != null;
            fx._followRotation = followRotation;
            fx._followOffset = followOffset;
            fx._holdLastFrame = holdLastFrame;
            fx._unscaledTime = unscaledTime;
            fx._duration = duration;
            fx._age = 0f;
            fx._speed = Mathf.Max(0.01f, speed);
            fx._fixedFrame = -1;
            fx._playing = true;
            fx.gameObject.SetActive(true);
            fx._renderer.sprite = fx.FrameAt(0f);
            return fx;
        }

        // 꺼 둔 것이 있으면 다시 쓰고, 없으면 새로 만든다. 씬이 바뀌어 지워진 것은 건너뛴다
        static readonly int PaletteShadow = Shader.PropertyToID("_PaletteShadow");
        static readonly int PaletteBody = Shader.PropertyToID("_PaletteBody");
        static readonly int PaletteHighlight = Shader.PropertyToID("_PaletteHighlight");
        static readonly int PaletteToneRange = Shader.PropertyToID("_PaletteToneRange");
        MaterialPropertyBlock _skillPalette;
        bool _hasSkillPalette;

        internal void ApplySkillPalette((Color32 Shadow, Color32 Body, Color32 Highlight) palette, Vector2 toneRange)
        {
            _skillPalette ??= new MaterialPropertyBlock();
            // Vector properties preserve the authored sRGB ramps in either project color space.
            _skillPalette.SetVector(PaletteShadow, (Color)palette.Shadow);
            _skillPalette.SetVector(PaletteBody, (Color)palette.Body);
            _skillPalette.SetVector(PaletteHighlight, (Color)palette.Highlight);
            _skillPalette.SetVector(PaletteToneRange, new Vector4(toneRange.x, toneRange.y, 0f, 0f));
            _renderer.SetPropertyBlock(_skillPalette);
            _hasSkillPalette = true;
        }

        static FrameFx Take(FrameFx prefab)
        {
            if (Pools.TryGetValue(prefab, out Stack<FrameFx> pool))
                while (pool.Count > 0)
                {
                    FrameFx kept = pool.Pop();
                    if (kept != null) return kept;
                }
            FrameFx made = Instantiate(prefab, Root());
            made._source = prefab;
            made._renderer = made.GetComponent<SpriteRenderer>();
            return made;
        }

        /// <summary>지금 이 대상을 따라 도는 중인가. 다시 쓰는 이펙트라, 들고 있던 것이 그새 다른 곳에 쓰이지 않았는지 확인할 때 쓴다.</summary>
        public bool IsFollowing(Transform target) => _playing && _following && _follow == target;

        /// <summary>끄고 묶음에 돌려놓는다(반복 효과를 끝낼 때 부른다). 이미 꺼졌으면 아무 일도 없다.</summary>
        public void Stop()
        {
            if (!_playing) return;
            _playing = false;
            _follow = null;
            _following = false;
            gameObject.SetActive(false);
            if (_root != null && transform.parent != _root)
                transform.SetParent(_root, false);
            if (!Pools.TryGetValue(_source, out Stack<FrameFx> pool)) Pools[_source] = pool = new Stack<FrameFx>();
            pool.Push(this);
        }

        // 상태 표시는 시간이 아니라 현재 중첩 수로 프레임을 고릅니다.
        internal void SetFixedFrame(int index)
        {
            if (_frames.Length == 0) return;
            _fixedFrame = Mathf.Clamp(index, 0, _frames.Length - 1);
            _renderer.sprite = _frames[_fixedFrame];
        }

        void Update()
        {
            if (_following)
            {
                if (_follow == null || !_follow.gameObject.activeInHierarchy)
                {
                    Stop();
                    return;
                }
                transform.position = _follow.position + (Vector3)_followOffset;
                if (_followRotation) transform.rotation = _follow.rotation;
            }
            _age += (_unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime) * _speed;
            if ((_duration > 0f && _age >= _duration) ||
                (_fixedFrame < 0 && !_loop && !_holdLastFrame && _age >= Duration))
            {
                Stop();
                return;
            }
            if (_fixedFrame < 0) _renderer.sprite = FrameAt(_age);
        }

    }
}
