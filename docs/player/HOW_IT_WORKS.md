# 여우 기본 조작: 이동·공격 표시·대시·여우불 도약

## 이번에 만든 것

- 공통 플레이어 몸체 하나, WASD 이동, 마우스 조준 방향 표시.
- 좌클릭을 누르고 있는 동안 공격 간격마다 조준 방향에 공격 부채꼴의 테두리를 잠깐 표시한다. 버튼을 놓으면 반복을 멈춘다. 공격 간격 0.4초·반지름 1.5 단위·전체 각도 90도는 사용자가 선택한 시험값이다.
- 버튼 유지와 반복 처리는 모든 동물의 공통 규칙이다. 현재 연결한 실제 공격은 여우용 근접 표시뿐이며, 다른 동물의 투사체·산탄·최종타는 아직 구현하지 않았다.
- 부채꼴은 표시되는 동안 몸체의 이동을 따라온다. 한 번 표시된 공격의 방향은 시작 순간의 방향을 유지하고, 다음 공격은 최신 조준 방향을 사용한다.
- 주황색 도형은 여우 임시 표시물이며 정식 그림·애니메이션이 아니다.
- 청록색 표시물이 조준 방향을 나타낸다. 물리 몸체와 여우 도형은 회전하지 않는다.
- 현재 공격은 입력·간격·범위 표시까지다. 적을 찾는 충돌 검사와 실제 피해 전달은 사용자의 요청으로 보류했다. 공통 피해 파일은 develop 병합으로 들어왔지만 아직 호출하지 않는다.
- Space 일반 대시를 구현했다. 거리 3·지속 0.2초는 사용자 선택 시험값, 재사용 대기 3초는 명세서 초기값이다.
- 우클릭 1회로 여우불 도약을 사용한다. 조준 위치까지 최대 5단위를 0.4초에 이동하며, 재사용 대기는 6초, 비용은 포만감 15다. 벽 앞 실제 착지 위치에 반경 2의 원을 잠깐 표시한다.
- 여우 한 마리의 시험용 포만감 검사·소모를 구현했다. 100에서 시작하며 현재 값은 컴포넌트에만 저장한다.
- 습성·파티·교대·HP·피해·상태 효과·포만감 시간 감소/음식/고갈 약화는 아직 없다. 대시·도약 무적은 상태만 제공하며 실제 피해 수신과의 연결은 남아 있다.
- 관련 요구사항은 SFR-004의 이동·기본 공격 입력, SFR-045의 여우 기본 공격 표시, QUR-002의 데이터 분리 부분이다. 해당 요구사항 전체를 구현 완료한 것은 아니다.

## 바로 실행하기

1. Unity Hub에서 `C:\UnityProjects\Aniway`를 **6000.3.27f1**로 연다.
2. Project 창에서 `Assets/_Aniway/Scenes/Test/Player/Test_PlayerBase.unity`를 두 번 클릭한다.
3. Game 창을 16:9로 설정하고 Play를 누른 뒤 Game 창을 클릭한다.
4. WASD로 주황색 도형을 움직인다. 마우스를 옮겨 청록색 조준 표시를 확인한다.
   좌클릭을 누르고 있으면 0.4초 간격으로 노란 부채꼴 테두리가 반복된다. 각 표시는 0.12초 동안 보인다. 버튼을 놓으면 다음 공격을 예약하지 않는다. 다시 누를 때 이전 공격 간격이 남았다면 그 시간이 끝난 뒤 공격한다.
5. Play를 종료한 후 수정한 씬이나 에셋을 저장한다. Play 중 변경한 값은 종료 시 되돌아갈 수 있다.

시험 씬은 고정 카메라·격자·테두리 벽으로 구성했다. 격자 간격은 1 Unity 단위다. 카메라 추적은 이번 범위에 포함하지 않는다.

## 파일별 역할

