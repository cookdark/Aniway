# 레퍼런스

## 플레이어 동물 대기·이동 모션 (2026-11-07)

- 원본 아트는 팀이 제공한 `모션.zip`의 `Player` 스프라이트 시트 11장이다. `애니웨이 그림 제작 규격.pdf`의 48×48px 프레임, PPU 48, 발밑 기준점, Point 필터를 적용했다.
- OpenAI Codex로 Unity 애니메이션 클립과 컨트롤러를 생성하고 기존 파티 교대·이동에 연결했다. 재생 속도는 대기 8fps, 이동 12fps로 설정했다. 여우 이동 시트는 64×64px 8프레임이며 PPU 48로 연결했다.

## 자기보호·대지 돌진·감지 파동 (2026-11-04)

- 기준 자료: 요구사항명세서_v1.3.pdf SFR-004·006·008·016·046·049, QUR-002, 저장소 팀 개발 기준과 사용자의 후속 스킬 결정/선택. 원본 PDF는 수정하지 않았다.
- 생성형 AI: OpenAI Codex. 보호막별 만료/흡수와 HP 감소 알림, 준비/돌진/재입력/허용된 대시 취소·벽 정지·피해 감소, 예고 상태를 통한 조건부 감지 파동을 구현하고 기존 시험 프리팹에 연결했다. 공통 상태 요청에 보스 점수 선택값, 적의 예고 상태 조회 약속을 추가했다.
- 기존 Input System·PlayerMovement·HitScan·상태 효과 수신·단색 SquareSprite/LineRenderer·시험 화면 표시를 재사용했다. 외부 아트·패키지는 추가하지 않았다. 분리된 Unity의 검증 결과는 docs/player/VALIDATION.md에 기록했다.

## 거북이 색·오리너구리 기본 공격 조정 (2026-11-04)

- 생성형 AI: OpenAI Codex. 사용자 요청에 따라 저장소 Enemy_Turtle.prefab의 Body 기본 색을 플레이어 거북이 데이터/개인 시험 프리팹에 적용했다. 오리너구리 공격 간격을 0.6초, 전체 산탄 각도를 50도로 조정하고 현재 설명·결정·검증 기록을 갱신했다. 외부 자료는 추가하지 않았다.

## 남은 세 동물 기본 공격 (2026-11-04)

- 기준 자료: 사용자가 제공한 C:/Sejong University/2-2/SW설계기초(산학프로젝트입문)/Aniway/요구사항명세서_v1.3.pdf SFR-004·045·008·016·046, QUR-002, 저장소 팀 개발 기준. 미정 수치와 판정은 사용자가 선택한 시험값으로 관리한다.
- 생성형 AI: OpenAI Codex. 기존 근접 부채꼴·입력·유지 공격·3칸 파티를 재사용해 코뿔소를 연결하고, 거북이 물방울/오리너구리 산탄을 위한 별도 공통 기본 투사체·풀·발사 기록·SO·새 개인 시험 프리팹/씬을 추가했다.
- 기존 SquareSprite·LineRenderer 재질을 참조해 단색 사각형과 시험용 범위 선만 사용했다. 외부 아트/라이브러리/패키지는 추가하지 않았다. Unity 복사본의 입력·물리·실제 적 수신/계승 연결 검증은 docs/player/VALIDATION.md에 기록한다.
- 사용자 후속 스킬/습성 결정은 DECISIONS.md에 미구현으로 기록했다. 원본 기획 문서는 수정하지 않았다.

## 명세서 v1.3의 돌풍 모으기 차이 수정 (2026-11-04)

- 기준 자료: 사용자가 제공한 C:/Users/Doeun/Downloads/요구사항명세서_v1.3.pdf, SFR-006(10쪽), SFR-045(7~8쪽), 부록 A.1(47쪽).
- 생성형 AI: OpenAI Codex. 돌풍 반경을 3m로 맞추고 사용자가 선택한 보스 경직 시험값 10을 데이터로 전달하도록 수정했다. 보스 점수는 정식 미정 상태다. 일반/약한 넉백·보스 자기 속성 면역·잡몹 당김 규칙을 보존한다.
- 큰길달리기새 적중 누적·독니 사격 비관통이 v1.3과 일치함을 설명에 반영하고 개발 기준의 현행 명세 버전 표기를 갱신했다. 원본 PDF와 기존 기획 문서는 수정하지 않았다.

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
## 적 플레이어 연결 준비 — 시험 방·카메라·연결 안내 (2026-11-02)

