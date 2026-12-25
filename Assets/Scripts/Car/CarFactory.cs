using System.Collections.Generic;
using UnityEngine;

namespace ApexFormula
{
    /// <summary>
    /// Sculpted 2026-spec Formula 1 procedural car factory with 10 unlockable team liveries,
    /// lofted aerodynamic bodywork, dual-layer clearcoat shader, halo, cockpit steering wheel,
    /// compound-ring tyres, glowing carbon brake discs, and DRS rear wing.
    /// </summary>
    public static class CarFactory
    {
        public static readonly LiveryDef[] Liveries =
        {
            new LiveryDef("crimson_apex", "Crimson Apex", "APX", "APEX", 1,
                new Color(0.86f, 0.08f, 0.12f), new Color(0.10f, 0.10f, 0.13f), new Color(1.0f, 0.84f, 0.14f),
                0.52f, 0.90f, 0, "Starter Team"),
            new LiveryDef("silver_arrow", "Silver Arrow", "SLV", "AERO", 44,
                new Color(0.76f, 0.80f, 0.85f), new Color(0.08f, 0.10f, 0.12f), new Color(0.02f, 0.86f, 0.78f),
                0.85f, 0.94f, 450, "450 coins"),
            new LiveryDef("papaya_rush", "Papaya Rush", "PAP", "VELO", 4,
                new Color(0.98f, 0.44f, 0.04f), new Color(0.09f, 0.10f, 0.14f), new Color(0.18f, 0.72f, 1.0f),
                0.45f, 0.88f, 750, "750 coins"),
            new LiveryDef("cobalt_bull", "Cobalt Bull", "CBL", "VOLT", 33,
                new Color(0.07f, 0.13f, 0.34f), new Color(0.92f, 0.12f, 0.20f), new Color(1.0f, 0.82f, 0.08f),
                0.55f, 0.86f, 1000, "1000 coins"),
            new LiveryDef("emerald_gt", "Emerald British", "EMR", "ASTRA", 14,
                new Color(0.03f, 0.34f, 0.26f), new Color(0.06f, 0.10f, 0.10f), new Color(0.78f, 0.96f, 0.14f),
                0.72f, 0.92f, 1400, "1400 coins"),
            new LiveryDef("sakura_white", "Sakura Works", "SKR", "KAZE", 22,
                new Color(0.94f, 0.95f, 0.97f), new Color(0.88f, 0.12f, 0.24f), new Color(1.0f, 0.48f, 0.68f),
                0.32f, 0.94f, 1800, "1800 coins"),
            new LiveryDef("carbon_ghost", "Carbon Ghost", "CRB", "ZERO", 7,
                new Color(0.11f, 0.12f, 0.15f), new Color(0.05f, 0.05f, 0.07f), new Color(0.62f, 0.94f, 0.06f),
                0.40f, 0.82f, 2200, "2200 coins or 15 podiums"),
            new LiveryDef("solaris_gt", "Solaris Hyper", "SOL", "HELIOS", 16,
                new Color(0.96f, 0.72f, 0.08f), new Color(0.14f, 0.08f, 0.24f), new Color(1.0f, 0.28f, 0.16f),
                0.78f, 0.93f, 2800, "2800 coins"),
            new LiveryDef("neon_night", "Neon Night", "NEO", "CYBER", 88,
                new Color(0.07f, 0.08f, 0.18f), new Color(0.94f, 0.12f, 0.68f), new Color(0.10f, 0.94f, 1.0f),
                0.68f, 0.96f, 3200, "3200 coins or 3-day daily streak"),
            new LiveryDef("champion_gold", "Champion Gold", "CHP", "APEX", 99,
                new Color(0.92f, 0.74f, 0.24f), new Color(0.08f, 0.08f, 0.10f), new Color(1.0f, 0.96f, 0.76f),
                0.92f, 0.96f, 4500, "4500 coins or 10 wins")
        };

