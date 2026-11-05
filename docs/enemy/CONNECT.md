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
| F1 | 마우스 자리에 적 생성(Shift+F1은 다음 종류로) | F6 | 걸 상태 효과 고르기 |
| F2 | 모든 적 마비 1초 | F7 | 고른 효과를 모든 적에게(Shift+F7은 약한 효과) |
| F3 | 모든 적 삭제 | F8 | 머리 위 상태 글자 켜기·끄기 |
| F4 | 모든 적에게 피해 10 | F9 | 거리 지도 켜기·끄기 |
| F5 | 약해진 적 모두 정화 | F10 | 방 전체 보기 ↔ 게임 카메라 |

## 4. 합친 상태
- 적 코드와 플레이어 코드는 develop에 합쳐졌다. 새 작업은 develop에서 브랜치를 만들어 시작한다.
- `Assets/_Aniway/Scenes/Test.meta`의 폴더 번호 충돌은 합칠 때 정리됐다. `Enemies/Combat/HitScan.cs`도 한 벌이다.

## 5. 연결한 뒤 확인할 순서
연결 씬 `Scenes/Test/Player/Test_EnemyPlayerLink`에서 확인한다.

1. **시작:** Console에 빨간 오류가 없고, 왼쪽 위에 `플레이어 HP 100/100`과 `대시 준비(Space)`가 보인다.
2. **적 공격에 HP가 준다:** 코뿔소 곁에 서 있으면 '예고 · 뿔 올려치기' 뒤에 맞아서 `플레이어 HP 94/100`이 된다.
3. **대시 중에는 안 준다:** 예고가 뜨면 Space로 대시한다. 왼쪽 위가 잠깐 `대시 중(무적)`이 되고 HP는 그대로다. 그 뒤에는 `대시 2.8초 뒤`처럼 재사용 대기가 보인다.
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
| Foes | 적 프리팹 3개. 지금은 직접 넣는다. 나중에 동물 선택에서 안 고른 3종을 받을 자리다 |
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