- 생성형 AI: Anthropic Claude Code. 사용자가 시험 방 크기(24×14m), 게임 카메라 크기·추적·방 밖 숨기기와 F10 방 전체 보기, 명세서 v1.2와 다른 두 곳(보스 HP 배율 제외, 돌진 예고 범위)을 고치는 것을 정한 뒤 카메라와 수정, 플레이어 프리팹을 경로로 찾는 연결 씬 메뉴를 구현했다(플레이어 담당의 연결 씬이 생겨 같은 날 지웠다). 명세서 v1.2와 코드·밸런스표 대조, 문서 갱신, PR 설명과 플레이어 담당용 연결 안내(`docs/enemy/CONNECT.md`) 초안 작성도 했다. Unity 6000.3.27f1에 들어 있는 C# 컴파일러로 Unity 밖에서 컴파일을 확인했다. 사용자가 Unity에서 새 시험 방, 게임 카메라와 F10, 돌진 예고 범위, 보스 HP 배율 제외, 약한 효과(⇧+F7)를 직접 확인했다. 플레이어와의 연결은 플레이어 담당이 했다.
- 이전 팀 프로토타입(AniWay_Proto_v2)에서 전투 방 안쪽 크기(24×14)를 읽어 썼고, 방 밖을 숨기는 원리(방 절반 − 화면 절반)는 같다. 프로토타입 코드는 가져오지 않았다.
- Unity 6.3 Camera.orthographicSize: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/camera/orthographicsize
- Unity 6.3 AssetDatabase.LoadAssetAtPath: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/assetdatabase/loadassetatpath
- NavMesh를 쓰지 않은 이유(D1)의 근거. 공식 문서는 세 쪽을 읽었고 2D 안내가 없었다. NavMeshPlus는 근거로만 읽었고 프로젝트에 넣지 않았다.
  - Unity AI Navigation 2.0: https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/index.html
  - NavMesh Surface: https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/NavMeshSurface.html
  - Create a NavMesh: https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/CreateNavMesh.html
  - NavMeshPlus(커뮤니티 확장): https://github.com/h8man/NavMeshPlus

## 적 시연 영상 준비 — 시험 방·시험 화면 표시 (2026-11-01)

- 생성형 AI: Anthropic Claude Code. 사용자가 시험 방 구성(가운데 기둥·ㄱ자 벽), 시험 화면에 보일 것(머리 위 상태 글자와 멈춘 이유, BFS 거리 지도, 35% 눈금이 있는 임시 HP 바, 피해 숫자의 종류와 색, 모서리 안내 문구), 표시는 적의 피해 알림만 듣는 구조, 시험용 플레이어의 대시·대시 중 무적, 시험 키 F8·F9를 정한 뒤 적 HP의 피해 알림 이벤트, 멈춘 이유 기록, Game 창 시험 화면 표시, 시험용 플레이어 대시, 시험 씬 메뉴의 새 방을 구현하고 녹화 순서표를 작성했다. 이전 프로토타입 밸런스표를 팀 문서(`docs/enemy/BALANCE.md`)로 정리했다. Unity 6000.3.27f1에 들어 있는 C# 컴파일러로 Unity 밖에서 컴파일을 확인했다. 사용자가 Unity에서 새 시험 방, 상태 글자(F8)와 거리 지도(F9), HP 바와 피해 숫자, 시험용 플레이어 대시를 직접 확인했다.
- Unity 6.3 MonoBehaviour.OnGUI: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/monobehaviour/ongui
- Unity 6.3 Sprite.Create: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/sprite/create
- Unity 6.3 Texture2D.SetPixels32: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/texture2d/setpixels32
- 시험 화면 표시는 Unity 기본 글꼴과 흰 네모로만 그린다. 외부 그림·글꼴은 쓰지 않았다.

