using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Trilha
{
    // Preserve timing data from older saves when rewriting an existing profile.
    [Serializable]
    public sealed class SongTiming
    {
        public string key;
        public float bpm, offset;
    }

    [Serializable]
    public sealed class Profile
    {
        public string id = Guid.NewGuid().ToString("N"), name = "Ciclista";
        public int avatar, comfort = 60, pulses = 1, sensitivity = 5, difficulty, firstRegion;
        public bool usb, free, muted, sequence;
        public RiderCharacter character;
        public int bicycle, bikePaint;
        public RiderKit kit;
        public string neonSong, noteSong;
        public int noteDelayMs;
        public string[] keys, pad;
        public AdventureProgress adventure, adventurePractice;
        public BreuSave breu, breuPractice;
    }

    [Serializable]
    public sealed class Result
    {
        public string profile, ended, reason;
        public int seed, rules, difficulty, comfort, pulses, cleared, pauses, scrollStep, firstRegion;
        public string assistance = "Padrão";
        public bool usb, free;
        public float meters, seconds;
        public bool neon;
        public string musicKey, musicTitle;
        public int points, bestCombo, stars, completedLaps, freeTurns, noteErrors;
        public int racePlace;
        public float bestLap;
        public bool IsRace => racePlace > 0;
        public float RankingValue => IsRace ? -seconds : neon ? points : meters;
        public string Category => IsRace ? RaceGroup(rules, difficulty, usb) :
            neon ? NeonGroup(rules, usb, musicKey) : Group(seed, rules, difficulty, free, usb, firstRegion);

        public static string RaceGroup(int rules, int level, bool usb) => $"coast/{rules}/{level}/{usb}";

        public static string NeonGroup(int rules, bool usb, string musicKey=null) => $"neon/{rules}/{usb}" + (string.IsNullOrEmpty(musicKey) ? "" : "/"+musicKey);

        public static string Group(int seed, int rules, int difficulty, bool free, bool usb, int region = 0) => $"{rules}/{seed}/{difficulty}/{free}/{usb}/standard" + (free && rules >= 2 ? $"/{region}" : "");
    }

    [Serializable]
    public sealed class Archive
    {
        public int schema = 1;
        public string selected;
        public List<Profile> profiles = new List<Profile>();
        public List<SongTiming> songTimings = new List<SongTiming>();
        public List<Result> results = new List<Result>();
    }

    public sealed class Records
    {
        readonly string file;
        public string Folder => Path.GetDirectoryName(file);
        public Archive Data { get; private set; }
        public string Notice { get; private set; }
        public Profile Current => Data.profiles.First(p => p.id == Data.selected);

        public Records(string folder)
        {
            file = Path.Combine(folder, "trilha-v1.json");
            Data = Read(file) ?? Read(file + ".bak") ?? Read(file + ".tmp") ?? new Archive();
            if (Data.profiles.Count == 0)
                Data.profiles.Add(new Profile());
            if (!Data.profiles.Any(p => p.id == Data.selected))
                Data.selected = Data.profiles[0].id;
        }

        Archive Read(string path)
        {
            if (!File.Exists(path))
                return null;
            try
            {
                var d = JsonUtility.FromJson<Archive>(File.ReadAllText(path));
                if (d == null || d.schema != 1 || d.profiles == null || d.profiles.Count == 0 || d.profiles.Any(p => p == null || string.IsNullOrEmpty(p.id)) || d.results == null)
                    return null;
                return d;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                string tmp = file + ".tmp";
                using (var stream = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(stream))
                {
                    writer.Write(JsonUtility.ToJson(Data, true));
                    writer.Flush();
                    stream.Flush(true);
                }

                if (File.Exists(file))
                    File.Replace(tmp, file, Read(file) == null ? null : file + ".bak");
                else
                    File.Move(tmp, file);
                Notice = "";
            }
            catch (Exception e)
            {
                Notice = "Falha ao salvar no disco.";
                Debug.LogWarning(Notice + " " + e.Message);
            }
        }

        public IEnumerable<Result> Ranking(string category) => Data.results.Where(r => r.Category == category).GroupBy(r => r.profile).Select(g => g.OrderByDescending(r => r.RankingValue).First()).OrderByDescending(r => r.RankingValue);
        public float Best(string category, string profile) => Data.results.Where(r => r.profile == profile && r.Category == category).Select(r => r.RankingValue).DefaultIfEmpty(0).Max();

        public int RaceLevel(bool usb)
        {
            // Suggest the next challenge even when a rider skipped earlier levels.
            int level = 0;
            foreach (var r in Data.results)
            {
                if (!r.IsRace || r.profile != Data.selected || r.usb != usb || r.rules != CoastRace.Version) continue;
                int next = r.racePlace <= CoastRace.Goal(r.difficulty) ? r.difficulty + 1 : r.difficulty;
                level = Math.Max(level, next);
            }
            return Math.Min(level, CoastRace.LevelCount - 1);
        }
    }
}
