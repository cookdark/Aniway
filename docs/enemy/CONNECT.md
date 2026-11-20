# 적과 플레이어 연결 안내

> 플레이어 담당이 적을 연결할 때 보는 문서다. 적 코드의 원리는 `HOW_IT_WORKS.md`, 수치는 `BALANCE.md`에 있다.
> 적 코드는 플레이어 코드를 모른다. 아래 약속(`IDamageable`·Player 태그·층)만 맞으면 만난다.

## 1. 적을 다른 씬에 넣는 법
1. **적 프리팹:** `Assets/_Aniway/Prefabs/Enemies/`의 `Enemy_Turtle`·`Enemy_Rhino`·`Enemy_Platypus`를 씬에 끌어다 놓는다. 데이터와 투사체는 프리팹에 이미 연결돼 있다. 대상은 Player 태그로 스스로 찾는다. (`Enemy_TestBoss`는 시험용, `Enemy_Temp`는 쓰지 않는다.)
2. **방마다 `NavGrid` 하나:** 빈 오브젝트에 `NavGrid`를 붙인다. 위치 = 방 가운데 · Size = 벽까지 포함한 방 크기 · Cell Size = 1 · Wall Layers = Wall. 없으면 적이 직선으로만 다가와 벽에 막힌다.
3. **벽·기둥은 Wall 층:** 콜라이더(2D)를 붙이고 층을 Wall로 한다. Wall 층이 아니면 길찾기가 벽으로 보지 않고 적의 탄도 막히지 않는다. 플레이 중에 벽이 바뀌면 `NavGrid`의 ⋮ 메뉴 '벽 다시 읽기'를 쓴다.

**다른 팀원의 시험 방에 적을 넣을 때:** 벽은 Wall 층, 방을 덮는 `NavGrid` 하나.

도형이 까맣게 보이면 씬에 Global Light 2D를 넣는다. 카메라가 필요하면 `RoomCamera`를 쓸 수 있다(Player 태그를 따라가고 방 밖을 안 보여 준다. Room Size를 방에 맞춘다).

## 2. 플레이어 쪽 약속 확인표
develop에 모두 들어 있다. 실제 동작은 5장 순서로 확인한다.

| 약속 | 적이 쓰는 곳 | develop |
|---|---|---|
| 몸체가 `IDamageable`이고, 대시 중 무적이면 `TakeDamage`가 false | `HitScan`·`EnemyProjectile`이 맞은 콜라이더의 부모에서 찾아 부른다 | 됨 — `PlayerHealth.cs:42` |
| 루트가 Player 태그 | `EnemyBrain`이 대상을 찾는다. `RoomCamera`도 같다 | 됨 — `PlayerBase` 루트 |
| 몸 콜라이더가 Player 층 | 적 공격의 대상 층. 돌진이 통과할 몸도 이 콜라이더다 | 됨 — `PlayerBase` 루트 |
| 좌클릭이 Enemy 층 적의 `TakeDamage`를 부른다 | 적의 `EnemyHealth`가 받는다(적 루트, Enemy 층) | 됨 — `PlayerMeleeAttack.cs:48·61` |

적에게 상태 효과를 걸 때는 `Common/IStatusReceiver`를 쓴다(팀 기준 5.4). 피해는 따로 `TakeDamage`로 준다.

## 3. 우리 시험 씬을 쓸 때
- **씬:** `Assets/_Aniway/Scenes/Test/Enemies/Test_EnemyTypes`. 방 안쪽 24 × 14m, 기둥 3개, ㄱ자 벽, 적 3종이 있다.
- **`PlayerBase`를 넣으면 `TestPlayer`는 뺀다.** 둘 다 Player 태그라서 적과 카메라가 어느 쪽을 쫓을지 알 수 없다.
- **연결 씬:** `Assets/_Aniway/Scenes/Test/Player/Test_EnemyPlayerLink`. 같은 방에 `TestPlayer` 대신 `PlayerBase`를 놓은 씬이다. 구석 문구는 '임시 도형 · 시험 씬'이다.
- **주의:** 메뉴 `AniWay → 적 시험 씬 만들기`를 다시 누르면 `Test_EnemyTypes`를 덮어쓴다. 직접 고친 씬은 `Scenes/Test/Player/`에 다른 이름으로 저장해서 쓴다.

