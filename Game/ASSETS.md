# Ресурсы «Лабиринта Древних»

## Карта мира и парные вещи · 21 декабря 2026

Рельеф, пена у берегов, мосты, деревья, силуэты поселений и входы в подземелья нарисованы средствами проекта в `VelisArt.WorldChart.cs`. Координаты дорог и берегов берутся из `Engine/WorldChart.cs`, `Highway`, `Province` и `Tideway`. Игрок, цель, маршрут, личный флаг и подписи накладываются отдельно в `MainWindow.WorldChart.cs`.

Для пар снаряжения и эпизода «Склеп дозора» используются существующие пиктограммы предметов, портреты и звуки игры. Золотая кнопка Q и этапы журнала используют стили WPF проекта. Новых сторонних файлов этот выпуск не добавляет.

## Особые атаки отрядов · 21 декабря 2026

Ромб, следы копья, искры, волна и обратная вспышка лечения рисуются кодом игры в `MainWindow.MobAttacks.cs` с помощью `UI/MotionInk.cs`. Для залпа используется полёт стрелы из того же набора. В `MainWindow.Tactics.cs` к голосу врага добавлен один из имеющихся звуков `maul`, `bolt`, `bell-catch`, `claw`, `counter`, `burn`. Новых внешних изображений и аудиозаписей нет.

## Противники и хранители · 21 декабря 2026

Вся пиксельная графика противников собрана для этой игры в C#. `VelisArt.Fighters.cs`, `VelisArt.Orders.cs`, `VelisArt.Creatures.cs` и `VelisArt.Keepers.cs` рисуют воинов, стрелков, магов, зверей и боссов. Варианты для отдельных встреч находятся в `VelisArt.Crypt.cs`, `VelisArt.Descent.cs`, `VelisArt.Raiders.cs`, `VelisArt.Excursions.cs`, `VelisArt.Shaft.cs` и `VelisArt.Vaults.cs`. Кадры и портреты выбирает `MainWindow.Opponents.cs`. Внешние наборы спрайтов не использовались.

## Тракты, противники и клинки · 20 декабря 2026

Берег, мостовые подходы, валуны, домики, путники, лагерь, разбойники и отделка оружия рисуются кодом проекта в `VelisArt.Highway.cs`, `VelisArt.Rivers.cs`, `VelisArt.Raiders.cs`, `VelisArt.Weapons.cs` и `VelisArt.WeaponPose.cs`. Полёт стрелы рисует `UI/MotionInk.cs`. Внешних изображений для этих сцен нет.

В `UI/GameAudio.cs` разбойник использует варианты `sword` с множителем скорости 1,16, его напарник — `ChthonicArcher-attack` с множителем 0,86. Перевязка использует существующий звук `heal`. Новых записей в поставке нет. Источники и условия использования приведены ниже.

## Перезвон и оружие · 20 декабря 2026

Колокола, узоры и учебные клетки нарисованы кодом в `VelisArt.Chimes.cs` и `VelisArt.ChimeStudy.cs`. Звуки колоколов синтезируются в `UI/GameAudio.Chimes.cs` при запуске. За рисунок Перезвона и его попадание отвечает `MainWindow.Chimes.cs`. В `MainWindow.RelicFx.cs` эффекты оружия, следы, метки и вспышки хранителей используют примитивы WPF и палитру `UI/MotionInk.cs`.

Значки оружия взяты из действующего набора игры. Семь откликов и четыре предупреждения используют имеющиеся записи из `Assets/Audio/Foley` с задержкой и отдельной громкостью. Их имена перечислены в `MainWindow.RelicFx.cs` и `MainWindow.Tactics.cs`. Новых внешних записей и изображений нет.

## Первый бой · 20 декабря 2026

Золотая метка шага и цели рисуется в WPF в `MainWindow.Patrol.cs` над клеткой действующей карты. В подсказках и журнале используются имеющиеся значки `HudArt`. Новых внешних изображений, звуков и шрифтов в этом обновлении нет.

## Тракты · 20 декабря 2026

