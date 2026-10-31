# 여우 기본 조작 1단계

## 이번에 만든 것

- 공통 플레이어 몸체 하나, WASD 이동, 마우스 조준 방향 표시.
- 주황색 도형은 여우 임시 표시물이며 정식 그림·애니메이션이 아니다.
- 청록색 표시물이 조준 방향을 나타낸다. 물리 몸체와 여우 도형은 회전하지 않는다.
- 공격·대시·스킬·습성·파티·교대·HP·포만감·피해·상태 효과는 아직 없다.
- 관련 요구사항은 SFR-004의 이동 부분과 QUR-002의 데이터 분리 부분이다. 두 요구사항 전체를 구현 완료한 것은 아니다.

## 바로 실행하기

1. Unity Hub에서 `C:\UnityProjects\Aniway`를 **6000.3.27f1**로 연다.
2. Project 창에서 `Assets/_Aniway/Scenes/Test/Player/Test_PlayerBase.unity`를 두 번 클릭한다.
3. Game 창을 16:9로 설정하고 Play를 누른 뒤 Game 창을 클릭한다.
4. WASD로 주황색 도형을 움직인다. 마우스를 옮겨 청록색 조준 표시를 확인한다.
5. Play를 종료한 후 수정한 씬이나 에셋을 저장한다. Play 중 변경한 값은 종료 시 되돌아갈 수 있다.

시험 씬은 고정 카메라·격자·테두리 벽으로 구성했다. 격자 간격은 1 Unity 단위다. 카메라 추적은 이번 범위에 포함하지 않는다.

## 파일별 역할

| 파일 | 역할 |
| --- | --- |
| `Assets/_Aniway/Scripts/Characters/PlayerInputReader.cs` | Input System에서 이동과 마우스 화면 위치를 읽는다. |
| `Assets/_Aniway/Scripts/Characters/PlayerMovement.cs` | 입력 방향과 이동 속도로 Rigidbody2D의 속도를 정한다. |
| `Assets/_Aniway/Scripts/Characters/PlayerAim.cs` | 화면 좌표를 게임 공간으로 바꾸고 AimPivot을 회전한다. |
| `Assets/_Aniway/Scripts/Characters/PlayerMovementData.cs` | 코드 수정 없이 바꿀 이동 속도 데이터의 형식이다. |
| `Assets/_Aniway/Scripts/Characters/Input/PlayerControls.inputactions` | WASD와 `<Mouse>/position`만 정의한 전용 입력 에셋이다. |
| `Assets/_Aniway/ScriptableObjects/Player/FoxMovement_Test.asset` | 사용자가 선택한 이동 속도 시험값 **5 단위/초**를 저장한다. |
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

`Update`와 `FixedUpdate`는 호출 간격이 다르다. 매 프레임 입력을 저장하고, 물리 갱신 시점에는 저장된 값을 사용한다. `linearVelocity`는 이미 초당 속도이므로 여기에 `deltaTime`을 다시 곱하지 않는다.

대각선 방향은 길이가 1을 넘지 않도록 제한한다. 따라서 W+D를 눌러도 직선보다 빠르지 않다.

마우스가 플레이어 한가운데 있으면 방향을 새로 만들 수 없으므로 마지막 유효 방향을 유지한다. 초기 표시 방향은 오른쪽이다.

## 씬을 직접 다시 구성하는 순서

