# AniWay — 어떻게든, 집으로

![AniWay 타이틀 배경](Assets/_Aniway/UI/Sprites/Start/title_bg.png)

실험실에 갇혀 있던 동물들이 함께 탈출해 집으로 돌아가는 **탑다운 액션 로그라이크**입니다.
SW설계기초 4조 팀 프로젝트 · Unity 6.3 LTS

## 게임 소개

- **동물 6종 중 3마리**를 골라 출발합니다. 고르지 않은 동물은 '실험체'가 되어 적으로 나옵니다.
- **3스테이지:** 실험실(보스: 연구원) → 늪(보스: 오염된 악어) → 사막(보스: 오염된 전갈)
- **한 스테이지의 진행:** 시작방 → 전투방 2개 → 보스방 → 버프 선택 → 작별 선택(1·2스테이지만)
- **교대:** 숫자키로 동물을 바꿔 가며 싸웁니다. 동물마다 공격 방식·스킬·속성이 다릅니다.
- **작별:** 1·2스테이지가 끝날 때마다 동료 한 마리와 작별합니다. 파티는 3 → 2 → 1마리로 줄어듭니다.
  - **포식** — 떠난 동물의 스킬을 얻습니다. 지금 조작하는 동물의 속성이 더해집니다.
  - **귀향** — 남은 동물 모두가 떠난 동물의 습성을 받고, 축복(쓰러짐 1회 방지)을 얻습니다.
- **처치 또는 정화:** 적은 쓰러뜨리거나 정화할 수 있습니다. 보스는 HP가 35% 아래로 내려가면 기둥 3개가 생기고, 기둥을 모두 정화하면 기절한 보스를 정화할 수 있습니다. 처치하든 정화하든 보상은 같고, 엔딩과 오염 구역만 달라집니다.
- **엔딩 3종:** 보스를 정화할 때마다 '정화의 씨앗'을 1개 얻고, 개수에 따라 엔딩이 갈립니다.
  - 0개: 새로 지은 집 · 1~2개: 함께 사는 집 · 3개: 되찾은 집
- **2스테이지부터:** 오염 구역(이동속도·공격력 저하)과 엘리트 적(HP 2.5배, 강화된 스킬)이 나옵니다.

| 동물 | 속성 | 특징 |
|---|---|---|
| 거북이 | 물 | 보호막을 두르고 안정적으로 싸우는 원거리 몰이사냥 |
| 여우 | 불 | 공격과 회피가 고루 좋은 만능형 |
| 오리너구리 | 전기 | 적의 공격 예고를 공격 기회로 바꾸는 카운터형 |
| 코뿔소 | 땅 | 넓은 범위에 강한 공격 |
| 큰길달리기새 | 바람 | 빠른 회피와 연타, 하이리스크 하이리턴 |
| 코브라 | 독 | 먼 거리에서 한 대상을 쉬지 않고 공격 |

## 실행 방법

1. Unity Hub에서 **Unity 6000.3.27f1 (6.3 LTS)** 를 설치합니다.
2. 저장소를 받습니다. `git clone https://github.com/cookdark/Aniway.git` 또는 **Code → Download ZIP**
3. Unity Hub → **Add → Add project from disk** → 받은 폴더를 엽니다. 처음 열 때는 가져오기에 몇 분 걸립니다.
4. `Assets/_Aniway/Scenes/Title.unity`를 열고 ▶(Play)를 누릅니다.

**빌드:** File → Build Profiles에서 `Title`이 씬 목록 맨 위(0번)인지 확인하고 빌드합니다. 개발자 모드를 쓰려면 **Development Build**를 켭니다.

## 조작

| 키 | 동작 |
|---|---|
| W A S D | 이동 |
| 마우스 | 조준 |
| 좌클릭 (누르고 있으면 연속) | 기본 공격 |
| 우클릭 | 스킬 |
| Q / E | 스킬 순환 / 이전 스킬 |
| 왼쪽 Shift | 대시 |
| 1 · 2 · 3 | 동물 교대 |
| Space (누르고 있기) | 정화 |
| F | 음식 먹기 |
| Tab | 정보 보기 |
| U | 도움말(현장 도감) |
| Esc | 일시정지 메뉴 |
| Enter | 메뉴 확인 |

키는 **설정 → 조작키**에서 바꿀 수 있습니다.

### 개발자 모드 (F11)

