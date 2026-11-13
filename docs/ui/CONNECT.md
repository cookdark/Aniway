# 타이틀·동물 선택 — 다른 담당과 연결

> 원리는 `HOW_IT_WORKS.md`, 결정은 `DECISIONS.md`.

## 1. 선택 결과 `RunSetup` (모든 담당)
`Assets/_Aniway/Scripts/Common/RunSetup.cs` — 공용 약속이라 바꿀 때는 팀에 먼저 말한다.

| 값 | 뜻 |
|---|---|
| `RunSetup.HasSelection` | 동물 선택을 거쳐 왔는가. false면 씬을 바로 플레이한 것이라 Inspector 값을 쓴다 |
| `RunSetup.Party` | 고른 순서의 `PlayerAnimalData` 3개. 0번이 번호키 1이다(SFR-001) |
| `RunSetup.Foes` | 안 고른 3개. 이번 판의 적 버전이 된다(SFR-019) |
| `RunSetup.Clear()` | 타이틀 화면이 켜질 때 부른다. 출발한 뒤에는 '다시 시작하기'를 위해 남아 있다 |

## 2. 플레이어 담당
- **파티 연결(11/6):** `PlayerBase`에 여섯 동물의 능력이 모두 붙고, `PlayerPartyController`에 칸 목록 6칸(`_animalLibrary`)이 생겼다. 선택이 있으면 그 순서로 3칸을 고른다. 고친 플레이어 담당 파일:
  - `PlayerPartyController.cs`: 칸 목록, `UseRunParty`, 교대할 때 몸의 모든 공격 중 지금 것만 켜기
  - `PlayerAttackPreview.cs`: 근접 공격 전부의 알림을 듣기
  - `PlayerMeleeAttack.cs`: 한 몸에 둘 붙을 수 있게 `[DisallowMultipleComponent]` 삭제
  - `PlayerBase.prefab`: 메뉴로 복사. `PlayerRemainingBasics_Test`는 그대로
- `Scripts/UI` 폴더를 화면 코드에 써도 되는지 알려 주세요(빈 폴더를 만든 사람이 플레이어 담당).
- 2차 키 바꾸기: 바꾼 키를 `PlayerInputReader`의 실행 중 복사본에 넣는 곳이 필요하다.
- **조작키 목록에 키 이름을 보일 때(설정 창 2차):** 바인딩 경로를 장치 없이 읽는다 — `InputControlPath.ToHumanReadableString(binding.effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice)`. Input System에 정해 둔 키 이름(R·Space·Left Shift)이 나온다. `GetBindingDisplayString()`은 쓰지 않는다: 지금 키보드 배열의 글자를 돌려줘서 맥 입력기가 한글이면 R이 'ㄱ'으로 나온다(11/7 보스 안내에서 겪음). `effectivePath`라 바꾼 키(덮어쓰기)도 그대로 반영된다. 예시 코드는 `Enemies/Boss/BossFxData.cs`의 `PurifyKeyName()`.
- 동물 선택 카드의 이름·속성·HP는 `PlayerAnimalData`(`Animal_*_Test`)에서 읽는다. 에셋 이름이 바뀌면 `ScriptableObjects/UI/Cards/Card_*`의 Animal 칸만 다시 넣으면 된다.

## 3. 시스템 담당
- **정식 1스테이지 시작 방:** 씬이 생기면 `ScriptableObjects/UI/MenuData`의 **First Scene**에 씬 이름을 넣고, Build Settings에 넣는다.
- **ESC 일시정지(11/8 만듦):** `PlayerBase` 프리팹의 `PauseMenuHost`가 씬이 시작될 때 `Prefabs/UI/PauseMenu`를 만든다 → 씬에 놓을 것은 없다.
  - 플레이어 담당 파일은 고치지 않았다. 읽기만 하는 값: `PlayerPartyController.IsGameOver`, `PlayerFarewellController.IsSelecting`, `PlayerBuffs.IsChoosing`. 입력 잠금은 `PlayerInputReader.SetGameplayBlocked`.
  - 시간을 멈추는(`Time.timeScale = 0`) 새 창을 만들면, `DebugGui`로 그리는 머리 위 막대·피해 숫자·안내 글자가 저절로 숨는다. `GUI.Label` 등을 직접 쓰는 표시는 맨 앞에 `if (DebugGui.Hidden) return;`을 넣는다.
  - 씬을 넘길 때는 `SceneFader`가 시간을 1로 되돌린다(멈춘 채로 다음 씬이 시작되지 않게).
