using System;
using UnityEngine;
using static Firefighter.WorldWidgets;

namespace Firefighter
{
    [DisallowMultipleComponent]
    public sealed class FirefighterExperience : MonoBehaviour
    {
        private enum Page { Lobby, Observe, Choose, Operate, Result, Notebook }
        private const float DrillTime = 90f;
        private const float DischargeTime = 17f;
        private const float Gravity = 9.81f;
        private readonly FireSpread spread = new();
        private readonly bool[] clues = new bool[2];
        private readonly Verdict?[] results = new Verdict?[TrainingContent.Scenarios.Length];
        private readonly bool[] mistakes = new bool[TrainingContent.Scenarios.Length];
        private readonly string[] notes = new string[TrainingContent.Scenarios.Length];
        private TrainingRig rig;
        private WorldWidgets ui;
        private TrainingVisuals visuals;
        private Transform anchor;
        private Transform panel;
        private Transform display;
        private Transform clueMarkers;
        private Transform capsule;
        private WorldText clock;
        private WorldText instruction;
        private GameObject[] progress;
        private WorldButton hover;
        private WorldButton[] clueButtons;
        private Page page;
        private Equipment equipment;
        private int scenarioIndex;
        private int previousSeconds = -1;
        private bool previousTrigger;
        private bool previousLeftGrip;
        private bool previousRightGrip;
        private bool previousExit;
        private bool previousRecenter;
        private bool previousImmersive;
        private bool pinRemoved;
        private bool pinGrabbed;
        private bool throwArmed;
        private bool suspended;
        private bool snapshot;
        private Vector3 initialPull;
        private Vector3 capsuleVelocity;
        private float currentTime;
        private float useTime;
        private float feedbackUntil;
        private float throwStarted;
        private float emitRemainder;
        private float nextHaptic;
        private int lastZone = -1;
        private Verdict verdict;
        private Scenario Scenario => TrainingContent.Scenarios[scenarioIndex];
        private bool DrillActive => page == Page.Observe || page == Page.Choose || page == Page.Operate;

        private void Awake()
        {
            var camera = Camera.main;
            if (camera == null)
            {
                var cameraObject = new GameObject("Training Camera", typeof(Camera), typeof(AudioListener));
                cameraObject.tag = "MainCamera";
                camera = cameraObject.GetComponent<Camera>();
            }
            rig = new TrainingRig(camera);
            ui = new WorldWidgets();
            anchor = Group(transform, "World training anchor", Vector3.zero);
            visuals = new TrainingVisuals(ui, transform);
            rig.Poll(0);
            previousImmersive = rig.Immersive;
            PlaceAhead();
            Lobby();
        }

        private void OnEnable() => Application.onBeforeRender += UpdateHead;
        private void OnDisable() => Application.onBeforeRender -= UpdateHead;

        private void OnDestroy()
        {
            visuals?.Release();
            ui?.Release();
        }

        private void OnApplicationPause(bool paused)
        {
            suspended = paused;
            snapshot = true;
            throwArmed = false;
            pinGrabbed = false;
        }

        private void UpdateHead() => rig?.BeforeRender();

