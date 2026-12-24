using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Threading;
using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(1000)]
public class SaveManager : MonoBehaviour
{
    [Header("Менеджеры")]
    [SerializeField] private EconomyManager economyManager;
    [SerializeField] private TimeManager timeManager;
    [SerializeField] private DungeonRaidManager dungeonRaidManager;
    [SerializeField] private PlayerTaskManager playerTaskManager;
    [SerializeField] private SpecialContractManager specialContractManager;
    [SerializeField] private AdventurerManager adventurerManager;
    [Header("Сохраняемые помещения")]
    [SerializeField] private RoomUpgradeData[] rooms;

    [Header("Автосохранение (секунды реального времени)")]
    [SerializeField, Min(1f)] private float autosaveInterval = 60f;
    [SerializeField] private GameObject resetConfirmation;
    [SerializeField] private GameObject noticeWindow;
    [SerializeField] private TMPro.TMP_Text saveNotice;

    private const int SaveVersion = 11;
    private const int PreviousSaveVersion = 10;
    private string savePath;
    private string BackupPath => savePath + ".bak";
    private string TempPath => savePath + ".tmp";
    private string ResetPath => savePath + ".reset";
    private volatile bool initialized;
    public bool InitializationFinished => initialized && !busy;
    private int mainThread;
    private int saveRequested;
    private bool busy;
    private bool blocked;
    private bool leaving;
    private double nextSave;
    private Dictionary<string, RoomUpgradeData> roomMap;

    private void Start()
    {
        if (initialized || busy)
            return;

        mainThread = Thread.CurrentThread.ManagedThreadId;
        busy = true;
        try
        {
            if (!economyManager || !timeManager || !dungeonRaidManager || !playerTaskManager ||
                !specialContractManager || !adventurerManager || !TryGetRooms(out roomMap))
                throw new InvalidOperationException("Не настроены менеджеры или помещения.");

            string directory = Application.persistentDataPath;
#if UNITY_EDITOR
            directory = UnityEditor.SessionState.GetString("GuildTycoon.SaveDirectory", directory);
#endif
            Directory.CreateDirectory(directory);
            savePath = ResolvePath(directory);
            FinishReset();
            Restore();
            Schedule();
        }
        catch (Exception error)
        {
            BlockSaving(error.Message);
        }
        finally
        {
            initialized = true;
            busy = false;
        }
    }

    private static string ResolvePath(string directory)
    {
        string path = Path.Combine(directory, "guild_save.json");
        string legacy = Path.Combine(directory, "guild_save_test.json");
        if (File.Exists(path + ".reset") || File.Exists(path + ".fresh"))
            return path;
        if (File.Exists(legacy + ".reset"))
            return legacy;
        if (HasFiles(path) || !HasFiles(legacy))
            return path;

        // Старый тестовый слот используем только при поддерживаемой версии.
        // Считывается номер из заголовка, без десериализации старого прогресса.
        foreach (string candidate in new[] { legacy, legacy + ".bak", legacy + ".tmp" })
        {
            if (!File.Exists(candidate))
                continue;
            using var reader = File.OpenText(candidate);
            using var json = new Newtonsoft.Json.JsonTextReader(reader);
            try
            {
                if (json.Read() && json.Read() && json.TokenType == Newtonsoft.Json.JsonToken.PropertyName &&
                    (string)json.Value == "saveVersion" && json.Read())
                {
                    int version = Convert.ToInt32(json.Value);
                    if (version != SaveVersion && version != PreviousSaveVersion)
                        return path;
                    return legacy;
                }
            }
            catch (Newtonsoft.Json.JsonException) { }
        }
        return legacy;
    }

    private static bool HasFiles(string path) =>
        File.Exists(path) || File.Exists(path + ".bak") || File.Exists(path + ".tmp");

    private void Schedule() =>
        nextSave = Time.realtimeSinceStartupAsDouble + Mathf.Max(1f, autosaveInterval);

