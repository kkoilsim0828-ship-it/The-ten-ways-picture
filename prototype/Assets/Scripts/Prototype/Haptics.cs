using UnityEngine;

namespace OxSearch.Prototype
{
    /// <summary>
    /// 진동. 시제품 단계의 임시 구현이다.
    /// - 안드로이드: VibrationEffect.createOneShot(세기 1~255)으로 세기를 조절한다(안드로이드 8 이상).
    ///   실패하면 기본 진동(Handheld.Vibrate)으로 대신한다.
    /// - iOS: Unity 기본 기능으로는 세기를 조절할 수 없어 기본 진동만 낸다.
    ///   시험 전에 Core Haptics를 쓰는 플러그인으로 바꿔야 한다(시제품기획서 6절).
    /// - 에디터: 콘솔에 기록만 한다.
    /// </summary>
    public static class Haptics
    {
        public static void Play(float intensity, int durationMs = 40)
        {
            if (intensity <= 0f) return;

#if UNITY_ANDROID && !UNITY_EDITOR
            if (!TryAndroidOneShot(intensity, durationMs)) Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#else
            Debug.Log("[haptic] intensity=" + intensity.ToString("0.00") + " duration=" + durationMs + "ms");
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static bool TryAndroidOneShot(float intensity, int durationMs)
        {
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                {
                    if (vibrator == null) return false;
                    int amplitude = Mathf.Clamp(Mathf.RoundToInt(intensity * 255f), 1, 255);
                    using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", (long)durationMs, amplitude))
                    {
                        vibrator.Call("vibrate", effect);
                    }
                    return true;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("세기 조절 진동 실패, 기본 진동으로 대신함: " + e.Message);
                return false;
            }
        }
#endif
    }
}
