# 애니웨이 팀 개발 기준 (초안 — 팀 합의용)

> 팀원 4명과 각자 쓰는 AI가 **같은 기준**으로 개발하기 위한 문서다.
> 저장소의 `docs/TEAM_STANDARDS.md`에 두고, AI에게 작업을 맡길 때 이 파일을 먼저 읽게 한다.
>
> 표시
> - **[명세서]** 요구사항 명세서 v1.3(11/4)에 있는 것. 바꾸려면 회의 → 명세서 개정.
> - **[제안]** 이 문서에서 처음 제안하는 것. 팀이 합의하면 **[합의]**로 고친다.
> - **[질문]** 담당자가 답해서 채워야 하는 것.
>
> **10/31 현황:** 플레이어 담당이 5.3(플레이어 구조)을 제안해 반영했고, 나머지는 이대로 진행하기로 했다. 같은 날 명세서 검토로 '넉백은 바람 상태 효과'(SFR-008)에 맞춰 5.1·5.4를 고쳤고, 저장소에 이미 있던 `Assets/_Aniway` 구조에 맞춰 3장의 폴더를 고쳤다. 기능 PR은 `develop`으로 보낸다. 회의에서 팀 전체가 확인하면 [제안]을 [합의]로 바꾼다.

---

## 1. 기준 문서와 우선순위
1. **요구사항 명세서 v1.3** — 기능·수치의 기준이자 검증·채점 기준. [명세서]
2. **팀 회의록** — 명세서에 아직 반영되지 않은 결정.
3. **이 문서** — 개발하는 방법의 기준.

- 명세서에 '미정'인 값은 **지어내지 않는다.** 구현에 꼭 필요하면 임시값을 쓰고, PR 설명에 적고, 회의 안건으로 올린다.
- 명세서와 다르게 만들고 싶으면 먼저 회의에서 정하고 명세서를 고친다. 코드가 명세서를 앞서가지 않는다.

## 2. 개발 환경
- **Unity 6.3 LTS — 6000.3.27f1** (CON-001). Unity Hub에서 이 버전으로만 연다. 다른 버전으로 열면 파일 수백 개가 저절로 바뀐다. [명세서]
- C#, Git으로 버전 관리 (CON-001). [명세서]
- 입력 장치는 키보드·마우스만, 게임패드 없음 (INR-001). [명세서]
- 화면 16:9, 기본 1920×1080, 1280×720·1600×900 지원, 전체 화면 (INR-002). Windows PC 빌드. [명세서]
- 입력은 **Input System 패키지**로만 읽는다. 레거시 `Input.GetKey`·`Input.mousePosition`은 쓰지 않는다. 프로젝트가 Input System 전용으로 설정되어 있으면 레거시 입력은 실행 중 오류가 난다. [제안]

## 3. 폴더와 담당 [저장소 구조를 따름 — 10/31]
저장소에 이미 있던 구조(`Assets/_Aniway/`)를 따른다. 팀의 파일은 모두 `_Aniway` 안에 둔다.

```
Assets/
  _Aniway/                      팀 프로젝트 폴더 (저장소에 이미 있던 구조)
    Scripts/                    (팀원이 만든 폴더 — 각 폴더의 쓰임은 만든 팀원의 설명을 따른다)
      Characters/  플레이어 동물: 이동·기본 공격·대시·교대·스킬·습성
      Combat/      전투
      Core/        게임 전체의 기본
      Enemies/     잡몹 (보스를 여기 둘지는 팀이 정한다)
      Map/         맵·방
      UI/          HUD·창
      Common/      팀 공용 약속 (IDamageable·DamageInfo·Element) — 10/31 더함. 바꿀 때 팀에 먼저 말한다
    ScriptableObjects/<영역>/   수치 에셋 (ScriptableObject) — 예: ScriptableObjects/Enemies/
    Prefabs/<영역>/
    Scenes/                     공용 씬 (담당 1명)
    Scenes/Test/<영역>/         개인 시험 씬 — 예: Scenes/Test/Enemies/
    Art/  Animation/  Audio/  UI/
docs/
  TEAM_STANDARDS.md   이 문서
  <영역>/             영역별 문서 (HOW_IT_WORKS.md · DECISIONS.md)
```
- 영역 폴더 이름은 `Scripts` 안의 이름(복수형: `Characters`·`Enemies`)에 맞춘다. 영역 폴더는 필요할 때 만든다. 빈 폴더는 Git에 올라가지 않으므로, 폴더는 그 안의 파일과 같이 커밋한다.
- 남의 폴더 파일을 고쳐야 하면 먼저 말하고, 커밋 메시지에 이유를 쓴다.
- 영역별 담당자 이름은 팀이 채운다.