| 파일 | 역할 |
| --- | --- |
| `Assets/_Aniway/Scripts/Characters/PlayerInputReader.cs` | Input System에서 이동과 마우스 화면 위치를 읽는다. |
| `Assets/_Aniway/Scripts/Characters/PlayerMovement.cs` | 입력 방향과 이동 속도로 Rigidbody2D의 속도를 정한다. |
| `Assets/_Aniway/Scripts/Characters/PlayerAim.cs` | 화면 좌표를 게임 공간으로 바꾸고 AimPivot을 회전한다. |
| `Assets/_Aniway/Scripts/Characters/PlayerMovementData.cs` | 코드 수정 없이 바꿀 이동 속도 데이터의 형식이다. |
| `Assets/_Aniway/Scripts/Characters/PlayerAttackController.cs` | 모든 동물의 유지 입력·공격 간격을 공통 처리하고 연결된 공격 컴포넌트를 실행한다. |
| `Assets/_Aniway/Scripts/Characters/PlayerAttackBehaviour.cs` | 개별 공격이 제공해야 하는 간격과 공격 한 번 실행의 약속이다. 직접 붙이는 컴포넌트가 아닌 추상 부모 클래스다. |
| `Assets/_Aniway/Scripts/Characters/PlayerMeleeAttack.cs` | 여우용 근접 공격 한 번을 시작하고 위치·방향을 기록한다. 입력·반복 처리는 하지 않는다. |
| `Assets/_Aniway/Scripts/Characters/PlayerMeleeAttackData.cs` | 공격 간격·범위·표시 시간 데이터의 형식이다. 피해 값은 아직 없다. |
| `Assets/_Aniway/Scripts/Characters/PlayerAttackPreview.cs` | 공격 시작 알림을 받아 LineRenderer로 부채꼴 테두리를 표시한다. |
| `Assets/_Aniway/Scripts/Characters/Input/PlayerControls.inputactions` | WASD·마우스 절대 위치·좌클릭만 정의한 전용 입력 에셋이다. |
| `Assets/_Aniway/ScriptableObjects/Player/FoxMovement_Test.asset` | 사용자가 선택한 이동 속도 시험값 **5 단위/초**를 저장한다. |
| `Assets/_Aniway/ScriptableObjects/Player/FoxMelee_Test.asset` | 공격 간격 **0.4초**, 반지름 **1.5**, 전체 각도 **90도**와 표시 시간 0.12초를 저장한다. |
| `Assets/_Aniway/Prefabs/Player/PlayerBase.prefab` | 몸체·물리 컴포넌트·입력·이동·조준·표시물을 묶는다. |
| `Assets/_Aniway/Scenes/Test/Player/Test_PlayerBase.unity` | 원래 SampleScene과 분리한 개인 시험 씬이다. |
| `Assets/_Aniway/Scenes/Test/Player/PlayerTestSquare.png` | 시험용 도형에 사용하는 흰색 사각형이다. |

## 실행 흐름

1. `Awake`: 이동 스크립트가 몸체와 입력 컴포넌트를 찾고, 조준 스크립트가 카메라를 찾는다.
2. `PlayerInputReader.OnEnable`: 입력 에셋을 플레이어 전용으로 복사하고 Player 입력 맵을 켠다.
3. `PlayerInputReader.Update`: `Move`와 `AimPosition`을 읽는다. 다른 게임 스크립트는 장치를 직접 읽지 않는다.
4. `PlayerMovement.FixedUpdate`: 방향 × 이동 속도를 `Rigidbody2D.linearVelocity`에 넣는다.
5. `PlayerAim.LateUpdate`: 마우스에서 나온 카메라 광선과 플레이어 XY 평면의 교점을 구한다. 플레이어에서 교점으로 향하는 방향으로 표시용 자식을 회전한다.
6. `OnDisable`: 입력 맵과 입력값을 끄고, 이동 컴포넌트가 꺼지면 물리 속도도 0으로 만든다.
7. 다시 켜면 같은 런타임 입력 복사본을 재사용한다. 이벤트 구독을 누적하지 않는 읽기 방식이다. 오브젝트가 파괴되면 복사본도 정리한다.

공격 흐름은 다음과 같다.

1. InputReader의 Update가 `Attack.IsPressed()`로 현재 좌클릭을 누르고 있는지 읽어 `AttackHeld`에 저장한다. 누른 순간만 나타내는 `AttackPressedThisFrame`도 남아 있지만, 연속 공격에는 유지 상태를 사용한다.
2. PlayerAim의 LateUpdate가 현재 마우스 위치로 조준 방향을 갱신한다.
3. PlayerAttackController는 실행 순서 100의 LateUpdate에서 최신 방향을 사용한다. 좌클릭을 누르고 있고 공격 간격이 끝났으면, Attack Behaviour에 연결된 컴포넌트의 `TryAttack(direction)`을 호출한다. 성공한 경우 그 공격 컴포넌트의 간격으로 다음 가능 시각을 기록한다. 반복 호출이나 코루틴을 따로 시작하지 않는다.
4. 현재 연결한 PlayerMeleeAttack이 한 번의 시작 위치·방향을 기록하고 `AttackPerformed` 알림을 보낸다. PlayerAttackPreview는 플레이어 자식 LineRenderer의 좌표로 부채꼴 선을 그린다. 그래서 표시 중 이동하면 선 전체가 몸체를 따라온다. 방향은 그 공격이 시작된 순간의 방향을 유지한다.
5. 표시 시간이 지나면 선만 숨긴다. 표시 시간은 공격 간격과 별개다.
6. Preview를 끌 때 알림 구독을 해제하고 선을 숨긴다. 재활성화해도 구독이 중복되지 않는다. 공격 간격은 컴포넌트를 껐다 켜서 초기화하지 않는다.

