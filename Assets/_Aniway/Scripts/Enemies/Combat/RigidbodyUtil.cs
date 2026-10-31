using UnityEngine;

namespace AniWay
{
    /// <summary>Rigidbody2D 도우미. Unity 6에서 속도 속성 이름이 velocity → linearVelocity로 바뀌어서 한 곳에서만 처리한다.</summary>
    public static class RigidbodyUtil
    {
        public static void SetVelocity(Rigidbody2D rb, Vector2 v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }
    }
}
