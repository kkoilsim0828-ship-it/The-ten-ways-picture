using UnityEngine;

namespace OxSearch.Prototype
{
    /// <summary>
    /// 장면(Scene)을 따로 꾸미지 않아도 되도록, 재생을 누르면 시제품 전체를 코드로 만든다.
    /// 아무 빈 장면에서 Play만 누르면 1장이 시작된다.
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Start()
        {
            if (PrototypeApp.Instance != null) return;
            var go = new GameObject("PrototypeApp");
            go.AddComponent<PrototypeApp>();
        }
    }
}
