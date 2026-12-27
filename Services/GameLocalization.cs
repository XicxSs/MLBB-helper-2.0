namespace MlbbHelper.Services;

public static class GameLocalization
{
    static readonly Dictionary<string, string> Roles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Assassin"] = "Убийца",
        ["Fighter"] = "Боец",
        ["Mage"] = "Маг",
        ["Marksman"] = "Стрелок",
        ["Support"] = "Поддержка",
        ["Tank"] = "Танк",
    };

    static readonly Dictionary<string, string> Lanes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Exp"] = "Линия опыта",
        ["Gold"] = "Линия золота",
        ["Jungle"] = "Лес",
        ["Mid"] = "Центр",
        ["Roam"] = "Роум",
    };

    static readonly Dictionary<string, string> Emblems = new(StringComparer.OrdinalIgnoreCase)
    {
        ["All"] = "Универсальная эмблема",
        ["Assassin"] = "Эмблема убийцы",
        ["Fighter"] = "Эмблема бойца",
        ["Mage"] = "Эмблема мага",
        ["Marksman"] = "Эмблема стрелка",
        ["Support"] = "Эмблема поддержки",
        ["Tank"] = "Эмблема танка",
    };

    static readonly Dictionary<string, string> Spells = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Aegis"] = "Щит",
        ["Arrival"] = "Прибытие",
        ["Execute"] = "Казнь",
        ["Flameshot"] = "Огненный выстрел",
        ["Flicker"] = "Вспышка",
        ["Inspire"] = "Натиск",
        ["Petrify"] = "Окаменение",
        ["Purify"] = "Очищение",
        ["Retribution"] = "Возмездие",
        ["Revitalize"] = "Восстановление",
        ["Sprint"] = "Спринт",
        ["Vengeance"] = "Отмщение",
    };

    static readonly Dictionary<string, string> Talents = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Agility"] = "Ловкость",
        ["Bargain Hunter"] = "Выгодная покупка",
        ["Brave Smite"] = "Храбрый удар",
        ["Fatal"] = "Фатальность",
        ["Firmness"] = "Твёрдость",
        ["Concussive Blast"] = "Сотрясающий взрыв",
        ["Focusing Mark"] = "Метка концентрации",
        ["Festival of Blood"] = "Кровавый пир",
        ["Impure Rage"] = "Нечистая ярость",
        ["Inspire"] = "Воодушевление",
        ["Quantum Charge"] = "Квантовый заряд",
        ["Seasoned Hunter"] = "Опытный охотник",
        ["Temporal Reign"] = "Власть времени",
        ["Thrill"] = "Азарт",
        ["Wilderness Blessing"] = "Благословение дикой природы",
        ["Weapon Master"] = "Мастер оружия",
        ["War Cry"] = "Боевой клич",
        ["Killing Spree"] = "Серия убийств",
        ["Lethal Ignition"] = "Смертоносное воспламенение",
        ["Master Assassin"] = "Мастер убийства",
        ["Pull Yourself Together"] = "Соберись",
        ["Rupture"] = "Разлом",
        ["Swift"] = "Стремительность",
        ["Tenacity"] = "Стойкость",
        ["Vitality"] = "Живучесть",
        ["Weakness Finder"] = "Искатель слабостей",
        ["Weapons Master"] = "Мастер оружия",
    };

    static readonly Dictionary<string, string> HeroNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["aamon"] = "Эймон", ["akai"] = "Акай", ["aldous"] = "Олдос", ["alice"] = "Алиса",
        ["alpha"] = "Альфа", ["alucard"] = "Алукард", ["angela"] = "Ангела", ["argus"] = "Аргус",
        ["arlott"] = "Арлотт", ["atlas"] = "Атлас", ["aulus"] = "Аулус", ["aurora"] = "Аврора",
        ["badang"] = "Баданг", ["balmond"] = "Бальмонд", ["bane"] = "Бэйн", ["barats"] = "Бартс",
        ["baxia"] = "Баксий", ["beatrix"] = "Беатрис", ["belerick"] = "Белерик", ["benedetta"] = "Бенедетта",
        ["brody"] = "Броуди", ["bruno"] = "Бруно", ["carmilla"] = "Кармилла", ["cecilion"] = "Сесилион",
        ["chang-e"] = "Чан'Э", ["chip"] = "Чип", ["chou"] = "Чу", ["cici"] = "Чичи", ["claude"] = "Клауд",
        ["clint"] = "Клинт", ["cyclops"] = "Циклоп", ["diggie"] = "Дигги", ["dori"] = "Дори", ["dyrroth"] = "Дариус",
        ["edith"] = "Эдит", ["esmeralda"] = "Эсмеральда", ["estes"] = "Эстес", ["eudora"] = "Эйдора",
        ["fanny"] = "Фанни", ["faramis"] = "Фарамис", ["floryn"] = "Флорин", ["franco"] = "Франко",
        ["fredrinn"] = "Фредрин", ["freya"] = "Фрея", ["gatotkaca"] = "Гатоткача", ["gloo"] = "Глу",
        ["gord"] = "Горд", ["granger"] = "Грейнджер", ["grock"] = "Грок", ["guinevere"] = "Гвиневра",
        ["gusion"] = "Госсен", ["hanabi"] = "Ханаби", ["hanzo"] = "Ханзо", ["harith"] = "Харит",
        ["harley"] = "Харли", ["hayabusa"] = "Хаябуса", ["helcurt"] = "Хелкарт", ["hilda"] = "Хильда",
        ["hirara"] = "Хирара", ["hylos"] = "Хилос", ["irithel"] = "Иритель", ["ixia"] = "Иксия",
        ["jawhead"] = "Кусака", ["johnson"] = "Джонсон", ["joy"] = "Джой", ["julian"] = "Джулиан",
        ["kadita"] = "Кадита", ["kagura"] = "Кагура", ["kaja"] = "Кайя", ["kalea"] = "Калеа",
        ["karina"] = "Карина", ["karrie"] = "Кэрри", ["khaleed"] = "Халид", ["khufra"] = "Хуфра",
        ["kimmy"] = "Кимми", ["lancelot"] = "Ланселот", ["lapu-lapu"] = "Лапу-Лапу", ["layla"] = "Лейла",
        ["leomord"] = "Леоморд", ["lesley"] = "Лесли", ["ling"] = "Линг", ["lolita"] = "Лолита",
        ["lukas"] = "Лукас", ["lunox"] = "Люнокс", ["luo-yi"] = "Ло Йи", ["lylia"] = "Лилия",
        ["marcel"] = "Марсель", ["martis"] = "Мартис", ["masha"] = "Маша", ["mathilda"] = "Матильда",
        ["melissa"] = "Мелисса", ["minotaur"] = "Минотавр", ["minsitthar"] = "Минситтар", ["miya"] = "Мия",
        ["moskov"] = "Москов", ["nana"] = "Нана", ["natalia"] = "Наталья", ["natan"] = "Натан",
        ["nolan"] = "Нолан", ["novaria"] = "Новария", ["obsidia"] = "Обсидия", ["odette"] = "Одетта",
        ["paquito"] = "Пакито", ["pharsa"] = "Фаша", ["phoveus"] = "Фовиус", ["popol-and-kupa"] = "Пополь и Купа",
        ["rafaela"] = "Рафаэль", ["roger"] = "Роджер", ["ruby"] = "Руби", ["saber"] = "Сабер",
        ["selena"] = "Селена", ["silvanna"] = "Сильвана", ["sora"] = "Сора", ["sun"] = "Сан",
        ["suyou"] = "Су Е", ["terizla"] = "Тэризла", ["thamuz"] = "Тамуз", ["tigreal"] = "Тигрил",
        ["uranus"] = "Уранус", ["vale"] = "Вэйл", ["valentina"] = "Валентина", ["valir"] = "Валир",
        ["vexana"] = "Вексана", ["wanwan"] = "Ванван", ["x-borg"] = "Икс Борг", ["xavier"] = "Ксавьер",
        ["yi-sun-shin"] = "Ли Сун-Син", ["yin"] = "Инь", ["yu-zhong"] = "Чонг", ["yve"] = "Ив",
        ["zetian"] = "Цзэтянь", ["zhask"] = "Заск", ["zhuxin"] = "Чжусинь", ["zilong"] = "Зилонг",
    };

    static readonly Dictionary<string, string> ItemNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Antique Cuirass"] = "Древняя кираса", ["Arcane Boots"] = "Сапоги заклинателя",
        ["Ares Belt"] = "Пояс Ареса", ["Athena's Shield"] = "Щит Афины", ["Azure Blade"] = "Лазурный клинок",
        ["Berserker's Fury"] = "Ярость берсерка", ["Black Ice Shield"] = "Щит из чёрного льда",
        ["Blade Armor"] = "Шипованная броня", ["Blade of Despair"] = "Клинок отчаяния",
        ["Blade of the Heptaseas"] = "Клинок семи морей", ["Blood Wings"] = "Кровавые крылья",
        ["Bloodlust Axe"] = "Кровавый топор", ["Book of Sages"] = "Книга мудрости", ["Boots"] = "Ботинки",
        ["Brute Force Breastplate"] = "Кираса грубой силы", ["Bud of Hope"] = "Росток надежды",
        ["Calamity Reaper"] = "Жнец бедствия", ["Chastise Pauldron"] = "Наплечники наказания",
        ["Clock of Destiny"] = "Часы судьбы", ["Concentrated Energy"] = "Концентрированная энергия",
        ["Corrosion Scythe"] = "Коса коррозии", ["Cursed Helmet"] = "Проклятый шлем", ["Dagger"] = "Кинжал",
        ["Demon Hunter Sword"] = "Меч охотника на демонов", ["Demon Shoes"] = "Обувь демона",
        ["Divine Glaive"] = "Божественный меч", ["Dominance Ice"] = "Господство льда",
        ["Dreadnaught Armor"] = "Броня неустрашимости", ["Elegant Gem"] = "Элегантный самоцвет",
        ["Enchanted Talisman"] = "Зачарованный талисман", ["Endless Battle"] = "Бесконечная битва",
        ["Exotic Veil"] = "Иноземная маска",
        ["Feather of Heaven"] = "Райское перо",
        ["Fleeting Time"] = "Мимолётное время", ["Flower of Hope"] = "Цветок надежды",
        ["Fury Hammer"] = "Молот гнева", ["Genius Wand"] = "Палочка гения", ["Glowing Wand"] = "Пылающий жезл",
        ["Golden Staff"] = "Золотой посох",
        ["Guardian Helmet"] = "Защитный шлем", ["Haas' Claws"] = "Когти Хааса",
        ["Healing Necklace"] = "Исцеляющее ожерелье", ["Hero's Ring"] = "Кольцо героя",
        ["Holy Crystal"] = "Священный кристалл", ["Hunter Strike"] = "Удар охотника",
        ["Ice Queen Wand"] = "Жезл снежной королевы", ["Immortality"] = "Бессмертие",
        ["Iron Hunting Bow"] = "Железный охотничий лук",
        ["Lantern of Hope"] = "Фонарь надежды", ["Leather Jerkin"] = "Кожаная броня",
        ["Legion Sword"] = "Меч легионера", ["Lightning Truncheon"] = "Жезл молний",
        ["Magic Blade"] = "Магический клинок", ["Magic Necklace"] = "Магическое ожерелье",
        ["Magic Potion"] = "Магическое зелье", ["Magic Resist Cloak"] = "Плащ сопротивления магии",
        ["Magic Shoes"] = "Магические сапоги", ["Magic Wand"] = "Волшебная палочка",
        ["Malefic Roar"] = "Злобный рык",
        ["Molten Essence"] = "Расплавленная субстанция", ["Mystery Codex"] = "Магическая книга",
        ["Mystic Container"] = "Загадочный сосуд", ["Necklace of Durance"] = "Ожерелье стойкости",
        ["Ogre Tomahawk"] = "Топор великана", ["Oracle"] = "Оракул", ["Power Crystal"] = "Кристалл силы",
        ["Power Potion"] = "Зелье силы", ["Queen's Wings"] = "Крылья королевы",
        ["Radiant Armor"] = "Сияющая броня", ["Rapid Boots"] = "Сапоги-скороходы",
        ["Regular Spear"] = "Обычное копьё", ["Rock Potion"] = "Зелье стойкости",
        ["Rose Gold Meteor"] = "Золотой метеор",
        ["Scarlet Phantom"] = "Алый фантом", ["Sea Halberd"] = "Трезубец",
        ["Shadow Twinblades"] = "Теневые клинки", ["Shimmering Lantern"] = "Мерцающий фонарь",
        ["Silence Robe"] = "Роба тишины", ["Sky Piercer"] = "Пронзающий небеса",
        ["Steel Legplates"] = "Стальные ножные латы",
        ["Swift Boots"] = "Сапоги стремительности",
        ["Thunder Belt"] = "Штормовой пояс", ["Tome of Evil"] = "Книга зла", ["Tough Boots"] = "Прочные сапоги",
        ["Twilight Armor"] = "Сумеречная броня", ["Valkyrie's Shield"] = "Щит валькирии",
        ["Vampire Mallet"] = "Булава вампира", ["Vitality Crystal"] = "Кристалл здоровья",
        ["War Axe"] = "Топор войны", ["Warrior Boots"] = "Сапоги воина", ["Wind of Nature"] = "Ветер природы",
        ["Windtalker"] = "Говорящий с ветром", ["Winter Crown"] = "Зимняя корона",
        ["Wishing Lantern"] = "Фонарь желаний"
    };

    public static string RoleName(string role) => Roles.TryGetValue(role, out var value) ? value : role;
    public static string LaneName(string lane) => Lanes.TryGetValue(lane, out var value) ? value : lane;
    public static string EmblemName(string name) => Emblems.TryGetValue(name, out var value) ? value : name;
    public static string SpellName(string name) => Spells.TryGetValue(name, out var value) ? value : name;
    public static string TalentName(string name) => Talents.TryGetValue(name, out var value) ? value : name;
    public static string HeroName(string id, string englishName) =>
        HeroNames.TryGetValue(id, out var value) ? value : englishName;

    public static string ItemName(string englishName) =>
        ItemNames.TryGetValue(englishName.Trim(), out var value) ? value : englishName;

    public static string RankName(string rank) => rank.ToLowerInvariant() switch
    {
        "all" => "все ранги",
        "epic" => "Эпик",
        "legend" => "Легенда",
        "mythic" => "Мифический",
        "honor" => "Мифическая честь",
        "glory" => "Мифическая слава",
        _ => rank
    };
}