Ландшафт, телега Сайры, сигнальные флаги, костёр, дорожные камни и обломки обоза нарисованы пиксельными примитивами в `VelisArt.Highway.cs`. Местность на карте M строится из тайлов, по которым идёт герой. Для кнопок городов в `VelisArt.Atlas.cs` нарисованы три пиксельные миниатюры — крыши Велиса, корабль Тарвы и башни Ирдена. Для стоянок используются уменьшенные спрайты самих объектов. Новые встречи используют графику существ, перевалов и боевых поз из комплекта игры. Входы на тракт продолжают деревянный и рунный мосты Велиса. За общие координаты отвечают `Engine/Highway.cs` и `MainWindow.Highway.cs`.

На дороге звучат существующие дорожные темы, вода, костёр, шаги и копыта. Новых внешних записей и изображений в этом обновлении нет.

## Уроки, ремесло и переправы · 19 декабря 2026

Рисунки уроков Эйры и упражнений созданы в `VelisArt.Eira.cs`, `VelisArt.Practice.cs`, `VelisArt.PracticeProps.cs` и `VelisArt.TrailPractice.cs`. Заготовка, шкала и отметки кузнеца рисуются в `VelisArt.Forging.cs`. В `UI/TurnMotion.cs` задано время движения и контакта для анимации, звука и показаний здоровья.

В `VelisArt.Bridges.cs` находятся арфа, лебёдка и детали переправ. Для трёх нот арфы микшер `UI/GameAudio.cs` использует запись `Assets/Audio/Foley/resonance.wav` из поставляемого набора со скоростями 0,75, 0,9375 и 1,125. Новых файлов звука и внешней графики в этом обновлении нет.

В `UI/DuskPalette.cs` и `VelisArt.Night.cs` меняются цвета и детали отдельных спрайтов. Ночной рисунок сохраняет прозрачность и размеры исходного спрайта.

## Путь к первому заказу · 18 декабря 2026

Рамки дерева и пергамента, окантовка мини-карты и стрелка указателя собраны в проекте из примитивов WPF в `UI/TrailPanel.cs`, `MainWindow.xaml` и `MainWindow.Wayfinding.cs`. Мини-карта берёт рельеф из текущего участка мира. Положение заготовки в воде и пар при закалке рисуются в `VelisArt.Forging.cs`. Для этого обновления внешние изображения и новые звуковые файлы не понадобились.

## Дороги, башня и снаряжение · 18 декабря 2026

Эта часть графики нарисована в проекте на общей пиксельной сетке. В игре нет запросов к сервисам генерации.

- `VelisArt.Motion.cs`, `VelisArt.Forging.cs` и `VelisArt.Road.cs` задают силуэты мечей, серпов и крюков, материалы и позы. Портрет берётся из позы покоя с тем же оружием.
- `VelisArt.Passage.cs` рисует переходы и арки, `VelisArt.BattleGate.cs` рисует открывающуюся решётку. Изображения для воды, галерей и верхнего яруса находятся в `VelisArt.TideVault.cs`, `VelisArt.Vaults.cs` и `VelisArt.Watchfire.cs`.
- `VelisArt.Money.cs`, `VelisArt.Treasure.cs` и `VelisArt.Stock.cs` задают знаки трёх монет, формы и палитры трофеев, цельного кварца и его шелухи. Окно награды, рюкзак и лавки используют одни изображения.
- `VelisArt.Fireside.cs`, `VelisArt.Details.cs`, `UI/DuskPalette.cs` и `MainWindow.Lanterns.cs` отвечают за интерьер, деревья, вечерние и ночные цвета и источники света.
- `VelisArt.Mechanisms.cs` и `VelisArt.Benches.cs` рисуют витраж, вентили, алхимические сосуды и детали механизмов. Отдельных видеороликов для мини-игр нет.

Для проверки оружия используйте `Tools/SceneBench --weapons`. Изображение с образцами поз создаётся только при запуске инструмента. Записи из галереи сделаны в окне WPF и в состав ресурсов игры не входят.

## Путевые огни и отряды · 17 декабря 2026

