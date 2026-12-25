using System.Collections.Generic;
using UnityEngine;

namespace ApexFormula
{
    public class GantryLights : MonoBehaviour
    {
        public Renderer[] Pods;
        public Renderer[] Halos;
        private Material offMat;
        private Material redMat;
        private Material greenMat;
        private Material haloRed;
        private Material haloGreen;
        private int lastState = -99;

        public void Init(Renderer[] pods, Renderer[] halos)
        {
            Pods = pods;
            Halos = halos;
            Shader unlit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Unlit");
            offMat = new Material(unlit) { color = new Color(0.08f, 0.08f, 0.10f) };
            redMat = new Material(unlit) { color = new Color(3.2f, 0.15f, 0.12f) };
            greenMat = new Material(unlit) { color = new Color(0.25f, 3.0f, 0.45f) };
            haloRed = new Material(unlit) { color = new Color(2.2f, 0.15f, 0.12f, 0.6f) };
            haloGreen = new Material(unlit) { color = new Color(0.25f, 2.4f, 0.45f, 0.6f) };
            SetLights(0);
        }

        /// <summary>
        /// litCount: 0 = all off, 1..5 = red start sequence, -1 = GREEN GO!
        /// </summary>
        public void SetLights(int litCount)
        {
            if (litCount == lastState || Pods == null) return;
            lastState = litCount;

            for (int i = 0; i < Pods.Length; i++)
            {
                if (litCount < 0)
                {
                    Pods[i].sharedMaterial = greenMat;
                    if (Halos != null && i < Halos.Length)
                    {
                        Halos[i].enabled = true;
                        Halos[i].sharedMaterial = haloGreen;
                    }
                }
                else if (i < litCount)
                {
                    Pods[i].sharedMaterial = redMat;
                    if (Halos != null && i < Halos.Length)
                    {
                        Halos[i].enabled = true;
                        Halos[i].sharedMaterial = haloRed;
                    }
                }
                else
                {
                    Pods[i].sharedMaterial = offMat;
                    if (Halos != null && i < Halos.Length) Halos[i].enabled = false;
                }
            }
        }
    }

    /// <summary>
    /// Procedural 3D Grand Prix environment builder with WetAsphaltURP track surface,
    /// kerbs, runoff aprons, Tecpro barriers, pit lane, grandstands, DRS arches,
    /// FIA gantry, floodlights, and themed landmarks for all 6 circuits.
    /// </summary>
    public static class TrackBuilder
    {
        public static Material RoadMaterial { get; private set; }

        public static GameObject BuildCircuit(CircuitDef def, TrackSpline spline, bool rain, out GantryLights gantryLights)
        {
            var root = new GameObject($"Circuit_{def.Name}");
            float hw = spline.HalfWidth;

            BuildGround(root.transform, def);
            BuildRoadAndAprons(root.transform, def, spline, rain);
            BuildKerbsAndWalls(root.transform, def, spline, hw);
            BuildStartGridAndPitLane(root.transform, def, spline, hw);
            gantryLights = BuildGantry(root.transform, def, spline, hw);
            BuildDrsArchesAndBoards(root.transform, def, spline, hw);
            BuildGrandstandsAndScenery(root.transform, def, spline, hw);

            return root;
        }

        public static void SetRainVisuals(bool rain)
        {
            if (RoadMaterial != null)
            {
                RoadMaterial.SetFloat("_Wetness", rain ? 0.92f : 0.0f);
                RoadMaterial.SetFloat("_RainAmount", rain ? 1.0f : 0.0f);
            }
        }