입력 또는 몸체가 비활성화된 동안에는 공격하지 않는다. 다시 켰을 때 버튼을 여전히 누르고 있으면 유지 상태를 다시 검사하고 남아 있는 공격 간격에 맞춰 이어간다. 이를 위해 플레이어 전용 런타임 공격 액션에서 `wantsInitialStateCheck`를 켠다. 공용 입력 에셋·프로젝트 설정은 변경하지 않는다.

모든 동물이 누르고 반복한다는 규칙만 공통이다. 공격 간격은 개별 공격 컴포넌트가 제공하므로 동물마다 다른 값을 사용할 수 있다. 지금의 0.4초를 모든 동물에게 확정한 것은 아니다.

추후 다른 공격을 만들 때는 PlayerAttackBehaviour를 상속한 컴포넌트에 `AttackInterval`과 `TryAttack(direction)`을 구현하고, 컨트롤러의 Attack Behaviour에 연결한다. 투사체 발사·산탄·연속 타수 같은 개별 동작은 그 컴포넌트가 맡는다. 비슷한 근접 공격은 데이터로 재사용할 수 있다. 파티·동물 교대 시 연결을 바꾸는 기능 자체는 아직 구현하지 않았다.

공격의 `LastAttackPosition`은 시작 순간의 기록으로 남긴다. 이동을 따라오는 것은 표시물이다. 실제 적중 검사와 피해는 계속 보류 중이므로, 이 연출 변경으로 지속 피해 판정을 추가한 것은 아니다.

`AttackPerformed?.Invoke()`의 `?.`는 일반 C# 알림(델리게이트)에 사용한다. UnityEngine.Object의 null 검사와는 다르다.

`Update`와 `FixedUpdate`는 호출 간격이 다르다. 매 프레임 입력을 저장하고, 물리 갱신 시점에는 저장된 값을 사용한다. `linearVelocity`는 이미 초당 속도이므로 여기에 `deltaTime`을 다시 곱하지 않는다.

대각선 방향은 길이가 1을 넘지 않도록 제한한다. 따라서 W+D를 눌러도 직선보다 빠르지 않다.

마우스가 플레이어 한가운데 있으면 방향을 새로 만들 수 없으므로 마지막 유효 방향을 유지한다. 초기 표시 방향은 오른쪽이다.

## 씬을 직접 다시 구성하는 순서

1. 기존 공용 씬은 덮어쓰지 말고, 기본 2D 씬을 `Assets/_Aniway/Scenes/Test/Player/` 아래 새 이름으로 저장한다.
2. 빈 오브젝트 `PlayerBase`를 만들고 위치를 `(0, 0, 0)`, 태그를 기본 제공 `Player`, Layer를 공용 `Player`로 설정한다. 태그와 Layer는 서로 다른 설정이다.
3. `Rigidbody2D`를 추가한다. Body Type은 Dynamic, Gravity Scale과 Linear Damping은 0, Constraints는 Freeze Rotation Z로 설정한다. Interpolate와 Continuous 충돌 검출을 사용한다.
4. `BoxCollider2D`를 추가하고 Size를 `(0.8, 0.8)`로 설정한다. Is Trigger는 끈다. 이 크기는 시험 도형 기준이며 정식 동물 충돌 크기가 아니다.
5. `PlayerInputReader`, `PlayerMovement`, `PlayerAim`을 추가한다.
6. PlayerInputReader의 Input Actions에 `PlayerControls.inputactions`, PlayerMovement의 Movement Data에 `FoxMovement_Test`를 연결한다.
7. PlayerBase의 자식으로 SpriteRenderer가 있는 `FoxPlaceholder`와 빈 `AimPivot`을 만든다.
8. AimPivot 아래 SpriteRenderer 도형을 만들고 오른쪽(+X)에 배치한다. PlayerAim의 Aim Pivot에 이 부모를 연결한다.
9. Main Camera 태그의 직교 카메라를 `(0, 0, -10)`에 둔다. PlayerAim의 Aim Camera에 직접 연결하거나, 비워 두어 실행 시 Main Camera를 찾게 한다.
10. PlayerBase를 `Assets/_Aniway/Prefabs/Player/`에 끌어 프리팹으로 저장한다. 씬에 따라 바뀌는 카메라는 프리팹에 저장하지 않고 씬 인스턴스에서 연결한다.
11. PlayerBase에 PlayerAttackController, PlayerMeleeAttack과 PlayerAttackPreview를 추가한다. PlayerMeleeAttack의 Attack Data에 `FoxMelee_Test`를 연결하고, PlayerAttackController의 Attack Behaviour에 이 PlayerMeleeAttack 컴포넌트를 연결한다. PlayerAttackBehaviour 추상 부모는 직접 추가하지 않는다.
12. 자식 `AttackPreview`에 LineRenderer를 추가한다. Use World Space를 끄고 `AttackPreview.mat`을 연결한다. Width는 0.04, Sorting Order는 15, Loop는 끈다. 이 LineRenderer를 PlayerAttackPreview의 Outline에 연결한다. 선의 좌표·활성 상태는 실행 중 코드가 관리한다.

