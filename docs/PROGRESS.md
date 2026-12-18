# Development progress

## macOS · Apple Silicon

- добавлены BuildMac.command, сборка из меню редактора на Mac, проверка arm64, описание разрешений, локальная подпись и упаковка .app через ditto. настройки архитектуры и микрофона восстанавливаются после BuildPlayer.
- на macOS меню предлагает LAN, запрос микрофона при передаче голоса отделён от одиночной игры. протокол и формат мира сохранены.
- проверен синтаксис C# для редактора и игрока обеих платформ, Bash и шесть сценариев со стендовыми заменами Unity и инструментов Apple. нормальная сборка и перезапуск, Intel без arm64, некорректная подпись, отсутствие описания микрофона, отказ сборки. четыре локальных процесса .NET с разными платформенными символами получили одинаковые итоги (44 образца, 300 090 монет).
- ожидают проверки на Mac реальные сборка, подпись, Metal, ввод, голос, перезапуск мира и LAN с Windows. см. [MACOS.md](../MACOS.md).

## графика и обновление коллизий при движении

- добавлены три режима в **Настройки → Графика**. два облегчённых профиля ограничивают масштаб рендера на временной копии URP, упрощают тени и скрывают далёкие группы травы. выбор хранится в `dtm.graphics`. исходный режим остаётся по умолчанию.
- коллизии и видимость руды обновляются только по разнице старой и новой области. при шаге на один чанк по оси обход касается 18 позиций коллизий и 50 позиций руды. Test tunnel проверяет соответствие полному сканированию после диагональных движений, телепорта и отключения наблюдателя.
- на стенде .NET 8, без tiered compilation и настоящей физики Unity, 12 000 переходов на 36 м вдоль Z заняли 34,86 мс до изменения и 24,87 мс после (медиана десяти повторов после прогрева). после 516 срезов контрольная сумма мешей 2277260AEE2D3607 сохранилась.
- на заглушках проверены 4 394 положения для 1 690 пар чанков и руд, переключение профилей, видимость травы и восстановление исходных параметров. синтаксис C# 9 проверен в конфигурациях Editor и Windows. в Unity 6.6 предстоит запустить Test tunnel, проверить картинку во всех режимах, сохранение выбора после перезапуска, время CPU и GPU в сборке Windows.

## оптимизация бурения и подготовка Windows x64

- для внутренней геометрии учитываем высоту склона и уровни с пустотами в соседних чанках. работник получает копию масок вместе со снимком страниц. на стенде .NET сверили 39 984 чанка исходного мира, мира после 2 000 попыток изменения на стыках и промежуточного снимка. все 87 615 пропущенных слоёв однородны.
- добавили фоновый пересчёт автобуров хоста и срезов от 4,7 м на нескольких чанках. в Benchmark excavation появилась серия радиусом 6,8 м и счётчик отложенных операций.
- проверили перенос DTMA → DTMB и повторную загрузку, синхронизацию добычи, баланса и улучшений, поздний вход и переподключение на локальном стенде. четыре процесса через loopback завершили тест с 44 добытыми образцами и 300 090 монетами у каждого.
- сборка через меню и BuildWindows.cmd создаёт ZIP с игрой, исключает отладочные файлы и проверяет наличие основных файлов и среды выполнения до публикации. упаковщик скомпилирован под .NET Standard 2.1, проверен на искусственных наборах Mono и IL2CPP, включая неполные сборки и повторную запись. синтаксис C# 9 проверен для редактора и Windows Player.

### замеры на стенде .NET 8

медиана пяти серий после прогрева, seed 42, без tiered compilation. указано суммарное время основного потока в мс за серию. ожидание фоновой задачи исключено, Unity API заменён заглушками.

| радиус и число срезов | до, фон включён | после, фон включён | до, фон выключен | после, фон выключен |
| --- | ---: | ---: | ---: | ---: |
| 3,2 м × 270 | 88,51 | 39,38 | 89,13 | 37,04 |
| 6,8 м × 120 | 64,63 | 11,34 | 66,06 | 42,58 |
| 11 м × 90 | 20,53 | 18,60 | 103,98 | 75,69 |
| 29 м × 36 | 54,74 | 53,88 | 139,78 | 147,08 |

итог обеих версий совпал — 428 725 образцов, 2 448 972 монеты, контрольная сумма мешей 2277260AEE2D3607. на 29 м с отключённым фоном наблюдается замедление около 5%. на Windows предстоит собрать и распаковать ZIP, запустить игру, проверить сохранение после перезапуска, Test tunnel, Benchmark excavation и время кадров при бурении в Profiler с реальными MeshCollider. FPS и соединение по Radmin в этом прогоне не измеряли.

## финал · DTMB и протокол v10

- финальный удар, запрос фонового сохранения, локальная постановка с самосвалом, итоговая таблица, пропуск, возврат к игре, повтор из паузы и команда Preview finale в Play Mode.
- хост записывает фактическое изменение объёма и продуктивные удары. экипаж буровой и скайлифта получает вклад по номеру водителя. автобуры считаются отдельно. клиент ждёт подтверждения итогового объёма вместе с инвентарём. повторное использование гостевого номера переносит его старые результаты в общий остаток.
- внешние проверки .NET с заменами Unity API включали переход с DTMA, чтение DTMB, смена гостя, четыре процесса на loopback, синхронизация итогов с уменьшенным тестовым порогом, отсутствие преждевременного запуска, показ таблицы, повтор, пропуск и возврат управления. геометрия всех семи частей проверена на вырожденные треугольники.
- в Unity ещё проверить Preview finale, Test hand tools, Test four miners, реальное завершение с техники, сохранение при выходе, дневной и ночной ракурсы и игру через Radmin VPN.

## звуковое окружение

