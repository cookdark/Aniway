# 타이틀·동물 선택·설정 — 어떻게 돌아가나

> 범위: 타이틀 → 동물 선택 → 1스테이지 시작 방(SFR-001·033·039, INR-001·002, PER-004).
> 화면은 피그마가 정해지기 전의 **임시 상자와 글자**다. 그림·색·글꼴·위치는 프리팹·씬·데이터에서 바꾸고, 코드는 고치지 않는다.
> 결정과 이유는 `DECISIONS.md`, 다른 담당과 이어지는 곳은 `CONNECT.md`에 있다.

## 1. 한눈에

```
Title 씬
 ├ MenuServices (씬이 바뀌어도 남음)   SceneFader(화면 전환) · ClickSound(클릭 소리)
 ├ Canvas (1920×1080 기준)
 │  ├ TitleScreen          게임 시작 · 설정 · 업적(회색, '준비 중') · 게임 종료
 │  ├ AnimalSelectScreen   카드 6장 · '이번 판의 적' · 무작위 · 타이틀로 · 출발
 │  └ SettingsWindow       음량 3개 · 해상도 · 전체 화면 · 초기화 · 취소 · 확인
 └ EventSystem (Input System)
        │ 출발: RunSetup에 고른 순서와 안 고른 3종을 담는다
        ▼
MenuData의 First Scene (지금 Test_RunStart)
 └ 전투 방 RoomWaves: 안 고른 3종의 적이 나온다 (파티는 3단계에서 연결)
```

