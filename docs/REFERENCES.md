# 레퍼런스

## 여우불 도약 착지 직접 피해 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자가 스킬 피해 연결을 요청해 기존 정상 착지 콜백에 HitScan.Circle과 IDamageable.TakeDamage를 연결했다. 기준 피해 10 × 250%를 데이터에 분리하고, 시작 시 피해 기록·착지 위치·대상별 1회 적용·취소 미적용을 구현했다. Unity 복사본에서 35항목을 확인했다. 공용 검색과 상태 효과 계약은 변경하지 않았다.

## 플레이어·시험 표적 HP 글씨 확대 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자가 작은 HP/상태 표시의 확대를 요청해 플레이어 HP·상태를 720픽셀 기준 36px 굵은 글씨, 시험 표적 HP를 28px 굵은 글씨와 배경 상자로 변경했다. 해상도 높이에 따라 글씨·표시 영역을 함께 확대한다. HP·피해·입력 규칙은 유지한다.

## 플레이어 HP·기본 공격 피해 연결 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자가 요청한 develop 수신과 플레이어 HP/피해 수신·임시 숫자 표시·기본 공격 피해 전달을 구현했다. 최대 HP 100은 사용자 선택 시험값, 기본 공격 피해 10은 사용자 지정 기준 피해 시험값이다. 실제 적과 투사체는 분리된 복사본에서 검증하고 실제 프로젝트에는 허용된 HitScan만 추가한다.
- 팀원 원본 재사용: cookdark/Aniway의 적 작업 브랜치 3a5647fd2ee420b325f89ed6942f62bbfbd19804, Assets/_Aniway/Scripts/Enemies/Combat/HitScan.cs와 .meta·Combat.meta. 사용자 허용에 따라 내용·GUID 변경 없이 재사용한다.
- 공통 폴더 이동 PR: https://github.com/cookdark/Aniway/pull/2 (2026-11-02 merged 확인).

## 여우불 도약과 시험용 자원 (2026-11-01)

- 생성형 AI: OpenAI Codex. 사용자가 벽 처리·시험용 포만감·입력 규칙을 선택한 뒤 공통 스킬 조건/자원/재사용 처리, 여우 도약·착지 표시, 목표 좌표와 정상/취소 구분을 구현했다. 플레이어 검증 복사본에서 실제 입력·물리 갱신·자원 부족·취소·개별 대기와 기존 기능 214항목을 확인했다. 피해·상태 효과·파티·작별은 아직 연결하지 않았다.
- Unity 6.3 Rigidbody2D.position: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/position
- Unity Input System 1.20.1 InputAction: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/api/UnityEngine.InputSystem.InputAction.html

## 일반 대시와 공통 이동·수치 계산 (2026-11-01)

- 생성형 AI: OpenAI Codex. 사용자가 구조·시험값·방향/제한 규칙을 선택한 뒤 Space 입력, 공통 물리 이동 요청, 대시·재사용 대기·무적 상태, 기본 공격 차단, 임시 색상 표시와 배율 계산 지점을 구현했다. 분리된 Unity 복사본에서 실제 입력과 물리 갱신으로 검증했다. 버프·작별·여우불 도약·피해 연동은 아직 구현하지 않았다.
- Unity Input System 1.20.1 InputAction.WasPressedThisFrame: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/api/UnityEngine.InputSystem.InputAction.html
- Unity 6.3 Rigidbody2D.linearVelocity: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/linearvelocity

## 공통 코드 수신 후 플레이어 연결 검토 (2026-11-01)

- 생성형 AI: OpenAI Codex. 사용자가 develop을 병합한 상태에서 공통 피해 약속·레이어·폴더 기준과 플레이어 코드를 비교했다. 플레이어 몸체·개인 시험 벽의 Layer 연결과 관련 설명을 갱신했다. 공통 파일과 공용 프로젝트 설정은 그대로 유지하고 피해 구현 보류도 유지한다. 분리한 Unity 복사본에서 공통 코드와 함께 컴파일하고 조작·충돌 연결 62항목을 자동 확인했다.

## 이동을 따라오는 공격 표시·동물별 공격 분리 (2026-10-31)

- 생성형 AI: OpenAI Codex. 사용자와 구조를 선택한 뒤 공통 공격 컨트롤러·개별 공격 부모 클래스·여우 근접 동작을 분리하고 부채꼴을 몸체 자식 좌표로 표시하도록 수정했다. 기존 연속 입력·이동과 별도 공격 컴포넌트의 사용을 Unity 복사본에서 자동 확인했다. 검증용 대체 공격은 복사본에만 있으며 실제 다른 동물 기능이 아니다.
- Unity 6.3 LineRenderer.useWorldSpace: https://docs.unity3d.com/6000.3/Documentation/ScriptReference/LineRenderer-useWorldSpace.html

## 좌클릭 유지 연속 공격 (2026-10-31)

- 생성형 AI: OpenAI Codex. 사용자의 요청으로 좌클릭 유지 상태를 읽도록 수정하고 기존 공격 간격을 재사용해 연속 공격을 구현했다. 두 런타임 스크립트와 관련 설명·결정·검증 기록을 갱신했다. Unity 복사본에서 버튼 유지·해제·재활성화와 기존 이동을 자동 확인했다.

## 플레이어 좌클릭 공격 범위 표시 (2026-10-31)

