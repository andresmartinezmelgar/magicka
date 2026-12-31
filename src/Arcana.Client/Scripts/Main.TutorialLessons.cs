using System.Globalization;
using Arcana.Core;

namespace Arcana.Client;

public partial class Main
{
    private TutorialStep[] BuildTutorialSteps(GameWorld.TutorialScenario scenario)
    {
        var player = scenario.Player;
        var target = scenario.Target;
        var ally = scenario.Ally;
        string move = Ui.IsMobile ? "Arrastra el joystick de movimiento (normalmente a la izquierda) y suéltalo para detenerte." : "Haz clic izquierdo en el suelo o usa las flechas.";
        string cast = Ui.IsMobile ? "Arrastra el joystick de apuntado (normalmente a la derecha) hacia el objetivo; mantenlo para canalizar y suéltalo para dejar de lanzar." : "Apunta con el ratón y mantén el botón derecho.";
        string barrierCast = Ui.IsMobile ? "Orienta el joystick de apuntado y suéltalo para colocar la barrera." : cast;
        string self = Ui.IsMobile ? "Pulsa «Sobre mí»." : "Pulsa el botón central del ratón.";
        string nova = Ui.IsMobile ? "Pulsa «En área»." : "Mantén Mayús y pulsa el botón derecho." ;
        string release = Ui.IsMobile ? "Mantén el joystick de apuntado y suéltalo para lanzar." : "Mantén el botón derecho para cargar y suéltalo para lanzar." ;
        string clear = Ui.IsMobile ? "«Limpiar» borra la selección." : "Retroceso borra la selección.";
        string ElementControl(Element element) => Ui.IsMobile ? Ui.ElementName(element) : $"{Ui.ElementName(element)} ({Ui.ElementKey(element)})";
        string fireArcane = $"{ElementControl(Element.Fire)} y {ElementControl(Element.Arcane)}";
        string shield = ElementControl(Element.Shield), life = ElementControl(Element.Life);
        string water = ElementControl(Element.Water), lightning = ElementControl(Element.Lightning);
        string wetBonus = SpellBalance.WetLightning.ToString("0.##", CultureInfo.GetCultureInfo("es-ES"));
        string fire = ElementControl(Element.Fire), cold = ElementControl(Element.Cold);
        string arcane = ElementControl(Element.Arcane), earth = ElementControl(Element.Earth);
        string Mix(params Element[] elements) => string.Join(" + ", elements.Select(ElementControl));
        string Describe(CastMode mode, params Element[] elements) => SpellCatalogue.Describe(new SpellRecipe(elements), mode);
        V2? PlayerMarker() => player.Alive ? player.Position : null;
        V2? AllyMarker() => ally is { Alive: true } ? ally.Position : null;
        V2 barrierGoal = GameWorld.TutorialScenario.MovementGoal + new V2(3.2f, 0);
        V2 blinkGoal = new(1, -3);
        const float placementRadius = 1.1f;
        bool InPlacement(V2 position, V2 goal) => V2.Distance(position, goal) < placementRadius;
        V2? TargetMarker() => target is { Alive: true } ? target.Position : null;
        V2? FirstWaveMarker() => scenario.Target is { Alive: true } enemy ? enemy.Position : null;
        bool AimedAtTarget()
        {
            if (Ui.IsMobile && _touch?.Aiming != true) return false;
            var aim = (_aim - player.Position).Normalized;
            var direction = (target!.Position - player.Position).Normalized;
            return V2.Dot(aim, direction) > 0.985f;
        }
        void PrepareMovement()
        {
            scenario.ResetExercise();
            player.Position = GameWorld.TutorialScenario.MovementStart;
        }
        void PrepareAim()
        {
            scenario.ResetExercise();
            target!.Position = new(3, -2.5f);
        }
        void PrepareAlly()
        {
            scenario.ResetExercise(injuredAlly: true);
        }
        void PrepareNearTarget()
        {
            scenario.ResetExercise();
            target!.Position = player.Position + new V2(3, 0);
        }
        bool HitWith(WorldSnapshot snapshot, params Element[] elements) => target!.Health < target.MaxHealth &&
            snapshot.Events.Any(e => e.Kind == "hurt" && V2.Distance(e.Position, target.Position) < 1.1f &&
                elements.All(element => e.Elements.Contains(element)));
        void PrepareDefenseLesson()
        {
            scenario.PrepareFirstWave();
            if (Ui.IsMobile) player.Health = player.MaxHealth * .55f;
        }
        void PrepareShieldedHealing()
        {
            scenario.PrepareFirstWave();
            player.Health = player.MaxHealth / 2;
            player.Shield = player.ShieldMax = 420;
            player.ShieldTime = 12;
        }
        TutorialStep[] shortcutLessons = Ui.IsMobile ?
        [
            new("Activa hechizos automáticos", "Abre «Menú», activa «Hechizos automáticos» y vuelve al combate. La cuadrícula muestra Defensa y Ataque arriba y Sobre mí y En área debajo. Carga una mezcla y usa el joystick de apuntado para lanzarla hacia delante.",
                _ => _tutorialSpellShortcuts.Enabled && !_paused, Prepare: PrepareDefenseLesson),
            new("Defensa automática", "Pulsa «Defensa» y después «Sobre mí». Prepara tres cargas: Escudo, Tierra y Vida, para protegerte con una armadura que también te regenera. Si estás estable y un aliado cercano baja del 60 % de vida, Defensa prepara Vida y muestra «Curar aliado»: apunta hacia él con el joystick para curarlo.",
                _ => player.Shield > 0, PlayerMarker),
            new("Cúrate con escudo", "Ya tienes escudo y te falta vida. Pulsa «Defensa» para preparar Vida y luego «Sobre mí» para curarte.",
                _ => player.Health > player.MaxHealth * .65f, PlayerMarker, PrepareShieldedHealing),
            new("Ataque automático", "Pulsa «Ataque» y mantén el joystick derecho sobre el enemigo. Durante esta práctica se recomiendan hechizos canalizados. En partidas normales también se valoran proyectiles, explosiones y el daño total contra grupos.",
                _ => _tutorialSpellShortcuts.Enabled && scenario.Target is { } enemy && enemy.Health < enemy.MaxHealth,
                FirstWaveMarker, scenario.PrepareFirstWave, SustainedTarget: () => scenario.Target),
            new("Vuelve a elegir", $"Abre «Menú» y desactiva «Hechizos automáticos». Vuelve al combate y combina {fireArcane} con los botones de elementos.",
                _ => !_tutorialSpellShortcuts.Enabled && player.Selection.Elements.Contains(Element.Fire) &&
                    player.Selection.Elements.Contains(Element.Arcane), Prepare: scenario.PrepareFirstWave)
        ] : [];

        return scenario.Chapter switch
        {
            TutorialChapter.Basics =>
            [
                new("Tu primer entrenamiento", "Aprende con objetivos reales sin gastar oro ni afectar a tus estadísticas. Completa cada tarea para habilitar Siguiente. Puedes volver atrás, repetir el capítulo o salir."),
                new("Moverte", $"{move} Entra en el círculo dorado del suelo.",
                    _ => V2.Distance(player.Position, GameWorld.TutorialScenario.MovementGoal) < 1.1f,
                    () => GameWorld.TutorialScenario.MovementGoal, PrepareMovement, MarkerRadius: 1.1f),
                new("Apuntar", Ui.IsMobile ? "Orienta el joystick de apuntado hacia el mago marcado. Este mismo control apunta y lanza." :
                    "Coloca el cursor sobre el mago marcado. El cursor indica hacia dónde saldrá el hechizo.",
                    _ => AimedAtTarget(), TargetMarker, PrepareAim),
                new("Seleccionar un elemento", $"Busca los ocho botones de elementos. Pulsa {fire}; mira la carga seleccionada en el HUD. {clear}",
                    _ => player.Selection.Elements.SequenceEqual(new[] { Element.Fire }), Prepare: () => scenario.ResetExercise()),
                new("Lanzar un hechizo", $"Selecciona {fire} y ataca al rival. {cast} Fuego causa daño y puede dejar quemadura.",
                    _ => target!.Health < target.MaxHealth && target.Burning > 0, TargetMarker, () => scenario.ResetExercise(),
                    SustainedTarget: () => target, SustainedElements: [Element.Fire]),
                new("Combinar elementos", $"Selecciona {fireArcane} antes de lanzar. {cast} Arcano convierte la combinación en un haz continuo de mayor alcance. Puedes cargar hasta tres elementos.",
                    _ => target!.Health < target.MaxHealth, TargetMarker, () => scenario.ResetExercise(),
                    SustainedTarget: () => target, SustainedElements: [Element.Fire, Element.Arcane]),
                new("Elementos incompatibles", $"Ya tienes {fire} seleccionado. Pulsa {cold}: se anulan entre sí. También se cancelan Vida/Arcano, Agua/Rayo, Tierra/Rayo y dos Escudos. {clear}",
                    _ => player.Selection.Elements.Count == 0 && player.Channel == null && player.Charging == null, Prepare: () =>
                    { scenario.ResetExercise(); player.Selection.Add(Element.Fire); }),
                new("Crear una barrera", $"Selecciona {shield} y apunta al círculo. {barrierCast} La barrera intercepta hechizos enemigos y deja pasar los tuyos. Colócala dentro de la marca.",
                    s => s.Walls.Any(w => w.Owner == player.Id && w.Elements.Contains(Element.Shield) && InPlacement((w.A + w.B) * .5f, barrierGoal)),
                    () => barrierGoal, () => scenario.ResetExercise(), MarkerRadius: placementRadius),
                new("Muro de piedra", $"Combina {Mix(Element.Shield, Element.Earth)} y coloca el muro en el círculo. {barrierCast} Tierra forma una barrera sólida, útil para cortar el paso.",
                    s => s.Walls.Any(w => w.Owner == player.Id && w.Elements.Contains(Element.Earth) && InPlacement((w.A + w.B) * .5f, barrierGoal)),
                    () => barrierGoal, () => scenario.ResetExercise(), MarkerRadius: placementRadius),
                new("Protegerte", $"Selecciona {shield}. {self} El escudo personal absorbe daño y tiene una duración limitada.",
                    _ => player.Shield > 0, PlayerMarker, () => scenario.ResetExercise()),
                new("Curarte", $"Estás a media vida. Selecciona {life}. {self} Vida recupera salud de forma instantánea; repetir Vida aumenta la curación.",
                    _ => player.Health > player.MaxHealth / 2, PlayerMarker, () => scenario.ResetExercise(injured: true)),
                new("Curar a un aliado", $"El mago marcado es de tu equipo y está herido. Selecciona {life}. {cast} Mantén el haz de Vida sobre él hasta recuperar parte de su salud.",
                    _ => ally!.Health > ally.MaxHealth * .6f, AllyMarker, PrepareAlly,
                    SustainedTarget: () => ally, SustainedElements: [Element.Life]),
                new("Escudo y Vida", $"Combina {Mix(Element.Shield, Element.Life)}. {self} {Describe(CastMode.Self, Element.Shield, Element.Life)} Espera a que suba tu salud.",
                    _ => player.Shield > 0 && player.RegenerationRate > 0 && player.Health > player.MaxHealth * .53f,
                    PlayerMarker, () => scenario.ResetExercise(injured: true)),
                new("Escudo de Fuego", $"Combina {Mix(Element.Shield, Element.Fire)}. {self} La guarda reduce el daño de Fuego y Frío, pero Agua la contrarresta. No te hace inmune.",
                    _ => player.Shield > 0 && player.Ward.Contains(Element.Fire), PlayerMarker, () => scenario.ResetExercise()),
                new("Protección de Agua", $"Combina {shield} con {water}. {self} La protección de Agua resiste mejor Fuego y Agua, pero es débil ante Frío. Adapta el escudo al ataque enemigo.",
                    _ => player.Shield > 0 && player.Ward.Contains(Element.Water), PlayerMarker, () => scenario.ResetExercise()),
                new("Armadura de Tierra", $"Combina {Mix(Element.Shield, Element.Earth)} y lánzala sobre ti. {self} {Describe(CastMode.Self, Element.Shield, Element.Earth)}",
                    _ => player.Shield > 0 && player.Ward.Contains(Element.Earth), PlayerMarker, () => scenario.ResetExercise()),
                new("Mojar al objetivo", $"Selecciona {water} y moja al rival. {cast} Agua aplica Mojado y empuja.",
                    _ => target!.Wet > 0, TargetMarker, PrepareNearTarget,
                    SustainedTarget: () => target, SustainedElements: [Element.Water]),
                new("Mojado y Rayo", $"Usa {lightning} contra el rival mojado. {cast} Si se seca, aplica Agua de nuevo. Mojado multiplica el daño eléctrico base por {wetBonus}. Si tú estás mojado, Rayo puede dañarte.",
                    _ => target!.Wet > 0 && target.Health < target.MaxHealth, TargetMarker,
                    () => { scenario.ResetExercise(); target!.Wet = 30; },
                    SustainedTarget: () => target, SustainedElements: [Element.Lightning]),
                new("Mojado y Frío", $"Selecciona {cold} y apunta al objetivo mojado. {cast} Frío ralentiza y congela más fácilmente a los mojados. Aprovecha el control para cambiar de hechizo.",
                    _ => target!.Frozen > 0, TargetMarker, () => { scenario.ResetExercise(); target!.Wet = 30; },
                    SustainedTarget: () => target, SustainedElements: [Element.Cold]),
                new("Apagar quemaduras", $"Estás ardiendo. Selecciona {water} y lánzala sobre ti. {self} Agua apaga el fuego, aunque te deja mojado.",
                    _ => player.Burning <= 0 && player.Wet > 0, PlayerMarker, () => { scenario.ResetExercise(); player.Burning = 30; }),
                new("Secarte y descongelarte", $"Estás mojado. Selecciona {fire}. {self} Fuego elimina Mojado y Frío. No lo uses sobre ti estando seco.",
                    _ => player.Wet <= 0 && player.Chill <= 0, PlayerMarker, () => { scenario.ResetExercise(); player.Wet = 30; player.Chill = .3f; }),
                new("Vapor", $"Combina {Mix(Element.Water, Element.Fire)}. {cast} {Describe(CastMode.Forward, Element.Water, Element.Fire)}",
                    _ => target!.Health < target.MaxHealth, TargetMarker, () => scenario.ResetExercise(),
                    SustainedTarget: () => target, SustainedElements: [Element.Water, Element.Fire]),
                new("Fragmentos de hielo", $"Combina {Mix(Element.Water, Element.Cold)}. {cast} {Describe(CastMode.Forward, Element.Water, Element.Cold)}",
                    s => HitWith(s, Element.Water, Element.Cold), TargetMarker,
                    () => scenario.ResetExercise()),
                new("Carga una roca", $"Selecciona {earth}. {release} Cuanto más tiempo cargues, más potente será. Tierra pura causa impacto directo.",
                    s => HitWith(s, Element.Earth), TargetMarker,
                    () => scenario.ResetExercise()),
                new("Roca elemental", $"Combina {Mix(Element.Earth, Element.Fire)}. {release} La roca imbuida explota al impactar y deja suelo ardiente.",
                    s => s.Fields.Any(f => f.Owner == player.Id && f.Kind == "burning_ground" && V2.Distance(f.Position, target!.Position) < f.Radius + .7f), TargetMarker,
                    () => scenario.ResetExercise()),
                new("Descarga en área", $"Acércate al rival marcado. Selecciona {arcane}. {nova} Un pulso afecta a los objetivos cercanos y visibles, no a una dirección concreta.",
                    s => target!.Health < target.MaxHealth && s.Events.Any(e => e.Kind == "nova" && e.Elements.Contains(Element.Arcane)), TargetMarker,
                    PrepareNearTarget),
                new("Minas de vida", $"Combina {Mix(Element.Shield, Element.Life)} y apunta al círculo. {barrierCast} {Describe(CastMode.Forward, Element.Shield, Element.Life)}",
                    s => s.Fields.Any(f => f.Owner == player.Id && f.Elements.Contains(Element.Life) && InPlacement(f.Position, barrierGoal)),
                    () => barrierGoal, () => scenario.ResetExercise(), MarkerRadius: placementRadius),
                new("Minas ofensivas", $"Combina {Mix(Element.Shield, Element.Arcane)}. {nova} {Describe(CastMode.Nova, Element.Shield, Element.Arcane)}",
                    s => s.Fields.Any(f => f.Owner == player.Id && f.Kind == "mine" && f.Elements.Contains(Element.Arcane)), PlayerMarker, () => scenario.ResetExercise(), MarkerRadius: 2.5f),
                new("Poderes especiales", Ui.IsMobile ? "Los botones de poderes permiten acelerar, teletransportarte, lanzar un meteorito o reanimar. Requieren energía y tienen recarga. Mantén y apunta los que necesitan destino." :
                    "Los números 1, 2, 3 y 4 activan Acelerar, Teletransporte, Meteorito y Reanimar. Requieren energía y tienen recarga; algunos usan la posición del cursor."),
                new("Practica Acelerar", Ui.IsMobile ? "Pulsa Celeridad; observa el efecto y la energía." : "Pulsa 1 para Acelerar; observa el efecto y la energía.",
                    _ => player.Haste > 0, PlayerMarker, () => scenario.ResetExercise()),
                new("Practica Meteorito", Ui.IsMobile ? "Mantén Meteoro y arrastra hacia el objetivo, luego suelta para lanzarlo." : "Apunta al rival y pulsa 3 para lanzar Meteorito.",
                    s => s.Fields.Any(f => f.Owner == player.Id && f.Kind == "meteor" && V2.Distance(f.Position, target!.Position) < 1.5f),
                    TargetMarker, () => scenario.ResetExercise(), MarkerRadius: 1.5f),
                new("Practica Teletransporte", Ui.IsMobile ? "Mantén Traslación, apunta al círculo dorado y suelta." : "Apunta al círculo dorado y pulsa 2.",
                    s => s.Events.Any(e => e.Kind == "blink_arrive" && InPlacement(e.Position, blinkGoal)),
                    () => blinkGoal, () => scenario.ResetExercise(), MarkerRadius: placementRadius),
                new("Reanimar a un aliado", Ui.IsMobile ? "El aliado marcado está caído. Acércate y pulsa Reanimar." :
                    "El aliado marcado está caído. Pulsa 4 cuando esté a menos de 8 m. Reanimar solo funciona en los modos por equipos.",
                    s => ally!.Alive && s.Events.Any(e => e.Kind == "magick" && e.Text == SpellBalance.Magicks[3].Name), () => ally?.Position,
                    () => { PrepareAlly(); ally!.Health = 0; ally.Respawn = 10000; }),
                new("Trabajo en equipo", "Mientras otro mago ataca, cura a tus compañeros o coloca barreras para protegerlos. Vigila la energía, los tiempos de recarga y el fuego amigo."),
                .. (Ui.IsMobile ? new TutorialStep[]
                {
                    new("Hechizos automáticos", "Abre Menú y activa Hechizos automáticos. Regresa al combate para ver Defensa y Ataque; no cambia tu configuración habitual.",
                        _ => _tutorialSpellShortcuts.Enabled && !_paused, Prepare: () => scenario.ResetExercise()),
                    new("Defensa automática", "Pulsa Defensa y luego Sobre mí para preparar y aplicar protección. El selector considera tu vida, escudo y aliados heridos.",
                        _ => player.Shield > 0, PlayerMarker, () => scenario.ResetExercise()),
                    new("Ataque automático", "Pulsa Ataque y apunta al rival. En esta práctica el selector propone una mezcla canalizada. En partidas normales también elige hechizos de impacto.",
                        _ => target!.Health < target.MaxHealth, TargetMarker, () => scenario.ResetExercise(), SustainedTarget: () => target),
                    new("Vuelve a elegir", "Abre Menú y desactiva Hechizos automáticos para recuperar la selección manual.",
                        _ => !_tutorialSpellShortcuts.Enabled && !_paused, Prepare: () => scenario.ResetExercise())
                } : []),
                new("Cruces y refracción", "Dos haces pueden combinar sus efectos y cambiar de dirección al cruzarse. Los escudos desvían o bloquean haces; el escudo básico deja pasar los propios hechizos. Prueba los cruces en Laboratorio."),
                new("Práctica libre", "En Ayuda → Laboratorio puedes probar las combinaciones, ver los efectos y simular cruces de haces. El catálogo describe por separado los lanzamientos hacia delante, sobre ti y en área.")
            ],
            TutorialChapter.Duel =>
            [
                new("Duelo", "Dos magos se enfrentan. Cada baja enemiga suma un punto. Gana quien alcanza primero el límite de la sala. Una serie puede exigir ganar varias rondas."),
                new("Gana el duelo", $"Este duelo se decide con una baja. Apunta al rival marcado y derrótalo con un hechizo. {cast}",
                    s => s.MatchEnded && s.Winner == player.Team, TargetMarker)
            ],
            TutorialChapter.Arena =>
            [
                new("Todos contra todos", "Cada mago tiene su propio marcador. Todos los demás son rivales. Sumas una baja al derribar a un rival y conservas tus puntos al reaparecer."),
                new("Suma dos bajas", "Ataca a los rivales de la arena. En este ejercicio gana el primer mago que alcanza dos bajas.",
                    s => s.MatchEnded && s.Winner == player.Id,
                    () => scenario.World.Players.Values.FirstOrDefault(w => w.Id != player.Id && w.Alive)?.Position)
            ],
            TutorialChapter.Warfare =>
            [
                new("Guerra de puntos", "Controlas el equipo azul. Busca los círculos en el mapa. En la Arena clásica, la ventaja en puntos controlados reduce los tickets del rival. Las bajas también cuestan tickets."),
                new("Captura el punto central", $"{move} Entra en el círculo marcado y mantente dentro hasta que sea azul. Si un rival entra mientras estás dentro, el punto queda disputado y la captura se detiene.",
                    s => s.Points.Any(p => p.Id == 1 && p.Owner == player.Team), () => scenario.World.Map.ControlPoints[1], MarkerRadius: 3),
                new("Qué puntos necesita tu equipo", "En la Arena clásica conviene conservar más puntos que el rival. En Ciudadela hay que controlar los tres sin disputa durante 15 segundos. En Frente se capturan los cinco en orden desde tu base."),
                new("Inventario permanente", "Desde Inicio → Inventario puedes elegir gorro, pecho, arma, botas, anillo de oro y anillo mágico. Pulsa una ranura, compara los atributos y utiliza Equipar o Desequipar. Los cambios se guardan al salir."),
                new("Especializa tu mago", "Todos los magos comparten los atributos base. El equipo define tu especialización: potencia de Fuego, Rayo u otro elemento, alcance, velocidad, curación, escudo o estados. Compara los totales en Estadísticas."),
                new("Venta y mejoras", "Marca como favoritos los objetos que quieras conservar. Los favoritos y los equipados están protegidos. Comprueba el precio de venta o mejora dentro de su botón antes de confirmar. Los míticos se venden manualmente."),
                new("Rarezas y anillos", "Las piezas de mayor calidad permiten atributos y efectos distintos. El anillo de oro aumenta la obtención de oro; el mágico aporta escudo y efectos de familia. Dos o cuatro piezas míticas de una familia activan bonos de conjunto."),
                new("Tienda, perfil y configuración", "La Tienda permite consultar y comprar ofertas con el oro disponible. Mi perfil contiene estadísticas y nombre del mago. Ajusta audio, controles y HUD en las opciones. Puedes consultar Ayuda, el catálogo y el Laboratorio cuando quieras."),
                new("Entrenamiento completado", "Ya has practicado movimiento, apuntado, ataque, combinaciones, defensa, apoyo, poderes y modos competitivos. El tutorial de Supervivencia es independiente y está disponible en Inicio → Tutorial.")
            ],
            TutorialChapter.Survival =>
            [
                new("Primer encuentro", "Practica tres acciones con un enemigo de Supervivencia. La horda completa llega al iniciar una partida normal."),
                new("Ataca", $"Selecciona {ElementControl(Element.Fire)}. {cast} Alcanza al enemigo marcado.",
                    _ => scenario.Target is { } enemy && enemy.Health < enemy.MaxHealth, FirstWaveMarker, scenario.PrepareFirstWave,
                    SustainedTarget: () => scenario.Target, SustainedElements: [Element.Fire]),
                new("Frena al enemigo", $"Selecciona {ElementControl(Element.Cold)}. {cast} Frío ralentiza al enemigo y puede congelarlo si mantienes el chorro.",
                    _ => scenario.Target is { } enemy && (enemy.Chill > 0 || enemy.Frozen > 0), FirstWaveMarker, scenario.PrepareFirstWave,
                    SustainedTarget: () => scenario.Target, SustainedElements: [Element.Cold]),
                new("Protégete", $"Selecciona {shield}. {self} Deja que el enemigo se acerque y golpee tu escudo.",
                    _ => player.Shield > 0 && player.Shield < player.ShieldMax, FirstWaveMarker, PrepareDefenseLesson),
                .. shortcutLessons,
                new("Derrota al enemigo", $"Combina lo aprendido para terminar la primera oleada. {cast}",
                    _ => scenario.Target is { Alive: false }, FirstWaveMarker, scenario.PrepareFirstWave),
                new("Oleada superada", "En Supervivencia tienes dos vidas. Pasa por encima del botín para recogerlo y abre «Equipo / tienda» para mejorar. En Ayuda tienes la guía de elementos y el Laboratorio para probar mezclas.")
            ],
            TutorialChapter.Inventory =>
            [
                new("Inventario de práctica", "Aquí usarás piezas de ejemplo. En una partida de Supervivencia entras por «Equipo / tienda». El inventario permanente está en «Mi perfil» y se conserva entre partidas."),
                new("Equipar una pieza", "Pulsa la ranura Arma y equipa el arma de Oro que aumenta el daño de Fuego. Cada ranura tiene su propia pieza. Puedes comparar el objeto elegido con el equipado.",
                    _ => _tutorialInventory?.PreviewProfile?.Loadout.Weapon == scenario.TrainingWeaponId),
                new("Ver el total", "Con el arma de Oro elegida, pulsa «Estadísticas». Los bonos de las piezas equipadas aparecen en el total. El arma de ejemplo aporta un 18 % de daño de fuego.",
                    _ => _tutorialInventory is { TutorialTotalsVisible: true } inventory &&
                        inventory.PreviewProfile?.Loadout.Weapon == scenario.TrainingWeaponId),
                new("Ataque, movimiento y defensa", "Potencia de ataque mejora el daño general. Velocidad cambia cuánto avanzas. Alcance amplía la distancia de los hechizos. Defensa reduce el daño recibido. Potencia de curación aumenta la vida que recuperas."),
                new("Daño y estados elementales", "Fuego, Agua, Frío, Rayo, Arcano y Tierra potencian su parte de las mezclas. Las duraciones de Mojado y Quemadura alargan esos estados. Potencia de Frío acelera la acumulación y Duración de congelación prolonga el bloqueo. Rayo sobre mojados aumenta el daño en esa condición."),
                new("Escudo, energía y carga", "Capacidad de escudo aumenta lo que absorbe y Duración de escudo el tiempo que dura. Regeneración de energía acelera su recuperación y Eficiencia de Vida reduce el coste de Reanimar. Las velocidades de carga hacen que el haz o la roca alcancen antes su potencia."),
                new("Anillos y conjuntos", "El anillo de oro mejora la obtención de oro. El mágico refuerza el escudo y aporta un efecto según su familia y nivel. Dos o cuatro piezas míticas de la misma familia activan bonos de conjunto."),
                new("Entrenamiento completado", "Ya has practicado los controles, los modos y el equipo. Pulsa «Terminar tutorial» para guardar el recorrido. Puedes repetirlo desde el menú principal.")
            ],
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };
    }
}
