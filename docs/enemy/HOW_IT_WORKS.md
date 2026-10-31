# 임시 적 — 어떻게 돌아가나 (원리 설명)

> 적 코드의 참고서다: 파일별 원리 요약 · Unity 설정 순서(9장) · 초기값(10장). 적 3종 설계는 `ENEMY_PATTERNS.md`, 결정 기록은 `DECISIONS.md`.
> 교수님 질문 "어떤 조건에서, 어떤 알고리즘으로, 어떻게 돌아가나"에 답할 수 있게 쓴 문서. 코드와 같이 읽는다.
> 기준 명세서: 요구사항 명세서 v1.1 (10/31). Unity에서 아직 돌려 보지 않았다(참조 DLL 컴파일 검사만 통과 — 경고 0). 실행 확인은 Unity에서 해야 한다.

## 0. 한눈에 — 데이터가 흐르는 순서

```
EnemyData(에셋: HP·속도·공격 목록) ──▶ EnemyBrain(상태 머신) ──▶ EnemyAttackData.ShowTelegraph ──▶ AttackTelegraph(예고 그림)
                                            │                   └▶ EnemyAttackData.Perform ──▶ HitScan(범위 안 대상 찾기)
                                            │                                              └▶ ProjectilePool → EnemyProjectile
                                            ▼                                                        │
                                      EnemyHealth(HP) ◀── 플레이어 공격                      IDamageable.TakeDamage ◀──┘
                                                                                             (플레이어가 구현)
```

- **수치는 전부 에셋(ScriptableObject)에** 있다: `EnemyData`(적 한 종), `…AttackData`(공격 한 종). 코드에 숫자가 없다 → 인스펙터에서 바꾼다(명세서 QUR-002).
- **적은 플레이어 코드를 모른다.** `IDamageable`(피해 받기)과 `"Player"` 태그만 안다. 팀원이 만드는 플레이어는 `IDamageable`을 구현하고 태그·층만 맞추면 된다.

## 1. 상태 머신 — `EnemyBrain.cs`

**무엇:** 적의 행동을 7개 상태로 나누고, 한 번에 하나의 상태에만 있게 한다.

| 상태 | 하는 일 | 다음 상태로 가는 조건 |
|---|---|---|
| Spawn | 아무것도 안 함(스폰 직후 0.5초 무해 — 제안 규칙, 명세서에 없음) | 시간이 지나면 → Chase |
| Chase | 대상에게 다가감(멈춤 거리까지). 원거리형은 너무 가까우면 물러남 | 쓸 수 있는 공격이 있으면 → Telegraph |
| Telegraph | 예고 표시, 멈춰 있음 | 예고 시간이 지나면 → Attack / 마비되면 → Stunned |
| Attack | 공격 실행(`Perform` 코루틴) | 끝나면 → Recover |
| Recover | 빈틈. 멈춰 있음 | 회복 시간이 지나면 → Chase |
| Stunned | 마비. 아무것도 못 함 | 시간이 지나면 → Chase |
| Dead | HP 0 | 끝 |

**왜 상태 머신인가:** "예고 중에 또 공격을 시작한다", "죽었는데 움직인다" 같은 버그가 구조적으로 안 생긴다. 지금 상태를 보면 적이 무엇을 하는지 바로 안다(디버그 쉬움).

**알고리즘 — 공격 고르기(`TryStartAttack`)**
1. 대상까지 거리 d를 잰다.
2. 공격 목록을 돌며 `재사용 대기가 끝났고` AND `MinRange ≤ d ≤ MaxRange`인 것만 후보에 넣는다.
3. 후보가 없으면 계속 Chase. 있으면 **균등 무작위**로 하나 고른다(`Random.Range`).
   - 우선순위가 필요해지면 '가중치 추첨'으로 바꾸면 된다(후보마다 가중치를 두고 누적합으로 고름).

