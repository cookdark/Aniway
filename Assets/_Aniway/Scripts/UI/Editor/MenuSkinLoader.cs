using System.IO;
using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>그림 목록(MenuSkin) 에셋을 불러오거나 처음 한 번 만들고, 빈 칸을 UI/Sprites/Start 폴더의 같은 이름 그림으로 채운다. 에디터 전용.
    /// Inspector에서 직접 넣은 그림은 그대로 둔다. 설정 창 그림은 Start/Settings, 버프 선택 창은 Game/Buff, 일시정지 창은 Game/Pause 폴더에 있다.</summary>
    static class MenuSkinLoader
    {
        const string SkinPath = "Assets/_Aniway/ScriptableObjects/UI/MenuSkin.asset";
        public const string Settings = "Settings/";
        public const string BuffFolder = StartArtImporter.GameFolder + "Buff/";
        public const string PauseFolder = StartArtImporter.GameFolder + "Pause/";
        public const string FarewellFolder = StartArtImporter.GameFolder + "Farewell/";

        public static MenuSkin LoadOrCreate()
        {
            var skin = AssetDatabase.LoadAssetAtPath<MenuSkin>(SkinPath);
            if (skin == null)
            {
                EnemyTestPrefabBuilder.EnsureFolder(Path.GetDirectoryName(SkinPath).Replace('\\', '/'));
                skin = ScriptableObject.CreateInstance<MenuSkin>();
                AssetDatabase.CreateAsset(skin, SkinPath);
            }
            bool changed = Fill(ref skin.TitleBackground, "title_bg");
            changed |= Fill(ref skin.TitlePanel, "title_panel");
            changed |= Fill(ref skin.ButtonNormal, "button_normal");
            changed |= Fill(ref skin.ButtonHover, "button_hover");
            changed |= Fill(ref skin.ButtonPressed, "button_pressed");
            changed |= Fill(ref skin.CardNormal, "card_normal");
            changed |= Fill(ref skin.CardSelected, "card_selected");
            changed |= Fill(ref skin.CardCorrupted, "card_corrupted");
            changed |= Fill(ref skin.CardHover, "card_hover");
            changed |= Fill(ref skin.CardBadge, "badge_round");
            changed |= FillSettings(skin);
            changed |= FillAt(ref skin.BuffTitle, BuffFolder + "buff_title");
            changed |= FillAt(ref skin.BuffCardNormal, BuffFolder + "buff_card_normal");
            changed |= FillAt(ref skin.BuffCardSelected, BuffFolder + "buff_card_selected");
            changed |= FillAt(ref skin.RecommendFrame, BuffFolder + "rec_frame");
            changed |= FillAt(ref skin.PausePanel, PauseFolder + "pause_panel");
            changed |= FillFarewell(skin);
            if (changed)
            {
                EditorUtility.SetDirty(skin);
                AssetDatabase.SaveAssetIfDirty(skin);
            }
            return skin;
        }

        static bool FillSettings(MenuSkin skin)
        {
            bool changed = Fill(ref skin.SettingsWindow, Settings + "settings_window");
            changed |= Fill(ref skin.TabSoundNormal, Settings + "tab_sound_normal");
            changed |= Fill(ref skin.TabSoundSelected, Settings + "tab_sound_selected");
            changed |= Fill(ref skin.TabScreenNormal, Settings + "tab_screen_normal");
            changed |= Fill(ref skin.TabScreenSelected, Settings + "tab_screen_selected");
            changed |= Fill(ref skin.TabKeysNormal, Settings + "tab_keys_normal");
            changed |= Fill(ref skin.TabKeysSelected, Settings + "tab_keys_selected");
            changed |= Fill(ref skin.ContentSound, Settings + "content_sound");
            changed |= Fill(ref skin.ContentScreen, Settings + "content_screen");
            changed |= Fill(ref skin.ContentKeys, Settings + "content_keys");
            changed |= Fill(ref skin.SmallButton, Settings + "small_button");
            changed |= Fill(ref skin.KeyButton, Settings + "key_button");
            changed |= Fill(ref skin.ToggleOn, Settings + "toggle_on");
            changed |= Fill(ref skin.ToggleOff, Settings + "toggle_off");
            changed |= Fill(ref skin.BottomButton, Settings + "bottom_button");
            changed |= Fill(ref skin.BottomButtonBig, Settings + "bottom_button_big");
            changed |= Fill(ref skin.MouseLeft, Settings + "icon_mouse_left");
            changed |= Fill(ref skin.MouseRight, Settings + "icon_mouse_right");
            return changed;
        }

        static bool FillFarewell(MenuSkin skin)
        {
            const string F = FarewellFolder;
            bool changed = FillAt(ref skin.FarewellFrame, F + "farewell_frame");
            changed |= FillAt(ref skin.FarewellSlotNormal, F + "farewell_slot_normal");
            changed |= FillAt(ref skin.FarewellSlotSelected, F + "farewell_slot_selected");
            changed |= FillAt(ref skin.FarewellBadge, F + "farewell_badge");
            changed |= FillAt(ref skin.FarewellBarHp, F + "farewell_bar_hp");
            changed |= FillAt(ref skin.FarewellBarHunger, F + "farewell_bar_hunger");
            changed |= FillAt(ref skin.FarewellDevourNormal, F + "farewell_devour_normal");
            changed |= FillAt(ref skin.FarewellDevourSelected, F + "farewell_devour_selected");
            changed |= FillAt(ref skin.FarewellReturnNormal, F + "farewell_return_normal");
            changed |= FillAt(ref skin.FarewellReturnSelected, F + "farewell_return_selected");
            changed |= FillAt(ref skin.FarewellPillDevour, F + "farewell_pill_devour");
            changed |= FillAt(ref skin.FarewellPillReturn, F + "farewell_pill_return");
            changed |= FillAt(ref skin.FarewellPlus, F + "farewell_plus");
            changed |= FillAt(ref skin.FarewellWarning, F + "farewell_warning");
            changed |= FillAt(ref skin.FarewellConfirm, F + "farewell_confirm_normal");
            changed |= FillAt(ref skin.FarewellConfirmPressed, F + "farewell_confirm_pressed");
            changed |= FillAt(ref skin.FarewellBlessing, F + "Icons/icon_blessing");
            return changed;
        }

        static bool Fill(ref Sprite slot, string file) => FillAt(ref slot, StartArtImporter.Folder + file);

        // path: 확장자 뺀 전체 경로
        static bool FillAt(ref Sprite slot, string path)
        {
            if (slot != null) return false;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path + ".png");
            if (sprite == null) return false;
            slot = sprite;
            return true;
        }
    }
}
