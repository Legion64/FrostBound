using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using static FrostBoundServer.DataStr;

namespace FrostBoundServer
{
    public class FilesManager
    {
        // Main Data folder
        public static string s_DataDirectory = $"{Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)}/SkyModData";

        // Save Data folder
        public static string s_SaveDirectory = "";

        // Sub folders
        public static string s_GameModesDirectory = "GameModes";
        public static string s_LootTablesDirectory = "LootTables";
        public static string s_MapsDirectory = "Maps";
        public static string s_WeatherDirectory = "Weather";

        public static string s_ServerConfigLocation = $"{Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)}/Server.json";

        public static void InitFolders(bool SkipDefaultSaveFolder = false)
        {
            if (!Directory.Exists(s_DataDirectory))
            {
                Directory.CreateDirectory(s_DataDirectory);
            }
            if (!Directory.Exists($"{s_DataDirectory}/{s_GameModesDirectory}"))
            {
                Directory.CreateDirectory($"{s_DataDirectory}/{s_GameModesDirectory}");
            }
            if (!Directory.Exists($"{s_DataDirectory}/{s_MapsDirectory}"))
            {
                Directory.CreateDirectory($"{s_DataDirectory}/{s_MapsDirectory}");
            }
            if (!Directory.Exists($"{s_DataDirectory}/{s_LootTablesDirectory}"))
            {
                Directory.CreateDirectory($"{s_DataDirectory}/{s_LootTablesDirectory}");
            }

            if (!SkipDefaultSaveFolder)
            {
                if (string.IsNullOrEmpty(s_SaveDirectory))
                {
                    s_SaveDirectory = $"{s_DataDirectory}/ServerSaves";
                }

                if (!Directory.Exists(s_SaveDirectory))
                {
                    Directory.CreateDirectory(s_SaveDirectory);
                }
            }
        }

        public static void SetSavesFolder(string Path)
        {
            s_SaveDirectory = $"{Path}/ServerSaves";
            Logger.Log($"[FilesManager] Saves folder set to {s_SaveDirectory}");
            if (!Directory.Exists(s_SaveDirectory))
            {
                Directory.CreateDirectory(s_SaveDirectory);
            }
        }

        public static List<DataStr.MinimalPlayersAndGameMode> GetGameModesList()
        {
            List <DataStr.MinimalPlayersAndGameMode> GameModes = new List<MinimalPlayersAndGameMode>();
            string _Path = $"{s_DataDirectory}/{s_GameModesDirectory}";

            if (Directory.Exists(_Path))
            {
                foreach (string FilePath in Directory.GetFiles(_Path))
                {
                    string FileName = Path.GetFileName(FilePath);
                    DataStr.GameRules Rule = GetRules(FileName);
                    DataStr.MinimalPlayersAndGameMode GameMode = new MinimalPlayersAndGameMode();

                    GameMode.GameModeName = Rule.m_HUDMode;
                    GameMode.MinimalPlayers = Rule.m_MinimalPlayersToPlay;

                    GameModes.Add(GameMode);
                }
            }
            return GameModes;
        }

        public static List<GameRules> GetGameRulesList()
        {
            List<GameRules> Rules = new List<GameRules>();
            string _Path = $"{s_DataDirectory}/{s_GameModesDirectory}";

            if (Directory.Exists(_Path))
            {
                foreach (string FilePath in Directory.GetFiles(_Path))
                {
                    string FileName = Path.GetFileName(FilePath);
                    Rules.Add(GetRules(FileName));
                }
            }
            return Rules;
        }

        public static GameRules GetRules(string GameMode)
        {
            string Path = $"{s_DataDirectory}/{s_GameModesDirectory}/{GameMode}";
            string JSON = "";

            Logger.Log($"[FilesManager] Loading file {Path}");
            if (File.Exists(Path))
            {
                try
                {
                    JSON = File.ReadAllText(Path);
                }
                catch (Exception e)
                {
                    Logger.Log($"[FilesManager] Failed to load {Path}: {e.Message}");
                    return new GameRules();
                }
            }
            else
            {
                Logger.Log($"[FilesManager] File {Path} not exist");
            }

            if (string.IsNullOrEmpty(JSON))
            {
                Logger.Log($"[FilesManager] File {Path} is empty");
                return new GameRules();
            }
            GameRulesJson JsonData = JsonSerializer.Deserialize<GameRulesJson>(JSON);
            return JsonData == null ? new GameRules() : JsonData.Load(GameMode);
        }