- **게임 오버 창(11/8 만듦):** `PlayerPartyController.GameOver` 알림을 듣고 1초 뒤 '게임 오버' 창(다시하기·타이틀로)을 띄운다. 플레이어 담당 파일은 고치지 않았다.
  - 부탁: `PlayerPartyDisplay`의 '전원 전투 불능 - Play를 다시 시작' 문구는 이제 창에 다시하기가 있으니 '전원 전투 불능'처럼 바꿔 주면 좋겠다(창이 뜨면 숨기는 하지만, 뜨기 전 1초 동안 보인다).
- **타이틀로 / 다시 시작하기:**
  - 타이틀로: `SceneFader.Load("Title")`. 타이틀이 켜지면 선택이 지워진다.
  - 다시 시작하기: `RunSetup`을 지우지 말고 `SceneFader.Load(첫 씬)`. 같은 파티·같은 적으로 다시 시작한다. 일시정지의 '다시하기'가 이렇게 한다(`MenuData`의 First Scene·Title Scene).
- **화면 전환:** 방·스테이지 전환도 `SceneFader.Load`를 쓰면 같은 어두워짐과 1초 측정(PER-004)이 붙는다.
- **보스전 뒤 음식을 주울 시간**은 적 쪽 `docs/enemy/CONNECT.md` 8장과 같이 정한다.

## 4. 디자인 담당
- 그림·색·글꼴·자리는 모두 프리팹·씬·데이터에 있다. 코드를 고치지 않아도 된다.

| 바꿀 것 | 곳 |
|---|---|
| 버튼 모양(모든 버튼이 같이 바뀜) | `Prefabs/UI/MenuButton` |
| 카드 모양(고를 카드·적 카드가 같이 바뀜) | `Prefabs/UI/AnimalCard` |
| 설정 창 | `Prefabs/UI/SettingsWindow` |
| 화면 배치 | `Scenes/Title` |
| 속성 이름·색, 오염 색 | `ScriptableObjects/UI/ElementPalette` |
| 카드 그림·글자 | `ScriptableObjects/UI/Cards/Card_*` |

- 동물 그림(48px)을 넣을 때: Texture Type Sprite, Filter Mode **Point**, Compression **None**, Pixels Per Unit **48**. 카드 데이터의 Portrait 칸에 넣는다.
- 글꼴: `UI/Fonts/UI_Main`의 Source Font File만 바꾸면 모든 글자가 바뀐다. 새 글꼴의 라이선스 파일도 같이 넣는다.

## 5. 모두
- **Build Settings 순서가 바뀐다:** Title → Test_RunStart → (원래 씬). 게임은 Title에서 시작한다.
- **소리:** 앞으로 만드는 AudioSource의 Output을 `Audio/MainMixer`의 **SFX** 또는 **BGM** 그룹으로 정해야 설정 창의 음량이 먹는다.
- **TextMeshPro:** 새로 만드는 TMP 글자는 기본 글꼴이 `UI_Main`(한글 됨)이다.
- **`UI/Fonts/UI_Main.asset`은 플레이하면 바뀐다**(쓴 글자를 그때그때 그려 넣는다). 글꼴을 바꾼 게 아니면 커밋하지 말고 되돌린다(GitHub Desktop에서 우클릭 → Discard Changes).
- **TMP 기본 파일(`Assets/TextMesh Pro/`)은 이 PR(`feature/title-select`)에 들어간다.** 다른 브랜치에서 따로 가져오지(Import) 않는다. 따로 가져오면 같은 파일이 GUID만 달라 합칠 때 충돌한다.

