using UnityEngine;

namespace AniWay
{
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ConnectedSwampBackground : MonoBehaviour
    {
        [SerializeField] private float[] _sourceX;
        [SerializeField] private float[] _worldX;
        [SerializeField] private float[] _sourceFloorTop;
        [SerializeField] private float[] _sourceFloorBottom;
        [SerializeField] private float[] _floorHalfHeight;
        [SerializeField] private float _sourcePassageTop;
        [SerializeField] private float _sourcePassageBottom;
        [SerializeField] private float _worldHalfHeight = 18.5f;
        [SerializeField] private float[] _sourceTop;
        [SerializeField] private float[] _sourceBottom;
        [SerializeField] private float _outerPadding = 3f;

        private Mesh _mesh;
        private bool _dirty;

        private void OnEnable() => Rebuild();
        private void OnValidate() => _dirty = true;
        private void Update()
        {
            if (_dirty) Rebuild();
        }

        private void Rebuild()
        {
            _dirty = false;
            if (!HasValidGrid())
            {
                Debug.LogError("Connected swamp background has an invalid alignment grid.", this);
                ReleaseMesh();
                return;
            }

            const int rows = 6;
            int columns = _sourceX.Length;
            var vertices = new Vector3[columns * rows];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(columns - 1) * (rows - 1) * 6];
            int index = 0;

            for (int column = 0; column < columns; column++)
            {
                bool cropped = _sourceTop != null && _sourceTop.Length > 0;
                float outer = cropped ? _floorHalfHeight[column] + _outerPadding : _worldHalfHeight;
                float[] sourceY = { cropped ? _sourceTop[column] : 0f, _sourceFloorTop[column], _sourcePassageTop,
                    _sourcePassageBottom, _sourceFloorBottom[column], cropped ? _sourceBottom[column] : 1f };
                float[] worldY = { outer, _floorHalfHeight[column], 2f,
                    -1f, -_floorHalfHeight[column], -outer };
                for (int row = 0; row < rows; row++)
                {
                    int vertex = column * rows + row;
                    vertices[vertex] = new Vector3(_worldX[column], worldY[row], 0f);
                    uv[vertex] = new Vector2(_sourceX[column], 1f - sourceY[row]);
                    if (column == columns - 1 || row == rows - 1) continue;
                    triangles[index++] = vertex;
                    triangles[index++] = vertex + 1;
                    triangles[index++] = vertex + rows;
                    triangles[index++] = vertex + rows;
                    triangles[index++] = vertex + 1;
                    triangles[index++] = vertex + rows + 1;
                }
            }

            if (_mesh == null)
                _mesh = new Mesh { name = "Connected swamp ground", hideFlags = HideFlags.HideAndDontSave };
            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.uv = uv;
            _mesh.triangles = triangles;
            _mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            GetComponent<MeshRenderer>().sortingOrder = -20;
        }

        private bool HasValidGrid()
        {
            int count = _sourceX != null ? _sourceX.Length : 0;
            if (count < 2 || _worldX == null || _sourceFloorTop == null ||
                _sourceFloorBottom == null || _floorHalfHeight == null ||
                _worldX.Length != count || _sourceFloorTop.Length != count ||
                _sourceFloorBottom.Length != count || _floorHalfHeight.Length != count ||
                _sourceX[0] != 0f || _sourceX[count - 1] != 1f) return false;
            for (int i = 0; i < count; i++)
            {
                if (_sourceTop != null && _sourceTop.Length > 0 &&
                    (_sourceTop.Length != count || _sourceBottom == null || _sourceBottom.Length != count ||
                     !(_outerPadding > 0f && _sourceTop[i] >= 0f && _sourceTop[i] < _sourceFloorTop[i] &&
                       _sourceBottom[i] > _sourceFloorBottom[i] && _sourceBottom[i] <= 1f))) return false;
                if (i > 0 && !(_sourceX[i] > _sourceX[i - 1] && _worldX[i] > _worldX[i - 1])) return false;
                if (!(0f < _sourceFloorTop[i] && _sourceFloorTop[i] < _sourcePassageTop &&
                    _sourcePassageTop < _sourcePassageBottom && _sourcePassageBottom < _sourceFloorBottom[i] &&
                    _sourceFloorBottom[i] < 1f && _floorHalfHeight[i] > 2f &&
                    _worldHalfHeight > _floorHalfHeight[i])) return false;
            }
            return true;
        }

        private void OnDisable() => ReleaseMesh();

        private void ReleaseMesh()
        {
            if (_mesh == null) return;
            var filter = GetComponent<MeshFilter>();
            if (filter.sharedMesh == _mesh) filter.sharedMesh = null;
            if (Application.isPlaying) Destroy(_mesh);
            else DestroyImmediate(_mesh);
            _mesh = null;
        }
    }
}
