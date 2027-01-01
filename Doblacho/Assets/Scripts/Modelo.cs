using System;
using System.Collections.Generic;

[Serializable] public class Linea
{
    public int quien; public float inicio, dur; public string texto = ""; public int gesto, ruido;
    public List<float> huella = new List<float>(); // como suena la voz original
}

[Serializable] public class Escena
{
    public string id = "", titulo = "", video = "";
    public int fondo;
    public float desde;                          // segundo del video donde empieza
    public List<float> onda = new List<float>(); // volumen del original, 20 por segundo desde "desde"
    public List<string> personajes = new List<string>();
    public List<Linea> lineas = new List<Linea>();
    [NonSerialized] public string carpeta;
    public bool EsVideo => !string.IsNullOrEmpty(video);
    public float Duracion
    {
        get { float f = desde; foreach (var l in lineas) f = Math.Max(f, l.inicio + l.dur); return f + 1f; }
    }
}

[Serializable] public class Paquete
{
    public string nombre = "";
    public List<Escena> escenas = new List<Escena>();
}

public static class Escenas
{
    static Escena E(string id, string titulo, int fondo, string personajes, params string[] guion)
    {
        var e = new Escena { id = id, titulo = titulo, fondo = fondo };
        e.personajes.AddRange(personajes.Split(','));
        float t = 0.8f;
        // cada linea: personaje|segundos|gesto|ruido|texto
        foreach (var s in guion)
        {
            var p = s.Split('|');
            var l = new Linea { quien = int.Parse(p[0]), dur = int.Parse(p[1]), gesto = int.Parse(p[2]), ruido = int.Parse(p[3]), texto = p[4], inicio = t };
            t += l.dur + 0.5f;
            e.lineas.Add(l);
        }
        return e;
    }