        public static GameObject CreateCar(int liveryIndex, TyreCompound compound, bool isGhost, out CarVisual visual)
        {
            LiveryDef liv = Liveries[Mathf.Clamp(liveryIndex, 0, Liveries.Length - 1)];
            var root = new GameObject(isGhost ? "GhostCar" : $"FormulaCar_{liv.TeamCode}");
            visual = root.AddComponent<CarVisual>();

            Material paintMat = CreatePaintMaterial(liv, isGhost);
            Material accentMat = CreateAccentMaterial(liv, isGhost);
            Material carbonMat = CreateCarbonMaterial(isGhost);
            Material visorMat = CreateSimpleMat(new Color(0.06f, 0.08f, 0.14f), 0.95f, 0.98f, isGhost);
            Material helmetMat = CreateSimpleMat(liv.Accent, 0.45f, 0.90f, isGhost);
            Material alloyMat = CreateSimpleMat(new Color(0.74f, 0.76f, 0.80f), 0.88f, 0.86f, isGhost);

            Shader unlit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Unlit");
            Material discMat = new Material(unlit) { color = new Color(0.18f, 0.19f, 0.21f) };
            Material rainMat = new Material(unlit) { color = new Color(0.22f, 0.04f, 0.04f) };
            Material exhaustMat = new Material(unlit) { color = new Color(0.12f, 0.12f, 0.14f) };

            var paintRenderers = new List<Renderer>();

            // 1. Sculpted Lofted Monocoque Chassis & Nose Cone
            var chassisMesh = BuildLoftedChassisMesh();
            var chassisGo = MeshPart(root.transform, "ChassisMonocoque", chassisMesh, paintMat);
            paintRenderers.Add(chassisGo.GetComponent<Renderer>());

            // 2. Sculpted Undercut Sidepods (Left & Right)
            var podMesh = BuildLoftedSidepodMesh();
            var podL = MeshPart(root.transform, "SidepodL", podMesh, paintMat, new Vector3(-0.62f, 0.38f, -0.18f), Quaternion.identity, Vector3.one);
            var podR = MeshPart(root.transform, "SidepodR", podMesh, paintMat, new Vector3(+0.62f, 0.38f, -0.18f), Quaternion.identity, new Vector3(-1f, 1f, 1f));
            paintRenderers.Add(podL.GetComponent<Renderer>());
            paintRenderers.Add(podR.GetComponent<Renderer>());

            // Sidepod radiator intake openings (carbon dark)
            BoxPart(root.transform, "IntakeL", new Vector3(-0.62f, 0.42f, 0.62f), Quaternion.identity, new Vector3(0.42f, 0.26f, 0.08f), carbonMat);
            BoxPart(root.transform, "IntakeR", new Vector3(+0.62f, 0.42f, 0.62f), Quaternion.identity, new Vector3(0.42f, 0.26f, 0.08f), carbonMat);

            // 3. Venturi Carbon Floor & Rear Diffuser
            BoxPart(root.transform, "CarbonFloor", new Vector3(0f, 0.14f, -0.18f), Quaternion.identity, new Vector3(1.86f, 0.07f, 3.65f), carbonMat);
            BoxPart(root.transform, "FloorEdgeL", new Vector3(-0.92f, 0.18f, -0.15f), Quaternion.identity, new Vector3(0.06f, 0.11f, 3.1f), accentMat);
            BoxPart(root.transform, "FloorEdgeR", new Vector3(+0.92f, 0.18f, -0.15f), Quaternion.identity, new Vector3(0.06f, 0.11f, 3.1f), accentMat);
            BoxPart(root.transform, "Diffuser", new Vector3(0f, 0.20f, -2.05f), Quaternion.Euler(-16f, 0, 0), new Vector3(1.18f, 0.22f, 0.55f), carbonMat);

            // 4. Airbox Roll-Hoop & Shark-Fin Engine Cover
            var fin = BoxPart(root.transform, "SharkFin", new Vector3(0f, 0.86f, -0.95f), Quaternion.identity, new Vector3(0.06f, 0.50f, 1.48f), paintMat);
            paintRenderers.Add(fin.GetComponent<Renderer>());
            BoxPart(root.transform, "AirboxIntake", new Vector3(0f, 0.94f, -0.15f), Quaternion.identity, new Vector3(0.32f, 0.28f, 0.45f), carbonMat);
            BoxPart(root.transform, "TCamPod", new Vector3(0f, 1.13f, -0.12f), Quaternion.identity, new Vector3(0.42f, 0.06f, 0.14f), accentMat);

            // 5. Multi-Element Front Wing (animated droop on damage)
            var fwGroup = new GameObject("FrontWingGroup").transform;
            fwGroup.SetParent(root.transform, false);
            fwGroup.localPosition = new Vector3(0f, 0.18f, 2.38f);
            visual.FrontWingGroup = fwGroup;

            var fwMain = BoxPart(fwGroup, "FWMainPlane", new Vector3(0, 0f, 0), Quaternion.Euler(4f, 0, 0), new Vector3(1.94f, 0.055f, 0.44f), paintMat);
            var fwFlap2 = BoxPart(fwGroup, "FWFlap2", new Vector3(0, 0.06f, -0.14f), Quaternion.Euler(14f, 0, 0), new Vector3(1.82f, 0.045f, 0.26f), accentMat);
            var fwFlap3 = BoxPart(fwGroup, "FWFlap3", new Vector3(0, 0.11f, -0.24f), Quaternion.Euler(22f, 0, 0), new Vector3(1.66f, 0.04f, 0.20f), carbonMat);
            BoxPart(fwGroup, "FWEndplateL", new Vector3(-0.98f, 0.14f, -0.04f), Quaternion.Euler(0, 0, -8f), new Vector3(0.05f, 0.34f, 0.54f), paintMat);
            BoxPart(fwGroup, "FWEndplateR", new Vector3(+0.98f, 0.14f, -0.04f), Quaternion.Euler(0, 0, +8f), new Vector3(0.05f, 0.34f, 0.54f), paintMat);
            paintRenderers.Add(fwMain.GetComponent<Renderer>());
            paintRenderers.Add(fwFlap2.GetComponent<Renderer>());

            // 6. Rear Wing + Animated DRS Flap + FIA Rain Light + Exhaust
            var rwRoot = new GameObject("RearWing").transform;
            rwRoot.SetParent(root.transform, false);
            rwRoot.localPosition = new Vector3(0f, 0.88f, -2.02f);

            BoxPart(rwRoot, "RWPylon", new Vector3(0, -0.28f, 0.08f), Quaternion.identity, new Vector3(0.08f, 0.58f, 0.34f), carbonMat);
            var rwMain = BoxPart(rwRoot, "RWMain", new Vector3(0, -0.05f, 0), Quaternion.Euler(8f, 0, 0), new Vector3(1.24f, 0.06f, 0.36f), paintMat);
            BoxPart(rwRoot, "RWEndL", new Vector3(-0.63f, 0.06f, -0.02f), Quaternion.identity, new Vector3(0.05f, 0.52f, 0.58f), paintMat);
            BoxPart(rwRoot, "RWEndR", new Vector3(+0.63f, 0.06f, -0.02f), Quaternion.identity, new Vector3(0.05f, 0.52f, 0.58f), paintMat);
            paintRenderers.Add(rwMain.GetComponent<Renderer>());

            var drsPivot = new GameObject("DRSFlapPivot").transform;
            drsPivot.SetParent(rwRoot, false);
            drsPivot.localPosition = new Vector3(0f, 0.14f, -0.14f);
            BoxPart(drsPivot, "DRSFlap", new Vector3(0, 0.03f, 0.10f), Quaternion.Euler(26f, 0, 0), new Vector3(1.20f, 0.045f, 0.24f), accentMat);
            visual.DrsFlap = drsPivot;

            var rainBox = BoxPart(root.transform, "FIARainLight", new Vector3(0f, 0.30f, -2.32f), Quaternion.identity, new Vector3(0.11f, 0.19f, 0.06f), rainMat);
            visual.RearRainLight = rainBox.GetComponent<Renderer>();

            var exhCyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            exhCyl.name = "ExhaustPipe";
            exhCyl.transform.SetParent(root.transform, false);
            exhCyl.transform.localPosition = new Vector3(0f, 0.44f, -2.24f);
            exhCyl.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            exhCyl.transform.localScale = new Vector3(0.14f, 0.16f, 0.14f);
            Object.Destroy(exhCyl.GetComponent<Collider>());
            exhCyl.GetComponent<Renderer>().sharedMaterial = exhaustMat;
            visual.ExhaustGlow = exhCyl.GetComponent<Renderer>();

            // 7. Cockpit, Driver Helmet, Halo Safety Hoop & Animated Steering Wheel with LEDs
            BoxPart(root.transform, "CockpitTub", new Vector3(0f, 0.54f, 0.12f), Quaternion.identity, new Vector3(0.56f, 0.22f, 0.92f), carbonMat);
            // Halo central strut + side hoops
            BoxPart(root.transform, "HaloFrontPillar", new Vector3(0f, 0.78f, 0.64f), Quaternion.Euler(-38f, 0, 0), new Vector3(0.06f, 0.36f, 0.07f), carbonMat);
            BoxPart(root.transform, "HaloBarL", new Vector3(-0.27f, 0.86f, 0.22f), Quaternion.Euler(8f, -14f, 0), new Vector3(0.065f, 0.065f, 0.86f), carbonMat);
            BoxPart(root.transform, "HaloBarR", new Vector3(+0.27f, 0.86f, 0.22f), Quaternion.Euler(8f, +14f, 0), new Vector3(0.065f, 0.065f, 0.86f), carbonMat);

            // Driver Helmet & Visor
            var helmet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            helmet.name = "DriverHelmet";
            helmet.transform.SetParent(root.transform, false);
            helmet.transform.localPosition = new Vector3(0f, 0.78f, 0.02f);
            helmet.transform.localScale = new Vector3(0.32f, 0.34f, 0.36f);
            Object.Destroy(helmet.GetComponent<Collider>());
            helmet.GetComponent<Renderer>().sharedMaterial = helmetMat;

            BoxPart(helmet.transform, "Visor", new Vector3(0f, 0.06f, 0.38f), Quaternion.identity, new Vector3(0.76f, 0.28f, 0.32f), visorMat);

            // Animated F1 Steering Wheel with 5 Shift LEDs
            var wheelPivot = new GameObject("SteeringWheel").transform;
            wheelPivot.SetParent(root.transform, false);
            wheelPivot.localPosition = new Vector3(0f, 0.64f, 0.56f);
            BoxPart(wheelPivot, "WheelBody", Vector3.zero, Quaternion.identity, new Vector3(0.28f, 0.16f, 0.04f), carbonMat);
            visual.SteeringWheel = wheelPivot;

            var ledList = new Renderer[5];
            Color[] ledCols = { Color.green, Color.green, Color.red, Color.red, new Color(0.8f, 0.2f, 1f) };
            for (int l = 0; l < 5; l++)
            {
                var lm = new Material(unlit) { color = ledCols[l] * 2.2f };
                var dot = BoxPart(wheelPivot, $"WheelLed_{l}", new Vector3((l - 2) * 0.045f, 0.065f, -0.024f),
                    Quaternion.identity, new Vector3(0.028f, 0.022f, 0.01f), lm);
                ledList[l] = dot.GetComponent<Renderer>();
            }
            visual.WheelLedDots = ledList;

            // 8. Suspension Wishbones & 4 Detailed Pirelli-Compound Wheels + Glowing Carbon Brake Discs
            var wheelSpins = new Transform[4];
            var frontSteers = new Transform[2];
            var brakeDiscs = new Renderer[4];

            Vector3[] wheelPos =
            {
                new Vector3(-0.92f, 0.35f,  1.56f), // FL
                new Vector3(+0.92f, 0.35f,  1.56f), // FR
                new Vector3(-0.94f, 0.37f, -1.48f), // RL
                new Vector3(+0.94f, 0.37f, -1.48f)  // RR
            };

            Material treadMat = CreateSimpleMat(new Color(0.11f, 0.115f, 0.125f), 0.05f, 0.28f, isGhost);
            treadMat.mainTexture = ApexGraphics.TyreTread;
            Material sideMat = CreateSimpleMat(Color.white, 0.08f, 0.35f, isGhost);
            sideMat.mainTexture = ApexGraphics.GetTyreSidewall(compound);

            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                float side = (i % 2 == 0) ? -1f : 1f;
                float radius = front ? 0.345f : 0.365f;
                float width = front ? 0.36f : 0.44f;

                // Carbon suspension wishbone arm
                BoxPart(root.transform, $"Wishbone_{i}", new Vector3(side * 0.56f, 0.36f, wheelPos[i].z),
                    Quaternion.Euler(0, 0, side * -4f), new Vector3(0.70f, 0.045f, 0.08f), carbonMat);

                var pivot = new GameObject($"WheelPivot_{i}").transform;
                pivot.SetParent(root.transform, false);
                pivot.localPosition = wheelPos[i];
                if (front) frontSteers[i] = pivot;

                // Glowing Carbon Brake Disc inside wheel hub
                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.name = $"BrakeDisc_{i}";
                disc.transform.SetParent(pivot, false);
                disc.transform.localPosition = new Vector3(-side * (width * 0.32f), 0f, 0f);
                disc.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                disc.transform.localScale = new Vector3(radius * 1.15f, 0.04f, radius * 1.15f);
                Object.Destroy(disc.GetComponent<Collider>());
                disc.GetComponent<Renderer>().sharedMaterial = discMat;
                brakeDiscs[i] = disc.GetComponent<Renderer>();

                // Rotating tyre assembly
                var spin = new GameObject($"WheelSpin_{i}").transform;
                spin.SetParent(pivot, false);
                wheelSpins[i] = spin;

                var tyre = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tyre.name = "TyreTread";
                tyre.transform.SetParent(spin, false);
                tyre.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                tyre.transform.localScale = new Vector3(radius * 2f, width * 0.5f, radius * 2f);
                Object.Destroy(tyre.GetComponent<Collider>());
                tyre.GetComponent<Renderer>().sharedMaterial = treadMat;

                // Outer compound-stripe sidewall disc + alloy wheel rim cover
                var sw = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sw.name = "SidewallRing";
                sw.transform.SetParent(spin, false);
                sw.transform.localPosition = new Vector3(side * (width * 0.505f), 0f, 0f);
                sw.transform.localRotation = Quaternion.Euler(0, side > 0 ? -90f : 90f, 0);
                sw.transform.localScale = Vector3.one * (radius * 1.98f);
                Object.Destroy(sw.GetComponent<Collider>());
                sw.GetComponent<Renderer>().sharedMaterial = sideMat;

                // 5-Spoke Alloy Wheel Hub
                for (int sp = 0; sp < 3; sp++)
                {
                    BoxPart(spin, $"Spoke_{sp}", new Vector3(side * (width * 0.48f), 0f, 0f),
                        Quaternion.Euler(sp * 60f, 0, 0), new Vector3(0.04f, radius * 1.1f, 0.055f), alloyMat);
                }
            }