        public static List<string> GetMapsList()
        {
            string path = $"{s_DataDirectory}/{s_MapsDirectory}";

            if (Directory.Exists(path))
            {
                List<string> FileNames = new List<string>(Directory.GetFiles(path));
                for (int i = 0; i < FileNames.Count; i++)
                {
                    FileNames[i] = Path.GetFileName(FileNames[i]);
                }
                return FileNames;
            }
            return new List<string>();
        }

        public static MapData GetMapData(string MapName)
        {
            string Path = $"{s_DataDirectory}/{s_MapsDirectory}/{MapName}";
            string JSON = "";

            Logger.Log($"[FilesManager] Loading file {Path}");
            if (File.Exists(Path))
            {
                try
                {
                    JSON = File.ReadAllText(Path);
                }
                catch (Exception e)
                {
                    Logger.Log($"[FilesManager] Failed to load {Path}: {e.Message}");
                    return null;
                }
            }
            else
            {
                Logger.Log($"[FilesManager] File {Path} not exist");
            }

            if (string.IsNullOrEmpty(JSON))
            {
                Logger.Log($"[FilesManager] File {Path} is empty");
                return null;
            }
            return JsonSerializer.Deserialize<MapData>(JSON);
        }

        public static string GetSceneByMapName(string MapName)
        {
            string Path = $"{s_DataDirectory}/{s_MapsDirectory}/{MapName}";
            string JSON = "";

            Logger.Log($"[FilesManager] Loading file {Path}");
            if (File.Exists(Path))
            {
                try
                {
                    JSON = File.ReadAllText(Path);
                }
                catch (Exception e)
                {
                    Logger.Log($"[FilesManager] Failed to load {Path}: {e.Message}");
                    return "";
                }
            }
            else
            {
                Logger.Log($"[FilesManager] File {Path} not exist");
            }

            if (string.IsNullOrEmpty(JSON))
            {
                Logger.Log($"[FilesManager] File {Path} is empty");
                return "";
            }
            MapData JsonData = JsonSerializer.Deserialize<MapData>(JSON);
            return JsonData == null ? "" : JsonData.Scene;
        }

        public static Dictionary<string, PrefabTableJSON> GetAllLootTables()
        {
            Dictionary<string, PrefabTableJSON> Dict = new Dictionary<string, PrefabTableJSON>();
            string _Path = $"{s_DataDirectory}/{s_LootTablesDirectory}";
            if (Directory.Exists(_Path))
            {
                string[] AllFiles = Directory.GetFiles(_Path, "*", SearchOption.AllDirectories);

                foreach (string FilePath in AllFiles)
                {
                    PrefabTableJSON Table = GetLootTable(FilePath);
                    if (Table != null)
                    {
                        string Name = Path.GetFileNameWithoutExtension(FilePath);
                        if (!Dict.ContainsKey(Name))
                        {
                            Dict.Add(Name, Table);
                        }
                    }
                }
            }
            return Dict;
        }

        public static PrefabTableJSON GetLootTable(string Path)
        {
            string JSON = "";

            if (LootTableManager.c_DebugLogs)
            {
                Logger.Log($"[FilesManager] Loading loot table {Path}");
            }

            
            if (File.Exists(Path))
            {
                try
                {
                    JSON = File.ReadAllText(Path);
                }
                catch (Exception e)
                {
                    Logger.Log($"[FilesManager] Failed to load {Path}: {e.Message}");
                    return null;
                }
            }
            else
            {
                Logger.Log($"[FilesManager] File {Path} not exist");
                return null;
            }

            if (string.IsNullOrEmpty(JSON))
            {
                Logger.Log($"[FilesManager] File {Path} is empty");
                return null;
            }
            return JsonSerializer.Deserialize<PrefabTableJSON>(JSON);
        }

        public static string GetAirDrop(string DropPath)
        {
            string Path = $"{s_DataDirectory}/{DropPath}";
            string JSON = "";

            Logger.Log($"[FilesManager] Loading file {Path}");
            if (File.Exists(Path))
            {
                try
                {
                    return File.ReadAllText(Path);
                }
                catch (Exception e)
                {
                    Logger.Log($"[FilesManager] Failed to load {Path}: {e.Message}");
                    return null;
                }
            }
            else
            {
                Logger.Log($"[FilesManager] File {Path} not exist");
                return null;
            }

            if (string.IsNullOrEmpty(JSON))
            {
                Logger.Log($"[FilesManager] File {Path} is empty");
                return null;
            }
            return null;
        }

