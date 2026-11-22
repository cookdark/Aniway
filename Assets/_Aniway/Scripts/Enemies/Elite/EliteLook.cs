using UnityEngine;

namespace AniWay
{
    /// <summary>엘리트 겉모습: 그림 1.3배(발 기준) · 1px 자홍 외곽선 · 조금 진한 몸 색 · 발밑 오라. 모두 실행 중에 만든다(프리팹은 그대로).
    /// 크기: 몸 그림(Body)과 루트 사이에 '그림 받침'을 끼워 넣고 받침을 키운다 → 몸 콜라이더·거리 지도 크기 등급은 그대로이고,
    /// 도약이 Body 위치를 바꿔도(높이 연출) 받침의 발 맞춤은 안 풀린다.
    /// 외곽선: 몸 그림과 같은 모양의 단색 실루엣 4장을 상하좌우로 1px 밀어 몸 바로 아래에 그린다 — 매 프레임 그림·뒤집기를 따라간다.</summary>
    [DefaultExecutionOrder(1000)]   // 몸 그림을 바꾸는 코드(애니메이션·좌우 뒤집기)가 끝난 뒤에 따라 그린다
    public sealed class EliteLook : MonoBehaviour
    {
        const int AuraOrder = -2;   // 예고(−1)보다 아래, 장판(−6)보다 위
        static readonly Vector2[] Sides = { Vector2.left, Vector2.right, Vector2.up, Vector2.down };

        EliteRules _rules;
        SpriteRenderer _body, _aura;
        readonly SpriteRenderer[] _outline = new SpriteRenderer[4];

        public void Build(EnemyBrain enemy, EliteRules rules)
        {
            _rules = rules;
            _body = enemy.BodySprite;
            if (_body == null || _body.transform == transform) return;   // 그림이 루트에 붙은 적은 없다(지금 6종 모두 자식 Body)
            float feet = _body.sprite != null ? _body.sprite.bounds.min.y : -0.5f;   // 그림 칸 아래 끝 = 발
            Enlarge(feet);
            if (enemy.TryGetComponent(out EnemyStatus status)) status.SetBaseColor(rules.BodyTint);
            else _body.color = rules.BodyTint;
            if (rules.OutlineMaterial != null) MakeOutline(rules.OutlineMaterial);
            if (rules.AuraSprite != null) MakeAura(feet);
        }

        // 받침을 Body 자리에 두고 키운 뒤 Body를 그 안으로 옮긴다. 발(feet)이 제자리에 남게 받침을 (scale − 1) × 발 깊이만큼 올린다
        void Enlarge(float feet)
        {
            Transform art = _body.transform;
            var holder = new GameObject("EliteArt").transform;
            holder.SetParent(art.parent, false);
            holder.localPosition = art.localPosition + Vector3.up * (-feet * (_rules.ArtScale - 1f));
            holder.localScale = Vector3.one * _rules.ArtScale;
            art.SetParent(holder, false);
            art.localPosition = Vector3.zero;
        }

        void MakeOutline(Material material)
        {
            float pixel = _body.sprite != null ? 1f / _body.sprite.pixelsPerUnit : 1f / 48f;   // 그림 1px(받침과 같이 커진다)
            for (int i = 0; i < Sides.Length; i++)
            {
                var copy = new GameObject("EliteOutline").AddComponent<SpriteRenderer>();
                copy.transform.SetParent(_body.transform, false);
                copy.transform.localPosition = Sides[i] * pixel;
                copy.sharedMaterial = material;
                _outline[i] = copy;
            }
        }

        // 발밑에 깔린 납작한 타원. 몸이 아니라 루트에 붙여서 도약 중에도 바닥에 남는다
        void MakeAura(float feet)
        {
            _aura = new GameObject("EliteAura").AddComponent<SpriteRenderer>();
            _aura.transform.SetParent(transform, false);
            _aura.transform.localPosition = new Vector3(0f, feet, 0f);
            _aura.sprite = _rules.AuraSprite;
            _aura.sortingLayerID = _body.sortingLayerID;
            _aura.sortingOrder = AuraOrder;
            float artWidth = (_body.sprite != null ? _body.sprite.bounds.size.x : 1f) * _rules.ArtScale;
            float width = artWidth * _rules.AuraWidth / _rules.AuraSprite.bounds.size.x;
            _aura.transform.localScale = new Vector3(width, width * 0.4f, 1f);
        }

        void LateUpdate()
        {
            if (_body == null) return;
            float alpha = _body.color.a;   // 쓰러짐·정화로 몸이 흐려지면 같이 흐려진다
            Color line = _rules.MarkColor;
            line.a *= alpha;
            foreach (SpriteRenderer copy in _outline)
            {
                if (copy == null) continue;
                copy.enabled = _body.enabled;
                copy.sprite = _body.sprite;   // 애니메이션이 바꾼 이번 프레임의 그림
                copy.flipX = _body.flipX;
                copy.flipY = _body.flipY;
                copy.sortingLayerID = _body.sortingLayerID;
                copy.sortingOrder = _body.sortingOrder - 1;   // 몸 바로 아래 → 몸 둘레 1px만 보인다
                copy.color = line;
            }
            if (_aura == null) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * _rules.AuraPulsePerSecond * 2f * Mathf.PI);
            Color glow = _rules.AuraColor;
            glow.a *= Mathf.Lerp(0.6f, 1f, pulse) * alpha;
            _aura.color = glow;
        }
    }
}
