using UnityEngine;

namespace Firefighter
{
    internal enum FireClass { A, C, K }
    internal enum Equipment { Unselected, Powder, CarbonDioxide, WetChemical, Throwable }
    internal enum Verdict { Success, Reignite, OutOfAgent, Unsuitable, Dangerous, TimeUp, Evacuated, Missed }

    internal sealed class Scenario
    {
        public readonly string Title;
        public readonly string Subtitle;
        public readonly string Observation;
        public readonly string[] Clues;
        public readonly FireClass Class;
        public readonly bool ThrowPractice;

        public Scenario(string title, string subtitle, string observation, string clue1, string clue2,
            FireClass fireClass, bool throwPractice = false)
        {
            Title = title;
            Subtitle = subtitle;
            Observation = observation;
            Clues = new[] { clue1, clue2 };
            Class = fireClass;
            ThrowPractice = throwPractice;
        }
    }

    internal static class TrainingContent
    {
        public static readonly Scenario[] Scenarios =
        {
            new("과학실", "종이가 든 휴지통", "과학실 휴지통에서 불이 났어요.",
                "휴지통 안에 종이가 타고 있어요.", "전기가 흐르는 장치나 조리유는 없어요.", FireClass.A),
            new("컴퓨터실", "전원이 켜진 멀티탭", "컴퓨터 책상 아래에서 불이 났어요.",
                "멀티탭 표시등이 아직 켜져 있어요.", "컴퓨터 전원 케이블이 연결돼 있어요.", FireClass.C),
            new("축제 먹거리 부스", "튀김 냄비", "조리대 위 냄비에서 불이 났어요.",
                "냄비 안의 식용유 표면에 불이 붙었어요.", "튀김을 만들던 중 기름이 과열됐어요.", FireClass.K),
            new("투척 훈련", "A급 표시 제품 연습", "과학실의 작은 종이 화재를 가정한 투척 훈련이에요.",
                "종이에서 시작된 초기 화재예요.", "연습용 용기 라벨에 A급 적응 표시가 있어요.", FireClass.A, true)
        };

        public static readonly Equipment[] Tools =
            { Equipment.Powder, Equipment.CarbonDioxide, Equipment.WetChemical, Equipment.Throwable };

        public static string Name(Equipment tool) => tool switch
        {
            Equipment.Powder => "ABC 분말소화기",
            Equipment.CarbonDioxide => "CO₂ 소화기",
            Equipment.WetChemical => "K급 습식 소화기",
            Equipment.Throwable => "투척용 소화용구",
            _ => "소화용구 선택"
        };

        public static string Label(Equipment tool) => tool switch
        {
            Equipment.Powder => "△ A   □ B   ○ C",
            Equipment.CarbonDioxide => "□ B   ○ C",
            Equipment.WetChemical => "K  주방화재",
            Equipment.Throwable => "△ A  훈련용 라벨",
            _ => ""
        };

        public static string Mechanism(Equipment tool) => tool switch
        {
            Equipment.Powder => "분말이 연소를 이어가는 화학적 연쇄반응을 억제해요. ABC 분말은 타는 고체의 표면을 덮어 연소를 막는 데도 도움이 돼요.",
            Equipment.CarbonDioxide => "CO₂는 불꽃 주변의 산소 농도를 낮춰요. 방출될 때 냉각도 일어나므로 지정 손잡이를 잡아요. C 표시가 있는 제품은 전기화재에 쓸 수 있고, 밀폐 공간에서는 질식에 주의해요.",
            Equipment.WetChemical => "습식 약제가 뜨거운 기름과 반응하는 비누화로 표면에 막이 생겨요. 막은 산소 접촉을 줄이고, 약제는 기름을 식혀 재발화를 억제해요.",
            Equipment.Throwable => "이 훈련용 수계 제품은 용기가 깨지면서 약제가 퍼져 타는 종이를 식혀요. 적응 화재, 약제와 투척 방법은 제품별 표시를 확인해요.",
            _ => "불은 가연물, 산소, 충분한 열이 있어야 유지돼요. 소화약제마다 연소를 멈추게 하는 방식이 달라요."
        };

        public static string FireName(FireClass fireClass) => fireClass switch
        {
            FireClass.A => "A급 일반화재",
            FireClass.C => "C급 전기화재",
            _ => "K급 주방화재"
        };