| 파일 (`Assets/_Aniway/Scripts/`) | 하는 일 |
|---|---|
| `Common/RunSetup.cs` | 이번 판의 선택 결과(고른 순서 3마리, 안 고른 3마리). 여러 담당이 같이 읽는 약속이라 Common에 둔다 |
| `UI/MenuData.cs` | 시간·기본값 한 곳: 어두워짐 0.25초, 첫 씬 이름, 해상도 3개, 기본 음량, 믹서, 클릭 소리 |
| `UI/SceneFader.cs` | 모든 전환: 어두워짐 → 바꾸기·불러오기 → 밝아짐. 처음 켜질 때 저장된 설정 적용 |
| `UI/ClickSound.cs` | 클릭 소리. 씬이 바뀌어도 안 끊긴다 |
| `UI/MenuButton.cs` | 버튼·카드 공통: 올리면 테두리, 누르면 소리, 누른 뒤 선택 표시 지우기 |
| `UI/HoverHint.cs` | 올린 동안만 짧은 안내('준비 중') |
| `UI/TitleScreen.cs` · `AnimalSelectScreen.cs` · `SettingsWindow.cs` | 화면 세 개 |
| `UI/AnimalCard.cs` | 카드 한 장(고를 카드 / 적 카드 두 가지로 씀) |
| `UI/PartySelection.cs` | 고르기 규칙만(엔진 없는 C#) |
| `UI/SettingsValues.cs` · `SettingsSession.cs` · `GameSettings.cs` | 설정 값 한 벌 · 창을 한 번 여는 동안의 규칙 · 저장과 적용 |
| `UI/AnimalCardData.cs` · `ElementPalette.cs` | 카드 글자(명세서 한 줄 효과·적 성향) · 속성 이름과 색 |
| `UI/PixelArtImage.cs` | 48px 그림을 정수배로 |
| `UI/Dev/RunSetupTestDisplay.cs` | 시험 씬에서 넘어온 값·지금 파티·전투 방의 적을 글자로 |
| `UI/Editor/*` | 메뉴 **AniWay → 타이틀 화면 만들기**, **AniWay → 출발 시험 씬 다시 만들기** |
| `Enemies/Data/EnemyRoster.cs` | 동물 → 적 프리팹 표 |

## 2. 원리

**화면 전환 — 하나의 길.** `SceneFader.Switch(바꾸기)`와 `SceneFader.Load(씬 이름)` 두 함수뿐이다.
- 둘 다 0.25초 동안 검은 판의 투명도를 0 → 1로 올리고, 어두울 때 화면을 바꾸거나 씬을 불러온 뒤, 0.25초 동안 1 → 0으로 내린다.
- 전환 중에는 검은 판이 클릭을 막고, 화면들은 `IsBusy`를 보고 키 입력도 무시한다.
- 씬을 넘기면 Console에 `[전환] Test_RunStart 불러오기 0.12초`, `[전환] … 전체 0.62초 (기준 1초)`를 남긴다. 1초를 넘으면 노란 경고다(PER-004).
- 시간은 `unscaledDeltaTime`이다. 나중에 일시정지(`timeScale` 0) 중에 타이틀로 가도 멈추지 않는다.

**씬이 바뀌어도 남는 오브젝트(싱글턴).** `MenuServices`는 `DontDestroyOnLoad`라 씬이 바뀌어도 남는다.
- 타이틀 씬을 다시 열면 새로 생긴 것은 이미 있는 것을 보고 스스로 지운다. 그래서 늘 하나다.
- 버튼은 이 오브젝트를 직접 가리키지 않고 `ClickSound.Play()`처럼 static 함수로 부른다. 씬이 다시 열려도 연결이 끊기지 않는다.
- static 칸은 `RuntimeInitializeOnLoadMethod(SubsystemRegistration)`에서 비운다(팀 기준 5장).

**설정 창 — 열 때 사진을 찍어 둔다.** `SettingsValues`는 구조체라 대입하면 복사된다.
- 창을 열 때 저장된 값을 `Opened`에 복사해 두고, 바꾸는 값은 `Editing`에만 쓰고 바로 화면·소리에 적용한다.
- 취소는 `Opened`를 다시 적용하고, 확인은 `Editing`을 PlayerPrefs(게임을 꺼도 남는 작은 저장소)에 쓴다. 초기화는 `Editing`만 기본값으로 바꾼다. 그래서 확인을 눌러야 저장된다.
- 음량은 0~1 막대를 데시벨로 바꿔 믹서에 넣는다: `20 × log10(값)`. 예: 0.5 → 약 −6dB, 0 → −80dB(안 들림). 귀는 소리 크기를 로그로 느끼므로 막대 가운데가 '절반쯤'으로 들린다.

**전체 화면과 16:9(INR-002).** 전체 화면은 테두리 없는 전체 화면(`FullScreenWindow`) + 고른 16:9 해상도다.
- Unity 문서상 이 모드는 화면 비율이 다르면 검은 띠를 붙여 늘어나지 않게 한다. 맥북(16:10) 확인은 빌드에서 한다. Editor의 Game 창은 해상도가 바뀌지 않으므로 16:9로 두고 시험한다.
- 같은 해상도·모드면 다시 부르지 않는다(화면이 한 번 깜빡이는 것을 막는다).

**동물 고르기 — 목록 하나.** `PartySelection`은 고른 동물 번호를 고른 순서대로 목록 하나에 담는다.
- 번호키 = 목록 자리 + 1이다. 빼면 뒤의 동물이 한 칸씩 당겨져 번호가 저절로 다시 매겨진다.
  - 예: 여우·코브라·거북이(1·2·3)에서 여우를 빼면 코브라 1·거북이 2.
- 3마리가 차면 더 넣지 않는다. 안 고른 동물은 '나머지'라서 고를 때마다 적 칸이 바로 바뀐다.
- 무작위는 0~5를 섞고(피셔–예이츠: 뒤에서부터 앞의 아무 칸과 바꾸기) 앞의 3개를 쓴다. 순서까지 무작위라 6 × 5 × 4 = 120가지가 고르게 나온다.

**선택 결과 넘기기(`RunSetup`).** 출발할 때 고른 순서의 동물 데이터 3개와 안 고른 3개를 static 칸에 담고 첫 씬을 불러온다.
- 받는 쪽은 `RunSetup.HasSelection`일 때만 읽는다. 시작 씬을 바로 플레이하면 비어 있어 지금처럼 Inspector 값으로 돈다.
- '다시 시작하기'를 위해 출발한 뒤에도 남겨 두고, 타이틀 화면이 켜질 때 지운다.

**전투 방의 적.** `RoomWaves`는 `Awake`에서 `RunSetup`이 있으면 `EnemyRoster`(동물 → 적 프리팹 표)로 `Foes`를 안 고른 3종의 적으로 바꾼다. 표에 없는 동물이 있으면 Console에 오류를 남기고 Inspector 값을 쓴다.

**카드 하나로 두 가지.** 고를 카드와 '이번 판의 적' 카드는 같은 `AnimalCard` 프리팹이다.
- 적 카드는 HP·스킬·습성 줄을 숨기고, 적 성향 줄을 보이고, 그림에 오염 색을 곱하고, 누를 수 없게 한다.
- 적 카드는 격자째 절반 크기로 줄여 둔다. 카드들은 격자(GridLayoutGroup)에 들어 있어서 꺼진 카드는 빠지고 나머지가 앞으로 당겨진다.

**마우스 올림과 고름을 헷갈리지 않게.** 올림은 얇은 노란 테두리(3px), 고름은 굵은 노란 테두리(8px) + 번호 표시다. 테두리는 가장자리 3px만 칠한 12px 그림을 9칸으로 잘라 늘린 것이라 크기가 바뀌어도 굵기가 그대로다.

**픽셀 그림 정수배.** `PixelArtImage`는 그림의 실제 화면 배율(캔버스 배율 × 카드를 줄인 배율)을 보고, 원본 48px의 정수배가 되도록 크기를 맞춘다.
- 예: 1080p 일반 카드 4배(192px), 900p 3배(144px), 720p 2배(96px). 그림은 Point 필터로 가져온다. 동물 그림이 아직 없어서 지금은 동물 데이터의 몸 색 상자다.

**글꼴 — 한 곳.** 모든 화면 글자가 TMP 글꼴 에셋 `UI/Fonts/UI_Main` 하나를 쓴다. Pretendard Regular를 동적 글꼴로 만들어 쓰는 글자만 그때그때 그린다(한글 11,172자를 미리 굽지 않는다).
- 글꼴을 바꾸려면 `UI_Main`을 고르고 Inspector → Generation Settings → **Source Font File**에 새 글꼴을 넣는다.
- 동적 글꼴은 플레이할 때 그린 글자가 에셋에 쌓여 Git 변경으로 보일 수 있다. 커밋 전에 `UI_Main` 우클릭 → **Clear Dynamic Data**로 비운다. 빌드할 때는 저절로 비운다(Clear Dynamic Data On Build 켬).

**클릭 뒤 선택 표시.** Unity 버튼은 누르면 '선택됨'으로 남아 색이 남는다. `MenuButton`이 누른 직후 선택을 지우고, 키보드 이동(Navigation)은 꺼 둔다(키보드·마우스만, INR-001).

## 3. Unity에서 준비하는 순서 (Mac, 처음 한 번)

**1) TextMeshPro 기본 파일 가져오기**
1. 위 메뉴 **Window → TextMeshPro → Import TMP Essential Resources**를 누른다.
2. 뜨는 창에서 **Import**를 누른다. `Assets/TextMesh Pro/` 폴더가 생긴다(커밋한다).