            // 9. Grounded Contact Shadow Quad beneath floor
            if (!isGhost)
            {
                Shader sh = ApexGraphics.FindSafeShader("Universal Render Pipeline/Unlit");
                var shadowMat = new Material(sh);
                shadowMat.mainTexture = ApexGraphics.ContactShadow;
                shadowMat.SetFloat("_Surface", 1f);
                shadowMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                shadowMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                shadowMat.SetInt("_ZWrite", 0);
                shadowMat.renderQueue = 3000;
                shadowMat.color = new Color(0f, 0f, 0f, 0.85f);

                var sq = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sq.name = "ContactShadow";
                sq.transform.SetParent(root.transform, false);
                sq.transform.localPosition = new Vector3(0f, 0.05f, 0.05f);
                sq.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                sq.transform.localScale = new Vector3(2.45f, 5.45f, 1f);
                Object.Destroy(sq.GetComponent<Collider>());
                var mr = sq.GetComponent<Renderer>();
                mr.sharedMaterial = shadowMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            visual.WheelSpins = wheelSpins;
            visual.FrontSteerPivots = frontSteers;
            visual.BrakeDiscs = brakeDiscs;
            visual.PaintRenderers = paintRenderers.ToArray();
            visual.InitMaterials(discMat, rainMat, exhaustMat);

            return root;
        }