## 4. 코드 규칙 [제안]
- 모든 스크립트는 `namespace AniWay { ... }` 안에 둔다. 다른 사람 코드를 쓰는 파일은 맨 위에 `using AniWay;`.
- 파일 하나에 클래스 하나, **파일 이름 = 클래스 이름** (MonoBehaviour·ScriptableObject는 Unity가 이걸 요구한다).
- 이름 짓기
  | 무엇 | 방식 | 예 |
  |---|---|---|
  | 클래스·함수·public 속성 | PascalCase | `EnemyBrain`, `TakeDamage()`, `IsAlive` |
  | MonoBehaviour의 인스펙터 칸 | `[SerializeField]` + `_camelCase` | `[SerializeField] float _moveSpeed;` |
  | 데이터 에셋(ScriptableObject)의 수치 칸 | public 필드 PascalCase | `public int MaxHp = 60;` |
  | 지역 변수·매개변수 | camelCase | `aimDir`, `targetLayers` |
  | 상수 | PascalCase | `const float TargetSearchInterval = 0.5f;` |
- **수치는 데이터 에셋(ScriptableObject)에 둔다.** 코드에 숫자를 흩어 두지 않는다. 밸런스 수치는 코드 수정 없이 바꿀 수 있어야 한다 (QUR-002). [명세서]
- 주석은 쉬운 한국어로 '무엇을·왜'. 요구사항 번호와 개발 이력은 커밋 메시지와 PR에 쓴다.
- 파일은 300줄 안쪽, 함수는 짧게. partial 클래스로 쪼개지 않는다.
- Unity 주의
  - UnityEngine.Object(컴포넌트·GameObject)에 `?.`·`??`를 쓰지 않는다. 파괴된 오브젝트를 못 걸러 낸다. `if (x != null)`로 쓴다.
  - Rigidbody2D 속도는 Unity 6 이름 `linearVelocity`를 쓴다(옛 이름 `velocity`는 경고가 난다).
  - static 필드는 되도록 쓰지 않는다. 쓰면 `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`에서 비운다.
  - 오브젝트를 자주 만들고 지우는 것(투사체·피해 숫자·이펙트)은 오브젝트 풀을 쓴다.

## 5. 공통 약속 — 서로의 코드가 만나는 곳
### 5.1 피해 주고받기 [제안 — 적 코드가 이미 이 방식을 쓴다]
`_Aniway/Scripts/Common/`에 둔다.
```csharp
public interface IDamageable
{
    bool TakeDamage(DamageInfo info);   // 실제로 맞았으면 true, 무적 등으로 안 맞았으면 false
    bool IsAlive { get; }
    Vector2 Position { get; }
}

public struct DamageInfo
{
    public int Amount;          // 피해량
    public Element Element;     // 속성
    public string AttackName;   // 어떤 공격이었나 (로그·쓰러짐 원인 기록)
    public GameObject Source;   // 누가 때렸나
}

public enum Element { None, Fire, Water, Earth, Wind, Electric, Poison }
```
- 피해를 받는 모든 것(플레이어 동물·잡몹·보스·오염 기둥)은 `IDamageable`을 구현한다.
- 때리는 쪽은 상대의 클래스를 몰라도 된다: 범위 안의 콜라이더 → `GetComponentInParent<IDamageable>()` → `TakeDamage(info)`.
- 무적(대시·교대 0.3초·자동 교대 1초·축복 1.5초)인 동안 `TakeDamage`는 HP를 줄이지 않고 `false`를 돌려준다.
- **기본 공격은 속성 피해만 주고 상태 효과를 자동으로 걸지 않는다.** 상태 효과는 스킬·습성·교대 공격만 건다 (SFR-008). `DamageInfo.Element`는 속성 표시용이다. [명세서]
- 같은 공격이 같은 대상에게 피해를 두 번 주지 않는다(공격 한 번에 대상마다 한 번). [합의]
- **피해와 상태 효과는 따로 전달한다.** 상태 효과(화상·젖음·속박·넉백·마비·중독)는 5.4의 약속으로 요청한다. [합의]
- **넉백도 상태 효과다** — 바람 속성의 상태 효과(SFR-008)다. 맞을 때마다 밀리는 '일반 넉백'은 없다. 그래서 `DamageInfo`에 밀어내는 칸이 없다. [명세서]

