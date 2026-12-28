using System;
using System.Collections.Generic;
using UnityEngine;

namespace ApexFormula
{
    /// <summary>
    /// Batched persistent progression store (Coins, XP, Level, Liveries, Daily Missions,
    /// Achievements, Circuit Best Laps, Ghost Replays, and Control/Graphics preferences).
    /// </summary>
    public static class SaveData
    {
        private static float dirtySince = -1f;
        private static bool? cachedReducedMotion;

        public static void FlushIfDue(float maxDelaySeconds = 3f)
        {
            if (dirtySince >= 0f && Time.realtimeSinceStartup - dirtySince >= maxDelaySeconds)
            {
                PlayerPrefs.Save();
                dirtySince = -1f;
            }
        }

        public static void FlushNow()
        {
            if (dirtySince >= 0f)
            {
                PlayerPrefs.Save();
                dirtySince = -1f;
            }
        }

        private static int GetI(string k, int def = 0) => PlayerPrefs.GetInt(k, def);
        private static void SetI(string k, int v)
        {
            PlayerPrefs.SetInt(k, v);
            if (dirtySince < 0f) dirtySince = Time.realtimeSinceStartup;
        }

        private static float GetF(string k, float def = 0f) => PlayerPrefs.GetFloat(k, def);
        private static void SetF(string k, float v)
        {
            PlayerPrefs.SetFloat(k, v);
            if (dirtySince < 0f) dirtySince = Time.realtimeSinceStartup;
        }

        private static string GetS(string k, string def = "") => PlayerPrefs.GetString(k, def);
        private static void SetS(string k, string v)
        {
            PlayerPrefs.SetString(k, v);
            if (dirtySince < 0f) dirtySince = Time.realtimeSinceStartup;
        }

        // Economy & Career Stats
        public static int Coins { get => GetI("coins", 350); set => SetI("coins", Mathf.Max(0, value)); }
        public static int SelectedLivery { get => Mathf.Clamp(GetI("sel_livery", 0), 0, CarFactory.Liveries.Length - 1); set => SetI("sel_livery", value); }
        public static int ChampionshipPoints { get => GetI("champ_pts", 0); set => SetI("champ_pts", Mathf.Max(0, value)); }
        public static int Wins { get => GetI("wins", 0); set => SetI("wins", value); }
        public static int Races { get => GetI("races", 0); set => SetI("races", value); }
        public static int Podiums { get => GetI("podiums", 0); set => SetI("podiums", value); }
        public static int BestCombo { get => GetI("best_combo", 0); set => SetI("best_combo", Mathf.Max(BestCombo, value)); }
        public static int TotalScore { get => GetI("total_score", 0); set => SetI("total_score", value); }
        public static int PhotoFinishes { get => GetI("photo_finishes", 0); set => SetI("photo_finishes", value); }
        public static int PhotosTaken { get => GetI("photos_taken", 0); set => SetI("photos_taken", value); }

        // XP & Leveling
        public static int Xp { get => GetI("xp", 0); set => SetI("xp", Mathf.Max(0, value)); }
        public static int Level => 1 + Xp / 500;
        public static float LevelProgress01 => (Xp % 500) / 500f;
        public static bool AddXp(int delta)
        {
            int oldLvl = Level;
            Xp += Mathf.Max(0, delta);
            return Level > oldLvl;
        }

        // Settings & Controls
        public static bool SoundOn { get => GetI("sound_on", 1) != 0; set => SetI("sound_on", value ? 1 : 0); }
        public static bool ReducedMotion
        {
            get
            {
                if (!cachedReducedMotion.HasValue) cachedReducedMotion = GetI("reduced_motion", 0) != 0;
                return cachedReducedMotion.Value;
            }
            set { cachedReducedMotion = value; SetI("reduced_motion", value ? 1 : 0); }
        }
        public static bool HapticsOn { get => GetI("haptics_on", 1) != 0; set => SetI("haptics_on", value ? 1 : 0); }
        public static bool AutoAccel { get => GetI("auto_accel", 0) != 0; set => SetI("auto_accel", value ? 1 : 0); }
        public static ControlScheme Controls { get => GetI("ctrl_scheme", 0) == (int)ControlScheme.Tilt ? ControlScheme.Tilt : ControlScheme.Buttons; set => SetI("ctrl_scheme", (int)value); }
        public static float TiltSensitivity { get => GetF("tilt_sens", 1.25f); set => SetF("tilt_sens", Mathf.Clamp(value, 0.6f, 2.4f)); }
        public static QualityTier Quality { get => (QualityTier)Mathf.Clamp(GetI("quality", (int)QualityTier.Auto), 0, (int)QualityTier.Auto); set => SetI("quality", (int)value); }
        public static TyreCompound SelectedCompound { get => (TyreCompound)Mathf.Clamp(GetI("tyre_comp", (int)TyreCompound.Soft), 0, (int)TyreCompound.Wet); set => SetI("tyre_comp", (int)value); }

