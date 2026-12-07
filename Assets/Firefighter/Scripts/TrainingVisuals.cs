using UnityEngine;
using static Firefighter.WorldWidgets;

namespace Firefighter
{
    internal sealed class TrainingVisuals
    {
        private readonly WorldWidgets ui;
        private readonly Material particleMaterial;
        private readonly Material lineMaterial;
        private readonly Color steel = Color32(99, 125, 142);
        private readonly Color charcoal = Color32(27, 39, 49);
        private readonly Color red = Color32(204, 50, 44);
        private readonly Color amber = Color32(255, 210, 110);
        private readonly Color wood = Color32(170, 119, 77);
        private readonly Color slate = Color32(59, 78, 93);
        private readonly Vector3[] zones = new Vector3[FireSpread.ZoneCount];
        private readonly ParticleSystem[] flames = new ParticleSystem[FireSpread.ZoneCount];
        private readonly GameObject[] embers = new GameObject[FireSpread.ZoneCount];
        private ParticleSystem smoke;
        private ParticleSystem spray;
        private Transform prop;
        private Transform nozzle;
        private Transform pin;
        private Transform lever;
        private LineRenderer pointer;
        private LineRenderer guide;
        private GameObject veil;
        public Transform Held { get; private set; }
        public Transform Target { get; private set; }
        public Vector3 Nozzle => nozzle != null ? nozzle.position : Held.position;
        public Vector3 Pin => pin != null ? pin.position : Held.position;
        public Vector3 Center => Target.TransformPoint(zones[1]);
        public float ZoneRadius { get; private set; }

        public TrainingVisuals(WorldWidgets ui, Transform root)
        {
            this.ui = ui;
            particleMaterial = new Material(Resources.Load<Shader>("Firefighter/Soft"));
            lineMaterial = new Material(Resources.Load<Shader>("Firefighter/Ray"));
            pointer = Line(root, "Controller pointer", .004f);
            guide = Line(root, "Aim feedback", .0035f);
            pointer.enabled = false;
            guide.enabled = false;
            spray = Particles(root, "Agent discharge", White, .28f, .036f, 0f, 0f, .11f, true);
        }

        public void Release()
        {
            Object.Destroy(particleMaterial);
            Object.Destroy(lineMaterial);
        }

        public void ShowDirection(Ray ray, float length, bool hover, bool visible, bool aiming)
        {
            pointer.enabled = visible && !aiming;
            if (pointer.enabled)
                SetLine(pointer, ray.origin, ray.GetPoint(length), hover ? Mint : new Color(.57f, .80f, .94f, .63f));
        }

        public void Aim(Vector3 start, Vector3 end, bool onTarget, bool active)
        {
            guide.enabled = active;
            if (active)
                SetLine(guide, start, end, onTarget ? new Color(.52f, 1, .79f, .8f) : new Color(.88f, .93f, 1, .52f));
        }

        private static void SetLine(LineRenderer line, Vector3 a, Vector3 b, Color color)
        {
            line.SetPosition(0, a);
            line.SetPosition(1, b);
            line.startColor = color;
            line.endColor = new Color(color.r, color.g, color.b, color.a * .7f);
        }

        private LineRenderer Line(Transform root, string name, float width)
        {
            var line = Group(root, name, Vector3.zero).gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = lineMaterial;
            line.startWidth = width;
            line.endWidth = width * .7f;
            line.positionCount = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        private GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Color color, Vector3 angles = default)
            => ui.Shape(parent, name, PrimitiveType.Cube, pos, size, color, angles);

        private GameObject Round(Transform parent, string name, Vector3 pos, Vector3 size, Color color, Vector3 angles = default)
            => ui.Shape(parent, name, PrimitiveType.Cylinder, pos, size, color, angles);

        private GameObject Orb(Transform parent, string name, Vector3 pos, Vector3 size, Color color)
            => ui.Shape(parent, name, PrimitiveType.Sphere, pos, size, color);