- шесть зацикленных дорожек в Resources/Audio. оригинальные звуки генерирует Tools/soundscape.py (Python, NumPy, SciPy, ffmpeg с libvorbis). в игре генератор не нужен. музыка длится 96 секунд и импортируется для потокового воспроизведения.
- общая проверка укрытия для одиночной игры и кооператива. раз в 250 мс проверяется свод, под ним ещё четыре направления. при открытии прохода плавно меняются окружение, эхо ударов и приглушение музыки. геоды используют координаты генератора. протокол v9 и сохранения без изменений.
- на внешнем стенде проверены переходы, память настроек, прослушивание на паузе и четыре процесса через loopback. все файлы декодированы, проверены длительность и пиковые уровни.
- в Unity запустить Test hand tools, проверить микс в наушниках, высоту звука двигателя в кабине и снаружи, паузу, реальное эхо и нагрузку Audio Profiler. для входа в тоннель ориентир x=54, z=-448. после пробития свода проверить возвращение звуков поверхности.

## экипировка и атмосфера · протокол v9

- шесть комплектов с портретами, локальное сохранение в PlayerPrefs, передача номера комплекта в позе. версия мира прежняя. всем участникам нужна v9.
- переработаны корпус, каска, респиратор, рюкзак и обувь. отдельные локти и колени, анимация насадок напарника. рукава и манжеты отражают выбор костюма. качание рук зависит от скорости на земле.
- пять срезов облачного слоя с учётом высоты камеры и направления света, низовая дымка, блики инструментов, обновлённые искры, пыль и вращение осколков.
- внешние проверки .NET с заменами Unity API охватили генерацию мешей, движения инструментов, меню и передачу комплектов между четырьмя участниками. glslang проверил основные проходы шести шейдеров с заменами функций URP.
- в Unity ещё проверить Test hand tools и Test four miners (Play Mode), смену комплекта во время игры, повторный запуск, положение рук при разных FOV и стоимость неба на GPU. отдельно проверить реальную игру через Radmin VPN.

## Radmin VPN

- отдельная кнопка хоста, привязка TCP к адресу активного адаптера Radmin, автоматический выбор у гостя по IPv4. обычный LAN сохранён.
- проверены правила выбора адаптера, разделение LAN и VPN, подсказка без VPN и четыре процесса через loopback на стенде .NET без Unity. превью собрано из команд меню с подстановкой фона и шрифта. остаётся проверить два ПК с Windows и Radmin VPN по инструкции в README.

## кооператив v8

- общая буровая с арбитражем места водителя, полёты, два общих автобура, синхронизация головок и лучей. хост проверяет доступность, дистанцию и частоту импульсов. движение рассчитывается на машине водителя. используйте доверенную локальную сеть.
- выбор микрофона, чувствительности, громкости, автоматической активации или T. фильтр глушит звук за породой, под сводом добавляется эхо.
- на внешнем стенде .NET с заменами Unity API проверены четыре процесса по loopback без Steam, конкуренция за место, отключение, поздний вход, добыча, лазер, аннигилятор, маршруты, общий баланс и передача тестового голоса. отдельно проверены голосовой порог, буфер и настройки. для лазера и аннигилятора использован уменьшенный тестовый объём.
- остаются запуск на реальных ноутбуках в Unity, проверка акустики, микрофонов и коллизий. Steam отложен, живых приглашений не отправляли.

## экономика, сводка и старт

- окно станции повёрнуто на север, к горе. старт в четырёх метрах от прилавка. все четыре позиции проверены по геометрии стенда и находятся в радиусе продажи. направление восстанавливается после возврата и подключения.
- пять уровней дальности и прыжка, десять премий за добычу, статистика, формат DTMA и протокол v7. уменьшена цена рюкзака, скорректированы стоимость скайлифта и периоды промышленных импульсов.
- на .NET с заменами Unity API проверены форматы 1–10, продажи, уровни, премии при пересечении нескольких порогов, возобновление бурения и четыре процесса на loopback с уменьшенным порогом. на тестовом рельефе оценка составила 189, 151 и 126 минут при 40%, 50% и 60% эффективной добычи соответственно. требуются полноценные игровые замеры, проверка камеры и коллизий в Unity 6.6.

## промышленная добыча

- добавлены четыре ветки по три уровня, карточки с иконками моделей, запуск автобуров со скайлифта, остаток шагов на HUD. DTM9 хранит две задачи и уровни. инвентарь сети изменился, версия протокола 6.
- расширен Test hand tools. на внешнем стенде .NET с заменами Unity API прошли проверки покупок, независимой остановки буров и DTM1–9. маршрут на 40 шагов с перезагрузкой на шаге 20 дал тот же журнал и инвентарь побайтно, что и непрерывная добыча. четыре локальных процесса согласовали 44 единицы породы и 90 монет.
- остаётся проверить в Unity запуск Q на высоте, коллизии и частоту кадров под нагрузкой. управление техникой в кооперативе ещё не реализовано.

## пещеры и находки

- природные полости входят в базовую плотность и не дают добычу. MountainBake v5 включает внутренние поверхности, DTM8 читает старые журналы, протокол v5 отделяет несовместимые миры.
- четыре геоды с повышенной долей кристаллов и алмазов, крупные добываемые кристаллы, три цветовых слоя на срезах. два мелких озера без плавания. статичные находки с коллизией остаются на полу долины после добычи.
- для проверки координаты X/Y/Z в метрах. озёра (54,0,-326) и (-179,0,126), скелет (-78,0,-241), бункер (178,0,-110), НЛО (-153,0,100). геоды (83,10,-212), (-139,48,-90), (138,109,42), (-41,244,64).
- вне Unity на .NET с заменами API проверены счётчик объёма, восстановление поля, изоляция фонового снимка, чтение DTM7/8, меши и обмен четырёх процессов по loopback. в Unity ещё нужны Test valley geometry, Test tunnel (Play Mode), проверка попаданий по крупным кристаллам с клиента, замеры FPS и проверка баланса добычи.

