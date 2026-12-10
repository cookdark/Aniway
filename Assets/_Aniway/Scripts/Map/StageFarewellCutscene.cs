using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace AniWay
{
    internal sealed class StageFarewellCutscene : IDisposable
    {
        private const float CameraBlend = .72f;
        private const float Zoom = 1.6f;
        private const float FadeToBlack = .18f;
        private const float BlackHold = .10f;
        private const float FadeFromBlack = .22f;
        private const float AbsorbEnd = 5.65f;
        private const float ReturnEnd = 5.3f;
        private const float AbsorbDissolve = 1.40f;
        private const float AbsorbPull = 2.98f;
        private const float AbsorbPullDuration = 1.20f;
        private const float AbsorbDelayScale = .68f;
        private const float AbsorbContact = .90f;
        private const float BlessingCast = .83f;
        private const float BlessingArrival = 1.96f;
        private const float ShieldDetailDelay = .16f;
        private const float ShieldDetailDuration = .34f;
        private const float BlessingRelease = BlessingArrival + ShieldDetailDelay + ShieldDetailDuration;
        private const float BlessingHaloDuration = .72f;
        private const float ReturnWalk = 2.72f;
        private const float ReturnCrossing = 4.46f;
        private static readonly int Moving = Animator.StringToHash("Moving");
        private static readonly (Color32 Shadow, Color32 Body, Color32 Highlight) BlessingPalette =
            (new Color32(47, 125, 117, 255), new Color32(134, 224, 173, 255), new Color32(239, 254, 197, 255));

        private readonly GameObject _root;
        private readonly Transform _actors;
        private readonly GameObject _overlay;
        private readonly CanvasGroup _curtain;
        private readonly TextMeshProUGUI _skipHint;
        private readonly float _skipDelay;
        private readonly Rect _roomView;
        private readonly Vector2 _groupCenter;
        private readonly float _walkDistance;
        private readonly Rigidbody2D _player;
        private readonly Vector2 _playerStart;
        private readonly Camera _camera;
        private readonly Vector3 _cameraStart;
        private readonly float _sizeStart;
        private readonly Canvas _hud;
        private readonly bool _hudWasEnabled;
        private readonly Renderer[] _playerRenderers;
        private readonly bool[] _playerRenderingWasOff;
        private readonly StageLabExit _exit;
        private readonly Vector2 _door;
        private readonly Vector2 _outward;
        private readonly Vector2 _across;
        private readonly Vector3 _departingStart;
        private readonly SpriteRenderer _departing;
        private readonly Animator _departingAnimator;
        private readonly Color _departingColor;
        private readonly List<SpriteRenderer> _survivors = new List<SpriteRenderer>(2);
        private readonly List<Color> _survivorColors = new List<Color>(2);
        private readonly Texture2D _particleAtlas;
        private readonly Sprite[] _particleShapes;
        private readonly Particle[] _particles;
        private readonly SpriteRenderer[] _arrivalRings;
        private readonly Stroke[] _shields;
        private readonly Stroke[] _shieldInsets;
        private readonly Stroke[] _shieldCrests;
        private readonly SpriteRenderer[] _blessingHalos;
        private readonly Sprite _blessingHaloSprite;
        private readonly SpriteRenderer[] _blessingRings;
        private readonly Sprite _blessingRingSprite;
        private readonly Material _blessingLightMaterial;
        private readonly Vector3 _returnCameraPosition;
        private readonly Stroke[] _absorbRings;
        private readonly SpriteFlash[] _absorbFlashes;
        private readonly float[] _absorbStarts;
        private readonly float[] _absorbEnds;
        private readonly Bounds[] _recipientBounds;
        private readonly Vector3[] _strokePoints = new Vector3[65];
        private Bounds _effectFrame;
        private readonly bool _returning;
        private readonly Vector2 _particleOrigin;
        private readonly (Color32 Shadow, Color32 Body, Color32 Highlight) _palette;
        private float _elapsed;
        private float _blackoutTime;
        private bool _gameplayShown;

        internal bool Finished { get; private set; }

        private static readonly Vector2[] ShieldCurve =
        {
            new Vector2(0f, -1.04f),
            new Vector2(-.19f, -1.04f), new Vector2(-.96f, -.52f), new Vector2(-.96f, .60f),
            new Vector2(-.96f, .87f), new Vector2(-.36f, 1.04f), new Vector2(0f, 1.04f),
            new Vector2(.36f, 1.04f), new Vector2(.96f, .87f), new Vector2(.96f, .60f),
            new Vector2(.96f, -.52f), new Vector2(.19f, -1.04f), new Vector2(0f, -1.04f)
        };

        private struct Stroke
        {
            public LineRenderer Glow;
            public LineRenderer Core;
        }

        private struct Particle
        {
            public SpriteRenderer Renderer;
            public Vector2 Start;
            public Vector2 Drift;
            public float Delay;
            public float Size;
            public float Tone;
        }

        internal StageFarewellCutscene(PlayerFarewellRecord record, PlayerPartyController party,
            StageLabRoom room, Rect roomView, Rigidbody2D player, Camera camera, Canvas hud)
        {
            _root = new GameObject("Stage Farewell Cutscene");
            _actors = new GameObject("Actors and particles").transform;
            _actors.SetParent(_root.transform, false);
            CutsceneData cutsceneData = CutsceneData.Load();
            _skipDelay = cutsceneData != null ? cutsceneData.SkipDelay : 1f;
            _overlay = CreateOverlay(cutsceneData != null ? cutsceneData.Font : null, out _curtain, out _skipHint);
            _roomView = roomView;
            _player = player;
            _playerStart = player.position;
            _camera = camera;
            _cameraStart = camera.transform.position;
            _sizeStart = camera.orthographicSize;
            _hud = hud;
            _hudWasEnabled = hud != null && hud.enabled;
            _playerRenderers = party.GetComponentsInChildren<Renderer>(true);
            _playerRenderingWasOff = new bool[_playerRenderers.Length];
            _exit = room.Exit;
            _door = _exit.FarewellDoorPosition;
            Vector2 direction = _door - room.Center;
            _outward = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y)
                ? Vector2.right * Mathf.Sign(direction.x)
                : Vector2.up * Mathf.Sign(direction.y);
            _across = new Vector2(-_outward.y, _outward.x);
            _returning = record.Method == PlayerAnimalStatus.Returned;

            PlayerAnimalData chosen = party.GetState(record.SlotIndex).Data;
            bool pair = party.SurvivingCount == 2;
            float halfWidth = FramingSize() * _camera.aspect;
            float desiredCenter = pair ? 3.40f : 2.95f;
            float desiredX = _door.x - _outward.x * desiredCenter;
            float centerX = Mathf.Clamp(desiredX, _roomView.xMin + halfWidth, _roomView.xMax - halfWidth);
            // Leave room to pan toward the doorway as the animal departs.
            float spacing = Mathf.Max(0f, (desiredX - centerX) * _outward.x + .55f);
            _groupCenter = _door - _outward * (desiredCenter + spacing) + _across * .14f;
            Vector2 start = _door - _outward * (1.85f + spacing);
            _walkDistance = Vector2.Dot(_door - start, _outward) + .26f;
            _departing = party.CreateFarewellBody(chosen, _actors, start);
            _departingStart = _departing.transform.position;
            _departing.flipX = _outward.x > 0;
            _departingAnimator = _departing.GetComponent<Animator>();
            _departingColor = _departing.color;
            _particleOrigin = _departing.bounds.center;
            _palette = _returning
                ? BlessingPalette
                : AnimalFxData.InheritedSkillPalette(chosen.Element);
            for (int i = 0; i < 3; i++)
            {
                if (!party.IsPlayable(i)) continue;
                bool first = _survivors.Count == 0;
                float fromDoor = pair ? (first ? 4.65f : 3.55f) : 4.05f;
                float offset = pair ? (first ? .66f : -.76f) : .20f;
                Vector2 position = _door - _outward * (fromDoor + spacing) + _across * offset;
                SpriteRenderer actor = party.CreateFarewellBody(party.GetState(i).Data, _actors, position);
                actor.flipX = _outward.x < 0;
                _survivors.Add(actor);
                _survivorColors.Add(actor.color);
            }

            _particleAtlas = CreateParticleAtlas(out _particleShapes);
            _particles = CreateParticles(_returning ? 64 : 148);
            Material material = _particles[0].Renderer.sharedMaterial;
            _recipientBounds = new Bounds[_survivors.Count];
            Sprite ringSprite = _returning ? Resources.Load<Sprite>("SwapPortalReference") : null;
            _arrivalRings = _returning ? new SpriteRenderer[_survivors.Count] : Array.Empty<SpriteRenderer>();
            _absorbRings = _returning ? Array.Empty<Stroke>() : new Stroke[_survivors.Count];
            _absorbFlashes = new SpriteFlash[_absorbRings.Length];
            Material flashMaterial = _returning ? null : HitFxData.Load()?.FlashMaterial;
            _absorbStarts = new float[_absorbRings.Length];
            _absorbEnds = new float[_absorbRings.Length];
            _shields = _returning ? new Stroke[_survivors.Count] : Array.Empty<Stroke>();
            _shieldInsets = _returning ? new Stroke[_survivors.Count] : Array.Empty<Stroke>();
            _shieldCrests = _returning ? new Stroke[_survivors.Count] : Array.Empty<Stroke>();
            _blessingHalos = _returning ? new SpriteRenderer[_survivors.Count] : Array.Empty<SpriteRenderer>();
            _blessingRings = _returning ? new SpriteRenderer[_survivors.Count] : Array.Empty<SpriteRenderer>();
            if (_returning)
            {
                _blessingHaloSprite = CreateBlessingLightSprite(false);
                _blessingRingSprite = CreateBlessingLightSprite(true);
                Shader lightShader = Resources.Load<Shader>("FarewellRadiance");
                if (lightShader != null) _blessingLightMaterial = new Material(lightShader);
            }
            for (int i = 0; i < _survivors.Count; i++)
            {
                if (!_returning)
                {
                    _absorbRings[i] = CreateStroke("Absorption ripple", material);
                    _absorbFlashes[i] = SpriteFlash.On(_survivors[i], flashMaterial);
                    _absorbStarts[i] = float.PositiveInfinity;
                    continue;
                }
                _arrivalRings[i] = CreateGroundRing("Arrival ground ring", ringSprite, _survivors[i]);
                _shields[i] = CreateStroke("Blessing outline", material);
                _shieldInsets[i] = CreateStroke("Blessing inner border", material);
                _shieldCrests[i] = CreateStroke("Blessing crest", material);
                _blessingHalos[i] = CreateGroundRing("Blessing radiance", _blessingHaloSprite, _survivors[i]);
                _blessingRings[i] = CreateGroundRing("Blessing radiance ring", _blessingRingSprite, _survivors[i]);
                if (_blessingLightMaterial != null)
                {
                    _blessingHalos[i].sharedMaterial = _blessingLightMaterial;
                    _blessingRings[i].sharedMaterial = _blessingLightMaterial;
                }
            }
            if (!_returning)
            {
                for (int i = 0; i < _particles.Length; i++)
                {
                    int recipient = i % _survivors.Count;
                    float pullStart = AbsorbPull + _particles[i].Delay * AbsorbDelayScale;
                    _absorbStarts[recipient] = Mathf.Min(_absorbStarts[recipient], pullStart + AbsorbPullDuration * AbsorbContact);
                    _absorbEnds[recipient] = Mathf.Max(_absorbEnds[recipient], pullStart + AbsorbPullDuration);
                }
            }
            for (int i = 0; i < _playerRenderers.Length; i++)
            {
                _playerRenderingWasOff[i] = _playerRenderers[i].forceRenderingOff;
                _playerRenderers[i].forceRenderingOff = true;
            }
            if (_hud != null) _hud.enabled = false;
            if (_returning)
            {
                FrameReturn();
                _returnCameraPosition = _camera.transform.position;
            }
        }

        internal bool Tick()
        {
            if (_camera == null || _exit == null) return false;
            float duration = _returning ? ReturnEnd : AbsorbEnd;
            if (_elapsed >= duration) return TickBlackout();
            _elapsed += Time.unscaledDeltaTime;

            bool canSkip = _elapsed >= _skipDelay;
            _skipHint.enabled = canSkip;
            if (canSkip && CutscenePlayer.SkipPressed())
            {
                // 스킵도 정상 종료와 같은 화면 전환을 거칩니다.
                _elapsed = duration;
                return TickBlackout();
            }

            for (int i = 0; i < _survivors.Count; i++)
                _recipientBounds[i] = _survivors[i].bounds;
            _effectFrame = _returning ? _recipientBounds[0] : _departing.bounds;
            foreach (Bounds recipient in _recipientBounds)
                _effectFrame.Encapsulate(recipient);
            if (_returning)
            {
                UpdateReturn();
                UpdateReturnShake();
            }
            else
            {
                UpdateAbsorb();
                _effectFrame.Expand(new Vector3(.42f, .38f, 0f));
                UpdateAbsorbCamera();
            }

            for (int i = 0; i < _survivors.Count; i++)
            {
                if (_returning)
                {
                    float pulse = .7f * Mathf.Clamp01(1f - Mathf.Abs(_elapsed - BlessingArrival) / .26f);
                    _survivors[i].color = Color.Lerp(_survivorColors[i], _palette.Highlight, pulse);
                }
                else
                {
                    float contact = _elapsed - _absorbStarts[i];
                    float opacity = Ease(contact / .022f) * (1f - Ease((contact - .048f) / .095f));
                    // Sample the white silhouette manually because the cutscene pauses gameplay time.
                    _absorbFlashes[i]?.SetTint(WithAlpha(Color.white, opacity));
                }
            }
            return true;
        }

        private float FramingSize()
        {
            float aspect = _camera.aspect;
            float wanted = Mathf.Max(_sizeStart / Zoom, 2.8f / aspect);
            return Mathf.Min(wanted, _roomView.height * .5f, _roomView.width * .5f / aspect);
        }

        private void FrameReturn()
        {
            _effectFrame = _departing.bounds;
            foreach (SpriteRenderer survivor in _survivors)
            {
                Bounds body = survivor.bounds;
                Vector2 spread = BlessingHaloSpread(body, 1f) + Vector2.one * .20f;
                _effectFrame.Encapsulate(new Bounds(BlessingHaloCenter(body), spread * 2f));
            }

            Vector2 approach = _door - _outward * .38f;
            approach.x = Mathf.Clamp(approach.x, _roomView.xMin + .1f, _roomView.xMax - .1f);
            approach.y = Mathf.Clamp(approach.y, _roomView.yMin + .1f, _roomView.yMax - .1f);
            _effectFrame.Encapsulate(approach);
            FitCamera(_groupCenter, FramingSize());
        }

        private void UpdateReturnShake()
        {
            float time = _elapsed - BlessingRelease;
            float strength = BlessingLightEnvelope(BlessingHaloPhase(0f));
            Vector3 position = _returnCameraPosition
                + (Vector3)(_outward * (.080f * strength * Mathf.Sin(time * 42f))
                    + _across * (.055f * strength * Mathf.Cos(time * 53f)));
            float halfHeight = _camera.orthographicSize;
            float halfWidth = halfHeight * _camera.aspect;
            position.x = Mathf.Clamp(position.x, _roomView.xMin + halfWidth, _roomView.xMax - halfWidth);
            position.y = Mathf.Clamp(position.y, _roomView.yMin + halfHeight, _roomView.yMax - halfHeight);
            _camera.transform.position = position;
        }

        private void UpdateAbsorbCamera()
        {
            float gather = Ease((_elapsed - .42f) / .67f);
            float transfer = Ease((_elapsed - AbsorbPull) / 1.43f);
            float pan = .32f * gather - .75f * transfer;
            float rise = .13f * (gather - transfer) - .12f * transfer;
            Vector2 focus = _groupCenter + _outward * pan + _across * rise;

            float shake = 0f;
            float shakeTime = 0f;
            for (int i = 0; i < _absorbRings.Length; i++)
            {
                float strength = AbsorptionEnvelope(AbsorptionPhase(i));
                if (strength <= shake) continue;
                shake = strength;
                shakeTime = _elapsed - _absorbStarts[i];
            }
            focus -= _outward * (.095f * shake * Mathf.Sin(shakeTime * 43f));
            focus += _across * (.065f * shake * Mathf.Cos(shakeTime * 51f));

            float aspect = _camera.aspect;
            bool distant = Vector2.Distance(_cameraStart, _door) > _sizeStart * aspect * 2f + 2f;
            float weight = distant ? 1f : Ease(_elapsed / CameraBlend);
            float size = Mathf.Lerp(_sizeStart, FramingSize(), weight);
            FitCamera(Vector2.Lerp(_cameraStart, focus, weight), size);
        }

        private void FitCamera(Vector2 focus, float size)
        {
            float aspect = _camera.aspect;
            Vector3 extents = _effectFrame.extents;
            size = Mathf.Max(size, extents.y, extents.x / aspect);
            size = Mathf.Min(size, _roomView.height * .5f, _roomView.width * .5f / aspect);
            float halfWidth = size * aspect;
            Vector2 lower = _roomView.min + new Vector2(halfWidth, size);
            Vector2 upper = _roomView.max - new Vector2(halfWidth, size);
            Vector3 min = _effectFrame.min;
            Vector3 max = _effectFrame.max;
            Vector2 safeLower = Vector2.Max(lower, new Vector2(max.x - halfWidth, max.y - size));
            Vector2 safeUpper = Vector2.Min(upper, new Vector2(min.x + halfWidth, min.y + size));
            if (safeLower.x <= safeUpper.x) focus.x = Mathf.Clamp(focus.x, safeLower.x, safeUpper.x);
            if (safeLower.y <= safeUpper.y) focus.y = Mathf.Clamp(focus.y, safeLower.y, safeUpper.y);
            _camera.orthographicSize = size;
            _camera.transform.position = new Vector3(
                Mathf.Clamp(focus.x, lower.x, upper.x),
                Mathf.Clamp(focus.y, lower.y, upper.y), _cameraStart.z);
        }

        private static GameObject CreateOverlay(TMP_FontAsset font, out CanvasGroup curtain, out TextMeshProUGUI skipHint)
        {
            var overlay = new GameObject("Farewell overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32767;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;

            skipHint = CutsceneScreen.CreateSkipHint(overlay.transform, font);
            skipHint.enabled = false;

            var image = new GameObject("Black", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(overlay.transform, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            image.color = Color.black;
            image.raycastTarget = false;
            curtain = image.gameObject.AddComponent<CanvasGroup>();
            curtain.alpha = 0f;
            curtain.blocksRaycasts = false;
            return overlay;
        }

        private bool TickBlackout()
        {
            _skipHint.enabled = false;
            _blackoutTime += Time.unscaledDeltaTime;
            if (!_gameplayShown)
            {
                _curtain.alpha = Ease(_blackoutTime / FadeToBlack);
                if (_blackoutTime >= FadeToBlack)
                {
                    ShowGameplay();
                    _blackoutTime = FadeToBlack;
                }
                return true;
            }

            float reveal = (_blackoutTime - FadeToBlack - BlackHold) / FadeFromBlack;
            _curtain.alpha = 1f - Ease(reveal);
            Finished = reveal >= 1f;
            return !Finished;
        }

        private Particle[] CreateParticles(int count)
        {
            var particles = new Particle[count];
            var random = new Random(103);
            Vector2 extents = _departing.bounds.extents;
            for (int i = 0; i < count; i++)
            {
                var dot = new GameObject("Farewell mote");
                dot.layer = _departing.gameObject.layer;
                dot.transform.SetParent(_actors, false);
                var renderer = dot.AddComponent<SpriteRenderer>();
                renderer.sprite = _particleShapes[random.Next(_particleShapes.Length)];
                renderer.sortingLayerID = _departing.sortingLayerID;
                renderer.sortingOrder = _departing.sortingOrder + 2;
                renderer.enabled = false;

                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                Vector2 unit = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float radius = Mathf.Sqrt((float)random.NextDouble());
                particles[i] = new Particle
                {
                    Renderer = renderer,
                    Start = _particleOrigin + Vector2.Scale(extents, unit * radius),
                    Drift = Vector2.Scale(new Vector2(1f, .72f), unit) * Mathf.Lerp(.22f, .78f, radius),
                    Delay = (float)random.NextDouble() * (_returning ? .23f : .48f),
                    Size = Mathf.Lerp(.032f, .076f, (float)random.NextDouble()),
                    Tone = (float)random.NextDouble()
                };
            }
            return particles;
        }

        private void UpdateAbsorb()
        {
            float dissolve = Ease((_elapsed - AbsorbDissolve) / .87f);
            _departing.color = WithAlpha(_departingColor, 1f - dissolve);

            for (int i = 0; i < _particles.Length; i++)
            {
                Particle mote = _particles[i];
                int recipient = i % _survivors.Count;
                Vector2 target = _recipientBounds[recipient].center;
                float scatter = Ease((_elapsed - AbsorbDissolve - mote.Delay) / .74f);
                float pull = Mathf.Clamp01((_elapsed - AbsorbPull - mote.Delay * AbsorbDelayScale) / AbsorbPullDuration);
                float speed = pull * pull * (1.32f - .32f * pull);
                float hover = Mathf.Sin(_elapsed * 6f + i * 1.71f);
                float collect = Ease((_elapsed - AbsorbDissolve - mote.Delay) / .94f);
                Vector2 cluster = _particleOrigin + Vector2.up * .18f - _outward * .11f;
                Vector2 surface = Vector2.Lerp(mote.Start, cluster, .61f * collect);
                Vector2 floating = surface + mote.Drift * (.48f * scatter) +
                    new Vector2(.035f * hover, .045f * hover) * scatter * (1f - pull);
                float bow = recipient == 0 ? .47f : -.24f;
                Vector2 position = TransferPoint(floating, target, bow, speed);
                Vector2 trail = TransferPoint(floating, target, bow, Mathf.Max(0f, speed - .052f));
                float alpha = Ease((_elapsed - AbsorbDissolve - mote.Delay) / .20f)
                    * (1f - Ease((pull - .91f) / .09f));
                float shimmer = .5f + .5f * Mathf.Sin(_elapsed * 9f + i * 2.4f);

                if (i % 9 == 0 && pull >= 1f)
                {
                    float burst = Mathf.Clamp01((_elapsed - AbsorbPull - mote.Delay * AbsorbDelayScale - AbsorbPullDuration) / .56f);
                    position = target + mote.Drift * (.15f + .55f * Ease(burst));
                    alpha = (1f - Ease(burst)) * .85f;
                }
                DrawMote(mote, position, alpha, (1f - pull * .29f) * (.91f + .16f * shimmer),
                    .32f * scatter + .14f * shimmer,
                    i % 4 == 0 && pull > .36f && pull < .99f ? position - trail : Vector2.zero);
                if (mote.Renderer.enabled) _effectFrame.Encapsulate(mote.Renderer.bounds);
            }

            for (int i = 0; i < _survivors.Count; i++)
                DrawAbsorptionRipple(i);
        }

        private void UpdateReturn()
        {
            float walk = Mathf.Clamp01((_elapsed - ReturnWalk) / (ReturnCrossing - ReturnWalk));
            if (_departingAnimator != null)
                _departingAnimator.SetBool(Moving, walk > 0f && walk < 1f);
            if (walk > 0f) _departing.flipX = _outward.x < 0;
            _departing.transform.position = _departingStart + (Vector3)(_outward * (_walkDistance * walk));
            if (_departingAnimator != null)
                _departingAnimator.speed = Mathf.Clamp(_walkDistance / 3.4f, .9f, 1.7f);
            float castGlow = Ease((_elapsed - .50f) / .34f) * (1f - Ease((_elapsed - 1.15f) / .66f));
            Color color = Color.Lerp(_departingColor, _palette.Highlight, castGlow * .47f);
            float distanceToDoor = _walkDistance * (1f - walk);
            _departing.color = WithAlpha(color, Ease(distanceToDoor / .62f));

            Vector2 origin = _particleOrigin - _outward * .18f + Vector2.up * .10f;
            float travel = Ease((_elapsed - BlessingCast) / (BlessingArrival - BlessingCast));
            for (int i = 0; i < _particles.Length; i++)
            {
                Particle mote = _particles[i];
                int recipient = i % _survivors.Count;
                int index = i / _survivors.Count;
                Vector2 target = _recipientBounds[recipient].center;
                float bow = recipient == 0 ? .66f : -.35f;
                float point = Mathf.Max(0f, travel - index * .021f);
                float alpha = index <= 10 && point > 0f && travel < 1f ? 1f - index / 12f : 0f;
                Vector2 position = TransferPoint(origin, target, bow, point);
                float size = index == 0 ? 2.4f : Mathf.Lerp(1.16f, .55f, index / 10f);

                if (_elapsed >= BlessingArrival && index < 12)
                {
                    float burst = Mathf.Clamp01((_elapsed - BlessingArrival - mote.Delay * .37f) / .48f);
                    position = target + mote.Drift * (.31f + .64f * Ease(burst));
                    alpha = .68f * Ease(burst * 8f) * (1f - Ease(burst));
                    size = .80f;
                }
                if (index >= 12 && index < 24)
                {
                    float phase = BlessingHaloPhase(mote.Delay * .38f);
                    float angle = (index - 12) * (2f * Mathf.PI / 12f) + mote.Tone * .24f;
                    Vector2 spread = BlessingHaloSpread(_recipientBounds[recipient], phase);
                    Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector2 edge = Vector2.Scale(spread, direction);
                    position = BlessingHaloCenter(_recipientBounds[recipient]) + edge;
                    alpha = .90f * Ease(phase / .10f) * (1f - Ease(phase));
                    size = 1.2f + .52f * mote.Tone;
                    Vector2 ray = edge.normalized * (.12f + .19f * mote.Tone) * (1f - Ease(phase));
                    Color light = Color.Lerp(new Color(1f, .93f, .68f), Color.white, mote.Tone);
                    DrawMote(mote, position, alpha, size, .70f, ray, light);
                    continue;
                }
                DrawMote(mote, position, alpha, size, index == 0 ? .70f : .31f);
            }

            float lightPhase = BlessingHaloPhase(0f);
            float lightStrength = BlessingLightEnvelope(lightPhase);
            for (int i = 0; i < _survivors.Count; i++)
            {
                DrawArrivalRing(i, BlessingArrival, .54f, .87f);
                DrawShield(i);
                DrawBlessingLight(i, lightPhase, lightStrength);
            }
        }

        private Vector2 TransferPoint(Vector2 from, Vector2 to, float bow, float t)
        {
            Vector2 handleA = Vector2.Lerp(from, to, .27f) + _across * bow;
            Vector2 handleB = Vector2.Lerp(from, to, .70f) + _across * (bow * .93f);
            return Cubic(from, handleA, handleB, to, t);
        }

        private static Vector2 Cubic(Vector2 from, Vector2 handleA, Vector2 handleB, Vector2 to, float t)
        {
            float q = 1f - t;
            return from * (q * q * q) + handleA * (3f * q * q * t) +
                handleB * (3f * q * t * t) + to * (t * t * t);
        }

        private SpriteRenderer CreateGroundRing(string name, Sprite sprite, SpriteRenderer actor)
        {
            var ring = new GameObject(name).AddComponent<SpriteRenderer>();
            ring.gameObject.layer = actor.gameObject.layer;
            ring.transform.SetParent(_actors, false);
            ring.sprite = sprite;
            ring.sortingLayerID = actor.sortingLayerID;
            ring.sortingOrder = actor.sortingOrder - 1;
            ring.enabled = false;
            return ring;
        }

        private float AbsorptionPhase(int recipient) =>
            Mathf.InverseLerp(_absorbStarts[recipient], _absorbEnds[recipient], _elapsed);

        private static float AbsorptionEnvelope(float phase) =>
            Ease(phase / .13f) * (1f - Ease((phase - .47f) / .53f));

        private void DrawAbsorptionRipple(int recipient)
        {
            const float width = .032f;
            float phase = AbsorptionPhase(recipient);
            float opacity = AbsorptionEnvelope(phase);
            Bounds actor = _recipientBounds[recipient];
            Vector2 center = GroundCenter(actor);
            float radius = Mathf.Lerp(.28f, Mathf.Max(.94f, actor.extents.x + .30f), Ease(phase));
            Vector2 spread = new Vector2(radius, radius * .29f);
            TraceEllipse(center, spread);
            Stroke ripple = _absorbRings[recipient];
            SetLine(ripple.Glow, _strokePoints.Length, width * 2.3f, WithAlpha(_palette.Body, opacity * .47f));
            SetLine(ripple.Core, _strokePoints.Length, width, WithAlpha(Color.Lerp(_palette.Body, _palette.Highlight, .38f), opacity));
            if (opacity > .01f)
                _effectFrame.Encapsulate(new Bounds(center, (spread + Vector2.one * width * 1.15f) * 2f));
        }

        private float BlessingHaloPhase(float delay) =>
            Mathf.Clamp01((_elapsed - BlessingRelease - delay) / BlessingHaloDuration);

        private float BlessingReleasePulse()
        {
            float time = _elapsed - BlessingRelease;
            return Ease(time / .022f) * (1f - Ease((time - .034f) / .12f));
        }

        private float BlessingLightEnvelope(float phase)
        {
            float afterglow = .32f * Ease(phase / .10f) * (1f - Ease(phase));
            return Mathf.Max(BlessingReleasePulse(), afterglow);
        }

        private static Vector2 GroundCenter(Bounds actor) =>
            new Vector2(actor.center.x, actor.min.y + 1f / 48f);

        private static Vector2 BlessingHaloCenter(Bounds actor) =>
            (Vector2)actor.center + Vector2.up * .06f;

        private static Vector2 BlessingHaloSpread(Bounds actor, float phase)
        {
            float expansion = 1f - (1f - phase) * (1f - phase);
            return ((Vector2)actor.extents + new Vector2(.26f, .29f)) * Mathf.Lerp(.42f, 1.19f, expansion)
                + new Vector2(1.15f, .95f) * expansion;
        }

        private void DrawBlessingLight(int recipient, float phase, float strength)
        {
            SpriteRenderer halo = _blessingHalos[recipient];
            SpriteRenderer ring = _blessingRings[recipient];
            halo.enabled = ring.enabled = strength > .01f;
            if (!halo.enabled) return;

            Bounds actor = _recipientBounds[recipient];
            Vector2 spread = BlessingHaloSpread(actor, phase);
            Vector3 center = OnActorPlane(BlessingHaloCenter(actor));
            Vector3 scale = new Vector3(spread.x * 2f, spread.y * 2f, 1f);
            halo.transform.position = ring.transform.position = center;
            halo.transform.localScale = ring.transform.localScale = scale;
            halo.color = WithAlpha(Color.white, strength);
            ring.color = WithAlpha(Color.white, strength * Mathf.Lerp(.76f, 1f, Ease(phase / .24f)));
        }

        private static Sprite CreateBlessingLightSprite(bool ring)
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            Color paleGold = new Color(1f, .91f, .66f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 point = new Vector2((x + .5f) * 2f / size - 1f, (y + .5f) * 2f / size - 1f);
                    float radius = point.magnitude;
                    if (ring)
                    {
                        float distance = Mathf.Abs(radius - .82f);
                        float core = 1f - Ease(distance / .037f);
                        float glow = .40f * (1f - Ease(distance / .16f));
                        Color color = Color.Lerp(Color.white, paleGold, Ease(distance / .10f));
                        pixels[y * size + x] = WithAlpha(color, Mathf.Clamp01(core + glow));
                        continue;
                    }

                    float angle = Mathf.Atan2(point.y, point.x);
                    float rays = Mathf.Pow(.5f + .5f * Mathf.Cos(angle * 11f + .22f * Mathf.Sin(angle * 5f)), 9f);
                    float haloCore = 1f - Ease(radius);
                    float rayGlow = rays * .56f * Ease(radius / .30f) * (1f - Ease((radius - .34f) / .66f));
                    Color haloColor = Color.Lerp(Color.white, paleGold, Ease((radius - .38f) / .62f));
                    pixels[y * size + x] = WithAlpha(haloColor, Mathf.Clamp01(haloCore + rayGlow));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(.5f, .5f), size,
                0, SpriteMeshType.FullRect);
        }

        private void TraceEllipse(Vector2 center, Vector2 spread)
        {
            for (int i = 0; i < _strokePoints.Length; i++)
            {
                float angle = i * (2f * Mathf.PI) / (_strokePoints.Length - 1);
                Vector2 offset = new Vector2(Mathf.Cos(angle) * spread.x, Mathf.Sin(angle) * spread.y);
                _strokePoints[i] = OnActorPlane(center + offset);
            }
        }

        private void DrawArrivalRing(int recipient, float start, float duration, float intensity)
        {
            float phase = Mathf.Clamp01((_elapsed - start) / duration);
            float opacity = intensity * Ease(phase * 8f) * (1f - Ease(phase));
            float size = Mathf.Lerp(.58f, 1.27f, Ease(phase));
            DrawGroundRing(_arrivalRings[recipient], _recipientBounds[recipient], size, opacity);
        }

        private void DrawGroundRing(SpriteRenderer ring, Bounds actor, float size, float opacity)
        {
            ring.enabled = ring.sprite != null && opacity > .01f;
            if (!ring.enabled) return;
            ring.transform.position = OnActorPlane(GroundCenter(actor));
            ring.transform.localScale = Vector3.one * size;
            ring.color = WithAlpha(Color.Lerp(Color.white, _palette.Highlight, .20f), opacity);
        }

        private void DrawShield(int recipient)
        {
            float elapsed = _elapsed - BlessingArrival;
            float trace = Ease(elapsed / .30f);
            float opacity = .95f * Ease(elapsed / .23f) * (1f - Ease((elapsed - .81f) / .48f));
            Bounds bounds = _recipientBounds[recipient];
            Vector2 center = bounds.center;
            Vector2 radius = (Vector2)bounds.extents + new Vector2(.23f, .24f);
            DrawShieldBorder(_shields[recipient], center, radius, trace, .041f, opacity);

            float detail = Ease((elapsed - ShieldDetailDelay) / ShieldDetailDuration);
            Vector2 inset = radius - new Vector2(.085f, .082f);
            DrawShieldBorder(_shieldInsets[recipient], center, inset, detail, .022f, opacity * .67f);

            Vector2 crest = center + Vector2.up * (radius.y * .91f);
            _strokePoints[0] = OnActorPlane(crest + Vector2.up * .125f);
            _strokePoints[1] = OnActorPlane(crest + Vector2.right * .089f);
            _strokePoints[2] = OnActorPlane(crest - Vector2.up * .125f);
            _strokePoints[3] = OnActorPlane(crest - Vector2.right * .089f);
            _strokePoints[4] = _strokePoints[0];
            float gleam = BlessingReleasePulse();
            DrawStroke(_shieldCrests[recipient], 5, .024f + .018f * gleam, opacity * detail);

        }

        private void DrawShieldBorder(Stroke stroke, Vector2 center, Vector2 radius, float trace, float width, float opacity)
        {
            int segments = (ShieldCurve.Length - 1) / 3;
            int count = Mathf.Max(2, Mathf.CeilToInt(trace * (_strokePoints.Length - 1)) + 1);
            for (int i = 0; i < count; i++)
            {
                float progress = trace * segments * i / (count - 1);
                int segment = Mathf.Min(Mathf.FloorToInt(progress), segments - 1);
                int first = segment * 3;
                Vector2 point = Cubic(ShieldCurve[first], ShieldCurve[first + 1],
                    ShieldCurve[first + 2], ShieldCurve[first + 3], progress - segment);
                _strokePoints[i] = OnActorPlane(center + Vector2.Scale(radius, point));
            }
            DrawStroke(stroke, count, width, opacity);
        }

        private Stroke CreateStroke(string name, Material material, int order = 4) => new Stroke
        {
            Glow = CreateLine(name + " glow", material, order - 1),
            Core = CreateLine(name, material, order)
        };

        private LineRenderer CreateLine(string name, Material material, int order)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.gameObject.layer = _departing.gameObject.layer;
            line.transform.SetParent(_actors, false);
            line.sharedMaterial = material;
            line.sortingLayerID = _departing.sortingLayerID;
            line.sortingOrder = _departing.sortingOrder + order;
            line.numCornerVertices = 3;
            line.numCapVertices = 2;
            line.enabled = false;
            return line;
        }

        private void DrawStroke(Stroke stroke, int count, float width, float opacity)
        {
            SetLine(stroke.Glow, count, width * 2.6f, WithAlpha(_palette.Body, opacity * .21f));
            SetLine(stroke.Core, count, width, WithAlpha(_palette.Highlight, opacity));
        }

        private void SetLine(LineRenderer line, int count, float width, Color color)
        {
            line.enabled = color.a > .01f;
            if (!line.enabled) return;
            line.positionCount = count;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
            for (int i = 0; i < count; i++) line.SetPosition(i, _strokePoints[i]);
        }

        private Vector3 OnActorPlane(Vector2 position) =>
            new Vector3(position.x, position.y, _departing.transform.position.z);

        private static Texture2D CreateParticleAtlas(out Sprite[] sprites)
        {
            const int cell = 9;
            string[][] masks =
            {
                new[] { "..#..", ".###.", "####.", ".##..", "...#." },
                new[] { ".#...", ".###.", "..##.", "...##", "....#" },
                new[] { "..#..", "..#..", "#####", ".###.", "..#.." },
                new[] { "....#", "..###", "###..", ".#...", "....." },
                new[] { ".###.", "####.", "###..", ".##..", "..#.." },
                new[] { ".....", "..#..", ".###.", "..##.", "....." }
            };
            var texture = new Texture2D(cell * masks.Length, cell, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[texture.width * cell];
            for (int i = 0; i < masks.Length; i++)
                for (int y = 0; y < 5; y++)
                    for (int x = 0; x < 5; x++)
                        if (masks[i][y][x] == '#')
                            pixels[(6 - y) * texture.width + i * cell + x + 2] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            sprites = new Sprite[masks.Length];
            for (int i = 0; i < sprites.Length; i++)
                sprites[i] = Sprite.Create(texture, new Rect(i * cell + 2, 2f, 5f, 5f),
                    new Vector2(.5f, .5f), 5f, 0, SpriteMeshType.FullRect);
            return texture;
        }

        private void DrawMote(Particle mote, Vector2 position, float alpha, float size, float highlight,
            Vector2 trail = default, Color? tint = null)
        {
            mote.Renderer.enabled = alpha > .01f;
            if (!mote.Renderer.enabled) return;
            float width = mote.Size * size;
            float angle = trail.sqrMagnitude > .0001f ? Mathf.Atan2(trail.y, trail.x) * Mathf.Rad2Deg : 0f;
            mote.Renderer.transform.SetPositionAndRotation(OnActorPlane(position - trail * .4f),
                Quaternion.Euler(0f, 0f, angle));
            mote.Renderer.transform.localScale = new Vector3(width + trail.magnitude * .76f, width, 1f);
            float tone = Mathf.Clamp01(mote.Tone * .77f + highlight);
            Color color = tone < .36f
                ? Color.Lerp(_palette.Shadow, _palette.Body, tone / .36f)
                : Color.Lerp(_palette.Body, _palette.Highlight, (tone - .36f) / .64f);
            mote.Renderer.color = WithAlpha(tint ?? color, alpha);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
        }

        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

        private void ShowGameplay()
        {
            if (_gameplayShown) return;
            _gameplayShown = true;
            if (_actors != null) _actors.gameObject.SetActive(false);
            if (_player != null)
            {
                _player.position = _playerStart;
                Vector3 current = _player.transform.position;
                _player.transform.position = new Vector3(_playerStart.x, _playerStart.y, current.z);
                Physics2D.SyncTransforms();
            }
            if (_camera != null)
            {
                _camera.transform.position = _cameraStart;
                _camera.orthographicSize = _sizeStart;
            }
            for (int i = 0; i < _playerRenderers.Length; i++)
                if (_playerRenderers[i] != null)
                    _playerRenderers[i].forceRenderingOff = _playerRenderingWasOff[i];
            if (_hud != null) _hud.enabled = _hudWasEnabled;
        }

        public void Dispose()
        {
            ShowGameplay();
            if (_root != null)
            {
                _root.SetActive(false);
                Object.Destroy(_root);
            }
            if (_overlay != null)
            {
                _overlay.SetActive(false);
                Object.Destroy(_overlay);
            }
            if (_blessingHaloSprite != null)
            {
                Object.Destroy(_blessingHaloSprite.texture);
                Object.Destroy(_blessingHaloSprite);
            }
            if (_blessingRingSprite != null)
            {
                Object.Destroy(_blessingRingSprite.texture);
                Object.Destroy(_blessingRingSprite);
            }
            if (_blessingLightMaterial != null) Object.Destroy(_blessingLightMaterial);
            foreach (Sprite shape in _particleShapes) Object.Destroy(shape);
            if (_particleAtlas != null) Object.Destroy(_particleAtlas);
        }
    }
}
