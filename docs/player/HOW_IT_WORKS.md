# 여우 기본 조작: 이동·공격 표시·대시·여우불 도약

## 명세서 v1.3 반영 (2026-11-04)

- 돌풍 모으기는 조준 방향 3m 앞 중심·반경 3m다. 판정과 원 표시는 같은 반경을 사용한다. 중심에서 3~4m 사이에만 있던 적과 플레이어 뒤쪽의 범위 밖 적은 이제 제외된다. 대상의 콜라이더가 원에 걸치는지는 기존 HitScan.Circle 규칙을 따른다.
- 보스는 움직이지 않고 WindGather_Test의 BossStaggerGauge만큼 경직을 받는다. 현재 10은 사용자 선택 시험값이며 명세의 정확한 점수는 미정이다. 보스의 자기 속성 면역·기존 경직 누적/임계값을 유지한다. 일반 넉백 20·약한 넉백 10에는 영향이 없다.
- 호출 순서: WindGatherSkill → IPullReceiver.TryPull(중심, 시간, 출처, 보스 점수) → EnemyBrain → EnemyPullMotion → 보스라면 EnemyStatus.ApplyPullStagger. 잡몹의 기존 당김·벽 검사는 유지한다.
- 큰길달리기새의 적중 기준 타수와 독니 사격의 비관통 방식은 이제 v1.3과 일치한다. 이 두 기능의 코드는 변경하지 않는다. 여우불 충전·탄속/사거리 등 다른 사용자 선택 시험값도 유지한다.
- 아래 날짜별 내용 중 과거 v1.2와의 차이 설명은 당시 기록이다. 현재 명세 판단은 이 항목을 우선한다.

## 세 동물의 습성과 코브라 피해 8 (2026-11-03)

- 코브라 기본 공격 피해는 사용자 요청으로 기존 10에서 8로 낮췄다. 간격 0.4초·사거리 8m·속도 12m/s·반경 0.1m와 독니 사격 피해 50은 유지한다.
- 여우 ‘여우불 준비’: 활성 상태의 시간으로 8초마다 최대 1개 충전. 기본 공격의 첫 피해 승인 대상에 추가 피해 10의 추적 여우불 한 발을 만든다. 속도 10m/s·최대 추적 3초·벽에서 소멸은 사용자 선택 시험값이다. 기존 시험 탄의 충돌 크기를 재사용한다.
- 충전은 공격 속도·적중 수와 무관하다. 준비되면 더 쌓지 않고 기본 공격이 적중할 때만 소모한다. 포만감 0에서도 충전한다. 교대 중 충전을 멈추고 진행 시간과 준비된 1개를 보존하며, 돌아오면 이어간다. 단순 몸체 비활성화도 진행을 보존한다.
- 여우불은 최초 적중을 기준으로 소모한다. 기본 공격으로 대상이 이미 쓰러졌거나 비행 중 죽으면 추가 피해 없이 소멸한다. 목표를 추적하면서 경로의 첫 살아 있는 적이나 벽에 닿으면 끝나며, 다른 습성이나 기본 공격 누적을 연쇄 발동하지 않는다. 자동 대상 변경으로 다른 추가 공격을 만들지 않는다.
- 큰길달리기새 ‘칼바람 걸음’: 일반 대시 기본 거리를 40% 늘려 현재 3→4.2m. 실제 이동 경로를 몸체 콜라이더 크기로 쓸어 피해 8(기준 10의 80%)과 약한 넉백을 한 적당 한 번 요청한다. 시작 위치·중간 구간·마지막 이동까지 검사하며 실제 벽 충돌로 못 간 구간은 추가하지 않는다.
- 대시 경로 피해는 일반 접촉 피해가 아니며, 대시 중에만 발생한다. 일반 대시 외 여우불 도약 등 이동 스킬에는 거리 증가와 경로 피해를 적용하지 않는다. 넉백 면역·벽 추가 피해·보스 약한 경직 10은 기존 EnemyStatus가 처리한다.
- 코브라 ‘맹독 송곳니’: 기본 공격의 승인된 대상별로 중독 1중첩. 동일 공격에서 같은 대상은 한 번만 처리하고 기존 EnemyStatus의 최대 5중첩·지속/면역 규칙을 유지한다. 독니 사격은 자체 중독 +3만 적용하며 습성 1을 더하지 않는다. 기존 기본 공격의 속성만으로 중독이 생기는 방식은 아니다.
- 발사된 기본탄은 발사 당시 습성을 기록하므로 코브라에서 교대해도 중독 1을 유지하며 새 동물의 습성을 뒤늦게 얻지 않는다. 스킬·대시 경로·여우불·중독 피해는 기본 공격 적중 기록을 만들지 않으므로 큰길달리기새 누적과 추가 공격을 연쇄 발동하지 않는다.

### 파일과 호출 순서

| 파일 | 역할 |
|---|---|
| PlayerTraitKind·PlayerTraitData | 습성 종류와 초기 수치. 실행 중 충전 상태는 저장하지 않음 |
| PlayerAnimalData.NativeTraits·PlayerTraits | 현재 동물의 고유 습성과 계승 플래그 조회. 같은 습성 중복 적용 방지 |
| PlayerBasicAttackContext | 기본 공격 동작 한 번의 습성 기록. 첫 적중/대상별 중복 구분 |
| FoxFireTrait·FoxFirePool·FoxFireProjectile | 시간 충전·소모, 여우불 재사용, 추적/충돌/소멸 |
| WindStepTrait | 일반 대시 시작/종료와 실제 경로 구간을 관찰해 1회 피해·약한 넉백 |
| PoisonFangsTrait | 기본 공격 적중의 중독 요청. 스킬/추가 공격은 받지 않음 |
| PlayerTraitTestDisplay | 충전·활성 습성의 개인 시험 표시 |

1. PlayerTraits는 현재 파티 동물의 NativeTraits와 실행 중 계승 플래그를 합친다. 포만감은 습성 활성 조건에서 제외한다. 기존 외부 이동 배율은 유지하고 일반 대시 기본 거리에만 습성 보너스를 먼저 적용한다. 습성 배율을 교대 때 수치 계산기에 다시 누적하지 않는다.
2. 세 기본 공격은 공격 시작 시 BasicAttackContext를 하나 만들고 TakeDamage true인 대상만 알린다. 현재 단일 탄뿐 아니라 이후 산탄 여러 발도 같은 기록을 공유할 수 있다.
3. 기록은 같은 대상을 한 번만 처리한다. 독 중첩은 대상별 한 번, 여우불은 공격의 첫 적중 한 번이다. 코브라 투사체는 기록을 함께 보관하며, 독니 사격은 기본 공격 기록을 만들지 않는다.
4. FoxFireTrait.Update는 습성이 활성일 때만 시간으로 충전한다. 여우불 추가 피해는 직접 TakeDamage만 호출하며 기본 공격 기록을 만들지 않는다.
5. PlayerDash는 시작 거리만 계산하고 기존 PlayerMovement가 몸체를 움직인다. WindStepTrait는 DashStarted~DashEnded 구간의 실제 Rigidbody2D 위치를 검사한다. 같은 대상 목록은 대시 시작 시 한 번 초기화한다.

### Unity에서 확인

