using TMPro;
using UnityEngine;
using UnityEngine.Video;

namespace AniWay
{
    /// <summary>컷씬 목록: 영상·음량·끝에 띄울 제목과 한 줄. 에셋 하나를 Resources에서 읽는다 — 메뉴 AniWay → 컷씬 데이터 만들기.
    /// 영상 파일을 같은 이름으로 덮어쓰면 연결이 그대로라, 다시 뽑은 영상도 이 데이터를 고치지 않고 바뀐다.
    /// 스테이지 사이 컷씬은 칸(Entries)을 하나 더하고 그 이름으로 CutscenePlayer.Play를 부르면 된다.</summary>
    [CreateAssetMenu(menuName = "AniWay/컷씬 데이터", fileName = ResourceName)]
    public class CutsceneData : ScriptableObject
    {
        public const string ResourceName = "CutsceneData";
        public const string Opening = "Opening";
        static readonly string[] Endings = { "Ending_NewHome", "Ending_Together", "Ending_Reclaimed" };

        [System.Serializable]
        public class Entry
        {
            [Tooltip("코드가 찾는 이름(Opening, Ending_NewHome …)")]
            public string Id;
            public VideoClip Clip;
            [Tooltip("이 영상 소리 크기(0~1, 시험값). 영상마다 원래 크기가 달라서 맞춘다. 설정의 마스터·배경음 음량이 위에 곱해진다")]
            [Range(0f, 1f)] public float Volume = 1f;
            [Tooltip("멈출 시각(초). 이때 영상을 멈춰 장면이 보이는 채로 끝낸다(그 뒤 검은 부분은 안 튼다). 0이면 영상 끝까지. 다시 뽑은 영상은 이 숫자만 바꾼다")]
            [Min(0f)] public float StopAt;
            [Tooltip("영상 끝에 띄울 제목(엔딩 이름). 비우면 글자 없이 끝난다")]
            public string Title;
            [Tooltip("제목 아래 한 줄")]
            [TextArea] public string Line;
        }

        public Entry[] Entries = new Entry[0];
        [Tooltip("제목·한 줄·건너뛰기 안내 글꼴(한글이 있는 글꼴)")]
        public TMP_FontAsset Font;
        [Tooltip("시작하고 이 시간(초)이 지나야 건너뛰기를 받는다")]
        public float SkipDelay = 1f;
        [Tooltip("영상이 끝나기 이 시간(초) 전부터 제목·한 줄을 띄운다")]
        public float TitleLead = 2f;
        [Tooltip("영상이 끝난 장면에 제목과 함께 머무는 시간(초)")]
        public float TitleHold = 2f;
        [Tooltip("닫을 때 옅어지는 시간(초)")]
        public float FadeOutSeconds = 0.3f;

        /// <summary>씨앗 수에 맞는 엔딩 이름: 0개 새로 지은 집 · 1~2개 함께 사는 집 · 3개 되찾은 집(결과 화면과 같은 나눔).</summary>
        public static string EndingFor(int seeds) => Endings[seeds <= 0 ? 0 : seeds >= 3 ? 2 : 1];

        public Entry Find(string id)
        {
            foreach (Entry entry in Entries)
                if (entry != null && entry.Id == id) return entry;
            return null;
        }

        static CutsceneData _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _loaded = null;

        /// <summary>데이터 에셋. 없으면 경고 한 번 뒤 null(컷씬 없이 바로 넘어간다).</summary>
        public static CutsceneData Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<CutsceneData>(ResourceName);
            if (_loaded == null) Debug.LogWarning("[컷씬] CutsceneData 에셋이 없다. 메뉴 AniWay → 컷씬 데이터 만들기를 한 번 누른다(지금은 영상 없이 넘어간다)");
            return _loaded;
        }
    }
}