**시험 키** (플레이한 뒤 Game 창을 한 번 클릭한다. Mac은 fn과 같이 누른다)

| 키 | 기능 | 키 | 기능 |
|---|---|---|---|
| F1 | 마우스 자리에 적 생성(Shift+F1은 다음 종류로 — Shift가 대시 키라 시험 대역도 같이 대시한다) | F6 | 걸 상태 효과 고르기 |
| F2 | 모든 적 마비 1초 | F7 | 고른 효과를 모든 적에게(Shift+F7은 약한 효과) |
| F3 | 모든 적 삭제 | F8 | 머리 위 상태 글자 켜기·끄기 |
| F4 | 모든 적에게 피해 10 | F9 | 거리 지도 켜기·끄기 |
| F5 | 약해진 적 모두 정화 | F10 | 방 전체 보기 ↔ 게임 카메라 |

## 4. 합친 상태
- 적 코드와 플레이어 코드는 develop에 합쳐졌다. 새 작업은 develop에서 브랜치를 만들어 시작한다.
- `Assets/_Aniway/Scenes/Test.meta`의 폴더 번호 충돌은 합칠 때 정리됐다. `Enemies/Combat/HitScan.cs`도 한 벌이다.

## 5. 연결한 뒤 확인할 순서
연결 씬 `Scenes/Test/Player/Test_EnemyPlayerLink`에서 확인한다.

1. **시작:** Console에 빨간 오류가 없고, 왼쪽 위에 `플레이어 HP 100/100`과 `대시 준비(…)`가 보인다(괄호 안 키 이름은 개발 팀원 표시 글자).
2. **적 공격에 HP가 준다:** 코뿔소 곁에 서 있으면 '예고 · 뿔 올려치기' 뒤에 맞아서 `플레이어 HP 94/100`이 된다.
3. **대시 중에는 안 준다:** 예고가 뜨면 왼쪽 Shift로 대시한다. 왼쪽 위가 잠깐 `대시 중(무적)`이 되고 HP는 그대로다. 그 뒤에는 `대시 2.8초 뒤`처럼 재사용 대기가 보인다.
4. **좌클릭에 적 피해 숫자가 뜬다:** 코뿔소 1.5m 안에서 좌클릭하면 머리 위에 흰 `10`이 뜨고 HP 바가 준다. 껍질 숨기 중인 거북이는 `2 (껍질)`이 뜬다.
5. **약해짐:** 코뿔소를 11번 때리면(160 → 50) 35% 눈금 밑으로 내려간다. '멈춤(비틀거림)' 1.5초, HP 바 하늘색, '정화 가능'이 보인다.
6. **쓰러짐:** 5번 더 때리면 0이 되고 0.3초 흐려지며 사라진다. 그 자리는 막히지 않고 지나갈 수 있다.

HP가 0이 되면 `쓰러짐 - Play를 다시 시작`이 뜨고 되살아나지 않는다. 플레이를 다시 시작한다.

머리 위 글자와 HP 바는 시험 화면 표시(`TestDisplay` 오브젝트)라서, 다른 씬에서 쓰려면 그 오브젝트의 컴포넌트를 같이 넣는다.

## 6. 맵 담당: 방 프리팹에 웨이브 붙이기
웨이브 코드는 문을 모른다. 방 시작과 방 클리어를 알려 주기만 하고, 문을 잠그고 여는 것은 맵 담당이 그 알림을 받아서 한다. 돌아가는 모습은 `Scenes/Test/Enemies/Test_EnemyWaves`의 `BattleRoom` 오브젝트로 볼 수 있다.

