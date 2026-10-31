using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    /// <summary>개발자 키로 적을 시험한다. 씬의 빈 오브젝트에 붙이고 적 프리팹을 넣는다.
    /// F1: 마우스 자리에 적 생성 · F2: 모든 적 1초 마비(예고가 끊기는지 확인) · F3: 모든 적 삭제</summary>
    public class EnemyTestSpawner : MonoBehaviour
    {
        [SerializeField] EnemyBrain _enemyPrefab;
        [SerializeField] float _stunSeconds = 1f;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.f1Key.wasPressedThisFrame && _enemyPrefab != null)
            {
                Vector2 at = MouseWorld();
                Instantiate(_enemyPrefab, at, Quaternion.identity);
            }
            if (kb.f2Key.wasPressedThisFrame)
            {
                for (int i = 0; i < EnemyBrain.All.Count; i++) EnemyBrain.All[i].Stun(_stunSeconds);
            }
            if (kb.f3Key.wasPressedThisFrame)
            {
                for (int i = EnemyBrain.All.Count - 1; i >= 0; i--) Destroy(EnemyBrain.All[i].gameObject);
            }
        }

        static Vector2 MouseWorld()
        {
            var cam = Camera.main;
            var mouse = Mouse.current;
            if (cam == null || mouse == null) return Vector2.zero;
            Vector2 screen = mouse.position.ReadValue();
            return cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        }
    }
}
