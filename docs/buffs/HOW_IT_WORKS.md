# 1스테이지 버프 — 어떻게 돌아가나

> 범위: 보스 클리어 → 버프 선택 → 작별(SFR-042·043·046·047). 명세서 v1.4(11/7) 기준.
> 버프 창은 피그마 '버프 선택창'(1920×1080 완성 화면) 디자인이다. 그림은 메뉴 **AniWay → 게임 안 창 디자인 입히기**가 입힌다(아래 6장).
> 결정과 이유는 `DECISIONS.md`, 다른 담당과 이어지는 곳은 `CONNECT.md`에 있다.

## 1. 한눈에

```
보스 처치 또는 정화 → 음식 줍기 → 보스 방 출구 앞
  StageLabFlow
   ├ ① 회복: 전투 불능 복귀 + HP 완전 회복 (PlayerFarewellController)
   ├ ② 버프 창: PlayerBuffs가 창 프리팹으로 창을 만들고(처음 한 번) 그 스테이지 후보군을 넘긴다
   │      후보 6개 중 서로 다른 2개 → 하나 고르고 '선택' (BuffSelectPanel)
   │      고르는 동안 시간 멈춤(포만감 포함) · 이동·공격 입력 잠금
   │      고른 버프 → PlayerBuffs 목록 → PlayerStatCalculator 수치
   └ ③ 작별 창: 포식 또는 귀향 → 출구가 열린다
전투 중: 공격·스킬이 쏠 때마다 계산기에 '지금 피해·간격·위력'을 물어본다
```

- **씬에는 아무것도 놓지 않는다.** 창 프리팹과 스테이지별 후보군은 `PlayerBase` 프리팹의 `PlayerBuffs` 칸에 연결돼 있다. PlayerBase를 쓰는 씬이면 어디서든(다음 스테이지 씬 포함) 그대로 된다.

| 파일 (`Assets/_Aniway/Scripts/`) | 하는 일 |
|---|---|
| `Buffs/BuffStat.cs` | 버프가 바꾸는 수치 종류 6개(최대 HP·기본 공격 피해·공격 속도·스킬 위력·스킬 재사용 대기·스킬 포만감 비용) |
| `Buffs/BuffData.cs` · `BuffCategory.cs` | 버프 하나: 이름·효과·대상·그림·분류·추천 동물·수치 종류·크기(0.2 = 20%). 카드 설명(효과 + 수치)도 여기서 만든다 |
| `Buffs/StageBuffPool.cs` | 스테이지 후보군(6개)과 제시 수(2). 무작위로 서로 다른 2개를 뽑는다 |
| `Buffs/PlayerBuffs.cs` | PlayerBase 몸체에 붙는다. 얻은 버프 목록 → 합계 → 계산기. 창 프리팹·스테이지별 후보군을 가지고 버프 창을 연다 |
| `Characters/PlayerStatCalculator.cs` | 플레이어 수치 한 곳. 버프용 칸 4개를 더했다 |
| `UI/BuffSelectPanel.cs` · `UI/BuffCard.cs` | 버프 창(제목·부제·살아 있는 추천 동물 고르기)과 카드 한 장 |
| `Buffs/Dev/BuffTestKeys.cs` | 시험 키 7·8·9·0·−와 화면 글자 |
| `Buffs/Editor/*` | 메뉴 **AniWay → 버프 연결과 시험 씬 만들기**: 데이터 6개·후보군·프리팹 2개(없을 때만) → PlayerBase에 `PlayerBuffs`를 붙이고 칸 채우기(비어 있을 때만) → 시험 씬(덮어쓰기) |
| `UI/Editor/GameWindowSkinner.cs` · `Buffs/Editor/BuffPanelBuilder.cs` · `BuffCardLayout.cs` | 메뉴 **AniWay → 게임 안 창 디자인 입히기**: 그림·데이터 빈 칸 채우기 → 카드·창 프리팹 다시 만들기(6장) |

## 2. 원리