제공한 시험 씬과 프리팹에는 위 연결이 이미 들어 있다. PlayerBase 루트(물리 몸체)는 공용 `Player` Layer, 시험 씬의 TestWall 4개는 `Wall` Layer를 사용한다. 직접 벽을 만들 때도 BoxCollider2D와 `Wall` Layer를 설정한다. 표시용 자식에는 콜라이더가 없으며 Default Layer를 유지한다. 부채꼴은 선 표시이므로 투사체용 PlayerAttack Layer를 붙이지 않는다. 공용 TagManager·Physics 2D 설정 자체는 수정하지 않았다.

## 일반 대시 사용과 구조 (2026-11-01)

### 바로 확인하기

1. 위 개인 시험 씬을 연다. 프리팹 연결은 이미 완료되어 새 컴포넌트를 직접 붙일 필요가 없다.
2. D를 누르며 Space를 한 번 누르면 오른쪽으로 대시한다. 마우스가 왼쪽이어도 이동 입력이 우선이다. 대각선도 같은 거리다.
3. 이동 키를 놓고 마우스를 위로 옮긴 뒤 Space를 누르면 위로 대시한다. 대시 시작 방향을 끝까지 유지하며 키 해제·마우스 이동으로 꺾이지 않는다.
4. 벽이 없으면 3단위를 0.2초에 이동한다. 벽 앞에서는 물리 충돌로 이동 거리가 짧아진다. 몸체를 순간이동시키거나 벽의 충돌을 끄지 않는다.
5. 대시 중 Body 도형이 하늘색으로 표시된다. 종료·취소 후 원래 색으로 돌아온다. 정식 애니메이션이나 피해 차단 검증 결과는 아니다.
6. 시작 후 3초가 지나야 다시 쓸 수 있다. Space는 누르는 순간만 사용하며 꾹 눌러 자동 반복하지 않는다. 재사용 대기 중 누른 입력도 예약하지 않는다.
7. 대시 중에는 새 기본 공격을 시작하지 않고 이전 부채꼴도 숨긴다. 좌클릭을 계속 누르고 있으면 대시 종료 후 기존 공격 간격에 따라 반복 공격을 재개한다. 같은 프레임에 Space와 좌클릭을 누르면 대시가 우선한다.

### 파일별 역할과 연결

모든 새 스크립트는 `Assets/_Aniway/Scripts/Characters/`에 있다.

| 파일 | 역할·인스펙터 연결 |
| --- | --- |
| PlayerDashData.cs | 거리·지속시간·재사용 대기의 기본값 형식이다. |
| PlayerDash.cs | Space 입력을 받아 방향을 정하고 공통 이동에 대시를 요청한다. Dash Data에 PlayerDash_Test를 연결한다. |
| PlayerStatCalculator.cs | 기본 수치와 실행 중 배율로 실제 걷기 속도·대시 거리·대기시간을 계산한다. 인스펙터 연결은 없다. |
| PlayerDashPreview.cs | Body SpriteRenderer의 색으로 대시 상태를 표시한다. Body Renderer에 FoxPlaceholder 아래 Body를 연결한다. |
| PlayerMovement.cs | 걷기와 요청받은 이동을 같은 Rigidbody2D로 실행한다. 기존 Movement Data 연결을 유지한다. |
| PlayerInputReader.cs | 전용 입력 에셋에 추가한 Dash(Space)의 누른 순간을 한 곳에서 읽는다. 기존 이동·조준·공격 입력도 그대로 읽는다. |
| PlayerAttackController.cs | 공통 이동이 대시·도약 같은 동작을 수행 중이면 기본 공격 시작을 막는다. |
| PlayerAttackPreview.cs | 공통 이동 시작 알림을 받으면 기존 부채꼴을 숨긴다. |

데이터 에셋은 `Assets/_Aniway/ScriptableObjects/Player/PlayerDash_Test.asset`이다. 인스펙터 Distance 3, Duration 0.2, Cooldown 3을 바꾸면 코드를 수정하지 않고 시험할 수 있다. 새 에셋은 Create → AniWay → Player → Dash Data에서 만든다. 재구성할 때는 PlayerBase에 PlayerStatCalculator·PlayerDash·PlayerDashPreview를 추가하고 위 참조를 연결한다. Player 태그·Layer와 기존 Rigidbody2D·Collider2D는 유지한다.

### 함수 호출 흐름