## долина и освещение

- добавлены мелкое озеро, водопад из трёх потоков, пена и рябь, цветы, деревья и дальние декоративные хребты. обновлены ветер в траве, слои породы и эффекты ударов по минералам.
- смена дня и ночи занимает 30 минут. настройка на объекте Sun в Valley Clock → Cycle Minutes. фаза зависит от UTC на каждом компьютере, поэтому при расхождении системных часов освещение у игроков может отличаться.
- внешний стенд с заменами Unity API проверил геометрию долины и границы игровой зоны. вода занимает 5760 треугольников. проверены синтаксис C# для редактора и Windows и 20 программ HLSL с подстановками библиотек движка. остаётся проверить импорт в Unity 6.6, материалы в URP, коллизии берега и время кадра при бурении.

## кооператив v4

- до трёх гостей у одного хоста. отдельные таймеры ударов и очереди, общий журнал и экономика, выбор инструмента и анимация по номеру игрока, поздний вход и повторное подключение.
- голос с удержанием T, позиционный источник у головы, затухание от 2 до 32 м, отключение F1–F4. моно PCM 16 кГц, 8 бит, кадр 20 мс. голосовая активация, выбор устройства, окклюзия и реверберация остаются в плане.
- Steam Overlay и транспорт Steam Networking Messages под флагом DTM_STEAM. сетевой адаптер скомпилирован с исходниками Steamworks.NET 2025.165.0. для проверки через сервис нужен App ID и аккаунты друзей.
- тесты .NET с заменами Unity API на одном ПК. прошли тесты с хостом и тремя TCP-клиентами, отклонением пятого, продажей, общими улучшениями, разными инструментами и повторным входом. отдельный запуск четырёх процессов завершился у всех с 44 удалёнными отсчётами и 90 монетами. каждый получил три тестовых голосовых пакета. проверены чтение аудиобуфера и тишина при нехватке данных.
- не проверены настоящий звук, расположение моделей в Unity, два физических ноутбука, реальные приглашения и передача через Steam. инструкция в README.


## стабильность, бурение и сборка Windows

- крупные срезы внутри одного чанка тоже рассчитываются в фоне. при обработке строки поля плотности пропускаются точки вне сферы и повторные отметки соседей. для изменяемых коллизий оставлены очистка, сварка вершин и быстрый поиск пересечений без дополнительной подготовки под статическую симуляцию.
- стенд .NET 8 с заменами Unity API. по 10 прогонов до и после изменения по 396 операций. совпали 413720 удалённых отсчётов, стоимость 2364834 и хеш геометрии 8462E08BA9126FF1. в четырёх фоновых прогонах после прогрева медиана суммарного времени основного потока для 36 срезов радиусом 29 м снизилась с 60,36 до 41,75 мс. ожидание фоновой задачи исключено. стенд не измеряет PhysX, рендер и FPS.
- проверены асинхронная запись, F5 и выход во время записи, восстановление из резервной копии, защита от перезаписи, 500000 команд, тесты техники и локальная TCP-сессия с переподключением.
- добавлен BuildWindows.cmd. на заменах API проверены ветки включения ввода, отказа сборки, неполного и полного комплекта файлов. нужны реальная сборка под Unity 6.6, запуск на Windows и профилирование в игре.

## цена кристаллов

- пять уровней по +20% к базовой цене. стоимость задаёт MiningBalance.crystalTradeCosts. прицел, инвентарь и обе продажи используют MiningState.SalePrice.
- на стенде .NET проверены смешанный груз, автопродажа, сохранение DTM7, миграция DTM1–6 и передача цены в LAN v3 при покупке и повторном входе. проверка в Unity остаётся открытой.

## ботинки и навигация

- пять уровней ботинок с ценами в MiningBalance.bootsCosts. сохранение DTM6 читает DTM1–5.
- метка станции с дистанцией при добыче, в кабине и полёте. подпись обновляется при изменении округлённой дистанции.
- LAN v2 передаёт уровень ботинок. отправка берёт данные из буфера без промежуточного массива. оба игрока должны обновиться.
- вне Unity проверены покупки, миграция, синхронизация по локальному TCP и повторный вход. в Unity ещё нужны проверка на двух ПК и замеры времени кадра при бурении.

## LAN на двоих

- [x] TCP-подключение к хосту по локальному IPv4 и коду. неверный код не закрывает мир. повторный вход получает новый снимок журнала DTM5.
- [x] модель шахтёра, движения, наклон головы, смена инструмента и анимация удара. хост проверяет дальность, доступность инструмента и задержку. клиенты применяют операции по порядку и сравнивают добытый объём при обновлении инвентаря.
- [x] общий рюкзак и продажа. покупки у хоста. изоляция сохранения гостя. режим техники пока одиночный.
- [x] внешний стенд .NET с заменами Unity API. тест двух отдельных процессов через loopback дал 32 единицы и 82 монеты у обоих. отдельно проверены отказ при неверном коде, ограничение дальности и темпа, совпадение авторов ударов, повторный вход после новой раскопки и возврат гостевой горы. проверки одиночной игры и меню прошли на стенде.
- [ ] запустить Test LAN pair и Test hand tools в редакторе, проверить две Windows-сборки на разных ПК, долгий сеанс и большой журнал. проверить видимость и анимацию напарника в URP.
- [ ] синхронизация транспорта, отдельные рюкзаки, снимки чанков для ускорения входа, восстановление при расхождении, Steam, четыре игрока и голос.

## фоновое перестроение

