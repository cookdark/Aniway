using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>시험 화면 표시의 공통 도구. IMGUI(OnGUI 안에서 그때그때 그리는 Unity 기본 방식)로 Game 창 위에 글자·네모를 그린다.
    /// 크기는 1080p 화면 기준으로 적고, 지금 화면 높이에 맞춰 늘리거나 줄인다. 시험용 도구이고 플레이어 표시(PlayerHealthDisplay)도 쓰므로, 지우려면 그 표시도 같이 바꾼다.</summary>
    public static class DebugGui
    {
        /// <summary>한글이 깨져 보이면 켠다 → 시험 화면 글자가 모두 영어로. 시험 씬의 TestSceneCaption '영어로' 칸이 정한다.</summary>
        public static bool English;

        static GUIStyle _style;   // 글자 모양(크기·정렬·색). OnGUI 안에서 처음 쓸 때 만든다
        static readonly GUIContent _content = new GUIContent();   // 글자 크기를 잴 때 쓴다(매번 새로 만들지 않게)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            English = false;
            _style = null;
            _headTops.Clear();
        }

        /// <summary>창(일시정지·버프·작별, 일시정지에서 연 설정)이 떠 있거나 화면을 덮는 판(Tab 요약)이 떠 있으면 true → 머리 위 막대·피해 숫자·안내 글자를 그리지 않는다.
        /// IMGUI는 모든 캔버스보다 나중에 그려져서, 그리면 창 위에 겹친다. 창은 시간을 멈추므로 시간이 멈췄는지로, Tab 요약은 시간이 흐르므로 Covered로 판단한다.</summary>
        public static bool Hidden => Time.timeScale == 0f || Covered;

        /// <summary>시간은 흐르지만 화면을 덮는 판(HUD의 Tab 요약)이 떠 있는 동안 true. 판을 여닫는 코드가 켜고 끈다.</summary>
        public static bool Covered { get; set; }

        /// <summary>화면 일부만 덮는 판(HUD 가운데 띠)이 있는 자리(IMGUI 좌표). 이 자리와 겹치는 네모·글자만 그리지 않는다.
        /// 판을 보이는 코드가 매 프레임 정하고, 판이 없으면 Rect.zero(넓이 0 = 덮는 자리 없음).</summary>
        public static Rect CoveredArea { get; set; }

        // 플레이를 다시 시작할 때 지난 판의 값이 남지 않게
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCovered()
        {
            Covered = false;
            CoveredArea = Rect.zero;
        }

        /// <summary>이 네모가 덮인 자리(CoveredArea)와 겹치나. 겹치면 그리지 않는다.</summary>
        public static bool InCoveredArea(Rect rect) => CoveredArea.width > 0f && CoveredArea.Overlaps(rect);

        /// <summary>1080p 기준 크기 → 지금 화면 배율. 예: Game 창 높이가 540이면 0.5.</summary>
        public static float Scale => Screen.height / 1080f;

        /// <summary>월드 좌표 → IMGUI 좌표. IMGUI는 왼쪽 위가 (0, 0)이고 아래로 갈수록 y가 커져서, 화면 좌표의 y를 뒤집는다.</summary>
        public static Vector2 ToGui(Camera cam, Vector2 world)
        {
            Vector3 s = cam.WorldToScreenPoint(world);
            return new Vector2(s.x, Screen.height - s.y);
        }

        /// <summary>1m가 화면에서 몇 픽셀인가(정사영 카메라: 화면 높이 = 카메라 Size × 2 m). 예: 1080 ÷ 15 = 72.</summary>
        public static float PixelsPerMeter(Camera cam) => Screen.height / (cam.orthographicSize * 2f);

        static readonly Dictionary<int, float> _headTops = new Dictionary<int, float>();   // 적마다 지금까지 잰 가장 높은 머리 높이

        /// <summary>몸 중심에서 머리 위끝까지(m) — 머리 위 막대·글자·피해 숫자를 놓는 높이.
        /// 적·보스는 몸 그림(Body)의 위끝이라 그림 크기를 바꿔도 머리에 붙는다. 그림은 칸(48px) 전체로 재므로, 칸 위 여백이 큰 그림(오리너구리 등)은 막대가 조금 떠 보인다.
        /// 공중 높이(점프)로 그림이 잠깐 올라가도 따라가지 않게 그림 자기 자리를 기준으로 재고,
        /// 대기·걷기 그림의 칸 크기가 달라도(여우 걷기 64px) 막대가 오르내리지 않게 지금까지 잰 가장 높은 값을 쓴다.
        /// 그림이 없으면 몸 원(CircleCollider2D)의 반지름, 그것도 없으면 0.5.</summary>
        public static float HeadHeight(Component body)
        {
            SpriteRenderer art = BodyArt(body);
            if (art != null && art.sprite != null)
            {
                float top = art.bounds.max.y - art.transform.position.y;
                int id = body.gameObject.GetInstanceID();
                if (_headTops.TryGetValue(id, out float highest) && highest > top) top = highest;
                _headTops[id] = top;
                return top;
            }
            var circle = body.GetComponent<CircleCollider2D>();
            return circle != null ? circle.radius * Mathf.Abs(body.transform.lossyScale.y) : 0.5f;
        }

        // 같은 오브젝트의 적·보스 두뇌가 가리키는 몸 그림. 피해 숫자는 HP 쪽(EnemyHealth)을 넘기므로 두뇌를 찾아 쓴다
        static SpriteRenderer BodyArt(Component body)
        {
            if (body.TryGetComponent(out EnemyBrain enemy)) return enemy.BodySprite;
            if (body.TryGetComponent(out BossBrain boss)) return boss.BodySprite;
            return null;
        }

        /// <summary>색 네모 하나(흰 그림에 색을 곱해 그린다).</summary>
        public static void Box(Rect rect, Color color)
        {
            if (Hidden || InCoveredArea(rect)) return;
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>글자. 밝은 배경에서도 읽히게 검은 그림자를 먼저 조금 비켜 그린다. size는 1080p 기준 픽셀.</summary>
        public static void Text(Rect rect, string text, Color color, int size, TextAnchor anchor)
        {
            if (Hidden) return;
            if (_style == null)
                _style = new GUIStyle(GUI.skin.label) { wordWrap = false, clipping = TextClipping.Overflow, fontStyle = FontStyle.Bold };
            _style.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * Scale));
            _style.alignment = anchor;
            // 칸(rect)은 넉넉하게 잡혀 있으므로, 글자가 실제로 차지하는 네모로 덮인 자리와 겹치는지 본다
            _content.text = text;
            if (InCoveredArea(Place(rect, _style.CalcSize(_content), anchor))) return;

            Rect shadow = rect;
            shadow.position += Vector2.one * Mathf.Max(1f, 2f * Scale);
            SetTextColor(new Color(0f, 0f, 0f, color.a * 0.8f));
            GUI.Label(shadow, text, _style);
            SetTextColor(color);
            GUI.Label(rect, text, _style);
        }

        // 글자 색을 모든 상태에 같이 넣는다. 보통 상태만 바꾸면 마우스(조준점)가 글자 위에 있을 때 기본 모양의 흰 글자로 바뀔 수 있다
        static void SetTextColor(Color color)
        {
            _style.normal.textColor = color;
            _style.hover.textColor = color;
            _style.active.textColor = color;
            _style.focused.textColor = color;
        }

        // 정렬(TextAnchor: 위왼쪽 0 … 아래오른쪽 8, 3개씩 한 줄)에 따라 글자가 칸 안 어디에 놓이는지: 왼·가운데·오른 × 위·가운데·아래
        static Rect Place(Rect box, Vector2 size, TextAnchor anchor)
        {
            int column = (int)anchor % 3, row = (int)anchor / 3;
            return new Rect(box.x + (box.width - size.x) * column * 0.5f, box.y + (box.height - size.y) * row * 0.5f, size.x, size.y);
        }

        /// <summary>IMGUI 좌표 한 점을 가운데로 하는 글자.</summary>
        public static void TextAt(Vector2 center, string text, Color color, int size) =>
            Text(new Rect(center.x - 300f, center.y - 30f, 600f, 60f), text, color, size, TextAnchor.MiddleCenter);
    }
}