- 생성형 AI: OpenAI Codex. 기존 입력 읽기에 좌클릭을 추가하고 공격 간격·조준 방향 기록·부채꼴 선 표시를 작성했다. 관련 데이터·프리팹·개인 시험 씬과 문서를 수정했다. 피해·상태 효과·공통 코드 연동은 사용자 지시로 보류했다.
- Unity Input System 1.20.1 InputAction: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/api/UnityEngine.InputSystem.InputAction.html
- Unity 6.3 LineRenderer: https://docs.unity3d.com/6000.3/Documentation/ScriptReference/LineRenderer.html
- 외부 이미지·애니메이션은 추가하지 않았다. 기존 임시 도형과 선으로 표시한다.

## 플레이어 기본 조작 1단계 (2026-10-31)

- 생성형 AI: OpenAI Codex. 사용자와 함께 구조를 정리하고 입력·이동·조준 C# 스크립트, 전용 입력 에셋, 개인 시험 씬·프리팹과 설명 문서를 작성했다. Unity 6000.3.27f1에서 검증용 복사본을 이용해 컴파일·자동 조작 확인을 진행했다. 사용자의 직접 플레이와 이해 확인은 별도다.
- Unity Input System 1.20.1 Pointer: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/api/UnityEngine.InputSystem.Pointer.html
- Unity 6.3 Rigidbody2D.linearVelocity: https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Rigidbody2D-linearVelocity.html
- 프로젝트의 기존 Unity 2D SampleScene을 읽어 개인 시험 씬의 기본 카메라·조명을 구성했다. 원래 씬은 변경하지 않았다.
- 여우 임시 표시와 조준 표시는 단색 사각형을 조합한 시험 도형이다. 외부 그림·애니메이션은 사용하지 않았다.

## 적·플레이어 개인 연결 시험 씬 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자의 요청으로 머지된 적 시험 씬을 Unity 임시 복사본에서 복사하여 시험 대역을 공통 PlayerBase로 교체하고, 카메라·안내 연결과 초기 실행을 검증했다. 새 개인 씬과 관련 설명·검증 기록을 추가했다.
- 기준 자료: 요구사항 명세서 v1.2(SFR-004·006·016·038·049), 팀 저장소 docs/enemy/CONNECT.md, 팀원이 만든 Test_EnemyTypes 씬과 적 프리팹·NavGrid·RoomCamera·시험 표시. 해당 팀원 자료의 원본은 수정하지 않고 참조·재사용했다.
- 외부 아트·새 런타임 스크립트는 추가하지 않았다. 검증용 에디터 도구는 임시 복사본에만 두고 실제 프로젝트에 포함하지 않았다.


## 플레이어 HP·대시 시험 표시 형식 통일 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자의 요청으로 PlayerHealthDisplay에서 실제 HP·대시 재사용 시간을 읽어 표시하도록 바꾸고 관련 설명을 갱신했다.
- 재사용: 팀원이 작성한 Assets/_Aniway/Scripts/Enemies/Dev/TestPlayerDummy.cs의 OnGUI·DashText 표시 형식과 DebugGui.cs의 HP 막대·텍스트·그림자·화면 배율 도구. 원본 두 파일은 수정하지 않았다. 대역의 이동·입력·HP·대시 로직은 가져오지 않았다.
- Unity 6000.3.27f1 임시 복사본에서 컴파일 확인. 외부 아트나 새로운 패키지는 추가하지 않았다.


## 동물별 상태·교대 구현 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자의 승인에 따라 고정 3슬롯·동물별 상태·수동/자동 교대·교대 공격·보호 무적·시험용 표시를 구현하고 데이터·프리팹·개인 시험 씬·설명 문서를 갱신했다. 새로운 동물 외형은 같은 단색 사각형 몸체의 색으로만 구분했다.
- 기준: 요구사항 명세서 v1.2 SFR-001·004·005·008·011·016, 팀 기준 5.3, 사용자 선택 정책. 동물별 기본 공격·고유 스킬은 실제 구현이 있는 여우만 연결하고, 미구현 동물을 완성된 것으로 처리하지 않았다.
- 재사용: 팀원의 IDamageable·DamageInfo·Element·IStatusReceiver·StatusRequest·StatusEffect, HitScan.Circle, EnemyStatus, DebugGui, NavGrid, RoomCamera 및 적 프리팹·시험 방. 해당 공용/적 파일은 수정하지 않았다.
- 입력 경로는 설치된 Unity Input System Keyboard 소스의 InputControl 이름 1·2·3을 확인했다. 기존 공용 입력 에셋은 보존했다. 다른 외부 그림·패키지는 추가하지 않았다.
- Unity 6000.3.27f1 별도 복사본에서 정적 연결과 자동 입력·전투 검증을 수행했다. 자동 검증과 사용자 수동 확인을 구분해 docs/player/VALIDATION.md에 기록했다.


## 교대 공격 범위 표시 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자 요청으로 교대 공격 알림·판정 위치/반경 기록, 별도 원 표시 컴포넌트, 데이터 표시 시간과 프리팹 연결을 추가했다. 기존 교대 피해 8과 상태 효과는 보존하고 세 동물의 실제 피해를 확인했다.
- 재사용: 기존 FoxLeapPreview의 원 표시 방식과 착지 LineRenderer의 재질·선 설정, 공통 HitScan과 IDamageable, 팀원의 적 프리팹·EnemyHealth. 외부 그림·새 패키지는 추가하지 않았다.
- 임시 Unity 6000.3.27f1 복사본의 검증 도구로 범위와 피해를 시험했다. 해당 검증 도구는 실제 프로젝트에 포함하지 않는다.


## 큰길달리기새 시험 색상 변경 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자 요청으로 Animal_Roadrunner_Test의 BodyColor를 하늘색(RGB 0.35·0.75·1)으로 변경하고 현재 구현 설명을 갱신했다. 몸체와 교대 공격 범위는 같은 동물 색을 사용한다. 코드·동작·밸런스 수치는 바꾸지 않았다.
