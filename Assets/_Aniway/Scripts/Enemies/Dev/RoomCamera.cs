using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    /// <summary>시험 씬 카메라. 평소에는 게임 카메라: "Player" 태그 오브젝트를 따라가되, 방 밖이 보이지 않게 자리를 제한한다.
    /// 대상을 태그로 찾으므로 시험 대역이 PlayerBase로 바뀌어도 그대로 따라간다.
    /// F10(Mac은 fn+F10): 방 전체가 한 화면에 보이는 크기로 바꿔 본다. 거리 지도를 보여 주는 시험 기능이고, 게임에는 확대·축소가 없다.</summary>
    [RequireComponent(typeof(Camera))]
    public class RoomCamera : MonoBehaviour
    {
        const float TargetSearchInterval = 0.5f;

        [Tooltip("방 가운데(월드 좌표)")]
        [SerializeField] Vector2 _roomCenter = Vector2.zero;
        [Tooltip("방 전체 크기(m, 둘레 벽 포함). 이 밖은 화면에 나오지 않는다")]
        [SerializeField] Vector2 _roomSize = new Vector2(26f, 16f);
        [Tooltip("게임 카메라의 정사영 크기 = 화면 세로의 절반(m). 5.625면 세로 11.25m, 16:9 화면에서 가로 20m")]
        [SerializeField] float _gameSize = 5.625f;

        Camera _camera;
        Transform _target;
        float _nextSearch;
        bool _showWholeRoom;   // 처음에는 게임 카메라

        void Awake() => _camera = GetComponent<Camera>();

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f10Key.wasPressedThisFrame) _showWholeRoom = !_showWholeRoom;
        }

        // 대상이 움직인 뒤(LateUpdate)에 카메라를 옮겨야 화면이 떨리지 않는다
        void LateUpdate()
        {
            if (_target == null && Time.time >= _nextSearch) FindTarget();
            if (_showWholeRoom) ShowWholeRoom();
            else FollowTarget();
        }

        // 대상이 없을 때만 0.5초마다 찾는다(플레이어가 카메라보다 늦게 생겨도 찾아낸다)
        void FindTarget()
        {
            _nextSearch = Time.time + TargetSearchInterval;
            var go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) _target = go.transform;
        }

        void FollowTarget()
        {
            _camera.orthographicSize = _gameSize;
            Vector2 wanted = _target != null ? (Vector2)_target.position : _roomCenter;
            float halfHeight = _gameSize;
            float halfWidth = halfHeight * _camera.aspect;
            MoveTo(new Vector2(
                ClampAxis(wanted.x, _roomCenter.x, _roomSize.x * 0.5f, halfWidth),
                ClampAxis(wanted.y, _roomCenter.y, _roomSize.y * 0.5f, halfHeight)));
        }

        // 방의 가로·세로가 모두 들어가는 크기 중 작은 쪽. 예: 26 × 16m, 16:9면 세로 16 ÷ 2 = 8
        void ShowWholeRoom()
        {
            _camera.orthographicSize = Mathf.Max(_roomSize.y * 0.5f, _roomSize.x * 0.5f / _camera.aspect);
            MoveTo(_roomCenter);
        }

        // 카메라 가운데가 갈 수 있는 범위 = 방 절반 − 화면 절반. 예: 가로 13 − 10 = 3이면 −3~3. 화면이 방보다 크면 방 가운데에 둔다
        static float ClampAxis(float wanted, float center, float roomHalf, float viewHalf)
        {
            float room = roomHalf - viewHalf;
            return room <= 0f ? center : Mathf.Clamp(wanted, center - room, center + room);
        }

        void MoveTo(Vector2 position) => transform.position = new Vector3(position.x, position.y, transform.position.z);
    }
}