**알고리즘 — 공격 한 번(`AttackRoutine` 코루틴)**
```
조준 고정(aimDir·aimPoint = 예고 시작 순간의 대상 위치)
Telegraph: 예고 그림 보이기 → Telegraph초 기다림 → 예고 숨기기
Attack:    atk.Perform(...)가 끝날 때까지
Recover:   Recovery초 기다림
재사용 대기 기록(cooldownUntil[i] = 지금 + Cooldown) → Chase
```
- **조준을 예고 시작 때 고정하는 이유:** 플레이어가 예고를 보고 피할 수 있어야 한다(조작 편의·공정성). 끝까지 따라오면 못 피한다.
- **코루틴(IEnumerator)을 쓰는 이유:** "기다렸다가 → 하고 → 또 기다리는" 순서를 코드 순서 그대로 쓸 수 있다. `yield return new WaitForSeconds(t)`가 t초 동안 다른 프레임에 양보한다.
- **마비(`Stun`)**: `StopCoroutine`으로 진행 중인 공격을 끊고 예고를 숨긴다 → 팀 결정 "마비에 걸리면 예고 중이던 공격은 취소된다"를 그대로 코드로 옮긴 것.
- **맞아도 밀리지 않는다.** 넉백은 바람 속성의 상태 효과(SFR-008)라서, 바람 효과를 받을 때만 밀린다(상태 효과를 받는 기능을 만들 때 넣는다). 맞아도 하던 공격은 계속한다.
- **돌진 중 몸 통과(`PassThrough`)**: 돌진하는 동안 플레이어 몸과의 충돌을 잠깐 끈다(`Physics2D.IgnoreCollision`). 몸으로 밀어 버리면 '적 공격은 피해만' 규칙이 깨진다. 공격이 끝나거나 끊기면 `RestoreBody`로 되돌린다.

**물리 이동(`FixedUpdate`)**: Rigidbody2D의 속도를 직접 정한다. 물리 계산은 FixedUpdate(고정 간격)에서, 판단은 Update에서 — Unity 표준.

**대상 찾기**: `GameObject.FindGameObjectWithTag("Player")`를 대상이 없을 때 0.5초마다. 플레이어는 공통 몸체 하나라서(팀 기준 5.3) 교대해도 같은 오브젝트를 계속 쫓는다. 팀원 플레이어가 `SetTarget`을 불러 줘도 된다.

## 1-1. 길찾기 — `Navigation/NavGrid.cs` (D1-B2: BFS 거리 지도)

- **왜:** 직선으로만 다가가면 벽을 사이에 두었을 때 벽에 막혀 비빈다(이전 프로토타입의 '바보' 문제).
- **격자:** 방을 1m 칸으로 나눈다(`Size`·`Cell Size`). 칸마다 `Physics2D.OverlapBox`로 Wall 층 콜라이더가 겹치는지 보고, 겹치면 막힌 칸이다. 맵을 어떻게 만들든 벽에 Wall 층만 있으면 된다. 벽이 바뀌면 `Rebuild()`(컴포넌트 ⋮ 메뉴의 '벽 다시 읽기').
- **거리 지도(너비 우선 탐색, BFS):** 플레이어 칸 = 0. 큐에서 칸을 하나 꺼내, 상하좌우의 빈 칸 중 숫자가 없는 칸에 (내 숫자 + 1)을 적고 큐 뒤에 넣는다. 큐가 빌 때까지 되풀이한다. 큐는 먼저 넣은 칸을 먼저 꺼내므로(FIFO) 숫자가 작은 칸부터 채워지고, 처음 적힌 숫자가 곧 최단 걸음 수다. 막힌 칸에는 숫자가 없다.
- **다시 만드는 때:** 플레이어가 다른 칸으로 옮겼을 때만(`UpdateField`). 같은 칸이면 만들어 둔 지도를 그대로 쓴다. 방의 모든 적이 지도 하나를 같이 쓰므로 적이 많아져도 지도 계산은 늘지 않는다.
- **한 칸 가기(`TryGetStep`):** 이웃 8칸 중 숫자가 가장 작은 칸의 가운데로 간다(물러날 때는 가장 큰 칸). 대각선은 양옆 두 칸이 다 비었을 때만 간다(벽 모서리에 끼지 않게). 내 칸이 막힌 칸이면(벽이 조금 걸친 칸에 서 있으면) 숫자가 있는 이웃으로 빠져나온다.
- **두뇌와 연결(`EnemyBrain.ChaseVelocity`):** 몸 크기의 원을 플레이어까지 밀어 봐서(`CircleCast`) 벽에 안 걸리면 직선으로 간다(움직임이 자연스럽다). 걸리면 거리 지도를 따른다. 보이고 멈춤 거리 안이면 멈춘다. 원거리형은 너무 가까우면 숫자가 커지는 칸으로 물러난다(벽을 등지지 않게). 방에 `NavGrid`가 없으면 예전처럼 직선이다.
- **벽 너머 공격 막기:** 적과 플레이어 사이에 벽이 있으면(가는 선 `Linecast`) 공격을 시작하지 않고, 공격이 나가도 벽 뒤의 대상은 맞지 않는다(`EnemyAttackData.Hit`). 포물선 포격만 벽을 넘는다(`LobAttackData.IgnoresWalls`).
- **눈으로 보기:** 플레이 중에 Hierarchy에서 `NavGrid`를 고르면 씬 창에 빨간 칸(벽) · 파란 칸(플레이어에 가까울수록 진함) · 흰 선(다음에 갈 칸 쪽) · 숫자(걸음 수)가 그려진다.

