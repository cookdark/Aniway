namespace AniWay
{
    /// <summary>설정 창을 한 번 여는 동안의 규칙(Unity 없이 시험할 수 있게 화면과 나눴다).
    /// 열 때 값을 기억해 두고 → 바꾸는 값은 Editing에 → 취소면 연 직전 값, 확인이면 Editing을 저장한다.</summary>
    public class SettingsSession
    {
        readonly SettingsValues _defaults;

        public SettingsSession(SettingsValues opened, SettingsValues defaults)
        {
            Opened = opened;
            Editing = opened;
            _defaults = defaults;
        }

        /// <summary>창을 연 직전의 값. 취소하면 이 값으로 되돌린다.</summary>
        public SettingsValues Opened { get; }
        /// <summary>지금 창에서 바꾸고 있는 값. 바꾸는 즉시 화면·소리에 반영한다.</summary>
        public SettingsValues Editing { get; set; }

        /// <summary>설정 초기화: 기본값으로 바꾼다. 확인을 눌러야 저장된다.</summary>
        public void ResetToDefaults() => Editing = _defaults;
    }
}