        // Liveries (supports coin purchases AND career milestone unlocks)
        public static bool IsLiveryUnlocked(int idx)
        {
            if (idx <= 0 || idx >= CarFactory.Liveries.Length) return idx == 0;
            if (GetI($"livery_{idx}", 0) != 0) return true;
            string id = CarFactory.Liveries[idx].Id;
            if (id == "carbon_ghost" && Podiums >= 15) return true;
            if (id == "neon_night" && BestStreak >= 3) return true;
            if (id == "champion_gold" && Wins >= 10) return true;
            return false;
        }

        public static bool TryBuyLivery(int idx)
        {
            if (idx < 0 || idx >= CarFactory.Liveries.Length) return false;
            if (IsLiveryUnlocked(idx)) return true;
            int cost = CarFactory.Liveries[idx].Cost;
            if (Coins < cost) return false;
            Coins -= cost;
            SetI($"livery_{idx}", 1);
            SelectedLivery = idx;
            return true;
        }

        // Circuit Best Laps & Ghost Serialization
        public static float GetBestLap(int circuitIdx) => GetF($"best_lap_{circuitIdx}", 0f);
        public static bool RecordBestLap(int circuitIdx, float lapSeconds)
        {
            if (lapSeconds <= 5f || float.IsNaN(lapSeconds) || float.IsInfinity(lapSeconds)) return false;
            float prev = GetBestLap(circuitIdx);
            if (prev <= 0f || lapSeconds < prev)
            {
                SetF($"best_lap_{circuitIdx}", lapSeconds);
                return true;
            }
            return false;
        }

        // The time-trial ghost has its own record. A quicker race against rivals must not
        // prevent the player's first time-trial ghost from being saved.
        public static float GetTimeTrialBestLap(int circuitIdx) => GetF($"tt_best_lap_{circuitIdx}", 0f);
        public static bool RecordTimeTrialBestLap(int circuitIdx, float lapSeconds)
        {
            if (lapSeconds <= 5f || float.IsNaN(lapSeconds) || float.IsInfinity(lapSeconds)) return false;
            float best = GetTimeTrialBestLap(circuitIdx);
            if (best > 0f && lapSeconds >= best) return false;
            SetF($"tt_best_lap_{circuitIdx}", lapSeconds);
            return true;
        }

        public static void SaveGhostData(int circuitIdx, string encoded) => SetS($"ghost_{circuitIdx}", encoded);
        public static string LoadGhostData(int circuitIdx) => GetS($"ghost_{circuitIdx}", "");

        // Daily Sprint & Streak
        public static int TodayKey
        {
            get { var now = DateTime.UtcNow; return now.Year * 10000 + now.Month * 100 + now.Day; }
        }
        public static int DailySeed => TodayKey;
        public static bool DailyDoneToday => GetI("daily_done_day", 0) == TodayKey;
        public static int DailyStreak { get => GetI("daily_streak", 0); set => SetI("daily_streak", value); }
        public static int BestStreak { get => GetI("best_streak", 0); set => SetI("best_streak", Mathf.Max(BestStreak, value)); }

        public static int ClaimDailyLoginBonus()
        {
            int last = GetI("last_login_day", 0);
            if (last == TodayKey) return 0;
            SetI("last_login_day", TodayKey);
            int bonus = 120 + Mathf.Min(DailyStreak, 7) * 30;
            Coins += bonus;
            return bonus;
        }

        public static void MarkDailyDone()
        {
            if (DailyDoneToday) return;
            int prevDay = GetI("daily_done_day", 0);
            DateTime yesterday = DateTime.UtcNow.AddDays(-1);
            int yKey = yesterday.Year * 10000 + yesterday.Month * 100 + yesterday.Day;
            DailyStreak = (prevDay == yKey) ? DailyStreak + 1 : 1;
            BestStreak = Mathf.Max(BestStreak, DailyStreak);
            SetI("daily_done_day", TodayKey);
        }

        // Daily Missions (3 rotating daily objectives)
        private static readonly (string title, int target, int reward)[] MissionDefs =
        {
            ("Finish in the top 3", 1, 150),
            ("Hit a near-miss combo x3", 3, 180),
            ("Complete the Daily Sprint", 1, 220)
        };