1. InputReader.Update가 Space의 `WasPressedThisFrame()`을 DashPressedThisFrame에 저장한다.
2. Aim.LateUpdate(기본 실행 순서)가 같은 프레임의 마우스 조준을 갱신한다.
3. Dash.LateUpdate(순서 50) → TryDash가 재사용 대기·입력 활성 여부를 검사하고, 이동 방향 우선으로 방향을 정한다. StatCalculator에서 이번 거리·대기를 계산한다.
4. Movement.TryStartMotion이 현재 동작이 없는지 검사하고 요청자·방향·거리/시간으로 계산한 속도를 저장한다. 성공한 경우에만 Dash가 다음 가능 시각을 기록하고 DashStarted를 알린다.
5. AttackController.LateUpdate(순서 100)는 동작 중 공격을 막고, DashPreview.LateUpdate(순서 150)는 표시 색을 갱신한다.
6. Movement.FixedUpdate만 Rigidbody2D.linearVelocity를 설정한다. 지정 시간이 끝나기 전까지 저장한 방향·속도를 사용한다. 마지막 물리 간격이 남은 시간보다 길면 속도를 줄여 과하게 이동하지 않는다. 무적 상태는 마지막 이동 물리 갱신까지 유지한다.
7. 시간이 끝나면 Movement가 상태·속도를 정리하고 MotionEnded를 알린다. Dash는 자기 동작의 종료일 때만 DashEnded를 알린다. 종료를 처리한 물리 갱신에서 현재 입력에 따른 걷기로 이어진다.
8. 입력·대시·이동·몸체를 끄면 진행 중 이동을 취소하고 무적 상태를 정리한다. 재사용 대기는 유지하며 재활성화해도 초기화하지 않는다. Space를 누른 채 다시 켜도 새 누르기 전까지 대시를 시작하지 않는다. 종료 알림 구독은 껐다 켤 때 해제·재등록한다.

### 이후 버프·작별·스킬과 연결할 지점

- 데이터 에셋에는 기본값만 저장한다. 남은 대기·진행 중 방향·배율은 컴포넌트의 실행 중 상태다. 에셋에 기록하지 않는다.
- `PlayerStatCalculator.SetMovementMultipliers(moveSpeed, dashDistance, dashCooldown)`는 상위 시스템이 계산한 최종 배율을 받는 연결 지점이다. 예를 들어 거리 배율 1.4를 넣으면 기본 거리의 1.4배를 적용한다. 중복 계산 규칙·버프 목록·획득·만료 관리는 아직 구현하지 않는다. 모두 1로 설정하면 기본값으로 돌아오며 같은 값을 다시 넣어도 누적되지 않는다.
- 대시는 시작 시 거리·시간·대기를 확정해 이번 동작 동안 유지한다. 진행 중 배율 변경은 다음 대시부터 적용된다. 이미 진행 중인 대기시간을 바꾸는 버프 정책은 별도 결정·구현 대상이다.
- DashStarted·DashEnded로 일반 대시 효과를 연결할 수 있다. Movement의 MotionStarted·MotionEnded는 이후 이동 스킬도 쓸 수 있는 공통 알림이다. 칼바람 걸음처럼 일반 대시에만 붙는 효과는 Dash 쪽 알림을 사용하여 여우불 도약에 적용하지 않는다.
- 이후 여우불 도약도 Movement.TryStartMotion을 통해 몸체를 움직인다. 이미 동작 중이면 두 번째 요청을 거절하므로 대시와 도약이 서로 덮어쓰지 않는다. 스킬 입력·여우 착지 표시·스킬별 재사용 관리는 아래 단계에서 추가했다. 포식·귀향·예비 대시의 2회 충전은 아직 구현하지 않았다.
- `PlayerMovement.IsInvulnerable`는 미래의 피해 수신 코드가 확인할 상태다. 현재 몸체에는 HP·IDamageable 구현이 없어 적 피해를 실제로 막는 연결은 아직 없다. 스킬 단계에서는 다른 무적 원인과의 결합도 필요에 따라 정리한다.

## 여우불 도약과 시험용 포만감 (2026-11-01)

### Unity에서 확인하는 순서