**무작위 2개 — 부분 피셔–예이츠 섞기.** `StageBuffPool.Draw`
- 카드 6장을 한 줄로 놓고, 1번 자리에 6장 중 아무거나 하나를 뽑아 바꿔 놓는다. 2번 자리에 남은 5장 중 하나를 바꿔 놓는다. 앞의 2장만 쓴다.
- 한 번 뽑힌 카드는 앞으로 빠지므로 **늘 서로 다른 2개**가 나온다. 6장 모두 뽑힐 확률이 같고(각 1/3), 짝은 15가지가 모두 같은 확률이다.
- 전부 섞지 않고 필요한 2칸만 섞어서 '부분'이다. 확률은 명세서에서 미정이라 지금은 균등(시험값)이다.
- 뽑기 전에 **적용 코드가 연결된 종류만** 남긴다(`PlayerBuffs.IsConnected`). 그래서 보이기만 하고 적용 안 되는 버프는 나오지 않는다(SFR-043).

**목록 → 처음부터 다시 계산.** `PlayerBuffs.Apply`
- 버프를 얻을 때마다 '지금까지 얻은 목록 전체'로 합계를 다시 낸다. 예: 튼튼한 체질 20%를 두 번 얻으면 0.2 + 0.2 = 0.4 → 최대 HP ×1.4.
- '지금 값에 20%를 더 곱하기' 방식이 아니어서 몇 번을 다시 계산해도 값이 쌓이지 않는다. 지우면(시험 키 0) 그대로 1로 돌아온다.
- 늘리는 것은 1 + 합(최대 HP·공격 속도), 줄이는 것은 1 − 합(재사용 대기 ×0.85, 포만감 비용 ×0.80). 피해·위력은 증가분(+0.2)을 그대로 넘긴다.

**피해가 겹치면 늘어난 몫끼리 더한다(SFR-046).** `PlayerStatCalculator`
- 기본 공격: 피해 × (1 + 최종타 증가분 + 버프 증가분). 큰길달리기새 최종타: 8 × (1 + 0.75 + 0.2) = 15.6 → **16**(곱하면 17).
- 스킬: 스킬 자체 피해(기본 피해 × 스킬 계수)에 +20%. 코브라 독니 사격 10 × 5 = 50 → **60**. 거북이 보호막 10 → **12**.
- 벽 충돌처럼 상황에 따라 붙는 배율과는 증가분끼리 더한다. 코뿔소 벽 내려찍기: 30 × (1 + 0.5 + 0.2) = **51**(곱하면 54). 이 해석은 팀 확인 필요(`DECISIONS.md` B9).
- 공격 속도: 15%는 1초에 치는 횟수라서 간격을 1.15로 나눈다. 0.4초 → 약 0.348초.

**어디에 붙고 어디에 안 붙나.**
- 날카로운 공격: 기본 공격 4종(근접·원거리·코브라·큰길달리기새) 자체에만. 여우불·충격파·칼바람·빈틈 감지 같은 습성 추가 피해와 교대 공격에는 붙지 않는다(명세서: 미정인 동안 기본 공격 자체에만).
- 빠른 손놀림: `PlayerAttackController`의 기본 공격 간격만. 습성 충전 시간·재사용 대기는 그대로.
- 강한 능력: 스킬 6종의 직접 피해와 거북이 보호막량만. 속박 시간·끌어오는 거리·공격 취소 성능은 그대로.

**튼튼한 체질 — 현재 HP도 같이.** `PlayerAnimalState.SetMaxHpMultiplier`
- 최대치가 늘면 늘어난 만큼 현재 HP도 더한다. 여우 70/100 → **90/120**.
- 전투 불능(0)인 동물은 최대치만 바뀌고, 스테이지 회복으로 돌아올 때 늘어난 최대치까지 찬다.
- 버프는 파티 효과라 세 동물 모두에 걸리고, 작별 뒤에도 남은 동물에 그대로 남는다.

**시간 멈춤과 순서.** `BuffSelectPanel.Open`·`Confirm`
- 열 때 `Time.timeScale = 0`(포만감 소모·적·투사체 모두 멈춤) + `PlayerInputReader.SetGameplayBlocked`(이동·공격 입력 잠금). 작별 창과 같은 방식이다.
- '선택'을 누르면 **먼저 닫고(시간·입력 되돌림)** 버프를 준 뒤 작별 창을 연다. 순서를 거꾸로 하면 작별 창이 멈춘 시간(0)을 '이전 값'으로 기억해서 작별 뒤에도 게임이 멈춘다.
- 먼저 닫기 때문에 같은 창에서 '선택'을 여러 번 눌러도 버프는 한 번만 들어온다.
- 고르는 동안에도 HUD의 플레이 시간은 작별 창처럼 계속 센다(`StageHudProgress`).