### 5.2 태그와 층 [제안]
| 이름 | 종류 | 붙이는 곳 |
|---|---|---|
| `Player` | 태그 | 지금 조작 중인 동물 오브젝트 하나 |
| `Player` | 층 | 플레이어 동물의 몸 |
| `Enemy` | 층 | 잡몹·보스의 몸 |
| `PlayerAttack` | 층 | 플레이어 투사체 (거북이·오리너구리·코브라 기본 공격 등) |
| `EnemyProjectile` | 층 | 적 투사체 |
| `Wall` | 층 | 벽·장애물 |

Physics 2D 충돌 표(Project Settings → Physics 2D → Layer Collision Matrix)
- 몸끼리(`Player`↔`Enemy`, `Enemy`↔`Enemy`)는 밀어낸다. 통과하지 않는다.
- 몸이 닿기만 해서는 피해가 없다. [제안 — 팀 확인]
- `PlayerAttack`은 `Enemy`·`Wall`과만, `EnemyProjectile`은 `Player`·`Wall`과만 닿는다.
- 공격 범위 검사(Overlap)는 충돌 표와 상관없이 LayerMask로 대상 층만 고른다.
- 층·태그·충돌 표는 프로젝트 설정(공용 파일)이다. **한 사람이 정해서 설정하고** 나머지는 develop을 받아 와서 맞춘다.

### 5.3 플레이어 구조 [합의 — 플레이어 담당 제안, 10/31]
- **교대 구조:** 공통 플레이어 몸체 하나를 유지하고, 교대할 때 동물의 외형·능력을 바꾼다. HP·포만감 등 현재 상태는 동물별로 따로 보관한다. 적과 카메라는 같은 플레이어 오브젝트를 계속 추적한다.
  - 그래서 `Player` 태그·층과 `IDamageable`은 이 몸체 하나에 붙는다. 적은 교대와 상관없이 같은 오브젝트를 쫓는다.
- **공격 판정:** 근접 공격은 공격 순간 거리·각도로 범위를 검사하고, 원거리 공격은 투사체 충돌로 판정한다. 피해는 공통 `IDamageable.TakeDamage()`로 전달하며, 같은 공격의 중복 피해를 막는다. 적 공격도 같은 방식이다.
- **교대 공격·상태 효과:** 피해와 상태 효과를 따로 전달한다. 플레이어가 효과를 요청하면, 받는 적·보스가 면역·중첩·경직 전환을 처리한다. 공격 속성만으로 상태 효과를 자동 부여하지 않는다. 약속 모양은 5.4.

### 5.4 상태 효과 주고받기 [제안 — 5.3 합의를 코드 모양으로 옮긴 것, 플레이어 담당 확인 필요]
`_Aniway/Scripts/Common/`에 둔다.
```csharp
// 상태 효과 종류 (SFR-008 표의 순서: 불·물·땅·바람·전기·독)
public enum StatusEffect { Burn, Wet, Root, Knockback, Paralyze, Poison }

public struct StatusRequest
{
    public StatusEffect Effect;
    public bool Weak;                   // 약한 상태 효과: 지속·거리 절반, 중독 1중첩 (교대 공격)
    public int PoisonStacks;            // 중독일 때 쌓을 중첩 수 (0이면 1)
    public float DurationOverride;      // 0이면 SFR-008 기본 시간. 감지 파동의 마비 0.5초처럼 따로 정한 시간
    public Vector2 Direction;           // 넉백 방향 (길이 1). 넉백이 아니면 비워 둔다
    public GameObject Source;           // 누가 걸었나
}

public interface IStatusReceiver
{
    // 면역·중첩·시간 갱신·보스 경직 게이지 전환은 받는 쪽이 정한다. 실제로 걸렸으면 true
    bool ApplyStatus(StatusRequest request);
}
```
- 거는 쪽: 스킬·습성·교대 공격·포식 추가 효과가 대상의 `IStatusReceiver`를 찾아 `ApplyStatus`를 부른다. 피해는 따로 `TakeDamage`로.
- 받는 쪽(적·보스): SFR-008 표대로 처리한다 — 면역(보스는 자기 속성), 중첩(중독 최대 5), 시간 갱신, 보스는 속박·마비·넉백을 경직 게이지로(30·40·20).
- 중독·화상 같은 지속 피해는 받는 쪽이 스스로 HP에서 뺀다. 그래서 '거북이 적의 껍질은 직접 타격만 줄이고 중독은 그대로'(적 설계안) 같은 규칙도 받는 쪽 안에서 끝난다.
- **적이 밀리는 것은 바람 상태 효과를 받을 때뿐이다.** 예: 큰길달리기새의 칼바람 걸음(약한 넉백), 큰길달리기새가 들어오는 교대 공격(약한 바람 효과), 큰길달리기새가 쓰는 포식 스킬의 추가 효과.
- 시연까지는 적이 플레이어에게 상태 효과를 걸지 않는다 — **적 공격은 피해만 준다**(적 설계안 Q1). 그래서 플레이어는 지금 `IStatusReceiver`를 구현하지 않아도 된다.