1. `Assets/_Aniway/Scenes/Test/Player/Test_PlayerBase.unity`를 열고 Play한다. 기존 PlayerBase 프리팹에 아래 컴포넌트와 참조를 연결해 두었다. 공용 SampleScene은 수정하지 않았다.
2. Hierarchy에서 PlayerBase를 선택해 PlayerSatiety의 Current Satiety가 100인지 본다. 이는 현재 여우의 시험용 값이다. 스킬 성공 시 85, 70처럼 15씩 감소하며 가만히 있어도 자동 감소하지 않는다.
3. 마우스로 가까운 빈 지점을 가리키고 우클릭을 한 번 누른다. 그 지점으로 0.4초 동안 도약한다. 먼 지점을 가리켜도 시작 위치에서 최대 5단위까지만 이동한다.
4. 도약 중 마우스나 WASD를 바꾸어도 목표가 바뀌지 않는다. 그림만 잠시 위로 올라갔다 내려오고, 물리 몸체와 조준 기준은 바닥에 남는다. 벽을 통과하지 않으며 실제 멈춘 위치에 반경 2의 착지 원을 표시한다.
5. 우클릭을 누르고 있어도 6초 뒤 자동 반복하지 않는다. 놓고 다시 눌러야 한다. 비용·재사용 대기·다른 이동 동작 때문에 실패한 입력은 예약하지 않는다. 자기 발밑의 같은 위치도 이동할 수 없어 비용과 대기를 소비하지 않는다.
6. Space와 우클릭을 같은 프레임에 누르면 대시가 우선한다. 대시 중 도약, 도약 중 대시를 차단한다. 도약 중 새 기본 공격은 막으며 착지 후 좌클릭을 계속 누르고 있으면 기본 공격 간격에 맞춰 재개한다.
7. 6회 사용 후 포만감 10에서는 비용 15가 부족해 도약할 수 없다. 빠르게 시험하려면 Play 중 PlayerSatiety의 현재 값을 14와 15로 각각 바꿔 확인한다. 15에서는 한 번 사용해 0이 되고, 14에서는 실패한다. 시험용 현재 값은 Play 종료 후 게임 상태로 남기지 않는다.
8. 스킬 진행 중 입력·FoxLeapSkill·PlayerSkillController·PlayerMovement·PlayerBase를 각각 껐다 켜 본다. 취소 시 무적·그림 높이·속도를 정리하고 착지 원은 새로 만들지 않는다. 이미 시작한 스킬의 비용과 재사용 대기는 되돌리지 않는다. 재활성화로 자원을 채우거나 대기를 초기화하지 않는다.

현재는 착지 범위를 표시하는 단계이며, 명세서의 250% 피해·화상·포식 추가 속성을 실제 대상에 전달하지 않는다. HP 수신 기능도 없어 도약 무적의 실제 피해 차단은 아직 확인할 수 없다. 스킬 전체나 SFR-014 전체가 완성된 상태는 아니다.

### 새 파일과 인스펙터 연결

스크립트는 기존 `Assets/_Aniway/Scripts/Characters/` 아래에 둔다.

| 파일 | 역할·연결 |
| --- | --- |
| PlayerSkillBehaviour.cs | 개별 스킬의 ID·비용·재사용 대기·시작 가능 검사·한 번 실행을 정의하는 추상 부모다. 직접 붙이지 않는다. |
| PlayerSkillController.cs | 우클릭 입력·행동 제한·포만감·스킬 ID별 재사용을 공통 처리한다. Skill Behaviour에 FoxLeapSkill을 연결한다. |
| FoxLeapData.cs | 여우불 도약의 기본 수치와 시험 연출 수치를 정의한다. |
| FoxLeapSkill.cs | 목표 위치를 최대 거리로 제한하고 공통 이동에 요청한다. Leap Data에 FoxLeap_Test를 연결한다. 정상 완료 때 실제 착지 위치를 알린다. |
| FoxLeapPreview.cs | 그림 높이와 착지 원만 처리한다. Visual Root는 FoxPlaceholder, Landing Outline은 새 자식 LeapLandingPreview의 LineRenderer다. |
| PlayerSatietyData.cs | 최대값·시작값을 담는다. 현재 값은 담지 않는다. |
| PlayerSatiety.cs | 이번 여우의 현재 포만감·비용 검사·차감·반환을 맡는다. Satiety Data에 FoxSatiety_Test를 연결한다. |

- 새 데이터는 `Assets/_Aniway/ScriptableObjects/Player/FoxLeap_Test.asset`과 `FoxSatiety_Test.asset`이다. Create → AniWay → Player → Fox Leap Data / Satiety Data에서 만들 수 있다.
- LeapLandingPreview는 월드 좌표 LineRenderer, Loop 켬, Width 0.04, Sorting Order 16, 기존 AttackPreview.mat을 사용한다. 콜라이더나 PlayerAttack Layer를 붙이지 않는다.
- 기존 PlayerInputReader는 전용 PlayerControls 입력 에셋의 Skill(`<Mouse>/rightButton`)을 읽는다. 공용 InputSystem_Actions는 그대로다.
- PlayerAim은 AimWorldPosition·HasAimTarget을 제공한다. 몸체 중심에서는 방향 표시를 마지막 방향으로 유지하되, 스킬 목표는 중심 위치 그대로 전달한다.
- PlayerMovement는 실제 Rigidbody2D Position과 정상 완료 MotionCompleted를 제공한다. MotionEnded는 정상·취소 모두의 정리 알림이므로 대시의 기존 동작도 유지한다.

