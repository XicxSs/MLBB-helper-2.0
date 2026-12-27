using MlbbHelper.Models;

namespace MlbbHelper.Services;

public static class CounterExplanationService
{
    static readonly Dictionary<string, string> HeroMechanics = new(StringComparer.OrdinalIgnoreCase)
    {
        ["akai"] = "отталкивает и разделяет противников ультимейтом",
        ["atlas"] = "собирает и удерживает несколько целей контролем",
        ["baxia"] = "снижает восстановление здоровья противников",
        ["benedetta"] = "часто перемещается рывками и может уклониться от контроля",
        ["diggie"] = "снимает контроль с союзников и даёт им защиту от него",
        ["fanny"] = "быстро меняет позицию и атакует дальнюю линию",
        ["franco"] = "может вывести цель из позиции захватом и подавлением",
        ["karrie"] = "наносит урон, который особенно эффективен против большого запаса здоровья",
        ["khufra"] = "останавливает рывки и мешает мобильным героям сближаться",
        ["martis"] = "сбивает действия контролем и может продолжать атаку под защитой от контроля",
        ["minsitthar"] = "запрещает противникам использовать рывки внутри области ультимейта",
        ["sun"] = "давит несколькими копиями и снижает физическую защиту цели",
        ["yin"] = "может изолировать выбранного противника от его команды",
        ["aurora"] = "останавливает противников заморозкой и контролирует проходы зонами умений",
        ["alice"] = "восстанавливает здоровье во время затяжного боя и быстро сближается",
        ["yu-zhong"] = "врывается в заднюю линию и восстанавливает здоровье, попадая умениями",
        ["valir"] = "замедляет и отталкивает героев, которые пытаются подойти вплотную",
        ["valentina"] = "может скопировать ключевой ультимейт противника",
        ["wanwan"] = "постоянно меняет позицию и может атаковать из неуязвимого ультимейта",
        ["ling"] = "перемещается по стенам и выбирает удобный момент для атаки",
        ["lancelot"] = "уклоняется от атак рывками и быстро добирается до хрупкой цели",
        ["joy"] = "избегает части умений перемещениями и быстро входит в бой",
        ["claude"] = "наносит массовый урон по сгруппированным противникам и быстро меняет позицию",
        ["cici"] = "держит дистанцию и наносит постоянный урон во время движения",
        ["estes"] = "поддерживает здоровье всей команды в продолжительном бою",
        ["floryn"] = "лечит союзников на карте и усиливает командные затяжные бои",
        ["rafaela"] = "ускоряет союзников и помогает команде удерживать дистанцию",
        ["edith"] = "сочетает плотную защиту с сильным ответным уроном",
        ["kaja"] = "может подавить и увести выбранную цель от её команды",
        ["gloo"] = "прилипает к цели и мешает ей свободно перемещаться",
        ["belerick"] = "наказывает противников, которые часто атакуют его и союзников",
    };

    static readonly Dictionary<string, string> PairReasons = new(StringComparer.OrdinalIgnoreCase)
    {
        ["benedetta|aurora"] = "Рывки Бенедетты помогают обходить зоны Авроры и уклоняться от её направленных умений; ей проще переждать заморозку и снова зайти в бой.",
        ["baxia|alice"] = "Баксий сокращает получаемое противниками лечение. Это ослабляет восстановление Алисы во время её ультимейта и мешает ей выигрывать затяжной бой за счёт отхила.",
        ["martis|alice"] = "Мартис может прервать сближение Алисы контролем и быстро добить её серией умений до того, как длительный отхил даст ей преимущество.",
        ["karrie|sun"] = "Кэрри эффективно пробивает цели с большим запасом здоровья, а её дальняя атака помогает держать дистанцию от Сан и его копий.",
        ["minsitthar|ling"] = "Ультимейт Минситтара запрещает рывки внутри своей области, поэтому Линг теряет главный способ перемещения и выхода из боя.",
        ["khufra|fanny"] = "Умения Хуфры останавливают рывки. Это мешает Фанни свободно перемещаться по линии тросов и делает её заход предсказуемее.",
        ["diggie|atlas"] = "Ультимейт Дигги снимает контроль с команды, поэтому Атласу сложнее удержать союзников после массового врыва.",
        ["baxia|estes"] = "Снижение лечения от Баксия ослабляет главную пользу Эстеса в затяжных командных боях.",
    };

