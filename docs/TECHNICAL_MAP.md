# Карта кода

Параметры компонентов могут переопределяться в Inspector. Значения по умолчанию в C# не всегда совпадают с настройками APK.

| Тема | Где смотреть |
| --- | --- |
| Запуск и время | [GuildLoading](../Scripts/GuildLoading.cs), [TimeManager](../Scripts/Time/TimeManager.cs) |
| Путь посетителя | [Генерация](../Scripts/Adventurers/AdventurerManager.cs) → [прибытие](../Scripts/AdventurerArrival.cs) → [регистрация](../Scripts/ReceptionManager.cs) → [состояния жильца](../Scripts/AdventurerMovement.cs) |
| Помещения | [Улучшения](../Scripts/RoomUpgradeData.cs), [визуальные стадии](../Scripts/RoomVisualStageController.cs), [персонал](../Scripts/Personnel) |
| Прогресс | [Задания](../Scripts/PlayerTasks), [рейды](../Scripts/Dungeons), [контракты](../Scripts/SpecialContracts) |
| Интерфейс | [Окна](../Scripts/UIWindowManager.cs), [язык](../Scripts/SettingsLanguageController.cs), [перевод](../Scripts/GuildEnglishText.cs) |
| Данные | [Сохранения](../Scripts/SaveSystem/SaveManager.cs), [отправка отчёта](../Scripts/ReportValidation.cs) |

## Персонажи

| FBX | Клипы |
| --- | --- |
| [Warrior](../Characters/Warrior.fbx) | Walk, Eat, Train |
| [Archer](../Characters/Archer.fbx) | Walk, Eat, Train |
| [Mage](../Characters/Mage.fbx) | Walk, Eat, Train |
| [Registrar](../Characters/Registrar.fbx) | Write |
| [Doctor](../Characters/Doctor.fbx) | Heal |
| [Cleaner](../Characters/Cleaner.fbx) | Walk, Sweep |

[GuildCharacterVisual](../Scripts/GuildCharacterVisual.cs) выбирает модель при появлении. Веса воина, лучника и мага составляют 45%, 35% и 20%. Поле visualClass сохраняет выбор. Движение задаёт NavMeshAgent, а Animator повторяет состояние персонажа без Root Motion. [CharacterIndicator](../Scripts/CharacterIndicator.cs) отображает прогресс действия или временную эмоцию.

## Сохранение и сеть

SaveManager записывает временный файл, проверяет его и хранит предыдущую корректную копию. Автосохранение работает с интервалом 60 секунд реального времени. В исходниках демонстрации ReportValidation использует недействительный адрес. Готовый APK использует рабочую конфигурацию. Автоматической повторной отправки нет.