SO의 값을 Play 중 바꾸면 에셋 변경이 남을 수 있다. 시험 후 FoxLeap_Test를 거리 5·시간 0.4·대기 6·비용 15·착지 반경 2로, FoxSatiety_Test를 최대/시작 100으로 되돌린다. Visual Height 0.6과 Landing Preview Duration 0.2는 임시 표시 수치이며 피해 판정 시간이 아니다.

### 호출 흐름과 확장 지점

1. InputReader.Update가 우클릭의 누른 순간을 읽고, Aim.LateUpdate가 화면 위치를 게임 공간의 목표 위치로 바꾼다.
2. Dash.LateUpdate(50) 뒤 SkillController.LateUpdate(75)가 실행된다. 유효한 목표·선택 스킬·재사용 대기·다른 동작·포만감·스킬 시작 가능 여부를 검사한다. AttackController는 그 뒤(100)에 실행되어 도약 중 공격을 차단한다.
3. StatCalculator에서 이번 비용·대기를 계산한다. 자원을 확보하고 FoxLeapSkill.TryUse를 부른다. 시작에 실패하면 자원을 반환하며 대기와 SkillUsed 알림을 만들지 않는다. 성공하면 시작 시각 기준으로 해당 스킬 ID의 다음 사용 시각을 저장하고 SkillUsed를 한 번 알린다.
4. FoxLeapSkill은 시작 순간의 목표와 지속시간·착지 반경을 기록한다. Movement.FixedUpdate만 물리 속도를 설정하며, FoxLeapPreview는 표시용 자식만 들어 올린다.
5. 정상 종료는 Movement.MotionCompleted → FoxLeapSkill.Landed → 착지 원 표시, 이어 MotionEnded → LeapEnded → 그림 원위치 정리 순서다. 취소는 MotionEnded만 보내므로 착지 효과를 만들지 않는다. 착지 원은 실제 착지한 월드 위치에 잠시 남는다.
6. 비용과 재사용 대기는 데이터 원본과 분리한다. SetSkillMultipliers(cooldown, satietyCost)에 상위 시스템의 최종 배율을 넣으면 다음 사용부터 적용하며, 대시 배율은 도약에 적용하지 않는다. 버프 중복 계산·획득/만료는 아직 구현하지 않는다.
7. 재사용 시각은 공통 몸체의 컨트롤러가 스킬 ID별로 보관한다. SelectSkill로 연결을 바꿔도 이전 대기는 유지한다. 현재는 여우 1종만 연결하며 Q 순환·파티 교대·포식 목록은 아직 없다. 나중에 다른 동물에서 같은 스킬 ID를 사용해도 이 기록을 이어 쓸 수 있다.
8. SkillUsed는 실제 성공한 사용만 알리므로 이후 스킬 사용 후 버프를 연결할 지점이다. 일반 대시 전용 DashStarted 알림과 분리되어 칼바람 걸음이 도약에 붙지 않는다.
9. PlayerSatiety는 현재 여우의 단일 자원 연결이다. 이후 파티 담당 코드가 동물별 상태를 제공할 때 이 연결을 교체해야 한다. 현재 값을 모든 동물이 공유하도록 구현한 것은 아니다. 음식·자동 감소·고갈 약화·공용 자원 시스템은 별도 담당 영역과 연결할 때 구현한다.

## 공통 코드와 폴더 연결 (2026-11-01)

- 공통 코드: `Assets/Scripts/Common/IDamageable.cs`, `DamageInfo.cs`, `Element.cs`. 모두 같은 `AniWay` namespace이고 asmdef 경계가 없어 플레이어 코드와 함께 컴파일된다. using으로 경로를 연결하거나 파일을 복제할 필요가 없다.
- 플레이어 코드는 기존 `Assets/_Aniway/Scripts/Characters/`, 수치는 `Assets/_Aniway/ScriptableObjects/Player/`, 프리팹·시험 씬도 기존 `_Aniway` 경로를 유지한다. 팀 기준 3절도 기존 구조를 우선하도록 정했다. 폴더 이동은 기능 연동에 필요하지 않다.
- EnemyProjectile은 공용 충돌 표에서 Player·Wall과만 닿는다. 따라서 몸체의 Layer를 Player로 맞춰야 한다. 태그만 Player여서는 이 조건을 만족하지 않는다.
- `IDamageable`은 피해를 받는 약속이고 `PlayerAttackBehaviour`는 동물별 공격을 실행하는 약속이다. 역할이 달라 둘 다 유지한다.
- 지금 몸체에는 HP가 없고 근접 공격은 부채꼴 표시까지만 있다. IDamageable 구현·적중 검사·TakeDamage 호출·피해 10 데이터는 사용자 지시대로 계속 보류한다. 적과 함께 놓아도 플레이어가 피해를 주고받는 완성 상태가 아니다.
- 나중에 피해를 연결할 때 공통 몸체의 IDamageable 구현과 현재 동물별 HP를 연결하고, 공격 쪽은 대상마다 한 번씩 TakeDamage(DamageInfo)를 호출한다. 상태 효과는 피해와 별도로 연결한다. 아직 없는 상태 효과 인터페이스를 이번에 만들지 않는다.
- 웹 기준 페이지는 이번 웹 도구로 다시 열리지 않아 병합된 `docs/TEAM_STANDARDS.md`와 명세서 v1.1, 사용자의 최신 결정을 기준으로 검토했다. 새 웹 개정 여부는 확인하지 못했다.