        public void CreateScene(Transform parent, Scenario scenario, bool immersive)
        {
            if (prop != null)
                Object.Destroy(prop.gameObject);
            prop = Group(parent, "School fire vignette", new Vector3(.67f, 0, .03f));
            if (!immersive)
            {
                Box(prop, "Display floor", new Vector3(0, -.055f, .08f), new Vector3(1.48f, .1f, 1.26f), slate);
                Box(prop, "Front edge", new Vector3(0, -.06f, -.56f), new Vector3(1.49f, .035f, .025f), Orange);
            }

            Vector3 origin;
            switch (scenario.Class)
            {
                case FireClass.C:
                    origin = ComputerDesk(prop);
                    break;
                case FireClass.K:
                    origin = FoodBooth(prop);
                    break;
                default:
                    origin = PaperBin(prop);
                    break;
            }

            Target = Group(prop, "Fire base", origin);
            ZoneRadius = .109f;
            for (int i = 0; i < zones.Length; i++)
            {
                zones[i] = new Vector3((i - 1) * .145f, .032f, 0);
                embers[i] = Orb(Target, "Hot spot " + (i + 1), zones[i] + new Vector3(0, .002f, -.035f),
                    new Vector3(.12f, .025f, .14f), amber);
                flames[i] = Particles(Target, "Flame " + (i + 1), Color32(255, 126, 39), .47f, .145f,
                    .87f, 60f, .21f, false, zones[i]);
            }

            smoke = Particles(Target, "Smoke", new Color(.55f, .56f, .63f, .25f), 1.15f, .28f, .32f, 20f, .31f,
                false, new Vector3(0, .37f, .04f));
            veil = Orb(Target, "Saponified layer", new Vector3(0, .02f, 0), new Vector3(.55f, .02f, .35f), Mint);
            veil.SetActive(false);
        }

        private Vector3 PaperBin(Transform root)
        {
            Box(root, "Lab worktop", new Vector3(0, .72f, .06f), new Vector3(1.1f, .065f, .51f), wood);
            Legs(root, .69f, .42f, .18f);
            Round(root, "Waste bin base", new Vector3(.02f, .84f, -.03f), new Vector3(.51f, .085f, .43f), slate);
            Round(root, "Waste bin lip", new Vector3(.02f, .93f, -.03f), new Vector3(.55f, .018f, .46f), steel);
            Round(root, "Dark paper bed", new Vector3(.02f, .953f, -.03f), new Vector3(.49f, .005f, .414f), charcoal);
            for (int i = 0; i < 5; i++)
                Box(root, "Paper sheet", new Vector3(-.165f + i * .081f, .971f + (i % 2) * .013f, -.045f + (i % 3) * .048f),
                    new Vector3(.13f, .016f, .115f), i % 2 == 0 ? White : Muted, new Vector3(5f, i * 19f, 13f));
            return new Vector3(.02f, .98f, -.03f);
        }

        private Vector3 ComputerDesk(Transform root)
        {
            Box(root, "Computer worktop", new Vector3(0, .74f, .10f), new Vector3(1.14f, .07f, .58f), wood);
            Legs(root, .70f, .46f, .21f);
            Box(root, "Monitor stand", new Vector3(.04f, .85f, .20f), new Vector3(.08f, .15f, .075f), charcoal);
            Box(root, "Computer screen frame", new Vector3(.04f, 1.11f, .20f), new Vector3(.55f, .33f, .08f), charcoal);
            Box(root, "Computer screen", new Vector3(.04f, 1.113f, .156f), new Vector3(.49f, .272f, .013f), Sky);
            Box(root, "Keyboard", new Vector3(.07f, .785f, -.05f), new Vector3(.38f, .023f, .126f), slate);
            Box(root, "Power strip", new Vector3(.01f, .57f, -.206f), new Vector3(.59f, .084f, .12f), White);
            for (int i = 0; i < 4; i++)
                Round(root, "Outlet", new Vector3(-.17f + i * .115f, .57f, -.267f), new Vector3(.064f, .011f, .064f),
                    charcoal, new Vector3(90f, 0, 0));
            Box(root, "Power indicator", new Vector3(.25f, .57f, -.272f), new Vector3(.032f, .028f, .006f), Mint);
            Box(root, "Plug lead", new Vector3(-.155f, .47f, -.29f), new Vector3(.025f, .19f, .027f), charcoal);
            Box(root, "Plug", new Vector3(-.155f, .565f, -.296f), new Vector3(.054f, .051f, .047f), charcoal);
            return new Vector3(.035f, .625f, -.254f);
        }

        private Vector3 FoodBooth(Transform root)
        {
            Box(root, "Counter", new Vector3(0, .75f, .04f), new Vector3(1.14f, .079f, .63f), wood);
            Legs(root, .71f, .46f, .24f);
            Box(root, "Portable burner", new Vector3(.02f, .84f, .0f), new Vector3(.63f, .10f, .39f), charcoal);
            Round(root, "Pan", new Vector3(.02f, .929f, -.04f), new Vector3(.56f, .052f, .48f), steel);
            Round(root, "Cooking oil", new Vector3(.02f, .979f, -.04f), new Vector3(.50f, .004f, .43f), amber);
            Box(root, "Pan handle", new Vector3(.37f, .915f, -.07f), new Vector3(.27f, .04f, .065f), charcoal);
            Box(root, "Heat control", new Vector3(.22f, .84f, -.205f), new Vector3(.09f, .04f, .035f), red);
            return new Vector3(.02f, .98f, -.04f);
        }