    public static string Explain(Hero selectedHero, Hero opponent, bool opponentCountersSelectedHero)
    {
        var advantaged = opponentCountersSelectedHero ? opponent : selectedHero;
        var pressured = opponentCountersSelectedHero ? selectedHero : opponent;
        var key = $"{advantaged.Id}|{pressured.Id}";

        if (PairReasons.TryGetValue(key, out var reason))
            return reason;

        if (HeroMechanics.TryGetValue(advantaged.Id, out var mechanic))
            return $"{advantaged.Name} {mechanic}. Это даёт ему инструмент для давления на {pressured.Name}; результат зависит от дистанции, состава команд и исполнения.";

        if (advantaged.Roles.Contains("Assassin", StringComparer.OrdinalIgnoreCase)
            && pressured.Roles.Any(role => role is "Mage" or "Marksman" or "Support"))
            return $"Типичный механизм: убийца за счёт мобильности и взрывного урона может быстро добраться до уязвимой задней линии и наказать {pressured.Name} за плохую позицию.";

        if (advantaged.Roles.Contains("Tank", StringComparer.OrdinalIgnoreCase)
            && pressured.Roles.Contains("Assassin", StringComparer.OrdinalIgnoreCase))
            return $"Типичный механизм: запас прочности и контроль танка затрудняют убийце быстрый выход на цель и позволяют команде ответить на врыв {pressured.Name}.";

        if (advantaged.Roles.Contains("Marksman", StringComparer.OrdinalIgnoreCase)
            && pressured.Roles.Any(role => role is "Tank" or "Fighter"))
            return $"Типичный механизм: дальние постоянные атаки позволяют стрелку держать дистанцию и постепенно изматывать ближнего {pressured.Name}, если тот не может надёжно начать бой.";

        if (advantaged.Roles.Contains("Fighter", StringComparer.OrdinalIgnoreCase)
            && pressured.Roles.Any(role => role is "Mage" or "Marksman" or "Support"))
            return $"Типичный механизм: боец может пережить часть ответного урона, сократить дистанцию и продолжить давление на {pressured.Name} в ближнем бою.";

        if (advantaged.Roles.Contains("Fighter", StringComparer.OrdinalIgnoreCase)
            && pressured.Roles.Contains("Assassin", StringComparer.OrdinalIgnoreCase))
            return $"Типичный механизм: запас здоровья и продолжительный урон бойца помогают пережить короткий прокаст убийцы и выиграть затяжную стычку.";

        if (advantaged.Roles.Contains("Mage", StringComparer.OrdinalIgnoreCase)
            && pressured.Roles.Any(role => role is "Fighter" or "Tank"))
            return $"Типичный механизм: маг может наносить урон и накладывать контроль с дистанции, пока ближний {pressured.Name} пытается подойти.";

        if (advantaged.Roles.Contains("Tank", StringComparer.OrdinalIgnoreCase)
            && pressured.Roles.Any(role => role is "Mage" or "Marksman" or "Support"))
            return $"Типичный механизм: танк выдерживает ответный урон и может связать контролем {pressured.Name}, если доберётся до задней линии.";

        if (advantaged.Roles.Contains("Support", StringComparer.OrdinalIgnoreCase))
            return $"Типичный механизм: поддержка меняет размены лечением, защитой или контролем союзников; её перевес чаще проявляется в командном бою, а не в одиночной дуэли с {pressured.Name}.";

        return "Статистика показывает разницу доли побед, но источник не указывает механику именно этой пары. Учитывайте состав команды, сборку и текущий патч.";
    }
}
