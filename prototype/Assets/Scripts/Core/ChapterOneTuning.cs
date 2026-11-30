using System;

namespace OxSearch.Core
{
    /// <summary>1장 B안 안내(노파 한마디) 사용 여부.</summary>
    public enum HintVariant
    {
        A_None,
        B_Elder
    }

    /// <summary>기력이 0이 된 뒤 스와이프했을 때의 반응.</summary>
    public enum ExhaustedSwipeFeedback
    {
        Shake,
        None
    }

    /// <summary>
    /// 1장 판정 값. 시제품기획서 2-1절의 시작값을 기본값으로 둔다.
    /// 시험 진행자 설정 화면에서 바꿀 수 있도록 모든 값은 public 필드다.
    /// </summary>
    [Serializable]
    public sealed class ChapterOneTuning
    {
        /// <summary>기력 총량(스와이프 횟수). 조정 범위 20~80.</summary>
        public int staminaSwipes = 40;

        /// <summary>기력 0 이후 손대지 않고 기다려야 하는 시간(초). 조정 범위 10~40.</summary>
        public float waitSeconds = 20f;

        /// <summary>A안: 안내 없음 / B안: 노파 한마디.</summary>
        public HintVariant hintVariant = HintVariant.A_None;

        /// <summary>B안에서 대기를 몇 번 깨뜨리면 노파가 나타나는지.</summary>
        public int hintAfterBreaks = 3;

        /// <summary>B안 노파 대사.</summary>
        public string hintLine = "앉은 김에 쉬어라";

        /// <summary>기력 0 이후 스와이프 반응.</summary>
        public ExhaustedSwipeFeedback exhaustedSwipeFeedback = ExhaustedSwipeFeedback.Shake;

        /// <summary>찾는 동안 소의 존재를 알리는 약한 진동 간격(초). 0이면 끔.</summary>
        public float presencePulseInterval = 12f;

        /// <summary>존재 진동 세기(0~1).</summary>
        public float presencePulseIntensity = 0.2f;

        /// <summary>대기 진행 표시(원 테두리가 천천히 밝아짐) 사용 여부. 시험 B안.</summary>
        public bool waitProgressGlow = false;

        public ChapterOneTuning Clone()
        {
            return (ChapterOneTuning)MemberwiseClone();
        }

        /// <summary>값이 쓸 수 없는 범위면 예외를 던진다.</summary>
        public void Validate()
        {
            if (staminaSwipes < 1) throw new ArgumentOutOfRangeException(nameof(staminaSwipes), "1 이상이어야 합니다.");
            if (!(waitSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(waitSeconds), "0보다 커야 합니다.");
            if (hintAfterBreaks < 1) throw new ArgumentOutOfRangeException(nameof(hintAfterBreaks), "1 이상이어야 합니다.");
            if (presencePulseInterval < 0f) throw new ArgumentOutOfRangeException(nameof(presencePulseInterval), "0 이상이어야 합니다.");
            if (presencePulseIntensity < 0f || presencePulseIntensity > 1f) throw new ArgumentOutOfRangeException(nameof(presencePulseIntensity), "0~1 사이여야 합니다.");
        }
    }
}