        private static void BuildGround(Transform parent, CircuitDef def)
        {
            var gnd = GameObject.CreatePrimitive(PrimitiveType.Plane);
            gnd.name = "GroundPlane";
            gnd.transform.SetParent(parent, false);
            gnd.transform.position = new Vector3(160f, -0.35f, 95f);
            gnd.transform.localScale = new Vector3(145f, 1f, 145f);
            Object.Destroy(gnd.GetComponent<Collider>());

            Shader lit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Lit");
            var mat = new Material(lit);
            switch (def.Theme)
            {
                case CircuitTheme.Harbour:
                    mat.mainTexture = ApexGraphics.Asphalt;
                    mat.color = new Color(0.06f, 0.25f, 0.42f);
                    mat.SetFloat("_Smoothness", 0.86f);
                    mat.SetFloat("_Metallic", 0.12f);
                    break;
                case CircuitTheme.Desert:
                    mat.mainTexture = ApexGraphics.Sand;
                    mat.color = Color.white;
                    mat.SetFloat("_Smoothness", 0.12f);
                    break;
                case CircuitTheme.Alpine:
                    mat.mainTexture = ApexGraphics.Grass;
                    mat.color = new Color(0.75f, 0.88f, 0.72f);
                    mat.SetFloat("_Smoothness", 0.15f);
                    break;
                case CircuitTheme.Night:
                    mat.mainTexture = ApexGraphics.Concrete;
                    mat.color = new Color(0.14f, 0.16f, 0.20f);
                    mat.SetFloat("_Smoothness", 0.38f);
                    break;
                default:
                    mat.mainTexture = ApexGraphics.Grass;
                    mat.color = Color.Lerp(Color.white, def.GroundColor, 0.35f);
                    mat.SetFloat("_Smoothness", 0.18f);
                    break;
            }
            mat.mainTextureScale = new Vector2(80f, 80f);
            gnd.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void BuildRoadAndAprons(Transform parent, CircuitDef def, TrackSpline spline, bool rain)
        {
            float hw = spline.HalfWidth;
            // 1. Main asphalt ribbon using custom ApexWetAsphaltURP shader
            Shader roadSh = ApexGraphics.FindSafeShader("ApexFormula/WetAsphaltURP");
            RoadMaterial = new Material(roadSh);
            RoadMaterial.SetTexture("_BaseMap", rain ? ApexGraphics.AsphaltWet : ApexGraphics.Asphalt);
            RoadMaterial.SetTexture("_BumpMap", ApexGraphics.AsphaltNormal);
            RoadMaterial.SetTextureScale("_BaseMap", new Vector2(3.5f, spline.TotalLength * 0.085f));
            RoadMaterial.SetColor("_BaseColor", def.Night ? new Color(0.72f, 0.76f, 0.84f) : new Color(0.88f, 0.89f, 0.92f));
            RoadMaterial.SetFloat("_Wetness", rain ? 0.92f : 0.0f);
            RoadMaterial.SetFloat("_RainAmount", rain ? 1.0f : 0.0f);
            RoadMaterial.SetColor("_SkyReflectColor", def.Night ? def.AccentColor * 0.75f : def.SkyHorizon);

            CreateRibbon(parent, "RoadAsphalt", spline, -hw, hw, 0.02f, 3.0f, RoadMaterial, true);

            // 2. Elevated road embankment / side skirt so hills look grounded and solid
            Shader lit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Lit");
            var concreteMat = new Material(lit)
            {
                mainTexture = ApexGraphics.Concrete,
                color = def.Night ? new Color(0.24f, 0.26f, 0.30f) : new Color(0.62f, 0.64f, 0.68f)
            };
            concreteMat.mainTextureScale = new Vector2(2f, spline.TotalLength * 0.06f);
            CreateEmbankment(parent, "EmbankmentL", spline, -(hw + 4.2f), 0.0f, -18f, concreteMat);
            CreateEmbankment(parent, "EmbankmentR", spline, +(hw + 4.2f), 0.0f, -18f, concreteMat);

            // 3. Gravel / painted asphalt runoff strips
            var runoffMat = new Material(lit)
            {
                mainTexture = def.Theme == CircuitTheme.Night || def.Theme == CircuitTheme.Harbour ? ApexGraphics.Concrete : ApexGraphics.Gravel,
                color = def.Theme == CircuitTheme.Night ? new Color(0.16f, 0.18f, 0.24f) : Color.white
            };
            runoffMat.mainTextureScale = new Vector2(1.5f, spline.TotalLength * 0.07f);
            CreateRibbon(parent, "RunoffL", spline, -(hw + 4.2f), -(hw + 1.05f), -0.02f, 4.5f, runoffMat, false);
            CreateRibbon(parent, "RunoffR", spline, +(hw + 1.05f), +(hw + 4.2f), -0.02f, 4.5f, runoffMat, false);
        }

        private static void BuildKerbsAndWalls(Transform parent, CircuitDef def, TrackSpline spline, float hw)
        {
            Shader lit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Lit");
            var kerbMat = new Material(lit)
            {
                mainTexture = ApexGraphics.Kerb,
                color = Color.white
            };
            kerbMat.SetFloat("_Smoothness", 0.35f);
            kerbMat.mainTextureScale = new Vector2(1f, spline.TotalLength * 0.12f);

            CreateRibbon(parent, "KerbL", spline, -(hw + 1.15f), -(hw - 0.15f), 0.055f, 3.0f, kerbMat, false);
            CreateRibbon(parent, "KerbR", spline, +(hw - 0.15f), +(hw + 1.15f), 0.055f, 3.0f, kerbMat, false);

            // Tecpro safety barriers with team/circuit accent stripe
            var wallMat = new Material(lit)
            {
                mainTexture = ApexGraphics.GetSponsorBanner("APEX", def.Night ? new Color(0.10f, 0.12f, 0.18f) : new Color(0.92f, 0.93f, 0.95f), def.AccentColor),
                color = Color.white
            };
            wallMat.SetFloat("_Smoothness", 0.48f);
            wallMat.mainTextureScale = new Vector2(spline.TotalLength * 0.04f, 1f);

            CreateWall(parent, "WallL", spline, -(hw + 4.35f), 1.35f, 4.5f, wallMat, false);
            CreateWall(parent, "WallR", spline, +(hw + 4.35f), 1.35f, 4.5f, wallMat, true);

            // Neon safety rail strip for Night GP / Sunset GP
            if (def.Night || def.Theme == CircuitTheme.Sunset)
            {
                Shader unlit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Unlit");
                var neonMat = new Material(unlit) { color = def.AccentColor * (def.Night ? 2.1f : 1.1f) };
                CreateWall(parent, "NeonRailL", spline, -(hw + 4.22f), 0.16f, 5.5f, neonMat, false, 1.28f);
                CreateWall(parent, "NeonRailR", spline, +(hw + 4.22f), 0.16f, 5.5f, neonMat, true, 1.28f);
            }
        }

        private static void BuildStartGridAndPitLane(Transform parent, CircuitDef def, TrackSpline spline, float hw)
        {
            Shader unlit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Unlit");
            Shader lit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Lit");

            // Checkered start/finish line
            var checkerMat = new Material(lit) { mainTexture = ApexGraphics.Checker };
            checkerMat.mainTextureScale = new Vector2(hw * 0.9f, 1.5f);
            PlaceFlatQuad(parent, "StartFinishLine", spline, 0f, 0f, hw * 1.92f, 3.2f, 0.045f, checkerMat);

            // Staggered 12-car F1 starting grid boxes
            var lineMat = new Material(unlit) { color = new Color(0.94f, 0.95f, 0.97f) };
            for (int i = 0; i < 12; i++)
            {
                float s = -8f - i * 6.5f;
                float lat = (i % 2 == 0) ? -2.8f : 2.8f;
                PlaceFlatQuad(parent, $"GridBox_{i}", spline, s, lat, 2.7f, 0.25f, 0.042f, lineMat);
            }

            // Pit lane bay & garage structure on the right side near start/finish
            var pitMat = new Material(lit) { color = new Color(0.14f, 0.16f, 0.20f) };
            pitMat.SetFloat("_Smoothness", 0.55f);
            var pitRoofMat = new Material(lit) { color = new Color(0.88f, 0.90f, 0.94f) };
            var pitAccentMat = new Material(unlit) { color = def.AccentColor * 1.4f };

            float pitLat = hw + 8.5f;
            for (int b = -2; b <= 2; b++)
            {
                float s = b * 14f;
                Vector3 pos = spline.PosAt(s, pitLat, 2.6f);
                Quaternion rot = Quaternion.LookRotation(spline.ForwardAt(s), spline.UpAt(s));
                var box = MakeBox(parent, $"PitGarage_{b}", pos, rot, new Vector3(6.5f, 5.2f, 12.2f), pitMat);
                MakeBox(box.transform, "Roof", new Vector3(0, 2.85f, -0.8f), Quaternion.identity, new Vector3(8.5f, 0.55f, 12.6f), pitRoofMat, true);
                MakeBox(box.transform, "Fascia", new Vector3(-4.2f, 2.85f, 0f), Quaternion.identity, new Vector3(0.25f, 0.45f, 12.6f), pitAccentMat, true);
            }

            // Glowing pit-lane entry line painted on right shoulder (s = -70..-10)
            var pitGuideMat = new Material(unlit) { color = new Color(0.22f, 0.95f, 0.55f) };
            for (float s = -72f; s <= -16f; s += 8f)
            {
                PlaceFlatQuad(parent, "PitChevron", spline, s, hw - 1.3f, 0.55f, 3.6f, 0.046f, pitGuideMat);
            }
        }

        private static GantryLights BuildGantry(Transform parent, CircuitDef def, TrackSpline spline, float hw)
        {
            Shader lit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Lit");
            Shader unlit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Unlit");

            var steelMat = new Material(lit) { color = new Color(0.14f, 0.16f, 0.20f) };
            steelMat.SetFloat("_Metallic", 0.72f);
            steelMat.SetFloat("_Smoothness", 0.65f);
            var bannerMat = new Material(unlit) { mainTexture = ApexGraphics.GetSponsorBanner("APEX FORMULA", new Color(0.06f, 0.08f, 0.13f), def.AccentColor) };

            var gantryGo = new GameObject("FIAStartGantry");
            gantryGo.transform.SetParent(parent, false);
            gantryGo.transform.position = spline.PosAt(1.5f, 0f, 0f);
            gantryGo.transform.rotation = Quaternion.LookRotation(spline.ForwardAt(1.5f), spline.UpAt(1.5f));

            float span = (hw + 4.4f) * 2f;
            MakeBox(gantryGo.transform, "PillarL", new Vector3(-span * 0.5f, 4.4f, 0), Quaternion.identity, new Vector3(1.1f, 8.8f, 1.2f), steelMat, true);
            MakeBox(gantryGo.transform, "PillarR", new Vector3(+span * 0.5f, 4.4f, 0), Quaternion.identity, new Vector3(1.1f, 8.8f, 1.2f), steelMat, true);
            MakeBox(gantryGo.transform, "Beam", new Vector3(0, 8.2f, 0), Quaternion.identity, new Vector3(span + 1.2f, 1.8f, 1.4f), steelMat, true);
            MakeBox(gantryGo.transform, "BannerF", new Vector3(0, 8.2f, -0.75f), Quaternion.identity, new Vector3(span - 2f, 1.45f, 0.08f), bannerMat, true);

            // 5 Iconic FIA Start Light Pods + Volumetric Halos
            var pods = new Renderer[5];
            var halos = new Renderer[5];
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 1.45f;
                MakeBox(gantryGo.transform, $"PodHousing_{i}", new Vector3(x, 6.75f, -0.55f), Quaternion.identity, new Vector3(0.85f, 1.15f, 0.55f), steelMat, true);
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.name = $"PodBulb_{i}";
                bulb.transform.SetParent(gantryGo.transform, false);
                bulb.transform.localPosition = new Vector3(x, 6.65f, -0.85f);
                bulb.transform.localScale = Vector3.one * 0.56f;
                Object.Destroy(bulb.GetComponent<Collider>());
                pods[i] = bulb.GetComponent<Renderer>();

                var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                halo.name = $"PodHalo_{i}";
                halo.transform.SetParent(gantryGo.transform, false);
                halo.transform.localPosition = new Vector3(x, 6.65f, -1.16f);
                halo.transform.localScale = Vector3.one * 1.35f;
                Object.Destroy(halo.GetComponent<Collider>());
                halos[i] = halo.GetComponent<Renderer>();
            }

            var comp = gantryGo.AddComponent<GantryLights>();
            comp.Init(pods, halos);
            return comp;
        }

