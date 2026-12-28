using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ApexFormula
{
    /// <summary>
    /// Procedural PBR texture generator, environment cubemap synthesizer,
    /// URP Volume post-processing controller, and mobile-safe shader/material factory.
    /// </summary>
    public static class ApexGraphics
    {
        private static readonly Dictionary<string, Texture2D> TexCache = new();
        private static readonly Dictionary<string, Cubemap> CubeCache = new();

        private static Material skyMat;
        private static Volume postVolume;
        private static Bloom bloom;
        private static Vignette vignette;
        private static ChromaticAberration chroma;
        private static ColorAdjustments colorAdj;
        private static Tonemapping tonemapping;
        private static Light mainLight;
        private static QualityTier appliedTier = QualityTier.High;

        public static Texture2D Asphalt => GetOrCreate("asphalt", () => BuildAsphalt(256, false));
        public static Texture2D AsphaltWet => GetOrCreate("asphalt_wet", () => BuildAsphalt(256, true));
        public static Texture2D AsphaltNormal => GetOrCreate("asphalt_nrm", () => BuildAsphaltNormal(256));
        public static Texture2D Carbon => GetOrCreate("carbon", () => BuildCarbon(128));
        public static Texture2D CarbonNormal => GetOrCreate("carbon_nrm", () => BuildCarbonNormal(128));
        public static Texture2D Grass => GetOrCreate("grass", () => BuildTerrainTex(256, new Color(0.16f, 0.34f, 0.13f), new Color(0.24f, 0.44f, 0.17f)));
        public static Texture2D Sand => GetOrCreate("sand", () => BuildTerrainTex(256, new Color(0.76f, 0.58f, 0.36f), new Color(0.84f, 0.68f, 0.46f)));
        public static Texture2D SnowRock => GetOrCreate("snowrock", () => BuildTerrainTex(256, new Color(0.32f, 0.38f, 0.34f), new Color(0.68f, 0.72f, 0.76f)));
        public static Texture2D Concrete => GetOrCreate("concrete", () => BuildTerrainTex(256, new Color(0.56f, 0.58f, 0.60f), new Color(0.66f, 0.68f, 0.70f)));
        public static Texture2D Gravel => GetOrCreate("gravel", () => BuildTerrainTex(256, new Color(0.50f, 0.47f, 0.42f), new Color(0.62f, 0.59f, 0.54f)));
        public static Texture2D Kerb => GetOrCreate("kerb", () => BuildKerb(128));
        public static Texture2D TyreTread => GetOrCreate("tyre_tread", () => BuildTyreTread(128));
        public static Texture2D ContactShadow => GetOrCreate("contact_shadow", () => BuildContactShadow(128));
        public static Texture2D Crowd => GetOrCreate("crowd", () => BuildCrowd(256));
        public static Texture2D WindowsDay => GetOrCreate("win_day", () => BuildWindows(256, false));
        public static Texture2D WindowsNight => GetOrCreate("win_night", () => BuildWindows(256, true));
        public static Texture2D Checker => GetOrCreate("checker", () => BuildChecker(128));
        public static Texture2D SoftParticle => GetOrCreate("soft_part", () => BuildRadial(64));

        public static Shader FindSafeShader(string preferred, string fallback = "Universal Render Pipeline/Lit")
        {
            Shader s = Shader.Find(preferred);
            if (s != null) return s;
            s = Shader.Find(fallback);
            if (s != null) return s;
            return Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Standard");
        }

        public static Texture2D GetPaintTexture(LiveryDef liv)
        {
            return GetOrCreate($"paint_{liv.Id}", () =>
            {
                const int W = 256, H = 256;
                var cols = new Color32[W * H];
                for (int y = 0; y < H; y++)
                {
                    float v = y / (float)H;
                    for (int x = 0; x < W; x++)
                    {
                        float u = x / (float)W;
                        Color c = liv.Primary;

                        // Dynamic diagonal racing stripes & nose accent swoosh
                        float diag = u * 0.75f + v * 0.65f;
                        if (diag > 0.72f && diag < 0.88f) c = liv.Secondary;
                        else if (diag >= 0.88f && diag < 0.93f) c = liv.Accent;

                        // Center aero pinstripe
                        float centerDist = Mathf.Abs(u - 0.5f);
                        if (centerDist < 0.025f) c = Color.Lerp(c, liv.Accent, 0.85f);

                        // Subtle carbon rear cowling blend
                        if (v < 0.18f) c = Color.Lerp(new Color(0.08f, 0.085f, 0.1f), c, v / 0.18f);

                        // Micro metallic grain
                        float grain = (Hash(x, y) - 0.5f) * 0.03f;
                        c.r = Mathf.Clamp01(c.r + grain);
                        c.g = Mathf.Clamp01(c.g + grain);
                        c.b = Mathf.Clamp01(c.b + grain);
                        cols[y * W + x] = c;
                    }
                }
                return FromPixels(W, H, cols, true, true);
            });
        }

        public static Texture2D GetTyreSidewall(TyreCompound compound)
        {
            return GetOrCreate($"tyre_sw_{compound}", () =>
            {
                const int S = 256;
                var cols = new Color32[S * S];
                Color ringCol = TyreSpecs.GetColor(compound);
                Color rubber = new Color(0.09f, 0.095f, 0.105f);
                Color darkRubber = new Color(0.05f, 0.055f, 0.06f);
                for (int y = 0; y < S; y++)
                {
                    for (int x = 0; x < S; x++)
                    {
                        float dx = (x - S * 0.5f) / (S * 0.5f);
                        float dy = (y - S * 0.5f) / (S * 0.5f);
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float ang = Mathf.Atan2(dy, dx);
                        Color c = Color.Lerp(darkRubber, rubber, Mathf.SmoothStep(0.45f, 0.95f, r));

                        // Pirelli-style twin arc compound stripe
                        bool inRing = r > 0.67f && r < 0.77f;
                        float aNorm = Mathf.Repeat(ang * Mathf.Rad2Deg + 360f, 180f);
                        bool inArc = aNorm > 16f && aNorm < 164f;
                        if (inRing && inArc)
                        {
                            c = ringCol;
                        }
                        // Inner rim edge bevel
                        if (r > 0.54f && r < 0.58f) c = new Color(0.28f, 0.30f, 0.34f);

                        cols[y * S + x] = c;
                    }
                }
                return FromPixels(S, S, cols, false, false);
            });
        }

        public static Texture2D GetSponsorBanner(string word, Color bg, Color fg)
        {
            return GetOrCreate($"banner_{word}_{ColorUtility.ToHtmlStringRGB(bg)}", () =>
            {
                const int W = 256, H = 64;
                var cols = new Color32[W * H];
                for (int y = 0; y < H; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        Color c = bg;
                        if (y < 6 || y >= H - 6) c = fg;
                        else if (((x + y) / 14) % 2 == 0 && (x < 28 || x > W - 28)) c = Color.Lerp(bg, fg, 0.75f);
                        cols[y * W + x] = c;
                    }
                }
                // Draw stylized racing bar motif in center
                for (int y = 20; y < 44; y++)
                {
                    for (int x = 44; x < W - 44; x++)
                    {
                        int cell = (x - 44) / 16;
                        int lx = (x - 44) % 16;
                        int ly = y - 20;
                        if (lx < 11 && ((cell % 3 == 0 && (lx < 3 || ly < 4 || ly > 19 || (ly > 9 && ly < 14))) ||
                                        (cell % 3 == 1 && (lx < 3 || lx > 7 || ly < 4 || ly > 19)) ||
                                        (cell % 3 == 2 && (lx < 3 || (ly < 11 && lx > 7) || ly < 4 || (ly > 9 && ly < 13)))))
                        {
                            cols[y * W + x] = fg;
                        }
                    }
                }
                return FromPixels(W, H, cols, true, false);
            });
        }

        public static void ApplyEnvironment(CircuitDef def, bool rain)
        {
            // Main directional sun / moon light
            if (mainLight == null)
            {
                var lightGo = GameObject.Find("ApexSunLight") ?? new GameObject("ApexSunLight");
                mainLight = lightGo.GetComponent<Light>() ?? lightGo.AddComponent<Light>();
                mainLight.type = LightType.Directional;
            }

            mainLight.transform.rotation = Quaternion.Euler(def.SunElevation, def.SunAzimuth, 0f);
            Color sunCol = rain ? Color.Lerp(def.SunColor, new Color(0.68f, 0.76f, 0.88f), 0.55f) : def.SunColor;
            mainLight.color = sunCol;
            mainLight.intensity = rain ? def.SunIntensity * 0.65f : def.SunIntensity;
            mainLight.shadows = appliedTier == QualityTier.Low30 ? LightShadows.None : LightShadows.Soft;
            mainLight.shadowStrength = def.Night ? 0.55f : (rain ? 0.45f : 0.78f);

            // Sky dome + procedural skybox material
            Shader skySh = FindSafeShader("ApexFormula/SkyDomeURP", "Universal Render Pipeline/Unlit");
            if (skyMat == null || skyMat.shader != skySh) skyMat = new Material(skySh);

            Color zen = rain ? Color.Lerp(def.SkyZenith, new Color(0.12f, 0.16f, 0.22f), 0.65f) : def.SkyZenith;
            Color hor = rain ? Color.Lerp(def.SkyHorizon, new Color(0.32f, 0.38f, 0.46f), 0.65f) : def.SkyHorizon;
            skyMat.SetColor("_ZenithColor", zen);
            skyMat.SetColor("_HorizonColor", hor);
            skyMat.SetColor("_GroundColor", def.GroundColor * 0.45f);
            skyMat.SetColor("_SunColor", sunCol);
            skyMat.SetVector("_SunDir", -mainLight.transform.forward);
            skyMat.SetColor("_CloudTint", rain ? new Color(0.42f, 0.46f, 0.52f) : Color.Lerp(Color.white, def.SunColor, 0.35f));
            skyMat.SetFloat("_CloudCoverage", rain ? 0.88f : (def.Night ? 0.25f : 0.48f));
            skyMat.SetFloat("_NightFactor", def.Night ? 1f : 0f);
            RenderSettings.skybox = skyMat;

            // Ambient & reflection cubemap
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = zen * (def.Night ? 0.65f : 0.9f);
            RenderSettings.ambientEquatorColor = hor * (def.Night ? 0.45f : 0.7f);
            RenderSettings.ambientGroundColor = def.GroundColor * 0.38f;

            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = GetReflectionCube(def, rain);
            RenderSettings.reflectionIntensity = rain ? 1.15f : (def.Night ? 1.10f : 0.95f);

            // Exponential atmospheric fog
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(hor, def.FogColor, 0.55f);
            RenderSettings.fogDensity = rain ? 0.0024f : (def.Night ? 0.0016f : 0.00095f);

            EnsurePostProcessing(def, rain);
            DynamicGI.UpdateEnvironment();
        }

        public static void EnsurePostProcessing(CircuitDef def, bool rain)
        {
            if (postVolume == null)
            {
                var go = GameObject.Find("ApexPostVolume") ?? new GameObject("ApexPostVolume");
                postVolume = go.GetComponent<Volume>() ?? go.AddComponent<Volume>();
                postVolume.isGlobal = true;
                postVolume.priority = 10f;
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();

                tonemapping = profile.Add<Tonemapping>(true);
                tonemapping.mode.Override(TonemappingMode.ACES);

                bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(0.92f);
                bloom.intensity.Override(0.45f);
                bloom.scatter.Override(0.68f);

                vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0.18f);
                vignette.smoothness.Override(0.45f);

                chroma = profile.Add<ChromaticAberration>(true);
                chroma.intensity.Override(0.02f);

                colorAdj = profile.Add<ColorAdjustments>(true);
                colorAdj.contrast.Override(14f);
                colorAdj.saturation.Override(16f);
                colorAdj.postExposure.Override(0.12f);

                postVolume.profile = profile;
            }

            if (bloom != null)
            {
                bloom.active = appliedTier != QualityTier.Low30;
                bloom.intensity.Override(def.Night ? 0.78f : (rain ? 0.52f : 0.42f));
            }

            if (colorAdj != null)
            {
                colorAdj.saturation.Override(rain ? 6f : (def.Night ? 22f : 16f));
                colorAdj.postExposure.Override(def.Night ? 0.25f : (rain ? -0.05f : 0.10f));
            }
        }

        public static void SetSpeedPostFX(float speed01, bool boosting, bool damaged)
        {
            if (vignette != null)
            {
                float targetV = SaveData.ReducedMotion ? 0.12f : 0.16f + speed01 * 0.14f + (boosting ? 0.12f : 0f);
                vignette.intensity.Override(targetV);
                vignette.color.Override(damaged ? new Color(0.55f, 0.05f, 0.05f) : (boosting ? new Color(0.02f, 0.12f, 0.28f) : Color.black));
            }
            if (chroma != null)
            {
                chroma.active = !SaveData.ReducedMotion && appliedTier >= QualityTier.Medium;
                chroma.intensity.Override(Mathf.Clamp01(speed01 * 0.10f + (boosting ? 0.24f : 0f)));
            }
        }

        public static void ApplyQualityTier(QualityTier tier)
        {
            QualityTier resolved = tier == QualityTier.Auto ? RecommendedInitialTier() : tier;
            appliedTier = resolved;

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                switch (resolved)
                {
                    case QualityTier.Low30:
                        urp.renderScale = 0.75f;
                        urp.msaaSampleCount = 1;
                        urp.shadowDistance = 45f;
                        break;
                    case QualityTier.Medium:
                        urp.renderScale = 0.88f;
                        urp.msaaSampleCount = 2;
                        urp.shadowDistance = 85f;
                        break;
                    case QualityTier.High:
                        urp.renderScale = 1.0f;
                        urp.msaaSampleCount = 4;
                        urp.shadowDistance = 120f;
                        break;
                    case QualityTier.Ultra:
                        urp.renderScale = 1.1f;
                        urp.msaaSampleCount = 4;
                        urp.shadowDistance = 160f;
                        break;
                }
            }

            if (mainLight != null)
            {
                mainLight.shadows = resolved == QualityTier.Low30 ? LightShadows.None : LightShadows.Soft;
            }

            Application.targetFrameRate = resolved == QualityTier.Low30 ? 30 :
                (resolved == QualityTier.Ultra && Screen.currentResolution.refreshRate >= 90 ? 90 : 60);
        }

        public static QualityTier RecommendedInitialTier()
        {
            int memMb = SystemInfo.systemMemorySize;
            int cores = SystemInfo.processorCount;
            if (memMb >= 6000 && cores >= 8) return QualityTier.High;
            if (memMb >= 3500 && cores >= 6) return QualityTier.Medium;
            return QualityTier.Low30;
        }

        private static Cubemap GetReflectionCube(CircuitDef def, bool rain)
        {
            string key = $"cube_{def.Name}_{rain}";
            if (CubeCache.TryGetValue(key, out var cached) && cached != null) return cached;

            const int S = 32;
            var cube = new Cubemap(S, TextureFormat.RGBA32, true);
            Color zen = rain ? Color.Lerp(def.SkyZenith, Color.gray, 0.5f) : def.SkyZenith;
            Color hor = rain ? Color.Lerp(def.SkyHorizon, Color.gray, 0.5f) : def.SkyHorizon;
            Color gnd = def.GroundColor * 0.35f;

            CubemapFace[] faces =
            {
                CubemapFace.PositiveX, CubemapFace.NegativeX,
                CubemapFace.PositiveY, CubemapFace.NegativeY,
                CubemapFace.PositiveZ, CubemapFace.NegativeZ
            };

            foreach (var face in faces)
            {
                var pixels = new Color[S * S];
                for (int y = 0; y < S; y++)
                {
                    for (int x = 0; x < S; x++)
                    {
                        Vector3 d = FaceDir(face, (x + 0.5f) / S * 2f - 1f, (y + 0.5f) / S * 2f - 1f);
                        Color c = d.y >= 0 ? Color.Lerp(hor, zen, Mathf.Pow(d.y, 0.55f)) : Color.Lerp(hor * 0.6f, gnd, Mathf.Clamp01(-d.y * 2f));
                        if (def.Night && Mathf.Abs(d.y) < 0.25f)
                        {
                            c += def.AccentColor * 0.35f;
                        }
                        pixels[y * S + x] = c;
                    }
                }
                cube.SetPixels(pixels, face);
            }
            cube.Apply(true);
            CubeCache[key] = cube;
            return cube;
        }

        private static Vector3 FaceDir(CubemapFace f, float u, float v) => f switch
        {
            CubemapFace.PositiveX => new Vector3(1, -v, -u).normalized,
            CubemapFace.NegativeX => new Vector3(-1, -v, u).normalized,
            CubemapFace.PositiveY => new Vector3(u, 1, v).normalized,
            CubemapFace.NegativeY => new Vector3(u, -1, -v).normalized,
            CubemapFace.PositiveZ => new Vector3(u, -v, 1).normalized,
            _ => new Vector3(-u, -v, -1).normalized
        };

        private static Texture2D GetOrCreate(string key, System.Func<Texture2D> build)
        {
            if (TexCache.TryGetValue(key, out var t) && t != null) return t;
            t = build();
            TexCache[key] = t;
            return t;
        }

        private static Texture2D BuildAsphalt(int s, bool wet)
        {
            var cols = new Color32[s * s];
            float baseL = wet ? 0.14f : 0.22f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float n1 = Hash(x, y) * 0.08f;
                    float n2 = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.06f;
                    float l = Mathf.Clamp01(baseL + n1 + n2 - 0.04f);
                    cols[y * s + x] = new Color(l, l * 1.01f, l * 1.04f);
                }
            }
            return FromPixels(s, s, cols, true, true);
        }

        private static Texture2D BuildAsphaltNormal(int s)
        {
            var h = new float[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    h[y * s + x] = Hash(x, y) * 0.65f + Mathf.PerlinNoise(x * 0.12f, y * 0.12f) * 0.35f;
            return HeightToNormal(s, h, 2.2f);
        }

        private static Texture2D BuildCarbon(int s)
        {
            var cols = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    int tx = (x / 4) % 2;
                    int ty = (y / 4) % 2;
                    bool warp = ((x + y) / 4) % 2 == 0;
                    float v = warp ? (0.11f + (x % 4) * 0.02f) : (0.07f + (y % 4) * 0.015f);
                    if (tx == ty) v += 0.02f;
                    cols[y * s + x] = new Color(v, v * 1.02f, v * 1.08f);
                }
            }
            return FromPixels(s, s, cols, true, true);
        }

        private static Texture2D BuildCarbonNormal(int s)
        {
            var h = new float[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    h[y * s + x] = (((x + y) / 4) % 2 == 0) ? 0.7f : 0.3f;
            return HeightToNormal(s, h, 1.5f);
        }

        private static Texture2D BuildTerrainTex(int s, Color a, Color b)
        {
            var cols = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.7f + Hash(x, y) * 0.3f;
                    cols[y * s + x] = Color.Lerp(a, b, n);
                }
            }
            return FromPixels(s, s, cols, true, true);
        }

        private static Texture2D BuildKerb(int s)
        {
            var cols = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                bool red = (y / (s / 4)) % 2 == 0;
                Color c = red ? new Color(0.88f, 0.14f, 0.14f) : new Color(0.94f, 0.94f, 0.96f);
                for (int x = 0; x < s; x++)
                {
                    float wear = (Hash(x, y) - 0.5f) * 0.06f;
                    cols[y * s + x] = new Color(Mathf.Clamp01(c.r + wear), Mathf.Clamp01(c.g + wear), Mathf.Clamp01(c.b + wear));
                }
            }
            return FromPixels(s, s, cols, true, true);
        }

        private static Texture2D BuildTyreTread(int s)
        {
            var cols = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float v = 0.085f + Hash(x, y) * 0.025f;
                    if (x % 24 < 3) v *= 0.6f; // subtle wet/slick channel
                    cols[y * s + x] = new Color(v, v, v * 1.04f);
                }
            }
            return FromPixels(s, s, cols, true, true);
        }

        private static Texture2D BuildContactShadow(int s)
        {
            var cols = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float u = (x / (float)(s - 1)) * 2f - 1f;
                    float v = (y / (float)(s - 1)) * 2f - 1f;
                    float d = Mathf.Sqrt(u * u * 1.35f + v * v * 0.95f);
                    float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.35f, 0.96f, d)) * 0.78f;
                    cols[y * s + x] = new Color(0f, 0f, 0f, a);
                }
            }
            return FromPixels(s, s, cols, false, false);
        }

        private static Texture2D BuildCrowd(int s)
        {
            var cols = new Color32[s * s];
            Color[] palette =
            {
                new Color(0.88f, 0.16f, 0.16f), new Color(0.14f, 0.55f, 0.95f),
                new Color(0.95f, 0.78f, 0.12f), new Color(0.92f, 0.94f, 0.96f),
                new Color(0.18f, 0.80f, 0.42f), new Color(0.12f, 0.14f, 0.18f)
            };
            for (int y = 0; y < s; y++)
            {
                bool rowBench = (y % 16) < 4;
                for (int x = 0; x < s; x++)
                {
                    if (rowBench) cols[y * s + x] = new Color(0.16f, 0.18f, 0.22f);
                    else
                    {
                        int cell = (x / 8) * 31 + (y / 16) * 97;
                        cols[y * s + x] = palette[Mathf.Abs(cell) % palette.Length] * (0.75f + Hash(x, y) * 0.25f);
                    }
                }
            }
            return FromPixels(s, s, cols, true, true);
        }

        private static Texture2D BuildWindows(int s, bool night)
        {
            var cols = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool frame = (x % 16) < 3 || (y % 20) < 4;
                    if (frame)
                    {
                        cols[y * s + x] = night ? new Color(0.06f, 0.07f, 0.10f) : new Color(0.24f, 0.28f, 0.34f);
                    }
                    else
                    {
                        float rnd = Hash(x / 16, y / 20);
                        if (night)
                        {
                            cols[y * s + x] = rnd > 0.42f
                                ? Color.Lerp(new Color(0.95f, 0.82f, 0.52f), new Color(0.45f, 0.82f, 1.0f), Hash(x / 16 + 7, y / 20))
                                : new Color(0.08f, 0.10f, 0.16f);
                        }
                        else
                        {
                            cols[y * s + x] = Color.Lerp(new Color(0.32f, 0.48f, 0.66f), new Color(0.62f, 0.78f, 0.92f), rnd);
                        }
                    }
                }
            }
            return FromPixels(s, s, cols, true, true);
        }

        private static Texture2D BuildChecker(int s)
        {
            var cols = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    cols[y * s + x] = (((x / 16) + (y / 16)) % 2 == 0) ? Color.white : new Color(0.07f, 0.07f, 0.09f);
            return FromPixels(s, s, cols, true, true);
        }

        private static Texture2D BuildRadial(int s)
        {
            var cols = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x / (float)(s - 1)) * 2f - 1f;
                    float dy = (y / (float)(s - 1)) * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    a = a * a;
                    cols[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            return FromPixels(s, s, cols, false, false);
        }

        private static Texture2D HeightToNormal(int s, float[] h, float strength)
        {
            var cols = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                int ym = (y - 1 + s) % s;
                int yp = (y + 1) % s;
                for (int x = 0; x < s; x++)
                {
                    int xm = (x - 1 + s) % s;
                    int xp = (x + 1) % s;
                    float dx = (h[y * s + xp] - h[y * s + xm]) * strength;
                    float dy = (h[yp * s + x] - h[ym * s + x]) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    cols[y * s + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true, true);
            tex.SetPixels32(cols);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(true);
            return tex;
        }

        private static Texture2D FromPixels(int w, int h, Color32[] cols, bool wrapU, bool wrapV)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            tex.SetPixels32(cols);
            tex.wrapModeU = wrapU ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            tex.wrapModeV = wrapV ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            tex.Apply(true);
            return tex;
        }

        private static float Hash(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7FFFFFFF) / (float)0x7FFFFFFF;
        }
    }
}
