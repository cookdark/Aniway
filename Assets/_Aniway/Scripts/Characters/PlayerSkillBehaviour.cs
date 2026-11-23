using UnityEngine;

namespace AniWay
{
    // 개별 스킬은 동작만 제공합니다. 입력·비용·재사용 대기는 컨트롤러가 맡습니다.
    public abstract class PlayerSkillBehaviour : MonoBehaviour
    {
        protected PlayerSkillHitContext HitContext { get; private set; }
        internal Element CastElement => HitContext?.CastElement ?? Element.None;
        private AnimalFxData _previewPalette;

        internal Color AreaColor(Element nativeElement, Color fallback)
        {
            if (_previewPalette == null) _previewPalette = AnimalFxData.Load();
            Element element = CastElement != Element.None ? CastElement : nativeElement;
            return _previewPalette != null ? _previewPalette.DashColor(element) : fallback;
        }
        internal void SetHitContext(PlayerSkillHitContext context) => HitContext = context;
        public virtual bool IsBusy => false;
        public virtual bool AllowsDashCancel => false;
        public virtual void CancelForDash() { }
        public virtual bool TryHandleReinput() => false;
        public abstract string SkillId { get; }
        public abstract float Cooldown { get; }
        public abstract float SatietyCost { get; }
        public abstract bool CanUse(Vector2 targetPosition);
        public abstract bool TryUse(Vector2 targetPosition);
    }
}