        private static void BuildDrsArchesAndBoards(Transform parent, CircuitDef def, TrackSpline spline, float hw)
        {
            Shader unlit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Unlit");
            Shader lit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Lit");
            var drsGlow = new Material(unlit) { color = new Color(0.28f, 2.2f, 0.45f) };
            var postMat = new Material(lit) { color = new Color(0.18f, 0.20f, 0.25f) };
            var brakeBoardMat = new Material(unlit) { color = new Color(0.95f, 0.22f, 0.18f) };

            // DRS Activation Arches
            if (def.DrsZones != null)
            {
                for (int z = 0; z < def.DrsZones.Length; z++)
                {
                    float sStart = def.DrsZones[z].x * spline.TotalLength;
                    var arch = new GameObject($"DRSArch_{z}");
                    arch.transform.SetParent(parent, false);
                    arch.transform.position = spline.PosAt(sStart, 0f, 0f);
                    arch.transform.rotation = Quaternion.LookRotation(spline.ForwardAt(sStart), spline.UpAt(sStart));

                    float span = (hw + 4.2f) * 2f;
                    MakeBox(arch.transform, "PostL", new Vector3(-span * 0.5f, 3.6f, 0), Quaternion.identity, new Vector3(0.55f, 7.2f, 0.55f), postMat, true);
                    MakeBox(arch.transform, "PostR", new Vector3(+span * 0.5f, 3.6f, 0), Quaternion.identity, new Vector3(0.55f, 7.2f, 0.55f), postMat, true);
                    MakeBox(arch.transform, "DrsBar", new Vector3(0, 7.0f, 0), Quaternion.identity, new Vector3(span, 0.55f, 0.65f), drsGlow, true);

                    // Green DRS activation line painted across track
                    PlaceFlatQuad(parent, $"DrsLine_{z}", spline, sStart, 0f, hw * 1.9f, 0.65f, 0.044f, drsGlow);
                }
            }

            // Corner approach 100m / 50m brake marker boards & floodlight towers
            var lampMat = new Material(unlit) { color = def.Night ? new Color(2.6f, 2.7f, 3.0f) : new Color(0.95f, 0.96f, 1.0f) };
            float step = 55f;
            for (float s = 35f; s < spline.TotalLength - 20f; s += step)
            {
                // Floodlight pylons along track
                float side = ((int)(s / step) % 2 == 0) ? -(hw + 7.2f) : (hw + 7.2f);
                Vector3 basePos = spline.PosAt(s, side, 0f);
                Quaternion rot = Quaternion.LookRotation(spline.ForwardAt(s), Vector3.up);

                var tower = new GameObject("Floodlight");
                tower.transform.SetParent(parent, false);
                tower.transform.position = basePos;
                tower.transform.rotation = rot;
                MakeBox(tower.transform, "Pole", new Vector3(0, 7.5f, 0), Quaternion.identity, new Vector3(0.45f, 15f, 0.45f), postMat, true);
                float inward = side > 0 ? -1.4f : 1.4f;
                MakeBox(tower.transform, "LampHead", new Vector3(inward, 14.8f, 0), Quaternion.identity, new Vector3(2.8f, 0.85f, 1.4f), lampMat, true);

                // Heavy braking zone marker board if high curvature ahead
                if (spline.CurvatureAt(s + 55f) > 0.012f)
                {
                    Vector3 bPos = spline.PosAt(s, -(hw + 5.2f), 1.3f);
                    MakeBox(parent, "BrakeBoard", bPos, rot, new Vector3(0.18f, 1.2f, 1.8f), brakeBoardMat);
                }
            }
        }

