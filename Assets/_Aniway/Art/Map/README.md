# AniWay 맵 에셋 위치

현재 작업본의 맵은 [Stage01_Lab.unity](../../Scenes/Stage01_Lab.unity)에 함께 들어 있습니다.

## 사막

Hierarchy에서 사막 방의 **Desert_Environment**를 펼치면 모래 바닥, 바닥색, 벽색, 사암 벽을 그린 네 개의 Tilemap이 있습니다. 각 Tilemap은 자기 방 오브젝트 아래에 저장되므로 방을 숨기면 바닥과 벽도 함께 숨겨집니다. 편집할 때는 [Desert_CurrentRooms_48px_Palette.prefab](Desert/Tilemaps/CurrentRooms48/Desert_CurrentRooms_48px_Palette.prefab)을 Tile Palette에서 사용합니다. 원본 이미지와 소품 파일 위치는 아래와 같습니다.

| Inspector 필드 | 용도 | 파일 |
| --- | --- | --- |
| Floor Source | 모래 바닥 | [Desert_SandFloor48_Source.png](Desert/Desert_Environment/Floor/Desert_SandFloor48_Source.png) |
| Source | 벽과 절벽 | [Desert_Tiles48_Source.png](Desert/Desert_Environment/Walls/Desert_Tiles48_Source.png) |
| Props | 선인장, 바위, 유적 등 | [Desert_Environment.png](Desert/Desert_Environment/Props/Desert_Environment.png) |

- 출입문은 [Desert_Doors.png](Desert/Doors/Desert_Doors.png)입니다.
- 협곡 전체 그림은 [Desert_Canyon_Concept.png](Desert/Desert_Canyon_Concept/Background/Desert_Canyon_Concept.png)입니다. 별도 협곡 프리팹의 배경입니다.
- 편집용 48px 타일 세트는 `Desert/Tilemaps/Authored48` 및 `Desert/Tilemaps/Pit48`에 있습니다.

## 늪지대

- 현재 적용된 맵은 [Swamp_Editable_Tilemaps.prefab](Swamp/Tilemaps/Craftpix48/Swamp_Editable_Tilemaps.prefab)입니다. 이끼 바닥, 물, 해안선의 편집용 타일과 팔레트도 `Swamp/Tilemaps/Craftpix48`에서 찾을 수 있습니다.
- 문 스프라이트는 `Swamp/Doors`, 정화 기둥은 `Swamp/BossProps`에 있습니다.
- 별도 배경과 재사용 원본은 `Swamp/Swamp_ConnectedStage`, `Swamp/Swamp_ForestRoom`, `Swamp/Swamp_Environment`에 있습니다.

## 연구소

- `Stage01Lab/Rooms` 아래에 시작 방, 전투 1·2, 연구원 보스방, 다음 스테이지 입구의 `Floor`와 `Walls`가 있습니다.
- 공용 문은 `Stage01Lab/Doors`, 콘솔·기둥·엄폐물은 `Stage01Lab/Props`에 있습니다.
- 두 개 이상 맵에서 살펴볼 수 있는 공용 타일과 원본은 `Shared`에 있습니다.

늪과 사막의 배치용 프리팹은 `Assets/_Aniway/Prefabs/Map/<맵 이름>`에서 `Background`, `Floor`, `Walls`, `Doors`, `Props`로 찾을 수 있습니다.
