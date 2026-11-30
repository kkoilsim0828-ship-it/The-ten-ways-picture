using System;

namespace OxSearch.Core
{
    /// <summary>
    /// 4장 판정 값. 시제품기획서 2-2절의 시작값을 기본값으로 둔다.
    /// </summary>
    [Serializable]
    public sealed class ChapterFourTuning
    {
        /// <summary>소의 힘 = 플레이어 힘 × 이 값. 1보다 커야 하며 클수록 빨리 끌려간다. 조정 범위 1.1~2.0.</summary>
        public float oxForceMultiplier = 1.3f;

        /// <summary>손을 뗐을 때도 소가 끄는 힘(0이면 손을 떼는 즉시 멈춤). 조정 범위 0~0.5.</summary>
        public float idleOxForce = 0f;

        /// <summary>손을 떼고 이 시간(초)이 지나야 "손 뗌"으로 인정. 조정 범위 0.5~3.</summary>
        public float releaseAcceptSeconds = 1.5f;

        /// <summary>소가 돌아본 뒤, 이 시간(초) 더 손대지 않으면 소가 다가와 성공. 조정 범위 1~5.</summary>
        public float approachHoldSeconds = 2f;

        /// <summary>
        /// 기준 배율(1.3)에서 최대 힘으로 계속 당길 때 원 가장자리까지 끌려가는 시간(초). 조정 범위 5~15.
        /// 연타는 손가락이 떨어지는 순간이 섞이므로 실제로는 이보다 조금 길어진다.
        /// </summary>
        public float dragToEdgeSeconds = 8f;

        /// <summary>이 연타 속도(초당 탭 수)에서 플레이어 힘이 최대(1)가 된다.</summary>
        public float referenceTapsPerSecond = 6f;

        /// <summary>연타 없이 누르고만 있을 때의 힘(0~1).</summary>
        public float holdEffort = 0.4f;

        /// <summary>진동 최대 세기(0~1). 실제 세기 = 최대 세기 × 플레이어 힘.</summary>
        public float maxHapticIntensity = 1f;

        /// <summary>가장자리에 닿은 뒤 "구름 속으로" 화면을 보여 주는 시간(초).</summary>
        public float cloudSeconds = 2f;

        public ChapterFourTuning Clone()
        {
            return (ChapterFourTuning)MemberwiseClone();
        }

        public void Validate()
        {
            if (!(oxForceMultiplier > 1f)) throw new ArgumentOutOfRangeException(nameof(oxForceMultiplier), "1보다 커야 합니다(소가 항상 더 셈).");
            if (idleOxForce < 0f) throw new ArgumentOutOfRangeException(nameof(idleOxForce), "0 이상이어야 합니다.");
            if (!(releaseAcceptSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(releaseAcceptSeconds), "0보다 커야 합니다.");
            if (!(approachHoldSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(approachHoldSeconds), "0보다 커야 합니다.");
            if (!(dragToEdgeSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(dragToEdgeSeconds), "0보다 커야 합니다.");
            if (!(referenceTapsPerSecond > 0f)) throw new ArgumentOutOfRangeException(nameof(referenceTapsPerSecond), "0보다 커야 합니다.");
            if (holdEffort < 0f || holdEffort > 1f) throw new ArgumentOutOfRangeException(nameof(holdEffort), "0~1 사이여야 합니다.");
            if (maxHapticIntensity < 0f || maxHapticIntensity > 1f) throw new ArgumentOutOfRangeException(nameof(maxHapticIntensity), "0~1 사이여야 합니다.");
            if (cloudSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(cloudSeconds), "0 이상이어야 합니다.");
        }
    }
}