        private void Update()
        {
            if (suspended)
                return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            rig.Poll(dt);
            if (rig.Immersive != previousImmersive && rig.CanPlace)
            {
                previousImmersive = rig.Immersive;
                PlaceAhead();
                Lobby();
                snapshot = true;
            }

            bool press = rig.Trigger && !previousTrigger && !snapshot;
            bool leftDown = rig.LeftGrip && !previousLeftGrip && !snapshot;
            bool rightDown = rig.RightGrip && !previousRightGrip && !snapshot;
            bool rightUp = !rig.RightGrip && previousRightGrip && !snapshot;
            if (rig.Recenter && !previousRecenter && !snapshot && !DrillActive)
                PlaceAhead();

            if (rig.Exit && !previousExit && !snapshot)
            {
                if (DrillActive)
                    Finish(Verdict.Evacuated);
                else
                    Lobby();
                press = false;
            }

            snapshot = false;
            previousTrigger = rig.Trigger;
            previousLeftGrip = rig.LeftGrip;
            previousRightGrip = rig.RightGrip;
            previousExit = rig.Exit;
            previousRecenter = rig.Recenter;

            FindControl(press);
            if (DrillActive)
            {
                currentTime += dt;
                if (currentTime >= DrillTime)
                    Finish(Verdict.TimeUp);
            }
            SetClock();

            if (page == Page.Operate)
                Operate(dt, leftDown, rightDown, rightUp);
            if (DrillActive || page == Page.Result)
                visuals.DrawFire(spread, Mathf.Clamp01(currentTime / DrillTime),
                    DrillActive || (verdict != Verdict.Success && Time.unscaledTime >= feedbackUntil),
                    page == Page.Result && verdict == Verdict.Success && equipment == Equipment.WetChemical);
        }

        private void PlaceAhead()
        {
            Vector3 direction = Vector3.ProjectOnPlane(rig.View.transform.forward, Vector3.up).normalized;
            if (direction.sqrMagnitude < .01f)
                direction = Vector3.forward;
            Vector3 position = rig.Immersive ? rig.View.transform.position + 2.35f * direction : new Vector3(0, 0, 2.35f);
            position.y = rig.Immersive ? Mathf.Clamp(rig.View.transform.position.y - 1.48f, -.45f, .65f) : 0f;
            anchor.SetPositionAndRotation(position, Quaternion.LookRotation(direction, Vector3.up));
        }

        private void FindControl(bool press)
        {
            WorldButton target = null;
            float length = 3.3f;
            if (rig.RightTracked && Physics.Raycast(rig.Pointer, out var hit, 8f, 1 << ButtonLayer))
            {
                target = hit.collider.GetComponent<WorldButton>();
                length = hit.distance;
            }

            if (target != hover)
            {
                if (hover != null)
                    hover.Highlight(false);
                hover = target;
                if (hover != null)
                    hover.Highlight(true);
            }
            bool aiming = page == Page.Operate && equipment != Equipment.Throwable && pinRemoved && hover == null;
            visuals.ShowDirection(rig.Pointer, length, hover != null, rig.Immersive && rig.RightTracked, aiming);

            if (press && target != null)
            {
                rig.Pulse(.22f, .055f);
                target.Press();
            }
        }

        private static void Remove(ref Transform item)
        {
            if (item == null)
                return;
            item.gameObject.SetActive(false);
            Destroy(item.gameObject);
            item = null;
        }

        private void ChangePage(Page next)
        {
            page = next;
            Remove(ref panel);
            clock = null;
            instruction = null;
            progress = null;
            hover = null;
            previousSeconds = -1;
            visuals.Aim(Vector3.zero, Vector3.zero, false, false);
        }

        private void BuildDisplay(string title, bool showEquipment)
        {
            display = Group(anchor, title, Vector3.zero);
            if (!showEquipment)
                return;

            var shelf = Group(display, "Equipment display", new Vector3(.91f, 1.0f, .07f));
            ui.Box(shelf, "Stand", 0, -.02f, .83f, .7f, Card, .32f);
            ui.Box(shelf, "Equipment shelf", 0, -.28f, .79f, .035f, Orange, .04f);
            for (int i = 0; i < TrainingContent.Tools.Length; i++)
            {
                var model = visuals.CreateEquipment(shelf, new Vector3(-.29f + i * .19f, -.03f, -.04f), TrainingContent.Tools[i]);
                model.localRotation = Quaternion.Euler(0, -18f + i * 12f, 0);
                if (i == 3)
                    model.localPosition += Vector3.down * .1f;
            }

            var badge = ui.Panel(display, "Equipment identification", new Vector3(.91f, 1.48f, .02f), .76f, .23f, Orange);
            ui.Label(badge, "소화 장비", -.30f, .078f, .60f, .077f, .050f, White);
            ui.Label(badge, "라벨로 적응 화재를 확인하세요", -.30f, -.013f, .60f, .071f, .029f, Muted);
        }