- [x] одна фоновая задача на гору, до 32 буферов поверхности. неизменяемые высоты общие. страницы плотности копируются при повторной записи во время фонового чтения.
- [x] повторные изменения объединяются. если затронуты чанки выполняющегося расчёта, вся устаревшая группа отбрасывается. после двух повторных запусков очередь завершается синхронно. при сбое фонового расчёта включается синхронный режим.
- [x] добавлен Test overlapping cuts (Play Mode) для проверки столкновений после двух срезов.
- [ ] проверить команду в Unity 6000.6 и измерить пики публикации мешей и обновления MeshCollider. начальная генерация и восстановление журнала остаются синхронными.

На внешнем стенде .NET 8 с заменами Unity API сравнили 396 операций в пяти режимах. Синхронный режим, немедленное ожидание, обработка готовых результатов после каждого удара и серии по 3 и 15 ударов дали одинаковые контрольные суммы геометрии, 413 720 удалённых точек и 2 364 834 монеты с учётом груза. Отдельная проверка пересечения треугольников лучом после двух срезов дала расстояние 21,85 м.

Медиана четырёх повторов после прогрева с отключённой ступенчатой компиляцией. Замер учитывает постановку в очередь и применение результата на вызывающем потоке. Ожидание фонового потока исключено. Стенд не измеряет FPS, физику Unity и время до появления результата на экране.

| серия | синхронно, мс | основной поток при фоновом расчёте, мс |
| --- | ---: | ---: |
| 90 срезов по 11 м | 96,09 | 16,72 |
| 36 срезов по 29 м | 128,93 | 54,69 |

## оптимизация разрушения

- [x] чтение плотности и следов раскопок одной строкой с границами соседних чанков. пропуск полос без поверхности. вычисление вершин отделено от загрузки в Mesh.
- [x] одна обработка породы при автопродаже. ограниченный рюкзак сохраняет предварительную проверку. повторные изменения одного чанка отмечаются по его индексу.
- [x] при движении наблюдателя проверяются только старая и новая области. при включении и отключении наблюдения сохраняется полная синхронизация.
- [x] добавлена команда Benchmark excavation (Play Mode) на отдельной горе.
- [ ] измерить в Unity стоимость MeshCollider, загрузки мешей и пиковых кадров. публикация мешей остаётся синхронной.

Сравнение с b0bc53a на внешнем стенде .NET 8 с заменами Unity API и приближённым шумом, seed 42. Медиана четырёх повторов после разогрева, ступенчатая компиляция отключена. Измерены серии с автопродажей на исходной карте высот без начальной загрузки поверхности. Стенд не выполняет физическую обработку мешей Unity или рендеринг.

| радиус | операций | до, мс за серию | после, мс за серию |
| --- | ---: | ---: | ---: |
| 3,2 м | 270 | 220 | 92 |
| 11 м | 90 | 217 | 108 |
| 29 м | 36 | 224 | 140 |

В обеих версиях удалено 413 720 точек. Контрольная сумма вершин, нормалей, индексов и альфа-канала совпала. Отдельно проверены 150 перемещений по полной горе, восстановление 34 операций и совпадение 300 000 значений плотности. В отдельном прогоне кода редакторского теста на стенде отмечен пик 44,9 мс на радиусе 11 м. Причина пика требует профилирования.

## игровой интерфейс

- [x] единое оформление плашек и подсказок, деления прокачки, прицел, шкала возврата скайлифта.
- [x] внешний стенд .NET записал команды GUI для долины, тоннеля, буровой и скайлифта. проверены границы элементов в кадре 1120×630.
- [ ] проверить читаемость в Unity и стоимость отрисовки вместе с профилированием обновления чанков.
- [x] первый прототип кооператива по LAN, см. выше.

## свет и оформление станции

- [x] мягче тени облаков, более тёплая порода, светлее тени на зелени и меньше дымки на склонах.
- [x] направленный свет на L в шейдерах горы и долины. стенд .NET проверил переключение, блокировку в меню, отключение в кабине и восстановление после выхода.
- [x] прозрачные иконки, шкалы вокруг моделей, линии рельефа на подложке, новая палитра главного меню и станции.
- [ ] в Unity проверить импорт иллюстраций, выполнить Test mining and trade (Play Mode), сравнить фонарь в тоннеле и на открытом склоне. замерить FPS на целевой видеокарте.

## прогрессия и добыча с воздуха

- [x] шесть инструментов, отдельные уровни 0–10, покупка следующего с уровня 5, новые цены и карточки станции.
- [x] покупка буровой и скайлифта, высота до 655 м, три усиления платформы, возврат на базу, сохранения DTM5.
- [x] внешний стенд .NET с заменами Unity API проверил покупки, миграцию DTM1–4, запись DTM5, автопродажу, буровую, подъём, возврат и срез вершины с повторным нажатием во время перезарядки. для seed 42 с приближённым шумом оценка стоимости горы 132 758 529 монет, сумма всех покупок 85 965 540.
- [ ] в Unity 6000.6 запустить Test hand tools и Test mining and trade. проверить посадку на склоне, дальность коллизий у вершины, время кадра при радиусе 29 м и темп игры с чистого сохранения. записать время до каждого инструмента и обеих машин.

## Stage 1 — started
- [x] Repository initialized; Unity 6.6 / URP package manifest added.
- [x] Code for a first-person movement prototype.
- [x] Density-based, chunked destructible mountain with smooth surface extraction (surface nets).
- [x] Runtime mesh and collider regeneration, local dig operations.
- [x] Unity Editor menu command for generating a test scene.
- [ ] Unity Editor compilation and Play Mode verification (must run locally).
- [ ] Review the pickaxe, animation, lighting and impact effects in Play Mode.
- [x] Background chunk preparation for large mining operations.
- [ ] Profile Unity mesh uploads and collider cooking.
- [x] Local excavation save/load in newly generated scenes.
- [x] Two-player LAN prototype and host saves.