**2) AudioMixer 만들기**
1. Project 창에서 `Assets/_Aniway/Audio` 폴더를 클릭한다.
2. 오른쪽 빈 곳을 우클릭(트랙패드는 두 손가락 클릭) → **Create → Audio Mixer**. 메뉴에 없으면 **Create → Audio → Audio Mixer**다.
3. 이름을 `MainMixer`로 쓰고 return.
4. `MainMixer`를 더블클릭해 Audio Mixer 창을 연다.
5. 왼쪽 **Groups** 칸에서 `Master`를 클릭하고, Groups 제목 오른쪽의 **+**를 누른다. 이름을 `SFX`로 쓰고 return.
6. 다시 `Master`를 클릭하고 **+** → `BGM` → return. `SFX`·`BGM`이 `Master` 아래에 들여쓰기로 보이면 된다.
7. Groups에서 `Master`를 클릭 → 오른쪽 Inspector의 **Volume** 글자 위에서 우클릭 → **Expose 'Volume (of Master)' to script**.
8. `SFX`와 `BGM`도 7번처럼 한다.
9. Audio Mixer 창 오른쪽 위 **Exposed Parameters (3)**를 누른다. 목록의 이름(`MyExposedParam`…)을 더블클릭해 바꾼다.
   - `Volume (of Master)` → `MasterVolume`
   - `Volume (of SFX)` → `SfxVolume`
   - `Volume (of BGM)` → `BgmVolume`