## 직접 확인할 항목

- W/A/S/D 각각 올바른 방향으로 움직이고, 모두 놓으면 즉시 멈춘다.
- W+D와 D의 이동 속도가 같다. 반대 키 W+S는 상쇄된다.
- 방향키·게임패드로는 움직이지 않는다.
- 마우스를 상하좌우로 옮기면 표시물이 그 방향을 가리킨다. 마우스를 멈춘 채 플레이어만 움직여도 조준 방향이 다시 계산된다.
- 마우스를 플레이어 중심에 놓아도 표시가 불안정하게 회전하지 않는다.
- Play 전 PlayerBase 루트의 태그와 Layer가 각각 Player인지, TestWall 4개의 Layer가 Wall인지 확인한다. 시험 벽을 통과하지 않고 몸체가 물리 충돌로 회전하지 않아야 한다.
- Play 중 Hierarchy에서 PlayerBase의 활성 체크를 껐다 켠다. 이동 키를 누른 상태와 놓은 상태에서 각각 반복해도 멈춤·이동이 정상이어야 한다.
- PlayerInputReader 컴포넌트만 꺼도 이동이 멈춘다. 다시 켜면 정상 동작한다.
- 이동 데이터의 Move Speed를 바꾸면 코드 수정 없이 속도가 바뀐다. 시험 후 5로 되돌린다.
- Console에 빨간 오류가 없어야 한다.
- 좌클릭을 1초 이상 누르면 노란 부채꼴이 0.4초 간격으로 반복되고, 버튼을 놓으면 멈춘다. 우클릭만 누르면 공격하지 않는다.
- 빠르게 놓았다가 다시 눌러도 이전 공격 간격이 끝나기 전에는 공격하지 않는다. 공격 간격 중 놓은 버튼의 입력이 나중에 혼자 실행되지 않는다.
- 마우스를 옮기면서 클릭해도 새 방향에 표시된다. 중심에서 가장자리까지 1.5 단위, 전체 각도는 90도다.
- 좌클릭을 누르며 이동하면 부채꼴이 표시되는 동안에도 원점이 몸체와 함께 이동한다. 이전 자리에 선이 남아 있지 않아야 한다.
- 입력 컴포넌트·몸체를 끄면 반복이 멈춘다. 다시 켰을 때 좌클릭을 여전히 누르고 있으면 반복이 정상적으로 이어지고, 버튼을 놓은 상태라면 공격하지 않는다.
- `FoxMelee_Test`의 범위·각도·공격 간격을 바꾸면 코드 수정 없이 표시와 입력 제한이 달라진다. 시험 후 1.5·90·0.4로 되돌린다.
- 지금은 범위 안에 다른 물체가 있어도 HP 변화나 피해 로그가 발생하지 않는다. 아직 적중·피해 연결 전이다.

자동 확인 결과와 직접 플레이 결과는 구분한다. 자동 검사는 `VALIDATION.md`를 참고한다. 사용자는 이동·조준의 정상 동작을 확인했다. 이번 좌클릭 유지 반복 동작의 직접 확인은 아직 남아 있다.

## GitHub Desktop으로 마무리하기

현재 작업 브랜치는 `feature/player-base-controls`다. 자동 스테이징·커밋·푸시는 하지 않았다.

1. Unity에서 개인 시험 씬을 저장하고 Console 오류가 없는지 확인한다.
2. GitHub Desktop에서 변경 목록에 플레이어 스크립트·전용 입력·대시 데이터·프리팹·해당 .meta·관련 문서만 있는지 확인한다.
3. 구현 원리를 설명할 수 있는 상태에서 해당 파일을 선택한다.
4. 커밋 메시지 예: `feat: 여우불 도약과 스킬 비용·재사용 처리 추가 (SFR-006, QUR-002)`
5. Commit 후 처음 올리는 브랜치는 Publish branch, 이후에는 Push origin을 사용한다.
6. 이 채팅에서 정한 협업 흐름대로 기능 브랜치에서 develop 대상으로 PR을 만든다. 팀 변경을 가져올 때는 develop을 갱신한 뒤 기능 브랜치에 병합한다. develop → main은 팀 통합 확인 후 진행한다. 이 작업에서는 Git 병합·스테이징·커밋·푸시를 수행하지 않았다.