        private void Lobby()
        {
            ChangePage(Page.Lobby);
            CleanupDrill();
            BuildDisplay("Lobby display", true);

            panel = ui.Panel(anchor, "Lesson selection", new Vector3(-.43f, 1.37f, -.035f), 1.55f, 1.19f, Orange);
            ui.Label(panel, "FIREFIGHTER", -.69f, .516f, 1.34f, .13f, .091f, White);
            ui.Label(panel, "학교 화재 대응 실습", -.686f, .383f, 1.33f, .094f, .062f, Orange);
            ui.Label(panel, "불을 알리고 대피로를 확보하세요. 실제 화재는 작은 초기 화재에서만 진화를 시도하고, 위험하면 즉시 대피해 안전한 곳에서 119에 신고하세요.",
                -.684f, .268f, 1.36f, .168f, .035f, Muted);
            for (int i = 0; i < TrainingContent.Scenarios.Length; i++)
            {
                int index = i;
                var location = TrainingContent.Scenarios[i];
                string done = results[i] == Verdict.Success ? "  ✓" : "";
                ui.Button(panel, location.Title + done + "\n" + location.Subtitle, i % 2 == 0 ? -.349f : .349f,
                    .012f - (i / 2) * .18f, .654f, .154f, i == 3 ? Orange : White, () => StartDrill(index));
            }
            ui.Button(panel, "훈련 기록", -.355f, -.391f, .64f, .097f, Mint, Notebook);
            ui.Button(panel, "시야 앞에 다시 배치", .352f, -.391f, .64f, .097f, Sky, PlaceAhead);
            ui.Label(panel, rig.Immersive ? "제자리에서 오른손 트리거로 훈련을 선택하세요." : "마우스 왼쪽 클릭으로 훈련을 선택하세요.",
                -.68f, -.491f, 1.35f, .052f, .031f, Muted);
        }

        private void CleanupDrill()
        {
            Remove(ref display);
            Remove(ref clueMarkers);
            Remove(ref capsule);
            visuals.SetHeld(transform, Equipment.Unselected);
            throwArmed = false;
            pinGrabbed = false;
        }

        private void StartDrill(int index)
        {
            ChangePage(Page.Observe);
            CleanupDrill();
            scenarioIndex = index;
            currentTime = 0;
            feedbackUntil = 0;
            equipment = Equipment.Unselected;
            Array.Clear(clues, 0, clues.Length);
            spread.Reset();
            BuildDisplay("Training props", false);
            visuals.CreateScene(display, Scenario, rig.Immersive);
            ShowClues();
            ShowObserve();
        }

        private void ShowClues()
        {
            clueMarkers = Group(anchor, "Scene clues", new Vector3(.67f, 0, 0));
            clueButtons = new WorldButton[clues.Length];
            float elevation = Scenario.Class == FireClass.C ? 1.42f : 1.24f;
            for (int i = 0; i < clues.Length; i++)
            {
                int index = i;
                clueButtons[i] = ui.Button(clueMarkers, "단서 " + (i + 1), -.19f + i * .38f, elevation,
                    .34f, .092f, Sky, () => RevealClue(index));
            }
        }

        private void RevealClue(int index)
        {
            if (page != Page.Observe)
                return;
            clues[index] = true;
            clueButtons[index].SetLabel("확인 " + (index + 1) + "  ✓");
            ShowObserve();
        }

        private void StandardPanel(string title, string subtitle, Color color, bool showClock = true)
        {
            panel = ui.Panel(anchor, title, new Vector3(-.63f, 1.33f, -.045f), 1.26f, 1.22f, color);
            ui.Label(panel, subtitle, -.554f, .538f, .94f, .064f, .032f, color);
            ui.Label(panel, title, -.558f, .456f, 1.12f, .13f, .065f, White);
            ui.Box(panel, "Divider", .002f, .312f, 1.12f, .008f, Border, -.01f);
            if (showClock)
            {
                clock = ui.Label(panel, "", .317f, .546f, .23f, .059f, .034f, Orange, true);
                ui.Button(panel, "대피하기", .343f, -.502f, .44f, .105f, Danger, () => Finish(Verdict.Evacuated));
            }
        }