        private static Material CreatePaintMaterial(LiveryDef liv, bool isGhost)
        {
            if (isGhost) return CreateGhostMat(liv.Accent);
            Shader sh = ApexGraphics.FindSafeShader("ApexFormula/CarPaintURP");
            var m = new Material(sh);
            m.SetTexture("_BaseMap", ApexGraphics.GetPaintTexture(liv));
            m.SetTexture("_BumpMap", ApexGraphics.CarbonNormal);
            m.SetFloat("_BumpScale", 0.12f);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Metallic", liv.Metallic);
            m.SetFloat("_Smoothness", liv.Smoothness);
            m.SetFloat("_ClearCoat", 0.94f);
            m.SetFloat("_ClearCoatSmooth", 0.97f);
            m.SetFloat("_FlakeStrength", 0.16f);
            m.SetColor("_FresnelColor", Color.Lerp(Color.white, liv.Accent, 0.35f));
            return m;
        }

        private static Material CreateAccentMaterial(LiveryDef liv, bool isGhost)
        {
            if (isGhost) return CreateGhostMat(liv.Accent);
            Shader sh = ApexGraphics.FindSafeShader("ApexFormula/CarPaintURP");
            var m = new Material(sh);
            m.SetColor("_BaseColor", liv.Accent);
            m.SetFloat("_Metallic", 0.35f);
            m.SetFloat("_Smoothness", 0.90f);
            m.SetFloat("_ClearCoat", 0.90f);
            m.SetColor("_FresnelColor", Color.white);
            return m;
        }

