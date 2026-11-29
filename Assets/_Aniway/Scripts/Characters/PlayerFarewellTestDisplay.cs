using UnityEngine;

namespace AniWay
{
    // 개인 시험 씬의 버튼은 게임 입력보다 먼저 마우스 차단 영역을 등록합니다.
    [DefaultExecutionOrder(-150)]
    public sealed class PlayerFarewellTestDisplay : MonoBehaviour
    {
        [SerializeField] private PlayerFarewellController _farewell;
        [SerializeField] private PlayerFarewellTestArena _arena;
        private PlayerPartyController _party;
        private PlayerBlessings _blessings;
        private PlayerHealth _health;
        private PlayerInputReader _input;
        private int _enemyIndex;
        private string _message = "고정 잡몹과 긴 예고 잡몹이 배치됩니다. 1·2·3으로 동물을 바꾸세요.";
        private readonly string[] _enemyNames = { "여우", "거북이", "코뿔소", "큰길새", "오리너구리", "코브라" };
        private float Scale => Mathf.Max(0.5f, Screen.height / 1080f);

        private void Update()
        {
            if (_arena != null && _arena.Farewell != _farewell) Bind(_arena.Farewell);
            else if (_input == null && _farewell != null) Bind(_farewell);
            if (_input != null)
                _input.SetPointerBlockArea(this, new Rect(Screen.width - 512f * Scale, 16f * Scale, 500f * Scale, 970f * Scale));
        }

        private void Bind(PlayerFarewellController farewell)
        {
            if (_input != null) _input.RemovePointerBlockArea(this);
            _farewell = farewell;
            if (farewell == null) return;
            _party = farewell.GetComponent<PlayerPartyController>();
            _blessings = farewell.GetComponent<PlayerBlessings>();
            _health = farewell.GetComponent<PlayerHealth>();
            _input = farewell.GetComponent<PlayerInputReader>();
        }

        private void OnDisable()
        {
            if (_input != null) _input.RemovePointerBlockArea(this);
        }

        private void OnGUI()
        {
            if (_party == null) return;
            float scale = Scale;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            var style = new GUIStyle(GUI.skin.label) { fontSize = 19, wordWrap = true };
            var button = new GUIStyle(GUI.skin.button) { fontSize = 18 };
            float x = Screen.width / scale - 500f;
            GUI.Box(new Rect(x - 12f, 16f, 500f, 970f), "");
            GUI.Label(new Rect(x, 25f, 470f, 34f), "작별·포식·습성 전투 시험장", style);
            GUI.Label(new Rect(x, 62f, 470f, 45f),
                $"작별 {_farewell.CompletedStage}/2 · 축복 {_blessings.Count}/{_blessings.Maximum} · 잡몹 {(_arena != null ? _arena.EnemyCount : 0)}", style);
            if (_arena != null)
            {
                if (GUI.Button(new Rect(x, 110f, 470f, 35f), "A 파티 초기화: 여우 · 큰길새 · 코브라", button)) ResetParty(0);
                if (GUI.Button(new Rect(x, 150f, 470f, 35f), "B 파티 초기화: 거북이 · 코뿔소 · 오리너구리", button)) ResetParty(1);
            }

            GUI.enabled = !_farewell.IsSelecting && !_party.IsGameOver && _farewell.CompletedStage < 2;
            if (GUI.Button(new Rect(x, 199f, 470f, 37f), "시험용 스테이지 회복 → 작별 선택", button))
            {
                int stage = _farewell.CompletedStage + 1;
                _farewell.TryPrepareStageRecovery(stage);
                _farewell.TryOpenFarewellSelection(stage);
            }
            for (int i = 0; i < 3; i++)
            {
                PlayerAnimalState state = _party.GetState(i);
                GUI.enabled = _farewell.IsSelecting && state != null && state.IsPlayable;
                if (GUI.Button(new Rect(x, 244f + i * 39f, 285f, 34f),
                    state == null ? "빈 슬롯" : $"{i + 1}번 {state.Data.DisplayName} 귀향", button))
                    _message = _farewell.TryConfirmHomecoming(i) ? "습성을 계승하고 축복 1개를 얻었습니다." : "선택할 수 없습니다.";
                GUI.enabled = _farewell.IsSelecting && state != null && state.IsPlayable;
                if (GUI.Button(new Rect(x + 295f, 244f + i * 39f, 175f, 34f), $"{i + 1}번 포식", button))
                    _message = _farewell.TryConfirmConsumption(i) ? "포만감 회복! Q/E로 스킬을 고르고 우클릭으로 사용하세요." : "선택할 수 없습니다.";
            }
            GUI.enabled = _farewell.IsSelecting;
            if (GUI.Button(new Rect(x, 365f, 470f, 32f), "선택 닫기", button)) _farewell.CancelSelection();
            GUI.enabled = !_farewell.IsSelecting && !_party.IsGameOver;
            if (GUI.Button(new Rect(x, 407f, 225f, 34f), "피해 10 시험", button)) Hit(10);
            if (GUI.Button(new Rect(x + 245f, 407f, 225f, 34f), "치명 피해 시험", button)) Hit(999);

            if (_arena != null)
            {
                if (GUI.Button(new Rect(x, 452f, 225f, 36f), "고정 잡몹 소환", button)) _arena.SpawnFixedTarget();
                if (GUI.Button(new Rect(x + 245f, 452f, 225f, 36f), "긴 예고 잡몹 소환", button)) _arena.SpawnTelegraphTarget();
                _enemyIndex = GUI.SelectionGrid(new Rect(x, 500f, 470f, 70f), _enemyIndex, _enemyNames, 3, button);
                if (GUI.Button(new Rect(x, 582f, 225f, 36f), "선택한 전투 잡몹 소환", button)) _arena.SpawnCombatEnemy(_enemyIndex);
                if (GUI.Button(new Rect(x + 245f, 582f, 225f, 36f), "잡몹·적 탄환 지우기", button)) _arena.ClearEnemies();
                GUI.Label(new Rect(x, 627f, 470f, 38f), "최근 피해 · 기본 공격과 습성 이름을 구분", style);
                for (int i = 0; i < _arena.RecentDamage.Count; i++)
                    GUI.Label(new Rect(x, 665f + i * 40f, 470f, 39f), _arena.RecentDamage[i], style);
            }
            GUI.enabled = true;
            GUI.Label(new Rect(x, 875f, 470f, 95f), _message, style);
            GUI.Label(new Rect(20f, 425f, 820f, 200f), Hint(), style);
            GUI.matrix = old;
        }