1. Unity 6000.3.27f1 컴파일 완료 후 Assets/_Aniway/Scenes/Test/Player/Test_PlayerSwap을 연다. PlayerBase와 세 Animal 데이터의 습성 연결, PlayerTraits_Test 및 여우불 프리팹 연결은 완료했다.
2. 여우로 8초 기다려 시험용 ‘여우불 준비 완료 1/1’을 확인하고 허공 공격에서는 유지되는지, 적중 시 주황색 여우불이 한 발 나가는지 본다. 여러 적을 한 번에 맞혀도 한 발이어야 한다.
3. 충전 중 또는 준비 완료 상태에서 다른 동물로 교대했다 돌아와 진행/준비가 유지되는지 확인한다. 공격 중단이나 스킬 사용이 충전을 소모해서는 안 된다.
4. 2번 큰길달리기새로 Space를 써 거리 4.2m와 경로의 피해 8·약한 넉백을 본다. 벽이나 적의 몸 때문에 실제 거리가 짧아질 수 있다. 도약 등 일반 대시가 아닌 동작은 강화하지 않는다.
5. 3번 코브라 기본탄은 직접 피해 8과 중독 +1, 독니 사격은 피해 50과 중독 +3인지 본다. 기존 중독이 있으면 합산되며 최대 5다. 방어 배율 적용 후 수신 피해와 지속 피해는 별도로 표시될 수 있다.

PlayerTraits.SetInheritedTraits는 이후 귀향 담당이 전체 계승 결과를 전달할 연결점이다. 실제 작별·계승 UI·보상은 이번에 구현하지 않았고, 시험 씬의 기본 계승 값은 없음이다. 원본 명세서 PDF는 수정하지 않았다.

## 코브라 기본 공격 (2026-11-03)

- 현재 사용자 선택 시험값은 피해 8·공격 간격 0.4초·사거리 8m·속도 12m/s·판정 반경 0.1m다. 정식 밸런스 확정값이 아니며 CobraBasicAttack_Test에서 조절한다.
- 3번 슬롯의 코브라가 좌클릭을 유지하면 조준 방향으로 단일 투사체를 반복 발사한다. 첫 살아 있는 적이나 벽에서 사라지는 비관통 방식이다. 포만감은 쓰지 않는다.
- 기본 공격 자체는 독 속성 피해만 준다. 현재 연결한 맹독 송곳니 습성이 별도로 적중당 중독 1중첩을 추가한다. 독니 사격은 기존 피해 50·중독 3중첩·준비 0.2초·비용 20·재사용 9초를 유지한다.
- 두 공격은 기존 CobraProjectilePool과 투사체 프리팹을 함께 사용하지만 발사할 때 각자의 피해·사거리·속도·중독 수치를 복사한다. 기본탄 자체 PoisonStacks=0이며, BasicAttackContext가 습성 적중 효과를 별도로 처리한다. 독니 사격의 중독 3과 기본 공격 습성 1을 중복해서 적용하지 않는다.
- 여러 피격 콜라이더가 있어도 한 탄은 한 번만 피해를 주며, 피해를 거절한 적을 통과하지 않는다. 매 물리 갱신에 탄 반경으로 구간을 쓸어 얇은 벽도 검사한다. 이미 발사한 탄은 교대 뒤에도 원래 데이터를 유지한다.
- 입력·반복 간격·교대 대기는 기존 공통 컨트롤러를 쓴다. 대시·독니 준비 중 기본 공격은 막고, 동작이 끝나면 유지 입력을 이어간다. 준비가 끝나는 프레임에 기본 공격도 재개될 수 있으므로 좌/우클릭을 함께 누르면 각각의 탄이 나갈 수 있다.

### 파일과 호출 순서

| 파일 | 역할 |
|---|---|
| CobraBasicAttackData.cs | 기본 피해·간격·사거리·속도·반경 시험 데이터 |
| CobraBasicAttack.cs | 현재 동물/행동/생존 검사, 기본탄 데이터 구성, 발사 1회 알림 |
| CobraVenomProjectile.cs | 기존 충돌·피해·반환 유지, 중독 중첩 수가 양수일 때만 중독 요청 |

PlayerInputReader → PlayerAim → PlayerAttackController → CobraBasicAttack.TryAttack → 기존 풀 Fire/탄 Launch → 탄 FixedUpdate의 CircleCast → 첫 대상 TakeDamage → 풀 반환 순서다. 공격이 실행된 다음 공통 컨트롤러가 다음 발사 가능 시각을 갱신한다. 기본 공격 자체가 입력을 다시 읽거나 별도 반복 타이머를 만들지 않는다.

### Unity에서 확인

1. Unity 컴파일 완료 후 Assets/_Aniway/Scenes/Test/Player/Test_PlayerSwap을 열고 Play → Game 창 클릭 → 3번으로 교대한다. 기본 공격 데이터와 슬롯 연결은 완료돼 있어 컴포넌트를 추가할 필요가 없다.
2. 좌클릭을 유지해 보라색 탄이 0.4초마다 한 발씩 나가고 버튼을 놓으면 새 발사를 멈추는지 확인한다. 이미 발사한 탄은 계속 진행한다.
3. 새 적에게 기본 공격을 맞혀 직접 피해 8·맹독 송곳니 중독 +1·포만감 유지·뒤 적 미피격을 확인한다. 기존 교대 공격이나 독니 사격으로 걸린 중독과 혼동하지 않도록, 새 적이나 이전 중독이 끝난 대상을 사용한다.
4. 적을 향해 좌클릭을 누른 채 우클릭한다. 독니 준비 중에는 기본 발사를 멈추고 이후 재개한다. 독니는 피해 50·중독 +3, 기본탄은 피해 8·맹독 송곳니 중독 +1로 구분한다.
5. 벽/기둥 차단, 사거리 밖 미피격, 대시 후 발사 재개, 교대/재활성화 후 발사 간격과 피해 중복 여부를 확인한다. 기본 공격 때문에 포만감이 줄어서는 안 된다.

공용 입력 에셋·프로젝트 설정·적/공통 코드·기존 스킬 데이터·투사체 프리팹과 원래 씬은 변경하지 않았다. 세 동물의 기본 공격·고유 스킬·이번 세 습성을 연결했다. 거북이와 전체 작별 절차는 이후 단계다.

## 돌풍 모으기·독니 사격 (2026-11-03)

- 이번 범위는 큰길달리기새·코브라 고유 스킬이다. 거북이 자기보호는 사용자 요청으로 나중에 구현한다. 원본 요구사항 PDF는 수정하지 않았고 사용자 지정 초기값과 차이를 DECISIONS.md에 기록했다.
- 돌풍 모으기: 포만감 15·재사용 5초, 사용 순간 조준 방향 전방 3m 지점을 중심으로 반경 3m, 피해 10(기준 10의 100%). 적을 0.3초 동안 중심으로 당긴다. 중심 3m·반경 3m의 원이며 부채꼴로 자르지 않는다.
- 잡몹 당김은 벽과 몸 충돌을 존중한다. 당김 자체가 예고·공격을 끊지는 않지만, 피해로 기존 약해짐 비틀거림이 발생하는 규칙은 유지한다. 돌진·도약 중에는 기존 강제 이동 면역을 유지한다. 보스는 이동 대신 데이터의 경직 시험값 10을 받고 자기 속성 면역도 유지한다.
- 벽 차단은 당김 이동과 투사체에 적용한다. 돌풍 피해는 기존 HitScan.Circle의 원형 검색을 사용하며 별도 벽 시야 검사를 추가하지 않았다. 같은 대상은 한 번만 피해/당김을 받는다. 이미 보낸 당김은 플레이어가 이동/교대해도 고정 중심에서 끝난다.
- 독니 사격: 포만감 20·재사용 9초, 0.2초 준비 후 피해 50(기준 10의 500%)·중독 3중첩의 비관통 탄. 사거리 12m·속도 20m/s·판정 반경 0.1m는 사용자 선택 시험값이다. 가장 먼저 닿은 살아 있는 적 또는 벽에서 사라진다. 피해가 거절돼도 그 적을 통과하지 않으며, 중독은 피해 승인 후 생존 대상에만 요청한다.
- 중독은 기존 EnemyStatus가 3중첩을 더한다. 기존 중독이 있으면 공통 최대 5까지 합산하고 독 속성 보스 면역 등 기존 규칙을 유지한다.
- 준비 중 이동할 수 있고 기본 공격은 막는다. 시작 시 방향·피해·탄 수치를 복사하며, 이후 조준을 바꿔도 발사 방향은 변하지 않는다. 발사 위치는 준비가 끝난 현재 몸체 위치다.
- 대시·교대·비활성화·전투 불능이면 준비를 취소하고 이미 사용한 포만감/재사용 대기는 유지한다. 대시가 발사 완료와 같은 프레임에 들어와도 먼저 취소한다. 이미 발사된 탄은 교대해도 독니 사격의 피해와 중독을 유지한다.
- 두 스킬의 피해는 큰길달리기새 기본 공격의 적중 누적에 포함되지 않고 누적/강화 준비를 초기화하지 않는다. 입력은 기존 PlayerInputReader만 읽으며 우클릭 유지로 반복 사용하지 않는다.