## 6. 입력
- 키: WASD 이동 · 좌클릭 기본 공격 · 1/2/3 교대 · Q 다음 스킬 · E 이전 스킬 · 우클릭 선택 스킬 · R 정화(누른 채 유지) · F 음식 · Space 대시 · ESC 일시정지. [11/6 사용자 변경 — SFR-004의 Q/E·R 배치는 명세서 개정 필요]
- 게임 조작 입력은 플레이어 담당이 **한 곳(입력 스크립트)**에서 정의하고, 다른 사람은 그 결과를 쓴다. [제안]
- 개발자용 키는 **개발자 모드(TER-002)가 켜졌을 때만** 동작하게 한다. 키가 겹치지 않게 아래 표에 먼저 적고 쓴다. [제안]

| 키 | 기능 | 담당 |
|---|---|---|
| (미정) | 개발자 모드 켜기·끄기 | Dev |
| F1 | 마우스 자리에 적 생성 (⇧+F1 = 만들지 않고 다음 종류로) | 적 (지금은 시험 씬 전용) |
| F2 | 모든 적 마비 1초 | 적 (지금은 시험 씬 전용) |
| F3 | 모든 적 삭제 | 적 (지금은 시험 씬 전용) |
| F4 | 모든 적에게 피해 10 | 적 |
| F5 | 약해진 적 모두 정화 | 적 (지금은 시험 씬 전용) |
| F6 | 적에게 걸 상태 효과 고르기(화상→젖음→속박→넉백→마비→중독) | 적 (지금은 시험 씬 전용) |
| F7 | 고른 상태 효과를 모든 적에게 (⇧+F7 = 약한 효과) | 적 (지금은 시험 씬 전용) |
| F8 | 적 머리 위 상태 글자 켜기·끄기 | 적 (시험 씬 전용) |
| F9 | 길찾기 거리 지도(BFS) 켜기·끄기 | 적 (시험 씬 전용) |
| F10 | 방 전체 보기 ↔ 게임 카메라 바꾸기 | 적 (시험 씬 전용) |
| F11~ | 비어 있음 — 필요한 담당이 적고 쓴다 | |

## 7. 이름 — 스크립트·에셋·폴더 [제안]
- 파일·폴더 이름은 **영어**로 짓는다. 한글 파일 이름은 Mac과 Windows 사이에서 Git이 같은 파일을 다르게 볼 수 있다. 화면에 보이는 글자(이름·설명)는 한국어.
- 예: `Enemy_Rhino.asset`, `Attack_RhinoCharge.asset`, `Animal_Fox.asset`, `Test_Enemy.unity`
- ScriptableObject 만들기 메뉴는 `Create → AniWay → 영역 → 이름`으로 맞춘다.

## 8. 씬과 프리팹 [제안]
- 공용 씬은 담당 1명만 고친다. 씬·프리팹 파일은 두 사람이 동시에 고치면 합치기가 거의 불가능하다.
- 각자 `_Aniway/Scenes/Test/<영역>/`에 시험 씬을 만든다.
- 프리팹은 자기 영역 폴더에 둔다. 남의 프리팹은 말하고 고친다.

## 9. Git
- 브랜치: `feature/<영역>-<기능>` (예: `feature/player-dash`). **main에 직접 커밋하지 않는다.** [제안]
- PR → 다른 팀원 1명이 확인 → 머지. [제안]
- **기능 PR은 `develop`으로 보낸다**(base: develop). develop의 새 작업은 내 브랜치로 받아 와서(GitHub Desktop: Branch → Merge into current branch… → develop) 맞춘다. [합의 — 10/31]
- 커밋 메시지: 한국어 한 줄로 '무엇을·왜' + 관련 요구사항 번호. 예: `플레이어: 대시 재사용 대기 3초 (SFR-004)`. [제안]
- `.meta` 파일은 반드시 같이 커밋한다. `Library/`·`Temp/`는 커밋하지 않는다(Unity용 `.gitignore`). [제안]
- 하루 한 번 이상 develop을 내 브랜치로 받아 온다(**Merge into current branch… → develop**). [제안]
- 커밋 전: 씬 저장(Ctrl+S), 콘솔 빨간 오류 0, 바꾼 기억이 없는 파일이 Changes에 없는지 확인. [제안]
- PR 설명에 쓸 것: 무엇을 만들었나 · Unity에서 무엇을 확인했나 · 임시값과 미정 사항. [제안]

