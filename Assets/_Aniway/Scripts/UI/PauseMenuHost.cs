using UnityEngine;

namespace AniWay
{
    /// <summary>PlayerBase에 붙어서, 씬이 시작될 때 일시정지 창(프리팹 — 게임 오버 창도 들어 있다)을 하나 만들고 플레이어를 넘긴다.
    /// 프리팹에 붙어 있어서 PlayerBase를 쓰는 모든 씬(Stage01_Lab 등)에 저절로 들어간다 → 씬은 고치지 않는다. 버프 창과 같은 방식이다.</summary>
    [DisallowMultipleComponent]
    public sealed class PauseMenuHost : MonoBehaviour
    {
        [Tooltip("일시정지 창 프리팹(자기 캔버스가 있다)")]
        [SerializeField] private PauseMenu _menuPrefab;

        /// <summary>만든 일시정지 창(판 시간이 '열려 있나'를 묻는다). 만들기 전이나 프리팹이 비어 있으면 null.</summary>
        public PauseMenu Menu { get; private set; }

        private void Start()
        {
            if (_menuPrefab == null)
            {
                Debug.LogWarning("PauseMenuHost: 일시정지 창 프리팹이 비어 있어 ESC 일시정지를 쓸 수 없습니다.", this);
                return;
            }
            PauseMenu menu = Instantiate(_menuPrefab);
            Menu = menu;
            menu.Connect(gameObject);
            var gameOver = menu.GetComponent<GameOverWindow>();
            if (gameOver != null) gameOver.Connect(gameObject);
        }
    }
}