### 파일과 호출 순서

| 파일 | 역할 |
|---|---|
| WindGatherData·WindGatherSkill·WindGatherPreview | 돌풍 초기값, 원형 대상 검색·피해/당김 요청, 고정 원 표시 |
| IPullReceiver | 받는 쪽에 중심·시간·출처·선택적 보스 경직 점수로 당김을 요청하는 공통 약속 |
| EnemyPullMotion·EnemyBrain | 적의 면역·벽 검사와 당김 속도 계산. 실제 속도는 기존 Brain 한 곳에서 적용 |
| CobraShotData·CobraShotSkill | 독니 초기값과 방향 고정·준비·취소·발사 요청 |
| CobraProjectileShot | 준비 시작 시 복사한 피해·출처·탄 수치. 실행 중 상태를 SO에 저장하지 않음 |
| CobraProjectilePool·CobraVenomProjectile | 탄 재사용, 매 물리 갱신 구간 원형 스윕 검사, 첫 충돌의 피해·중독·반환 |
| CobraShotPreview·PlayerSkillTestDisplay | 준비 방향과 시험용 현재 스킬/재사용 대기 표시 |

1. PlayerInputReader가 우클릭을 새로 누른 프레임을 읽고 PlayerAim이 조준을 갱신한다.
2. 교대·대시가 먼저 처리된 뒤 PlayerSkillController가 동물·비용·대기·준비 중 여부를 검사하고 포만감을 확보한다. 시작 실패 시만 비용을 반환한다.
3. 돌풍은 즉시 피해·당김 요청을 보낸다. EnemyPullMotion은 각 물리 갱신의 허용 이동량을 계산하고 EnemyBrain이 기존 속도 적용 지점에서 사용한다. 잡몹에게 일반 넉백을 대신 걸어 벽 추가 피해 8을 만드는 방식은 사용하지 않는다.
4. 독니는 준비를 시작한다. CobraShotSkill.LateUpdate(80)가 대시(50)와 공통 스킬 처리(75) 뒤 발사하고, 기본 공격(100)은 준비 중 차단한다. PlayerMovement의 몸체 속도 적용은 바꾸지 않는다.
5. 투사체는 이번 물리 걸음의 거리만큼 CircleCast로 적/벽을 함께 찾고 가장 가까운 충돌을 선택한다. 중복 콜라이더도 첫 충돌 한 번만 처리한다. 거리 끝이나 충돌 시 풀로 반환한다.

### Unity에서 확인

1. Unity 6000.3.27f1 컴파일 완료 후 Assets/_Aniway/Scenes/Test/Player/Test_PlayerSwap을 열고 Play → Game 창을 클릭한다. 기존 씬은 수정하지 않았으며 PlayerBase 프리팹 연결로 새 스킬을 사용한다.
2. 2번으로 교대하고 스킬 제한 1초 뒤 우클릭한다. 하늘색 반경 3m 원과 적이 모이는 모습을 확인한다. 현재 포만감은 15 감소하고 시험용 스킬 글씨에 5초 대기가 표시된다.
3. 큰길달리기새 기본 공격을 적중해 누적을 쌓은 뒤 돌풍을 사용한다. 기본 공격 누적은 그대로여야 한다. 벽 앞 적은 벽을 통과하지 않고, 돌진 중 적은 피해만 받아야 한다.
4. 3번으로 교대하고 제한이 끝나면 우클릭한다. 준비 방향 선 → 보라색 탄을 확인한다. 포만감 20 감소·9초 대기, 새 적에게 직접 피해 50·중독 3중첩, 뒤의 적은 맞지 않는지 확인한다.
5. 준비 중 이동·조준 변경·Space 대시·번호키 교대를 시험한다. 시작 방향 유지, 대시/교대 취소, 비용/대기 보존이 맞아야 한다. 이미 발사한 탄은 교대해도 유지된다. 벽·기둥에서 사라지고 사거리 밖으로 진행하지 않아야 한다.

PlayerBase에 두 스킬·전용 풀·표시와 각 슬롯 연결이 완료돼 있으므로 직접 컴포넌트를 추가할 필요가 없다. 수치는 WindGather_Test·CobraShot_Test에서 바꾼다. 코브라 기본 공격은 최신 항목에서 추가했다. 세 습성은 최신 항목에서 구현했다. 거북이 보호막·정화 연결은 아직 없다. HitScan과 스윕 결과 배열은 현재 공통 규모의 최대 32개 콜라이더를 기준으로 하므로 대규모 웨이브 통합 시 함께 검토한다.

## 큰길달리기새 기본 공격 (2026-11-03)

- 근접 공격의 모양은 사용자가 선택한 앞쪽 I자 찌르기이며, 실제 판정은 조준 방향의 좁은 직사각형이다. 입력·피해·데이터 구조는 명세서 v1.2와 팀 기준을 따르되, 타수는 2026-11-03 사용자가 명시한 적중 누적 규칙을 우선 적용했다. 당시 v1.2는 빗나간 공격도 셌지만, 현재 v1.3의 SFR-045는 이 적중 누적 규칙과 일치한다. 원본 PDF는 수정하지 않았다.
- 사용자 선택 시험값: 피해 8, 공격 간격 0.2초, 길이 1, 폭 0.3, 최종타 1.75배(피해 14). 밸런스 확정값이 아니며 RoadrunnerAttack_Test 데이터 에셋에서 조절한다.
- 기본 공격을 네 번 적중하면 강화 공격(최종타)이 준비된다. 적중은 대상의 IDamageable.TakeDamage가 true를 반환한 경우다. 한 공격으로 여러 적·콜라이더를 맞혀도 1회만 누적한다. 빗나가거나 모든 대상이 피해를 거절하면 기존 누적을 유지한다. 강화 공격도 적중해야 준비를 소모하고 0부터 시작한다.
- 타수는 실행 중 컴포넌트에만 보관한다. 좌클릭 해제·공격 중단·대시·스킬·단순 재활성화는 누적과 강화 준비를 초기화하지 않는다. 실제 수동/자동 교대만 초기화한다. 공격 대기는 기존 몸체 컨트롤러가 계속 보관하므로 빗나가도 공격 간격은 적용한다. 습성·중독·추가 공격의 피해는 기본 공격 적중 수에 포함하지 않는다.
- Wind 속성 피해만 전달한다. 기본 공격 자체는 넉백 등 상태 효과를 요청하지 않는다. 같은 공격에 여러 콜라이더가 잡혀도 한 적은 한 번만 맞는다. 포만감을 쓰지 않는다.
- 일반 공격은 하늘색 직선, 최종타는 더 굵고 밝은 직선이다. 길이와 판정 범위는 같다. 표시가 몸체 이동을 따라오며, 표시 자체는 피해를 반복하지 않는다.

### 파일과 호출 순서