        public static WeatherManager.WeatherSettingsConfig GetWeatherConfig(string Profile = "Default")
        {
            if (string.IsNullOrEmpty(Profile))
            {
                Profile = "Default";
            }
            
            string Path = $"{s_DataDirectory}/{s_WeatherDirectory}/{Profile}";
            string JSON = "";

            Logger.Log($"[FilesManager] Loading file {Path}");
            if (File.Exists(Path))
            {
                try
                {
                    JSON = File.ReadAllText(Path);
                }
                catch (Exception e)
                {
                    Logger.Log($"[FilesManager] Failed to load {Path}: {e.Message}");
                    return null;
                }
            }
            else
            {
                Logger.Log($"[FilesManager] File {Path} not exist");
                return null;
            }

            if (string.IsNullOrEmpty(JSON))
            {
                Logger.Log($"[FilesManager] File {Path} is empty");
                return null;
            }
            return JsonSerializer.Deserialize<WeatherManager.WeatherSettingsConfig>(JSON);
        }

        public static DataStr.ScenesLootSpawns GetGearsSpawnsData(string Path)
        {

            var options = new JsonSerializerOptions
            {
                NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals
            };
            string _Path = $"{s_DataDirectory}/{Path}";
            string JSON = "";

            Logger.Log($"[FilesManager] Loading file {_Path}");
            if (File.Exists(_Path))
            {
                try
                {
                    JSON = File.ReadAllText(_Path);
                }
                catch (Exception e)
                {
                    Logger.Log($"[FilesManager] Failed to load {_Path}: {e.Message}");
                    return null;
                }
            }
            else
            {
                Logger.Log($"[FilesManager] File {_Path} not exist");
                return null;
            }

            if (string.IsNullOrEmpty(JSON))
            {
                Logger.Log($"[FilesManager] File {_Path} is empty");
                return null;
            }
            return JsonSerializer.Deserialize<ScenesLootSpawns>(JSON, options);
        }

        public static DataStr.ScenesAnimalSpawns GetAnimalsSpawnsData(string Path)
        {

            var options = new JsonSerializerOptions
            {
                NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals
            };
            string _Path = $"{s_DataDirectory}/{Path}";
            string JSON = "";

            Logger.Log($"[FilesManager] Loading file {_Path}");
            if (File.Exists(_Path))
            {
                try
                {
                    JSON = File.ReadAllText(_Path);
                }
                catch (Exception e)
                {
                    Logger.Log($"[FilesManager] Failed to load {_Path}: {e.Message}");
                    return null;
                }
            }
            else
            {
                Logger.Log($"[FilesManager] File {_Path} not exist");
                return null;
            }

            if (string.IsNullOrEmpty(JSON))
            {
                Logger.Log($"[FilesManager] File {_Path} is empty");
                return null;
            }
            return JsonSerializer.Deserialize<ScenesAnimalSpawns>(JSON, options);
        }

        private static readonly JsonSerializerOptions SaveOptions = new()
        {
            WriteIndented = true,
            NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals
        };