    private bool Ready => initialized && !busy && !leaving && !blocked;

    private void Update()
    {
        if (Ready && (Interlocked.Exchange(ref saveRequested, 0) != 0 ||
                      Time.realtimeSinceStartupAsDouble >= nextSave))
            SaveGame();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            SaveGame();
    }

    private void OnApplicationQuit() => SaveGame();

    public void ExitGame()
    {
        if (!initialized || busy || leaving)
            return;

        if (!blocked && !TrySave())
            return;

        leaving = true;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void RequestNewGame()
    {
        if (initialized && !busy && !leaving && resetConfirmation)
            resetConfirmation.SetActive(true);
    }

    public void CancelNewGame() => resetConfirmation.SetActive(false);

    public void ConfirmNewGame()
    {
        if (!initialized || busy || leaving || !resetConfirmation || !resetConfirmation.activeInHierarchy)
            return;

        busy = true;
        try
        {
            if (string.IsNullOrEmpty(savePath))
                throw new InvalidOperationException("Слот сохранения недоступен.");

            // Маркер сохраняется до завершения очистки, в том числе при прерывании.
            WriteDurable(ResetPath, "reset");
            leaving = true;
            FinishReset();
            string scene = gameObject.scene.path;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
#endif
        }
        catch (Exception error)
        {
            leaving = false;
            CancelNewGame();
            BlockSaving(error.Message);
        }
        finally { busy = false; }
    }

    private void FinishReset()
    {
        if (!File.Exists(ResetPath))
            return;

        foreach (string file in new[] { TempPath, BackupPath, savePath })
            if (File.Exists(file))
                File.Move(file, file + ".old-" + Guid.NewGuid().ToString("N"));
        // После сброса новый слот имеет приоритет даже до первой успешной записи.
        WriteDurable(Path.Combine(Path.GetDirectoryName(savePath), "guild_save.json.fresh"), "new");
        File.Delete(ResetPath);
    }

    private void Notify(string message)
    {
        Debug.LogWarning(message);
        if (saveNotice && noticeWindow)
        {
            saveNotice.text = message;
            noticeWindow.SetActive(true);
        }
    }

    private void BlockSaving(string reason)
    {
        blocked = true;
        Debug.LogWarning("SaveManager: " + reason);
        Notify("Не удалось восстановить игру. Файлы сохранены. Автосохранение отключено.");
    }

    public void SaveGame()
    {
        if (!initialized)
            return;
        if (Thread.CurrentThread.ManagedThreadId != mainThread)
        {
            Interlocked.Exchange(ref saveRequested, 1);
            return;
        }
        TrySave();
    }

    // Все точки входа Unity работают на главном потоке. Повторный вызов
    // во время снимка, записи или загрузки не начинает вторую операцию.
    private bool TrySave()
    {
        if (!Ready)
            return false;

        busy = true;
        try
        {
            SaveData snapshot = Capture();
            string json = JsonUtility.ToJson(snapshot, true);
            return Commit(json);
        }
        catch (Exception error)
        {
            Debug.LogWarning("SaveManager: " + error.Message);
            Notify("Не удалось сохранить игру. Проверьте доступ к файлам и свободное место.");
            return false;
        }
        finally
        {
            Schedule();
            busy = false;
        }
    }

    public void LoadGame()
    {
        if (Thread.CurrentThread.ManagedThreadId != mainThread || !Ready ||
            dungeonRaidManager.RaidInProgress || !adventurerManager.CanRestoreAdventurers())
            return;

        busy = true;
        try
        {
            Restore();
            Schedule();
        }
        catch (Exception error) { BlockSaving(error.Message); }
        finally { busy = false; }
    }

    private void Restore()
    {
        if (!HasFiles(savePath))
            return;

        if (dungeonRaidManager.RaidInProgress || !adventurerManager.CanRestoreAdventurers())
            throw new InvalidOperationException("Восстановление возможно только до появления авантюристов.");

        // Основной файл — последняя завершённая транзакция. Временный
        // файл нужен при прерывании первой записи или между переименованиями.
        foreach (string path in new[] { savePath, TempPath, BackupPath })
        {
            if (!TryRead(path, out SaveData data, out _))
                continue;

            Apply(data);
            if (path != savePath)
            {
                if (path == TempPath)
                    PromoteTemp();
                Notify("Прогресс восстановлен из " +
                    (path == BackupPath ? "резервной копии." : "временного файла."));
            }
            return;
        }
        throw new InvalidDataException("Нет корректного снимка версии 10 или 11.");
    }

    private static void WriteDurable(string path, string content)
    {
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(content);
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(true);
    }

    private bool Commit(string json)
    {
        bool validMain = TryRead(savePath, out _, out string previous);
        if (validMain && previous == json)
            return true;

        if (!validMain && HasFiles(savePath) && !TryRead(BackupPath, out _, out _))
        {
            if (!TryRead(TempPath, out _, out _))
            {
                BlockSaving("Исходные файлы повреждены. Запись отменена.");
                return false;
            }
            PromoteTemp();
            validMain = true;
        }

        WriteDurable(TempPath, json);
        if (!TryRead(TempPath, out _, out string written) || written != json)
            throw new InvalidDataException("Проверка записанного снимка не пройдена.");

        if (validMain)
            File.Replace(TempPath, savePath, BackupPath);
        else
            PromoteTemp();
        if (File.Exists(savePath + ".fresh"))
            File.Delete(savePath + ".fresh");
        return true;
    }

    private void PromoteTemp()
    {
        if (File.Exists(savePath))
            File.Replace(TempPath, savePath, null);
        else
            File.Move(TempPath, savePath);
    }

    private bool TryRead(string path, out SaveData data, out string json)
    {
        data = null;
        json = null;
        if (!File.Exists(path))
            return false;

        // Ошибки доступа должны остановить операцию, а не считаться порчей JSON.
        try
        {
            json = File.ReadAllText(path, new System.Text.UTF8Encoding(false, true));
            var document = JObject.Parse(json, new JsonLoadSettings
            {
                DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
            });
            data = JsonUtility.FromJson<SaveData>(json);
            if (data == null || (data.saveVersion != SaveVersion && data.saveVersion != PreviousSaveVersion))
                return false;

            // JsonUtility молча подставляет нули в отсутствующие поля.
            var shape = JObject.Parse(JsonUtility.ToJson(data));
            return MatchesSchema(document, shape, data.saveVersion == PreviousSaveVersion)
                && Validate(data);
        }
        catch (Exception error) when (error is Newtonsoft.Json.JsonException ||
                                      error is ArgumentException || error is OverflowException)
        {
            return false;
        }
    }

    private static bool MatchesSchema(JToken actual, JToken expected, bool legacy)
    {
        if (actual == null)
            return false;

        if (expected is JObject fields && actual is JObject record)
        {
            foreach (var field in fields.Properties())
            {
                if (field.Name == nameof(AdventurerSaveData.visualClass) && record[field.Name] == null)
                    continue;
                if (legacy && field.Name == "isPurchased" && record[field.Name] == null)
                    continue;
                if (!MatchesSchema(record[field.Name], field.Value, legacy))
                    return false;
            }
            return true;
        }

        if (expected is JArray items && actual is JArray array)
        {
            if (items.Count != array.Count)
                return false;
            for (int i = 0; i < items.Count; i++)
                if (!MatchesSchema(array[i], items[i], legacy))
                    return false;
            return true;
        }

        if (expected.Type == JTokenType.Float)
            return (actual.Type == JTokenType.Float || actual.Type == JTokenType.Integer)
                && float.IsFinite(actual.Value<float>());
        if (expected.Type == JTokenType.Integer)
            return actual.Type == expected.Type && actual.Value<long>() == expected.Value<long>();
        return actual.Type == expected.Type;
    }

    private bool Validate(SaveData data)
    {
        if (data.currentDay < 1 || data.currentHour < 0 || data.currentHour >= 24 ||
            data.crystals < 0 || data.rooms == null || !PrepareRoomData(data, roomMap))
            return false;

        var records = new Dictionary<string, RoomSaveData>();
        foreach (RoomSaveData record in data.rooms)
        {
            var room = roomMap[record.roomId];
            if (record.level < 1 || record.level > room.MaxLevel)
                return false;
            if (room.GetComponent<BedroomRoom>() == null && (record.isDirty || !record.isPurchased))
                return false;
            if (room.GetComponent<RoomPersonnel>() == null
                ? record.hiredStaff != -1
                : record.hiredStaff < 0 || record.hiredStaff > 5)
                return false;
            records.Add(record.roomId, record);
        }

        if (!dungeonRaidManager.ValidateDungeonSaveData(data.dungeons) ||
            !playerTaskManager.ValidateTaskSaveData(data.playerTasks) ||
            !specialContractManager.ValidateContractSaveData(data.specialContract) ||
            !dungeonRaidManager.ValidateRaidSaveData(data.activeRaid, data.adventurers) ||
            !adventurerManager.ValidateAdventurerGroupSaveData(data.adventurers) ||
            !dungeonRaidManager.ValidateRaidDungeonAvailability(data.activeRaid, data.dungeons))
            return false;

        foreach (var resident in data.adventurers.residents)
            if (!records.TryGetValue(resident.bedroomId, out var bedroom) ||
                !bedroom.isPurchased || bedroom.isDirty)
                return false;
        return true;
    }

    private SaveData Capture()
    {
        var data = new SaveData
        {
            saveVersion = SaveVersion,
            gold = economyManager.Gold,
            crystals = economyManager.Crystals,
            currentDay = timeManager.CurrentDay,
            currentHour = timeManager.CurrentHour,
            rooms = new RoomSaveData[rooms.Length],
            dungeons = dungeonRaidManager.GetDungeonSaveData(),
            playerTasks = playerTaskManager.GetTaskSaveData(),
            specialContract = specialContractManager.GetContractSaveData(),
            adventurers = adventurerManager.GetAdventurerGroupSaveData(),
            activeRaid = dungeonRaidManager.GetRaidSaveData()
        };

        for (int i = 0; i < rooms.Length; i++)
        {
            RoomUpgradeData room = rooms[i];
            var bedroom = room.GetComponent<BedroomRoom>();
            var personnel = room.GetComponent<RoomPersonnel>();
            if (bedroom && bedroom.IsOccupied && (bedroom.IsDirty || !bedroom.IsPurchased))
                throw new InvalidDataException("Недоступная спальня занята: " + room.SaveId);

            data.rooms[i] = new RoomSaveData
            {
                roomId = room.SaveId,
                level = room.Level,
                hiredStaff = personnel ? personnel.HiredStaff : -1,
                isPurchased = !bedroom || bedroom.IsPurchased,
                isDirty = bedroom && bedroom.IsDirty
            };
        }

        if (!Validate(data))
            throw new InvalidDataException("Снимок не прошёл проверку.");
        return data;
    }

    private void Apply(SaveData data)
    {
        // Восстанавливаем экономику.
        economyManager.LoadEconomyData(
            data.gold,
            data.crystals
        );
        // Восстанавливаем игровое время.
        timeManager.LoadTimeData(
            data.currentDay,
            data.currentHour
        );
        // Восстанавливаем уровни помещений.

        foreach (RoomSaveData roomData in data.rooms)
        {
            roomMap[roomData.roomId].LoadLevel(
                roomData.level
            );
        }
        // Восстанавливаем нанятый персонал.

        foreach (RoomSaveData roomData in data.rooms)
        {
            RoomUpgradeData room =
                roomMap[roomData.roomId];

            RoomPersonnel personnel =
                room.GetComponent<RoomPersonnel>();

            if (personnel != null)
            {
                personnel.LoadPersonnelData(
                    roomData.hiredStaff
                );
            }
        }
        // Восстанавливаем прогресс данжей.

        dungeonRaidManager.LoadDungeonSaveData(
            data.dungeons
        );
        // Восстанавливаем задания игрока.

        playerTaskManager.LoadTaskSaveData(
            data.playerTasks
        );
        // Восстанавливаем особый контракт.

        specialContractManager.LoadContractSaveData(
            data.specialContract
        );
        // Восстанавливаем состояние спален.

        foreach (RoomSaveData roomData in data.rooms)
        {
            RoomUpgradeData room =
                roomMap[roomData.roomId];

            BedroomRoom bedroom =
                room.GetComponent<BedroomRoom>();

            if (bedroom == null)
                continue;

            bedroom.RestorePurchaseState(roomData.isPurchased);

            if (roomData.isDirty)
            {
                bedroom.SetDirty();
            }
            else
            {
                bedroom.SetClean();
            }
        }

        if (!adventurerManager.LoadAdventurerGroupSaveData(data.adventurers) ||
            !dungeonRaidManager.LoadRaidSaveData(data.activeRaid, adventurerManager))
            throw new InvalidDataException("Не удалось восстановить жильцов или рейд.");
    }

    private bool TryGetRooms(
        out Dictionary<string, RoomUpgradeData> roomMap)
    {
        roomMap = new Dictionary<string, RoomUpgradeData>();

        if (rooms == null || rooms.Length == 0)
        {
            Debug.LogError("Не назначены сохраняемые помещения.");
            return false;
        }

        foreach (RoomUpgradeData room in rooms)
        {
            if (room == null)
            {
                Debug.LogError("В массиве Rooms есть пустая ссылка.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(room.SaveId))
            {
                Debug.LogError(
                    "У помещения отсутствует Save Id: " + room.name
                );

                return false;
            }

            if (roomMap.ContainsKey(room.SaveId))
            {
                Debug.LogError(
                    "Повторяющийся Save Id: " + room.SaveId
                );

                return false;
            }

            roomMap.Add(room.SaveId, room);
        }

        return true;
    }


    private bool PrepareRoomData(SaveData data, Dictionary<string, RoomUpgradeData> roomMap)
    {
        bool legacy = data.saveVersion == PreviousSaveVersion;
        var records = new List<RoomSaveData>(data.rooms);
        var ids = new HashSet<string>();

        foreach (RoomSaveData record in records)
        {
            if (record == null || string.IsNullOrWhiteSpace(record.roomId) ||
                !roomMap.TryGetValue(record.roomId, out var room) || !ids.Add(record.roomId))
                return false;

            BedroomRoom bedroom = room.GetComponent<BedroomRoom>();
            if (legacy)
            {
                // Версия 10 содержит только прежние игровые помещения.
                if (bedroom != null && !bedroom.StartsPurchased)
                    return false;
                record.isPurchased = true;
            }

            if (bedroom != null && !record.isPurchased &&
                (bedroom.StartsPurchased || record.level != 1 || record.isDirty))
                return false;
        }

        foreach (var pair in roomMap)
        {
            if (ids.Contains(pair.Key))
                continue;

            BedroomRoom bedroom = pair.Value.GetComponent<BedroomRoom>();
            if (!legacy || bedroom == null || bedroom.StartsPurchased)
                return false;

            records.Add(new RoomSaveData
            {
                roomId = pair.Key,
                level = 1,
                hiredStaff = -1,
                isPurchased = false,
                isDirty = false
            });
        }

        data.rooms = records.ToArray();
        return true;
    }

    [ContextMenu("TEST - Сохранить игру")]
    private void TestSaveGame()
    {
        if (Application.isPlaying)
            SaveGame();
    }

    [ContextMenu("TEST - Загрузить игру")]
    private void TestLoadGame()
    {
        if (Application.isPlaying)
            LoadGame();
    }
}