## Known limitations
- Main-thread mesh upload and collider rebuilding; expect noticeable spikes at scale.
- No distance LOD. Persistence covers excavations and local trading progress.
- LAN only, one trusted guest, no transport encryption or movement validation.
- Uses the new Input System. See README for first-run URP setup.
- Keep mountain transform unrotated at unit scale for this first test.
- Terrain's top and sides are meshed, but floor is represented by a flat section of the valley collision mesh. Trees and grass are visual only.
- Full project has not been compiled or run in Unity by ChatGPT.

## Stage 1 — earlier small prototype (superseded)
- [x] Three overlapping peaks, rounded foothills, slope tint and rock strata in world space.
- [x] Shared bounded density grid with a gradient halo. Default 83 × 63 × 83 floats (~1.66 MiB). Keep dimensions, spacing and seed fixed at runtime.
- [x] Skip uniform cells and reuse tetrahedron scratch arrays. Neighbor chunks refresh normals when edits reach the gradient stencil.
- [x] Added Play Mode tunnel check. Pending execution in Unity, along with shader import and visual review.
- [x] Temporary .NET 8 harness with substitute vector, noise and mesh APIs verified empty outer edges, eight rebuilds at a chunk corner and a continuous tunnel after 28 digs. No Unity timing or physics conclusions.

### Multiplayer direction
The host should validate reach and tool cooldown, assign a sequence number and broadcast accepted DigCommands in order. A joining client needs grid settings, seed, generator version, a snapshot of changed sample values and commands after the snapshot sequence. Compare chunk checksums and repair mismatches from host samples because floating point and noise may differ across platforms. The mesh and collider remain local derivatives. The initial LAN version replays the full journal and detects volume differences. Chunk-level repair is pending.

## Stage 1 — valley and pickaxe feedback
- [x] Editor tool creates a URP profile if needed, a rolling valley floor, trail, clustered fir meshes, wind-driven grass and a sky with moving clouds. Regenerate the scene to apply.
- [x] Broader linear density band on steep cliffs, quieter rock bands, gravel under the mountain. Plants stay outside the default footprint.
- [x] Pickaxe wind-up, contact-only camera impulse (Impact Motion = 0 disables it), debris, dust and three original synthesized mono impacts. Checked WAV duration, format and peak levels.
- [x] Off-engine geometry checks with substitute noise passed on the updated mesh. Checked triangle area, upward ground winding, plant clearance, chunk-corner rebuilds and a through tunnel. [Preview renders](previews/README.md) use approximate shading.
- [ ] Run both editor checks, reopen the saved scene, verify vegetation sub-assets, audio, shader variants and F9 capture in Unity 6000.6.0f1. Profile dig spikes in a Windows player before increasing mountain resolution.

## Stage 1 — alpine scale

- [x] Asymmetric ridges, branching spurs, weathered rock, fractures, altitude and slope tinting, snow and a resized valley. See [offline renders](previews/README.md).
- [x] Switched from marching tetrahedra to surface nets. One shared cell vertex, faces owned by lattice edges, sub-millimetre offsets rounded consistently at chunk seams. Split ambiguous checkerboard faces around solid corners.
- [x] Initial rock comes from 673² height samples (~1.73 MiB). Each modified 24³ page adds 13.5 KiB of payload. Mesh, collider and object memory are additional. A sample turned from solid to air counts once toward estimated excavation volume, displayed after hitting rock.
- [x] Temporary .NET 8 test with substitute engine APIs and noise measured ~863 m × 852 m footprint, 527 m high, ~90.15 million m³, 1,237 active chunks and 1,572,506 initial rock triangles. One internal strike at a chunk corner and 451 axial digs left 52 modified pages and 1,582,590 triangles. Three test rays each had two intersections before and zero after. A separate triangle-edge audit found no unpaired edges or edges shared by more than two triangles above the floor on either mesh. This does not measure Unity performance, collision cooking or all possible edit configurations.
- [ ] Verify actual dimensions, material import, physics, frame times and memory in Unity. Recreate the scene before testing. The original uncached path remains available as a fallback.
- [ ] Balance equipment in playtests. Clearing 90.15 million m³ in 2–3 hours would require an average of ~8,350–12,520 m³/s including time spent outside mining. Hand tools alone cannot achieve this. The late game will need high-throughput automation and bulk edits, plus tools for reaching isolated remnants. No playtime claim yet.

## Stage 1 — startup, fresh cuts and local saves

- [x] Editor prepares a binary MountainBake asset. Runtime uses shared immutable heights and meshes. The first edit to a surface creates a runtime mesh. Incompatible or missing caches fall back to generating the mountain from the seed.
- [x] A single player activates collision within a 3 × 3 × 3 chunk window. Removing the observer restores all colliders for tests. Future vehicles, long-range tools and multiple players will need additional collision coverage.
- [x] Vertex alpha tracks exposed rock. The first shader pass replaced turf and snow with fresh stone and decorative veins. Three [fixed-camera previews](previews/README.md) show 0, 1 and 12 prescribed strikes.
- [x] Local dig journal with manual save, timed autosave, previous-file backup, SHA-256 integrity check and read-only recovery. Reload applies edits in order and rebuilds the union of affected chunks. Current limits are 500,000 commands, radius up to 64 m and one slot per seed. Replay and disk I/O remain synchronous.
- [x] Temporary .NET 8 harness using substitute engine APIs and noise. In-memory bake reuse required zero new mesh builds for 1,237 surfaces. A 151-position traversal reached 16 active colliders at peak. The original baked meshes stayed unchanged. Twelve strikes restored 378 m³ from 284 bytes. A longer test restored 439 effective commands from 8,824 bytes and matched all vertices, triangle indices and cut masks. Wrong seed, truncated data, a corrupt byte and read-only recovery were checked. These checks do not exercise Unity asset serialization, PhysX or the actual renderer.
- [ ] Run the updated tunnel test in Unity after closing and reopening a new scene. Verify the Console reports a cache hit, test automatic restoration and time Windows startup, movement across chunk boundaries, excavation and long save replay.

