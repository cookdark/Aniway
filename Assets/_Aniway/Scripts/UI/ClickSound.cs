using UnityEngine;

namespace AniWay
{
    /// <summary>버튼 클릭 소리(SFR-039). 화면 전환 오브젝트와 같이 씬이 바뀌어도 남는다 → 씬을 넘기는 버튼을 눌러도 소리가 끊기지 않는다.
    /// 소리 파일은 MenuData에서 바꾸고, 이 오브젝트의 AudioSource는 믹서의 효과음 그룹으로 나간다.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class ClickSound : MonoBehaviour
    {
        [SerializeField] MenuData _data;

        static ClickSound _instance;
        AudioSource _source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        void Awake()
        {
            _source = GetComponent<AudioSource>();
            if (_instance == null) _instance = this;   // 겹친 것은 SceneFader가 오브젝트째 지운다
        }

        public static void Play()
        {
            if (_instance == null || _instance._data.ClickSound == null) return;
            _instance._source.PlayOneShot(_instance._data.ClickSound);
        }
    }
}