## 10. AI 사용 기준
- AI에게 작업을 맡길 때 **처음에 이 문서와 명세서 v1.3의 관련 요구사항을 읽게 한다.** [제안]
- **만들기 전에** 방법 2~3개를 장단점과 함께 설명하게 하고, **사람이 고른다.** 고른 것과 이유를 `docs/<영역>/DECISIONS.md`에 적는다. [제안]
- AI가 만든 코드는 **내가 설명할 수 있을 때만** 커밋한다. 교수님 기준: 어떤 조건에서, 어떤 알고리즘으로, 어떻게 돌아가는지 설명할 수 있어야 하고, 개발을 주도한 한 명만이 아니라 모두가 알아야 한다.
- 명세서의 '미정' 값과 규칙을 AI가 지어내지 않게 한다. 모르면 묻게 한다. [제안]
- AI가 명세서와 다른 동작을 제안하면 구현하지 말고 회의 안건으로 올린다. [제안]
- 생성형 AI를 쓴 사실은 **레퍼런스 문서**에 적는다: 무엇에, 어떤 도구를 썼나 (CON-002). [명세서]
- 저장소에는 AI 도구 전용 파일과 AI 서명을 남기지 않는다(예: `CLAUDE.md`, `.claude/`, 커밋의 `Co-Authored-By` 줄). AI 사용 기록은 레퍼런스 문서 한 곳에 모은다. [제안]

### AI에게 줄 첫 메시지 예시
```
나는 애니웨이(AniWay) 팀의 [이름]이고 [담당 영역]을 맡았다.
docs/TEAM_STANDARDS.md(팀 개발 기준)와 요구사항 명세서 v1.3의 [관련 요구사항 번호]를 먼저 읽어라.
이 기준과 명세서를 지키고, '미정'인 값은 지어내지 말고 나에게 물어라.
기능을 만들기 전에 방법 2~3개를 장단점과 함께 쉬운 말로 설명하고 추천을 말해라. 내가 고른 뒤에 만든다.
만든 뒤에는 원리, 함수가 불리는 순서, 수치가 있는 곳, Unity에서 확인하는 순서를 설명해라.
나는 Unity에서 직접 확인하고, 커밋은 내가 한다.
```

## 11. 문서 [제안]
- 문서는 **영역별 폴더**(`docs/player/`, `docs/enemy/` …)에 나눠 둔다. 같은 파일을 두 사람이 동시에 고치면 충돌이 나기 쉽다.
- `docs/<영역>/HOW_IT_WORKS.md` — 기능마다 '어떻게 동작하나'를 쉬운 말로 몇 줄. 발표와 교수님 질문 대비용.
- `docs/<영역>/DECISIONS.md` — 결정 기록: 무엇을 정했나 · 선택지 · 고른 것 · 이유 · 날짜.
- 레퍼런스 문서 — 외부 에셋·라이브러리·생성형 AI 사용 기록 (CON-002). [명세서]
- 요구사항 검증 기록 — 12주차 중간점검 전, 15주차 데모 전에 명세서 부록 B에 채운다 (TER-003). [명세서]

## 12. 지금 바로 맞출 것 (체크리스트)
- [ ] 모두 Unity 6000.3.27f1로 저장소를 열 수 있다.
- [x] 폴더 구조: 저장소의 `_Aniway` 구조를 따른다. (10/31)
- [ ] `namespace AniWay`를 합의했다.
- [ ] `_Aniway/Scripts/Common/`에 약속 파일 3개(`IDamageable`·`DamageInfo`·`Element`)를 올렸다.
- [ ] 태그·층 이름과 충돌 표를 합의하고, 한 사람이 프로젝트 설정에 반영했다.
- [x] 플레이어 담당이 5.3(플레이어 구조)을 정했다. (10/31)
- [ ] 플레이어 담당이 5.4(상태 효과 약속 모양)를 확인했다.
- [ ] 개발자 모드 켜는 키를 정했다.
- [ ] 이 문서의 [제안]을 회의에서 확인하고 [합의]로 바꿨다.
