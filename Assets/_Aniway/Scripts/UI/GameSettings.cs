using UnityEngine;

namespace AniWay
{
    /// <summary>설정 저장·불러오기(PlayerPrefs — 게임을 껐다 켜도 남는 작은 저장소)와 화면·소리에 적용하기.</summary>
    public static class GameSettings
    {
        const string Prefix = "AniWay.Settings.";
        const float MinDecibels = -80f;   // 믹서에서 소리가 안 들리는 값

        private static bool? _appliedShowPlayTime;
        public static bool ShowPlayTime => _appliedShowPlayTime ?? PlayerPrefs.GetInt(Prefix + "ShowPlayTime", 0) == 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntime() => _appliedShowPlayTime = null;

        public static SettingsValues Load(MenuData data)
        {
            SettingsValues defaults = SettingsValues.Defaults(data);
            return new SettingsValues
            {
                Master = PlayerPrefs.GetFloat(Prefix + "Master", defaults.Master),
                Sfx = PlayerPrefs.GetFloat(Prefix + "Sfx", defaults.Sfx),
                Bgm = PlayerPrefs.GetFloat(Prefix + "Bgm", defaults.Bgm),
                Resolution = ClampResolution(PlayerPrefs.GetInt(Prefix + "Resolution", defaults.Resolution), data),
                Fullscreen = PlayerPrefs.GetInt(Prefix + "Fullscreen", defaults.Fullscreen ? 1 : 0) == 1,
                ShowPlayTime = PlayerPrefs.GetInt(Prefix + "ShowPlayTime", 0) == 1,
            };
        }

        public static void Save(SettingsValues values)
        {
            PlayerPrefs.SetFloat(Prefix + "Master", values.Master);
            PlayerPrefs.SetFloat(Prefix + "Sfx", values.Sfx);
            PlayerPrefs.SetFloat(Prefix + "Bgm", values.Bgm);
            PlayerPrefs.SetInt(Prefix + "Resolution", values.Resolution);
            PlayerPrefs.SetInt(Prefix + "Fullscreen", values.Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "ShowPlayTime", values.ShowPlayTime ? 1 : 0);
            _appliedShowPlayTime = values.ShowPlayTime;
            PlayerPrefs.Save();
        }

        /// <summary>값을 바로 반영한다. 소리는 믹서의 공개 칸, 화면은 해상도·전체 화면.
        /// 전체 화면은 테두리 없는 전체 화면(FullScreenWindow)이라, 화면 비율이 16:9가 아니면 Unity가 검은 띠를 붙인다.</summary>
        public static void Apply(SettingsValues values, MenuData data)
        {
            _appliedShowPlayTime = values.ShowPlayTime;
            if (data.Mixer != null)
            {
                data.Mixer.SetFloat(data.MasterParameter, ToDecibels(values.Master));
                data.Mixer.SetFloat(data.SfxParameter, ToDecibels(values.Sfx));
                data.Mixer.SetFloat(data.BgmParameter, ToDecibels(values.Bgm));
            }
            Vector2Int size = data.Resolutions[ClampResolution(values.Resolution, data)];
            FullScreenMode mode = values.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            // 같은 값이면 다시 부르지 않는다(화면이 한 번 깜빡이는 것을 막는다)
            if (Screen.width == size.x && Screen.height == size.y && Screen.fullScreenMode == mode) return;
            Screen.SetResolution(size.x, size.y, mode);
        }

        public static int ClampResolution(int index, MenuData data) => Mathf.Clamp(index, 0, data.Resolutions.Length - 1);

        // 막대 값(0~1)을 믹서의 데시벨로. 소리 크기는 로그로 느끼므로 20 × log10을 쓴다. 예: 0.5 → 약 −6dB
        static float ToDecibels(float volume) => volume <= 0.0001f ? MinDecibels : Mathf.Max(MinDecibels, 20f * Mathf.Log10(volume));
    }
}