1. **컴포넌트:** 방 오브젝트(Scale 1)에 `RoomWaves`를 붙인다. `BoxCollider2D`가 같이 붙고, 플레이하면 저절로 트리거가 된다.
2. **들어온 것을 아는 상자:** `BoxCollider2D`의 Offset·Size로 방 바닥을 덮는다. **문턱보다 1m 안쪽까지만** 덮는다. 문을 잠글 때 플레이어가 문턱에 끼지 않게 하려는 것이다. 방 오브젝트의 층은 Default로 둔다.
3. **생성 지점:**
   - 방 아래에 빈 자식 `SpawnPoints`를 만들고, 그 아래에 빈 자식을 8개쯤 만들어 적이 나올 자리에 놓는다. `RoomWaves`의 Spawn Point Root에 `SpawnPoints`를 넣는다.
   - 가장 큰 웨이브의 마릿수보다 많이 둔다. 모자라면 Console에 오류를 내고 웨이브가 시작하지 않는다.
   - 벽·기둥에서 1m 이상 떨어진 바닥에 놓고, 서로 2.2m 이상 띄운다. 플레이어와 4.5m가 안 되는 지점은 그때 뽑히지 않으므로 방 전체에 고르게 놓는다.
   - 방을 고르면 Scene 창에 생성 지점이 노란 원으로 보인다.
4. **나머지 칸:**

| 칸 | 넣을 것 |
|---|---|
| Rules | `ScriptableObjects/Enemies/WaveRules` (모든 방이 같은 에셋) |
| Wave Counts | 웨이브마다 마릿수. 1스테이지 전투 방 1은 3·4, 방 2는 4·4 (`BALANCE.md` 2-1장) |
| Foes | 적 프리팹 3개. 씬을 바로 플레이할 때 쓰는 값이다 |
| Roster | `ScriptableObjects/Enemies/EnemyRoster`(모든 방이 같은 에셋). 동물 선택을 거쳐 오면 Foes가 안 고른 3종의 적으로 바뀐다(`RunSetup`, `docs/ui/CONNECT.md`) |
| Ring Prefab | `Prefabs/Enemies/SpawnRing` |
| Seed | 방마다 다른 숫자. 같은 숫자면 같은 웨이브 구성이 나온다 |

5. **받을 이벤트:** Inspector의 칸에 연결하거나, 코드에서 `AddListener`로 받는다.

| 이벤트 | 언제 | 맵 담당이 할 일 |
|---|---|---|
| `OnRoomStarted` (방 시작) | 플레이어가 상자에 처음 들어온 순간. 한 방에 한 번 | 문 잠그기 |
| `OnRoomCleared` (방 클리어) | 마지막 웨이브까지 나오고 방의 적을 모두 처리한 지 0.5초 뒤 | 다음 방 문 열기. HP 회복은 없다 |

6. **방마다 `NavGrid`:** 1장 2번과 같다. 없으면 적이 벽을 돌아오지 못한다.
7. **벽 콜라이더:** 벽 타일맵은 CompositeCollider2D로 합쳐 주세요. 타일마다 콜라이더를 두면 이음새에 몸이 걸린다.
8. **벽 위치:** 벽은 1m 칸 경계에 맞춰 놓는다(타일맵 Grid 칸 크기 1, NavGrid 범위도 칸 경계에 맞춤). 벽이 칸에 0.05m보다 더 걸치면 그 칸은 막힌 칸이 되고, 폭 1.5m 통로처럼 칸에 안 맞으면 지나갈 칸이 없어질 수 있다.

플레이어는 루트에 Player 태그가 있는 몸체로 알아본다. 처치와 정화 모두 '처리'로 센다.

## 7. 맵 담당: 보스 방 붙이기
보스 코드는 문을 모른다. 알림만 보내고, 문을 잠그고 여는 것은 맵 담당이 그 알림을 받아서 한다. 돌아가는 모습은 `Scenes/Test/Enemies/Test_ResearcherBoss`의 `BossRoom` 오브젝트로 볼 수 있다.

1. **컴포넌트:** 방 오브젝트(Scale 1)에 `BossRoom`을 붙인다. `BoxCollider2D`가 같이 붙는다. 층은 Default로 둔다.
2. **들어온 것을 아는 상자:** `BoxCollider2D`의 Offset·Size로 방 바닥을 덮되 **문턱보다 1m 안쪽까지만** 덮는다(6장 2번과 같은 이유). 플레이하면 저절로 트리거가 된다.
3. **자리 놓기:** 방 아래에 빈 자식을 만들어 아래 칸에 넣는다. 묶음 아래에 자리마다 빈 자식을 하나씩 둔다. 방을 고르면 Scene 창에 색 원으로 보인다.

