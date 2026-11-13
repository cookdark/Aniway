using UnityEngine;

namespace AniWay
{
    /// <summary>몸 그림 번쩍임. 몸 그림 위에 같은 모양의 '덮개 그림'(자식 FlashOverlay)을 하나 더 겹치고, 덮개만 한 가지 색으로 칠한다.
    /// 덮개는 흰 실루엣 재질(그림의 모양만 쓰고 색은 덮개 색 하나)로 그린다 → 몸 모양 그대로 하얗게 빛난다.
    /// 몸 그림의 색(상태 효과 색·오염 색)은 건드리지 않는다 → 번쩍임이 끝나면 덮개만 투명해지고 몸 색은 그대로다.
    /// 덮개 색의 우선순위: 계속 칠하는 색(SetTint — 보스 약해짐 깜빡임·기절·정화) → 잠깐 번쩍임(Flash) → 없음.
    /// 그래서 보스가 약해짐·기절 색을 칠하는 동안에는 맞음 번쩍임이 겹쳐 보이지 않는다.
    /// 몸 그림이 꺼지면(보스가 땅속에 숨음) 덮개도 같이 꺼진다 → 숨은 동안 덮개만 허공에 보이지 않는다.</summary>
    [DefaultExecutionOrder(1000)]   // 몸 그림을 바꾸는 코드(애니메이션·좌우 뒤집기·숨기)가 끝난 뒤에 따라 그린다
    public sealed class SpriteFlash : MonoBehaviour
    {
        SpriteRenderer _body;
        SpriteRenderer _overlay;
        Color _tint = Color.clear;
        Color _flashColor;
        float _flashStart;
        float _flashUntil;

        /// <summary>몸 그림에 번쩍임 부품을 붙이고(처음 한 번만) 돌려준다. 재질이 없으면 null(번쩍임 없이 넘어간다).</summary>
        public static SpriteFlash On(SpriteRenderer body, Material material)
        {
            if (body == null || material == null) return null;
            var flash = body.GetComponent<SpriteFlash>();
            if (flash == null)
            {
                flash = body.gameObject.AddComponent<SpriteFlash>();
                flash.Build(body, material);
            }
            return flash;
        }

        void Build(SpriteRenderer body, Material material)
        {
            _body = body;
            var child = new GameObject("FlashOverlay");
            child.transform.SetParent(body.transform, false);   // 몸과 같은 자리·크기(찌그러뜨림도 같이 따라간다)
            _overlay = child.AddComponent<SpriteRenderer>();
            _overlay.sharedMaterial = material;
            _overlay.enabled = false;
        }

        /// <summary>잠깐 번쩍: color로 칠했다가 seconds 동안 옅어진다.</summary>
        public void Flash(Color color, float seconds)
        {
            _flashColor = color;
            _flashStart = Time.time;
            _flashUntil = Time.time + Mathf.Max(0.01f, seconds);
        }

        /// <summary>계속 칠하는 색. 투명(Color.clear)이면 끈다. 이 색이 있는 동안은 잠깐 번쩍임보다 먼저다.</summary>
        public void SetTint(Color color) => _tint = color;

        void LateUpdate()
        {
            Color c = _tint.a > 0f ? _tint : FlashNow();
            c.a *= _body.color.a;   // 몸이 흐려지면(쓰러짐·정화) 덮개도 같이 흐려진다
            bool on = c.a > 0f && _body.enabled;   // 몸 그림이 꺼지면(땅속에 숨음) 덮개도 꺼진다
            _overlay.enabled = on;
            if (!on) return;
            _overlay.sprite = _body.sprite;   // 애니메이션이 바꾼 이번 프레임의 그림
            _overlay.flipX = _body.flipX;
            _overlay.flipY = _body.flipY;
            _overlay.sortingLayerID = _body.sortingLayerID;
            _overlay.sortingOrder = _body.sortingOrder + 1;   // 몸 바로 위
            _overlay.color = c;
        }

        // 번쩍인 뒤 지난 시간만큼 옅어진다: 처음 1 → 끝 0
        Color FlashNow()
        {
            if (Time.time >= _flashUntil) return Color.clear;
            Color c = _flashColor;
            c.a *= (_flashUntil - Time.time) / (_flashUntil - _flashStart);
            return c;
        }
    }
}
