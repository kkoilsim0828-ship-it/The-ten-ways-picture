using System;

namespace OxSearch.Core
{
    /// <summary>
    /// 8장 판정 값. 시제품기획서 2-3절의 시작값을 기본값으로 둔다.
    /// </summary>
    [Serializable]
    public sealed class ChapterEightTuning
    {
        /// <summary>아무것도 하지 않고 기다려야 하는 시간(초). 확정 결정 E. 조정 범위 30~120.</summary>
        public float waitSeconds = 60f;

        /// <summary>새가 꽃을 물고 날아오는 간격(초). 조정 범위 10~30.</summary>
        public float birdIntervalSeconds = 15f;

        /// <summary>새가 원 안에 머무는 시간(초). 이 안에 탭하지 않으면 그냥 날아간다.</summary>
        public float birdVisibleSeconds = 6f;

        /// <summary>꽃을 탭했을 때 꽃이 퍼져 있는 시간(초). 끝나면 대기를 처음부터 다시 센다. 조정 범위 5~15.</summary>
        public float bloomSeconds = 10f;

        /// <summary>"휴대폰을 내려놓아도 됩니다" 문구를 쓸지.</summary>
        public bool putDownMessageEnabled = true;

        /// <summary>대기가 이 시간(초)만큼 이어졌을 때 문구를 한 번 띄운다. 조정 범위 10~40.</summary>
        public float putDownMessageAfterSeconds = 20f;

        public ChapterEightTuning Clone()
        {
            return (ChapterEightTuning)MemberwiseClone();
        }

        public void Validate()
        {
            if (!(waitSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(waitSeconds), "0보다 커야 합니다.");
            if (!(birdIntervalSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(birdIntervalSeconds), "0보다 커야 합니다.");
            if (!(birdVisibleSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(birdVisibleSeconds), "0보다 커야 합니다.");
            if (!(bloomSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(bloomSeconds), "0보다 커야 합니다.");
            if (putDownMessageAfterSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(putDownMessageAfterSeconds), "0 이상이어야 합니다.");
        }
    }
}