## 적 투사체 벽 판정 (2026-11-01)

- 생성형 AI: Anthropic Claude Code. 사용자가 Unity에서 오리너구리 산탄이 벽을 통과하는 것을 확인하고 D13 B(매 걸음 원을 쓸어 보는 검사)를 고른 뒤, 투사체가 이번 걸음에 갈 거리만큼 탄 크기의 원을 미리 쓸어 보고 벽에 닿으면 그 자리에서 사라지게 구현했다. Unity 6000.3.27f1에 들어 있는 C# 컴파일러로 Unity 밖에서 컴파일을 확인했다. 사용자가 Unity에서 산탄이 벽·기둥 면에서 사라지는 것을 직접 확인했다.
- Unity 6.3 Physics2D.CircleCast: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/physics2d/circlecast

## 적이 상태 효과를 받는 기능 (2026-11-01)

- 생성형 AI: Anthropic Claude Code. 사용자가 공통 약속의 위치(팀 기준 5.4대로 Common), 넉백은 공격을 끊지 않고 몸에 붙은 예고·판정은 밀린 몸을 따라가는 규칙, 속박 중 돌진·도약 제한, 상태 표시 방식과 시험 키를 선택하고 수치는 명세서 SFR-008과 이전 프로토타입 밸런스표를 쓰도록 정한 뒤 공통 상태 효과 약속(StatusEffect·StatusRequest·IStatusReceiver), 적의 상태 효과 처리(면역·중첩·약한 효과·지속 피해·넉백·보스 경직 게이지), 약해짐 비틀거림(D17)과 돌진·도약 중 넉백 무시(D14), 적 데이터를 밸런스표 값으로 맞추는 에디터 메뉴, 시험 보스와 시험 키(F6·F7)를 구현했다. Unity 6000.3.27f1에 들어 있는 C# 컴파일러로 Unity 밖에서 컴파일을 확인했다. 사용자가 Unity에서 효과 6종(화상·젖음·속박·넉백·마비·중독)과 보스 경직 게이지, 약해짐, 적 데이터를 밸런스표 값으로 맞추는 메뉴를 직접 확인했다. 플레이어 쪽에서 상태 효과를 거는 연결은 아직이다.
- 이전 팀 프로토타입(AniWay_Proto_v2)의 테스트 플레이 뒤 값(밸런스표)을 적 3종 수치와 상태 효과 세부의 초기값으로 썼다. 프로토타입 코드는 가져오지 않았다.
- Unity 6.3 Physics2D.CircleCast: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/physics2d/circlecast
- Unity 6.3 Rigidbody2D.position: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/position

## 쓰러짐·정화 처리, 공격 끊기, 물방울 포격 독립 탄 (2026-11-01)

- 생성형 AI: Anthropic Claude Code. 사용자가 쓰러짐·정화 뒤 처리(몸 충돌을 끄고 알림을 보낸 뒤 0.3초 흐려지며 사라짐), 마비·쓰러짐 때 공격을 끝까지 끊는 규칙, 이미 던진 물방울은 쏜 적과 상관없이 끝까지 날아가는 규칙을 선택한 뒤 구현했다. Unity 에디터 로그를 읽어 오브젝트 풀의 예외와 마비 뒤에도 공격이 이어지던 문제를 찾아 고쳤다. 사용자가 Unity에서 쓰러짐·정화(시험 키 F5)·물방울 명중을 직접 확인했다.
- Unity 6.3 MonoBehaviour.StopAllCoroutines: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/monobehaviour/stopallcoroutines
- Unity 6.3 ObjectPool: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/pool/objectpool1
- Unity 6.3 FormerlySerializedAsAttribute: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/serialization/formerlyserializedasattribute
- Unity 6.3 AssetDatabase.MoveAsset: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/assetdatabase/moveasset

## 적 시험 씬 메뉴·적 3종·거북이 껍질 (2026-11-01)