## Local mining and trading prototype

- [x] Deterministic pockets of soil, stone, coal, iron, gold, diamonds and crystals. Fresh cut faces use the mineral at a remaining solid corner of each surface cell. Exact yields depend on the whole excavation volume.
- [x] Mining preflights capacity against positive-to-empty sample transitions. The unrestricted ApplyDig path remains for terrain tests and legacy scenes. The new player uses Mine. Replaying a journal never pays out historical strikes.
- [x] Baked trading depot, nearby interaction, pack panel, sale and three upgrade tracks. The balance fields on the mountain are editable in the Inspector. Regenerate the scene once for the new references.
- [x] DTM2 stores financial and mining state in one checksummed file. Transactions increment the inventory revision so saves after a purchase work with no additional digs. DTM1 loads with a clean ledger.
- [x] Off-engine .NET checks with substitute Unity types exercised all seven minerals, blocked over-capacity edits, repeated strikes and sales, unaffordable purchases, upgrade caps, remote trade rejection, hotkeys, old journals and read-only backup recovery. The test pack of 172 units sold for 544. Buying a head left 304 coins and level 1 after reload.
- [ ] Verify the new trade smoke test, Unity UI input, depot collision, shader rendering, serialization and actual first-upgrade timing in the editor. Network replication, multiple tools and a balanced full playthrough remain open.

## Illustrated station and ore geometry

- [x] Nine equipment illustrations, seven resource icons, a station badge and coin. The updated panel shows prices, capacity, purchase feedback and the next available tier. See [offline previews](previews/README.md).
- [x] Added deterministic, faceted coal, iron, gold, diamond and crystal clusters. A single reusable visual mesh per affected chunk keeps decorations out of the collision and reward paths. The mining and save formats are unchanged.
- [x] A temporary .NET 8 harness with substitute Unity APIs exercised the panel hotkeys, sale, upgrade cap, save and recovery paths. After 263 scripted digs it found 14 ore batches with 58,905 triangles. Restoring those digs reproduced the same vertex positions, colors, UVs and indices. Excavating a complete chunk removed its batch. Roslyn parsed all 20 C# files as C# 9 with UNITY_EDITOR enabled.
- [ ] Run both updated Play Mode checks in Unity 6.6. Inspect atlas import, Cyrillic text, pointer interaction, shader compilation, highlights and clipping at sharp cuts. Measure mesh memory and dig cost in longer sessions.

## Single crystals and coin prices

- [x] Replaced ore clusters and wall tinting with a single faceted marker per mineral pocket within each chunk. The crystal shader adds emission along edges and tips. No extra light sources or colliders are created.
- [x] Surface samples in the top 1.8 m have a 1/512 chance of iron or gold, with gold accounting for 1/8 of these outcrops. Coal can emerge on steep faces. MountainBake v3 stores initial ore meshes. Earlier caches trigger runtime generation. The save format is unchanged.
- [x] Prices, balances and transaction messages use a transparent gold coin. The inventory stacks large rows. See [offline previews](previews/README.md).
- [x] In a temporary .NET harness using substitute engine APIs and noise, seed 42 produced 1,773 surface markers. After 263 scripted digs the full field had 763 ore batches and 33,480 ore triangles. A 150-position route activated at most 29 batches simultaneously. Reload reproduced positions, colors, UVs and indices. Checks also covered neutral wall colors, mining one visible iron and one gold outcrop, clearing a chunk, immutable baked data, trade, upgrade limits, old saves and backup recovery. The C# 9 syntax check covered all 20 files.
- [ ] Run the expanded tunnel and mining checks in Unity 6.6. Check actual shader output, near-wall camera interaction, cache serialization, menu scaling and frame times on Windows.

## Direct crystal targeting and strike feedback

- [x] Picking uses the same prism geometry as rendering and limits the ray to the nearest solid hit. The cut is centered near the source sample. Particle contact stays on the visible facet. Character movement still uses the rock collider. MountainBake v4 caches targets and preserves the existing excavation journal format.
- [x] The target card reads the current unit price from the station balance. The strike notification prioritizes the selected ore. Added per-particle tint and a short synthesized chime for metals and gems. See [before and after views](previews/README.md).
- [x] Temporary .NET tests with substitute Unity APIs checked 31,914 rays near triangle corners against the generated surface meshes. Iron, gold and crystal hits matched after restoring 263 excavations. Simulated blockers, reach, a translated mountain, removed targets and payouts passed. The two test strikes yielded 1 gold out of 11 total units and 5 crystals out of 6. Trading, upgrade limits, capacity, journal migration and backup tests still passed.
- [ ] Run **Test mining and trade (Play Mode)** after regenerating a prototype scene. Verify real PhysX occlusion, frame timing, actual sound mix, shader import, particle vertex colors and target serialization after reopening the scene.

## Three handheld tools

- [x] Generated first-person meshes with work gloves, sleeves and upgrade-dependent pick trim. Jackhammer piston, twin-flight auger, idle motion, tool changes and strike poses run locally. A custom pickaxe prefab still overrides the generated pickaxe.
- [x] Wheel cycling and direct slots, HUD indicator, shared inventory and upgrades, distinct dig profiles, five synthesized sounds, expanding dust, shrinking debris and hot flecks. All tools are unlocked for testing. Purchase progression and persisting the selected slot remain open.
- [x] The temporary .NET stand-in checked triangle area and counted 2,356 triangles on the pickaxe, 3,840 on the breaker and 4,864 on the auger including moving parts. It checked cancellation, wraparound, direct selection, timing, actual gold and crystal payouts with the two new tools, trade and journal restoration. A 600-frame simulation at 60 steps per second triggered 35, 60 and 86 contacts respectively. This is a timing simulation, not an FPS result.
- [x] Added [motion and sound preview](previews/tools.mp4) and four offline tool renders. Verified the video contains 210 frames and an audio track.
- [ ] Execute Test hand tools and both Play Mode tests in Unity 6.6. Verify near clipping, hand poses at different aspect ratios, motor loops, particle shaders, controller input and frame times on Windows.