В `VelisArt.WatchLights.cs` нарисованы пиксельные пасека, лампада, жаровня, красильный двор, указатель, труба, арфа и детали берега. `MainWindow.WatchLights.cs` размещает рисунки на карте. Координаты и размеры оснований задаёт `Engine/WatchLight.cs`. Экранные рамки замахов, индикаторы здоровья и следы ударов рисуются в WPF. В отрядах используются существующие персонажи, анимации и записи игры. Для этих изменений внешние файлы и новые лицензии не понадобились.

## Карта, тренировки и мастерские · 17 декабря 2026

Новые изображения собраны из пикселей в коде проекта. Внешние наборы и сетевые запросы для этих сцен не используются.

- `VelisArt.EastWatch.cs` и `VelisArt.Lakeside.cs` рисуют секции ограды, парные створки, фонари, берег, лодку, мосток, мельницу с вращающимися лопастями, поплавок, окуня и выпечку. Координаты берега и предметов берутся из `Engine/NorthBank.cs`. Деревья и рябь используют существующие рисунки Велиса.
- `VelisArt.Forging.cs` рисует заготовку, молот, горн, искры, клинки, серпы и крюки. У рецепта, заготовки и результата один идентификатор.
- `VelisArt.Equipment.cs` и `MainWindow.Assembly.cs` дают образцы брони и талисманов. Девять деталей нарезаются из соответствующего рисунка в памяти.
- `VelisArt.Practice.cs`, `VelisArt.PracticeProps.cs` и `VelisArt.Motion.cs` используют героев проекта, Мороша и тренировочный инвентарь. Время фаз боевого действия задаёт `UI/TurnMotion.cs`.
- `VelisArt.Benches.cs` рисует колбы, шестерни и изделия Тарвы. `VelisArt.Atlas.cs`, `VelisArt.Dungeons.cs` и `VelisArt.TideVault.cs` отвечают за карту и дорожные подземелья.
- Звуки упражнений и ремёсел воспроизводятся существующим микшером из ресурсов, перечисленных ниже. Кадры в галерее и видео — захват окна WPF и микшера при автоматическом прохождении. Для запуска игры эти записи не требуются.

## Горожане и вылазки

Четыре образа прохожих созданы в ходе разработки с ImageGen. Исходный лист 1086 × 1448 находится в `Assets/Visuals/Source/velis-villagers.png`. [Сценарий нарезки](Tools/SliceTownsfolk.ps1) выравнивает опорную точку и переводит 12 кадров в палитру Велиса. В игру встроен только готовый лист `velis-townsfolk.png` размером 96 × 100. Каждая ячейка занимает 32 × 25 пикселей. У каждого героя массовки три позы. Запуск не обращается к сервису генерации. Графика турнирного круга, походных арен, затерянной почты и зала рун собрана в коде `VelisArt.Excursions.cs`.

## Побережье

Спрайты Тарвы и Лиора нарисованы в коде проекта на сетке 16 пикселей в `VelisArt.Tide.cs`, `VelisArt.Harbour.cs` и `VelisArt.Actors.cs`. Музыка и записи окружения перечислены ниже. Сводка прибоя длится 61 секунду и использует две уже лицензированные записи, VistulaShort и Mild Wind. Её можно отдельно собрать командой `node Tools/Ambience.mjs surf` при наличии исходных записей.

## Музыка

Все перечисленные записи, музыка и звуковые слои опубликованы их авторами под [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). В папке [Assets/Audio/Licenses](Assets/Audio/Licenses/) лежат список авторов, исходные лицензии наборов и отдельные тексты лицензий библиотек. Звук других игр в сборку не переносился.