| 칸 | 개수 | 놓는 곳 | 색 |
|---|---|---|---|
| Boss Start | 1 | 보스가 나오는 자리. 문에서 먼 쪽(시험 방은 오른쪽 1/3) | — |
| Device Spot Root | 2 | 탄막 장치 자리. 벽에서 떨어진 바닥 | 빨강 |
| Pillar Spot Root | 3 | 기둥 자리. **하나는 장치 자리 옆에** 놓는다(정화하는 동안 탄을 피하게 하려는 것이다) | 보라 |
| Drone Spot Root | 4 | 드론이 나오는 자리. 벽에서 1m 이상 떨어진 바닥 | 노랑 |

4. **보스 프리팹:** Boss Prefab 칸에 `Prefabs/Enemies/Enemy_Researcher`를 넣는다.
5. **방마다 `NavGrid`:** 1장 2번과 같다. 벽 콜라이더와 벽 위치는 6장 7·8번과 같다.
6. **보스 방은 보스가 다닐 길을 3m 이상으로.** 보스는 몸 반지름 0.5의 큼 등급이라 벽에서 2칸 떨어진 칸만 다닌다. 그보다 좁으면 그 길로는 플레이어를 따라오지 못한다.
7. **받을 이벤트:** Inspector의 칸에 연결하거나, 코드에서 `AddListener`로 받는다.

| 이벤트 | 언제 | 할 일 |
|---|---|---|
| `OnBossStarted` | 보스가 나오는 순간. 플레이어가 상자에 처음 들어올 때 | 문 잠그기, 음악 |
| `OnBossWeakened` | 35% 전환이 끝나 기둥이 나온 순간 | 연출 |
| `OnBossStunned` | 기둥 3개를 끝내 영구 기절한 순간 | 연출 |
| `OnBossKilled` | 처치. 한 번만 | 문 열기, 보상(8장) |
| `OnBossPurified` | 본체 정화 완료. 한 번만. 처치와 둘 중 하나만 온다 | 문 열기, 보상(8장) |
| `OnMinionKilled` | 드론을 잡을 때마다. 보스가 기절·처치되어 사라지는 드론은 알리지 않는다 | 필요하면 연출 |

## 8. 시스템 담당: 보스 보상
- **처치와 정화는 다른 알림이다:** `BossRoom.OnBossKilled`, `BossRoom.OnBossPurified`. 씨앗 +1은 정화 완료 알림에서 준다. 적 코드는 씨앗을 모른다.
- **음식:** 지금은 잡몹과 같은 길(`EnemyHealth.Resolved` → `PlayerFoodPouch`)로 처치·정화 모두 보스가 있던 자리에 1개(시험값)가 떨어지고, 플레이어가 2m 안으로 오면 끌려와 주머니에 들어간다. 시스템 담당이 보스 보상을 따로 만들면 이 1개를 끈다. `Enemy_Researcher` 에셋의 Drops Food를 끄면 된다.
- **시스템 담당과 정할 것: 보스전 뒤 음식을 주울 시간(SFR-026 미정).** 적 코드는 이 시간을 정하지 않는다. 떨어진 음식은 씬이 내려갈 때 같이 없어지므로, 처치·정화 알림 뒤 바로 다음 단계로 넘어가면 줍지 못한다. 보상 흐름을 만들 때 같이 정한다.
- **드론 음식:** `Enemy_Drone` 에셋에서 Drops Food를 꺼서 처치해도 음식이 떨어지지 않는다.

## 9. UI 담당: 보스 HP 바에 쓸 값
`BossRoom.Boss`로 보스를 얻는다. `OnBossStarted` 전과 보스가 사라진 뒤에는 비어 있다. 모두 읽기 전용이다.

| 값 | 내용 |
|---|---|
| `Boss.Health.Hp` · `Boss.Health.MaxHp` | 지금 HP와 최대 HP |
| `Boss.Data.WeakenRatio` | 35% 지점(0.35) |
| `Boss.IsWeakened` · `Boss.IsEnraged` | 전환했나, 격앙 중인가 |
| `Boss.IsPermanentlyStunned` | 영구 기절 중인가 |
| `Boss.PillarCount` · `Boss.PillarProgress(i)` | 기둥 수(전환 전 0, 뒤 3)와 기둥 진행도(0~1) |
| `Boss.Current` | 지금 상태(등장·이동·예고·공격·회복·경직·전환·기절·쓰러짐) |
| `Boss.Health.DamageReported` | HP가 줄 때마다 오는 알림(잡몹과 같다) |
| `Boss.GetComponent<BossPurifyChannel>().IsChanneling` · `.Progress` | 기둥·본체를 정화하는 중인가, 지금 대상의 진행도(0~1). 정화 진행 막대(SFR-032)에 쓴다 |