        private static void BuildGrandstandsAndScenery(Transform parent, CircuitDef def, TrackSpline spline, float hw)
        {
            Shader lit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Lit");
            Shader unlit = ApexGraphics.FindSafeShader("Universal Render Pipeline/Unlit");

            var standMat = new Material(lit) { mainTexture = ApexGraphics.Crowd };
            standMat.mainTextureScale = new Vector2(4f, 2f);
            var roofMat = new Material(lit) { color = new Color(0.90f, 0.92f, 0.95f) };
            var darkMat = new Material(lit) { color = new Color(0.16f, 0.18f, 0.22f) };

            // Spectator grandstands along main straight and key sectors
            float[] standPositions = { -20f, 55f, 115f, spline.TotalLength * 0.34f, spline.TotalLength * 0.68f };
            for (int i = 0; i < standPositions.Length; i++)
            {
                float s = standPositions[i];
                float side = (i < 3) ? -(hw + 14f) : (hw + 15f);
                Vector3 pos = spline.PosAt(s, side, 0f);
                Vector3 fwd = spline.ForwardAt(s);
                Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);

                var stand = new GameObject($"Grandstand_{i}");
                stand.transform.SetParent(parent, false);
                stand.transform.position = pos;
                stand.transform.rotation = rot;

                // Stepped spectator tiers + cantilevered roof
                for (int tier = 0; tier < 4; tier++)
                {
                    float offsetOut = (side > 0 ? 1f : -1f) * (tier * 1.6f);
                    MakeBox(stand.transform, $"Tier_{tier}", new Vector3(offsetOut, 1.2f + tier * 1.55f, 0),
                        Quaternion.identity, new Vector3(2.2f, 1.55f, 34f), standMat, true);
                }
                float roofX = (side > 0 ? 1f : -1f) * 2.2f;
                MakeBox(stand.transform, "Canopy", new Vector3(roofX, 8.8f, 0), Quaternion.identity, new Vector3(9.5f, 0.45f, 36f), roofMat, true);
                MakeBox(stand.transform, "BackWall", new Vector3((side > 0 ? 1f : -1f) * 6.5f, 4.4f, 0), Quaternion.identity, new Vector3(0.6f, 8.8f, 35f), darkMat, true);
            }

