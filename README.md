# DESTROY THE MOUNTAIN

Unity 6.6 (6000.6.x) prototype for a first-person, fully destructible mountain game.

## старт и прогресс

[вид со старта и сводка](docs/previews/README.md#старт-и-сводка). для старой сцены выбери **Tools → Destroy the Mountain → Create Prototype Scene**, затем **Play Prototype**. игрок появляется перед окном станции и смотрит на гору. **E** открывает магазин прямо на старте.

**Tab → Сводка** показывает время мира, продуктивные удары, продажи, выручку и премии. на станции клавиши **1** и **2** в сводке улучшают дальность ручных инструментов и высоту прыжка. пять уровней дают до +3,75 м и +75% соответственно. за каждые новые 10% разрушения команда получает одну премию. прежние сохранения сохраняют баланс и прогресс, новые счётчики начинаются с нуля. за уже пройденные этапы премии задним числом не начисляются.

**Tools → Destroy the Mountain → Estimate solo campaign** рассчитывает маршрут до скайлифта и его трёх улучшений с настройками по умолчанию. модель использует пробные срезы склона, среднюю цену породы, пять уровней на каждом из первых пяти инструментов и автобонусы. продажи считаются мгновенными. перемещения, перекрытия ударов, паузы и поиск остатков учтены только через долю эффективной добычи. реальные часы проверяются в игре.

## пещеры

от старта пройди примерно 54 м вправо вдоль подножия, затем поверни к горе. извилистый проход ведёт к первому подземному озеру. дальше придётся пробить каменную перемычку. [превью со спойлерами](docs/previews/README.md#внутри-горы)

для старого проекта **один раз создай новую сцену** через **Tools → Destroy the Mountain → Create Prototype Scene**, затем запусти **Play Prototype**. старая сцена пересчитает породу, но в ней не будет воды и находок. для кооператива всем нужна одинаковая новая сборка.

перед запуском сохрани копию `mountain-42.dtm` и `.bak` из Application.persistentDataPath. старые удары применяются к новой горе, поэтому процент добычи может измениться. инвентарь и деньги загружаются из журнала. после автосохранения формат DTMB (11) не откроется в прежних версиях.

[озеро, водопад и смена освещения](docs/previews/README.md#озеро-и-водопад) — превью вне Unity. если сцена была создана до обновления, сохрани свои изменения и один раз выбери **Tools → Destroy the Mountain → Create Prototype Scene**, затем **Play Prototype**. от старта иди вправо и немного назад к берегу.

## macOS · Apple Silicon

[сборка на Mac, управление и LAN](MACOS.md). для Unity 6000.6.x закрой проект и выполни `bash BuildMac.command` из корня проекта. альтернативный путь в редакторе на Mac — **Tools → Destroy the Mountain → Build macOS Apple Silicon**. после проверки arm64, подписи и ZIP приложение появится в папке Builds. запуск на настоящем Mac ещё не проверен.

## сборка Windows без открытия редактора вручную

1. распакуй проект. на компьютере для сборки нужна активированная Unity 6000.6.x с поддержкой Windows x64. закрой этот проект в редакторе.
2. запусти **BuildWindows.cmd** в корне проекта. скрипт ищет Unity в стандартной папке Unity Hub. для другого расположения укажи путь к Unity.exe в переменной окружения UNITY_EXE. при старом режиме ввода скрипт переключит проект на Both и перезапустит редактор в фоновом режиме.
3. при успехе проводник выделит `Builds/DestroyTheMountain-Windows-<номер>.zip`. отправь этот архив друзьям. каждому нужно распаковать его целиком и запустить **DestroyTheMountain.exe** в папке **DestroyTheMountain**. для игры Unity не нужна.
4. на компьютере для сборки можно сразу запустить `Builds/Windows-<номер>/DestroyTheMountain.exe`. после проверки состава ZIP в этой папке появится `BUILD_OK.txt`. предыдущие сборки сохраняются отдельно.
5. при ошибке смотри `Builds/Windows-build.log`, после автоматического перезапуска — `Builds/Windows-restart.log`. файл с суффиксом `.partial` означает незавершённую упаковку. скрипт ещё требует проверки под Windows с настоящей Unity.

## как запустить

1. скачай [zip ветки prototype/ridgeline](https://github.com/vanseeeee/DESTROY-THE-MOUNTAIN/archive/refs/heads/prototype/ridgeline.zip) и распакуй. в Unity Hub добавь папку с Assets, Packages и ProjectSettings. открой в Unity 6000.6.0f1.
2. дождись импорта. если редактор предложит включить новый ввод, согласись и перезапусти его. вручную это **Edit → Project Settings → Player → Other Settings → Active Input Handling → Both**.
3. нажми **Tools → Destroy the Mountain → Play Prototype**. при первом запуске редактор создаст сцену и подготовит гору. это может занять время. в главном меню нажми Enter.
4. для отдельной игры выйди из Play Mode и нажми **Tools → Destroy the Mountain → Build Windows x64**. нужен модуль сборки под Windows. при успехе откроется папка с архивом `Builds/DestroyTheMountain-Windows-<дата-время>.zip`.

в архиве с исходниками готового exe нет. если команды не появились после импорта, открой **Window → General → Console** и проверь первую красную ошибку.

## финал

при полном разрушении горы хост ставит мир на автосохранение. после последнего удара начинается десятисекундная сцена с самосвалом. грунт в ней декоративный, прогресс остаётся на 100%. Enter или Esc пропускает сцену и открывает итоги. повторное нажатие возвращает в мир. после завершения доступно **Esc → Повторить финал**. в кооперативе каждый управляет просмотром самостоятельно.

чтобы увидеть постановку в редакторе, начни одиночную игру в Play Mode, добудь немного породы, закрой игровые меню и выбери **Tools → Destroy the Mountain → Preview finale (Play Mode)**. команда показывает текущие цифры без пропуска прогрессии или выдачи наград. [кадры на стенде](docs/previews/README.md#финал).

в формате DTMB хранятся добыча и успешные удары хоста, гостей и автобуров. у гостя нет постоянного аккаунта. при повторном занятии его места до завершения мира прежний вклад переходит в «Прошлые смены», даже если вернулся тот же человек. сюда же попадает добыча из старых сохранений без индивидуальных данных. старые версии игры не читают новый формат.

## звук

**Настройки → Звук** регулируют общую громкость, окружение и музыку. на паузе в этом окне можно послушать окружение и музыку. уровни сохраняются локально. громкость друзей регулируется отдельно в голосовом чате.

днём слышны ветер и птицы, ночью — сверчки. под сводом звук долины затихает, слышны капли и эхо ударов. у геод появляется звон. у промышленной буровой свой двигатель, который слышен и рядом с машиной напарника.

[аудиопример и меню](docs/previews/README.md#звук)

## экипировка

в **Настройки → Экипировка** выбери один из шести комплектов. каска, куртка и отделка меняются вместе. нажми «Готово» или Esc, чтобы сохранить выбор на этом ПК. в игре видны рукава, напарники видят весь комплект. [превью](docs/previews/README.md#экипировка-и-небо).

## кооператив на 2–4 игроков

установите одинаковую новую сборку. сетевой протокол v10 несовместим с предыдущими версиями. мир и прогресс сохраняются у хоста. каждый гость возвращается в собственный мир при выходе. перед открытием мира выйди из техники. хост покупает оборудование для всей команды. скайлифт доступен каждому после покупки. у буровой один водитель, за руль садятся по очереди через F. при отключении водителя место освобождается. два автобура общие. Q запускает свободный автобур с земли или в полёте. хост обрабатывает задания и сохраняет маршруты.

**Esc → Настройки → Голосовой чат** позволяет выбрать микрофон, громкость голосов и порог активации. нажатие на название устройства переключает микрофон. по умолчанию удерживай T. режим «По голосу» включает микрофон во время игры с напарниками и отправляет звук при превышении порога. передача приостанавливается в меню и при потере фокуса. [превью](docs/previews/README.md#голосовой-чат).

### игра через Radmin VPN

1. на всех ПК запусти Radmin VPN. один игрок создаёт закрытую сеть, остальные входят в неё. убедитесь, что видите друг друга онлайн. используйте одинаковую версию игры.
2. хост выбирает **Кооператив → Открыть мир · RADMIN VPN** и передаёт друзьям адрес 26.x.x.x и шестизначный код из игры. можно нажать **Начать и ждать**.
3. друзья вводят эти данные в меню **Кооператив** и нажимают **Присоединиться**. игра выбирает адаптер автоматически. пароль сети Radmin вводится только в самом Radmin.
4. если связь не устанавливается, проверьте адрес хоста, код и разрешение брандмауэра Windows для игры на адаптере Radmin (TCP 47776). используйте сеть только с друзьями. проброс портов на роутере не нужен.

[превью меню вне Unity](docs/previews/radmin.jpg)

### проверка на двух ноутбуках в домашней сети

1. подключи оба ПК к одной доверенной домашней сети. для хоста нужен входящий TCP 47776 в частной сети Windows. LAN передаёт данные, включая голос, без шифрования. не открывай порт в интернет.
2. на первом ноутбуке выбери **Кооператив → Открыть мир · LAN**. передай друзьям IPv4 и шестизначный код с экрана. можно нажать **Начать и ждать**. если показан адрес VPN или 127.0.0.1, возьми IPv4 активного адаптера Wi-Fi из ipconfig. 127.0.0.1 подходит только для теста на одном ПК.
3. на остальных ПК выбери **Кооператив**, введи адрес и код и нажми **Присоединиться**. дождись загрузки истории горы. счётчик показывает число участников и твой номер.
4. выберите разные инструменты и проройте общий тоннель с двух сторон. проверьте смену моделей, замахи и совпадение объёма добычи. гость продаёт груз на станции, хост покупает ботинки. сравните баланс, скорость и уровни после покупки.
5. удерживай **T** во время игры. используй системный микрофон по умолчанию, разреши доступ классическим приложениям в Windows. проверь направление звука в наушниках, затем отойди от напарника на 32 м. **F1–F4** локально отключают и включают голос соответствующего номера. хост пересылает голос всем остальным, затухание рассчитывает каждый клиент. пакеты идут по тому же каналу, что и игра. при задержках сети возможны паузы.
6. после покупки техники одновременно нажмите F у буровой. проверьте, что водитель один. переключите модуль и сравните срез. второй игрок взлетает через V и запускает автобур через Q. проверьте звук через стену и под сводом.
7. на гостевом ПК выбери **Esc → Кооператив → Завершить сеанс**. проверь возврат локальной горы. после нового удара хоста войди снова с тем же кодом. новый участок тоннеля должен быть видим. выход хоста завершает сеанс для всех.

**Tools → Destroy the Mountain → Test LAN pair (Play Mode)** и **Test four miners (Play Mode)** проверяют обмен на временных горах без записи на диск. перед проверкой закрой другие сеансы на этом порту. тест использует искусственный пакет голоса и не включает микрофон. [превью меню и шахтёра](docs/previews/README.md#кооператив).

### отложено — приглашения Steam для Windows

в обычной сборке запускается LAN. опциональный код Steam использует Steamworks.NET 2025.165.0 (MIT), Steam Overlay и Steam Networking Messages. для живой проверки нужны зарегистрированный App ID игры, доступ к ней на двух аккаунтах друзей и включённый оверлей. условия Steamworks и распространения нативных библиотек Valve нужно проверить перед выпуском.

1. в Unity Package Manager установи пакет через **Install package from git URL** с установленным Git.

   `https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net#ea51b029a5dbcb47a99d3c1fac930b811672ed32`

2. после импорта добавь **DTM_STEAM** в Player → Scripting Define Symbols для Windows Standalone. собери Windows x64 для обоих участников. запускай через Steam под App ID проекта. для локальной разработки Steam требует корректного контекста приложения. не добавляй steam_appid.txt в релиз.
3. хост открывает мир и выбирает **Позвать друга**. гость принимает приглашение в оверлее, затем выбирает **Принять приглашение** в меню кооператива игры. для приглашения используется Steam ID хоста и код сеанса, соединение идёт через Steam без ввода IPv4.
4. если Steam API не инициализировался, кнопка приглашения скрыта. для возврата к чистой LAN-сборке убери DTM_STEAM перед удалением пакета.

## графика на ноутбуках

в главном меню или через **Esc → Настройки → Графика** выбери режим. изменения видны сразу. **Готово** или **Esc** сохраняет выбор локально. переключатель облёта горы теперь здесь же.

| режим | масштаб рендера 3D | тени солнца | дальность травы |
| --- | --- | --- | --- |
| качество (по умолчанию) | исходный | исходные | исходная |
| баланс | до 90% | жёсткие | 120 м |
| экономия | до 75% | выключены | 65 м |

в облегчённых режимах расстояние считается до ближайшего края группы травы. при удалении камеры есть запас 10 м, чтобы трава не мигала на границе. деревья, геометрия горы, добыча, коллизии и настройки других игроков сохраняются. для сравнения выбери одну точку у станции и одинаковый ракурс в каждом режиме. при стандартном масштабе 100% режим экономии обрабатывает примерно на 44% меньше пикселей основного 3D-кадра. фактическое изменение FPS зависит от видеокарты и нагрузки на процессор.

## фоновая обработка больших срезов

в компоненте **Destructible Mountain** флаг **Background Rebuilds** включён по умолчанию. добыча и журнал обновляются сразу. игра рассчитывает поверхность и кристаллы в фоне для автобуров хоста, срезов радиусом от 8 м и срезов от 4,7 м, затронувших несколько чанков. лимит одной фоновой задачи — 32 чанка. внутри горы расчёт пропускает сплошные слои породы с учётом пещер и границ соседних чанков. до завершения расчёта остаются прежние меши и коллизии. смена происходит в одном Update. переключатель позволяет сравнить поведение в одной сцене. формат сохранений не изменился.

в Play Mode команда **Tools → Destroy the Mountain → Test overlapping cuts (Play Mode)** проверяет два пересекающихся среза на границе чанков. тест дожидается результата через обычные кадры и проверяет положение новой стенки лучом.

## проверка сохранений

автосохранение раз в минуту фиксирует журнал и инвентарь одного кадра. запись и расчёт контрольной суммы идут в фоне. F5, выход и подключение к хосту дожидаются завершения записи и сохраняют последующие изменения. резервная копия находится рядом с основным файлом и имеет суффикс `.bak`. при загрузке из неё запись отключена для защиты данных.

**Tools → Destroy the Mountain → Test save recovery (Play Mode)** проверяет продажу во время автосохранения, ручную запись, отклонение повреждённого файла и чтение резервной копии на временных данных.

## замер разрушения

в Play Mode выбери **Tools → Destroy the Mountain → Benchmark excavation (Play Mode)**. тест создаёт отдельную временную гору и выполняет 516 операций с радиусами 3,2, 6,8, 11 и 29 м. для каждой группы Console покажет число отложенных пересчётов, среднее время, 95-й процентиль и максимум, включая перенос области коллизий, ожидание расчёта и публикацию результата. для оценки нагрузки на кадр используй Unity Profiler во время игры. проверяется количество добычи и её стоимость с автопродажей. тест выполняется синхронно и может на несколько секунд задержать редактор. для проверки физики отдельно запусти **Test tunnel (Play Mode)**.

## Bootstrap and checks

1. Open the clone with Unity 6000.6.0f1. Let Package Manager finish. Enable Input System Package (New) or Both in Player settings and restart if prompted.
2. **Play Prototype** and **Build Windows x64** use the open prototype or reopen the last generated scene by GUID. With neither available they create one. **Create Prototype Scene** explicitly regenerates the scene and baked assets under Assets/Scenes with unique paths. With no active pipeline the generator creates and selects a URP asset. Windows builds include only the selected prototype and leave the build profile scene list unchanged.
3. Run **Tools > Destroy the Mountain > Test valley geometry** to check winding, triangles and the excavation footprint. Press Play in the new scene and select Играть or Продолжить (Enter) before running Play Mode tests. F9 in the Game view requests a PNG in the project's Screenshots folder.
4. For a temporary mountain with no save slot, use **Tools > Destroy the Mountain > Test mining and trade (Play Mode)**. This checks repeated hits, capacity, sale, a pickaxe upgrade and a strike on an actual crystal facet.
5. Optional in Play Mode: **Tools > Destroy the Mountain > Test tunnel (Play Mode)**. Check Console for initial collision, a clear path after excavation and elapsed time. This stress test builds a second mountain and runs 451 digs in one frame. Expect a pause.

Controls include WASD move, mouse look, Shift sprint, Space jump, left mouse button dig, Escape pause or resume. Escape closes an open inventory first.

## Title screen and pause

Regenerate once with **Tools > Destroy the Mountain > Create Prototype Scene** to wire the [title screen](docs/previews/README.md). Older scenes keep direct entry. The camera orbits the live terrain while the collision observer stays at spawn. A restored world shows Продолжить with the excavated percentage. Loading a backup displays a read-only warning. There is no destructive reset. Кооператив opens the two-player LAN menu.

Press Esc on foot or while driving to pause. Настройки adjusts volume, mouse sensitivity on foot and in the cab, gameplay FOV and title camera motion. Готово or Esc returns to the previous menu and stores preferences locally. Enter resumes play. Выйти из игры stops Play Mode in the editor and quits the standalone player.

## Trailhead scenery

Regenerate the prototype scene once to bake the layered trees, wind-driven lupines and gravel along the [trail to the station](docs/previews/README.md). The Strata shader adds weathering, sediment bands and a lower snow line without changing the saved density field. The tool bar alone works in existing station scenes. Ground and shop retain mesh collision. Decorative plants and stones are visual only and grouped by tile. Grass vertex alpha controls wind from fixed roots through flexible midpoints to tips. Use **Test valley geometry** to check the baked data. Check grass movement, soft shadows and frame time in Unity with the active URP quality settings.

## игровой интерфейс

числа под иконками соответствуют клавишам 1–6. на каждом купленном инструменте видны десять делений. первые пять заполняются голубым и открывают покупку следующей модели, ещё пять отмечены персиковым. справа сверху виден объём добычи в м³ и доля разобранной горы. при удержании G в полёте шкала заряда временно показывает время до возврата.

[посмотреть интерфейс пешком и в технике](docs/previews/README.md#игровой-интерфейс)

## фонарь и освещение

**L** включает налобный фонарь пешком и на скайлифте. он следует за прицелом и плавно гаснет на расстоянии до 28 м. в буровой эта клавиша переключает фары. после выхода из кабины фонарь возвращается в прежнее состояние. в начале сеанса он выключен. индикатор находится под плашкой добычи.

[превью долины, станции и освещения](docs/previews/README.md#свет-и-интерфейс)

## Hand tools

на станции нажми **E**. во вкладке инструментов выбери купленную модель и перейди в «Улучшения». мощность и темп ударов дают по пять уровней каждой модели. покупка следующей открывается с суммарного уровня 5, например 3 мощности и 2 темпа ударов. рюкзак общий и в этот счёт не входит. вне магазина переключайся клавишами 1–6 или колёсиком.

**Цена кристаллов** в «Улучшениях» покупается клавишей **5** или кликом по карточке. каждый уровень добавляет 20% базовой цены до +100% на пятом уровне. при продаже цена одной штуки растёт с 110 до 220 монет. бонус действует на кристаллы в рюкзаке и новую добычу, включая автопродажу. в LAN покупка хоста действует для всей команды.

**Ботинки** покупаются в «Улучшениях» кликом или клавишей **4**. каждый из пяти уровней прибавляет 10% базовой скорости ходьбы и бега. на технику, темп ударов и уровень инструмента это не влияет. в LAN покупает хост, ускоряется вся команда. обновите игру на всех ПК.

вне зоны торговли значок лавки показывает направление и расстояние даже при наведении на руду. у станции нажми **E**.

[превью мастерской](docs/previews/station-trade.jpg) · [метка при добыче](docs/previews/station-beacon.jpg) — тестовый рендер интерфейса вне Unity.


| клавиша | инструмент | цена | особенность |
| --- | --- | ---: | --- |
| 1 | кирка | 0 | удар после замаха |
| 2 | отбойник | 11 500 | частые удары |
| 3 | ручной бур | 54 000 | проходка на 7 м |
| 4 | коронка | 240 000 | углубляет срез на 2,8 м |
| 5 | плазморез | 1 100 000 | луч до 24 м |
| 6 | резонатор | 4 700 000 | импульс до 31 м |

## Mining and trade

Create a fresh prototype scene for the station, new HUD and inventory. Older scenes without a station retain unrestricted digging. Follow the path toward the mountain. The counter with crossed picks and a yellow flag is on the right, near (5, 1, -444).

| Input | Action |
| --- | --- |
| Tab | Inspect the backpack anywhere |
| E | Open or close trade within 5.5 m of the counter |
| R | Sell the entire pack in the station panel |
| 1–3 or 4–6 | Activate the numbered station card |
| Esc | Close the panel |
| F5 | Save terrain, money, cargo, upgrades and tools |

Click an illustrated card at the station or use its number key. The card briefly displays the purchased item and its total stats, then previews the next tier. Prices, sale totals and balances show the amount followed by a coin. The inventory, equipment and coin artwork live in `Assets/Resources/Station`.

Look for single glowing crystals on the slopes and freshly dug walls. Aim at any visible facet within 5 m. The green reticle shows the mineral and its sale price per unit. A strike applies the normal mining operation at the base and emits fragments at the contact point. The notification lists the amount of the targeted mineral and the total yield for this strike. Each pocket can display one marker per mineral per chunk. Only the terrain has collision. Rare shallow samples now yield iron or gold. Diamond and purple crystal still require depth.

MountainBake v5 caches terrain, surface outcrops and their targeting data. A scene with an older cache builds both at runtime until you use **Tools > Destroy the Mountain > Create Prototype Scene** to prepare a new scene. This can slow down startup in older scenes. Excavation saves and the existing inventory remain compatible. Newly exposed ore is reconstructed from the edited field and seed.

One newly emptied solid sample grants one inventory unit. At pack levels 0–2, a swing that would exceed capacity is rejected before changing the terrain. At level 3, a strike filling or exceeding capacity automatically sells the entire load including that strike at full station prices. Partial loads can still be sold at the counter. Higher overburden unlocks richer ore.

**Destructible Mountain → Campaign Balance** задаёт цены и множители по порядку слотов. старые настройки Balance заменяются новыми значениями. каждый уровень мощности прибавляет 7,6% базового радиуса и 11% силы, скорость добавляет 12% базовой частоты. начальный рюкзак на 320 единиц удваивается за 420, 2 300 и 14 800 монет. третий уровень включает автопродажу.

## промышленная добыча

[карточки станции](docs/previews/README.md#промышленная-добыча). техника работает соло и по LAN. у станции открой «Техника». покупка буровой даёт два автобура. после покупки скайлифта его карточка переключится на усилитель. три уровня для каждой установки оплачиваются отдельно. цены задаются в Mining Balance.

| установка | где улучшить | базовая → максимальная |
| --- | --- | --- |
| автобуры | техника, 3 | радиус 4,7 → 6,8 м, 16 → 40 шагов, пауза 0,85 → 0,55 с |
| ротор | модули, 1 | радиус 11 → 17 м |
| лазер | модули, 2 после 0,1% горы | радиус 13 → 19 м |
| аннигилятор | модули, 3 после 1% горы | радиус 26 → 35 м |

каждый уровень модуля в кабине прибавляет 12% к базовому темпу. для запуска автобура наведи прицел на породу и нажми **Q** пешком до 18 м или со скайлифта до 32 м. второй запуск отправит второй бур. на экране виден остаток шагов A и B. маршрут идёт по прямой до лимита, границы поля или трёх промахов подряд. F5 сохраняет обе задачи. после загрузки вернись в игру, чтобы продолжить добычу. в меню хоста и при закрытой игре автобуры не работают.

## скайлифт

в разделе «Техника» купи скайлифт за 4 200 000 после прокачки плазмореза до уровня 5 и рюкзака до III. буровая для этого не нужна. **V** пешком вызывает платформу. **WASD** перемещает её горизонтально, **Space / левый Ctrl** меняют высоту, **левый Shift** ускоряет. отпусти управление для зависания. потолок 655 м. подлети к породе на расстояние до 32 м, наведи прицел и зажми **ЛКМ**. три усиления за 7,5, 14,5 и 22,5 млн увеличивают радиус с 14 до 29 м, ускоряют движение и сокращают задержку между импульсами. **V** у земли завершает полёт. удерживай **G** две секунды для возврата к старту.

## Drill crawler

Generate a new scene once with **Tools > Destroy the Mountain > Create Prototype Scene**. The drive-through garage is to the left of the shop at (-10, 0, -440). Buy the crawler for 1,800,000 on the vehicle tab after reaching corer rank 5 and backpack III. See [garage, cutter and cabin previews](docs/previews/README.md).

| Input | Action |
| --- | --- |
| F near the chassis | Board or dismount. Leave space on either side or behind the crawler. |
| W / S and A / D | Drive and steer. Mouse movement looks around the cab. |
| Space | Brake in the cab |
| 1 / 2 / 3 in cab | Mechanical cutter / laser at 0.1% removed / annihilator at 1% |
| Hold left mouse | Drill straight ahead or aim a powered module with the camera at rock within 32 m |
| Q on foot or flying | With crawler unlocked, aim at rock within 18 m on foot or 32 m in flight to launch one of two automatic drills |
| L | Toggle forward work lights. They follow the chassis while looking around. |
| Hold H | Show driving controls after the six-second hint disappears. |
| Hold G for two seconds in the seat | Return with the crawler to the garage if stuck. |
| G on foot by the empty garage | Recall a distant crawler. Stand clear of the parking spot. |

Regenerate an older crawler scene once to install the new cockpit. The center display reads horizontal speed in km/h. The left needle tracks cutter spin and the right needle tracks backpack fill. The track levers show driver input. Holding G shows the return countdown above the windshield.

Regenerate the scene to fit the telescoping spindle. Hold left mouse in slot 1 to extend the cutter from 4.64 to 6.05 m ahead of the chassis center. The module bar shows extension. The head retracts after contact and advances again while held. Older scenes keep a fixed head until regenerated. Test crawler geometry checks tip reach and rod overlap.

The cutter feeds 11 m radius operations through the same inventory, automatic sale and excavation journal as hand tools. The capsule controller approximates the chassis. The visual nose can overlap rock. Both tracks animate in one mesh. Four ground probes tilt the visual frame. The driver simulates movement, the host arbitrates the seat and commits cuts.

Regenerate once to install the spiral cutter, moving belts, interchangeable modules and automatic drills. The selected cab module resets on load. Active drills resume with their saved direction, position, steps and miss count.

Run **Test crawler geometry** and **Test hand tools** from the project menu. In Play Mode check boarding, the garage exit, drilling against a slope, full-pack payout and dismounting in a confined space. Save, relaunch and check the parked position, then recall it from the garage.

## Local excavation saves

New prototype scenes restore the mountain automatically on Play. F5 saves excavation and trade changes together. Autosave runs every 60 seconds and when leaving Play Mode. The upper-right readout shows excavated volume and mountain completion. DTMB (11) saves crew contributions. DTMA (10) adds campaign stats, reach and jump. DTM9 stores four module levels and both automatic drill routes. DTM8 replays older strikes on the cave field. DTM7 adds shared crystal pricing. DTM1–6 load with the base price. Older builds cannot load DTM7. DTM6 adds shared boots. Saves from DTM1–5 start with level zero boots. Older builds cannot load DTM6. DTM5 stores individual ranks, vehicle purchases and lift upgrades. Loading DTM1–4 preserves previous purchases, applies former shared levels to owned tools and keeps previously unlocked crawlers. Back up saves before upgrading. Older builds cannot read DTM5. DTM4 adds the parked crawler position and heading. Players load on foot. DTM3 includes tool ownership and selection. DTM2 retains backpack, money and upgrades. DTM1 retains excavations with empty cargo. Both older formats keep all three tools unlocked and select the pickaxe. DTM1–3 saves start the crawler at the garage. Older builds cannot read DTM4. Player position is not persisted. Menu preferences are stored separately in PlayerPrefs.

Each seed shares one slot across scenes in the same project. Files live under `Application.persistentDataPath` as `mountain-42.dtm` for the default seed. The previous revision is kept as `.dtm.bak`. If loading fails, saving is disabled for that session and the game attempts to open the backup. To recover, exit Play Mode, move the damaged file aside and copy the backup to the original name. For a fresh world move both files aside while stopped.

To check the round trip, dig a tunnel, note the volume, press F5, then stop and restart Play Mode. Compare the readout and entrance. The temporary tunnel stress test is isolated from the save slot.

## Prototype design
- Density-field terrain is split into chunks; each dig changes local samples and regenerates nearby surface meshes and mesh colliders.
- Surface nets extract shared vertices from a 1008 × 612 × 1008 m field. The initial height map is sampled at 1.5 m intervals. Signed 24³ pages store local changes, including caves and overhangs.
- The LAN host validates tool ownership, reach and cooldown and broadcasts numbered mountain-local edits. Player movement is client-reported.
- Six handheld tools, a sky lift and a piloted crawler use the same local mining and save path. Two automatic drills can also mine locally. Completion time is not balanced. The initial surface is baked when the editor creates the scene. Object creation, journal replay, density edits and collider cooking run on the main thread. Large cuts can prepare geometry on a worker.

## Status
See `docs/PROGRESS.md` for implementation state and known limitations.

## Preview
[Hand tool motion and sound preview](docs/previews/tools.mp4) · [Offline geometry renders](docs/previews/README.md) show the depot, trading panel, ore, valley and fixed-camera sequence of fresh cuts. The temporary renderer approximates noise and lighting. Unity captures are pending.