        private string Hint()
        {
            if (_party.CurrentState == null) return "";
            switch (_party.CurrentState.Data.AnimalId)
            {
                case "Fox": return "여우: 8초 충전 뒤 기본 공격을 맞혀 보세요. 여우불 추적탄과 최근 피해의 '여우불'을 확인합니다.";
                case "Turtle": return "거북이: 아무 입력 없이 2초 기다린 뒤 피해 10 버튼으로 무적을 확인하세요. 직접 이동·기본 공격·정화를 시작하면 풀립니다.";
                case "Rhino": return "코뿔소: 6m 이동해 충전한 뒤 기본 공격을 맞혀 보세요. 원형 충격파와 최근 피해의 '탄력 공격'을 확인합니다.";
                case "Roadrunner": return $"큰길달리기새: 고정 잡몹을 향해 {_input.KeyName("Player/Dash")}로 대시하세요. 습성 '대시 2연속'(3초 안에 한 번 더, 대시 뒤 빨라짐)과 경로 피해·약한 넉백을 확인합니다.";
                case "Platypus": return "오리너구리: '긴 예고 잡몹'의 노란 예고 중 기본 공격을 맞혀 보세요. '빈틈 감지' 피해 5가 대상마다 한 번 들어갑니다.";
                case "Cobra": return "코브라: 고정 잡몹에게 기본 공격을 여러 번 맞혀 보세요. 중독 상태와 지속 피해를 확인합니다.";
                default: return "";
            }
        }

        private void ResetParty(int index)
        {
            if (!_arena.RestartParty(index)) return;
            Bind(_arena.Farewell);
            _message = "파티·작별·축복을 초기화했습니다. 습성과 포식 스킬을 시험하세요.";
        }

        private void Hit(int amount)
        {
            bool hit = _health.TakeDamage(new DamageInfo { Amount = amount, AttackName = "귀향 시험 피격", Source = gameObject });
            _message = hit ? $"HP {_health.Hp} · 축복 {_blessings.Count}" : "무적 상태라 피해를 받지 않았습니다.";
        }
    }
}