| 파일 | 역할 |
|---|---|
| RoadrunnerAttackData.cs | 피해·간격·길이·폭·최종타 배율과 표시 시간 기본 데이터 |
| RoadrunnerBasicAttack.cs | 실행 중 타수, 직사각형 검색, 대상별 피해, 공격 1회 알림 |
| RoadrunnerAttackPreview.cs | 공격 알림을 받아 직선 표시. 대시·교대·비활성화 시 숨김 |
| PlayerPartyDisplay.cs | 실제로 비어 있는 공격/스킬만 미연결로 안내 |

1. PlayerInputReader.Update가 좌클릭 유지와 조준 위치를 읽는다. 새 공격은 입력을 직접 읽지 않는다.
2. PlayerAim이 조준 방향을 갱신하고, 기존 PlayerAttackController.LateUpdate가 행동·교대·생존 조건과 공격 대기 시각을 검사한다.
3. 선택한 RoadrunnerBasicAttack.TryAttack이 이번 타수·피해·위치·방향을 기록한다. HitScan.Box 결과에 DamageInfo를 전달하고 TakeDamage 승인 여부를 모은다. 한 대상이라도 승인하면 이번 기본 공격을 1회 누적하거나 강화 준비를 소모한다. 그 뒤 빗나감과 관계없이 AttackPerformed를 한 번 보낸다. LastAttackHit는 실제 승인 여부다.
4. RoadrunnerAttackPreview가 이번 공격의 기록으로 I자 선을 표시한다. Controller는 적중 여부와 관계없이 실행한 공격의 다음 실행 가능 시각을 갱신한다.
5. 실제 교대가 끝나면 Party.Swapped 알림으로 타수를 초기화한다. 기존 여우 공격과 스킬, 공통 반복 처리·교대 공격은 변경하지 않았다.

### Unity에서 확인

1. Unity 컴파일이 끝난 뒤 Assets/_Aniway/Scenes/Test/Player/Test_PlayerSwap 씬을 연다. Play 후 Game 창을 클릭하고 2번으로 교대한다.
2. PlayerBase의 RoadrunnerBasicAttack에는 RoadrunnerAttack_Test와 Enemy 층이 연결돼 있다. Party의 2번 슬롯 공격은 이 컴포넌트다. RoadrunnerAttackPreview는 별도 자식 LineRenderer를 사용한다. 추가 연결은 필요 없다.
3. 적의 바로 앞에서 좌클릭을 유지한다. 일반 공격을 4회 적중시키면 다음 공격부터 피해 14의 강화 공격이 준비된다. 실제 적 방어 배율에 따라 수신 피해는 달라진다. 사거리 밖과 옆/뒤의 적은 맞지 않아야 한다.
4. 허공에 여러 번 공격해도 누적되지 않는지 확인한다. 적을 2회 맞힌 뒤 빗나가거나 쉬어도 2회가 유지되고, 다시 2회 맞히면 강화 공격이 준비돼야 한다. 강화 공격을 빗맞힌 뒤 적중시키면 그때 준비를 소모한다. 교대 후 돌아오면 누적 0부터 시작한다.
5. 대시 중 공격하지 않고 착지 후 유지 공격을 재개하는지, 여우로 돌아오면 기존 부채꼴·도약이 유지되는지, 재활성화 후 중복 피해나 남은 선이 없는지 확인한다.

고유 스킬·습성·버프·작별 기능과 다른 동물 공격은 이번 범위에 포함하지 않았다. 향후 피해 배율 추가 시 SFR-046에 따라 최종타 증가분과 다른 증가분을 더해서 계산해야 하며, 현재 추가 버프 처리기는 없다. 습성·버프는 최종타의 단일 AttackPerformed 알림을 공격 1회로 취급해야 한다.

## 교대 구현 현재 상태 (2026-11-02)

개발 기준은 요구사항 명세서 v1.2의 SFR-001·004·005·008·011·016과 팀 기준 5.3이다.

- 공통 PlayerBase 몸체 하나로 여우(주황·HP 100), 큰길달리기새(하늘색·HP 80), 코브라(보라·HP 90)를 교대한다. 외형은 모두 같은 단색 사각형 몸체를 색으로 구분하며, 기존 조준 표시 두 개만 별도로 남아 있다. 귀·입 장식은 되살리지 않았다.
- 1·2·3은 각각 고정 슬롯이다. 현재 슬롯·빈칸·전투 불능·포식·귀향 상태의 슬롯은 교대하지 않는다. 번호키는 스킬 사용 키로 바뀌지 않는다.
- 수동 교대 후 2초 재교대 제한, 1초 전체 스킬 제한, 0.3초 보호 무적을 적용한다. 교대 시 선택 스킬은 들어온 동물의 고유 스킬로 돌아가며 기존 스킬별 재사용 대기는 유지한다.
- 교대 공격은 들어온 동물 기준 반경 2m·기준 피해 10의 80%(8)이며, 같은 적에게 한 번 피해와 약한 상태 효과를 요청한다. 여우는 화상, 큰길달리기새는 넉백, 코브라는 1중첩 중독이다. 면역·지속·중첩·보스 경직 처리는 기존 적의 IStatusReceiver에 맡긴다. 직접 피해로 쓰러진 대상에는 상태 효과를 추가 요청하지 않는다.
- 현재 동물의 HP가 0이면 다음 번호부터 조작 가능한 슬롯을 찾아 자동 교대한다. 마지막 번호 뒤에는 1번부터 검사한다. 수동 교대 대기 중에도 실행하며 보호 무적은 1초다. 마지막 남은 동물로 들어올 때도 교대 공격을 실행한다.
- 전원 전투 불능이면 조작과 몸체 이동을 멈추고 GameOver 이벤트 및 시험용 안내를 보낸다. 결과 화면·축복·스테이지 클리어 복귀와 회복은 아직 연결하지 않았다.
- 동물별 현재 HP·포만감은 PlayerAnimalState에 남아 있으며 교대나 몸체 재활성화로 회복하지 않는다. 시간에 따른 포만감 감소·음식·고갈 약화는 이번 작업에 포함하지 않았다.
- 여우의 기존 기본 공격·도약은 유지한다. 큰길달리기새는 전용 찌르기 기본 공격까지 연결했다. 큰길달리기새의 돌풍 모으기와 코브라의 독니 사격을 연결했다. 세 동물의 고유 습성도 연결했으며 각 동물 전용 기본 공격·고유 스킬을 사용한다. 해당 동물로 교대하면 시험용 표시에서 미연결 사실을 알려 준다.
- 일반 대시 기준 거리 3·지속 0.2초·이동 속도는 기존 공통 시험값을 유지한다. 큰길달리기새는 칼바람 걸음으로 일반 대시 거리가 4.2가 되며 이동 스킬 거리는 늘어나지 않는다.

### 파일과 역할

| 파일 | 역할 |
|---|---|
| PlayerAnimalData.cs | 동물 ID·이름·속성·HP/포만감 기본 데이터·사각형 색을 가진 SO |
| PlayerAnimalStatus.cs | 사용 가능·전투 불능·포식·귀향 구분 |
| PlayerAnimalState.cs | 한 동물의 실행 중 HP·포만감·사용 가능 상태 |
| PlayerAnimalSlot.cs | 고정 슬롯에 동물 데이터와 같은 몸체의 공격·고유 스킬 컴포넌트 연결 |
| PlayerSwapData.cs | 교대 제한·무적·공격 반경·피해 초기값을 가진 SO |
| PlayerPartyController.cs | 파티 초기화, 수동/자동 교대 검사, 능력·색 연결 변경, 전원 전투 불능 알림 |
| PlayerSwapAttack.cs | Enemy 층 범위 검사, 한 대상 한 번 피해·약한 상태 효과 전달, 판정 위치·반경 기록과 표시 알림 |
| PlayerSwapAttackPreview.cs | 교대 공격 알림을 받아 실제 판정 위치에 원을 잠깐 표시. 피해를 처리하지 않음 |
| PlayerInvulnerability.cs | 대시/도약 무적과 교대 보호를 함께 확인. 짧은 보호가 긴 보호를 줄이지 않음 |
| PlayerPartyDisplay.cs | 고정 슬롯별 동물 이름·HP·포만감·상태, 교대/스킬 제한 및 미구현 능력 표시 |

