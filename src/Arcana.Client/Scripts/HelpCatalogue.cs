using Arcana.Core;
using System.Globalization;

namespace Arcana.Client;

internal enum HelpTopic { Start, Controls, Spells, Elements, Modes, Equipment, Relics, Wizards }
internal sealed record HelpSection(HelpTopic Id, string Title, string Summary);
internal sealed record HelpArticle(HelpTopic Topic, string Id, string Title, string Body);

/// <summary>Una sola fuente de contenido para el índice, la búsqueda y la ayuda en partida.</summary>
internal static class HelpCatalogue
{
    internal const string SurvivalBasics = "Tienes dos vidas. Reapareces tras la primera muerte. En cooperativo, la partida continúa mientras quede un jugador humano con vidas.";
    internal const string SurvivalMapTips = "Los portales del mismo color están conectados. Los enemigos te buscan por todo el mapa y aparecen a 16 m o más de ti. Vigila los anillos azules de los enemigos que aceleran y los avisos de colosos.";

    internal static readonly HelpSection[] Sections =
    [
        new(HelpTopic.Start, "Primeros pasos", "Aprende a moverte, atacar y protegerte."),
        new(HelpTopic.Controls, "Controles", "Qué hace cada botón en tu dispositivo."),
        new(HelpTopic.Spells, "Crear hechizos", "Combina elementos y prueba el resultado."),
        new(HelpTopic.Elements, "Elementos y defensas", "Ventajas, estados y protecciones."),
        new(HelpTopic.Modes, "Modos de juego", "Objetivos, supervivencia y prácticas."),
        new(HelpTopic.Equipment, "Equipo y mejoras", "Atributos, anillos y efectos especiales."),
        new(HelpTopic.Relics, "Reliquias", "Qué recoges y cuánto duran sus efectos."),
        new(HelpTopic.Wizards, "Tipos de mago", "Elige afinidad y conoce su debilidad.")
    ];