        private void ShowObserve()
        {
            ChangePage(Page.Observe);
            StandardPanel("현장 단서 찾기", Scenario.Title, Sky);
            ui.Label(panel, Scenario.Observation, -.554f, .255f, 1.10f, .108f, .044f, White);
            for (int i = 0; i < clues.Length; i++)
            {
                string text = clues[i] ? Scenario.Clues[i] : "단서 " + (i + 1) + " · 현장에서 선택하세요.";
                ui.Label(panel, text, -.55f, .088f - i * .142f, 1.10f, .123f, .037f, clues[i] ? Mint : Muted);
            }
            bool ready = clues[0] && clues[1];
            ui.Label(panel, ready ? "무엇이 타고 있는지 살펴봤나요?" : "불 주변에 표시된 단서를 확인하세요.",
                -.554f, -.262f, 1.10f, .113f, .034f, Muted);
            if (ready)
                ui.Button(panel, "소화용구 고르기", -.265f, -.502f, .565f, .105f, Orange, Choose);
        }

        private void Choose()
        {
            ChangePage(Page.Choose);
            Remove(ref clueMarkers);
            StandardPanel("소화용구 고르기", Scenario.Title, Orange);
            ui.Label(panel, Scenario.ThrowPractice ? "A급 표시가 있는 투척용 소화용구로 연습해요." :
                "두 단서를 바탕으로 적응 화재 표시를 확인하세요.", -.552f, .268f, 1.10f, .073f, .034f, Muted);
            for (int i = 0; i < TrainingContent.Tools.Length; i++)
            {
                var option = TrainingContent.Tools[i];
                if (Scenario.ThrowPractice && option != Equipment.Throwable)
                    continue;
                float row = Scenario.ThrowPractice ? .096f : .108f - i * .143f;
                ui.Button(panel, TrainingContent.Name(option) + "  ·  " + TrainingContent.Label(option),
                    .002f, row, 1.106f, .119f, option == Equipment.Throwable ? Orange : White, () => Equip(option));
            }
            ui.Button(panel, "단서 다시 보기", -.265f, -.502f, .565f, .105f, Sky, () => { ShowClues(); ShowObserve(); });
        }

        private void Equip(Equipment option)
        {
            equipment = option;
            pinRemoved = false;
            pinGrabbed = false;
            throwArmed = false;
            useTime = 0;
            emitRemainder = 0;
            lastZone = -1;
            nextHaptic = 0;
            visuals.SetHeld(transform, option);
            ChangePage(Page.Operate);
            StandardPanel(TrainingContent.Name(option), Scenario.Title, Orange);
            instruction = ui.Label(panel, "", -.554f, .263f, 1.102f, .205f, .045f, White);
            ui.Label(panel, "소화 원리", -.554f, .009f, 1.10f, .061f, .036f, Mint);
            ui.Label(panel, TrainingContent.Mechanism(option), -.554f, -.073f, 1.107f, .237f, .035f, Muted);
            if (option != Equipment.Throwable)
            {
                progress = new GameObject[FireSpread.ZoneCount];
                for (int i = 0; i < progress.Length; i++)
                    progress[i] = ui.Box(panel, "Coverage " + i, -.367f + .366f * i, -.368f, .335f, .035f, Border, -.014f);
            }
            ui.Button(panel, "다른 용구 고르기", -.265f, -.502f, .565f, .105f, Sky, () =>
            {
                visuals.SetHeld(transform, Equipment.Unselected);
                Remove(ref capsule);
                throwArmed = false;
                Choose();
            });
        }