## 3. 데이터가 흐르는 순서

1. `StageLabExit.Approached` → `StageLabFlow.OnBossExitApproached`
2. → `PlayerFarewellController.TryPrepareStageRecovery(1)`
3. → `PlayerBuffs.TryOpenSelection(1, OnBuffChosen)` → `FindPool(1)`(Stage 번호로 후보군 찾기) → 처음이면 `Instantiate(창 프리팹)`
   → `BuffSelectPanel.Open(PlayerBuffs, 후보군, OnBuffChosen)` → `StageBuffPool.Draw` → `BuffCard.Show` ×2
4. 카드 클릭 `Select` → '선택' `Confirm` → `Close` → `PlayerBuffs.Add` → `Apply`
   → `PlayerStatCalculator.SetSkillMultipliers`·`SetCombatMultipliers` → `PlayerPartyController.SetMaxHpMultiplier` → `PlayerAnimalState.SetMaxHpMultiplier`
5. → `StageLabFlow.OnBuffChosen` → `TryOpenFarewellSelection(1)` → 작별 창
6. 전투 중: 기본 공격 → `CalculateBasicDamage`, 공격 간격 → `CalculateAttackInterval`, 스킬 피해·보호막 → `CalculateSkillPower`, 스킬 대기·비용 → `CalculateSkillCooldown`·`CalculateSkillSatietyCost`

## 4. 수치가 있는 곳

| 무엇 | 어디 | 지금 값 |
|---|---|---|
| 버프 6개의 이름·효과·크기 | `ScriptableObjects/Buffs/Buff_*.asset` | 초기값(SFR-047): 튼튼한 체질 20%·날카로운 공격 20%·빠른 손놀림 15%·강한 능력 20%·빠른 재사용 15%·효율적인 소모 20% |
| 후보군·제시 수 | `ScriptableObjects/Buffs/BuffPool_Stage1.asset` | 위 6개(초기값, SFR-047), 2개(초기값, SFR-042) |
| 추첨 확률 | `StageBuffPool.Draw` | 균등(시험값 — 명세서 미정) |
| 카드 아이콘·분류·추천 동물 | 각 `Buff_*.asset`의 Icon·Category·Recommended | 메뉴가 빈 칸만 채운다. 추천은 초안(팀 확인 필요, DECISIONS B14) |
| 창·카드 배치 | `Buffs/Editor/BuffPanelBuilder.cs`·`BuffCardLayout.cs` 맨 위 | 피그마 완성 화면에서 잰 값, 카드 1.45배·제목판 1.5배 |
| 창 뒤 어둡기 | `BuffPanelBuilder`의 Dim | 검정 90%(시험값) |

## 5. 시험 — Unity에서

**시험 씬:** 메뉴 **AniWay → 버프 연결과 시험 씬 만들기** → `Scenes/Test/Buffs/Test_Buffs`
- 먼저 Game 창을 클릭한다. 오른쪽 위에 키 안내·얻은 버프·지금 수치가 보인다(왼쪽 위는 플레이어 HP·스킬 시험 표시).
- **7** 버프 창(후보 2개) · **8** 다음 버프 바로 얻기(**⇧8** 6개 전부) · **9** 지금 수치를 Console에 · **0** 모두 지우기 · **−** 동물 하나 쓰러뜨리기(쓰지 않는 동물 3번부터, 마지막엔 지금 동물까지 → 게임 오버 창 시험)
- **fn+F1** 마우스 자리에 적 만들기 · **fn+F2** 적 1초 마비 · **fn+F3** 적 지우기. 적에게 들어간 피해는 Console에 적힌다.
- 버프를 얻으면 Console에 `[버프] 튼튼한 체질 +20%: 최대 HP ×1.00 (지금 동물 HP 100/100) → 최대 HP ×1.20 (지금 동물 HP 120/120)`처럼 이전 → 이후가 적힌다.