## 2. 전략 패턴 — `EnemyAttackData.cs`와 자식들

**무엇:** 공격의 공통 부분(이름·피해·예고·회복·재사용 대기·사거리)은 부모 클래스에, 종류마다 다른 부분(모양·동작)은 자식 클래스가 `ShowTelegraph`·`Perform` 두 함수를 채운다.

**왜:** `EnemyBrain`은 공격이 부채꼴인지 투사체인지 몰라도 된다. 공격 종류를 늘릴 때 상태 머신을 안 건드린다 = 새 파일 하나 추가. (SFR-019 "6종 모두 적 버전의 공격 패턴"을 데이터 조합으로 만들기 위한 구조.)

**규칙 강제:** `OnValidate`에서 예고가 0.4초보다 작으면 0.4로 올린다. 인스펙터에서 0.2를 넣어도 저장되지 않는다.

| 자식 | 모양 | 판정 |
|---|---|---|
| `BurstAttackData` 주변 파동 | 자기 둘레 원 | `HitScan.Circle` |
| `MeleeArcAttackData` 근접 부채꼴 | 바라보는 방향 ±HalfAngle, 반지름 Radius | `HitScan.Sector` |
| `ProjectileAttackData` 투사체 | Count발을 SpreadDegrees 안에 고르게 | 투사체가 닿을 때(`OnTriggerEnter2D`) |
| `LineAttackData` 직선 | 바라보는 방향 Length × Width 직사각형 | `HitScan.Box` |
| `ChargeAttackData` 돌진 | 예고 직선을 따라 Duration초 동안 Speed로 달림 | 물리 한 걸음마다 몸 둘레 `HitScan.Circle`, 대상마다 1번 |
| `LeapAttackData` 도약 | 착지점(최대 MaxDistance) 원 | 착지 순간 `HitScan.Circle` |
| `LobAttackData` 포물선 투사체 | 착탄점(최대 MaxDistance) 원. 날아가는 동안도 표시 | FlightTime 뒤 착탄 원 `HitScan.Circle` (도중엔 안 맞음) |

**돌진의 원리:** 공격 데이터가 `owner.AttackVelocity`를 정하면 상태 머신의 FixedUpdate가 그 속도로 몸을 옮긴다(공격 데이터는 Rigidbody를 직접 만지지 않는다). 매 물리 걸음(`WaitForFixedUpdate`)마다 몸 둘레를 검사하고, 이미 맞은 대상 목록(`_already`)에 있으면 건너뛴다. `EnemyBrain.OnCollisionEnter2D`가 벽 층 충돌 시각을 기록하고, 돌진은 "이번 돌진 시작 이후에 벽에 닿았나"로 판단해 멈춘다. 벽에 박힌 뒤의 빈틈(행동 불가)은 코루틴 안에서 `Stun`을 직접 부르면 자기 자신이 끊기므로 `RequestStun`으로 예약하고, 공격이 끝난 뒤 상태 머신이 준다. ('기절'은 명세서에서 보스의 영구 기절에만 쓰는 말이라 잡몹은 '빈틈'이라고 부른다.)

**도약의 원리:** 땅 위 위치는 시작점→착지점을 `Lerp`(직선 보간)로, 높이는 `4·H·t·(1−t)`(t=0.5에서 최고인 포물선)로 계산한다. 공중에서는 몸 콜라이더를 꺼서 다른 몸을 밀지 않는다. 예고와 실행이 **같은 함수**(`LandingPoint`)로 착지점을 계산하므로 예고한 자리에 정확히 떨어진다.

## 3. 범위 판정 — `HitScan.cs`