임시 표시 `Dev/BossTestDisplay`가 이 값들만 읽어서 그린다. 진짜 HP 바를 만들 때 예시로 보면 된다.

**진짜 정화 진행 막대는 UI 담당 몫이다(SFR-032).** 잡몹 정화 막대(`PlayerPurificationDisplay`)는 잡몹만 그리고, 시험 표시에는 '본체 정화 nn%' 글자 한 줄만 있다. 위 표의 `IsChanneling`·`Progress`로 만들면 된다.

## 10. 플레이어 담당: 보스전의 정화 키(Space)
- **키:** 지금 실제 정화 키는 **Space**(누른 채 유지)이다(11/9 팀이 R에서 바꿈, 명세서는 E). 아래 동작은 키가 바뀌어도 같다(`PlayerInputReader.PurifyHeld`만 읽는다).
- **지금 방식:** `PlayerPurification`은 잡몹(`EnemyBrain.All`)만 보고 시간도 1.2초 고정이라 기둥(5초·감소)을 넣을 수 없다. 그래서 플레이어 파일은 고치지 않고 적 쪽 `BossPurifyChannel`이 공개된 값만 읽는다.
- **읽는 값:** `PlayerInputReader.PurifyHeld`·`MoveInput`·`AttackHeld`, `PlayerMovement.IsPerformingAction`·`Position`, `PlayerSkillController.IsBusy`·`SkillUsed`, `PlayerHealth.HitAccepted`·`IsAlive`, `PlayerPartyController.Swapped`·`SwappedThisFrame`, `PlayerPurification.IsChanneling`·`SpeedMultiplier`, 정화 데이터의 `Radius`·`Duration`. **이 이름을 바꾸면 알려 주세요.**
- **겹치는 조건:** 정화 조건을 바꾸면 `BossPurifyChannel`의 `CanChannel`도 같이 바꿔야 한다. 취소 조건(SFR-022)은 잡몹 정화와 같다: 좌클릭 입력, 스킬 발동(제자리 스킬 포함), 교대, 직접 피격(보호막에 전부 막혀도), 대상 이탈. 취소 뒤에는 정화 키를 다시 눌러야 시작한다. 잡몹 정화가 대상을 잡고 있으면 기둥·보스 정화는 시작하지 않는다.
- **흰 연결선:** `PlayerBase` 몸에 바로 붙은 `LineRenderer`(`PlayerPurificationDisplay`의 정화 선)를 같이 쓴다. `PlayerPurificationDisplay`(실행 순서 130)가 끈 뒤에 `BossPurifyChannel`(200)이 켜고 위치를 넣는다. **이 선을 자식 오브젝트로 옮기면 알려 주세요.** 진행 막대는 잡몹 정화만 그리므로 보스 쪽은 9장의 값을 쓴다.
- **스킬·습성이 보스를 읽는 길:** 잡몹과 같다. 빈틈 감지와 감지 파동은 `ICombatState`(`IsTelegraphing`·`IsBoss`), 감지 파동의 점수는 `IStatusReceiver`(`BossGaugeOverride`), 돌풍 모으기는 `IPullReceiver`(`bossStaggerGauge`)로 받는다. 플레이어 쪽 고칠 것은 없다.
- **대시·도약 통과(SFR-049):** 보스와 드론의 몸은 Enemy 층이라 `PlayerMovement`의 통과 처리에 그대로 걸린다.
- **제안:** 나중에 정화 대상 약속 하나로 합치자. 기둥·보스·잡몹이 같은 약속(시간·진행도·끊기면 줄어드는지)을 지키면 `PlayerPurification` 하나로 처리되고 겹치는 조건이 없어진다. 지금은 시연 일정 때문에 나눠 두었다.