위 스크립트는 모두 Assets/_Aniway/Scripts/Characters에 있다. 기존 PlayerHealth와 PlayerSatiety는 현재 슬롯의 상태를 읽는 연결점이 되었고, 파티가 없는 단독 시험 몸체의 기존 기능도 남겨 두었다. 인스펙터의 기존 _currentHp/_currentSatiety는 단독 시험용이며, 파티 상태는 새 슬롯 표시에서 확인한다.

### 입력부터 교대까지 호출 순서

1. 각 컴포넌트의 Awake가 연결을 찾는다. PlayerPartyController.Awake는 고정 슬롯마다 실행 중 상태를 한 번 만든다. Start가 최초 동물의 능력과 색을 적용하며 시작할 때 교대 공격·쿨타임·보호를 만들지는 않는다.
2. PlayerInputReader.Update(-100)가 기존 입력과 번호키 요청 하나를 읽는다. 같은 프레임에 여러 번호를 누르면 낮은 번호 요청 하나만 사용하고, 누르고 있는 키가 대기 종료 뒤 자동으로 교대하지 않는다.
3. PlayerAim.LateUpdate(0) 뒤 PlayerPartyController.LateUpdate(25)가 수동 교대를 검사한다. 성공하면 기존 이동 행동을 CancelCurrentMotion으로 취소하고, 현재 슬롯·능력·색을 바꾸고 제한·무적을 부여한 뒤 교대 공격을 한 번 실행한다.
4. PlayerDash(50), PlayerSkillController(75), PlayerAttackController(100)는 교대가 발생한 프레임에는 새 행동을 시작하지 않는다. 실패한 교대 요청은 다른 정상 입력을 막지 않는다. 일반 이동은 기존 PlayerMovement.FixedUpdate가 계속 맡는다.
5. 적의 TakeDamage 호출을 받은 PlayerHealth는 현재 동물 HP만 줄인다. 전투 불능이면 Party.HandleDefeat가 수동 제한과 무관하게 다음 동물로 교대한다. 전원 전투 불능일 때만 입력·이동을 끄고 Rigidbody2D를 정지한다.

교대 시 이미 사용한 포만감과 스킬 재사용 대기는 반환하지 않는다. 취소된 여우 도약은 MotionCompleted가 발생하지 않아 착지 피해를 만들지 않는다. 대시 재사용 대기와 기본 공격 간격은 몸체에서 유지한다. 버프의 기존 최종 배율도 교대하면서 다시 누적하지 않는다.

### Unity에서 시험하는 순서

1. Unity 6000.3.27f1에서 컴파일 완료를 기다린다.
2. Project의 Assets → _Aniway → Scenes → Test → Player → Test_PlayerSwap 씬을 연다. 같은 방·적 3종을 유지한 개인 시험 씬이다. 다른 씬에 적 시험 대역을 추가하지 않는다.
3. Hierarchy의 PlayerBase 하나에 PlayerPartyController·PlayerInvulnerability·PlayerSwapAttack·PlayerPartyDisplay가 추가돼 있다. 별도로 추가하거나 다시 연결할 필요는 없다.
4. PlayerPartyController의 Slots 3칸에는 Animal_Fox_Test·Animal_Roadrunner_Test·Animal_Cobra_Test, Swap Data에는 PlayerSwap_Test, Body Renderer에는 기존 Body가 연결돼 있다. 여우 슬롯에는 기존 근접 공격·도약, 큰길달리기새 슬롯에는 RoadrunnerBasicAttack·WindGatherSkill, 코브라 슬롯에는 CobraBasicAttack·CobraShotSkill을 연결했다.
5. Play 후 Game 창을 클릭한다. 1=여우·2=큰길달리기새·3=코브라, WASD 이동, Space 대시, 여우 좌클릭 유지 기본 공격·우클릭 도약을 시험한다. 번호키는 키보드 윗줄이며 숫자 패드는 이번에 연결하지 않았다.
6. 피해를 받아 여우 HP가 줄어든 뒤 2로 교대하고, 2초 후 1로 돌아와 HP가 유지되는지 확인한다. 여우 스킬을 썼다면 포만감과 스킬 대기도 유지돼야 한다.
7. 적 가까이에서 교대하면 피해 8과 약한 상태 효과가 적용된다. 거북이 껍질이나 보스 면역처럼 받는 쪽 규칙은 그대로 적용된다. 교대 직후 적 공격에는 HP가 줄지 않아야 한다. 교대 공격 위치에는 들어온 동물 색의 반경 2m 원이 0.2초 표시된다. 원이 남아 있는 동안 추가 피해를 주지는 않는다.
8. 현재 동물을 쓰러뜨려 다음 번호의 살아 있는 동물로 자동 교대되는지 확인한다. 모두 쓰러지면 다시 시험하기 위해 Play를 종료하고 재시작한다. R 되살리기는 없다.

수동으로 파티 구성을 바꾸려면 Play를 종료한 뒤 PlayerPartyController의 Slots에서 서로 다른 PlayerAnimalData를 지정한다. 데이터 에셋은 Create → AniWay → Player → Animal Data / Swap Data로 만들 수 있다. HP는 연결된 PlayerHealthData, 포만감은 PlayerSatietyData에 둔다. 공격·스킬은 실제 구현이 있는 경우에만 같은 PlayerBase 몸체의 컴포넌트를 연결한다. 씬 전용 변경은 프리팹에 무심코 Apply하지 않도록 변경 범위를 확인한다.

### 이후 연결할 지점

- 시작 동물 선택 화면: 초기 Slots 구성과 Initial Slot을 연결. 선택 화면 자체는 이번에 구현하지 않았다.
- 작별: TryRemoveInactiveAnimal(슬롯 인덱스, Consumed/Returned)로 현재 조작하지 않는 슬롯을 제외할 수 있다. 인덱스는 0·1·2이며 키 번호는 1·2·3이다. 현재 동물 작별, 포식 스킬·귀향 습성·축복과 보상 처리는 별도 구현이 필요하다.
- 회복: 현재 동물은 PlayerHealth.Restore, 개별 동물은 GetState(index).RestoreHp/RestoreSatiety로 연결할 수 있다. 전투 불능의 HP 회복은 허용하지 않는다. 스테이지 클리어 복귀 API는 아직 없다.
- 게임 흐름: Party.GameOver를 듣고 정식 결과 화면과 전체 전투 종료를 연결한다. 지금은 공통 몸체의 조작 정지와 시험용 안내만 제공한다.

아래는 교대 추가 이전부터의 구현 원리·선택 기록이다. 한 마리만 대상으로 한 설명과 HP 0 전체 정지는 위의 최신 파티 동작으로 대체한다.

---

## 이전 단계 구현 기록

아래는 당시 구현 범위를 기록한 설명이다. 현재 상태는 문서 상단의 최신 설명을 우선한다.

### 당시 만든 것