        private void Legs(Transform root, float height, float x, float z)
        {
            foreach (int side in new[] { -1, 1 })
                foreach (int depth in new[] { -1, 1 })
                    Box(root, "Table leg", new Vector3(x * side, height / 2f, z * depth + .04f),
                        new Vector3(.055f, height, .055f), steel);
        }

        public Transform CreateEquipment(Transform parent, Vector3 position, Equipment equipment, bool held = false)
        {
            var tool = Group(parent, TrainingContent.Name(equipment), position);
            Color tag = equipment switch
            {
                Equipment.Powder => Mint,
                Equipment.CarbonDioxide => Sky,
                Equipment.WetChemical => Orange,
                _ => amber
            };

            if (equipment == Equipment.Throwable)
            {
                Orb(tool, "Breakable capsule", Vector3.zero, new Vector3(.108f, .17f, .108f), red);
                Round(tool, "Cap", new Vector3(0, .083f, 0), new Vector3(.061f, .014f, .061f), charcoal);
                Box(tool, "Label", new Vector3(0, .004f, -.053f), new Vector3(.075f, .057f, .007f), tag);
                var mark = Group(tool, "Label face", new Vector3(0, 0, -.039f));
                ui.Label(mark, "A", 0, .027f, .065f, .045f, .037f, Ink, true);
            }
            else
            {
                Round(tool, "Pressure vessel", new Vector3(0, -.055f, 0), new Vector3(.122f, .126f, .122f), red);
                Orb(tool, "Shoulder", new Vector3(0, .071f, 0), new Vector3(.121f, .096f, .121f), red);
                Round(tool, "Valve", new Vector3(0, .108f, 0), new Vector3(.045f, .036f, .045f), steel);
                Round(tool, "Base collar", new Vector3(0, -.185f, 0), new Vector3(.123f, .011f, .123f), charcoal);
                Box(tool, "Reading label", new Vector3(0, -.032f, -.06f), new Vector3(.091f, .109f, .007f), tag);
                var mark = Group(tool, "Label face", new Vector3(0, 0, -.039f));
                ui.Label(mark, equipment == Equipment.Powder ? "ABC" : equipment == Equipment.CarbonDioxide ? "BC" : "K",
                    0, -.006f, .08f, .077f, .033f, Ink, true);
                Box(tool, "Lower handle", new Vector3(0, .121f, -.04f), new Vector3(.044f, .015f, .16f), charcoal);
                var handle = Box(tool, "Upper lever", new Vector3(0, .159f, -.039f), new Vector3(.049f, .016f, .16f),
                    charcoal, new Vector3(-7f, 0, 0)).transform;
                var pinHandle = Group(tool, "Safety pin", new Vector3(-.068f, .131f, -.028f));
                Round(pinHandle, "Ring rim", Vector3.zero, new Vector3(.056f, .005f, .056f), amber, new Vector3(0, 0, 90f));
                Round(pinHandle, "Ring center", new Vector3(-.006f, 0, 0), new Vector3(.036f, .003f, .036f),
                    charcoal, new Vector3(0, 0, 90f));
                Box(pinHandle, "Retainer stem", new Vector3(.025f, 0, 0), new Vector3(.053f, .009f, .009f), steel);

                var front = Group(tool, "Outlet", new Vector3(0, .108f, .16f));
                Box(tool, "Nozzle", new Vector3(0, .104f, .078f), new Vector3(.027f, .027f, .15f), charcoal);
                if (equipment == Equipment.WetChemical)
                    Box(front, "Wand tip", new Vector3(0, 0, -.013f), new Vector3(.022f, .022f, .068f), steel);
                if (equipment == Equipment.CarbonDioxide)
                    Round(front, "CO2 discharge horn", new Vector3(0, 0, -.022f), new Vector3(.078f, .046f, .078f),
                        charcoal, new Vector3(90f, 0, 0));
                if (held)
                {
                    nozzle = front;
                    pin = pinHandle;
                    lever = handle;
                }
            }

            if (held)
                Held = tool;
            return tool;
        }

