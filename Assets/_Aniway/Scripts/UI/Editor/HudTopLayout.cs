using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>HUD 위쪽·가운데 부품을 만들고 StageHudProgress·StageHudCombat 칸에 잇는다(에디터 전용).
    /// 위 왼쪽 여정·시간, 위 오른쪽 방 진행, 가운데 위 웨이브 판·보스 막대·기둥, 화면 가운데 방 이름 띠·정화 게이지·Tab 요약, 네 가장자리 화면 밖 적 화살표.
    /// 자리는 시안(보스방·웨이브 화면)에서 잰 거리 × 0.8(HUD 단위)이고, 붙인 곳(모서리)에서 부품 가운데까지다. 값을 바꾸면 메뉴를 다시 누른다.</summary>
    static class HudTopLayout
    {
        // 위 왼쪽 — 여정 판, 원 3개(판 가운데 기준), 시간 판(여정 판 왼쪽 아래 기준)
        static readonly Vector2 JourneyAt = new Vector2(155.6f, -115.6f);
        static readonly float[] JourneyX = { -14.8f, 39.6f, 94f };
        const float JourneyY = -2f;
        // 위 오른쪽 — 방 진행 판(제목 + 방 아이콘, 판 가운데 기준)
        static readonly Vector2 ProgressAt = new Vector2(-194.8f, -118.4f);
        const float LocationY = 17.6f, RoomY = -14.4f, RoomSpacing = 64f;
        // 가운데 위 — 웨이브 판, 보스 막대(빨간 막대·이름은 틀 가운데 기준), 기둥 판(보스 틀 가운데 기준)
        static readonly Vector2 WaveAt = new Vector2(0f, -118f);
        const float WaveTitleY = 28.4f, WaveDetailY = -24f;
        static readonly Vector2 BossAt = new Vector2(0f, -101.6f);
        // 빨간 막대가 HP 100%일 때 틀의 홈(틀 그림 x 59~1157)을 꽉 채우게. 홈은 틀 그림 가운데보다 7px 오른쪽에 있고(그림 양옆 투명 여백 44·29),
        // 막대 그림은 오른쪽 끝 10px이 투명하다(906px 중 896px) → 칸 너비 = 1098 × 906/896 = 1110px, 칸 가운데는 틀 가운데보다 13px 오른쪽(모두 ×0.8)
        static readonly Vector2 BossFillAt = new Vector2(10.5f, -24.4f), BossFillSize = new Vector2(888.2f, 42.4f);
        const float BossNameY = 30.4f;
        static readonly Vector2 PillarsAt = new Vector2(0f, -95.6f);
        static readonly float[] PillarX = { -42.4f, 0f, 42.4f };
        const float PillarY = -3.6f;
        // 화면 가운데 — 방 이름 띠(시안대로 거의 가운데, 시험값), 정화 게이지·Tab 요약(예전 자리)
        static readonly Vector2 BannerAt = new Vector2(0f, 7f);
        static readonly Vector2 PurifyAt = new Vector2(0f, -225f);
        // 화면 밖 적 화살표: 화면 끝에서 화살표 가운데까지, 화살표 가운데에서 숫자 가운데까지
        const float ArrowEdge = 45.6f, CountGap = 30f, UpArrowY = -255f;
        static readonly Color CountRed = new Color(1f, 0.42f, 0.32f);   // 어두운 맵 위에서도 보이게 화살표보다 조금 밝은 빨강(시험값)

        public static void BuildProgress(Transform root, HudSkin skin, TMP_FontAsset font, SerializedObject progress)
        {
            Image journey = HudArt.Art(root, "Journey", skin.JourneyPanel, HudArt.TopLeft, JourneyAt, new Vector2(278f, 98f));
            // 프리팹에서 보이는 처음 모습은 시안처럼 씨앗·보석·지금(빈 원). 게임에서는 실제 결과로 바뀐다
            HudSkin.JourneyMark[] sample = { HudSkin.JourneyMark.Seed, HudSkin.JourneyMark.Gem, HudSkin.JourneyMark.Empty };
            var circles = new Image[JourneyX.Length];
            for (int i = 0; i < circles.Length; i++)
                circles[i] = HudArt.Child(journey.transform, "Stage" + (i + 1), skin.Journey(sample[i], i == 2), new Vector2(JourneyX[i], JourneyY), new Vector2(54f, 53f));

            Image timePlate = HudArt.Art(journey.transform, "RunTime", skin.TimePlate, HudArt.BottomLeft,
                new Vector2(4f, -7f), new Vector2(140f, 55f));
            timePlate.rectTransform.pivot = new Vector2(0f, 1f);
            timePlate.rectTransform.sizeDelta = new Vector2(140f, timePlate.rectTransform.sizeDelta.y);
            TMP_Text time = HudArt.Text(timePlate.transform, "Label", "00:00", font, 26f, Vector2.zero, timePlate.rectTransform.sizeDelta, false);

            Image plate = HudArt.Art(root, "RoomProgress", skin.ProgressPlate, HudArt.TopRight, ProgressAt, new Vector2(276f, 93f));
            HudArt.Child(plate.transform, "Line", skin.ProgressBar, new Vector2(0f, RoomY), new Vector2(191f, 6f));
            var rooms = new Image[StageHudProgress.RoomKinds.Length];   // 칸 수는 방 종류 목록에서(4칸 → x −96·−32·32·96, 선 길이 그대로)
            for (int i = 0; i < rooms.Length; i++)
                rooms[i] = HudArt.Child(plate.transform, "Room" + (i + 1), skin.Room(StageHudProgress.RoomKinds[i], i == rooms.Length - 1), new Vector2((i - (rooms.Length - 1) * 0.5f) * RoomSpacing, RoomY), new Vector2(33f, 32f));
            TMP_Text location = HudArt.Text(plate.transform, "Location", "1·실험실·시작", font, 20f, new Vector2(0f, LocationY), new Vector2(250f, 30f), false);

            var (summary, summaryText) = Summary(root, font);
            BuffCardLayout.SetArray(progress.FindProperty("_journey"), circles);
            BuffCardLayout.SetArray(progress.FindProperty("_rooms"), rooms);
            UiPrefabBuilder.Set(progress, "_skin", skin);
            UiPrefabBuilder.Set(progress, "_location", location);
            UiPrefabBuilder.Set(progress, "_time", time);
            UiPrefabBuilder.Set(progress, "_summary", summary);
            UiPrefabBuilder.Set(progress, "_summaryText", summaryText);
        }

        public static void BuildCombat(Transform root, HudSkin skin, TMP_FontAsset font, Sprite square, SerializedObject combat)
        {
            Image wave = HudArt.Art(root, "Wave", skin.WavePanel, HudArt.TopCenter, WaveAt, new Vector2(474f, 150f));
            TMP_Text waveTitle = HudArt.Text(wave.transform, "Title", "웨이브 1/2", font, 34f, new Vector2(0f, WaveTitleY), new Vector2(420f, 44f), true);
            TMP_Text waveDetail = HudArt.Text(wave.transform, "Detail", "남은 적 4 · 다음 웨이브 29초", font, 26f, new Vector2(0f, WaveDetailY), new Vector2(420f, 36f), true);

            Image boss = HudArt.Art(root, "Boss", skin.BossFrame, HudArt.TopCenter, BossAt, new Vector2(962f, 146f));
            Image fill = HudArt.Filled(HudArt.Child(boss.transform, "Fill", skin.BossFill, BossFillAt, BossFillSize), square, new Color(0.85f, 0.15f, 0.15f));
            fill.rectTransform.sizeDelta = BossFillSize;   // 막대 그림(906px)을 틀의 홈 너비까지 늘린다
            Image marker = HudArt.Art(fill.transform, "WeakMarker", skin.BossMarker, new Vector2(0.35f, 0.5f), Vector2.zero, new Vector2(4f, 50f));
            TMP_Text bossName = HudArt.Text(boss.transform, "Name", "보스 이름", font, 28f, new Vector2(0f, BossNameY), new Vector2(360f, 40f), true);
            Image pillarPanel = HudArt.Child(boss.transform, "Pillars", skin.PillarPanel, PillarsAt, new Vector2(160f, 66f));
            Image staggerFill = AddStaggerGauge(boss.transform, square);
            var pillars = new Image[PillarX.Length];
            for (int i = 0; i < pillars.Length; i++)
                pillars[i] = HudArt.Child(pillarPanel.transform, "Pillar" + (i + 1), skin.PillarOff, new Vector2(PillarX[i], PillarY), new Vector2(30f, 53f));

            Image banner = HudArt.Art(root, "Banner", skin.Banner, HudArt.Center, BannerAt, new Vector2(630f, 118f));
            TMP_Text bannerText = HudArt.Text(banner.transform, "Label", "연구원 보스 방", font, 56f, Vector2.zero, new Vector2(560f, 84f), true);
            bannerText.enableAutoSizing = true;   // '실험실 · 시작 방 · 오른쪽 출구로'처럼 긴 방 이름은 줄여서 한 줄에
            bannerText.fontSizeMin = 28f;
            bannerText.fontSizeMax = 56f;

            var (purify, purifyFill) = Purify(root, font, square);
            var (marks, counts) = Edges(root, skin, font);

            UiPrefabBuilder.Set(combat, "_skin", skin);
            UiPrefabBuilder.Set(combat, "_wavePanel", wave.gameObject);
            UiPrefabBuilder.Set(combat, "_waveTitle", waveTitle);
            UiPrefabBuilder.Set(combat, "_waveDetail", waveDetail);
            UiPrefabBuilder.Set(combat, "_bossPanel", boss.gameObject);
            UiPrefabBuilder.Set(combat, "_pillarPanel", pillarPanel.gameObject);
            UiPrefabBuilder.Set(combat, "_bossName", bossName);
            UiPrefabBuilder.Set(combat, "_bossFill", fill);
            UiPrefabBuilder.Set(combat, "_staggerFill", staggerFill);
            UiPrefabBuilder.Set(combat, "_weakMarker", marker.rectTransform);
            BuffCardLayout.SetArray(combat.FindProperty("_pillars"), pillars);
            UiPrefabBuilder.Set(combat, "_banner", banner.gameObject);
            UiPrefabBuilder.Set(combat, "_bannerText", bannerText);
            UiPrefabBuilder.Set(combat, "_purifyPanel", purify);
            UiPrefabBuilder.Set(combat, "_purifyFill", purifyFill);
            BuffCardLayout.SetArray(combat.FindProperty("_edgeMarks"), marks);
            BuffCardLayout.SetArray(combat.FindProperty("_edgeCounts"), counts);
            ShowSample(wave, boss, fill, pillars, skin);
        }

        internal static Image AddStaggerGauge(Transform boss, Sprite square)
        {
            var track = UiFactory.Box(boss, "StaggerGauge", new Vector2(BossFillAt.x, -55f),
                new Vector2(580f, 8f), new Color(0.13f, 0.09f, 0.04f, 0.92f));
            track.raycastTarget = false;
            var yellow = new Color(1f, 0.82f, 0.27f);
            var fill = UiFactory.Box(track.transform, "Fill", Vector2.zero, new Vector2(578f, 6f), yellow);
            fill.raycastTarget = false;
            HudArt.Filled(fill, square, yellow);
            fill.fillAmount = 1f;
            return fill;
        }

        static (GameObject panel, Image fill) Purify(Transform root, TMP_FontAsset font, Sprite square)
        {
            var panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HudSkinLoader.Folder + "hud_purification_panel.png");
            Image panel = UiFactory.Box(root, "Purification", PurifyAt, new Vector2(256f, 54f), panelSprite != null ? Color.white : HudArt.PanelBrown);
            panel.sprite = panelSprite;
            panel.raycastTarget = false;
            HudArt.Text(panel.transform, "Label", "정화 중", font, 22f, new Vector2(0f, 9f), new Vector2(232f, 28f), false);

            Image back = UiFactory.Box(panel.transform, "Progress", new Vector2(0f, -12f), new Vector2(232f, 10f), new Color(0.07f, 0.05f, 0.04f));
            back.raycastTarget = false;
            Image fill = UiFactory.Box(back.transform, "Fill", Vector2.zero, new Vector2(230f, 8f), Color.white);
            fill.raycastTarget = false;
            HudArt.Filled(fill, square, new Color(0.38f, 0.74f, 0.63f));
            return (panel.gameObject, fill);
        }

        // Tab 요약: 예전 창 그대로(판 색만 HUD 갈색으로). 정보창(습성·버프) 단계에서 다시 만든다
        static (GameObject panel, TMP_Text details) Summary(Transform root, TMP_FontAsset font)
        {
            Image panel = UiFactory.Box(root, "TabSummary", Vector2.zero, new Vector2(680f, 410f), HudArt.PanelBrown);
            panel.raycastTarget = false;
            HudArt.Text(panel.transform, "Title", "진행 요약", font, 36f, new Vector2(0f, 161.5f), new Vector2(630f, 59f), false);
            TMP_Text details = UiFactory.Label(panel.transform, "Details", "", font, 26f, new Vector2(0f, -26f), new Vector2(616f, 298f), TextAlignmentOptions.TopLeft, HudArt.TextWhite);
            panel.gameObject.SetActive(false);
            return (panel.gameObject, details);
        }

        // 화면 밖 적: 왼쪽·오른쪽·위·아래. 화살표 그림(오른쪽을 가리킴)을 방향마다 돌리고, 숫자는 화살표 옆에.
        // 왼쪽 화살표는 숫자를 오른쪽에('◀ 2'), 나머지는 왼쪽에('2 ▶', '1 ▲') — 위·아래 화살표 밑에 두면 숫자가 화살표와 겹친다
        static (GameObject[] marks, TMP_Text[] counts) Edges(Transform root, HudSkin skin, TMP_FontAsset font)
        {
            Vector2[] anchors = { HudArt.Left, HudArt.Right, HudArt.TopCenter, HudArt.BottomCenter };
            Vector2[] at = { new Vector2(ArrowEdge, 0f), new Vector2(-ArrowEdge, 0f), new Vector2(0f, UpArrowY), new Vector2(0f, ArrowEdge) };
            Vector2[] countSide = { Vector2.right, Vector2.left, Vector2.left, Vector2.left };
            float[] angle = { 180f, 0f, 90f, -90f };
            string[] names = { "OffscreenLeft", "OffscreenRight", "OffscreenUp", "OffscreenDown" };
            var marks = new GameObject[4];
            var counts = new TMP_Text[4];
            for (int i = 0; i < 4; i++)
            {
                RectTransform mark = HudArt.Group(root, names[i], anchors[i], at[i], new Vector2(40f, 44f));
                Image arrow = HudArt.Child(mark, "Arrow", skin.Arrow, Vector2.zero, new Vector2(37f, 42f));
                arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, angle[i]);
                counts[i] = HudArt.Text(mark, "Count", "2", font, 28f, countSide[i] * CountGap, new Vector2(40f, 36f), true);
                counts[i].color = CountRed;
                marks[i] = mark.gameObject;
                mark.gameObject.SetActive(i == 1);   // 프리팹에서는 시안처럼 오른쪽만 보이게(게임에서는 적 수대로)
            }
            return (marks, counts);
        }

        // 프리팹에서 보이는 처음 모습(보스방 시안처럼): 보스 막대 80%·기둥(다 참·빈·25%), 웨이브 판은 끔. 게임에서는 첫 프레임에 실제 상태로 바뀐다
        static void ShowSample(Image wave, Image boss, Image fill, Image[] pillars, HudSkin skin)
        {
            wave.gameObject.SetActive(false);
            boss.gameObject.SetActive(true);
            fill.fillAmount = 0.8f;
            float[] sample = { 1f, 0f, 0.25f };
            for (int i = 0; i < pillars.Length && i < sample.Length; i++) pillars[i].sprite = skin.Pillar(sample[i]);
        }
    }
}