에디터와 개발 빌드(Development Build)에서만 열립니다. 시연·시험용으로 2·3스테이지 바로 가기(전투 생략), HP·포만감 회복, 대시·스킬 재사용 대기 초기화, 시험 무적, 스테이지 다시 시작, 잡몹·보스 약화, 기둥 정화를 할 수 있습니다.

## 저장소 구조

```text
Assets/_Aniway/
├─ Scenes/             Title(타이틀·동물 선택) · Stage01_Lab(실험실·늪·사막) · Test/(시험용 씬)
│  └─ ScriptableObjects/   플레이어·적·버프·소리·UI 데이터
├─ Scripts/            Characters(플레이어·동물) · Enemies(잡몹·보스) · Buffs · Map · UI · Cutscene · Sound · Common
├─ Prefabs/            프리팹
├─ Art/ · Animation/   캐릭터·맵 그림, 애니메이션
├─ UI/                 UI 그림(Sprites) · 폰트(Fonts)
├─ Audio/              효과음·배경음
├─ Video/              오프닝·엔딩 컷씬
└─ Resources/ · ScriptableObjects/   셰이더·이펙트 재료, 컷씬 데이터
docs/                  파트별 설명 문서
```

## 문서

| 문서 | 내용 |
|---|---|
| [docs/TEAM_STANDARDS.md](docs/TEAM_STANDARDS.md) | 팀 개발 기준 — 폴더·코드 규칙, Git, AI 사용 기준 |
| [docs/player](docs/player) | 플레이어 — 동물별 공격·스킬, 교대, 포식·귀향 |
| [docs/enemy](docs/enemy) | 적 — 잡몹 상태 흐름, 거리 지도(BFS), 보스, 밸런스 |
| [docs/buffs](docs/buffs) | 스테이지 버프 |
| [docs/ui](docs/ui) | 타이틀·동물 선택·설정·HUD·작별 창 |
| [docs/map](docs/map) | 스테이지 연결, 개발자 모드 |
| [docs/REFERENCES.md](docs/REFERENCES.md) | 작업별 참고 자료 기록 |

## 개발 환경

- Unity 6000.3.27f1 (6.3 LTS), C#
- URP 2D Renderer, Input System 1.20.1, uGUI + TextMeshPro, 2D Sprite, 2D Tilemap
- 브랜치: `main` 최종본 · `develop` 개발 · 기능 브랜치를 Pull Request로 `develop`에 합침

## 출처

| 분류 | 사용한 것 | 쓴 곳 |
|---|---|---|
| 엔진 | Unity 6.3 LTS (6000.3.27f1), C# | 게임 전체 |
| Unity 패키지 | Input System, URP(2D Renderer), uGUI + TextMeshPro, 2D Sprite, 2D Tilemap | 조작·키 재설정, 2D 화면·조명, UI·글자, 스프라이트 자르기, 실험실·늪·사막 타일맵 |
| 생성형 AI (그림) | Google Vids · Gemini · ChatGPT 이미지 생성 | 캐릭터·보스 원본, 이펙트, 실험실·늪·사막 맵, 정화 기둥, 오프닝·엔딩 컷씬(영상·소리) |
| 생성형 AI (코드) | Codex, Claude Code | 플레이어 쪽 코드(Codex), 적·보스 보조 |
| 디자인 도구 | Figma, 클립 스튜디오 | UI 112장(Figma), 캐릭터 움직임 일부(클립 스튜디오) |
| 외부 에셋 | Craftpix 무료 타일 ([Craftpix 라이선스](https://craftpix.net/file-licenses/)) | 늪 맵 바닥·물 타일 |
| 사운드 | 자체 제작(이전 시험판의 합성 코드로 만든 음원 파일) | 인게임 효과음 58개, 배경음 6곡 |
| 폰트 | [Pretendard](https://github.com/orioncactus/pretendard) v1.3.9 (SIL OFL 1.1), [Inter](https://github.com/rsms/inter) (SIL OFL 1.1), [빛의계승자체](https://www.sandollcloud.com/free-font/274/Sandoll-HeirofLight) (펀플로·산돌, 무료 폰트) | UI·자막(Pretendard), 작별창·결과창(Inter), 작별창 제목(빛의계승자체) |
| 직접 구현 | 교대, 거리 지도(BFS), 잡몹·보스 상태 흐름, 규칙과 연출 분리 | 게임 전체 |

## 팀

SW설계기초 4조