**확인 목록**
1. 7을 여러 번: 매번 서로 다른 2장, 창이 열린 동안 적·투사체가 멈추고 WASD·좌클릭이 안 먹는다.
2. 카드를 누르면 밝은 테 그림, '선택하기'를 누르면 창이 닫히고 바로 움직일 수 있다(시간이 다시 흐른다). 고르기 전에는 '선택하기'가 어둡다.
3. 8로 날카로운 공격을 얻은 뒤 적을 치면 Console의 피해가 여우 10 → 12로 바뀐다.
4. 강한 능력 뒤 거북이 보호막 10 → 12, 빠른 재사용 뒤 스킬 대기 표시가 짧아진다.
5. 정식 흐름(`Stage01_Lab`): 보스 처리 → 출구 앞 → 버프 창 → 작별 창 → 작별 뒤 출구가 열리고, 게임이 멈춘 채로 남지 않는다.

**Unity 없이 한 시험(가짜 엔진, 46개 통과):** 추첨(3만 번: 늘 서로 다른 2개, 각 33%, 짝 15가지), 연결 안 된 종류 빠짐, 덧셈 규칙(16·51·60), 간격 ÷1.15, 최대 HP(70/100 → 90/120, 전투 불능 0 유지 → 회복 시 96/96), 다시 계산해도 안 쌓임, 작별 뒤 유지, 지우면 기본값, 칸이 비면 경고하고 바로 작별, Stage 번호로 후보군 찾기, 창은 한 번만 만들고 다시 씀.

## 6. 버프 창 디자인 (피그마, 11/8)

**그림 넣는 곳:** `Assets/_Aniway/UI/Sprites/Game/Buff/` — `buff_title`(빈 제목판)·`buff_card_normal`·`buff_card_selected`(글자 없는 카드 두 장)·`rec_frame`(추천 동물 빈 액자)·`buff_icon_<tough·sharp·quick·strong·cooldown·efficient>`. 가져오기 규칙은 시작 화면 그림과 같다(`StartArtImporter`, Bilinear·압축 없음).

**메뉴 — AniWay → 게임 안 창 디자인 입히기 (`UI/Editor/GameWindowSkinner.cs`):** ① `MenuSkin`의 빈 칸을 같은 이름 그림으로 → ② 버프 데이터의 빈 칸(아이콘·분류·추천 동물)을 채움 → ③ 카드·창 프리팹을 지금 배치로 다시 만듦(같은 경로라 PlayerBase 연결은 그대로) → ④ 연결이 끊겼으면 다시 잇는다. 씬은 고치지 않는다.

**크기와 자리:** 받은 그림은 피그마 완성 화면의 약 1/1.45 크기라서, 카드는 1.45배, 제목판은 1.5배로 쓴다. 카드 안 자리는 카드 그림에서 잰 px(아이콘 액자·분류 알약·구분선·'추천' 알약)에 1.45를 곱한다(`BuffCardLayout`).

**고른 카드:** 고른 카드 그림은 평소 그림보다 틀이 약 3.5% 크다(금테 504×433 vs 485×420). 그래서 바꿔 끼우지 않고, 평소 그림을 바탕에 두고 고른 그림을 0.966배로 줄여 금테가 겹치는 자리에 겹쳐 둔다 → 고르면 켜고, 아니면 끈다. 카드는 평소 88% 밝기, 마우스를 올리면 100%.

**글자:** 제목 '{후보군의 스테이지}스테이지 버프 선택', 부제 '{제시 수}개의 버프 중 1개를 선택하세요.', 카드 이름·분류·설명·'추천'. 설명은 `BuffData.Description`(효과 + 수치)이라 Inspector에서 수치를 바꾸면 글도 따라간다.

**추천 동물:** `BuffData.Recommended` 중 지금 파티(3칸)에 있고 살아 있는(`IsPlayable` — 쓰러지지·떠나지 않은) 동물만 고른다(`BuffSelectPanel.LivingRecommended`). 그림은 동물 선택 카드에 쓴 그림(`Card_*.asset`의 Portrait, 1px = 2칸, Point)을 액자 안에 넣는다. 액자 3칸은 가로 줄 세우기라서 보이는 것만 카드 가운데로 모인다. 살아 있는 추천 동물이 없으면 '추천' 알약만 남고 칸은 빈다.

**시험 씬에서 볼 것(파티: 여우·큰길달리기새·코브라):** 튼튼한 체질 → 여우·큰길달리기새, 날카로운 공격 → 코브라, 빠른 손놀림 → 큰길달리기새, 강한 능력 → 없음, 빠른 재사용 → 여우, 효율적인 소모 → 코브라. **−**로 3번(코브라)을 쓰러뜨린 뒤 7을 누르면 코브라가 빠진다.