1. 기존 공용 씬은 덮어쓰지 말고, 기본 2D 씬을 `Scenes/Test/Player/` 아래 새 이름으로 저장한다.
2. 빈 오브젝트 `PlayerBase`를 만들고 위치를 `(0, 0, 0)`, 태그를 기본 제공 `Player`로 설정한다.
3. `Rigidbody2D`를 추가한다. Body Type은 Dynamic, Gravity Scale과 Linear Damping은 0, Constraints는 Freeze Rotation Z로 설정한다. Interpolate와 Continuous 충돌 검출을 사용한다.
4. `BoxCollider2D`를 추가하고 Size를 `(0.8, 0.8)`로 설정한다. Is Trigger는 끈다. 이 크기는 시험 도형 기준이며 정식 동물 충돌 크기가 아니다.
5. `PlayerInputReader`, `PlayerMovement`, `PlayerAim`을 추가한다.
6. PlayerInputReader의 Input Actions에 `PlayerControls.inputactions`, PlayerMovement의 Movement Data에 `FoxMovement_Test`를 연결한다.
7. PlayerBase의 자식으로 SpriteRenderer가 있는 `FoxPlaceholder`와 빈 `AimPivot`을 만든다.
8. AimPivot 아래 SpriteRenderer 도형을 만들고 오른쪽(+X)에 배치한다. PlayerAim의 Aim Pivot에 이 부모를 연결한다.
9. Main Camera 태그의 직교 카메라를 `(0, 0, -10)`에 둔다. PlayerAim의 Aim Camera에 직접 연결하거나, 비워 두어 실행 시 Main Camera를 찾게 한다.
10. PlayerBase를 `Prefabs/Player/`에 끌어 프리팹으로 저장한다. 씬에 따라 바뀌는 카메라는 프리팹에 저장하지 않고 씬 인스턴스에서 연결한다.

제공한 시험 씬과 프리팹에는 위 연결이 이미 들어 있다. 본 프로젝트에는 아직 공용 Player/Wall 레이어가 없어 이번 시험은 Default 레이어로 구성했다. 공용 태그·레이어·충돌 표는 변경하지 않았다. 팀 설정을 받은 후 별도로 연결해야 한다.

## 직접 확인할 항목

- W/A/S/D 각각 올바른 방향으로 움직이고, 모두 놓으면 즉시 멈춘다.
- W+D와 D의 이동 속도가 같다. 반대 키 W+S는 상쇄된다.
- 방향키·게임패드로는 움직이지 않는다.
- 마우스를 상하좌우로 옮기면 표시물이 그 방향을 가리킨다. 마우스를 멈춘 채 플레이어만 움직여도 조준 방향이 다시 계산된다.
- 마우스를 플레이어 중심에 놓아도 표시가 불안정하게 회전하지 않는다.
- 시험 벽을 통과하지 않고 몸체가 물리 충돌로 회전하지 않는다.
- Play 중 Hierarchy에서 PlayerBase의 활성 체크를 껐다 켠다. 이동 키를 누른 상태와 놓은 상태에서 각각 반복해도 멈춤·이동이 정상이어야 한다.
- PlayerInputReader 컴포넌트만 꺼도 이동이 멈춘다. 다시 켜면 정상 동작한다.
- 이동 데이터의 Move Speed를 바꾸면 코드 수정 없이 속도가 바뀐다. 시험 후 5로 되돌린다.
- Console에 빨간 오류가 없어야 한다.

자동 확인 결과와 직접 플레이 결과는 구분한다. 자동 검사는 `VALIDATION.md`를 참고하고, 사용자 직접 확인 결과는 아직 미기록이다.

## GitHub Desktop으로 마무리하기

현재 작업 브랜치는 `feature/player-base-controls`다. 자동 스테이징·커밋·푸시는 하지 않았다.

1. Unity에서 개인 시험 씬을 저장하고 Console 오류가 없는지 확인한다.
2. GitHub Desktop에서 변경 목록에 플레이어 신규 파일·해당 `.meta`·문서만 있는지 확인한다.
3. 구현 원리를 설명할 수 있는 상태에서 해당 파일을 선택한다.
4. 커밋 메시지 예: `플레이어: 여우 이동·조준 기초 분리 (SFR-004, QUR-002)`
5. Commit 후 처음 올리는 브랜치는 Publish branch, 이후에는 Push origin을 사용한다.
6. PR 대상과 병합은 팀 규칙에 맞춰 진행한다. 현재 문서만으로 develop과 main 사이의 PR 경로를 임의 확정하지 않는다.
