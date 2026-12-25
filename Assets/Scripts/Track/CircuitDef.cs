using UnityEngine;

namespace ApexFormula
{
    /// <summary>
    /// Six AAA Grand Prix circuits with 3D elevation profiles, banked corners,
    /// DRS zones, atmospheric lighting, and signature architectural landmarks.
    /// </summary>
    public class CircuitDef
    {
        public string Name;
        public string Location;
        public string Tagline;
        public CircuitTheme Theme;
        public float HalfWidth;
        public bool Night;
        public float SunElevation;
        public float SunAzimuth;
        public float SunIntensity;
        public Color SunColor;
        public Color SkyZenith;
        public Color SkyHorizon;
        public Color FogColor;
        public Color GroundColor;
        public Color AccentColor;
        public Vector3[] ControlPoints; // x, elevation y, z
        public float[] BankAnglesDeg;   // corner banking at each control point
        public Vector2[] DrsZones;      // normalized [startT, endT] along spline

        private static CircuitDef[] all;
        public static CircuitDef[] All => all ??= BuildAll();

        private static CircuitDef[] BuildAll()
        {
            return new[]
            {
                // 1. HARBOUR GP (Monaco-inspired waterfront street circuit)
                new CircuitDef
                {
                    Name = "Harbour GP",
                    Location = "MONTE CARLO BAY",
                    Tagline = "Tight marina chicanes & high-speed tunnel sweep.",
                    Theme = CircuitTheme.Harbour,
                    HalfWidth = 9.5f,
                    Night = false,
                    SunElevation = 42f,
                    SunAzimuth = 138f,
                    SunIntensity = 1.45f,
                    SunColor = new Color(1.0f, 0.96f, 0.88f),
                    SkyZenith = new Color(0.08f, 0.30f, 0.68f),
                    SkyHorizon = new Color(0.62f, 0.82f, 0.96f),
                    FogColor = new Color(0.66f, 0.82f, 0.94f),
                    GroundColor = new Color(0.14f, 0.38f, 0.52f),
                    AccentColor = new Color(0.05f, 0.78f, 0.96f),
                    ControlPoints = new[]
                    {
                        new Vector3(0, 0f, 0),
                        new Vector3(0, 0f, 160),
                        new Vector3(55, 3.5f, 275),
                        new Vector3(175, 7.0f, 310),
                        new Vector3(265, 5.5f, 235),
                        new Vector3(235, 2.0f, 125),
                        new Vector3(320, 0.5f, 30),
                        new Vector3(310, 0f, -110),
                        new Vector3(185, 0f, -165),
                        new Vector3(70, 0f, -135)
                    },
                    BankAnglesDeg = new[] { 0f, 0f, 4f, 5f, 6f, -4f, 4f, 5f, 3f, 2f },
                    DrsZones = new[] { new Vector2(0.02f, 0.14f), new Vector2(0.72f, 0.86f) }
                },

                // 2. DESERT GP (Bahrain / Abu Dhabi flowing high-speed circuit)
                new CircuitDef
                {
                    Name = "Desert GP",
                    Location = "SAKHIR DUNES",
                    Tagline = "Blistering straights & heavy braking hairpins.",
                    Theme = CircuitTheme.Desert,
                    HalfWidth = 10.5f,
                    Night = false,
                    SunElevation = 34f,
                    SunAzimuth = 225f,
                    SunIntensity = 1.65f,
                    SunColor = new Color(1.0f, 0.91f, 0.72f),
                    SkyZenith = new Color(0.16f, 0.38f, 0.72f),
                    SkyHorizon = new Color(0.92f, 0.78f, 0.56f),
                    FogColor = new Color(0.88f, 0.76f, 0.58f),
                    GroundColor = new Color(0.78f, 0.60f, 0.38f),
                    AccentColor = new Color(0.98f, 0.62f, 0.12f),
                    ControlPoints = new[]
                    {
                        new Vector3(0, 0f, 0),
                        new Vector3(0, 0.5f, 210),
                        new Vector3(85, 2.0f, 355),
                        new Vector3(245, 4.5f, 360),
                        new Vector3(355, 2.5f, 250),
                        new Vector3(280, 1.0f, 130),
                        new Vector3(370, 3.0f, -15),
                        new Vector3(295, 1.5f, -175),
                        new Vector3(135, 0f, -205),
                        new Vector3(15, 0f, -130)
                    },
                    BankAnglesDeg = new[] { 0f, 0f, 6f, 5f, 7f, -5f, 6f, 5f, 4f, 0f },
                    DrsZones = new[] { new Vector2(0.01f, 0.16f), new Vector2(0.48f, 0.62f), new Vector2(0.78f, 0.91f) }
                },

                // 3. SUNSET GP (Coastal golden-hour Grand Prix)
                new CircuitDef
                {
                    Name = "Sunset GP",
                    Location = "SOLARIS COAST",
                    Tagline = "Golden-hour sweepers & relentless aero corners.",
                    Theme = CircuitTheme.Sunset,
                    HalfWidth = 10.0f,
                    Night = false,
                    SunElevation = 15f,
                    SunAzimuth = 258f,
                    SunIntensity = 1.55f,
                    SunColor = new Color(1.0f, 0.62f, 0.30f),
                    SkyZenith = new Color(0.16f, 0.14f, 0.36f),
                    SkyHorizon = new Color(0.98f, 0.48f, 0.24f),
                    FogColor = new Color(0.82f, 0.44f, 0.28f),
                    GroundColor = new Color(0.24f, 0.34f, 0.18f),
                    AccentColor = new Color(1.0f, 0.36f, 0.22f),
                    ControlPoints = new[]
                    {
                        new Vector3(0, 0f, 0),
                        new Vector3(0, 1.0f, 185),
                        new Vector3(-75, 4.0f, 320),
                        new Vector3(65, 6.5f, 415),
                        new Vector3(235, 3.5f, 365),
                        new Vector3(295, 1.0f, 210),
                        new Vector3(195, 2.5f, 90),
                        new Vector3(285, 1.5f, -75),
                        new Vector3(165, 0f, -195),
                        new Vector3(25, 0f, -135)
                    },
                    BankAnglesDeg = new[] { 0f, 0f, -6f, 7f, 6f, 5f, -5f, 6f, 5f, 2f },
                    DrsZones = new[] { new Vector2(0.02f, 0.15f), new Vector2(0.68f, 0.84f) }
                },

                // 4. NIGHT GP (Singapore / Las Vegas neon street floodlights)
                new CircuitDef
                {
                    Name = "Night GP",
                    Location = "NEON BAY CITY",
                    Tagline = "Neon city. Brake later.",
                    Theme = CircuitTheme.Night,
                    HalfWidth = 9.5f,
                    Night = true,
                    SunElevation = 28f,
                    SunAzimuth = 45f,
                    SunIntensity = 0.72f,
                    SunColor = new Color(0.62f, 0.78f, 1.0f),
                    SkyZenith = new Color(0.02f, 0.03f, 0.08f),
                    SkyHorizon = new Color(0.08f, 0.11f, 0.24f),
                    FogColor = new Color(0.05f, 0.07f, 0.15f),
                    GroundColor = new Color(0.08f, 0.09f, 0.12f),
                    AccentColor = new Color(0.18f, 0.92f, 1.0f),
                    ControlPoints = new[]
                    {
                        new Vector3(0, 0f, 0),
                        new Vector3(0, 0f, 200),
                        new Vector3(95, 0f, 310),
                        new Vector3(245, 0f, 305),
                        new Vector3(315, 0f, 195),
                        new Vector3(220, 0f, 105),
                        new Vector3(295, 0f, -35),
                        new Vector3(215, 0f, -165),
                        new Vector3(85, 0f, -175),
                        new Vector3(10, 0f, -110)
                    },
                    BankAnglesDeg = new[] { 0f, 0f, 4f, 4f, 5f, -4f, 4f, 5f, 3f, 0f },
                    DrsZones = new[] { new Vector2(0.02f, 0.17f), new Vector2(0.24f, 0.36f), new Vector2(0.75f, 0.89f) }
                },

                // 5. ALPINE RIDGE GP (NEW! Spa / Red Bull Ring dramatic elevation)
                new CircuitDef
                {
                    Name = "Alpine Ridge GP",
                    Location = "STELVIO PASS",
                    Tagline = "Eau-Rouge climbs, blind crests & mountain blasts.",
                    Theme = CircuitTheme.Alpine,
                    HalfWidth = 10.5f,
                    Night = false,
                    SunElevation = 48f,
                    SunAzimuth = 165f,
                    SunIntensity = 1.50f,
                    SunColor = new Color(0.98f, 0.98f, 1.0f),
                    SkyZenith = new Color(0.06f, 0.22f, 0.56f),
                    SkyHorizon = new Color(0.68f, 0.82f, 0.95f),
                    FogColor = new Color(0.70f, 0.80f, 0.90f),
                    GroundColor = new Color(0.20f, 0.38f, 0.22f),
                    AccentColor = new Color(0.62f, 0.94f, 0.08f),
                    ControlPoints = new[]
                    {
                        new Vector3(0, 0f, 0),
                        new Vector3(0, 4.0f, 220),
                        new Vector3(70, 15.0f, 360),
                        new Vector3(230, 18.0f, 410),
                        new Vector3(365, 11.0f, 300),
                        new Vector3(340, 5.0f, 130),
                        new Vector3(245, 7.5f, 15),
                        new Vector3(305, 3.0f, -135),
                        new Vector3(165, 1.0f, -210),
                        new Vector3(20, 0f, -130)
                    },
                    BankAnglesDeg = new[] { 0f, 3f, 8f, 7f, 8f, 5f, -6f, 6f, 5f, 0f },
                    DrsZones = new[] { new Vector2(0.03f, 0.17f), new Vector2(0.42f, 0.55f) }
                },

                // 6. SAKURA SUZUKA GP (NEW! Technical rhythmic S-curves & blossoms)
                new CircuitDef
                {
                    Name = "Sakura GP",
                    Location = "MIE CIRCUIT",
                    Tagline = "Rhythmic esses, high-G spoon curve & flat-out finale.",
                    Theme = CircuitTheme.Sakura,
                    HalfWidth = 10.0f,
                    Night = false,
                    SunElevation = 36f,
                    SunAzimuth = 110f,
                    SunIntensity = 1.48f,
                    SunColor = new Color(1.0f, 0.92f, 0.90f),
                    SkyZenith = new Color(0.14f, 0.34f, 0.68f),
                    SkyHorizon = new Color(0.95f, 0.80f, 0.84f),
                    FogColor = new Color(0.88f, 0.78f, 0.84f),
                    GroundColor = new Color(0.22f, 0.42f, 0.24f),
                    AccentColor = new Color(1.0f, 0.42f, 0.68f),
                    ControlPoints = new[]
                    {
                        new Vector3(0, 0f, 0),
                        new Vector3(0, 0.5f, 195),
                        new Vector3(80, 3.0f, 290),
                        new Vector3(155, 4.5f, 225),
                        new Vector3(250, 6.0f, 305),
                        new Vector3(365, 4.0f, 230),
                        new Vector3(330, 1.5f, 75),
                        new Vector3(255, 0.5f, -95),
                        new Vector3(130, 0f, -185),
                        new Vector3(15, 0f, -125)
                    },
                    BankAnglesDeg = new[] { 0f, 0f, 6f, -6f, 7f, 8f, 5f, 6f, 4f, 0f },
                    DrsZones = new[] { new Vector2(0.02f, 0.16f), new Vector2(0.76f, 0.92f) }
                }
            };
        }
    }
}