- **원:** `Physics2D.OverlapCircle` — 반지름 안의 콜라이더를 전부 가져온다.
- **부채꼴:** 원 안의 콜라이더를 가져온 뒤, 중심→대상 벡터와 바라보는 벡터 사이 각도(`Vector2.Angle`, 내적 기반)가 HalfAngle 이하인 것만 남긴다. "원 + 각도 조건" 두 단계.
- **직사각형:** `Physics2D.OverlapBox`(중심·크기·회전각). 아직 쓰는 공격은 없다(물대포용으로 준비).
- 콜라이더 → `GetComponentInParent<IDamageable>()`로 '몸'을 찾고, 한 몸이 콜라이더를 여러 개 가져도 **한 번만** 맞는다(`result.Contains`).
- 버퍼 배열(32칸)을 재사용해서 매 공격마다 메모리를 새로 만들지 않는다.

## 4. 투사체 — `EnemyProjectile.cs` + `ProjectilePool.cs`

- **움직임:** Kinematic Rigidbody2D를 `MovePosition`으로 매 물리 프레임 `방향 × 속도 × dt`만큼 옮긴다. 날아간 거리를 더해 가다 MaxDistance를 넘으면 사라진다.
- **유도:** 대상 쪽으로 가고 싶은 각도(`Vector2.SignedAngle`)를 재서, 이번 프레임에 허용된 각도(`HomingDegreesPerSecond × dt`)만큼만 튼다(`Clamp`). 그래서 완만하게 휜다 — 대시로 피할 수 있다.
- **산탄:** i번째 발 각도 = `Lerp(−Spread/2, +Spread/2, i/(Count−1))` → 부채처럼 고르게 퍼진다. 1발이면 0도.
- **맞기:** 트리거 콜라이더 `OnTriggerEnter2D`. 상대 층이 벽이면 사라지고, 플레이어 층이면 `TakeDamage` 후 사라진다. 층 검사는 비트 연산(`1 << layer`와 LayerMask의 `&`).
- **오브젝트 풀:** Unity 기본 `ObjectPool<T>`. 사라질 때 `Destroy` 대신 `SetActive(false)`로 꺼 두고, 다음에 꺼내 쓴다. 생성·파괴 비용과 끊김을 없앤다(투사체는 많이 생기므로). 프리팹마다 풀 하나.

## 5. 예고 표시 — `AttackTelegraph.cs`

- **원·직사각형:** 스프라이트 하나를 바꿔 끼운다. 반지름 r인 원 = 스프라이트 월드 크기(`sprite.bounds.size.x`)로 나눠 `localScale`을 정한다. 직사각형은 길이·폭을 각각 나누고 방향 각도로 회전.
- **부채꼴:** 런타임에 메시를 만든다. 정점 0 = 중심, 나머지 = −HalfAngle…+HalfAngle을 24조각으로 나눈 호 위의 점(`cos·sin × r`). 삼각형 `(0, i, i+1)`을 이어 붙이면 부채가 된다(삼각형 팬). 로컬 좌표로 만들고 회전은 Transform이 맡는다.
- **깜빡임:** 보이는 동안 투명도를 `PingPong`으로 0.3↔0.7 오르내린다.

## 6. HP — `EnemyHealth.cs`

- `IDamageable` 구현. 피해 → HP 감소 → `OnDamaged`(UnityEvent, HP 바 연결용) → 0이면 `OnDied` + `EnemyBrain.OnDied()`(모든 행동 정지). 0이 아니면 아무것도 바꾸지 않는다 — 맞아도 밀리지도 끊기지도 않는다.
- `IsWeakened` = HP < 최대 × 0.35 → 정화 담당이 이 값을 본다.

## 7. 공통 약속 — `IDamageable`·`DamageInfo` (`Assets/_Aniway/Scripts/Common/`)

- 플레이어 동물과 적이 **같은 인터페이스**로 맞는다. 공격 코드가 상대가 누구인지 몰라도 된다.
- `DamageInfo`는 피해량·속성·공격 이름·때린 오브젝트를 묶어 넘긴다. 받는 쪽이 무적·쓰러짐 원인 기록을 처리한다. 상태 효과(넉백 포함)는 넣지 않고 따로 요청한다(팀 기준 5.4).

## 8. 시험 도구 — `Dev/`

- `TestPlayerDummy`: WASD 이동(Input System `Keyboard.current`), 맞으면 콘솔 출력, R로 HP 회복. **진짜 플레이어가 생기면 지운다.**
- `EnemyTestSpawner`: F1 마우스 자리에 적 생성 · F2 모든 적 1초 마비(예고가 끊기는지 확인) · F3 모든 적 삭제.

## 9. Unity 설정 순서 (한 번)