## Station progression and HUD

- [x] New worlds start with a pick. The station sells the breaker and auger in order. The selected tool and ownership persist in DTM3. Both old formats retain all tools. Supersedes the previous all-unlocked prototype.
- [x] Centered numbered icons, locked slots, upper-right excavation volume and percent. Updated [offline previews](previews/README.md).
- [x] Expanded Test hand tools with purchase, selection, migration and save checks. The temporary .NET harness ran the purchase check with a temporary path and exercised remote purchase rejection, insufficient funds, repeat purchases, invalid save selection, mining, trade and backup restoration. C# 9 syntax checked across 24 files.
- [ ] Verify input, station UI and save reload in Unity 6.6. Measure time to each purchase in playtests before finalizing prices.

## Automatic sales and early economy

- [x] Pack level 3 ships the full batch at the station rate on reaching or crossing capacity. The HUD groups recent sales under the balance. Existing pack levels activate the feature without changing the save format.
- [x] Increased auger radius to 1.28 times base. Adjusted second and third upgrade costs for new scenes. Existing scenes retain their customized balance.
- [x] Test hand tools now checks eligibility, full and overflowing batches, revision tracking and duplicate sale prevention. A temporary .NET harness ran the inventory checks alongside trade, save migration, backup recovery and targeting checks.
- [x] Seed 42 comparison with substitute noise and Unity APIs. The harness called Mine at 320 positions from (-100, 1.6, -423) at 2 m intervals along +Z, retrying blocked strikes after selling. Purchase order was pack, head, speed, breaker, pack twice, auger, speed, head twice, speed. Shopping was simulated on each unload until fully upgraded. With automatic sales enabled in both runs, previous prices and radius reached the last upgrade on hit 132. Revised defaults reached the breaker on hit 38, auto sales on 100, auger on 163 and the final upgrade on 232. Across all 320 hits, 11,032 units yielded six automatic sales and 118,367 coins of total value including unsold cargo. This route excludes walking, aiming and travel time.
- [ ] Verify HUD and progression in Unity. The early economy test does not establish a 2–3 hour completion time. Industrial equipment and long-session save limits still need work.

## Piloted drill crawler

- [x] Generated a drive-through garage, tracked chassis, cab and rotating cutter. A fresh prototype scene wires the controller and camera. Access requires the auger and backpack level 3. Added vehicle prompts, driving controls, floor and clearance tests for exits, two recall paths, engine loop, impact sound and chips.
- [x] Crawler cuts use the existing Mine operation, terrain journal and automatic shipment. DTM4 appends parked position and yaw. DTM1–3 remain readable. Added Test crawler geometry and extended Test hand tools with pose and migration checks.
- [x] Temporary .NET tests with substitute Unity APIs counted 1,392 garage, 5,088 chassis and 792 rotor triangles. Checked entry before and after unlocking, simulated blocked and clear exits, reset and recall. Scripted inputs and synthetic collision contacts produced 3,582 units, 2 automatic shipments and 16,656 total value including remaining cargo. Tested non-finite parking data rejection, legacy reads, backup fallback, tool selection and trade. C# 9 syntax validation covered 27 files.
- [ ] Verify actual Unity 6.6 scene serialization, PhysX queries, track clearance, pitch limits, controls, sound, and cutting frame times on Windows. The stand-in does not simulate real vehicle dynamics. The current model uses a capsule and fixed treads.

## Crawler cockpit and tunnel lighting

- [x] Built a tilted instrument cluster, two animated control levers, padded seat and grab handles. Baked ten reusable speedometer digits. Needles follow rotor speed and cargo fill. Updated the geometry test to include the new parts.
- [x] Work lights follow the chassis in the terrain and valley shaders. L toggles the lights. The H hint and G return indicator sit above the console. The light approximation is local to one driver and does not cast shadows.
- [x] Temporary .NET tests with substitute Unity APIs checked 9 m/s displayed as 32 km/h, opposing lever angles, full rotor speed, half cargo, light toggle and shutdown, both recall paths and mining payouts. Offline previews cover parking, controls and a tunnel cut. Checked C# 9 syntax in 28 files.
- [ ] Regenerate and reopen the prototype in Unity 6.6. Verify URP shader compilation, serialized digit references, speed against a wall, lighting in a tunnel and gauge readability on Windows.

## Industrial equipment and valley detail

- [x] Added differential track animation, acceleration, braking and a four-probe visual suspension. The chassis still uses CharacterController.
- [x] Added laser and annihilator modules, charge display, two short autonomous tunnel jobs, shared mining transactions, automatic sales and impact effects. Jobs and module choice last for the session.
- [x] Replaced the block teeth with twin tapered helical flights, bevels, brass inlays, a pilot tip and a dedicated reflective material. Automatic drills share this mesh.
- [x] Added rock relief, cloud shading, meadow foliage and seed heads, hand tool fittings, layered dust sprites and debris. Preserved the terrain field and DTM4 format.
- [x] Temporary .NET harness with substitute APIs generated the 5,184-triangle cutter and valley meshes. Mock contacts exercised track motion, boarding, driving, module cuts and simultaneous drill payouts. C# 9 syntax checked across 30 files. See [offline previews](previews/README.md).
- [ ] In Unity 6.6 regenerate the scene, run Test hand tools, Test crawler geometry and Test valley geometry. Verify shader compilation, rotating bevels, clearance from the cab, slopes, collider refresh, save replay and frame time with two drills and the annihilator active.

