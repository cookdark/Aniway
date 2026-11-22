using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    // 머리 위치는 오른쪽을 보는 각 프레임의 왼쪽 위에서 잰 픽셀입니다.
    // 배열은 시트의 배치 순서가 아닌 스프라이트 이름 끝의 프레임 번호 순입니다.
    internal static class PlayerCrownAnchors
    {
        private static readonly Dictionary<string, Vector2Int[]> Frames = new()
        {
            ["Roadrunner_Idle"] = new Vector2Int[] { new(32, 1), new(32, 0), new(32, 0), new(32, 1), new(32, 1), new(32, 2), new(32, 2), new(32, 1) },
            ["Roadrunner_Walk"] = new Vector2Int[] { new(32, 1), new(30, 3), new(32, 1), new(33, 1), new(33, 1), new(33, 3), new(32, 1), new(32, 0) },
            ["Roadrunner_Attack"] = new Vector2Int[] { new(36, 7), new(35, 5), new(34, 3), new(31, 0), new(31, 0), new(32, 0) },
            ["Roadrunner_MoveAttack"] = new Vector2Int[] { new(32, 1), new(31, 1), new(35, 3), new(34, 1), new(33, 1), new(33, 2), new(32, 1), new(33, 0) },
            ["Roadrunner_Dash"] = new Vector2Int[] { new(33, 7), new(36, 6), new(37, 6), new(35, 4), new(33, 2), new(32, 1) },
            ["Roadrunner_AttackFinisher"] = new Vector2Int[] { new(38, 11), new(38, 9), new(36, 5), new(34, 3), new(32, 1), new(32, 1) },
            ["RoadrunnerFinisher_MoveAttack"] = new Vector2Int[] { new(32, 1), new(31, 1), new(36, 5), new(36, 3), new(33, 2), new(33, 2), new(32, 1), new(32, 0) },

            ["Fox_Idle"] = new Vector2Int[] { new(34, 3), new(34, 3), new(33, 3), new(33, 2), new(33, 2), new(33, 2), new(33, 2), new(34, 3) },
            ["Fox_Walk"] = new Vector2Int[] { new(38, 16), new(38, 16), new(38, 16), new(38, 16), new(38, 17), new(38, 16), new(38, 17), new(38, 16) },
            ["Fox_Attack"] = new Vector2Int[] { new(34, 2), new(33, 2), new(38, 2), new(38, 2), new(35, 2), new(34, 2) },
            ["Fox_MoveAttack"] = new Vector2Int[] { new(38, 16), new(38, 16), new(40, 17), new(40, 17), new(39, 17), new(38, 16), new(38, 16), new(38, 16) },
            ["Fox_Dash"] = new Vector2Int[] { new(34, 2), new(38, 19), new(38, 18), new(38, 19), new(37, 19), new(34, 2) },

            ["Cobra_Idle"] = new Vector2Int[] { new(34, 3), new(34, 2), new(33, 2), new(33, 2), new(33, 2), new(34, 3), new(34, 3), new(34, 3) },
            ["Cobra_Walk"] = new Vector2Int[] { new(34, 4), new(34, 4), new(35, 5), new(36, 6), new(36, 5), new(37, 5), new(38, 6), new(37, 5), new(35, 4), new(35, 5), new(34, 4), new(34, 4) },
            ["Cobra_Attack"] = new Vector2Int[] { new(38, 4), new(36, 3), new(37, 3), new(36, 3), new(35, 3), new(34, 3) },
            ["Cobra_MoveAttack"] = new Vector2Int[] { new(34, 4), new(34, 4), new(32, 3), new(38, 6), new(32, 3), new(36, 5), new(39, 6), new(37, 5), new(35, 4), new(35, 5), new(34, 4), new(34, 4) },
            ["Cobra_Dash"] = new Vector2Int[] { new(33, 9), new(39, 13), new(40, 18), new(40, 16), new(37, 10), new(34, 3) },

            ["Turtle_Idle"] = new Vector2Int[] { new(37, 12), new(37, 12), new(37, 11), new(37, 11), new(37, 11), new(37, 11), new(37, 12), new(37, 12) },
            ["Turtle_Walk"] = new Vector2Int[] { new(38, 16), new(38, 16), new(38, 15), new(38, 17), new(39, 16), new(38, 16), new(38, 16), new(38, 16) },
            ["Turtle_Attack"] = new Vector2Int[] { new(37, 12), new(33, 9), new(34, 10), new(37, 11), new(38, 10), new(37, 11) },
            ["Turtle_MoveAttack"] = new Vector2Int[] { new(38, 16), new(38, 16), new(34, 13), new(36, 16), new(38, 17), new(38, 16), new(38, 16), new(38, 16) },
            ["Turtle_Dash"] = new Vector2Int[] { new(38, 15), new(39, 20), new(40, 21), new(39, 20), new(38, 16), new(37, 11) },

            ["Platypus_Idle"] = new Vector2Int[] { new(34, 21), new(34, 20), new(34, 20), new(34, 20), new(34, 21), new(34, 22), new(34, 22), new(34, 21) },
            ["Platypus_Walk"] = new Vector2Int[] { new(33, 28), new(34, 27), new(33, 28), new(34, 28), new(35, 29), new(34, 29), new(34, 28), new(34, 27) },
            ["Platypus_Attack"] = new Vector2Int[] { new(34, 21), new(30, 20), new(32, 20), new(35, 23), new(34, 23), new(34, 22) },
            ["Platypus_MoveAttack"] = new Vector2Int[] { new(34, 28), new(35, 27), new(32, 26), new(34, 27), new(34, 29), new(34, 29), new(34, 27), new(34, 28) },
            ["Platypus_Dash"] = new Vector2Int[] { new(33, 25), new(36, 28), new(36, 29), new(37, 31), new(36, 28), new(34, 21) },

            ["Rhino_Idle"] = new Vector2Int[] { new(33, 9), new(33, 8), new(33, 8), new(33, 8), new(33, 9), new(33, 10), new(33, 10), new(33, 9) },
            ["Rhino_Walk"] = new Vector2Int[] { new(33, 17), new(34, 18), new(34, 18), new(34, 18), new(34, 18), new(34, 18), new(34, 18), new(34, 18) },
            ["Rhino_Attack"] = new Vector2Int[] { new(33, 9), new(33, 11), new(31, 5), new(30, 7), new(32, 7), new(32, 8) },
            ["Rhino_MoveAttack"] = new Vector2Int[] { new(33, 17), new(34, 20), new(32, 20), new(32, 16), new(33, 18), new(34, 17), new(34, 17), new(34, 17) },
            ["Rhino_Dash"] = new Vector2Int[] { new(35, 13), new(35, 22), new(35, 22), new(36, 21), new(35, 19), new(33, 9) },
        };

        internal static bool TryGetPosition(Sprite sprite, out Vector2 position)
        {
            position = default;
            if (sprite == null) return false;
            string name = sprite.name;
            int split = name.LastIndexOf('_');
            if (split < 0 || !int.TryParse(name.Substring(split + 1), out int frame) ||
                !Frames.TryGetValue(name.Substring(0, split), out var poses) ||
                frame < 0 || frame >= poses.Length) return false;

            Vector2Int head = poses[frame];
            Vector2 pixelPosition = new Vector2(head.x, sprite.rect.height - head.y);
            position = (pixelPosition - sprite.pivot) / sprite.pixelsPerUnit;
            return true;
        }

        // 동물 원본 스프라이트의 48px/m를 기준으로 잡은 기본 왕관의 실제 너비입니다.
        internal static float WorldWidth(string animalId) => (animalId switch
        {
            "Roadrunner" => 15f,
            "Fox" => 19f,
            "Cobra" => 18f,
            "Turtle" => 17f,
            "Platypus" => 16f,
            "Rhino" => 19f,
            _ => 0f,
        }) / 48f;
    }
}