            // Theme-specific architectural skyline, foliage, and natural landmarks
            var rng = new System.Random(def.Name.GetHashCode());
            var buildingMat = new Material(def.Night ? unlit : lit)
            {
                mainTexture = def.Night ? ApexGraphics.WindowsNight : ApexGraphics.WindowsDay,
                color = def.Night ? new Color(1.25f, 1.25f, 1.35f) : Color.white
            };
            buildingMat.mainTextureScale = new Vector2(2f, 4f);

            var neonCapMat = new Material(unlit) { color = def.AccentColor * 2.0f };
            var foliageMat = new Material(lit)
            {
                color = def.Theme == CircuitTheme.Sakura
                    ? new Color(0.98f, 0.64f, 0.78f)
                    : (def.Theme == CircuitTheme.Desert ? new Color(0.28f, 0.48f, 0.22f) : new Color(0.14f, 0.36f, 0.16f))
            };
            var trunkMat = new Material(lit) { color = new Color(0.32f, 0.22f, 0.15f) };
            var mountainMat = new Material(lit)
            {
                mainTexture = def.Theme == CircuitTheme.Desert ? ApexGraphics.Sand : ApexGraphics.SnowRock,
                color = def.Theme == CircuitTheme.Desert ? new Color(0.82f, 0.56f, 0.36f) : new Color(0.55f, 0.62f, 0.68f)
            };

