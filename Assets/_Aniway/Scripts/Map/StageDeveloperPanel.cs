#if UNITY_EDITOR || DEVELOPMENT_BUILD
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AniWay
{
    [DisallowMultipleComponent]
    internal sealed class StageDeveloperPanel : MonoBehaviour
    {
        private StageLabFlow _flow;
        private StageLabRoom[] _rooms;
        private Rigidbody2D _body;
        private PlayerPartyController _party;
        private PlayerInputReader _input;
        private PlayerInvulnerability _protection;
        private PlayerDash _dash;
        private PlayerSkillController _skills;
        private Canvas _canvas;
        private StageDeveloperBuffPicker _buffPicker;
        private StageHudProgress _progress;
        private TMP_FontAsset _font;
        private TMP_Text _status;
        private Button _travelSwamp, _travelDesert, _skipMode, _stateLabels;
        private Button _weakenMobs, _purifyMobs, _weakenBoss, _finishPillar, _finishBoss;
        private BossBrain _boss;
        private bool _open, _confirmAchievementReset;
        private Button _resetAchievements;
        private int _menuStage;
        private float _previousTimeScale;

        internal void Connect(StageLabFlow flow, StageLabRoom[] rooms, Rigidbody2D body)
        {
            _flow = flow;
            _rooms = rooms;
            _body = body;
            _party = body.GetComponent<PlayerPartyController>();
            _input = body.GetComponent<PlayerInputReader>();
            _protection = body.GetComponent<PlayerInvulnerability>();
            _dash = body.GetComponent<PlayerDash>();
            _skills = body.GetComponent<PlayerSkillController>();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.f11Key.wasPressedThisFrame) return;
            if (_open) Close();
            else if (_party.IsReady && !_party.IsGameOver && !_input.GameplayBlocked &&
                Time.timeScale > 0f && !SceneFader.IsBusy) Open();
        }

        // 창이 열린 채 F8을 눌러도 버튼 글자가 맞게(상태 글자는 Update에서 바뀌므로 그 뒤에 다시 읽는다)
        private void LateUpdate() { if (_open && Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame) Refresh(); }

        private void Open()
        {
            if (_canvas == null || _menuStage != _flow.StageNumber)
            {
                if (_canvas != null) Destroy(_canvas.gameObject);
                _menuStage = _flow.StageNumber;
                BuildView();
            }
            _body.GetComponent<AchievementRun>()?.EnableDeveloperMode();
            _confirmAchievementReset = false;
            _previousTimeScale = Time.timeScale;
            _input.SetGameplayBlocked(this, true);
            Time.timeScale = 0f;
            _open = true;
            Refresh();
            _canvas.gameObject.SetActive(true);
        }

        private void Close()
        {
            if (!_open) return;
            _open = false;
            if (_canvas != null) _canvas.gameObject.SetActive(false);
            _buffPicker?.Close();
            if (Time.timeScale == 0f) Time.timeScale = _previousTimeScale;
            if (_input != null) _input.SetGameplayBlocked(this, false);
        }

        private void OnDisable()
        {
            Close();
            if (_protection != null) _protection.DeveloperInvulnerable = false;
        }

        private void OnDestroy()
        {
            if (_canvas != null) Destroy(_canvas.gameObject);
        }

        private void JumpTo(StageLabRoom room)
        {
            // 판정을 건너뛰어 문을 열지 않습니다. 도착 지점의 기존 트리거가 방을 시작합니다.
            _flow.MovePlayerForDeveloper(room);
            Close();
        }

        private void TravelToStage(int stage)
        {
            Close();
            _flow.BeginDeveloperTravel(stage);
        }

        private void RestoreParty()
        {
            _party.HealSurvivingAnimals(int.MaxValue);
            _party.TryFeedSurvivingAnimals(float.MaxValue);
            Refresh();
        }

        private void ResetCooldowns()
        {
            _dash.ResetDeveloperCooldown();
            _skills.ResetDeveloperCooldowns();
            Refresh();
        }

        private void AddPlayMinute()
        {
            _progress.AddDeveloperMinute();
            Refresh();
        }

        private void ToggleProtection()
        {
            _protection.DeveloperInvulnerable = !_protection.DeveloperInvulnerable;
            Refresh();
        }

        private void HandleMobs(bool purify)
        {
            // 정화된 적은 목록에서 빠질 수 있어 뒤에서부터 확인합니다.
            for (int i = EnemyBrain.All.Count - 1; i >= 0; i--)
            {
                EnemyBrain enemy = EnemyBrain.All[i];
                EnemyHealth health = GetLocalMob(enemy);
                if (health == null) continue;
                if (purify)
                {
                    if (health.CanBePurified) health.Purify();
                }
                else if (!health.IsWeakened && !health.Invulnerable)
                {
                    int target = Mathf.Max(1, Mathf.CeilToInt(health.MaxHp * enemy.Data.WeakenRatio) - 1);
                    health.SetHpRatio(target / (float)health.MaxHp);
                }
            }

            Refresh();
        }

        private EnemyHealth GetLocalMob(EnemyBrain enemy)
        {
            if (enemy == null || enemy.gameObject.scene != gameObject.scene || !enemy.isActiveAndEnabled) return null;
            StageLabRoom room = _flow.CurrentRoom;
            Vector2 offset = (Vector2)enemy.transform.position - room.Center;
            Vector2 half = room.SizeWithWalls * 0.5f;
            if (Mathf.Abs(offset.x) >= half.x || Mathf.Abs(offset.y) >= half.y) return null;
            EnemyHealth health = enemy.GetComponent<EnemyHealth>();
            return health != null && health.IsAlive ? health : null;
        }

        private void DamageBoss(bool finish)
        {
            EnemyHealth health = _boss.Health;
            int amount = finish ? health.Hp : health.Hp - health.HpFloor;
            health.ApplyDeveloperDamage(amount);
            Refresh();
        }

        private void Restart()
        {
            Close();
            SceneFader.Load(gameObject.scene.name);
        }

        internal void Refresh()
        {
            StageLabRoom room = _flow.CurrentRoom;
            _boss = room.Boss != null ? room.Boss.Boss : null;
            int mobs = 0;
            bool canWeaken = false;
            bool canPurify = false;
            foreach (EnemyBrain enemy in EnemyBrain.All)
            {
                EnemyHealth health = GetLocalMob(enemy);
                if (health == null) continue;
                mobs++;
                canWeaken |= !health.IsWeakened && !health.Invulnerable;
                canPurify |= health.CanBePurified;
            }

            _resetAchievements.GetComponentInChildren<TMP_Text>().text = _confirmAchievementReset ? "한 번 더 눌러 삭제" : "업적 기록 지우기";
            _travelSwamp.interactable = _flow.CanTravelForDeveloper(2);
            _travelDesert.interactable = _flow.CanTravelForDeveloper(3);
            _skipMode.GetComponentInChildren<TMP_Text>().text = _flow.DeveloperSkipAsPurified ? "건너뛴 보스: 정화" : "건너뛴 보스: 처치";
            _stateLabels.GetComponentInChildren<TMP_Text>().text = EnemyStateLabels.Showing ? "상태 글자 F8: 켜짐" : "상태 글자 F8: 꺼짐";
            _weakenMobs.interactable = canWeaken;
            _purifyMobs.interactable = canPurify;
            bool bossAlive = _boss != null && _boss.Health.IsAlive;
            bool bossDamageable = bossAlive && !_boss.Health.Invulnerable && _boss.Current != BossBrain.State.Intro;
            _weakenBoss.interactable = bossDamageable && !_boss.IsWeakened && _boss.Health.HpFloor > 0;
            _finishBoss.interactable = bossDamageable && _boss.IsWeakened;
            _finishPillar.interactable = bossAlive && _boss.PillarCount > 0 && !_boss.IsPermanentlyStunned;
            PlayerAnimalState animal = _party.CurrentState;
            string boss = bossAlive ? $"   보스 HP {_boss.Health.Hp}/{_boss.Health.MaxHp}" : "";
            int seconds = Mathf.FloorToInt(_progress != null ? _progress.ElapsedSeconds : 0f);
            _status.text = $"{room.DisplayName}   잡몹 {mobs}{boss}   플레이 {seconds / 60:00}:{seconds % 60:00}\n" +
                $"{animal.Data.DisplayName}   HP {animal.Hp}/{animal.MaxHp}   포만감 {animal.Satiety:0}/{animal.MaximumSatiety:0}\n" +
                $"대시 {_dash.CooldownRemaining:0.0}초   스킬 {_skills.CooldownRemaining:0.0}초   시험 무적 {(_protection.DeveloperInvulnerable ? "켜짐" : "꺼짐")}";
        }

        private void BuildView()
        {
            _progress = FindFirstObjectByType<StageHudProgress>();
            var hud = FindFirstObjectByType<StageHudParty>();
            TMP_Text hudText = hud != null ? hud.GetComponentInChildren<TMP_Text>(true) : null;
            _font = hudText != null ? hudText.font : TMP_Settings.defaultFontAsset;
            var root = new GameObject("StageDeveloperCanvas", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(root, gameObject.scene);
            _canvas = root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 30;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root.AddComponent<GraphicRaycaster>();
            root.SetActive(false);

            Image dim = Box(root.transform, "Backdrop", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, .65f));
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            RectTransform panel = Box(dim.transform, "Panel", Vector2.zero, new Vector2(1100f, 820f),
                new Color(.08f, .11f, .16f)).rectTransform;

            Text(panel, "개발자 모드 · F11", 371f, 56f, 42f);
            _status = Text(panel, "", 277f, 119f, 28f);
            Text(panel, "현재 스테이지 방 이동", 188f, 42f, 27f);
            int offset = (_menuStage - 1) * StageLabFlow.RoomsPerStage;
            for (int i = 0; i < StageLabFlow.RoomsPerStage; i++)
            {
                StageLabRoom room = _rooms[offset + i];
                AddButton(panel, room.DisplayName, 250f * (i - 1.5f), 132f, () => JumpTo(room));
            }

            Text(panel, "전투 생략 · 버프와 작별은 직접 선택", 75f, 38f, 25f);
            _travelSwamp = AddButton(panel, "2스테이지 · 늪", -125f, 26f, () => TravelToStage(2));
            _travelDesert = AddButton(panel, "3스테이지 · 사막", 125f, 26f, () => TravelToStage(3));
            _skipMode = AddButton(panel, "", 375f, 26f, () => { _flow.DeveloperSkipAsPurified = !_flow.DeveloperSkipAsPurified; Refresh(); });

            AddButton(panel, "HP·포만감 회복", -375f, -62f, RestoreParty);
            AddButton(panel, "대시·스킬 쿨 초기화", -125f, -62f, ResetCooldowns);
            AddButton(panel, "시험 무적 전환", 125f, -62f, ToggleProtection);
            AddButton(panel, "스테이지 다시 시작", 375f, -62f, Restart);
            AddButton(panel, "플레이 타임 +1분", -375f, -144f, AddPlayMinute).interactable = _progress != null;
            _weakenMobs = AddButton(panel, "현재 방 잡몹 약화", -125f, -144f, () => HandleMobs(false));
            _purifyMobs = AddButton(panel, "약해진 잡몹 정화", 125f, -144f, () => HandleMobs(true));
            _stateLabels = AddButton(panel, "", 375f, -144f, () => { EnemyStateLabels.Showing = !EnemyStateLabels.Showing; Refresh(); });
            _weakenBoss = AddButton(panel, "보스 약화", -250f, -226f, () => DamageBoss(false));
            _finishPillar = AddButton(panel, "기둥 하나 정화", 0f, -226f, () => { _boss.Pillars.CompleteNext(); Refresh(); });
            _finishBoss = AddButton(panel, "약화된 보스 처치", 250f, -226f, () => DamageBoss(true));
            _resetAchievements = AddButton(panel, "업적 기록 지우기", -260f, -332f, ResetAchievements);
            AddButton(panel, "닫기 · F11", 0f, -332f, Close);
            _buffPicker = new StageDeveloperBuffPicker(this, panel, _body.GetComponent<PlayerBuffs>());
            AddButton(panel, "버프 직접 선택", 260f, -332f, _buffPicker.Open).interactable = _buffPicker.HasCandidates;
        }

        private void ResetAchievements()
        {
            if (_confirmAchievementReset) AchievementProgress.ClearForDeveloper();
            _confirmAchievementReset = !_confirmAchievementReset;
            Refresh();
        }

        internal Button AddButton(Transform parent, string label, float x, float y, UnityEngine.Events.UnityAction action)
        {
            var image = Box(parent, label, new Vector2(x, y), new Vector2(232f, 60f), new Color(.19f, .29f, .37f));
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.disabledColor = new Color(.56f, .56f, .56f, .7f);
            button.colors = colors;
            Text(image.transform, label, 0f, 54f, 25f, 224f);
            button.onClick.AddListener(action);
            return button;
        }

        internal TMP_Text Text(Transform parent, string label, float y, float height, float size, float width = 1000f)
        {
            var text = Rect(parent, "Label", new Vector2(0f, y), new Vector2(width, height))
                .gameObject.AddComponent<TextMeshProUGUI>();
            text.font = _font;
            text.text = label;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        internal static Image Box(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            Image image = Rect(parent, name, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        internal static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
#endif
