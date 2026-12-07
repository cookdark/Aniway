using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>플레이어나 보스가 화면 끝 UI 칸 뒤에 들어가면 그 칸을 반투명(40%)하게 한다.
    /// 웨이브 판은 잡몹의 몸이나 머리 위 HP 막대가 겹쳐도 흐려진다.
    /// 구역 7개 — 보스 체력바 · 기둥 칸 · 웨이브 띠 · 왼쪽 위 여정 칸 · 오른쪽 위 방 순서 표시 · 파티 칸 · 스킬 칸(큰 원·대시·습성·다음 스킬).
    /// 매 프레임 몸 그림의 화면 사각형과 구역 사각형이 겹치는지 보고, 겹친 구역 안의 그림·글자(Graphic)만 0.15초 동안 흐리게 바꾼다.
    /// 프리팹은 고치지 않는다(그림의 CanvasRenderer 투명도만 곱한다). 게임이 시작되면 스스로 하나 생기고 씬마다 HUD를 찾는다.</summary>
    [DefaultExecutionOrder(230)] // 카메라와 전투 HUD가 이번 프레임의 위치를 정한 뒤에 잰다.
    public sealed class HudOcclusionFade : MonoBehaviour
    {
        const string ObjectName = "HudOcclusionFade (UI 반투명 · 자동 생성)";
        const float CoveredAlpha = 0.4f;   // 가려질 때 투명도(시험값)
        const float FadeSeconds = 0.15f;   // 바뀌는 시간(시험값)

        static HudOcclusionFade _instance;

        readonly List<RectTransform[]> _zones = new List<RectTransform[]>();   // 구역마다 그 구역을 이루는 칸들
        readonly List<float> _alpha = new List<float>();
        readonly List<Rect> _zoneRects = new List<Rect>();
        Graphic[] _graphics = new Graphic[0];   // HUD의 모든 그림·글자
        Camera _uiCamera;                       // HUD 캔버스의 카메라(오버레이면 null)
        static readonly Vector3[] Corners = new Vector3[4];
        PlayerPartyController _player;
        StageLabFlow _flow;
        EnemyHpBars _enemyHpBars;
        int _waveZone = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (_instance != null) return;
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<HudOcclusionFade>();
            _instance.FindHud();
        }

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => FindHud();

        void FindHud()
        {
            _zones.Clear();
            _alpha.Clear();
            _graphics = new Graphic[0];
            _waveZone = -1;
            var combat = FindAnyObjectByType<StageHudCombat>();
            var party = FindAnyObjectByType<StageHudParty>();
            var progress = FindAnyObjectByType<StageHudProgress>();
            _player = FindAnyObjectByType<PlayerPartyController>();
            _flow = FindAnyObjectByType<StageLabFlow>();
            _enemyHpBars = FindAnyObjectByType<EnemyHpBars>();
            if (combat == null || party == null) return;
            foreach (GameObject panel in combat.TopPanels)   // 보스 체력바 · 기둥 칸 · 웨이브 띠
            {
                if (panel == null) continue;
                if (panel == combat.WavePanel) _waveZone = _zones.Count;
                AddZone((RectTransform)panel.transform);
            }
            if (progress != null)
                foreach (RectTransform corner in progress.CornerPanels) AddZone(corner);   // 여정 칸 · 방 순서 표시
            AddZone(party.PartyRects);
            var skills = new List<RectTransform>(party.SkillRects);
            skills.AddRange(party.HabitRects);
            skills.AddRange(party.NextSkillRects);
            AddZone(skills.ToArray());
            Canvas canvas = combat.GetComponentInParent<Canvas>(true).rootCanvas;
            _uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            _graphics = canvas.GetComponentsInChildren<Graphic>(true);
        }

        void AddZone(params RectTransform[] parts)
        {
            _zones.Add(parts);
            _alpha.Add(1f);
        }

        void LateUpdate()
        {
            if (_zones.Count == 0 || _player == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Rect player = BodyRect(cam, _player.BodyRenderer);
            Rect boss = BodyRect(cam, CurrentBossBody());
            float step = Time.unscaledDeltaTime / FadeSeconds * (1f - CoveredAlpha);
            _zoneRects.Clear();
            for (int i = 0; i < _zones.Count; i++)
            {
                Rect zone = ZoneRect(_zones[i]);
                _zoneRects.Add(zone);
                bool covered = zone.width > 0f && (Hits(zone, player) || Hits(zone, boss) ||
                    (i == _waveZone && WaveOverlapsEnemy(cam, zone)));
                _alpha[i] = Mathf.MoveTowards(_alpha[i], covered ? CoveredAlpha : 1f, step);
            }
            ApplyAlpha();
        }

        // 그림·글자마다 가운데가 들어 있는 구역 중 가장 흐린 값(어느 구역에도 없으면 1)
        void ApplyAlpha()
        {
            foreach (Graphic graphic in _graphics)
            {
                if (graphic == null || !graphic.isActiveAndEnabled) continue;
                Vector2 center = ScreenRect(graphic.rectTransform).center;
                float alpha = 1f;
                for (int i = 0; i < _zoneRects.Count; i++)
                    if (_zoneRects[i].Contains(center)) alpha = Mathf.Min(alpha, _alpha[i]);
                if (!Mathf.Approximately(graphic.canvasRenderer.GetAlpha(), alpha)) graphic.canvasRenderer.SetAlpha(alpha);
            }
        }

        static bool Hits(Rect zone, Rect body) => body.width > 0f && zone.Overlaps(body);

        bool WaveOverlapsEnemy(Camera cam, Rect zone)
        {
            foreach (EnemyBrain enemy in EnemyBrain.All)
                if (enemy != null && Hits(zone, BodyRect(cam, enemy.BodySprite))) return true;
            return _enemyHpBars != null && _enemyHpBars.OverlapsEnemyBar(cam, zone);
        }

        // UI 칸 하나의 화면 사각형(픽셀). 캔버스 카메라를 미리 알아 두어 칸마다 캔버스를 찾지 않는다
        Rect ScreenRect(RectTransform rect)
        {
            rect.GetWorldCorners(Corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(_uiCamera, Corners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(_uiCamera, Corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // 구역 사각형 = 켜져 있는 칸들을 모두 덮는 사각형(다 꺼져 있으면 크기 0)
        Rect ZoneRect(RectTransform[] parts)
        {
            bool any = false;
            Rect union = default;
            foreach (RectTransform part in parts)
            {
                if (part == null || !part.gameObject.activeInHierarchy) continue;
                Rect rect = ScreenRect(part);
                union = any ? Rect.MinMaxRect(Mathf.Min(union.xMin, rect.xMin), Mathf.Min(union.yMin, rect.yMin),
                    Mathf.Max(union.xMax, rect.xMax), Mathf.Max(union.yMax, rect.yMax)) : rect;
                any = true;
            }
            return any ? union : default;
        }

        SpriteRenderer CurrentBossBody()
        {
            BossRoom room = _flow != null && _flow.CurrentRoom != null ? _flow.CurrentRoom.Boss : null;
            return room != null && room.Boss != null ? room.Boss.BodySprite : null;
        }

        // 몸 그림의 화면 사각형(픽셀). 그림이 없거나 꺼져 있으면 크기 0
        static Rect BodyRect(Camera cam, SpriteRenderer body)
        {
            if (body == null || !body.enabled) return default;
            Bounds bounds = body.bounds;
            Vector2 min = cam.WorldToScreenPoint(bounds.min), max = cam.WorldToScreenPoint(bounds.max);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