        internal static bool WriteSave<T>(string path, T data)
        {
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    JsonSerializer.Serialize(stream, data, SaveOptions);
                    stream.Flush(true);
                }
                if (File.Exists(path))
                {
                    // Do not rotate a broken primary file over a good backup.
                    bool valid = true;
                    try { ReadOne<T>(path); }
                    catch (JsonException) { valid = false; }
                    File.Replace(temp, path, valid ? path + ".bak" : null);
                }
                else File.Move(temp, path);
                return true;
            }
            catch (Exception ex)
            {
                Logger.Log(ConsoleColor.Red, $"[FrostBound] Save failed {path}: {ex.Message}");
                return false;
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); }
                catch (Exception ex) { Logger.Log(ex.Message); }
            }
        }

        private static T ReadOne<T>(string path)
        {
            using var input = File.OpenRead(path);
            var data = JsonSerializer.Deserialize<T>(input, SaveOptions);
            return data is null ? throw new JsonException("Empty save") : data;
        }

        internal static T ReadSave<T>(string path) where T : class
        {
            if (!File.Exists(path) && !File.Exists(path + ".bak")) return null;
            try { return ReadOne<T>(path); }
            catch (Exception ex) when (ex is JsonException || ex is IOException)
            {
                Logger.Log(ConsoleColor.Yellow, $"[FrostBound] Reading backup for {path}: {ex.Message}");
                return ReadOne<T>(path + ".bak");
            }
        }

        public static bool SaveSceneToFile(SceneData.SaveData data, Server server)
            => WriteSave($"{s_SaveDirectory}/{server.m_Config.m_Seed}/Scenes/{data.SceneName}", data);

        public static SceneData.SaveData LoadSceneFromFile(string name, Server server)
            => ReadSave<SceneData.SaveData>($"{s_SaveDirectory}/{server.m_Config.m_Seed}/Scenes/{name}");

        public static bool SaveServerToFile(Server.SaveData data, Server server)
            => WriteSave($"{s_SaveDirectory}/{server.m_Config.m_Seed}/ServerData", data);

        public static Server.SaveData LoadServerFromFile(int seed)
            => ReadSave<Server.SaveData>($"{s_SaveDirectory}/{seed}/ServerData");

        public class SaveDataAndSeed
        {
            public int Seed;
            public Server.SaveData Save;

            public SaveDataAndSeed(int seed, Server.SaveData save)
            {
                Seed = seed;
                Save = save;
            }
        }

        public static bool MatchesCharacter(string slot, string label)
            => !string.IsNullOrWhiteSpace(label) && string.Equals(slot, label, StringComparison.OrdinalIgnoreCase);

        public static List<SaveDataAndSeed> GetServerSavesList()
        {
            List<SaveDataAndSeed> Saves = new List<SaveDataAndSeed>();
            if (Directory.Exists(s_SaveDirectory))
            {
                List<string> FilesPaths = new List<string>(Directory.GetDirectories(s_SaveDirectory));
                for (int i = 0; i < FilesPaths.Count; i++)
                {
                    string FileName = Path.GetFileName(FilesPaths[i]);
                    if (!int.TryParse(FileName, out int Seed) || Seed.ToString() != FileName) continue;
                    try
                    {
                        var data = LoadServerFromFile(Seed);
                        if (data?.Timeline != null) Saves.Add(new SaveDataAndSeed(Seed, data));
                    }
                    catch (Exception ex)
                    {
                        Logger.Log(ConsoleColor.Red, $"[FrostBound] Skipping save {Seed}: {ex.Message}");
                    }
                }
            }
            return Saves.OrderBy(x => x.Seed).ToList();
        }

        public static void DeleteSave(string SaveName)
        {
            if (!int.TryParse(SaveName, out int seed) || seed.ToString() != SaveName) return;
            Logger.Log($"[FilesManager] Delete save {$"{s_SaveDirectory}/{SaveName}"}");
            if (Directory.Exists($"{s_SaveDirectory}/{SaveName}"))
            {
                Directory.Delete($"{s_SaveDirectory}/{SaveName}", true);
            }
        }

        public static DataStr.ServerConfig LoadServerCFG()
        {
            string Path = s_ServerConfigLocation;
            string JSON = "";

            Logger.Log($"[FilesManager] Loading file {Path}");
            if (File.Exists(Path))
            {
                try
                {
                    JSON = File.ReadAllText(Path);
                }
                catch (Exception e)
                {
                    Logger.Log($"[FilesManager] Failed to load {Path}: {e.Message}");
                    return null;
                }
            }
            else
            {
                Logger.Log($"[FilesManager] File {Path} not exist");
                return null;
            }

            if (string.IsNullOrEmpty(JSON))
            {
                Logger.Log($"[FilesManager] File {Path} is empty");
                return null;
            }

            ServerConfigJSON Proxy = JsonSerializer.Deserialize<DataStr.ServerConfigJSON>(JSON);

            return Proxy.Load();
        }

        public static List<string> GetDupeList(string Path)
        {

            string _Path = $"{s_DataDirectory}/{Path}";
            string JSON = "";

            Logger.Log($"[FilesManager] Loading file {_Path}");
            if (File.Exists(_Path))
            {
                try
                {
                    JSON = File.ReadAllText(_Path);
                }
                catch (Exception e)
                {
                    Logger.Log($"[FilesManager] Failed to load {_Path}: {e.Message}");
                    return null;
                }
            }
            else
            {
                Logger.Log($"[FilesManager] File {_Path} not exist");
                return null;
            }

            if (string.IsNullOrEmpty(JSON))
            {
                Logger.Log($"[FilesManager] File {_Path} is empty");
                return null;
            }
            return JsonSerializer.Deserialize<List<string>>(JSON);
        }
    }
}
