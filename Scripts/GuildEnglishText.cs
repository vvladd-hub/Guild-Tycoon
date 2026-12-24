using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;

// Переводим только представление. В TMP_Text.text остаётся исходная строка.
internal sealed class GuildEnglishText : ITextPreprocessor
{
    internal static readonly GuildEnglishText Instance = new GuildEnglishText();

    private static readonly Dictionary<string, string> Labels = new Dictionary<string, string>
    {
        { "Золото: 0", "Gold: 0" },
        { "Настройки", "Settings" },
        { "Репорт", "Report" },
        { "Звук", "Sound" },
        { "Музыка", "Music" },
        { "Язык", "Lang." },
        { "Русский", "English" },
        { "Новая игра", "New Game" },
        { "Выйти", "Quit" },
        { "Опишите вашу проблему", "Describe the issue" },
        { "Введите описание проблемы...", "Describe the issue..." },
        { "Отправить", "Send" },
        { "Опишите проблему.", "Describe the issue." },
        { "Минимум 10 символов.", "Enter at least 10 characters." },
        { "Репорт отправлен", "Report sent" },
        { "Некорректное сообщение", "Invalid message" },
        { "Ошибка подключения", "Connection error" },
        { "Слишком частая отправка", "Please wait before retrying" },
        { "Не удалось отправить репорт", "Could not send report" },
        { "Персонал", "Staff" },
        { "Комната отдыха", "Break Room" },
        { "Главная комната", "Main Hall" },
        { "Комната слуг", "Staff Room" },
        { "Лазарет", "Infirmary" },
        { "Таверна", "Tavern" },
        { "Тренировочная", "Training Hall" },
        { "Повар", "Cook" },
        { "Врач", "Doctor" },
        { "Инструктор", "Trainer" },
        { "Регистратор", "Registrar" },
        { "Уборщица", "Cleaner" },
        { "Улучшить", "Upgrade" },
        { "Купить", "Buy" },
        { "Закрыта", "Locked" },
        { "Откройте спальню\nдля нового жильца", "Unlock this room\nfor a new resident" },
        { "Обзор", "Overview" },
        { "Нанять", "Hire" },
        { "Этапы не заданы", "No stages set" },
        { "Все этапы открыты", "All stages unlocked" },
        { "Комната уже приобретена.", "Room already owned." },
        { "Покупка недоступна.", "Purchase unavailable." },
        { "Эта профессия временно недоступна.", "Role unavailable." },
        { "Нет свободных рабочих мест.", "No openings." },
        { "Не назначен менеджер экономики.", "Economy unavailable." },
        { "Недостаточно золота", "Not enough gold" },
        { "Недостаточно золота!", "Not enough gold!" },
        { "Недостаточно золота.", "Not enough gold." },
        { "Недостаточно кристаллов!", "Not enough crystals!" },
        { "Данжи", "Dungeons" },
        { "Лабиринт Минотавра", "Minotaur's Maze" },
        { "Замшелое подземелье", "Mossy Dungeon" },
        { "Древнее подземелье, стены которого покрыты мхом.", "An ancient dungeon with moss-covered walls." },
        { "Древний лабиринт, населённый опасными монстрами.", "An ancient maze full of deadly monsters." },
        { "Откроется после прохождения\nЛабиринта Минотавра", "Clear Minotaur's Maze\nto unlock" },
        { "Подтверждение рейда", "Confirm Raid" },
        { "После рейда возможны\nранения", "Adventurers may\nreturn injured" },
        { "Награда:", "Reward:" },
        { "Сбор группы", "Forming party" },
        { "Отправление", "Departing" },
        { "Возвращение", "Returning" },
        { "Завершить", "Finish" },
        { "Другой рейд уже выполняется.", "Raid already in progress." },
        { "Данж не назначен.", "No dungeon selected." },
        { "Данж недоступен.", "Dungeon unavailable." },
        { "Сейчас рейд нельзя завершить.", "Can't finish this raid yet." },
        { "Участник рейда недоступен.", "Party member unavailable." },
        { "Недостаточно участников рейда.", "Not enough party members." },
        { "Не удалось назначить участника.", "Could not assign party member." },
        { "Потеряны данные рейда.", "Raid data lost." },
        { "Не удалось собрать группу вовремя.", "Party took too long to form." },
        { "Не удалось отправить группу.", "Could not send party." },
        { "Группа не добралась до выхода.", "Party could not reach the exit." },
        { "Не удалось завершить рейд.", "Could not finish raid." },
        { "Менеджер рейдов отключён.", "Raids unavailable." },
        { "Задания", "Tasks" },
        { "Заработать золото", "Earn Gold" },
        { "Выполнить контракты", "Complete Contracts" },
        { "Улучшить комнаты", "Upgrade Rooms" },
        { "Завершить рейды", "Complete Raids" },
        { "Забрать", "Claim" },
        { "В процессе", "In Progress" },
        { "Патрулирование окрестностей", "Patrol the Area" },
        { "Поиск потерянных припасов", "Find Lost Supplies" },
        { "Зачистка логова монстров", "Clear the Monster Den" },
        { "Особые контракты", "Special Contracts" },
        { "Контракт экспедиции", "Expedition Contract" },
        { "Рейды идут быстрее", "Faster raids" },
        { "Другой\nактивен", "Another\nactive" },
        { "Контракт лекарей", "Healers' Contract" },
        { "Лечение идёт быстрее", "Faster healing" },
        { "Контракт безопасности", "Security Contract" },
        { "Снижает шанс ранений", "Lower injury risk" },
        { "Контракт рекрутинга", "Recruitment Contract" },
        { "Новые авантюристы \nприходят быстрее", "New adventurers\narrive sooner" },
        { "Неизвестный контракт.", "Unknown contract." },
        { "Уже действует другой контракт.", "Another contract is active." },
        { "Менеджер контрактов не назначен.", "Contracts unavailable." },
        { "Начать новую игру?", "Start a new game?" },
        { "Текущий прогресс и\nрезервная копия будут\nсброшены.", "Your progress and\nbackup will be\nerased." },
        { "Отмена", "Cancel" },
        { "Начать", "Start" },
        { "Понятно", "OK" },
        { "Не удалось восстановить игру. Файлы сохранены. Автосохранение отключено.", "Load failed. Save files kept. Autosave disabled." },
        { "Не удалось сохранить игру. Проверьте доступ к файлам и свободное место.", "Save failed. Check file access and free space." },
        { "Прогресс восстановлен из резервной копии.", "Progress restored from backup." },
        { "Прогресс восстановлен из временного файла.", "Progress restored from a temporary file." },
        { "Исходные файлы повреждены. Запись отменена.", "Save files damaged. Write cancelled." },
        { "Ошибка загрузки. Перезапустите игру.", "Loading failed. Restart the game." },
    };