> 층 5개(Player 6 · Enemy 7 · PlayerAttack 8 · EnemyProjectile 9 · Wall 10)와 Physics 2D 충돌 표는 공용 PR에서 설정했다. 메뉴 이름은 Mac 기준(Windows도 같다), 단축키는 Mac(⌘) 기준.

1. **폴더**: 팀 폴더 `Assets/_Aniway` 안에 `ScriptableObjects/Enemies` · `Prefabs/Enemies` · `Scenes/Test/Enemies` (코드는 팀원이 만든 `_Aniway/Scripts/Enemies`, 이름은 팀원의 복수형 규칙을 따른다) — `/`는 '폴더 안의 폴더'라는 뜻이다(이름에는 `/`를 쓸 수 없다). 새 폴더는 Project 창에서 오른쪽 클릭한 폴더 안에 생긴다(Create → Folder).
2. **시험 씬** `Test_Enemy`: File → New Scene → `Lit 2D (URP)`(없으면 `Basic 2D`) → File → Save As… → `Assets/_Aniway/Scenes/Test/Enemies/Test_Enemy`.
   - Main Camera: Orthographic, Size 6.
   - 도형이 까맣게 보이면 + → Light → Global Light 2D를 추가한다(URP 2D).
3. **시험용 플레이어** `TestPlayer`: + → 2D Object → Sprites → Square · 위치 X −4 · **Tag = Player, Layer = Player** · Rigidbody 2D(Gravity Scale 0, Freeze Rotation Z) · Circle Collider 2D · `TestPlayerDummy`.
4. **벽** `Wall`: + → 2D Object → Sprites → Square · 위치 X 0 · Scale (1, 6) · **Layer = Wall** · Box Collider 2D.
   - **길찾기 격자** `NavGrid`: + → Create Empty · 위치 (0, 0) · `NavGrid`(Size 24 × 14 · Cell Size 1 · Wall Layers = Wall). 방(시험 씬)마다 하나, 크기는 방에 맞춘다.
5. **적 데이터** `Enemy_Temp`: `Assets/_Aniway/ScriptableObjects/Enemies`에서 Create → AniWay → 적 → 적 데이터. 1단계는 Attacks를 비워 둔다.
6. **적 프리팹** `Enemy_Temp`
   - 루트(Create Empty): **Layer = Enemy** · Rigidbody 2D(Dynamic, Gravity Scale 0, Freeze Rotation Z, Interpolate) · Circle Collider 2D(Radius 0.35) · `EnemyBrain` · `EnemyHealth`
   - 자식 `Body`: 2D Object → Sprites → Circle · Scale 0.7 · 색 아무거나 (도약 때 위로 뜨는 연출을 이 자식이 맡는다)
   - 자식 `Telegraph`: Sprite Renderer(스프라이트 비움, Order in Layer −1) · `AttackTelegraph`(Shape = 이 Sprite Renderer, Circle Sprite·Square Sprite = 스프라이트 선택 창에서 "Circle"·"Square" 검색)
   - `EnemyBrain`: Data = 5의 에셋, Telegraph = 자식 `Telegraph`, Sprite = 자식 `Body`, Target Layers = Player, Wall Layers = Wall
   - Hierarchy의 `Enemy_Temp`를 `Assets/_Aniway/Prefabs/Enemies`로 끌어다 놓아 프리팹으로 만들고, 씬에 있는 것은 지운다.
7. **생성기** `EnemySpawner`: Create Empty · `EnemyTestSpawner`(Enemy Prefab = 6의 프리팹) · ⌘S로 씬 저장.
8. **돌려 보기**: ▶ → Game 창을 한 번 클릭 → 마우스 자리에 F1(Mac은 fn+F1)로 적 생성 · F2 모두 마비 1초 · F3 모두 삭제 · WASD 이동 · R 시험용 플레이어 되살리기.
   - 벽을 사이에 두면 적이 벽 끝으로 돌아온다. 플레이 중 Hierarchy에서 `NavGrid`를 고르면 씬 창에 걸음 수가 보인다(Game 탭을 끌어 Scene 옆에 두면 둘을 같이 본다).
9. **공격 단계부터(5단계 이후)**: 투사체 프리팹 `EnemyProjectile`(SpriteRenderer Circle·크기 0.3 · Rigidbody 2D **Kinematic**·Gravity 0 · Circle Collider 2D **Is Trigger ✓**·반지름 0.15 · `EnemyProjectile` · **Layer = EnemyProjectile**)과 공격 에셋 8개(Create → AniWay → 적 → …)를 만들어 적 데이터의 Attacks에 넣는다. 초기값은 10장.