            for (int k = 0; k < 56; k++)
            {
                float s = (k / 56f) * spline.TotalLength;
                float dir = (k % 2 == 0) ? 1f : -1f;
                float dist = hw + 22f + (float)rng.NextDouble() * 44f;
                Vector3 pos = spline.PosAt(s, dir * dist, 0f);

                // Keep landmarks clear of the track spline itself
                if (IsTooCloseToTrack(spline, pos, hw + 13f)) continue;

                if (def.Theme == CircuitTheme.Night || def.Theme == CircuitTheme.Harbour)
                {
                    float w = 10f + (float)rng.NextDouble() * 14f;
                    float h = 16f + (float)rng.NextDouble() * (def.Theme == CircuitTheme.Night ? 58f : 28f);
                    float d = 10f + (float)rng.NextDouble() * 14f;
                    var b = MakeBox(parent, $"Tower_{k}", new Vector3(pos.x, h * 0.5f - 1f, pos.z),
                        Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, 0f), new Vector3(w, h, d), buildingMat);
                    if (def.Night)
                    {
                        MakeBox(b.transform, "NeonCrown", new Vector3(0, h * 0.5f + 0.3f, 0), Quaternion.identity,
                            new Vector3(w + 0.4f, 0.65f, d + 0.4f), neonCapMat, true);
                    }
                }
                else if (def.Theme == CircuitTheme.Desert || def.Theme == CircuitTheme.Alpine)
                {
                    float r = 16f + (float)rng.NextDouble() * 28f;
                    float h = 14f + (float)rng.NextDouble() * (def.Theme == CircuitTheme.Alpine ? 52f : 24f);
                    var ridge = GameObject.CreatePrimitive(def.Theme == CircuitTheme.Alpine ? PrimitiveType.Sphere : PrimitiveType.Cylinder);
                    ridge.name = $"Landmark_{k}";
                    ridge.transform.SetParent(parent, false);
                    ridge.transform.position = new Vector3(pos.x, h * 0.35f - 2f, pos.z);
                    ridge.transform.localScale = new Vector3(r, h, r * 0.85f);
                    Object.Destroy(ridge.GetComponent<Collider>());
                    ridge.GetComponent<Renderer>().sharedMaterial = mountainMat;
                }
                else
                {
                    // Lush multi-canopy trees / Sakura cherry blossom groves
                    float scale = 0.85f + (float)rng.NextDouble() * 0.85f;
                    var tree = new GameObject($"Tree_{k}");
                    tree.transform.SetParent(parent, false);
                    tree.transform.position = new Vector3(pos.x, pos.y - 0.5f, pos.z);

                    var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    trunk.transform.SetParent(tree.transform, false);
                    trunk.transform.localPosition = new Vector3(0, 2.4f * scale, 0);
                    trunk.transform.localScale = new Vector3(0.65f * scale, 2.4f * scale, 0.65f * scale);
                    Object.Destroy(trunk.GetComponent<Collider>());
                    trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

                    var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    crown.transform.SetParent(tree.transform, false);
                    crown.transform.localPosition = new Vector3(0, 5.4f * scale, 0);
                    crown.transform.localScale = new Vector3(4.8f * scale, 3.8f * scale, 4.8f * scale);
                    Object.Destroy(crown.GetComponent<Collider>());
                    crown.GetComponent<Renderer>().sharedMaterial = foliageMat;
                }
            }
        }

        private static bool IsTooCloseToTrack(TrackSpline spline, Vector3 worldPos, float minClearance)
        {
            float minSq = minClearance * minClearance;
            int step = Mathf.Max(1, spline.SampleCount / 72);
            for (int i = 0; i < spline.SampleCount; i += step)
            {
                Vector3 p = spline.GetSamplePoint(i);
                float dx = p.x - worldPos.x;
                float dz = p.z - worldPos.z;
                if (dx * dx + dz * dz < minSq) return true;
            }
            return false;
        }

        private static void CreateRibbon(Transform parent, string name, TrackSpline spline,
            float latA, float latB, float yOff, float stepMeters, Material mat, bool generateTangents)
        {
            int segs = Mathf.Max(48, Mathf.RoundToInt(spline.TotalLength / stepMeters));
            var verts = new Vector3[(segs + 1) * 2];
            var norms = new Vector3[(segs + 1) * 2];
            var tangs = generateTangents ? new Vector4[(segs + 1) * 2] : null;
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new int[segs * 6];

            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float s = t * spline.TotalLength;
                Vector3 pA = spline.PosAt(s, latA, yOff);
                Vector3 pB = spline.PosAt(s, latB, yOff);
                Vector3 up = spline.UpAt(s);
                Vector3 right = spline.RightAt(s);

                int v = i * 2;
                verts[v] = pA;
                verts[v + 1] = pB;
                norms[v] = up;
                norms[v + 1] = up;
                uvs[v] = new Vector2(0f, t);
                uvs[v + 1] = new Vector2(1f, t);

                if (tangs != null)
                {
                    Vector4 tg = new Vector4(right.x, right.y, right.z, 1f);
                    tangs[v] = tg;
                    tangs[v + 1] = tg;
                }

                if (i < segs)
                {
                    int ti = i * 6;
                    // Clockwise winding facing UP (+Y)
                    tris[ti] = v;
                    tris[ti + 1] = v + 2;
                    tris[ti + 2] = v + 1;
                    tris[ti + 3] = v + 1;
                    tris[ti + 4] = v + 2;
                    tris[ti + 5] = v + 3;
                }
            }

            var mesh = new Mesh { name = name, indexFormat = verts.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            if (tangs != null) mesh.tangents = tangs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void CreateEmbankment(Transform parent, string name, TrackSpline spline, float lat, float topOff, float bottomY, Material mat)
        {
            int segs = Mathf.Max(48, Mathf.RoundToInt(spline.TotalLength / 6.0f));
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new int[segs * 6];
            bool flip = lat < 0f;

            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float s = t * spline.TotalLength;
                Vector3 top = spline.PosAt(s, lat, topOff);
                Vector3 bot = new Vector3(top.x, Mathf.Min(bottomY, top.y - 4f), top.z);

                int v = i * 2;
                verts[v] = top;
                verts[v + 1] = bot;
                uvs[v] = new Vector2(t, 1f);
                uvs[v + 1] = new Vector2(t, 0f);

                if (i < segs)
                {
                    int ti = i * 6;
                    if (!flip)
                    {
                        tris[ti] = v; tris[ti + 1] = v + 2; tris[ti + 2] = v + 1;
                        tris[ti + 3] = v + 1; tris[ti + 4] = v + 2; tris[ti + 5] = v + 3;
                    }
                    else
                    {
                        tris[ti] = v; tris[ti + 1] = v + 1; tris[ti + 2] = v + 2;
                        tris[ti + 3] = v + 1; tris[ti + 4] = v + 3; tris[ti + 5] = v + 2;
                    }
                }
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void CreateWall(Transform parent, string name, TrackSpline spline,
            float lat, float height, float stepMeters, Material mat, bool faceLeft, float baseY = 0f)
        {
            int segs = Mathf.Max(48, Mathf.RoundToInt(spline.TotalLength / stepMeters));
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new int[segs * 6];

            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float s = t * spline.TotalLength;
                Vector3 bot = spline.PosAt(s, lat, baseY);
                Vector3 top = spline.PosAt(s, lat, baseY + height);

                int v = i * 2;
                verts[v] = bot;
                verts[v + 1] = top;
                uvs[v] = new Vector2(t, 0f);
                uvs[v + 1] = new Vector2(t, 1f);

                if (i < segs)
                {
                    int ti = i * 6;
                    if (faceLeft)
                    {
                        tris[ti] = v; tris[ti + 1] = v + 1; tris[ti + 2] = v + 2;
                        tris[ti + 3] = v + 1; tris[ti + 4] = v + 3; tris[ti + 5] = v + 2;
                    }
                    else
                    {
                        tris[ti] = v; tris[ti + 1] = v + 2; tris[ti + 2] = v + 1;
                        tris[ti + 3] = v + 1; tris[ti + 4] = v + 2; tris[ti + 5] = v + 3;
                    }
                }
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void PlaceFlatQuad(Transform parent, string name, TrackSpline spline,
            float s, float lat, float width, float length, float yOff, Material mat)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.position = spline.PosAt(s, lat, yOff);
            quad.transform.rotation = Quaternion.LookRotation(-spline.UpAt(s), spline.ForwardAt(s));
            quad.transform.localScale = new Vector3(width, length, 1f);
            Object.Destroy(quad.GetComponent<Collider>());
            var mr = quad.GetComponent<Renderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static GameObject MakeBox(Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale, Material mat, bool local = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            if (local)
            {
                go.transform.localPosition = pos;
                go.transform.localRotation = rot;
            }
            else
            {
                go.transform.position = pos;
                go.transform.rotation = rot;
            }
            go.transform.localScale = scale;
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