    // Форматы содержат только игровые числа и фиксированные фрагменты.
    private static readonly (Regex pattern, string format)[] Formats =
    {
        (new Regex(@"^Жилая комната (\d+)$"), "Bedroom $1"),
        (new Regex(@"^Заработайте (\d+) золота в гильдии\.$"), "Earn $1 gold at the guild."),
        (new Regex(@"^Выполните контракты\. Количество: (\d+)\.$"), "Complete $1 contracts."),
        (new Regex(@"^Улучшите помещения (\d+) раз\.$"), "Upgrade rooms $1 times."),
        (new Regex(@"^Завершите рейды\. Количество: (\d+)\.$"), "Complete $1 raids."),
        (new Regex(@"^(\d+) авантюрист(?:а|ов)? временно\s+покинут гильдию$"), "$1 adventurers will leave\nthe guild temporarily"),
        (new Regex(@"^(\d+) монет \+ (\d+)% прогресса$"), "$1 gold + $2% progress"),
        (new Regex(@"^(\d+)/(\d+) → ур\. (\d+)$"), "$1/$2 → Lv. $3"),
        (new Regex(@"^Заработать (\d+) золота$"), "Earn $1 gold"),
        (new Regex(@"^Выполнить контрактов: (\d+)$"), "Contracts to complete: $1"),
        (new Regex(@"^Улучшить помещения: (\d+)$"), "Room upgrades: $1"),
        (new Regex(@"^Завершить рейдов: (\d+)$"), "Raids to complete: $1"),
    };

    public string PreprocessText(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        // Таймеры HH:MM:SS, счётчики и суммы не требуют обработки.
        bool russian = false;
        foreach (char c in text)
            if (c >= '\u0400' && c <= '\u04ff') { russian = true; break; }
        if (!russian) return text;

        string value = text.Trim();
        if (Labels.TryGetValue(value, out var label)) return label;
        switch (value)
        {
            case "Выполните контракты. Количество: 1.": return "Complete 1 contract.";
            case "Улучшите помещения 1 раз.": return "Upgrade a room once.";
            case "Завершите рейды. Количество: 1.": return "Complete 1 raid.";
            case "1 авантюрист временно покинет гильдию": return "1 adventurer will leave\nthe guild temporarily";
        }

        if (value.Contains("/день"))
            return value.Replace("Общая зарплата:", "Total pay:").Replace("Зарплата:", "Pay:")
                .Replace("Всего:", "Total:").Replace("/день", "/day");
        if (value.Contains(" сек") || value.Contains("/сек") || value.Contains(" мин") ||
            value.StartsWith("Время:") || value.StartsWith("Осталось:"))
            return value.Replace("Время:", "Time:").Replace("Осталось:", "Left:")
                .Replace(" ч.", "h").Replace(" минут", "m").Replace(" мин", "m")
                .Replace(" сек", "s").Replace("/сек", "/s").Replace(',', '.');

        if (value.StartsWith("ур. ")) return "Lv. " + value.Substring(4);
        if (value.StartsWith("Нанято:")) return value.Replace("Нанято:", "Hired:");
        if (value.StartsWith("Прогресс:")) return value.Replace("Прогресс:", "Progress:");
        if (value.StartsWith("Авантюристы:")) return value.Replace("Авантюристы:", "Adventurers:");
        if (value.StartsWith("Недостаточно авантюристов:"))
            return value.Replace("Недостаточно авантюристов:", "Not enough adventurers:");
        if (value.StartsWith("Сбор:")) return value.Replace("Сбор:", "Party:");
        if (value.StartsWith("Цена:")) return value.Replace("Цена:", "Cost:");
        if (value.StartsWith("Золото:")) return value.Replace("Золото:", "Gold:");
        foreach (var (pattern, format) in Formats)
        {
            var match = pattern.Match(value);
            if (match.Success) return match.Result(format);
        }
        return text;
    }
}