    // gestos: 0 normal, 1 salta, 2 tiembla, 3 se acerca, 4 se da vuelta
    public static readonly List<Escena> Incluidas = new List<Escena>
    {
        E("empanada", "La última empanada", 0, "Toño,Pancha",
            "0|4|3|0|Pancha... esa empanada tiene mi nombre.", "1|4|0|0|Aqui no dice nada. Dice pino, no más.",
            "0|4|2|0|La vengo mirando desde las once de la mañana.", "1|3|4|0|Y yo la vengo oliendo desde ayer.",
            "0|4|1|1|Si la muerdes, se acaba esta amistad.", "1|3|3|3|Crunch. Chao, amistad.",
            "0|5|2|0|No... y más encima tenia aceituna con cuesco."),
        E("pega", "Entrevista de pega al gato", 1, "Jefa,Michi",
            "0|4|0|2|Buenos días. Cuénteme, ¿por qué quiere trabajar aqui?", "1|4|0|0|Vi que tienen sillas calentitas y harto teclado.",
            "0|3|0|0|Y cuál diría que es su mayor defecto?", "1|4|4|0|Boto vasos. Pero con mucha responsabilidad.",
            "0|4|2|0|Oiga, ese vaso es mio. Ni se le ocurra.", "1|3|3|0|Demasiado tarde, jefa.",
            "0|4|1|3|¡Contratado! Nunca vi tanta determinacion."),
        E("micro", "La micro sin frenos", 2, "Chofer,Señora,Cabro",
            "0|4|2|4|Estimados pasajeros, tengo una noticia cortita.", "1|3|0|0|Mijito, me bajo en la esquina.",
            "0|4|2|0|Esa es justo la noticia. No hay esquina.", "2|4|1|0|¿Podemos parar igual? Tengo prueba de mate.",
            "1|4|3|0|Yo le dije que tomara el metro, y nadie escucha.", "0|3|1|1|¡Agárrense que viene el lomo de toro!",
            "2|4|2|3|Ya no quiero ir al colegio ni a ningún lado."),
        E("ovni", "Marciano en la fonda", 3, "Zorb,Don Lucho",
            "0|4|1|1|Terrícola, llévame con tu líder.", "1|4|0|0|El líder está en la fila de los anticuchos.",
            "0|4|0|0|¿Qué es este líquido con aroma a frutilla?", "1|4|3|0|Terremoto, compadre. Con calma nomás.",
            "0|3|2|0|He tomado cuarenta.", "1|3|1|0|Cuarenta?!",
            "0|5|4|4|Nave nodriza... ven a buscarme... y trae pan."),
        E("asado", "El asado sin carbón", 4, "Nico,Cata,Tío Beto",
            "0|4|0|0|Familia, llego el maestro parrillero.", "1|3|0|0|Genial. ¿Trajiste el carbón?",
            "0|4|2|0|Define... «traer».", "2|4|3|3|Tengo hambre desde el gobierno anterior.",
            "0|4|1|0|Tranquilos, podemos asar con la pura fe.", "1|4|4|0|Con la fe te vas tu al supermercado.",
            "2|3|2|0|Yo ya me comi el carbonero."),
        E("penal", "El penal del siglo", 5, "Relator,Arquero,Pateador",
            "0|5|1|2|¡Último minuto! Todo el barrio en silencio!", "2|3|0|0|Mamá, esto va por ti.",
            "1|4|3|0|Tu mamá me dijo que siempre la tiras afuera.", "2|4|2|0|Eso fue una vez. Bueno, once veces.",
            "0|4|1|0|Toma carrera... la toma... sigue tomando carrera...", "2|3|3|3|¡Ahí va!",
            "1|4|1|1|La ataje con la cara, y no siento la cara."),
        E("abrazo", "El abrazo de Año Nuevo", 6, "Abuela,Primo",
            "0|4|1|2|¡Feliz año! Venga a darme el abrazo.", "1|3|0|0|Feliz año, abuelita.",
            "0|4|3|0|Y la polola? El año pasado prometiste polola.", "1|4|2|0|Estamos en conversaciones... yo conmigo.",
            "0|4|4|0|Entonces sale a correr con la maleta.", "1|4|1|4|¿Qué maleta? ¿Por qué ya está hecha con mi ropa?",
            "0|3|3|0|Buen viaje, mijito."),
        E("dragon", "Delivery para el dragón", 7, "Repartidor,Dragón",
            "0|4|2|0|¿Aló? Traigo una pizza para la cueva tres.", "1|4|3|3|QUIEN OSA DESPERTAR AL GRAN FUEGOSO?",
            "0|3|0|0|Son doce lucas, sin la propina.", "1|4|4|0|Pedí sin piña hace trescientos años.",
            "0|4|1|0|El local dice que la demora es normal.", "1|3|2|4|TE VOY A TOSTAR!",
            "0|5|0|2|Perfecto, de paso me calienta la pizza."),
        E("anime-duelo", "Anime: el duelo eterno", 6, "Kaito,Ryunosuke",
            "0|4|3|0|Por fin nos encontramos, Ryunosuke.", "1|3|0|0|Nos vimos ayer en el almacen.",
            "0|5|2|4|Aaaaaah! Estoy liberando mi poder oculto!", "1|4|0|0|Llevas tres capitulos gritando, hermano.",
            "0|4|1|1|¡Técnica secreta: puño del completo italiano!", "1|3|2|3|Imposible... tiene palta!",
            "0|4|4|0|Continuará... porque no me quedan dibujos."),
        E("anime-escuela", "Anime: tarde a clases", 0, "Yumi,Profe,Haru",
            "0|4|1|4|Voy tarde! Voy tardisimo!", "2|4|0|0|Yumi, se te cayó el pan de la boca.",
            "0|4|4|2|Senpai... tú me recogiste el pan.", "2|3|3|0|Tenia hambre, me lo comí.",
            "1|4|2|3|Ustedes dos! Afuera, con los baldes!", "0|4|1|0|Este es el mejor día de mi vida."),
        E("accion", "Cine de acción: el cable rojo", 1, "Agente,Jefe",
            "0|4|2|4|Jefe, la bomba tiene un solo cable.", "1|3|0|0|Entonces corta el otro.",
            "0|4|0|0|No hay otro. Ese es el problema.", "1|4|3|0|En veinte años nunca habia visto tanto presupuesto bajo.",
            "0|3|1|0|Lo corto a la cuenta de tres.", "1|3|2|0|Tres!", "0|5|4|2|Era el cable del microondas. Ya esta el almuerzo."),
        E("espacio", "Epopeya espacial: la herencia", 3, "Capitana,Robot",
            "0|4|0|1|Robot, informe de daños.", "1|4|0|2|Perdimos el motor, el escudo y mi dignidad.",
            "0|4|3|0|Cuanto combustible queda?", "1|4|4|0|Suficiente para volver... hasta la puerta.",
            "0|4|2|4|Se acerca la flota enemiga!", "1|4|1|0|Corrección: es su mamá. Trae las cuentas.",
            "0|3|2|3|Salto al hiperespacio! Ya!"),
        E("terror", "Cine de terror: la llamada", 7, "Vale,Voz",
            "0|3|0|4|¿Aló? ¿Quién habla?", "1|4|3|0|Estoy dentro de la casa...", "0|4|2|0|Que bueno, podrias sacar la ropa de la lavadora?",
            "1|4|0|0|No me estás entendiendo. Soy aterrador.", "0|4|1|0|Y de paso paseas al perro.",
            "1|4|2|3|Mejor llamo a otra casa."),
        E("teleserie", "Teleserie: la gemela", 0, "Rosa,Ernesto,Violeta",
            "1|4|3|2|Rosa, tengo que confesarte algo.", "0|3|2|0|Habla, Ernesto.",
            "1|4|0|0|Me enamoré de tu hermana gemela.", "0|3|1|3|Yo no tengo hermana gemela!",
            "2|4|3|4|Hasta ahora, hermanita.", "1|4|2|0|Ahora sí que no sé a cuál le debo plata."),
    };
}
