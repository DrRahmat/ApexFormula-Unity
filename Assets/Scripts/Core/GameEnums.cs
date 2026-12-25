using System;
using UnityEngine;

namespace ApexFormula
{
    public enum RaceMode
    {
        Sprint = 0,
        GrandPrix = 1,
        Survival = 2,
        TimeTrial = 3,
        Daily = 4
    }

    public enum RacePhase
    {
        Menu = 0,
        Countdown = 1,
        Racing = 2,
        PitStop = 3,
        Finished = 4,
        Replay = 5
    }

    public enum TyreCompound
    {
        Soft = 0,
        Medium = 1,
        Hard = 2,
        Wet = 3
    }

    public enum ControlScheme
    {
        Buttons = 0,
        Tilt = 1,
        Wheel = 2
    }

    public enum CameraViewMode
    {
        TCam = 0,
        Chase = 1,
        Cockpit = 2,
        HeliTV = 3
    }

    public enum DifficultyLevel
    {
        Rookie = 0,
        Pro = 1,
        Ace = 2,
        Legend = 3
    }

    public enum QualityTier
    {
        Low30 = 0,
        Medium = 1,
        High = 2,
        Ultra = 3,
        Auto = 4
    }

    public enum CircuitTheme
    {
        Harbour = 0,
        Desert = 1,
        Sunset = 2,
        Night = 3,
        Alpine = 4,
        Sakura = 5
    }

    [Serializable]
    public struct LiveryDef
    {
        public string Id;
        public string Name;
        public string TeamCode;
        public string Sponsor;
        public int Number;
        public Color Primary;
        public Color Secondary;
        public Color Accent;
        public float Metallic;
        public float Smoothness;
        public int Cost;
        public string UnlockHint;

        public LiveryDef(string id, string name, string code, string sponsor, int num,
            Color pri, Color sec, Color acc, float met, float sm, int cost, string hint = "")
        {
            Id = id; Name = name; TeamCode = code; Sponsor = sponsor; Number = num;
            Primary = pri; Secondary = sec; Accent = acc;
            Metallic = met; Smoothness = sm; Cost = cost; UnlockHint = hint;
        }
    }

    [Serializable]
    public struct DailyMission
    {
        public int Slot;
        public string Key;
        public string Title;
        public int Progress;
        public int Target;
        public int Reward;
        public bool Claimed;
        public bool Complete => Progress >= Target;
    }

    [Serializable]
    public struct AchievementInfo
    {
        public string Id;
        public string Title;
        public string Desc;
        public int Reward;
        public bool Unlocked;
    }

    public static class TyreSpecs
    {
        public static Color GetColor(TyreCompound c) => c switch
        {
            TyreCompound.Soft => new Color(0.95f, 0.16f, 0.18f),
            TyreCompound.Medium => new Color(0.98f, 0.80f, 0.12f),
            TyreCompound.Hard => new Color(0.92f, 0.94f, 0.96f),
            TyreCompound.Wet => new Color(0.14f, 0.65f, 0.98f),
            _ => Color.white
        };

        public static string GetShortCode(TyreCompound c) => c switch
        {
            TyreCompound.Soft => "S",
            TyreCompound.Medium => "M",
            TyreCompound.Hard => "H",
            TyreCompound.Wet => "W",
            _ => "M"
        };

        public static string GetName(TyreCompound c) => c switch
        {
            TyreCompound.Soft => "SOFT",
            TyreCompound.Medium => "MEDIUM",
            TyreCompound.Hard => "HARD",
            TyreCompound.Wet => "FULL WET",
            _ => "MEDIUM"
        };

        public static float GetGripMultiplier(TyreCompound c, bool rain)
        {
            if (rain)
            {
                return c switch
                {
                    TyreCompound.Wet => 1.04f,
                    TyreCompound.Soft => 0.78f,
                    TyreCompound.Medium => 0.74f,
                    _ => 0.70f
                };
            }
            return c switch
            {
                TyreCompound.Soft => 1.07f,
                TyreCompound.Medium => 1.00f,
                TyreCompound.Hard => 0.94f,
                TyreCompound.Wet => 0.84f,
                _ => 1.00f
            };
        }

        public static float GetWearRate(TyreCompound c) => c switch
        {
            TyreCompound.Soft => 1.45f,
            TyreCompound.Medium => 1.00f,
            TyreCompound.Hard => 0.65f,
            TyreCompound.Wet => 0.85f,
            _ => 1.00f
        };
    }
}