## Telescoping drill feed

- [x] Added the rotating spindle, extension gauge and automatic return on release, successful exit and garage reset. Three contact sweeps follow the tilted frame. Work lights now follow the same axis.
- [x] Extended the editor geometry check to compare the tip and stroke against mesh bounds. Generated two offline views. Checked C# syntax across 30 files. A temporary .NET harness with simulated contacts found no hit at 6.10 m and registered hits at 6.04 m with correct payouts and retraction on exit.
- [ ] Verify in Unity with Test crawler geometry and Play Mode. Check oblique cliffs, the floor on steep descents and transitions between powered modules. The sweeps approximate the spinning profile. They do not prevent visual clipping when driving into rock.

## Crawler bodywork

- [x] Rebuilt the baked chassis with rounded fenders, vents, a visor, mirrors, lamp housings and rear counterweight. Preserved the seat, track mounts, collider and drill travel. Mirrors and lens details are decorative.
- [x] The offline harness produced 11,756 chassis triangles with finite data and no degenerate faces. A 9 by 7 sample of central viewing rays cleared the chassis alone. The attached cutter remains visible at the bottom of the window. Added three [offline previews](previews/README.md). C# syntax checked across 30 files.
- [ ] Regenerate the scene in Unity, run Test crawler geometry and inspect shadows, slope clearance and frame cost in Play Mode.

## Industrial rock fracture

- [x] Added a rotating spray of shards and sparks followed by a world-space dust and gravel wake after 135 ms. The two powered modules use distinct tints and spread. Near-camera powder fades by view depth. The existing three 96-particle pools and two audio sources are reused.
- [x] Added an original synthesized mono fracture layer and included it in Test hand tools. Recorded [offline previews](previews/README.md) with approximate physics, lighting and audio.
- [x] Temporary .NET tests ran the emission and queue logic with substitute APIs across three tiers and four surface normals. Verified burst counts, delay, one-shot delivery, four pending wakes and expiry. Checked C# 9 syntax in 30 files.
- [ ] In Unity run Test hand tools, then drill while driving and with both autonomous drills active. Check near-camera visibility, sound levels, particle saturation and frame cost. Particles use gravity and initial floor deflection without mesh collisions.

## Alpine trail and exposed strata

- [x] Added four branching broadleaf trees, detailed boughs on three nearby firs, a wind-weighted lupine patch and gravel along the trail. Kept the distant vegetation generator and tree placement seed. Moved one tree to reveal the parked crawler from spawn.
- [x] Added cliff runoff and sediment bands, cooler meadow shadows, foothill haze and more snow coverage. Kept the mining field, collider positions and DTM4 save format.
- [x] Temporary .NET harness with substitute APIs generated 232 vegetation batches and 660,180 triangles, up from 231 and 634,929. Checked winding on the ground, nonzero triangle area and clearance from the excavation. Compared all 320,000 ground triangles with the previous offline mesh and verified two unique triangles per cell. C# 9 syntax checked across 30 files. See [offline views](previews/README.md).
- [ ] Regenerate in Unity, run Test valley geometry, inspect the Strata shader at different distances and profile wind animation and frame cost on Windows.

## Trailhead menu and pause

- [x] Added the opening camera orbit, solo entry, saved percentage, read-only warning, disabled co-op label and an exit action. The existing world loads once. Its player observer stays in place. No network service is connected.
- [x] Esc pauses simulation and audio outside the inventory. Restore each controller's prior state on resume, including when driving. Store volume, shared mouse sensitivity, gameplay FOV and orbit preference in PlayerPrefs.
- [x] Temporary .NET harness with substitute APIs tested first play, preferences, inventory Esc, pause in the cab, existing slot and read-only backup using simulated journal reads. Re-ran crawler and mining harness checks. Recorded layout for [offline previews](previews/README.md). Checked C# 9 syntax in 31 files.
- [ ] Regenerate in Unity and check cursor capture, slider dragging, full orbit, play and quit, settings after restart and save replay in a Windows build.

## First launch and Windows build commands

- [x] Added Play Prototype and Build Windows x64 under Tools → Destroy the Mountain. Reuse the open scene, reopen the last generated scene by GUID or generate it on first use. Check input backend, scene wiring and URP. Save the cutter material explicitly. Stop if scene creation or saving fails.
- [x] Build only the saved prototype into a fresh timestamped folder. Reveal the executable only after a successful Unity build report and file check.
- [x] Tested nine launcher branches with a temporary .NET harness and substituted editor APIs. Rechecked menu transitions, 16 literal resource paths and C# 9 syntax for 32 editor and 23 player files. The harness simulates builds.
- [ ] Verify a clean ZIP import, URP setup, actual player compilation and launch in Unity 6000.6.0f1 with Windows support. No Unity Editor or Windows player was available in the cloud environment.

## Unity 6000.6.7f1 Safe Mode fix

- [x] Reproduced the reported CS0229 errors in IsoSurfaceBuilder, RockField and DestructibleMountain by adding a UnityEngine.Resolution stand-in to the temporary compile harness. Renamed the grid constant to CellsPerChunkAxis in all five affected files, including MountainBake. The grid remains 24 cells per axis. The same harness compiled and passed nine driving and mining checks after the change.
- [ ] Confirm the next import in the Unity editor on Windows.

## Unity 6.6 Input System compatibility

- [x] Updated Input System from 1.17.0 to 1.20.2 for the four CS0619 errors in Unity 6000.6.0f1. Verified the official package checksum and inspected the Unity 6000.4+ branches in PlayerInputEditor, both search providers and InputActionImporter. They use GetEntityId and CreateAssetWithTextContent.
- [ ] Confirm package resolution and compilation in Unity. Existing ZIP users need the updated Packages/manifest.json.