## 6. 작별 창 새 디자인 (11/9) — 플레이어 담당 확인 부탁
작별 창을 피그마 시안대로 새 프리팹(`Prefabs/UI/FarewellPanel`)으로 만들었다. 동작은 플레이어 담당의 `StageFarewellPanel` 그대로이고, HUD 파일(`StageHud*`)은 고치지 않았다.
- **`StageFarewellPanel.cs`에서 고친 줄(PR에서 확인 부탁):**
  - 칸 모양 목록 `_slotViews`(`FarewellSlotView[]`)를 더했다. 연결돼 있으면 `_cards`(HUD 칸) 대신 이것으로 그린다. 비어 있으면 예전처럼 `_cards`를 쓴다 → 예전 씬 창도 그대로 돈다.
  - 동물 → 카드 데이터 찾기를 `CardOf()` 함수로 뺐다(칸과 미리보기가 같이 씀).
  - `_skillPreview`·`_traitPreview`가 비어 있어도 되게 했다(새 창은 이 글자 대신 카드의 아이콘과 이름을 보여 준다).
  - 방식 버튼에 `FarewellMethodView`가 붙어 있으면 그 부품이 고른 테·아이콘과 이름을 표시하고, 없으면 예전 색 바꾸기.
- **씬:** 메뉴 **AniWay → 작별 창 새 디자인으로 바꿔 끼우기 (Stage01_Lab)**가 `StageFarewellCanvas`를 새 프리팹으로 바꾸고 `_party`·`_farewell`을 옮겨 넣는다. 씬 변경은 따로 커밋한다.
- **카드 데이터:** `AnimalCardData`에 `SkillIcon`·`TraitIcon`(그림) 칸을 더했다. 메뉴가 `UI/Sprites/Game/Farewell/Icons/`의 그림으로 채운다.

## 7. 전투 HUD 새 디자인 (11/9) — 모두, 특히 플레이어 담당
플레이어 담당이 밸런싱 중이라 HUD는 UI 담당(나)이 넘겨받아 시안대로 다시 만들었다. HUD 파일 `StageHudParty`·`StageHudProgress`·`StageHudCombat`은 새 디자인에 맞게 다시 썼고, 게임 상태는 **읽기만** 한다(플레이어·적 코드는 고치지 않았다). 원리는 `HOW_IT_WORKS.md` 10장, 결정은 `DECISIONS.md` H1~H17.
- **HUD가 읽는 값(이름을 바꾸면 HUD도 같이 고쳐야 한다):**
  - `PlayerPartyController`: `GetState`·`CurrentSlotIndex`·`CurrentState`·`SurvivingCount`·`ManualCooldownRemaining`(교대 대기)·`IsSkillLocked`(교대 직후 제한)·`IsGameOver`
  - `PlayerSkillController`: `SelectedSkill`·`SelectedIndex`·`SkillCount`·`GetSkillAt`·`CooldownRemaining`·`GetCooldownRemaining`·`IsConsumedSkill`
  - `PlayerDash.CooldownRemaining`, `PlayerSatiety.CanSpend`, `PlayerStatCalculator.CalculateSkillSatietyCost`, `PlayerFoodPouch`, `PlayerBlessings`, `PlayerBuffs.Owned`(버프 아이콘), `PlayerFarewellController.History`(귀향 습성 칸), 습성 부품들(여우불·움츠리기·탄력 공격·강화타)
  - 재사용 대기 원은 전체 대기 시간을 따로 읽지 않는다(남은 시간이 늘어난 순간을 시작으로 본다) → 플레이어 코드에 값을 더할 필요 없다.