- 생성형 AI: Anthropic Claude Code. 사용자가 진행 방식(묶음), 시험 환경을 에디터 메뉴로 만들고 다시 만들 때 같은 경로에 덮어써 GUID를 유지하는 방식, 거북이 껍질의 끝 파동 뒤 빈틈을 선택한 뒤 에디터 메뉴(적 시험 씬 만들기)와 적 3종 데이터·프리팹·시험 씬, 거북이 껍질 공격, 시험 키 F4를 구현했다. 사용자가 Unity에서 적 3종의 추적·예고·공격, 껍질 피해 감소, 약해짐·쓰러짐 표시를 직접 확인했다.
- Unity 6.3 PrefabUtility.SaveAsPrefabAsset: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/prefabutility/saveasprefabasset
- Unity 6.3 EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/scenemanagement/editorscenemanager/savecurrentmodifiedscenesifuserwantsto
- 예고·몸 그림은 Unity 2D 기본 도형(원·사각형)이다. 외부 그림·애니메이션은 쓰지 않았다.

## 적 따라오기 — BFS 거리 지도 (2026-10-31)

- 생성형 AI: Anthropic Claude Code. 사용자가 D1 B2(BFS 거리 지도)와 D2 B(Rigidbody2D 속도 — 벽을 밀거나 뚫지 않음)를 고른 뒤 NavGrid(길찾기 격자·거리 지도)와 EnemyBrain의 따라가기, 벽 너머 공격 막기를 구현했다. 사용자가 Unity에서 적이 벽을 돌아 따라오는 것과 거리 지도 숫자, Console 오류 없음을 확인했다.
- Unity 6.3 Physics2D.OverlapBox: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/physics2d/overlapbox

## 적 초안 코드·문서 (2026-10-31)

- 생성형 AI: Anthropic Claude Code. 적의 공격 7종·예고 표시·상태 머신·HP/약해짐·투사체 풀·시험 도구 초안과 문서 3개(ENEMY_PATTERNS·HOW_IT_WORKS·DECISIONS)를 작성했다. 사용자가 적 3종 안(거북이 B 껍질·코뿔소 A 돌격·오리너구리 A 산탄)과 Q1(적 공격은 피해만)·Q2(엘리트는 시연 뒤로)를 골랐다.

## 공통 피해 약속·층·태그·충돌 표 (2026-10-31)

- 생성형 AI: Anthropic Claude Code. 팀 기준 5.1·5.2(피해 약속·층·태그·충돌 표)와 공통 피해 약속(IDamageable·DamageInfo·Element)을 작성했다. 사용자가 Unity에서 층 5개(Player 6·Enemy 7·PlayerAttack 8·EnemyProjectile 9·Wall 10)와 Player 태그, 충돌 표를 설정하고 확인했다. 11/1에 팀 폴더(_Aniway/Scripts/Common)로 옮겼다.


## 큰길달리기새 기본 찌르기·최종타 (2026-11-03)

- 생성형 AI: OpenAI Codex. 사용자 요청과 모양·시험값 선택을 바탕으로 전용 공격/데이터/표시, 기존 플레이어 프리팹 2번 슬롯 연결과 시험용 미연결 안내를 작성했다. 기본 입력과 반복 처리는 기존 코드를 재사용한다.
- 기준: 요구사항 명세서 v1.2 SFR-004·045·008·046, QUR-002와 팀 개발 기준 5.3. 명세서의 미정 수치를 정식 확정한 것으로 처리하지 않는다.
- 재사용: 팀원의 HitScan.Box·IDamageable·DamageInfo와 기존 플레이어 LineRenderer 재질·교대 알림·개인 시험 씬. 공통/적 코드와 공용 프로젝트 설정은 수정하지 않는다. 외부 아트나 패키지는 추가하지 않았다.
- 검증 도구는 별도 Unity 복사본에만 두고 실제 검증 결과는 docs/player/VALIDATION.md에 기록한다.


## 큰길달리기새 적중 누적·강화 준비 유지 (2026-11-03)

- 생성형 AI: OpenAI Codex. 사용자 명시 요청에 따라 빗나감 포함 타수를 기본 공격 적중 승인 누적으로 변경하고, 강화 공격의 적중 시 소모·교대 초기화 보존·표시/대기 유지와 인스펙터 안내를 수정했다.
- 명세서 v1.2 SFR-045 원문과 다른 사용자 지정 구현임을 결정 문서에 기록했다. PDF와 다른 담당자 코드는 수정하지 않았다.
- 검증 도구는 별도 Unity 복사본에서만 실행했다. 기존 공통 피해 약속과 실제 적·상태 효과·스킬을 재사용해 누적 제외 조건을 확인했다. 외부 아트·패키지는 추가하지 않았다.