        private void Operate(float dt, bool leftDown, bool rightDown, bool rightUp)
        {
            Transform held = visuals.Held;
            if (held == null)
                return;
            held.gameObject.SetActive(rig.RightTracked && capsule == null);
            if (rig.RightTracked)
            {
                Vector3 offset = equipment == Equipment.Throwable ? new Vector3(0, .01f, .085f) : new Vector3(0, -.06f, .16f);
                held.SetPositionAndRotation(rig.RightPosition + rig.RightRotation * offset, rig.RightRotation);
            }

            if (equipment == Equipment.Throwable)
            {
                PracticeThrow(dt, rightDown, rightUp);
                return;
            }

            if (!pinRemoved)
            {
                if (!rig.Immersive && rig.LeftGrip)
                    PullComplete();
                if (rig.Immersive)
                {
                    if (leftDown && rig.RightTracked && Vector3.Distance(rig.LeftPosition, visuals.Pin) <= .135f)
                    {
                        pinGrabbed = true;
                        initialPull = held.InverseTransformPoint(rig.LeftPosition);
                        rig.Pulse(.24f, .05f, UnityEngine.XR.XRNode.LeftHand);
                    }
                    if (!rig.LeftGrip || !rig.RightTracked || !rig.LeftTracked)
                        pinGrabbed = false;
                    if (pinGrabbed && Vector3.Distance(held.InverseTransformPoint(rig.LeftPosition), initialPull) >= .115f)
                        PullComplete();
                }

                instruction.Set(rig.Immersive
                    ? pinGrabbed ? "왼손 그립을 누른 채로 고리를 바깥쪽으로 당기세요." :
                        "안전핀 뽑기\n왼손을 노란 고리에 대고 그립을 누르세요."
                    : "안전핀 뽑기\nP 키를 눌러 안전핀을 뽑으세요.");
                return;
            }

            bool steering = hover == null && rig.RightTracked;
            Ray aim = NozzleRay();
            int zone = visuals.HitZone(aim, out Vector3 end);
            visuals.Aim(aim.origin, end, zone >= 0, steering);
            bool firing = steering && rig.Trigger;
            visuals.SetLever(firing);
            if (firing)
            {
                useTime += dt;
                emitRemainder += dt;
                if (emitRemainder >= 1f / 45f)
                {
                    emitRemainder -= 1f / 45f;
                    visuals.EmitAgent(aim.origin, end, equipment);
                }
                if (zone >= 0)
                {
                    ApplyAgent(zone, dt);
                    if (page != Page.Operate)
                        return;
                }
                if (useTime > DischargeTime)
                {
                    Finish(Verdict.OutOfAgent);
                    return;
                }
            }

            if (spread.HasReignited(currentTime))
            {
                Finish(Verdict.Reignite);
                return;
            }

            string trigger = rig.Immersive ? "트리거" : "마우스 왼쪽 버튼";
            string what = equipment == Equipment.WetChemical ? "기름 표면 쪽으로 낮게 조준하고 고르게 덮으세요." :
                "불꽃 아래를 조준하고 좌우로 쓸듯이 움직이세요.";
            instruction.Set(what + "\n" + (firing && zone < 0 ? "약제가 빗나가고 있어요. 불꽃 아래를 겨냥하세요." :
                trigger + "을(를) 누르고 약제를 분사하세요."));
            UpdateProgress();
        }

        private void PullComplete()
        {
            pinRemoved = true;
            pinGrabbed = false;
            visuals.SetPin(true);
            rig.Pulse(.38f, .09f, UnityEngine.XR.XRNode.LeftHand);
        }

        private Ray NozzleRay()
        {
            if (rig.Immersive)
                return new Ray(visuals.Nozzle, rig.RightRotation * Vector3.forward);

            var plane = new Plane(-visuals.Target.forward, visuals.Center);
            Vector3 point = plane.Raycast(rig.Pointer, out float distance) ? rig.Pointer.GetPoint(distance) : rig.Pointer.GetPoint(2.5f);
            return new Ray(visuals.Nozzle, point - visuals.Nozzle);
        }