## 11. 보스 연출 (11/7, `feature/boss-fx`)
- **씬은 고치지 않았다.** 보스 프리팹(`Prefabs/Enemies/Enemy_Researcher.prefab`)에 연출 부품이 붙고, 흔들림은 실행 중에 카메라에 저절로 붙는다. `Stage01_Lab`의 `BossRoom` 연결은 그대로다.
- **새 알림:** `BossBrain.WeakenStarted` — 35% 아래로 내려간 바로 그 순간(1초 무적 전환 시작). 기존 `Weakened`(`BossRoom.OnBossWeakened`)는 전환이 끝나고 기둥이 생길 때다. HUD 알림 띠에 '약해짐'을 넣고 싶으면 이 알림을 들으면 된다.
- **카메라 담당:** 카메라를 옮기는 코드는 지금처럼 `LateUpdate`에서 자리를 통째로 정하면 된다. `ScreenShake`(실행 순서 1000)가 그 뒤에 흔들림만 더하고, 다음 프레임 `Update`에서 되돌린다. 카메라 자리를 '지금 자리 + 이동량'처럼 누적해서 옮기는 코드로 바꾸면 알려 주세요.
- **보스 몸 색:** 흰색 → 탁한 초록회색(SFR-040 오염 색). 값은 `BossFx_Researcher.asset`의 Body Color.
- **정화 키 글자:** 입력 설정(`PlayerControls`)의 `Player/Purify` 바인딩 경로에서 읽는다(입력기가 한글이어도 'Space'). 키 이름을 화면에 보일 때는 `GetBindingDisplayString()` 대신 이 방식을 쓰자(`docs/ui/CONNECT.md`). 키 바꾸기 기능이 생기면 `PlayerInputReader`에 '지금 키 이름'을 돌려주는 함수를 부탁할 예정이다.


## 12. 맞음 연출·피해 표시 (11/12, `feature/hit-feedback`) — 모두, 특히 플레이어 담당
원리는 `HOW_IT_WORKS.md` 15장, 결정은 `DECISIONS.md` P1~P6. 전투 규칙 코드·씬·프리팹은 고치지 않았고, 연출 부품이 알림을 **듣기만** 한다.
- **플레이어 담당 파일:** `PlayerPartyController`에 몸 그림을 읽는 한 줄(`BodyRenderer`)만 더했다. 플레이어가 맞으면 몸이 하얗게 번쩍이고 살짝 찌그러진다.
- **스스로 생기는 부품:** 플레이를 시작하면 'HitFeedback (맞음 연출 · 자동 생성)'이 DontDestroyOnLoad 아래에 하나 생긴다. 씬에 넣지 않아도 된다. 데이터는 `ScriptableObjects/Enemies/Resources/HitFxData.asset`(Resources 폴더 — 이름으로 읽으므로 **파일 이름·폴더를 바꾸지 말 것**).
- **연출이 듣고 읽는 것(이름을 바꾸면 연출도 같이 고쳐야 한다):** `EnemyHealth.AnyDamageReported`(종류 Direct·Guarded·Status) · `EnemyBrain`/`BossBrain.BodySprite` · `BossBrain.SetBurrow`가 끄는 몸 그림(`enabled`) · `PlayerHealth.HitAccepted`(플레이어 번쩍임)·`HpDamaged`(플레이어 빨간 숫자) · `PlayerPartyController.BodyRenderer`·`Swapped`(교대하면 찌그러짐이 원래 크기를 다시 잼) · 플레이어 몸 충돌 상자(숫자 높이).
- **플레이어 몸 크기:** 교대 때 `ApplyCurrentAnimal`이 몸 그림 크기를 정한 **뒤에** `Swapped`를 보내는 지금 순서를 지켜 주세요. 순서가 바뀌면 교대 직후 맞았을 때 크기가 어긋날 수 있다.
- **새 적을 만들 때:** 몸 그림(SpriteRenderer)을 두뇌의 Sprite 칸에 연결하면 번쩍임이 저절로 붙는다. 몸 그림이 루트에 있으면 번쩍임만 하고 찌그러뜨리지 않는다(충돌 크기가 바뀌지 않게).
- **`DebugGui.CoveredArea`(공용):** 화면 일부를 덮는 판(HUD 가운데 띠)이 떠 있는 동안 그 자리와 겹치는 머리 위 막대·피해 숫자·글자(IMGUI)를 그리지 않는다. 화면 전체를 덮는 판은 예전처럼 `Covered`.
- **수치:** 번쩍임·찌그러뜨림은 `HitFxData`, 숫자의 톡·흘러감·플레이어 숫자 색은 씬의 `EnemyHpBars`(모두 시험값).