## 돌풍 모으기·독니 사격 구현 (2026-11-03)

- 생성형 AI: OpenAI Codex. 사용자가 정한 스킬 초기값과 당김/탄/취소 규칙을 바탕으로 돌풍 요청·적 이동 연결, 코브라 준비·비관통 풀링 투사체·중독, 전용 SO·프리팹 연결·시험 표시를 구현했다. 거북이 스킬은 사용자 후속 요청으로 보류했다.
- 재사용: 팀원의 HitScan.Circle·IDamageable·DamageInfo·IStatusReceiver·StatusRequest, EnemyStatus/StatusRules의 중독·보스 경직·면역, 기존 LineRenderer 재질·몸체 사각형 Sprite·DebugGui와 개인 시험 씬. 당김을 위해 Common에 IPullReceiver, Enemies에 EnemyPullMotion과 EnemyBrain의 최소 연결을 추가했다. 다른 적 공격/상태 로직은 변경하지 않았다.
- 검증은 Unity 6000.3.27f1 별도 복사본의 자동 입력·물리·실제 적 수신과 기존 동작 회귀로 수행했다. 외부 아트·패키지는 추가하지 않았다. 기준 명세 v1.2와 사용자 지정 비관통/초기값 차이는 DECISIONS.md에 기록했다.


## 코브라 기본 사격 (2026-11-03)

- 생성형 AI: OpenAI Codex. 사용자 요청과 시험값/비관통 선택에 따라 전용 기본 공격·SO와 3번 슬롯 연결을 작성했다. 기존 입력·반복 컨트롤러와 코브라 투사체 풀을 재사용하고, 중독 수 0인 기본탄은 중독 수신기를 호출하지 않도록 분리했다.
- 기준: 요구사항 명세서 v1.2 SFR-004·045·008, QUR-002와 팀 개발 기준. 독 속성 피해와 중독 상태 효과를 구분한다. 기존 독니 사격 초기값과 동작을 유지한다.
- 검증은 Unity 6000.3.27f1 별도 복사본에서 입력/물리/실제 적 수신과 스킬 회귀로 진행했다. 외부 아트·패키지는 추가하지 않았다.


## 세 동물 고유 습성·코브라 피해 8 (2026-11-03)

- 생성형 AI: OpenAI Codex. 사용자 요청과 여우불 시험값/교대 처리 선택을 바탕으로 기본 공격 적중 기록, 세 습성 컴포넌트, 추적 여우불 풀/탄, 대시 경로 검사와 데이터/프리팹/시험 표시를 구현했다. 기존 코브라 기본 공격 미커밋 작업을 보존하고 피해만 8로 조정했다.
- 기준: 요구사항 v1.2 SFR-007·008·046, 기존 SFR-045의 사용자 변경된 적중 누적 규칙과 팀 개발 기준. 구형 GameDesign의 여우불 수치는 시험값 제안의 참고로만 사용했고 사용자가 선택했다.
- 재사용: 기존 플레이어 투사체 풀 방식과 사각형 Sprite/재질, 몸체 Collider와 PlayerMovement, 팀원의 IDamageable·IStatusReceiver·EnemyStatus/StatusRules·DebugGui. 적/공통 코드는 변경하지 않았다. 외부 아트/패키지는 추가하지 않았다.
- 검증 도구는 별도 Unity 복사본에서만 사용했고 실제 결과/기본 계층 분리 조건은 docs/player/VALIDATION.md에 기록했다.


## 외부 글꼴 — Pretendard (2026-11-06)

- 11/6 외부 글꼴: Pretendard v1.3.9, 길형진(orioncactus), SIL Open Font License 1.1, https://github.com/orioncactus/pretendard
- 게임 화면 글꼴로 사용한다. 라이선스 파일은 글꼴 폴더의 LICENSE.txt.
## 귀향 보상·공용 축복 (2026-11-05)