        private void ApplyAgent(int zone, float dt)
        {
            Verdict fit = TrainingContent.Match(Scenario.Class, equipment);
            if (fit == Verdict.Dangerous || fit == Verdict.Unsuitable)
            {
                Finish(fit);
                return;
            }

            spread.Apply(zone, dt * .76f, currentTime);
            if (fit == Verdict.Reignite && spread.Average >= .33f)
            {
                Finish(fit);
                return;
            }

            if (spread.Extinguished)
            {
                Finish(Verdict.Success);
                return;
            }

            if (lastZone != zone && currentTime >= nextHaptic)
            {
                lastZone = zone;
                nextHaptic = currentTime + .15f;
                rig.Pulse(.21f, .055f);
            }
        }

        private void UpdateProgress()
        {
            for (int i = 0; i < FireSpread.ZoneCount; i++)
                ui.SetColor(progress[i], Color.Lerp(Border, Mint, spread.Coverage(i)));
        }

        private void PracticeThrow(float dt, bool rightDown, bool rightUp)
        {
            if (capsule != null)
            {
                instruction.Set("투척용 소화용구가 어디에 떨어지는지 보세요.");
                Vector3 from = capsule.position;
                capsuleVelocity += Vector3.down * Gravity * dt;
                capsule.position += capsuleVelocity * dt;
                capsule.Rotate(145f * dt, 60f * dt, 0f, Space.Self);
                Vector3 to = capsule.position;
                Vector3 closest = ClosestPoint(from, to, visuals.Center);
                if (Vector3.Distance(closest, visuals.Center) < .235f)
                {
                    visuals.Splash(closest);
                    Remove(ref capsule);
                    Finish(TrainingContent.Match(Scenario.Class, equipment));
                }
                else if (to.y < anchor.position.y + .04f || currentTime - throwStarted > 2.1f)
                {
                    visuals.Splash(to);
                    Remove(ref capsule);
                    Finish(Verdict.Missed);
                }
                return;
            }

            if (rightDown && hover == null && rig.RightTracked)
            {
                throwArmed = true;
                rig.Pulse(.17f, .05f);
            }
            if (!rig.RightTracked)
                throwArmed = false;

            if (rightUp && throwArmed)
            {
                throwArmed = false;
                Vector3 from = visuals.Held.position;
                Vector3 velocity;
                if (rig.Immersive)
                {
                    if (rig.ThrowVelocity.sqrMagnitude < .6f)
                    {
                        Finish(Verdict.Missed);
                        return;
                    }
                    velocity = Vector3.ClampMagnitude(rig.ThrowVelocity, 5.5f) * 1.20f;
                }
                else
                {
                    var plane = new Plane(-visuals.Target.forward, visuals.Center);
                    Vector3 target = plane.Raycast(rig.Pointer, out float distance)
                        ? rig.Pointer.GetPoint(distance) : rig.Pointer.GetPoint(2.5f);
                    const float flight = .62f;
                    velocity = (target - from) / flight + Vector3.up * (Gravity * flight / 2f);
                }
                capsuleVelocity = velocity;
                capsule = visuals.CreateEquipment(transform, from, Equipment.Throwable);
                throwStarted = currentTime;
                rig.Pulse(.27f, .08f);
            }

            instruction.Set(rig.Immersive
                ? throwArmed ? "불 쪽으로 짧게 움직이며 오른손 그립을 놓으세요." : "오른손 그립을 눌러 투척용기를 잡으세요."
                : "오른쪽 버튼을 누른 채 불의 아래를 겨냥하고, 버튼을 놓아 던지세요.");
        }

        private static Vector3 ClosestPoint(Vector3 from, Vector3 to, Vector3 point)
        {
            Vector3 segment = to - from;
            float squaredLength = segment.sqrMagnitude;
            return squaredLength < .00001f ? from : from + segment * Mathf.Clamp01(Vector3.Dot(point - from, segment) / squaredLength);
        }

