# 레퍼런스

## 플레이어 기본 조작 1단계 (2026-10-31)

- 생성형 AI: OpenAI Codex. 사용자와 함께 구조를 정리하고 입력·이동·조준 C# 스크립트, 전용 입력 에셋, 개인 시험 씬·프리팹과 설명 문서를 작성했다. Unity 6000.3.27f1에서 검증용 복사본을 이용해 컴파일·자동 조작 확인을 진행했다. 사용자의 직접 플레이와 이해 확인은 별도다.
- Unity Input System 1.20.1 Pointer: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/api/UnityEngine.InputSystem.Pointer.html
- Unity 6.3 Rigidbody2D.linearVelocity: https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Rigidbody2D-linearVelocity.html
- 프로젝트의 기존 Unity 2D SampleScene을 읽어 개인 시험 씬의 기본 카메라·조명을 구성했다. 원래 씬은 변경하지 않았다.
- 여우 임시 표시와 조준 표시는 단색 사각형을 조합한 시험 도형이다. 외부 그림·애니메이션은 사용하지 않았다.