- 생성형 AI OpenAI Codex로 SFR-009·012·013의 첫 구현 단계인 귀향 파티 제거·습성 계승·공용 축복을 연결했다. 기존 플레이어 입력·피해·파티·습성 코드를 재사용하고 개인 시험 씬으로 검증했다.


## 귀향 습성 시험장 보강 (2026-11-05)

- OpenAI Codex로 시험 UI 클릭과 게임 공격 입력을 분리하고, 두 파티 전환과 실제 잡몹 기반 습성 검증 환경을 추가했다. 기존 적 HP·상태 표시와 피해 알림을 재사용했다.

## 포식·Q 스킬 순환 (2026-11-05)

- 생성형 AI OpenAI Codex로 최신 요구사항 v1.3 SFR-009·010·011의 포식 파티 제거·포만감 보상·공용 계승 스킬 선택과 추가 속성 처리를 구현했다. 기존 여섯 스킬, 투사체 풀, 피해·상태 효과 공통 계약과 개인 시험장을 재사용했다. 기준 미정인 자기보호 추가 속성은 보류했다.
- 실제 Unity 프로젝트와 분리된 같은 버전의 사본에서 입력·물리·상태 수신과 기존 습성을 검증했다. 외부 아트나 패키지는 추가하지 않았다.

## 자기보호 폭발·포식 속성·입력 변경 (2026-11-06)

- OpenAI Codex로 사용자 지정 자기보호 지연 폭발, 포식 바람의 플레이어 방향 당김, 포식 전기의 예고 조건, Q/E 선택과 R 정화를 구현했다. 기존 미커밋 포식 작업, 적의 IPullReceiver/EnemyPullMotion 및 상태 효과 수신기와 시험 원 표시를 재사용했다.
- 격리 Unity 사본에서 실제 키 입력·물리·적 상태와 보호막 소진/교대/일시정지를 검증했다. 외부 아트·패키지를 추가하지 않았다.

## 동물 선택·결과 화면·전투 UI와 버프 (2026-11-11)

- 팀 제공 Aniway_Image와 추가 첨부한 엔딩 2 배경을 사용했다. 선택 카드 시트에서 오염 초상과 테두리를 분리했다. 잡몹 HP 눈금과 동물 카드 수치는 게임 데이터로 그린다.
- OpenAI Codex로 기존 씬과 프리팹을 연결하고, 보스 보상 후보 1스테이지 11종과 2스테이지 15종의 효과를 적용했다. 시험값과 발동 조건은 docs/buffs/HOW_IT_WORKS.md에 기록했다.

## 동물 이펙트 후속·경비 드론 (2026-11-14)

- 제공된 공격 이펙트와 연구원 드론의 PNG를 사용했다. 큰길달리기새·거북이·오리너구리, 코뿔소의 속박과 드론에 22개 시트를 추가했다.
- OpenAI Codex로 PR #38의 AnimalFxData·FrameFx에 기존 전투 알림을 연결했다(SFR-006·007·023·034·045). 공격 범위 선과 피해·판정·쿨타임은 유지했다. 거북이 보호막은 몸 중앙에 생성·피격·파열 이미지를 표시한다.
- Unity 6000.3.27f1 사본에서 이펙트 36개 연결과 플레이 모드 47개 항목을 확인했다. 두 파티로 출발해 범위 선과 효과의 동시 표시, 투사체와 상태 효과 정리, 보스 패턴의 드론 소환·파괴를 검증했다.
- 코브라 독니 사격의 준비·비행·적중은 제공된 AniWayCobraVFX의 8·5·6프레임 시안으로 교체했다. 준비 연출을 기존 0.2초에 맞췄고, 비행은 한 번 재생하고 끝 프레임을 탄이 사라질 때까지 유지한다.
- 같은 AniWayCobraVFX의 기본 공격 독침, 1~5중첩 그림과 중독 지속 효과도 연결했다. 중첩 표시는 적의 실제 중독 수치를 읽고, 발밑 효과와 함께 중독 만료·처치·정화 시 사라진다.

## 기본 공격 중 이동 감속 (2026-11-15)