        public void SetHeld(Transform parent, Equipment equipment)
        {
            if (Held != null)
                Object.Destroy(Held.gameObject);
            Held = nozzle = pin = lever = null;
            if (equipment != Equipment.Unselected)
                CreateEquipment(parent, Vector3.zero, equipment, true);
        }

        public void SetPin(bool removed)
        {
            if (pin != null)
                pin.gameObject.SetActive(!removed);
        }

        public void SetLever(bool pressed)
        {
            if (lever != null)
                lever.localRotation = Quaternion.Euler(pressed ? 0f : -7f, 0f, 0f);
        }

        public void DrawFire(FireSpread fire, float timeRatio, bool active, bool soap)
        {
            if (Target == null)
                return;
            for (int i = 0; i < zones.Length; i++)
            {
                float amount = active ? Mathf.Clamp01(1f - fire.Coverage(i)) : 0f;
                var emission = flames[i].emission;
                emission.rateOverTime = 68f * amount * (1f + timeRatio * .34f);
                var main = flames[i].main;
                main.startSizeMultiplier = .16f * Mathf.Lerp(.42f, 1.15f, amount);
                main.startSpeedMultiplier = .89f * (1f + timeRatio * .4f);
                embers[i].SetActive(active);
                ui.SetColor(embers[i], Color.Lerp(Mint, amber, amount));
            }
            var smokeEmission = smoke.emission;
            smokeEmission.rateOverTime = active ? (1f - fire.Average) * (10f + timeRatio * 8f) : 3f;
            veil.SetActive(soap);
        }

        public int HitZone(Ray aim, out Vector3 end)
        {
            var plane = new Plane(-Target.forward, Center);
            if (!plane.Raycast(aim, out float distance))
            {
                end = aim.GetPoint(2.2f);
                return -1;
            }
            end = aim.GetPoint(Mathf.Min(distance, 4.5f));
            if (distance > 4.5f)
                return -1;
            Vector3 local = Target.InverseTransformPoint(end);
            int nearest = 1;
            for (int i = 0; i < zones.Length; i++)
                if (Vector3.SqrMagnitude(local - zones[i]) < Vector3.SqrMagnitude(local - zones[nearest]))
                    nearest = i;
            return (local - zones[nearest]).sqrMagnitude <= ZoneRadius * ZoneRadius ? nearest : -1;
        }

        public void EmitAgent(Vector3 start, Vector3 end, Equipment equipment)
        {
            float distance = Vector3.Distance(start, end);
            if (distance < .05f)
                return;
            var hue = equipment == Equipment.WetChemical ? new Color(.49f, .91f, .83f, .64f) :
                equipment == Equipment.CarbonDioxide ? new Color(.83f, .94f, 1f, .55f) : new Color(1f, .88f, .76f, .68f);
            float speed = 7f;
            var emit = new ParticleSystem.EmitParams
            {
                position = start,
                velocity = (end - start).normalized * speed,
                startLifetime = distance / speed + .07f,
                startSize = equipment == Equipment.CarbonDioxide ? .11f : .056f,
                startColor = hue
            };
            for (int i = 0; i < 4; i++)
            {
                emit.velocity = (end - start).normalized * speed + Random.insideUnitSphere * .62f;
                spray.Emit(emit, 1);
            }
        }

        public void Splash(Vector3 impact)
        {
            var emit = new ParticleSystem.EmitParams
            {
                position = impact, startLifetime = .38f, startSize = .09f, startColor = Sky
            };
            for (int i = 0; i < 38; i++)
            {
                emit.velocity = Random.onUnitSphere * .96f + Vector3.up * .44f;
                spray.Emit(emit, 1);
            }
        }

        private ParticleSystem Particles(Transform parent, string name, Color color, float lifetime, float size, float speed,
            float rate, float radius, bool world, Vector3 position = default)
        {
            var origin = Group(parent, name, position);
            origin.gameObject.SetActive(false);
            origin.localRotation = Quaternion.Euler(-90, 0, 0);
            var particles = origin.gameObject.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = 270;
            main.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.startLifetime = lifetime;
            main.startSize = new ParticleSystem.MinMaxCurve(size * .48f, size);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .65f, speed);
            main.startColor = color;
            main.gravityModifier = world ? .10f : 0f;
            var emission = particles.emission;
            emission.rateOverTime = rate;
            var shape = particles.shape;
            shape.enabled = !world;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = radius * .4f;
            shape.angle = 14f;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(.92f, 0f), new GradientAlphaKey(.58f, .64f), new GradientAlphaKey(0f, 1f) });
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            fade.color = gradient;
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            origin.gameObject.SetActive(true);
            particles.Play();
            return particles;
        }
    }
}
