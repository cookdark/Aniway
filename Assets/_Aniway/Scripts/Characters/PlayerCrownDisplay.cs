using UnityEngine;

namespace AniWay
{
    // Animator가 몸 스프라이트를 갱신한 뒤 그 프레임의 머리에 왕관을 붙입니다.
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public sealed class PlayerCrownDisplay : MonoBehaviour
    {
        private enum Crown { None, Predation1, Predation2, Homecoming1, Homecoming2, Coexistence }

        // 밑단 높이는 PNG 피벗에서 왕관 띠의 가운데 밑면까지 잰 픽셀입니다.
        private static readonly (string Name, int RightWidth, int LeftWidth, int RightBand, int LeftBand, float Size)[] Art =
        {
            default,
            ("Predation_1", 212, 210, 23, 25, 1f),
            ("Predation_2", 308, 308, 39, 37, 1.22f),
            ("Homecoming_1", 246, 238, 25, 22, 1f),
            ("Homecoming_2", 332, 326, 33, 33, 1.22f),
            ("Coexistence", 310, 308, 39, 35, 1.22f),
        };

        private static readonly Sprite[,] Sprites = new Sprite[Art.Length, 2];
        private static readonly bool[,] Loaded = new bool[Art.Length, 2];
        private PlayerPartyController _party;
        private PlayerFarewellController _farewell;
        private PlayerSwapEffect _swap;
        private SpriteRenderer _body;
        private SpriteRenderer _visual;
        private Crown _crown;
        private Sprite _headFrame;
        private Vector2 _headPosition;
        private bool _hasHead;

        internal static void Attach(PlayerPartyController party, PlayerFarewellController farewell)
        {
            var anchor = new GameObject("CrownAnchor");
            anchor.transform.SetParent(party.BodyRenderer.transform, false);
            var visual = new GameObject("CrownVisual");
            visual.transform.SetParent(anchor.transform, false);
            var display = anchor.AddComponent<PlayerCrownDisplay>();
            display._party = party;
            display._farewell = farewell;
            display._swap = party.GetComponent<PlayerSwapEffect>();
            display._body = party.BodyRenderer;
            display._visual = visual.AddComponent<SpriteRenderer>();
            display._visual.sharedMaterial = display._body.sharedMaterial;
            display._visual.enabled = false;
            display._farewell.Completed += display.OnFarewellCompleted;
            display.ReadHistory();
            display.Refresh();
        }

        private void OnDestroy()
        {
            if (_farewell != null) _farewell.Completed -= OnFarewellCompleted;
        }

        private void OnDisable()
        {
            if (_visual != null) _visual.enabled = false;
        }

        private void OnFarewellCompleted(PlayerFarewellRecord _)
        {
            ReadHistory();
            Refresh();
        }

        private void ReadHistory()
        {
            int predation = 0, homecoming = 0;
            foreach (PlayerFarewellRecord record in _farewell.History)
            {
                if (record.Method == PlayerAnimalStatus.Consumed) predation++;
                else if (record.Method == PlayerAnimalStatus.Returned) homecoming++;
            }
            _crown = (predation, homecoming) switch
            {
                (1, 0) => Crown.Predation1,
                (2, 0) => Crown.Predation2,
                (0, 1) => Crown.Homecoming1,
                (0, 2) => Crown.Homecoming2,
                (1, 1) => Crown.Coexistence,
                _ => Crown.None,
            };
        }

        private void LateUpdate()
        {
            if (_crown != Crown.None) Refresh();
        }

        private void Refresh()
        {
            if (_crown == Crown.None || !_party.isActiveAndEnabled || !_body.enabled ||
                _party.IsGameOver || _party.CurrentState == null || !_party.CurrentState.IsPlayable)
            {
                _visual.enabled = false;
                return;
            }

            if (_headFrame != _body.sprite)
            {
                _headFrame = _body.sprite;
                _hasHead = PlayerCrownAnchors.TryGetPosition(_headFrame, out _headPosition);
            }
            if (!_hasHead)
            {
                _visual.enabled = false;
                return;
            }

            bool mirroredParent = _body.transform.lossyScale.x < 0f;
            bool left = _body.flipX ^ mirroredParent;
            Sprite sprite = GetSprite(_crown, left);
            _visual.enabled = sprite != null;
            if (sprite == null) return;

            transform.localPosition = new Vector3(_body.flipX ? -_headPosition.x : _headPosition.x, _headPosition.y, 0f);
            if (_visual.sprite != sprite) _visual.sprite = sprite;
            _visual.flipX = mirroredParent;
            _visual.color = new Color(1f, 1f, 1f, _swap != null ? _swap.IncomingVisibility : 1f);
            _visual.sortingLayerID = _body.sortingLayerID;
            _visual.sortingOrder = _body.sortingOrder + 1;
            var art = Art[(int)_crown];
            // 머리는 프레임에 맞춰 움직이고 왕관 너비는 동물과 왕관 종류에 고정합니다.
            float desiredWidth = PlayerCrownAnchors.WorldWidth(_party.CurrentState.Data.AnimalId) * art.Size;
            float unitsPerPixel = desiredWidth / (left ? art.LeftWidth : art.RightWidth);
            float scale = unitsPerPixel * sprite.pixelsPerUnit;
            _visual.transform.localScale = new Vector3(scale, scale, 1f);
            // 크기가 달라져도 띠가 머리에서 뜨지 않도록 PNG 자체의 여백을 보정합니다.
            _visual.transform.localPosition = Vector3.down * ((left ? art.LeftBand : art.RightBand) * unitsPerPixel);
        }

        private static Sprite GetSprite(Crown crown, bool left)
        {
            int style = (int)crown;
            int direction = left ? 1 : 0;
            if (!Loaded[style, direction])
            {
                string suffix = left ? "_Left" : "_Right";
                Sprites[style, direction] = Resources.Load<Sprite>("AniWayCrowns/" + Art[style].Name + suffix);
                Loaded[style, direction] = true;
            }
            return Sprites[style, direction];
        }
    }
}