    internal static HelpArticle[] Build(bool mobile)
    {
        var articles = new List<HelpArticle>();
        void Add(HelpTopic topic, string id, string title, string body) => articles.Add(new(topic, id, title, body));
        Add(HelpTopic.Start, "first-spell", "1. Muévete y lanza tu primer hechizo",
            mobile ? "Arrastra el joystick izquierdo para moverte. Pulsa Fuego hasta tres veces y mantén el joystick derecho hacia un objetivo para lanzar. Suéltalo para parar."
                : "Camina con clic izquierdo o las flechas. Pulsa F tres veces para preparar Fuego y mantén clic derecho hacia un objetivo para lanzar. Suelta para parar.");
        Add(HelpTopic.Start, "protect", "2. Cúrate y protégete",
            mobile ? "Selecciona Vida y pulsa «Sobre mí» para curarte. Con Escudo y «Sobre mí» creas una protección personal. Vacía la mezcla anterior antes de preparar otra."
                : "Pulsa W y el botón central para curarte. Pulsa E y el botón central para crear un escudo personal. Retroceso vacía la mezcla anterior.");
        Add(HelpTopic.Start, "next-step", "3. Practica antes de entrar en combate",
            "El tutorial te guía con objetivos cortos. En Prácticas puedes probar daño, curación y barreras. Después, entra en Versus IA o PvP y consulta el objetivo de la partida antes de empezar.");

        Add(HelpTopic.Controls, "move", "Moverse y apuntar", mobile
            ? "Joystick izquierdo: arrastra para moverte; soltar detiene al mago.\nJoystick derecho: apunta y lanza mientras mantienes el dedo.\nToca una zona libre de la mitad correspondiente para fijar el origen. Si hay espacio, será el punto que pulses. Cerca del borde se ajusta hacia dentro: todo el círculo conserva 48 píxeles de margen para permitir el recorrido completo. El origen se mantiene durante el gesto. Funciona en todos los modos y respeta la configuración para zurdos."
            : "Clic izquierdo: camina hacia el cursor.\nFlechas: movimiento directo.\nRueda: acerca o aleja la cámara.");
        Add(HelpTopic.Controls, "cast", "Seleccionar elementos y lanzar", mobile
            ? "Pulsa los ocho botones de elementos para preparar hasta tres cargas. Puedes repetir un elemento.\nMantén el joystick derecho para lanzar; al soltar, interrumpes el hechizo o disparas la roca cargada.\n«Sobre mí»: curación, escudo o secado.\n«En área»: pulso alrededor del mago."
            : "Q: Agua · W: Vida · E: Escudo · R: Frío\nA: Rayo · S: Arcano · D: Tierra · F: Fuego\nMantener clic derecho: lanzar o cargar una roca.\nSoltar clic derecho: interrumpir o disparar la roca cargada.\nBotón central: lanzar sobre ti.\nMayús + clic derecho: lanzar en área.\nMayús + clic izquierdo: golpe de bastón.\nRetroceso: vaciar los elementos.");
        Add(HelpTopic.Controls, "spell-interruptions", "Por qué se corta un hechizo",
            "El aturdimiento eléctrico no es una congelación: el afijo de un enemigo con Rayo puede detenerte durante 0,1–0,2 segundos tras un segundo de impactos continuos. Ese instante corta el canal completo y el hechizo no se reanuda solo. El aviso «HECHIZO INTERRUMPIDO» conserva la causa durante cuatro segundos, aunque el bloqueo ya haya terminado.\n" +
            "Si lanzas una descarga directa de Rayo estando Mojado, te provocas una autodescarga y el canal se cancela aunque no estés aturdido ni congelado. El aviso lo distingue como «Autodescarga: estás mojado». Espera a secarte o lanza Fuego Sobre mí para secarte antes de preparar Rayo. Un haz de Arcano con Rayo utiliza otro tipo de lanzamiento.\n" +
            "La congelación también interrumpe. Recibir daño normal o la ralentización por agua no cortan los otros canales. Lanzar Sobre mí, En área o una habilidad que detiene el ataque sustituye el hechizo anterior. Si el servidor pasa más de 0,6 segundos sin recibir tu señal de control, lo detiene y muestra «Sin señal de control».\n" +
            (mobile ? "Después de un corte, suelta el joystick derecho, vuelve a preparar la mezcla y lánzala de nuevo. Soltar el joystick termina el canal de forma voluntaria."
                : "Después de un corte, suelta el clic derecho, vuelve a preparar la mezcla y lánzala de nuevo. Soltar el clic termina el canal de forma voluntaria."));
        if (mobile) Add(HelpTopic.Controls, "automatic-spells", "Hechizos automáticos",
            "En Menú, activa «Hechizos automáticos» para usar la cuadrícula. Arriba están Defensa y Ataque. Debajo, Sobre mí y En área. Desactívalo para recuperar la selección manual. Las recomendaciones de Ataque y Defensa se actualizan como máximo una vez cada medio segundo para facilitar la selección.\nDefensa prepara Escudo + Tierra + Vida sin protección activa, o tres cargas de Vida para curarte con escudo. Si tienes al menos el 65 % de vida y un aliado visible está a un máximo de 10 m con menos del 60 %, prepara Vida y muestra «Curar aliado»: apunta hacia él con el joystick. Tu protección tiene prioridad cuando estás herido. Ataque valora el daño útil total contra los enemigos que puede alcanzar cada mezcla: chorros, descargas y explosiones frente a grupos; Arcano para concentrar daño o aprovechar penetración y eco. Usa el joystick para lanzar hacia delante, Sobre mí para aplicarte la mezcla o En área para lanzar a tu alrededor.\nUna carga de Fuego aplica quemadura. El selector valora su duración y potencia y aprovecha otras cargas mientras el enemigo sigue ardiendo. En el editor puedes mover y redimensionar Defensa, Ataque, Sobre mí y En área de forma independiente.");
        Add(HelpTopic.Controls, "specials", "Especiales, marcador y menú", mobile
            ? "Los cuatro botones especiales activan tus magias equipadas: celeridad, traslación, meteoro o reanimación.\n«Tabla» abre la clasificación. «Ayuda» abre esta guía. «Menú» abre la pausa. Atrás cierra primero la pantalla que tienes abierta."
            : "1, 2, 3 y 4: activar las magias especiales equipadas.\nTAB: clasificación.\nF1: esta guía.\nESC: cerrar la pantalla actual o abrir el menú de partida.");
        Add(HelpTopic.Controls, "custom-controls", "Cambiar joystick y botones",
            "Entra en Mi perfil → Configurar joystick y botones. Ajusta el tamaño general y el comportamiento. En «Mover y redimensionar cada elemento», selecciona un control y arrástralo para moverlo; usa su esquina o la barra para cambiar solo su tamaño. Incluye los ocho elementos, ambos joysticks, los botones automáticos y cada icono de equipo. «Listo» aplica la edición; «Guardar» la conserva en este dispositivo.");

        Add(HelpTopic.Spells, "mix", "Cómo funciona una mezcla",
            "Selecciona hasta tres elementos, incluidos repetidos. Después elige cómo lanzar: Frontal hacia el objetivo, Sobre mí para aplicarlo a tu mago o En área a tu alrededor. El mismo grupo de elementos puede producir efectos distintos según el lanzamiento.");
        Add(HelpTopic.Spells, "opposites", "Por qué desaparece un elemento",
            "Los opuestos se anulan al seleccionarlos: Fuego y Frío, Vida y Arcano, Agua y Rayo, Tierra y Rayo. Dos Escudos también se anulan. Puedes repetir los demás elementos hasta llenar las tres cargas.");
        Add(HelpTopic.Spells, "recipes", "Mezclas para empezar",
            "Fuego + Fuego + Fuego: chorro de fuego.\nVida + Vida, Sobre mí: curación.\nEscudo, Sobre mí: escudo personal.\nAgua + Frío: hielo.\nAgua + Fuego: vapor.\nTierra + Tierra + Fuego: roca incendiaria.\nAgua y después Frío: moja al objetivo antes de congelarlo.");
        Add(HelpTopic.Spells, "allies", "Fuego amigo y barreras",
            "Las magias pueden afectar también a tus aliados. El escudo básico deja pasar tus propios hechizos; las barreras imbuidas también pueden bloquearlos. Todas las barreras bloquean el movimiento. Arcano avanza recto y puede reflejarse en escudos. Solo en Supervivencia, los haces arcanos y sus mezclas se cruzan sin desviarse y atraviesan a tus aliados y sus escudos personales, también con Eco arcano. Los enemigos, sus escudos y las paredes siguen bloqueándolos. Vida sigue alcanzando a los aliados para curarlos.");

        string[] roles = ["Moja al objetivo; no quita salud al romper una protección.", "Cura; usarla sobre un aliado conserva su escudo.",
            "Crea protecciones personales, barreras o guardas según la mezcla y el lanzamiento.", "Enfría; sobre un objetivo mojado permite congelarlo.",
            "Descarga electricidad; evita usarlo mientras estás mojado.", "Forma haces de energía que avanzan en línea recta.",
            "Crea proyectiles de roca; mantén el lanzamiento para cargarlos y suelta para disparar.", "Quema y sirve para secarte al aplicarlo sobre ti."];
        foreach (var element in Enum.GetValues<Element>())
            Add(HelpTopic.Elements, "element-" + element, Ui.ElementName(element),
                roles[(int)element] + "\n\nSupera a " + Ui.ElementName(ElementInteractions.StrongAgainst(element)) +
                ". Es vulnerable a " + Ui.ElementName(ElementInteractions.Weakness(element)) + ".");
        Add(HelpTopic.Elements, "protection", "Cómo se calcula una protección elemental",
            "Contra una protección: +50 % al superar su elemento, −50 % si te contrarresta y −82 % contra el mismo elemento. Cada componente de una mezcla se compara con la defensa por separado. La afinidad y la debilidad del mago se aplican además. Agua y Vida desgastan protecciones con sus ventajas, pero esa presión no daña la salud al romperlas.");

        foreach (var mode in new[] { GameMode.Defense, GameMode.Duel, GameMode.Arena, GameMode.Warfare })
            Add(HelpTopic.Modes, "mode-" + mode, Ui.ModeName(mode),
                MatchRules.Objective(mode, 15, 75) + "\n\n" + MatchRules.Details(mode));
        Add(HelpTopic.Modes, "practice", "Prácticas", MatchRules.Objective(GameMode.Warfare, 15, 75, ArenaMapId.Practice) +
            "\n\n" + MatchRules.Details(GameMode.Warfare, ArenaMapId.Practice));
        foreach (var (map, name) in new[] { (ArenaMapId.Citadel, "Ciudadela de los Pasillos"),
            (ArenaMapId.Frontline, "Frente de batalla"), (ArenaMapId.Relics, "Santuario de las Reliquias"),
            (ArenaMapId.Ascension, "Coliseo de la Ascensión") })
            Add(HelpTopic.Modes, "map-" + map, name, MatchRules.Objective(GameMode.Warfare, 15, 75, map) +
                "\n\n" + MatchRules.Details(GameMode.Warfare, map));
        Add(HelpTopic.Modes, "survival-guide", "Guía de Supervivencia",
            SurvivalBasics + "\n" + SurvivalMapTips +
            "\nAbre Partida para consultar el botín y los enemigos descubiertos. En Equipo, abre Opciones para configurar el equipo automático. En Poderes puedes comprar auras y habilidades. Estadísticas incluye tu daño y los premios.");
        Add(HelpTopic.Modes, "survival-save", "Guardar una Supervivencia local",
            "La partida local se autoguarda cada 20 segundos y al cambiar de aplicación. En el menú puedes usar «Guardar partida» o «Guardar y salir». «Continuar» recupera el último punto guardado en este dispositivo.");
        Add(HelpTopic.Modes, "online-menu", "Abrir menús durante una partida",
            "En Supervivencia con un solo humano, los menús pausan la simulación. Con otros humanos la partida continúa: tu mago se protege mientras consultas el inventario. Cierra la pantalla para recuperar los controles.");

        Add(HelpTopic.Equipment, "equip", "Equipar, comparar y mejorar",
            "Abre Inventario, elige una ranura y selecciona un objeto. Compara sus atributos antes de equiparlo. «Suma» reúne lo que aporta tu equipo y «Aplicado» muestra el valor final usado en la partida. Las bonificaciones requieren llevar la pieza equipada.");
        Add(HelpTopic.Equipment, "survival-prices", "Costes en Supervivencia",
            $"Comprar una pieza aleatoria cuesta {DefenseRules.SupplyCost} de oro de partida. Las auras empiezan en {DefenseRules.AuraCost(0)} y las habilidades en {DefenseRules.PassiveCost(0)}. El precio crece cada vez más al avanzar: los primeros niveles permiten combinar poderes y los últimos exigen concentrar el oro en tus prioridades.\n" +
            "La primera mejora de una pieza cuesta " + string.Join(", ", Enum.GetValues<ItemTier>().Select(tier =>
                EquipmentCatalogue.TierName(tier) + $": {DefenseRules.SurvivalUpgradeCost(tier, 0)}")) +
            $". Por ejemplo, una pieza mítica cuesta {DefenseRules.SurvivalUpgradeCost(ItemTier.Mythic, 5)} para pasar de nivel 5 a 6 y {DefenseRules.SurvivalUpgradeCost(ItemTier.Mythic, 9)} para llegar al 10. Esta tarifa usa el oro temporal de la partida. Las mejoras de anillos con oro de cuenta mantienen su tarifa permanente.");
        Add(HelpTopic.Equipment, "defense-shield", "Defensa y capacidad de escudo",
            EquipmentCatalogue.StatExample(EquipmentStat.Defense) + "\n\n" + EquipmentCatalogue.StatExample(EquipmentStat.ShieldCapacity) +
            "\nLa defensa reduce el daño recibido; no añade puntos al escudo. Absorción del escudo es el daño que este ha detenido.");
        Add(HelpTopic.Equipment, "sell", "Favoritos y venta automática",
            "Pulsa la estrella para marcar un favorito. En Inventario, abre Opciones y Venta automática para elegir la calidad mínima por ranura. Solo afecta al botín nuevo. Los objetos equipados y favoritos están protegidos frente a la venta. En Supervivencia, una pieza que hayas llevado equipada se conserva al sustituirla. La configuración predeterminada elige equipo según tu elemento y prioridades; puedes equipar manualmente. Los míticos nunca se venden automáticamente.");
        Add(HelpTopic.Equipment, "rings", "Los dos anillos",
            "Anillo de oro: en nivel 0 da una moneda extra cada 11 monedas base; cada mejora reduce el intervalo y en nivel 10 da una por moneda.\n\n" +
            "Anillo mágico: funciona automáticamente mientras lo llevas equipado. Cada activación renueva tu escudo y aplica el efecto del anillo: curar, proteger aliados, dañar, mojar o empujar. No necesitas pulsar ningún botón.\n" +
            "En nivel 0 se activa cada 16 segundos; cada mejora reduce la espera en 0,8 segundos, hasta 8 segundos en nivel 10. Si el escudo se rompe, espera a la siguiente activación para reponerse. Conserva los escudos activos con mayor capacidad máxima.\n" +
            "Vida cura de golpe al activarse y, además, regenera tu vida mientras su escudo siga activo y tenga puntos. Son dos curaciones distintas. Los valores medios reparten lo recibido entre las activaciones; no añaden otro efecto.\n" +
            "En nivel 6 se duplica el escudo base y mejora la habilidad. Rayo alcanza a dos enemigos distintos, con el mismo daño por enemigo; Fuego duplica el impacto, sin duplicar el daño por segundo de la quemadura. La ficha explica el cambio concreto de cada anillo.\n\n" +
            "Ambos admiten diez mejoras y no cuentan para las bonificaciones de conjunto. Las cifras de la ficha tienen en cuenta tu equipo; las defensas del enemigo pueden reducir el daño.");
        Add(HelpTopic.Equipment, "affixes", "Cómo se activan los efectos especiales",
            "Diamante y Mítico añaden un efecto especial, excepto el anillo mágico. Cada tipo tiene su propio icono en la ficha y en el resumen de equipo. Si repites un efecto, solo se aplica la copia más fuerte. Marca arcana y Eco arcano son efectos distintos y pueden coexistir. Última barrera conserva su recarga al cambiar equipo o reconectar.");
        Add(HelpTopic.Equipment, "survival-equipped", "Equipo visible durante Supervivencia",
            "La zona superior muestra tus seis ranuras solo con iconos. El marco grueso indica la calidad: gris plateado para Plata, dorado para Oro, turquesa para Platino, azul para Diamante y violeta para Mítico. Mantiene ese color al tocar la pieza. El distintivo también cambia de forma: círculo, estrella, doble rombo, diamante o corona. La silueta y el símbolo superior derecho indican el elemento. El símbolo inferior derecho aparece únicamente si la pieza tiene un atributo extra activo; las habilidades básicas de los anillos no se presentan como afijos. Diez segmentos marcan las mejoras y una flecha señala que puedes pagar la siguiente. Las ranuras vacías se ven atenuadas. Pulsa una pieza para consultar sus datos; no compra nada. En Mi perfil, Controles táctiles, puedes mover y redimensionar cada icono de forma independiente.");
        Add(HelpTopic.Equipment, "bot-equipment", "Equipo de los bots en Supervivencia",
            "Los bots comparan las piezas de su inventario y equipan el conjunto que más les ayuda a combatir, protegerse y curar. Valoran su tipo de mago, los atributos efectivos, los conjuntos míticos, los efectos especiales y el nivel de los anillos. Un efecto repetido no cuenta dos veces y la calidad por sí sola no decide. Después venden las piezas que descartan y ganan ese oro; conservan equipadas, míticas, favoritas y piezas protegidas por una elección manual. Si eliges o vacías una ranura manualmente, el bot respeta esa elección durante la partida y al continuar un guardado.");
        Add(HelpTopic.Equipment, "mythic-eyes", "Ojos míticos",
            "Seis piezas míticas equipadas, incluidos los anillos, encienden llamitas en los ojos. Sus colores mezclan las familias del equipo. Es un efecto visual; quitar una pieza mítica lo apaga.");
        Add(HelpTopic.Equipment, "rewards", "Oro y premios de PvP",
            "50 de oro por victoria y 25 por derrota, más el bono del equipo al empezar. El ganador recibe una tirada de objeto. Requiere recompensas habilitadas, cuenta Google verificada, equipos humanos equilibrados y 15 segundos de actividad. Los bonos de oro afectan a recogidas de Supervivencia y al premio final de PvP, nunca a las ventas.");
        foreach (var stat in Enum.GetValues<EquipmentStat>())
            Add(HelpTopic.Equipment, "stat-" + stat, EquipmentCatalogue.StatName(stat), EquipmentCatalogue.StatDescription(stat));
        foreach (var affix in Enum.GetValues<ItemAffixKind>())
        {
            int diamond = affix == ItemAffixKind.GoldBonus ? 10 : 1;
            int mythic = affix == ItemAffixKind.GoldBonus ? 20 : ItemAffixes.IsExtended(affix) || affix == ItemAffixKind.LightningChain ? 2
                : affix == ItemAffixKind.BeamPierce ? 3 : 1;
            string body = "Diamante · " + ItemAffixes.Describe(new(affix, diamond));
            if (diamond != mythic) body += "\n\nMítico · " + ItemAffixes.Describe(new(affix, mythic));
            if (ItemAffixes.IsGold(affix)) body += "\nSolo está activo en el anillo de oro.";
            Add(HelpTopic.Equipment, "affix-" + affix, ItemAffixes.Name(affix), body);
        }

        Add(HelpTopic.Relics, "collect", "Recoger reliquias y conservar sus mejoras",
            "Camina sobre una reliquia para recogerla. Sus efectos se acumulan. En Santuario y Coliseo reaparecen a los 12 s y las mejoras se pierden al morir; en Coliseo cambian de posición y la vida ganada por bajas se conserva. En Supervivencia, oro, equipo y reliquias se conservan entre tus vidas hasta empezar otra partida.");
        foreach (var buff in Enum.GetValues<BuffKind>())
            Add(HelpTopic.Relics, "relic-" + buff, RelicBuffs.Name(buff), RelicBuffs.Description(buff));
        Add(HelpTopic.Wizards, "choose", "Qué cambia al elegir un mago",
            "Elige tu tipo antes de entrar en la partida. Todos pueden usar los ocho elementos. La afinidad aumenta solo su componente elemental, incluida la quemadura. La debilidad también consume más escudo. El tipo se conserva al reaparecer.");
        foreach (var wizard in Enum.GetValues<WizardType>())
            Add(HelpTopic.Wizards, "wizard-" + wizard, WizardTypes.Name(wizard), WizardTypes.Description(wizard));
        return articles.ToArray();
    }

    internal static IEnumerable<HelpArticle> Search(IEnumerable<HelpArticle> articles, string query)
    {
        string[] terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var comparison = CultureInfo.GetCultureInfo("es").CompareInfo;
        return articles.Where(article => terms.All(term => comparison.IndexOf(
            Sections.First(section => section.Id == article.Topic).Title + " " + article.Title + " " + article.Body,
            term, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0));
    }
}
