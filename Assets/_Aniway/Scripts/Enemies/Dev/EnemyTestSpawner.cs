using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    /// <summary>개발자 키로 적을 시험한다. 씬의 빈 오브젝트에 붙이고 적 프리팹을 넣는다. (Mac은 fn+F1처럼 fn을 같이 누른다)
    /// F1: 마우스 자리에 적 생성(목록을 돌아가며 — ⇧+F1은 만들지 않고 다음 종류로 넘긴다) · F2: 모든 적 1초 마비(예고가 끊기는지 확인) · F3: 모든 적 삭제
    /// F4: 모든 적에게 피해(Console에 실제로 깎인 HP·약해짐을 적는다) · F5: 약해진 적 모두 정화(정화 담당이 생기기 전까지 시험용)
    /// F6: 걸 상태 효과 고르기(화상→젖음→속박→넉백→마비→중독) · F7: 고른 효과를 모든 적에게(⇧+F7은 약한 효과). 결과는 Console의 [상태] 줄
    /// 화면 왼쪽 아래에 F1이 다음에 만들 적과 F7이 걸 효과를 보여 준다(녹화하면서 키를 헷갈리지 않게).</summary>
    public class EnemyTestSpawner : MonoBehaviour
    {
        static readonly StatusEffect[] Effects =
            { StatusEffect.Burn, StatusEffect.Wet, StatusEffect.Root, StatusEffect.Knockback, StatusEffect.Paralyze, StatusEffect.Poison };
        static readonly string[] EffectNames = { "화상", "젖음", "속박", "넉백", "마비", "중독" };

        [Tooltip("F1로 만들 적. 여러 개면 누를 때마다 다음 종류를 만든다")]
        [SerializeField] EnemyBrain[] _enemyPrefabs = new EnemyBrain[0];
        [Tooltip("예전 시험 씬(Test_Enemy)용 한 종류. 위 목록이 비어 있을 때만 쓴다")]
        [SerializeField] EnemyBrain _enemyPrefab;
        [SerializeField] float _stunSeconds = 1f;
        [Tooltip("F4 한 번에 주는 피해")]
        [SerializeField] int _testDamage = 10;

        int _nextPrefab;   // F1이 다음에 만들 종류(목록 번호)
        int _effectIndex;  // F7이 걸 상태 효과(처음엔 화상)

        // 시험 씬에서는 상태 효과가 걸리고 피해가 들어갈 때마다 Console에 적는다
        void Awake() => EnemyStatus.LogToConsole = true;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.f1Key.wasPressedThisFrame)
            {
                if (kb.shiftKey.isPressed) _nextPrefab++;   // ⇧+F1: 만들지 않고 다음 종류로 넘긴다
                else SpawnNext();
            }
            if (kb.f2Key.wasPressedThisFrame)
            {
                for (int i = 0; i < EnemyBrain.All.Count; i++) EnemyBrain.All[i].Stun(_stunSeconds, EnemyBrain.StunReason.Paralyze);
            }
            if (kb.f3Key.wasPressedThisFrame)
            {
                for (int i = EnemyBrain.All.Count - 1; i >= 0; i--) Destroy(EnemyBrain.All[i].gameObject);
            }
            if (kb.f4Key.wasPressedThisFrame) DamageAll();
            if (kb.f5Key.wasPressedThisFrame) PurifyWeakened();
            if (kb.f6Key.wasPressedThisFrame)
            {
                _effectIndex = (_effectIndex + 1) % Effects.Length;
                Debug.Log($"[F6] 걸 효과: {EffectNames[_effectIndex]} — F7로 모든 적에게, ⇧+F7은 약한 효과");
            }
            if (kb.f7Key.wasPressedThisFrame) ApplyStatusToAll(kb.shiftKey.isPressed);
        }

        // 고른 상태 효과를 모든 적에게 건다. 넉백 방향은 플레이어에게서 멀어지는 쪽(초기값)
        void ApplyStatusToAll(bool weak)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            Vector2 from = player != null ? (Vector2)player.transform.position : Vector2.zero;
            Debug.Log($"[F7] {EffectNames[_effectIndex]}{(weak ? "(약한)" : "")} → 모든 적");
            // 뒤에서부터 돈다: 넉백 벽 충돌 피해로 쓰러진 적은 All 목록에서 빠지기 때문
            for (int i = EnemyBrain.All.Count - 1; i >= 0; i--)
            {
                var brain = EnemyBrain.All[i];
                var receiver = brain.GetComponent<IStatusReceiver>();
                if (receiver == null) continue;
                receiver.ApplyStatus(new StatusRequest
                {
                    Effect = Effects[_effectIndex],
                    Weak = weak,
                    PoisonStacks = 1,
                    Direction = (brain.Position - from).normalized,
                    Source = gameObject,
                });
            }
        }

        // 목록의 다음 종류를 마우스 자리에 만든다. 끝까지 가면 처음으로 돌아간다(나머지 연산 %)
        void SpawnNext()
        {
            EnemyBrain prefab = _enemyPrefab;
            if (_enemyPrefabs.Length > 0)
            {
                prefab = _enemyPrefabs[_nextPrefab % _enemyPrefabs.Length];
                _nextPrefab++;
            }
            if (prefab != null) Instantiate(prefab, MouseWorld(), Quaternion.identity);
        }

        // 살아 있는 모든 적에게 피해를 주고, 실제로 깎인 HP를 적는다(껍질 중이면 줄어든 값이 보인다)
        void DamageAll()
        {
            // 뒤에서부터 돈다: HP가 0이 된 적은 꺼지면서 All 목록에서 빠지기 때문
            for (int i = EnemyBrain.All.Count - 1; i >= 0; i--)
            {
                var brain = EnemyBrain.All[i];
                var health = brain.GetComponent<EnemyHealth>();
                if (health == null || !health.IsAlive) continue;

                int before = health.Hp;
                bool guarding = health.IsGuarding;
                health.TakeDamage(new DamageInfo { Amount = _testDamage, AttackName = "시험 키 F4", Source = gameObject });

                string note = guarding ? " (껍질 — 피해 감소)" : "";
                if (!health.IsAlive) note += " · 쓰러짐(0.3초 뒤 사라짐)";
                else if (health.IsWeakened) note += " · 약해짐";
                Debug.Log($"[F4] {brain.Data.DisplayName}: 피해 {before - health.Hp}{note} · HP {health.Hp}/{health.MaxHp}", brain);
            }
        }

        // 약해진(HP가 최대의 35% 미만) 적을 모두 정화한다. 정화 담당의 '정화 완료'를 대신 불러 본다
        void PurifyWeakened()
        {
            int count = 0;
            // 뒤에서부터 돈다: 정화된 적은 꺼지면서 All 목록에서 빠지기 때문
            for (int i = EnemyBrain.All.Count - 1; i >= 0; i--)
            {
                var brain = EnemyBrain.All[i];
                var health = brain.GetComponent<EnemyHealth>();
                if (health == null || !health.Purify()) continue;
                count++;
                Debug.Log($"[F5] {brain.Data.DisplayName}: 정화 완료(0.3초 뒤 사라짐)", brain);
            }
            if (count == 0) Debug.Log("[F5] 약해진 적이 없다(HP가 최대의 35% 미만이어야 정화된다)");
        }

        // 화면 왼쪽 아래: F1이 다음에 만들 적과 F7이 걸 효과. ⇧ 기호는 글꼴에 없을 수 있어 Shift로 쓴다
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            float k = DebugGui.Scale;
            string text = DebugGui.English
                ? $"F1 spawn: {NextName()} (Shift+F1 skip) · F7 effect: {Effects[_effectIndex]} (F6 change)"
                : $"F1 생성: {NextName()} (Shift+F1 넘기기) · F7 효과: {EffectNames[_effectIndex]} (F6 바꾸기)";
            var rect = new Rect(20f * k, Screen.height - 52f * k, 1400f * k, 36f * k);
            DebugGui.Text(rect, text, new Color(1f, 1f, 1f, 0.85f), 18, TextAnchor.LowerLeft);
        }

        // F1이 다음에 만들 적의 이름(데이터의 표시 이름, 영어 모드면 프리팹 이름)
        string NextName()
        {
            if (_enemyPrefabs.Length == 0) return _enemyPrefab != null ? _enemyPrefab.name : "-";
            var prefab = _enemyPrefabs[_nextPrefab % _enemyPrefabs.Length];
            if (prefab == null) return "-";
            return DebugGui.English || prefab.Data == null ? prefab.name : prefab.Data.DisplayName;
        }

        static Vector2 MouseWorld()
        {
            var cam = Camera.main;
            var mouse = Mouse.current;
            if (cam == null || mouse == null) return Vector2.zero;
            Vector2 screen = mouse.position.ReadValue();
            return cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        }
    }
}