10. **⌘S**(File → Save Project).

**3) 메뉴 누르기**
1. 위 메뉴 **AniWay → 타이틀 화면 만들기**를 누른다.
   - 만드는 것: 글꼴 에셋 `UI_Main`, 테두리 그림, 데이터(`ScriptableObjects/UI/` · `ScriptableObjects/Enemies/EnemyRoster`), 프리팹 4개(`Prefabs/UI/`), 씬 `Scenes/Title`·`Scenes/Test/UI/Test_RunStart`, Build Settings 맨 앞에 Title → Test_RunStart.
2. 다시 눌러도 이미 있는 파일은 덮어쓰지 않는다. 만든 뒤에는 그 씬·프리팹이 정식 파일이고, 고칠 때는 에디터에서 고친다.
3. 시험 씬만 처음 상태로 돌리려면 **AniWay → 출발 시험 씬 다시 만들기**를 누른다.
4. Game 창 위의 해상도 칸(Free Aspect)을 **16:9** 또는 1920×1080으로 둔다.

## 4. 시험 순서 (▶ 플레이 뒤 Game 창 클릭)
> 11/6 Unity 확인함(전환 0.51초): 1~5번. 6번(맥 빌드)은 아직이다.

1. **타이틀:**
   - 버튼에 올리면 노란 테두리가 생기고, 누르면 클릭 소리가 나고, 누른 뒤 색이 남지 않는다.
   - 업적은 회색이고, 올리면 '준비 중'만 보인다.
2. **설정:**
   - 막대를 움직이면 소리 크기가 바로 바뀐다(소리는 클릭음으로 들어 본다).
   - 취소하면 되돌아가고, 확인 뒤 플레이를 멈췄다 다시 켜도 값이 남는다. 초기화는 확인을 눌러야 저장된다.
3. **동물 선택:**
   - 누른 순서가 번호 1·2·3이다. 고른 카드를 다시 누르면 빠지고 번호가 당겨진다. 3마리 뒤에는 더 안 들어간다.
   - 올린 카드(얇은 테두리)와 고른 카드(굵은 테두리 + 번호)가 구분된다.
   - '이번 판의 적'이 바로 바뀐다. 무작위가 된다. Enter는 3마리일 때만 출발하고, Esc·타이틀로는 타이틀로 간다.
4. **출발:**
   - `Test_RunStart` 왼쪽 위에 선택 결과, '파티 연결 전: 여우·큰길달리기새·코브라', 전투 방의 적(안 고른 3종)이 보인다.
   - 오른쪽 방에 들어가면 그 3종이 나온다. Console의 `[전환] … 전체`가 1초 안이다.
5. **바로 플레이:** `Test_RunStart`를 바로 플레이하면 '선택 결과: 없음', 적은 거북이·코뿔소·오리너구리(Inspector)다.
6. **(나중에) 맥 빌드:**
   - 1280×720·1600×900·1920×1080과 전체 화면 켜기·끄기에서 글자가 잘리거나 겹치지 않는다.
   - 맥북 전체 화면에서 검은 띠로 16:9가 유지된다.

## 5. 교수님께 설명하는 말
- "화면 전환은 **한 함수**로만 합니다. 0.25초 어두워짐 → 바꾸기·불러오기 → 0.25초 밝아짐이고, 불러온 시간을 재서 1초 기준(PER-004)을 확인합니다."
- "설정 창은 열 때 값을 **복사해 두는 방식**입니다. 구조체라 대입이 곧 복사여서, 취소는 복사본을 다시 적용하고 확인만 저장합니다."
- "동물 고르기는 **목록 하나**로 번호를 정합니다. 목록 자리가 곧 번호키라서 하나를 빼면 번호가 저절로 다시 매겨집니다. 무작위는 피셔–예이츠 섞기로 순서까지 고르게 뽑습니다."
- "선택 결과는 **static 약속(RunSetup)** 하나로 다음 씬에 넘깁니다. 비어 있으면 받는 쪽이 원래 Inspector 값으로 돌아서, 시작 씬을 따로 시험할 수 있습니다."
- "디자인을 나중에 입히도록 그림·색·글꼴·위치는 **프리팹과 데이터**에 두고, 코드에는 동작만 둡니다."