        public static DailyMission[] GetDailyMissions()
        {
            EnsureMissionDay();
            var list = new DailyMission[3];
            for (int i = 0; i < 3; i++)
            {
                list[i] = new DailyMission
                {
                    Slot = i,
                    Key = $"mission_{i}",
                    Title = MissionDefs[i].title,
                    Target = MissionDefs[i].target,
                    Reward = MissionDefs[i].reward,
                    Progress = GetI($"mission_prog_{i}", 0),
                    Claimed = GetI($"mission_claim_{i}", 0) != 0
                };
            }
            return list;
        }

        public static List<string> ReportMissionProgress(int finishPos, int maxCombo, RaceMode mode)
        {
            EnsureMissionDay();
            var completedNow = new List<string>();
            if (finishPos <= 3) AdvanceMission(0, 1, completedNow);
            if (maxCombo >= 3) AdvanceMission(1, maxCombo, completedNow);
            if (mode == RaceMode.Daily) AdvanceMission(2, 1, completedNow);
            return completedNow;
        }

        private static void AdvanceMission(int slot, int val, List<string> completedNow)
        {
            if (GetI($"mission_claim_{slot}", 0) != 0) return;
            int cur = Mathf.Max(GetI($"mission_prog_{slot}", 0), val);
            SetI($"mission_prog_{slot}", cur);
            if (cur >= MissionDefs[slot].target)
            {
                SetI($"mission_claim_{slot}", 1);
                Coins += MissionDefs[slot].reward;
                completedNow.Add($"{MissionDefs[slot].title} (+{MissionDefs[slot].reward})");
            }
        }

        private static void EnsureMissionDay()
        {
            if (GetI("mission_day", 0) != TodayKey)
            {
                SetI("mission_day", TodayKey);
                for (int i = 0; i < 3; i++)
                {
                    SetI($"mission_prog_{i}", 0);
                    SetI($"mission_claim_{i}", 0);
                }
            }
        }

        // Achievements
        public static List<string> EvaluateAchievements(int startPos, int finishPos, int maxCombo, bool photoFinishWin)
        {
            var unlocked = new List<string>();
            CheckAch("first_win", "First Victory", Wins >= 1, 250, unlocked);
            CheckAch("podium_10", "10 Podiums", Podiums >= 10, 450, unlocked);
            CheckAch("wins_10", "10 Wins — Champion Gold unlocked", Wins >= 10, 750, unlocked);
            CheckAch("races_25", "25 Races Veteran", Races >= 25, 500, unlocked);
            CheckAch("combo_5", "Near-Miss Combo x5", maxCombo >= 5 || BestCombo >= 5, 300, unlocked);
            CheckAch("charge_8", "Gain 8 places in one race", (startPos - finishPos) >= 8, 350, unlocked);
            CheckAch("photo_win", "Photo Finish Winner", photoFinishWin || PhotoFinishes >= 1, 400, unlocked);
            CheckAch("streak_3", "3-Day Daily Streak — Neon Night unlocked", BestStreak >= 3, 500, unlocked);
            return unlocked;
        }

        private static void CheckAch(string id, string title, bool met, int reward, List<string> outList)
        {
            if (!met || GetI($"ach_{id}", 0) != 0) return;
            SetI($"ach_{id}", 1);
            Coins += reward;
            outList.Add($"{title} (+{reward})");
        }

        public static string BuildShareText(int startPos, int finishPos, string circuitName, bool rain, float bestLap)
        {
            string rainStr = rain ? " in the rain" : "";
            string lapStr = bestLap > 0f ? $" Best lap {FormatTime(bestLap)}!" : "";
            return $"APEX FORMULA: started P{startPos}, finished P{finishPos} at {circuitName}{rainStr}!{lapStr} Think you can beat my ghost? #ApexFormula #GPracing";
        }

        public static void ShareTextNative(string text)
        {
            GUIUtility.systemCopyBuffer = text;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var intentClass = new AndroidJavaClass("android.content.Intent");
                using var intent = new AndroidJavaObject("android.content.Intent");
                intent.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND"));
                intent.Call<AndroidJavaObject>("setType", "text/plain");
                intent.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), text);
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                using var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Share Apex Formula Result");
                activity.Call("startActivity", chooser);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ApexFormula] Share sheet fallback to clipboard: {e.Message}");
            }
#endif
        }

        public static string FormatTime(float sec)
        {
            if (sec <= 0f || float.IsNaN(sec) || float.IsInfinity(sec)) return "--:--.---";
            int mins = Mathf.FloorToInt(sec / 60f);
            float rem = sec - mins * 60f;
            return $"{mins}:{rem:00.000}";
        }
    }
}