## 10. 임시 적 초기값 (팀 결정 전까지)

| 에셋 | 값 |
|---|---|
| 적 데이터 | HP 60 · 속도 3 · 멈춤 1.2 · 물러남 0 · 스폰 무해 0.5 · 약해짐 35% |
| 근접 물기 | 피해 5 · 예고 0.6 · 회복 0.5 · 재사용 2.0 · 사거리 0~2.0 · 반지름 1.8 · 반각 50° |
| 주변 파동 | 피해 6 · 예고 0.8 · 회복 0.6 · 재사용 4.0 · 사거리 0~1.8 · 반지름 1.6 |
| 독침(단발) | 피해 4 · 예고 0.5 · 회복 0.4 · 재사용 2.5 · 사거리 2.5~8 · 속도 8 · 거리 10 · 유도 0 |
| 산탄 3발 | 피해 3 · 예고 0.7 · 회복 0.5 · 재사용 5.0 · 사거리 2~7 · 3발 · 퍼짐 40° · 속도 6 · 거리 9 · 유도 60°/초 |
| 물대포(직선) | 피해 6 · 예고 0.8 · 회복 0.5 · 재사용 3.0 · 사거리 0~6 · 길이 6 · 폭 0.8 |
| 돌진 | 피해 7 · 예고 1.0 · 회복 0.8 · 재사용 5.0 · 사거리 3~9 · 속도 11 · 0.6초 · 몸 반경 0.7 · 벽 빈틈 1.5 |
| 덮치기(도약) | 피해 6 · 예고 1.0 · 회복 0.6 · 재사용 4.0 · 사거리 1.2~5.5 · 0.45초 · 최대 5.5 · 착지 반경 1.3 · 높이 1.5 |
| 독 포격(포물선) | 피해 6 · 예고 0.8 · 회복 0.4 · 재사용 3.2 · 사거리 2.5~9 · 비행 0.7초 · 최대 9 · 착탄 반경 1.2 · 높이 2.2 |

임시 적 하나에 7개를 다 넣어도 되고(시험용), 종류별로 적 데이터를 따로 만들어도 된다. 7개를 다 넣으면 거리에 따라 쓸 수 있는 것 중 무작위로 고른다.

피해 기준: 플레이어 기준 피해 10 = 100%(명세서), 이전 프로토타입 테스트에서 잡몹 피해를 절반으로 낮추기로 한 것을 반영한 값.

## 11. 교수님께 설명하는 말 (3~5줄)

- "적은 **상태 머신**입니다. 스폰 → 추격 → 예고 → 공격 → 회복의 다섯 상태를 돌고, 마비만 예고와 공격을 끊습니다. 한 상태에서만 행동하므로 '예고 중에 또 공격' 같은 버그가 구조적으로 생기지 않습니다."
- "공격은 **전략 패턴**으로 만들었습니다. 공통 틀(예고·피해·재사용 대기)은 부모 클래스, 모양과 동작은 자식 클래스가 채웁니다. 적 본체는 공격 종류를 모르기 때문에 새 공격을 파일 하나로 추가합니다."
- "판정은 Physics2D의 **원 겹침 검사**를 기본으로, 부채꼴은 **벡터 사이 각도**(내적)로 한 번 더 거릅니다. 투사체는 **오브젝트 풀**에서 꺼내 쓰고 돌려줍니다."
- "모든 수치는 **ScriptableObject 에셋**에 있어서 코드를 고치지 않고 인스펙터에서 밸런스를 바꿉니다. 예고 0.4초 이상처럼 우리가 정한 규칙은 OnValidate가 강제합니다."
- "적은 **너비 우선 탐색(BFS)으로 만든 거리 지도**를 따라 벽을 돌아옵니다. 플레이어 칸을 0으로 두고 이웃 칸에 1, 2, 3…을 적으면, 숫자가 작아지는 칸을 따라가는 것만으로 최단 경로가 됩니다. 지도 하나를 방의 모든 적이 같이 써서 적이 많아도 지도 계산은 한 번입니다."
- "플레이어와 적은 **IDamageable** 하나로 피해를 주고받습니다. 그래서 적 코드가 플레이어 코드에 의존하지 않고 따로 개발·시험할 수 있었습니다."