        private static Material CreateCarbonMaterial(bool isGhost)
        {
            if (isGhost) return CreateGhostMat(new Color(0.5f, 0.85f, 1f));
            Shader lit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Lit");
            var m = new Material(lit);
            m.mainTexture = ApexGraphics.Carbon;
            m.mainTextureScale = new Vector2(6f, 6f);
            m.SetTexture("_BumpMap", ApexGraphics.CarbonNormal);
            m.SetColor("_BaseColor", new Color(0.20f, 0.21f, 0.24f));
            m.SetFloat("_Metallic", 0.25f);
            m.SetFloat("_Smoothness", 0.62f);
            return m;
        }

        private static Material CreateSimpleMat(Color col, float metallic, float smooth, bool isGhost)
        {
            if (isGhost) return CreateGhostMat(col);
            Shader lit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Lit");
            var m = new Material(lit);
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smooth);
            return m;
        }

        private static Material CreateGhostMat(Color tint)
        {
            Shader unlit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Unlit");
            var m = new Material(unlit);
            m.SetFloat("_Surface", 1f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = 3000;
            m.color = new Color(tint.r * 0.5f + 0.3f, tint.g * 0.7f + 0.3f, 1f, 0.32f);
            return m;
        }

        private static GameObject MeshPart(Transform parent, string name, Mesh mesh, Material mat,
            Vector3 pos = default, Quaternion rot = default, Vector3? scale = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot == default ? Quaternion.identity : rot;
            go.transform.localScale = scale ?? Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject BoxPart(Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>
        /// Generates a smooth, sleek lofted F1 monocoque + tapered nose cone mesh with proper UVs & tangents.
        /// </summary>
        private static Mesh BuildLoftedChassisMesh()
        {
            // Sections: (z, centerY, halfWidth, halfHeight)
            (float z, float cy, float rx, float ry)[] secs =
            {
                (-2.12f, 0.36f, 0.14f, 0.14f),
                (-1.72f, 0.44f, 0.28f, 0.24f),
                (-1.05f, 0.52f, 0.38f, 0.32f),
                (-0.25f, 0.55f, 0.42f, 0.34f),
                ( 0.45f, 0.48f, 0.36f, 0.24f),
                ( 1.15f, 0.40f, 0.24f, 0.16f),
                ( 1.85f, 0.30f, 0.14f, 0.10f),
                ( 2.48f, 0.21f, 0.07f, 0.05f)
            };
            return BuildLoft(secs, 14, "F1ChassisLoft");
        }

        private static Mesh BuildLoftedSidepodMesh()
        {
            (float z, float cy, float rx, float ry)[] secs =
            {
                (-1.42f, -0.05f, 0.08f, 0.09f),
                (-0.82f,  0.00f, 0.22f, 0.19f),
                (-0.10f,  0.04f, 0.32f, 0.24f),
                ( 0.48f,  0.05f, 0.30f, 0.22f),
                ( 0.80f,  0.02f, 0.22f, 0.16f)
            };
            return BuildLoft(secs, 12, "F1SidepodLoft");
        }

        private static Mesh BuildLoft((float z, float cy, float rx, float ry)[] secs, int ringSegs, string name)
        {
            int rows = secs.Length;
            int cols = ringSegs + 1;
            var verts = new Vector3[rows * cols];
            var uvs = new Vector2[rows * cols];
            var tris = new List<int>();

            for (int r = 0; r < rows; r++)
            {
                float v = r / (float)(rows - 1);
                var s = secs[r];
                for (int c = 0; c <= ringSegs; c++)
                {
                    float u = c / (float)ringSegs;
                    float ang = u * Mathf.PI * 2f;
                    // Superellipse shaping for crisp aerodynamic F1 shoulders & flat floor underside
                    float ca = Mathf.Cos(ang);
                    float sa = Mathf.Sin(ang);
                    float sx = Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), 0.72f) * s.rx;
                    float sy = Mathf.Sign(sa) * Mathf.Pow(Mathf.Abs(sa), sa < 0 ? 0.48f : 0.78f) * s.ry;
                    verts[r * cols + c] = new Vector3(sx, s.cy + sy, s.z);
                    uvs[r * cols + c] = new Vector2(u, v);
                }
            }

            for (int r = 0; r < rows - 1; r++)
            {
                for (int c = 0; c < ringSegs; c++)
                {
                    int a = r * cols + c;
                    int b = (r + 1) * cols + c;
                    int d = (r + 1) * cols + (c + 1);
                    int e = r * cols + (c + 1);
                    tris.Add(a); tris.Add(e); tris.Add(b);
                    tris.Add(b); tris.Add(e); tris.Add(d);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