        public static Verdict Match(FireClass fireClass, Equipment tool) => fireClass switch
        {
            FireClass.A when tool == Equipment.Powder || tool == Equipment.Throwable => Verdict.Success,
            FireClass.A when tool == Equipment.CarbonDioxide => Verdict.Reignite,
            FireClass.A => Verdict.Unsuitable,
            FireClass.C when tool == Equipment.CarbonDioxide || tool == Equipment.Powder => Verdict.Success,
            FireClass.C => Verdict.Dangerous,
            FireClass.K when tool == Equipment.WetChemical => Verdict.Success,
            FireClass.K when tool == Equipment.Throwable => Verdict.Dangerous,
            FireClass.K when tool == Equipment.CarbonDioxide => Verdict.Reignite,
            _ => Verdict.Unsuitable
        };

        public static string ResultTitle(Verdict verdict) => verdict switch
        {
            Verdict.Success => "진화 성공",
            Verdict.Reignite => "아쉬움 · 재발화",
            Verdict.OutOfAgent => "아쉬움 · 약제 소진",
            Verdict.Unsuitable => "다른 소화용구가 필요해요",
            Verdict.Dangerous => "위험 · 사용 중단",
            Verdict.TimeUp => "시간 종료 · 대피",
            Verdict.Evacuated => "안전한 대피",
            _ => "투척 위치를 확인해요"
        };

        public static string Explanation(Scenario scenario, Equipment tool, Verdict verdict) => verdict switch
        {
            Verdict.Evacuated => "불이 커지거나 연기가 많거나 퇴로가 불확실하면 바로 대피해요. 안전한 곳에서 119에 신고해요.",
            Verdict.TimeUp => "초기에 진화하기 어려우면 즉시 대피해요. 훈련 타이머는 실제 대피를 미룰 수 있는 시간을 뜻하지 않아요.",
            Verdict.OutOfAgent => "약제를 다 썼어요. 다시 연습할 때는 불꽃 아래에 약제가 닿는지 먼저 확인하세요.",
            Verdict.Missed => "용기가 목표 주변에 닿을 때 약제가 퍼져요. 실제 제품은 제품 설명에 따라 사용해요.",
            Verdict.Dangerous when scenario.Class == FireClass.C => "이 수계 약제는 C급 적응 표시가 없어 전원이 살아 있는 설비에 사용하면 감전 위험이 있어요.",
            Verdict.Dangerous => "뜨거운 조리유에 수계 약제가 닿으면 기름이 튀고 불이 번질 수 있어요. K급 표시를 확인해요.",
            Verdict.Unsuitable when scenario.Class == FireClass.K => "이 분말소화기에는 K 표시가 없어요. 뜨거운 조리유의 냉각과 재발화 방지에는 K급 습식 소화기를 선택해요.",
            Verdict.Unsuitable => "이 훈련의 습식 소화기에는 K 표시만 있어요. 실제 제품에 A 표시가 함께 있으면 일반화재에도 적응성이 있어요.",
            Verdict.Reignite when tool == Equipment.CarbonDioxide && scenario.Class == FireClass.A => "겉불이 줄어도 종이 속 열이 남으면 다시 붙을 수 있어요. A 표시를 확인해요.",
            Verdict.Reignite when tool == Equipment.CarbonDioxide && scenario.Class == FireClass.K => "기름이 아직 뜨거워 CO₂가 흩어지면 다시 붙을 수 있어요. K급 습식 약제는 냉각과 표면 차단을 함께 해요.",
            Verdict.Reignite => "일부에만 약제가 닿아 남은 부분에서 불이 돌아왔어요. 불꽃 아래의 남은 구역까지 고르게 덮어 보세요.",
            Verdict.Success when scenario.Class == FireClass.C && tool == Equipment.Powder => "이 ABC 분말소화기에도 C 표시가 있어요. CO₂ 제품도 전기화재에 적응성이 있고 분말 잔류물을 남기지 않아요.",
            Verdict.Success => "선택한 용구의 적응 화재 표시가 상황과 맞았어요. 실제 현장에서는 사용 뒤 재발화 여부에 유의하고 안전한 곳으로 이동해요.",
            _ => ""
        };
    }

    internal sealed class FireSpread
    {
        public const int ZoneCount = 3;
        private readonly float[] coverage = new float[ZoneCount];
        private float lastHit;

        public FireSpread() => Reset();

        public float Coverage(int zone) => coverage[zone];
        public float Average => (coverage[0] + coverage[1] + coverage[2]) / ZoneCount;
        public bool Extinguished => coverage[0] >= 1f && coverage[1] >= 1f && coverage[2] >= 1f;

        public void Reset()
        {
            for (int i = 0; i < coverage.Length; i++)
                coverage[i] = 0f;
            lastHit = 0f;
        }

        public void Apply(int zone, float amount, float time)
        {
            coverage[zone] = Mathf.Clamp01(coverage[zone] + amount);
            lastHit = time;
        }

        public bool HasReignited(float time) => Average >= .25f && !Extinguished && time - lastHit > 2.6f;
    }
}