- OpenAI Codex로 여섯 동물의 공통 기본 공격 입력에 걷기 감속을 연결했다(SFR-004·045). 버튼을 누르고 있으면 공격 대기 중에도 평소 속도의 65%로 걷고, 버튼을 떼면 원래 속도가 돌아온다. 배율은 이동 데이터 에셋에서 조절한다.
- OpenAI Codex로 기본 포만감 감소율(조작 초당 0.7·대기 초당 0.3)과 음식 1개의 파티 합계 회복량(36)을 갱신했다. 기존 균등 분배 및 버프 계산을 재사용했다(SFR-014·015).

## 늪 보스 악어 패턴 조정 (2026-11-15)

- OpenAI Codex로 악어 패턴의 회피 타이밍을 조정했다(SFR-023). 진흙은 악어를 중심으로 한 번에 3~5개를 무작위 방향과 거리(공간이 트인 곳 기준 2~5m)에 흩뿌린다. 오염 기둥 정화 중에는 패턴에서 제외한다. 착지 예고와 직접 피해는 없으며, 착지한 진흙은 반경 2.1m의 장판으로 각각 30초간 유지된다. 같은 곳에 장판이 겹칠 수 있고, 장판을 밟으면 이동 속도가 75%로 줄어든다.
- 물어뜯기는 예고 0.65초·반경 2.8m·전체 각도 100도, 데스롤은 전체 각도 90도이며, 단독 사용 시 예고는 0.6초다. 데스롤 적중 시 이동 불가와 출혈이 함께 걸리며, 2초 동안 0.5초마다 피해 5를 받고 교대하면 둘 다 해제된다. 물어뜯기는 70% 확률로 예고의 마지막 0.12초 동안 최대 1.9m 전진한다. 벽이나 전진 중 경로에 남은 플레이어 앞에서는 멈춘다. 부채꼴은 악어를 따라 움직이고 방향은 예고 시작 시 고정한다. 매복 예고 원은 잠수한 악어의 위치를 따라간다. 타격 0.42초 전에 플레이어 위치를 기준으로 이동 목적지를 고정하고 원에 밝은 테두리를 켠다. 악어는 그 지점까지 0.37초간 예고 원과 잔물결을 달고 이동한다. 이동 속도는 거리에 비례하며, 타격은 기존 예고가 끝나는 시점에 발생한다. 예고 중 악어는 HP를 5씩 세 번 회복하고 진흙 장판은 밝게 깜빡인다. 매복 타격과 동시에 진흙이 터져 피해 10을 주며, 장판이 겹쳐도 피해는 한 번만 들어간다. 매복이 중단되면 남은 회복을 멈추고 장판은 원래 색으로 돌아간다.

## 악어 꼬리치기와 근접 연계 (2026-11-15)

- OpenAI Codex로 악어의 기존 스프라이트와 부채꼴 예고를 재사용해 꼬리치기와 후속 연계를 구현했다(SFR-023). 꼬리치기는 연계 시작을 알리며 예고에 닿으면 피해 10을 준다. 시험값은 반경 1.15m·전체 44도·예고 0.2초다. 예고 시작 직전 바라보던 방향의 뒤를 고정한다.
- 물어뜯기를 골랐을 때 플레이어가 데스롤 사거리 안에 있으면 45% 확률로 꼬리치기부터 시작한다. 물어뜯기가 타격하는 즉시 데스롤 범위 예고를 띄우고, 물어뜯기의 기존 공격 동작 시간인 0.2초가 지나면 데스롤을 쓴다. 데스롤은 예고를 띄울 때 한 번 조준하고 같은 범위에 타격한다. 이어진 연계 후 회복은 0.9초(격앙 시 기존 배율 적용)다. 경직이나 약해짐 전환 시 진행 중인 연계도 취소한다.

## 오리너구리 빈틈 감지 번개 (2026-11-29)

- OpenAI 이미지 생성으로 투명 배경의 8프레임 전기 스프라이트를 만들었다. 금빛 지그재그가 적 몸 양옆에서 두 번 튄 뒤 작은 불꽃으로 사라지도록 구성했다. OpenAI Codex로 64×64px 프레임을 Unity에 연결했다.