- 공통 플레이어 몸체 하나, WASD 이동, 마우스 조준 방향 표시.
- 좌클릭을 누르고 있는 동안 공격 간격마다 조준 방향에 공격 부채꼴의 테두리를 잠깐 표시한다. 버튼을 놓으면 반복을 멈춘다. 공격 간격 0.4초·반지름 1.5 단위·전체 각도 90도는 사용자가 선택한 시험값이다.
- 버튼 유지와 반복 처리는 모든 동물의 공통 규칙이다. 현재 연결한 실제 공격은 여우용 근접 표시뿐이며, 다른 동물의 투사체·산탄·최종타는 아직 구현하지 않았다.
- 부채꼴은 표시되는 동안 몸체의 이동을 따라온다. 한 번 표시된 공격의 방향은 시작 순간의 방향을 유지하고, 다음 공격은 최신 조준 방향을 사용한다.
- 주황색 도형은 여우 임시 표시물이며 정식 그림·애니메이션이 아니다.
- 청록색 표시물이 조준 방향을 나타낸다. 물리 몸체와 여우 도형은 회전하지 않는다.
- 여우 기본 공격은 공격 순간 Enemy 층의 부채꼴 대상을 찾아 공통 IDamageable.TakeDamage로 피해를 준다. 피해 10은 이번 연동 시험값이다. 기본 공격으로 상태 효과를 요청하지 않는다.
- Space 일반 대시를 구현했다. 거리 3·지속 0.2초는 사용자 선택 시험값, 재사용 대기 3초는 명세서 초기값이다.
- 우클릭 1회로 여우불 도약을 사용한다. 조준 위치까지 최대 5단위를 0.4초에 이동하며, 재사용 대기는 6초, 비용은 포만감 15다. 벽 앞 실제 착지 위치에 반경 2의 원을 잠깐 표시한다.
- 여우 한 마리의 시험용 포만감 검사·소모를 구현했다. 100에서 시작하며 현재 값은 컴포넌트에만 저장한다.
- 공통 몸체에 HP·피해 수신과 대시/도약 무적 판정을 연결했다. 시험 최대 HP는 100이고 0이면 조작을 멈춘다. 습성·파티·교대·상태 효과·포만감 시간 감소/음식/고갈 약화는 아직 없다.
- 관련 요구사항은 SFR-004의 이동·기본 공격 입력, SFR-045의 여우 기본 공격 표시, QUR-002의 데이터 분리 부분이다. 해당 요구사항 전체를 구현 완료한 것은 아니다.

## 적과 피해 주고받기 (2026-11-02)

### 바로 시험하기

1. 개인 시험 씬 `Assets/_Aniway/Scenes/Test/Player/Test_PlayerCombat.unity`를 연다. 기존 Test_PlayerBase와 공용 SampleScene은 변경하지 않았다. 기존 씬에서도 PlayerBase 프리팹을 통해 HP와 피해 수신이 적용된다.
2. Play하면 화면 왼쪽 위에 팀원 시험 화면과 같은 초록색 HP 막대와 `플레이어 HP 100/100`, 대시 준비·남은 시간 표시가 나온다. 정식 HUD 연결 전의 시험용 표시다.
3. 노란 시험 표적을 조준해 좌클릭한다. 부채꼴 안의 표적 HP가 공격마다 10 감소한다. 표적은 콜라이더가 2개지만 한 번씩만 맞는다. 유지 공격 간격 0.4초와 범위 1.5·전체 각도 90도는 기존 시험값을 유지했다.
4. 왼쪽의 빨간 구역에 걸어 들어가면 피해 요청마다 HP가 10씩 감소한다. 이 구역은 FoxMelee_Test의 피해와 간격을 사용하는 개인 시험 도구이며, 실제 적 AI나 공격을 대신하는 구현이 아니다.
5. 빨간 구역을 대시·도약으로 통과하며 HP가 줄지 않는지 확인한다. 무적이 끝난 뒤 안에 머무르면 다시 피해를 받는다. 실제 적의 근접 공격과 투사체 연동은 검증 복사본에서 별도로 확인했다.
6. HP가 0이면 입력·진행 중 이동을 멈추고 몸체 위치를 고정한다. HP와 Player 태그·Layer는 유지한다. 게임 오버·자동 교대·부활·회복은 아직 없다. 다시 시험하려면 Play를 종료하고 시작한다.

실제 적 구현은 아직 develop에 없었다. 허용받은 HitScan만 원본으로 추가했으며, 다른 적 스크립트·프리팹·데이터는 실제 프로젝트에 가져오지 않았다. 적 구현이 develop에 들어오면 새 개인 시험 씬에 PlayerBase와 적 프리팹을 함께 배치해 확인한다. 적 시험 대역 TestPlayerDummy와 PlayerBase를 동시에 Player 태그로 두지 않는다. 다른 담당자의 시험 씬은 직접 변경하지 않는다.

### 컴포넌트와 수치

| 파일/설정 | 역할 |
| --- | --- |
| Characters/PlayerHealthData.cs | 최대 HP 기본값 형식. FoxHealth_Test.asset의 100은 사용자가 선택한 시험값이다. |
| Characters/PlayerHealth.cs | 공통 몸체에 IDamageable 구현. 현재 HP는 컴포넌트에만 보관한다. Awake에서 한 번 초기화하고 재활성화로 회복하지 않는다. |
| Characters/PlayerHealthDisplay.cs | 적 담당의 DebugGui로 HP 막대와 대시 준비·무적·남은 재사용 시간을 그린다. PlayerHealth·PlayerDash·PlayerMovement를 읽으며 입력과 실제 상태를 바꾸지 않는다. |
| Characters/PlayerMeleeAttack.cs | 공격 순간 HitScan.Sector로 Enemy 대상 검색과 피해 요청. Target Layers는 Enemy다. |
| Characters/PlayerMeleeAttackData.cs | Damage·Element·AttackName 추가. FoxMelee_Test는 10·Fire·여우 기본 공격이다. 원래 간격/범위/표시 수치는 유지한다. |
| Enemies/Combat/HitScan.cs | 적 브랜치 3a5647f의 허용된 원본과 .meta를 변경 없이 재사용한다. |
| Scenes/Test/Player/PlayerCombatTestTarget.cs | 개인 시험용 IDamageable 표적과 HP 표시. 실제 적이 아니다. |
| Scenes/Test/Player/PlayerCombatTestHazard.cs | 개인 시험용 접촉 구역. 공통 DamageInfo로 플레이어의 피해 수신을 시험한다. |

PlayerBase에는 PlayerHealth와 PlayerHealthDisplay를 추가했고 Health Data에 FoxHealth_Test를 연결했다. 루트의 태그와 Layer는 모두 Player이며, 실제 몸체 Collider2D도 이 루트에 있다. 여우 Max HP 100은 명세서 v1.2의 초기값이다. 기본 공격 Damage 10은 아직 시험값이다. 피해 10의 확정 여부는 사용자가 회의 안건으로 다루기로 했으며 이 작업에서 외부 회의록이나 이슈를 게시하지 않았다.

### 알고리즘과 호출 순서

1. 적은 플레이어의 IDamageable.TakeDamage(info)를 부른다. PlayerHealth는 비활성·사망·0 이하 피해·PlayerMovement.IsInvulnerable을 검사한다. 거절 시 false, 수신 시 HP를 줄여 0 이상으로 제한하고 true를 반환한다.
2. 대시와 도약은 기존 공통 이동의 무적 상태를 그대로 제공한다. Layer나 공용 충돌 표를 바꾸어 무적을 만들지 않는다. 무적이 끝나면 다시 맞는다. 피격마다 추가 무적이나 넉백은 넣지 않았다.
3. HP 0에서는 InputReader를 꺼 입력을 초기화하고 Movement를 꺼 진행 중 동작을 취소한다. Rigidbody2D 속도/회전을 0으로 하고 FreezeAll로 정지한다. HP 표시 컴포넌트와 몸체는 남긴다.
4. 좌클릭 유지 조건과 공격 간격 검사를 통과하면 PlayerMeleeAttack.TryAttack이 물리 몸체의 시작 위치·방향을 기록한다. HitScan.Sector에는 Range와 ArcAngle의 절반(90 → 45), Enemy LayerMask를 넘긴다.
5. HitScan은 원 안의 콜라이더를 모으고 콜라이더 bounds 중심의 각도로 걸러낸다. GetComponentInParent<IDamageable>()로 몸체를 찾고 죽은 대상과 중복을 제외한다. 플레이어는 결과마다 DamageInfo(Amount 10, Fire, 이름, Source 공통 몸체)를 한 번 전달한다.
6. 피해 뒤 기존 AttackPerformed 알림을 보내 부채꼴을 표시한다. 빗맞아도 공격 한 번이므로 간격을 소비한다. 기본 공격은 상태 효과 인터페이스를 호출하지 않는다. 받는 적이 방어 배율과 HP 감소를 처리한다.