## 13. 2·3스테이지 보스 조정 (11/13, `feature/boss-tuning`) — 개발 팀원(플레이어·보스) 확인 부탁
원리는 `HOW_IT_WORKS.md` 16장, 결정은 `DECISIONS.md` T1~T5. 팀 확인을 받은 내용이다.
- **HP만 바꿈:** `Enemy_Crocodile` 1260, `Enemy_Scorpion` 1470. 그림·몸 크기 등 다른 칸은 그대로다(그림은 개발 팀원이 넣을 예정).
- **`PlayerHealth`(플레이어 담당 파일):** 틱 피해 길 `TakeTickDamage(DamageInfo)`와 알림 `TickDamaged(int)`를 더했다. `TakeDamage`와 같은 처리(무적·보호막·축복·쓰러짐)를 하되 `HitAccepted`·`HpDamaged`는 보내지 않는다. **시간마다 조금씩 주는 피해(중독·장판 등)를 새로 만들면 `TakeTickDamage`를 써 주세요** — 그래야 정화가 끊기지 않는다.
- **바꾼 호출:** `PlayerBossEffects` 중독 틱(131행 근처)과 `Hit(..., tick)` 새 칸, `BossGroundZone`(독 장판 `tick: true`), `GasZone`(가스 대체 피해).
- **거북이 '움츠리기'(`TurtleShellTrait`):** 코드는 안 바꿨지만, 틱이 `HitAccepted`에서 빠져서 중독 중에도 2초 가만히 있으면 움츠러든다(명세서 "공격을 받지 않은 상태로 2초"와 같음). 다르게 하고 싶으면 `TickDamaged`도 들으면 된다.
- **독침:** `Pattern_Scorpion_Sting` 따라오는 시간 2초·회전 35°/초(시험값).
- **개발자 패널:** '건너뛴 보스: 처치 ↔ 정화' 토글(`StageLabFlow.DeveloperSkipAsPurified`), `StageLabFlow`의 `?.` → `!= null`.

## 14. 동물 이펙트 1묶음 — 여우·코뿔소·코브라 (11/14, `feature/animal-fx`) — 플레이어 담당 확인 부탁
원리는 `HOW_IT_WORKS.md` 17장, 결정은 `DECISIONS.md` A1~A6.
- **투사체 두 파일에 알림만 더함(판정은 그대로):** `FoxFireProjectile`·`CobraVenomProjectile`에 `internal static event Launched(투사체)`·`Ended(투사체, 부딪혔나)`와 비우기 한 줄. `Finish()` → `Finish(bool collided)`(적·벽에 부딪혔으면 true, 사거리·수명 끝이면 false). 이 이름을 바꾸면 이펙트가 같이 고쳐져야 한다.
- **이펙트가 읽는 것:** 근접 공격 `AttackPerformed`·`LastAttackPosition`·`LastAttackDirection`·`Data.Range`, `FoxLeapSkill` 세 알림·`LastTargetPosition`·`LastLandingPosition`, `FoxFireTrait.IsReady`, `PlayerTraits.HasTrait`, `PlayerSkillController.SkillUsed`, `PlayerMovement.MotionStarted`·`MotionEnded`(돌진이 주인), `RhinoChargeSkill.Slammed`·`LastSlamPosition`, `RhinoImpactTrait.ImpactTriggered`·`LastImpactPosition`, `CobraShotSkill.Fired`(탄을 쏜 바로 뒤에 알려야 한다 — 순서를 바꾸면 독니 비행이 안 보인다), 파티 칸의 `AnimalId`·`Attack`.
- **새 효과 넣기:** 시트를 `Art/Fx/동물/`에 넣고 `Editor/AnimalFxBuilder.cs`의 표에 한 줄 → 메뉴 **AniWay → 동물 이펙트 프리팹 만들기** → `AnimalFxData`에 칸.
- **다시 만들 그림(코브라):** 기본 공격 독침 선, 독 중첩 표시, 중독 지속 웅덩이(`DECISIONS.md` A6).