        private void SetClock()
        {
            if (clock == null)
                return;
            int seconds = Mathf.Max(0, Mathf.CeilToInt(DrillTime - currentTime));
            if (seconds == previousSeconds)
                return;
            previousSeconds = seconds;
            clock.Set(seconds + "초");
        }

        private void Finish(Verdict outcome)
        {
            verdict = outcome;
            if (results[scenarioIndex] != Verdict.Success)
                results[scenarioIndex] = outcome;
            string explanation = TrainingContent.Explanation(Scenario, equipment, outcome);
            if (outcome != Verdict.Success && outcome != Verdict.Evacuated)
            {
                mistakes[scenarioIndex] = true;
                notes[scenarioIndex] = explanation;
            }
            bool reheating = outcome == Verdict.Reignite;
            feedbackUntil = reheating ? Time.unscaledTime + .95f : 0f;
            if (reheating)
                spread.Reset();

            ChangePage(Page.Result);
            Remove(ref capsule);
            Remove(ref clueMarkers);
            visuals.SetHeld(transform, Equipment.Unselected);
            Color color = outcome == Verdict.Success || outcome == Verdict.Evacuated ? Mint :
                outcome == Verdict.Dangerous ? Danger : Orange;
            rig.Pulse(outcome == Verdict.Dangerous ? .64f : .33f, .17f);
            StandardPanel(TrainingContent.ResultTitle(outcome), Scenario.Title + "  ·  " +
                TrainingContent.FireName(Scenario.Class), color, false);
            ui.Label(panel, explanation, -.552f, .267f, 1.10f, .181f, .040f, White);
            ui.Label(panel, "연소와 소화 원리", -.552f, .052f, 1.10f, .060f, .036f, Mint);

            Equipment teaching = Scenario.ThrowPractice ? Equipment.Throwable : Scenario.Class switch
            {
                FireClass.A => Equipment.Powder,
                FireClass.C => Equipment.CarbonDioxide,
                _ => Equipment.WetChemical
            };
            if (outcome == Verdict.Success)
                teaching = equipment;
            ui.Label(panel, TrainingContent.Mechanism(teaching), -.552f, -.029f, 1.103f, .208f, .035f, Muted);
            ui.Label(panel, reheating ? "불이 돌아오는 모습을 확인하세요." : "실제 소화기의 적응 화재 라벨도 확인해 보세요.",
                -.552f, -.285f, 1.10f, .081f, .033f, color);
            int index = scenarioIndex;
            ui.Button(panel, "다시 연습", -.308f, -.482f, .49f, .112f, Orange, () => StartDrill(index));
            ui.Button(panel, "훈련 선택", .276f, -.482f, .56f, .112f, Mint, Lobby);
        }

        private void Notebook()
        {
            ChangePage(Page.Notebook);
            CleanupDrill();
            panel = ui.Panel(anchor, "Training record", new Vector3(0, 1.33f, -.035f), 1.96f, 1.39f, Mint);
            ui.Label(panel, "훈련 기록", -.864f, .600f, 1.72f, .122f, .079f, White);
            ui.Label(panel, TrainingContent.Mechanism(Equipment.Unselected), -.862f, .433f, 1.72f, .134f, .039f, Muted);
            for (int i = 0; i < TrainingContent.Scenarios.Length; i++)
            {
                var scenario = TrainingContent.Scenarios[i];
                string result = results[i].HasValue ? TrainingContent.ResultTitle(results[i].Value) : "아직 연습 전";
                ui.Label(panel, scenario.Title + "  ·  " + result, -.861f, .229f - i * .177f, 1.70f, .071f, .042f,
                    results[i] == Verdict.Success ? Mint : White);
                string note = mistakes[i] ? notes[i] : scenario.Subtitle;
                ui.Label(panel, note, -.861f, .154f - i * .177f, 1.70f, .098f, .033f, Muted);
            }
            ui.Button(panel, "훈련 선택", .496f, -.570f, .72f, .118f, Mint, Lobby);
        }
    }
}