- **스킬 그림:** 스킬 → 동물은 `SkillId`가 동물의 `AnimalId`로 시작하는 것으로 찾는다(`FoxFireLeap` → `Fox`). 새 스킬을 만들면 이 규칙을 지켜 주세요.
- **키 배지(SHIFT·F·Q·마우스):** 입력 설정 에셋 `PlayerControls`의 바인딩 경로(`effectivePath`)를 읽는다. 다음 주 조작키 변경 때 바꾼 키를 `PlayerInputReader`의 실행 중 복사본뿐 아니라 이 에셋의 바인딩 덮어쓰기(override)로도 넣어야 배지가 바뀐다(보스 '[정화 키] 정화' 안내도 같은 에셋을 읽는다).
- **키 글자(11/9, 플레이어 담당 파일을 꼭 필요한 줄만 고침):** 팀 키 변경(정화 Space·대시 왼쪽 Shift)에 맞춰, 화면 안내의 키 이름을 글자로 박지 않고 입력 설정에서 읽게 했다. 키를 또 바꿔도 안내가 따라간다.
  - `PlayerInputReader.KeyName("Player/Dash")` 함수를 더함(→ 'Shift'). 짧은 이름 규칙은 HUD 배지와 같다(`HudKeyLabel.ShortName`, 'Left Shift' → 'Shift').
  - 이 함수를 쓰게 고친 글자: `PlayerPurificationDisplay`('정화 (Space 유지)'), `PlayerHealthDisplay`('대시 준비(Shift)'), `RemainingSkillTestDisplay`('… / Shift 취소'), `PlayerFarewellTestDisplay`('Shift로 대시하세요'). 각 파일은 `_input` 칸 하나와 그 글자 줄만 바뀌었다.
- **`DebugGui.Covered`(공용):** 시간은 흐르는데 화면을 덮는 판을 만들면 이 값을 켜 두는 동안 머리 위 막대·피해 숫자·안내 글자(IMGUI)가 숨는다. 지금은 Tab 요약이 쓴다. 시간을 멈추는 창은 지금처럼 저절로 숨는다.
- **`StageHudPartySlot`:** 새 HUD는 쓰지 않지만 작별 창의 예전 방식 코드(`StageFarewellPanel`의 `_cards`)가 쓰므로 남겨 두었다. `StageHudParty.SkillName`·`ElementName`도 그대로다.
- **개발자 모드(`StageDeveloperPanel`):** `StageHudParty`를 찾아 글꼴만 가져오므로 그대로 돈다.
- **알림(고치지 않음):** Play 중에 스크립트가 다시 컴파일되면 `PlayerInputReader.cs:53`·`PlayerAttackPreview.cs:42`(OnEnable)·`:95`(OnDisable)에서 NullReferenceException이 한 번 난다. 다시 불러올 때 `Awake`는 안 불리고 `OnEnable`만 다시 불려서다. 막으려면 `OnEnable`에서 `Awake` 값이 비었는지 확인하면 된다(플레이어 담당 판단).
- **씬:** 메뉴 **AniWay → HUD 새 디자인으로 바꿔 끼우기 (Stage01_Lab)**가 `StageHudCanvas`를 `Prefabs/UI/StageHud`로 바꾸고 플레이어·방 흐름·보스 방·카메라 연결을 옮겨 넣는다. 씬 변경은 따로 커밋한다.
- **디자인 담당:** 그림은 `UI/Sprites/Game/Hud/`(둥근 스킬 그림은 `Hud/Skills/`), 그림 목록은 `ScriptableObjects/UI/HudSkin`. 속성별 스킬 테두리 6종과 정화 게이지 그림이 오면 HudSkin에 칸을 더해 넣는다. 메뉴 **AniWay → HUD 디자인 입히기**가 프리팹을 다시 만든다(둥근 스킬 그림은 그려진 부분만 잘라 정사각형으로 맞춘다).