| Файл в Assets/Audio/Score | Применение | Автор и источник |
|---|---|---|
| `fairy-adventure.ogg` | Дорога к Велису, главное меню | MintoDog · [Fairy Adventure](https://opengameart.org/content/fairy-adventure) |
| `mystical-rpg-maker-town-theme.ogg` | Дом и улицы Велиса | symphony · [Mystical RPG Maker Town Theme](https://opengameart.org/content/mystical-rpg-maker-town-theme) |
| `bards-tale.ogg` | Тракт, Тарва и восток долины | RandomMind · [Medieval – The Bard’s Tale](https://opengameart.org/content/medieval-the-bards-tale) |
| `port-town.ogg` | Синяя гавань Лиора днём | beardalaxy · [Port Town Loop](https://opengameart.org/content/port-town-loop), 01.07.2024, оригинальный port_town_in_game.ogg |
| `forest-whisper.ogg` | Вечер, ночь и тихие переходы | Cleyton Kauffman · [Forest Whisper Theme](https://opengameart.org/content/forest-whisper-theme) |
| `fairy-battles.ogg` | Схватки | MintoDog · [Fairy Battles](https://opengameart.org/content/fairy-battles) |
| `heat-battle.ogg` | Бой на чёрном камне | MintoDog · [Heat Battle](https://opengameart.org/content/heat-battle) |
| `fairy-boss-battles.ogg` | Хранители и Древний | MintoDog · [Fairy Boss Battles](https://opengameart.org/content/fairy-boss-battles) |

Music by Cleyton Kauffman — [SoundCloud](https://soundcloud.com/cleytonkauffman). «The Bard’s Tale» перекодирована из авторского Loop_The_Bards_Tale.wav в стерео Ogg Vorbis, 44,1 кГц, качество 6. Для остальных тем использованы опубликованные Ogg. Имена в меню обозначают сцены игры.

Игровой микшер выравнивает громкость тем при воспроизведении, сохраняет позицию уходящей мелодии и плавно сводит соседние темы. По 64 кадра звука на каждой стороне повтора сглажены без изменения длины композиции.

## Эффекты

В Assets/Audio/Foley находятся 214 готовых WAV для 137 событий. Исходные звуки обрезаны по атаке, сведены в несколько слоёв с разными задержками, фильтрами, скоростью, громкостью и короткими отражениями. Несколько дублей одного события обозначены суффиксами .2, .3 и далее. Дубли перемешиваются после каждого полного набора без повтора на его границе. Звук попадания зависит от материала цели.

Три тактических приёма на E получили по два варианта. В таране щитом (bash) слышны ремень, дерево и звон обода. Для натиска Мороша (rush) соединены два шага, движение ткани и медвежье рычание. В отскоке (spring-bolt) пружина, свист болта и шаг назад звучат последовательно. В момент контакта через 100–108 мс игровой микшер добавляет удар по материалу противника. Источники CC0 перечислены ниже, состав слоёв сохранён в Tools/Foley.mjs. При наличии локальных исходников команда `node Tools/Foley.mjs --mastery` пересобирает только эти шесть WAV.

| Исходник в artifacts/foley | Применение | Автор и источник |
|---|---|---|
| `rpg-audio` | Инвентарь, шаги, двери, предметы | Kenney Vleugels · [RPG Audio](https://kenney.nl/assets/rpg-audio) |
| `impact-sounds` | Контакт с камнем, деревом, металлом и снаряжением | Kenney Vleugels · [Impact Sounds](https://kenney.nl/assets/impact-sounds) |
| `swishes` | Воздух и взмахи | artisticdude · [Swishes Sound Pack](https://opengameart.org/content/swishes-sound-pack) |
| `sword_-_starninjas_1, sword_clash_-_starninjas_0` | Клинок, защита и контрудар | StarNinjas · [20 Sword Sound Effects](https://opengameart.org/node/122900) |
| `bear` | Голос Мороша и слои рычания | U.S. Fish & Wildlife Service, публикация AntumDeluge · [Bear Growls](https://opengameart.org/content/bear-growls) |
| `150gameeffectsounds` | Магия, удары, лечение. Только группы s06, s07, s08 | lentikula, подборка untamedpixels · [150 Combat Sound Effects](https://opengameart.org/content/150-combat-sound-effects) |
| `fields/bell1.wav … bell4.wav` | Колокол и сигналы | PWL · [Bell Dings/Chimes](https://opengameart.org/content/bell-dingschimes) |

В [индексе исходников боевых эффектов](Assets/Audio/Licenses/Combat-Sound-Effects.txt) группы s06, s07 и s08 соответствуют Basic, Druid и Healing Spell Impacts автора lentikula. Для колокола взяты bell_ding1.wav … bell_ding4.wav.

## Окружение

Из этих исходников собраны девять зацикленных стереодорожек в Assets/Audio/Ambience. Слои выровнены по уровню и частотам, у мест склейки есть взаимное затухание длительностью 1,7 секунды. В игре берег, горн и работа Торна звучат в зависимости от расстояния в клетках карты.

| Исходник в artifacts/foley/fields | Применение | Автор и источник |
|---|---|---|
| `forest.mp3` | Лес и улицы, grove | TinyWorlds · [Forest Ambience](https://opengameart.org/content/forest-ambience) |
| `sky.wav` | Ветер на дорогах и в подземельях | Bashar3A · [Mild wind background noise](https://opengameart.org/content/mild-wind-background-noise) |
| `crickets.mp3` | Ночная долина, night | syncopika · [Cricket Sounds](https://opengameart.org/content/cricket-sounds) |
| `river.mp3` | Река, штольня и берег Лиора, river, shaft и surf (VistulaShort.mp3) | RandomMind · [Sea and River Wave Sounds](https://opengameart.org/content/sea-and-river-wave-sounds) |
| `hearth.wav` | Кузница и жаровня, hearth и furnace | PagDev · [Fireplace Sound Loop](https://opengameart.org/content/fireplace-sound-loop) |
| `dungeon.ogg` | Катакомбы и шахты, crypt и shaft | JaggedStone · [Loopable Dungeon Ambience](https://opengameart.org/content/loopable-dungeon-ambience) |
| `wind.ogg` | Верхние террасы, heights | Spring Spring, исходные слои isaiah658, syncopika и pauliuw · [Birds and Wind – Ambient, Birds, Wind and Synth](https://opengameart.org/content/birds-and-wind-ambient-birds-wind-and-synth) |

## Как воспроизвести обработку

Игра работает с готовыми файлами. Инструменты ниже нужны только для пересборки звуков. Запускать в корне исходного проекта с Node.js 22 или новее. Архивы эффектов со страниц выше распаковать в каталоги с указанными именами. Файлы окружения и колокола положить под именами из таблиц. Исходники и установленные инструменты остаются в локальной папке artifacts.

```powershell
npm.cmd install --prefix artifacts/foley --no-audit --no-fund --ignore-scripts @wasm-audio-decoders/ogg-vorbis@0.1.20 @ffmpeg-installer/win32-x64@4.1.0
node Tools/Foley.mjs
node Tools/Ambience.mjs
```

[Tools/Foley.mjs](Tools/Foley.mjs) содержит рецепты эффектов. [Tools/Ambience.mjs](Tools/Ambience.mjs) указывает отрезки записей для каждого места. Для обработки окружения и записи видео также можно указать собственный исполняемый файл FFmpeg в переменной FFMPEG. FFmpeg и Node.js не входят в игровой архив.

В игре используются [NAudio.WinMM 2.2.1](https://github.com/naudio/NAudio) и [NVorbis 0.10.5](https://github.com/NVorbis/NVorbis). Их условия MIT включены в [NAudio.txt](Assets/Audio/Licenses/NAudio.txt) и [NVorbis.txt](Assets/Audio/Licenses/NVorbis.txt).

## Интерфейс и мир

Четыре прозрачных атласа и иллюстрация звонницы для главного меню созданы с ImageGen при разработке. [Запросы и названия PNG](Tools/hud-prompts.md) описывают каждый лист. WPF собирает из них рамки, значки, кнопки и шкалы с живыми значениями. Значок окна — колокол проекта. Сеть и ключи API в игре не требуются.

Спрайты персонажей, тайлы, предметы и карты отрисовывает код VelisArt*.cs. Рендер изометрических залов использует их вместе с UI/DungeonArt.cs и UI/IsometricRenderer.cs. Старинные наборы графики и синтезированные звуки, оставленные в исходниках, описаны в [истории ресурсов](THIRD_PARTY_ASSETS.md).
