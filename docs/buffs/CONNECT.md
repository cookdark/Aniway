# 1스테이지 버프 — 다른 담당과 연결

> 원리는 `HOW_IT_WORKS.md`, 결정은 `DECISIONS.md`. 명세서 v1.4 기준.

## 1. 개발 팀원(플레이어 담당) — 고친 파일 (11/7, `feature/buffs-stage1`)

| 파일 (`Assets/_Aniway/Scripts/`) | 고친 것 |
|---|---|
| `Characters/PlayerStatCalculator.cs` | 칸 4개(`MaxHpMultiplier`·`BasicDamageBonus`·`AttackSpeedMultiplier`·`SkillPowerBonus`), 계산 3개(`CalculateBasicDamage`·`CalculateAttackInterval`·`CalculateSkillPower`), 설정 `SetCombatMultipliers` |
| `Characters/PlayerAnimalState.cs` | 최대 HP 배율과 `SetMaxHpMultiplier`(늘면 현재 HP도 같이) |
| `Characters/PlayerPartyController.cs` | `SetMaxHpMultiplier`(세 동물 모두, 299줄) |
| `Characters/PlayerAttackController.cs` | 공격 간격을 `CalculateAttackInterval`로 |
| `Characters/PlayerMeleeAttack.cs` · `PlayerRangedAttack.cs` · `CobraBasicAttack.cs` · `RoadrunnerBasicAttack.cs` | 기본 공격 피해를 `CalculateBasicDamage`로(최종타는 증가분을 넘긴다) |
| `Characters/FoxLeapSkill.cs` · `CobraShotSkill.cs` · `PlatypusPulseSkill.cs` · `WindGatherSkill.cs` · `RhinoChargeHits.cs` · `TurtleShieldBurst.cs` · `TurtleShieldSkill.cs` | 스킬 직접 피해·보호막량을 `CalculateSkillPower`로. `RhinoChargeHits`·`TurtleShieldBurst`·`TurtleShieldSkill`에 `RequireComponent(PlayerStatCalculator)`를 더했다 |
| `Map/StageLabFlow.cs` | 회복 뒤 `PlayerBuffs.TryOpenSelection(1)` → 고르면 작별 창, `IsChoosingBuff`. 씬 칸은 더하지 않았다 |
| `UI/StageHudProgress.cs` | 버프를 고르는 동안에도 플레이 시간을 세고, Tab 요약은 숨긴다(2줄) |

- **약속:** `SetSkillMultipliers`와 `SetCombatMultipliers`는 이제 `PlayerBuffs`가 부른다(버프 목록으로 다시 계산한 값). 다른 곳에서 부르면 덮어쓰니 먼저 말해 주세요. `SetMovementMultipliers`는 건드리지 않았다.
- **새 공격·스킬을 만들 때:** 기본 공격 피해는 `CalculateBasicDamage(피해, 다른 배율)`, 공격 간격은 `CalculateAttackInterval`, 스킬 피해·보호막은 `CalculateSkillPower(스킬 자체 값, 상황 배율)`을 거치면 버프가 저절로 붙는다.
- **습성·교대 공격은 그대로:** 여우불·충격파·칼바람·빈틈 감지·교대 공격은 고정값이라 버프가 붙지 않는다(명세서 SFR-047: 미정인 동안 기본 공격 자체에만).
- **버프 없을 때 값은 그대로:** 버프가 없으면 계산 결과가 고치기 전과 같다(예: 큰길달리기새 최종타 8 × 1.75 = 14).

## 2. Unity에서 할 일 — 메뉴 한 번, 씬은 손대지 않는다

- 메뉴 **AniWay → 버프 연결과 시험 씬 만들기**를 한 번 누른다.
  1. 버프 데이터 6개·후보군(`ScriptableObjects/Buffs/`)과 프리팹 2개(`Prefabs/UI/BuffPanel`·`BuffCard`)를 없을 때만 만든다.
  2. `Prefabs/Player/PlayerBase.prefab`에 `PlayerBuffs`를 붙이고 **Panel Prefab**(`BuffPanel`)·**Pools**(`BuffPool_Stage1`) 칸을 채운다. 이미 차 있으면 바꾸지 않는다.
  3. 시험 씬 `Scenes/Test/Buffs/Test_Buffs`를 만든다.
- `Stage01_Lab`은 고치지 않는다. 씬의 PlayerBase가 프리팹 그대로라 `PlayerBuffs`가 저절로 들어간다.
- 버프 창은 처음 고를 때 `PlayerBuffs`가 프리팹에서 만든다. 자기 캔버스가 있어 HUD(정렬 20)보다 위(500)에 그려진다. 씬에 `EventSystem`만 있으면 된다(Stage01_Lab에는 있다).
- 2스테이지: 후보군 에셋(Stage = 2)을 만들어 PlayerBase의 **Pools**에 더하고, 2스테이지 흐름에서 `TryOpenSelection(2, …)`를 부르면 된다. 씬마다 연결할 것은 없다.
- 창 프리팹이나 그 스테이지 후보군이 비어 있으면 Console에 경고 한 줄을 남기고 바로 작별 창이 열린다.

## 3. 디자인 담당
- 카드 그림: `ScriptableObjects/Buffs/Buff_*.asset`의 **Icon** 칸에 그림을 넣는다. 비우면 빈 칸 색이다.
- 창·카드 모양: `Prefabs/UI/BuffPanel.prefab`·`BuffCard.prefab`. 메뉴를 다시 눌러도 덮어쓰지 않는다. 카드는 프리팹 하나를 창에서 두 번 쓴다.
- 카드의 '+20%'는 데이터의 Amount로 만든다. 글로 수치를 따로 적지 않는다(보이는 값과 실제 값이 어긋나지 않게).
- 2스테이지 추천 동물 태그 자리: 카드 안 `RecommendTag`(꺼져 있음). 아직 비워 두었다.

## 4. 정보창(SFR-044, 나중에)
- 얻은 버프는 `PlayerBuffs.Owned`, 지금 수치 글은 `PlayerBuffs.Describe(종류)`, 수치 자체는 `PlayerStatCalculator`에서 읽는다.
