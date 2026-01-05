using CoTuongGame.Models; // Sử dụng Model mới
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

namespace CoTuongGame
{
    public static class DatabaseService
    {
        // Hàm lấy ID người dùng hiện tại (nếu chưa đăng nhập trả về -1)
        private static int GetCurrentUserId()
        {
            if (UserSession.CurrentUser == null) return -1;
            return UserSession.CurrentUser.Id;
        }

        // 1. SETTINGS (CÀI ĐẶT)
        public static ModeSetting GetSetting(string modeName)
        {
            int uid = GetCurrentUserId();
            if (uid == -1) return new ModeSetting { ModeName = modeName, Difficulty = 0, TimeIndex = 1, SideIndex = 0 };

            try
            {
                using (var db = new CoTuongDBEntities())
                {
                    // Tìm setting CỦA USER NÀY
                    var setting = db.ModeSettings.FirstOrDefault(s => s.UserId == uid && s.ModeName == modeName);

                    if (setting == null)
                    {
                        // Tạo mới nếu chưa có
                        setting = new ModeSetting { UserId = uid, ModeName = modeName, Difficulty = 0, TimeIndex = 1, SideIndex = 0 };
                        db.ModeSettings.Add(setting);
                        db.SaveChanges();
                    }
                    return setting;
                }
            }
            catch { return new ModeSetting { ModeName = modeName, Difficulty = 0, TimeIndex = 1, SideIndex = 0 }; }
        }

        public static void SaveSetting(string modeName, int diff, int time, int side)
        {
            int uid = GetCurrentUserId();
            if (uid == -1) return;

            try
            {
                using (var db = new CoTuongDBEntities())
                {
                    var setting = db.ModeSettings.FirstOrDefault(s => s.UserId == uid && s.ModeName == modeName);
                    if (setting != null)
                    {
                        setting.Difficulty = diff;
                        setting.TimeIndex = time;
                        setting.SideIndex = side;
                        db.SaveChanges();
                    }
                    else
                    {
                        var newSetting = new ModeSetting { UserId = uid, ModeName = modeName, Difficulty = diff, TimeIndex = time, SideIndex = side };
                        db.ModeSettings.Add(newSetting);
                        db.SaveChanges();
                    }
                }
            }
            catch { }
        }

        // 2. REPLAY (LỊCH SỬ ĐẤU)
        public static void SaveReplay(string mode, string result, string opponent, int moves, List<MoveRecord> moveList)
        {
            int uid = GetCurrentUserId();
            if (uid == -1) return;

            try
            {
                using (var db = new CoTuongDBEntities())
                {
                    var replay = new GameReplay
                    {
                        UserId = uid, // Lưu kèm ID
                        DatePlayed = DateTime.Now,
                        GameMode = mode,
                        Result = result,
                        OpponentName = opponent,
                        TotalMoves = moves,
                        MoveListJson = JsonSerializer.Serialize(moveList)
                    };
                    db.GameReplays.Add(replay);
                    db.SaveChanges();
                }
            }
            catch { }
        }

        public static void CleanupOldReplays()
        {
            int uid = GetCurrentUserId();
            if (uid == -1) return;
            try
            {
                using (var db = new CoTuongDBEntities())
                {
                    DateTime limit = DateTime.Now.AddDays(-7);
                    // Chỉ xóa của user này
                    var olds = db.GameReplays.Where(r => r.UserId == uid && r.DatePlayed < limit).ToList();
                    if (olds.Count > 0) { db.GameReplays.RemoveRange(olds); db.SaveChanges(); }
                }
            }
            catch { }
        }

        // 3. TOURNAMENT (GIẢI ĐẤU)
        public static void SaveTournamentState()
        {
            int uid = GetCurrentUserId();
            if (uid == -1) return;
            try
            {
                using (var db = new CoTuongDBEntities())
                {
                    // Xóa save cũ của user này
                    var old = db.TournamentSaves.Where(x => x.UserId == uid).ToList();
                    db.TournamentSaves.RemoveRange(old);

                    var save = new TournamentSave
                    {
                        UserId = uid,
                        IsInProgress = TournamentData.IsInProgress,
                        CurrentRound = TournamentData.CurrentRound,
                        IsChampion = TournamentData.IsChampion,
                        GeneratedBotNames = string.Join("|", TournamentData.Teams.Skip(1)),
                        Round2Winners = TournamentData.Round2Teams != null ? string.Join("|", TournamentData.Round2Teams) : "",
                        Round3Winners = TournamentData.Round3Teams != null ? string.Join("|", TournamentData.Round3Teams) : "",
                        ChampionName = TournamentData.ChampionName ?? ""
                    };
                    db.TournamentSaves.Add(save);
                    db.SaveChanges();
                }
            }
            catch { }
        }

        public static void LoadTournamentState()
        {
            int uid = GetCurrentUserId();
            if (uid == -1) return;
            try
            {
                using (var db = new CoTuongDBEntities())
                {
                    // Load save của user này
                    var save = db.TournamentSaves.FirstOrDefault(x => x.UserId == uid);
                    if (save != null && save.IsInProgress == true)
                    {
                        TournamentData.LoadFromDB(save.CurrentRound, save.IsChampion, save.GeneratedBotNames, save.Round2Winners, save.Round3Winners, save.ChampionName);
                    }
                    else TournamentData.Reset();
                }
            }
            catch { }
        }
    }
}