재사용한 HitScan은 원본의 32콜라이더 버퍼 상한을 유지한다. 한 번에 이보다 많은 콜라이더가 검색되는 전투는 이후 공용 검색 담당과 버퍼 확장을 검토해야 한다. 다른 팀원의 코드를 이번에 임의 수정하지 않았다.

### Git 반영 상태

- PR #2는 이미 develop에 머지되어 있었고, origin을 fetch한 뒤 현재 feature/player-base-controls에 origin/develop을 병합했다(병합 커밋 a446990). PR #1·#2의 공통 파일과 경로가 모두 포함된다.
- Common의 새 경로는 Assets/_Aniway/Scripts/Common이며 내용과 GUID는 유지됐다. 개인 구현 파일의 Git 스테이징·커밋·푸시는 하지 않았다.

## 여우불 도약 착지 피해 연결 (2026-11-02)

- 원인: 이전 단계에서 FoxLeapSkill은 정상 착지 위치 기록과 Landed 알림만 보내고 TakeDamage를 호출하지 않았다. 이번 요청으로 직접 피해 연결 보류를 해제했다.
- 정상 착지 시 `HitScan.Circle(실제 착지 위치, 반경, Enemy 층, 대상 목록)`을 한 번 호출한다. 공통 검색이 부모 IDamageable 기준으로 중복을 제거하므로 콜라이더가 여러 개여도 대상당 한 번 맞는다.
- FoxLeap_Test 데이터의 Base Damage 10 × Damage Multiplier 2.5를 반올림해 피해 25를 계산한다. Element는 Fire, Attack Name은 여우불 도약, Source는 공통 플레이어 몸체다. 기본 공격 피해를 참조하지 않으므로 기본 공격 전용 강화가 스킬을 자동 강화하지 않는다.
- 피해·속성·공격 이름은 도약 시작 때 기록해 이번 사용 동안 유지한다. 실제 착지 위치와 시작 때 기록한 착지 반경으로 판정한다. 벽에 막히면 도달하지 못한 목표점에서 피해를 주지 않는다.
- MotionCompleted 정상 종료에서만 피해를 요청한다. 취소·비활성화·사망으로 MotionEnded만 발생한 경우는 피해가 없다. 착지 원이 남아 있는 동안 반복해서 때리지 않는다. 화상 등 상태 효과는 이번에 구현하지 않는다.
- PlayerBase의 FoxLeapSkill → Target Layers를 Enemy로 연결해 두었다. 다른 동물 스킬·공용 HitScan·공통 계약·HP/입력/대시/스킬 비용·재사용 대기는 바꾸지 않았다. 기존 큰 HP 글씨도 유지한다.
- Test_PlayerCombat 씬에서 좌클릭을 놓고 노란 표적 근처에 우클릭해 착지한다. 착지 원 안의 표적 HP가 100 → 75가 되는지 확인한다. 기본 공격을 먼저 맞혔다면 현재 HP에서 25 감소한다. 재사용 대기 6초와 포만감 비용 15는 유지한다.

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
| `Assets/_Aniway/Scripts/Characters/PlayerMeleeAttackData.cs` | 피해·속성·공격 이름·공격 간격·범위·표시 시간 데이터의 형식이다. |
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

공격의 `LastAttackPosition`은 시작 순간의 기록으로 남긴다. 이동을 따라오는 것은 표시물이다. 실제 적중 검사는 공격 시작 순간에 한 번만 한다. 표시가 따라온다고 지속 피해를 주는 것은 아니다.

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
5. 대시 중 Body 도형이 하늘색으로 표시된다. 종료·취소 후 원래 색으로 돌아온다. 정식 애니메이션은 아니다. 실제 피해 수신의 무적 판정은 아래 전투 연결 단계에서 확인했다.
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
- `PlayerHealth.TakeDamage`는 PlayerMovement.IsInvulnerable을 확인해 대시·도약 중 HP를 줄이지 않고 false를 돌려준다. 다른 무적 원인과의 결합은 이후 확장 대상이다.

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

정상 착지 시 반경 2의 Enemy 대상에게 직접 피해 25(기준 10 × 2.5)를 한 번 전달한다. 화상·포식 추가 속성은 아직 전달하지 않는다. 도약 중 실제 적 근접 공격·투사체 피해를 막는 것은 전투 연결 단계에서 확인했다. 스킬 전체나 SFR-014 전체가 완성된 상태는 아니다.

### 새 파일과 인스펙터 연결

스크립트는 기존 `Assets/_Aniway/Scripts/Characters/` 아래에 둔다.

| 파일 | 역할·연결 |
| --- | --- |
| PlayerSkillBehaviour.cs | 개별 스킬의 ID·비용·재사용 대기·시작 가능 검사·한 번 실행을 정의하는 추상 부모다. 직접 붙이지 않는다. |
| PlayerSkillController.cs | 우클릭 입력·행동 제한·포만감·스킬 ID별 재사용을 공통 처리한다. Skill Behaviour에 FoxLeapSkill을 연결한다. |
| FoxLeapData.cs | 여우불 도약의 기본 수치와 시험 연출 수치를 정의한다. |
| FoxLeapSkill.cs | 목표 위치를 최대 거리로 제한하고 공통 이동에 요청한다. Leap Data에 FoxLeap_Test를 연결한다. 정상 완료 때 실제 착지 위치에서 피해를 한 번 전달하고 착지를 알린다. |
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

- 공통 코드: `Assets/_Aniway/Scripts/Common/IDamageable.cs`, `DamageInfo.cs`, `Element.cs`. 모두 같은 `AniWay` namespace이고 asmdef 경계가 없어 플레이어 코드와 함께 컴파일된다. using으로 경로를 연결하거나 파일을 복제할 필요가 없다.
- 플레이어 코드는 기존 `Assets/_Aniway/Scripts/Characters/`, 수치는 `Assets/_Aniway/ScriptableObjects/Player/`, 프리팹·시험 씬도 기존 `_Aniway` 경로를 유지한다. 팀 기준 3절도 기존 구조를 우선하도록 정했다. 폴더 이동은 기능 연동에 필요하지 않다.
- EnemyProjectile은 공용 충돌 표에서 Player·Wall과만 닿는다. 따라서 몸체의 Layer를 Player로 맞춰야 한다. 태그만 Player여서는 이 조건을 만족하지 않는다.
- `IDamageable`은 피해를 받는 약속이고 `PlayerAttackBehaviour`는 동물별 공격을 실행하는 약속이다. 역할이 달라 둘 다 유지한다.
- 현재 몸체의 PlayerHealth가 IDamageable을 구현한다. 여우 근접 기본 공격은 Enemy 층을 검색해 피해 10을 요청한다. 여우 도약의 직접 피해는 아래 착지 피해 단계에서 추가했다. 상태 효과는 계속 보류한다.
- 이번 HP는 여우 한 마리의 실행 중 상태다. 이후 교대·작별 구현 시 공통 몸체의 피해 수신은 유지하고 동물별 HP 상태를 연결해야 한다. 상태 효과 수신은 아직 구현하지 않는다.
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
- Enemy 층이면서 부모에 IDamageable이 있는 대상은 부채꼴 안에서 공격당 한 번 피해를 받는다. Default 층·범위 밖·뒤쪽·죽은 대상은 제외된다.

자동 확인 결과와 직접 플레이 결과는 구분한다. 자동 검사는 `VALIDATION.md`를 참고한다. 사용자는 이동·조준의 정상 동작을 확인했다. 이번 좌클릭 유지 반복 동작의 직접 확인은 아직 남아 있다.

## GitHub Desktop으로 마무리하기

현재 작업 브랜치는 `feature/player-base-controls`다. 자동 스테이징·커밋·푸시는 하지 않았다.

1. Unity에서 개인 시험 씬을 저장하고 Console 오류가 없는지 확인한다.
2. GitHub Desktop에서 변경 목록에 플레이어 HP/공격·개인 시험 자료·프리팹·데이터·허용한 HitScan·해당 .meta·관련 문서만 있는지 확인한다.
3. 구현 원리를 설명할 수 있는 상태에서 해당 파일을 선택한다.
4. 커밋 메시지 예: `fix: 여우불 도약 정상 착지 피해 연결 (SFR-006)`
5. Commit 후 처음 올리는 브랜치는 Publish branch, 이후에는 Push origin을 사용한다.
6. 이 채팅에서 정한 협업 흐름대로 기능 브랜치에서 develop 대상으로 PR을 만든다. 팀 변경을 가져올 때는 develop을 갱신한 뒤 기능 브랜치에 병합한다. develop → main은 팀 통합 확인 후 진행한다. 이번 전투 연결 작업에서는 요청에 따라 develop을 병합했다. 구현 변경의 스테이징·커밋·푸시는 수행하지 않았다.

## 적과 실제 플레이어 연결 시험 씬 (2026-11-02)

- 씬: `Assets/_Aniway/Scenes/Test/Player/Test_EnemyPlayerLink.unity`.
- develop의 `Test_EnemyTypes` 씬을 Unity에서 복사하여, 시험 대역 `TestPlayer`를 빼고 `PlayerBase` 프리팹을 같은 시작점(-6, 1)에 놓았다. 프리팹 연결은 유지한다.
- 원래 적 시험 씬·적 프리팹·데이터·플레이어 프리팹을 수정하지 않았다. 생성 메뉴는 적 프리팹도 다시 저장하기 때문에, 이번에는 기존 씬 복사와 몸체 교체만 수행했다.
- 방은 안쪽 24×14m이며 적 3종, 벽·기둥, NavGrid, RoomCamera, 적 HP 바·피해 숫자·상태 표시를 그대로 쓴다. Player 태그 몸체는 하나이며 별도의 TestPlayerDummy는 없다.
- PlayerAim의 카메라를 이 씬의 Main Camera로 명시 연결했다. TestSceneCaption은 실제 플레이어 연결 상태로 표시한다.

Unity에서 씬을 열고 Play한 뒤 Game 창을 클릭한다. WASD 이동, 좌클릭 유지 기본 공격, 우클릭 1회 도약, Space 대시를 시험한다. F10은 시험용 방 전체 보기다. HP 0이면 현재 구현대로 조작이 멈추며, 다시 시험하려면 Play를 종료하고 다시 시작한다. R 되살리기는 제거한 시험 대역의 기능이므로 이 씬의 PlayerBase에는 없다.

다음 수동 확인: 실제 적 공격에 HP 감소, 대시·도약 무적, 기본 공격 10(껍질 중 2), 착지 직접 피해 25, 몸 접촉만으로 피해 없음, 처치 순간 몸 충돌 해제. 화상·음식·정화 입력·자동 교대는 이 씬 생성으로 추가되지 않는다. 기본 공격 수치는 여전히 시험값이며, 여우 최대 HP 100은 명세서 v1.2 SFR-016 초기값과 같다.


## 팀원 시험 화면 형식의 플레이어 HP·대시 표시 (2026-11-02)

- 기존 PlayerHealthDisplay 컴포넌트와 스크립트 GUID를 유지하고 표시 방식만 교체했다. 인스펙터 재연결은 필요 없다. 모든 PlayerBase 인스턴스에 같은 방식으로 적용된다.
- 적 담당의 TestPlayerDummy.OnGUI 형식과 Enemies/Dev/DebugGui를 재사용한다. 팀원 파일은 수정하지 않았고, 시험 대역을 실제 플레이어에 붙이지도 않았다.
- 왼쪽 위에는 초록색 HP 막대, 현재/최대 HP, 하늘색 대시 안내가 나온다. 실제 PlayerHealth와 PlayerDash.CooldownRemaining을 읽는다. 입력·피해·대시 계산을 복제하지 않는다.
- 대시 준비(Space) → 대시 중(무적) → 대시 X.X초 뒤 → 준비 순서다. 도약 무적 중에는 대시 준비/남은 시간 옆에 무적을 함께 표시한다. 쓰러지면 Play를 다시 시작하라고 안내한다. R 되살리기는 없는 기능이므로 표시하지 않는다.
- TestDisplay의 TestSceneCaption에서 '영어로'를 켜면 팀원 시험 표시와 함께 영어로 바뀐다. 크기와 그림자도 DebugGui의 1080p 기준 방식을 따른다. 정식 UI가 들어오면 이 시험용 표시를 대체한다.
- 사용자가 귀·주둥이 장식을 제거한 PlayerBase 외형은 그대로 보존했다.

직접 확인: Test_EnemyPlayerLink를 Play하고 Game 창을 클릭한다. HP 100 막대, Space 직후 대시 중(무적), 종료 후 줄어드는 쿨타임과 준비 복귀를 확인한다. 적에게 맞으면 막대와 숫자가 함께 줄어야 한다. HP 0 안내에 없는 R 되살리기가 표시되지 않아야 한다.


## 교대 공격 범위 표시 (2026-11-02)

- 모든 동물은 이미 공통 PlayerSwapAttack으로 기준 피해 8을 준다. 여우·큰길달리기새·코브라 모두 실제 EnemyHealth가 8 줄어드는 것을 재확인했다. 거북이 껍질 등 받는 쪽의 피해 감소 규칙은 그대로다.
- 추가 효과가 없어도 된다는 사용자 요청을 기존 상태 효과를 삭제하라는 지시로 단정하지 않았다. 기존 약한 상태 효과는 보존하고 새 효과는 추가하지 않았다. 다른 동물의 기본 공격·고유 스킬도 이번에는 추가하지 않았다.
- PlayerSwapAttack이 공격 시점의 실제 위치·반경·동물 색을 기록한 뒤 AttackPerformed를 보낸다. 빈 공격도 표시한다. PlayerSwapAttackPreview는 그 알림을 받아 여우 도약 착지 표시와 같은 형식의 원을 그린다.
- 원은 실제 공격 위치에 남는 월드 좌표 표시이며 플레이어가 움직여도 따라가지 않는다. 반경은 피해 판정과 같은 값을 사용하고, 48개 점으로 닫힌 원을 그린다. 표시 중에는 판정이나 피해를 다시 실행하지 않는다.
- PlayerSwap_Test의 Attack Preview Duration은 기존 여우 착지 표시와 같은 0.2초다. 표시 시간일 뿐 공격 지속시간이 아니다. 해당 값을 변경하면 코드 수정 없이 표시 시간을 바꿀 수 있다.
- PlayerBase의 새 PlayerSwapAttackPreview와 자식 SwapAttackPreview LineRenderer는 연결돼 있다. 기존 씬은 프리팹을 통해 반영되므로 다시 씬을 만들 필요가 없다.
- 직접 시험: Test_PlayerSwap을 Play하고 적이 몸체 반경 2m 안에 있을 때 2·3·1로 교대한다(교대 간격 2초). 들어온 동물 색의 원과 적 HP 감소를 확인한다. 자동 교대에도 같은 원이 표시되고, 같은 슬롯·불가능한 슬롯 요청에는 새 원이 생기지 않아야 한다.
