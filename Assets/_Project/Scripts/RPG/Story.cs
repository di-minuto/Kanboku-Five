using UnityEngine;

namespace HoopQuest.Core
{
    /// <summary>Historia original de Kanboku Five: la Copa Riatu y los seis elementos.</summary>
    public static class Story
    {
        public class Rival
        {
            public string teamId, gym, intro, win, lose;
            public int level, xp, coins;
            public Vector2Int door;
        }

        public static readonly string[] IntroPages =
        {
            "Riatu es una ciudad japonesa construida alrededor de canchas antiguas. Dicen que en ellas viven los seis elementos: Blaze (Fuego), Frost (Hielo), Volt (Rayo), Eclipse (Oscuridad), Tide (Agua) y Gaia (Naturaleza).\n\nAquí el baloncesto no se juega solo con las manos: se juega con el corazón... y con la energía de las canchas.",
            "Aurora High, tu instituto, ha perdido a casi todo su equipo. El consejo escolar ha decidido cerrar el club de baloncesto al final del curso, salvo que consiga un milagro.",
            "Ese milagro se llama COPA RIATU: cinco equipos, cinco gimnasios. Quien gane todos los duelos será campeón y salvará su club.\n\nTú eres Ryu Rubio, un base español recién llegado a Japón y capitán de Aurora High. Tienes un balón, un puñado de compañeros y muchísima cabezonería.\n\n¡Que empiece la Copa!"
        };

        public static readonly Rival[] Rivals =
        {
            new Rival { teamId = "bulwark_tech", gym = "Bulwark Tech", level = 1, xp = 80, coins = 100, door = new Vector2Int(25, 30),
                intro = "Bulwark Tech: el muro de Gaia. Ganan partidos 48-45 y nadie les mete más de cincuenta. Su capitán, Dario Kent, te espera en la cancha.",
                win = "¡Un muro que se agrieta! Dario te choca la mano: 'Buen partido, Rubio. Si buscas fuego de verdad, ve a la Academia Ember.'",
                lose = "Bulwark ha sido un muro. Entrena, ficha compañeros y vuelve a intentarlo." },
            new Rival { teamId = "ember_academy", gym = "Academia Ember", level = 2, xp = 130, coins = 150, door = new Vector2Int(47, 26),
                intro = "Academia Ember: el equipo de Blaze. Corren, tiran y celebran cada canasta como si fuera la última. Su estrella es Kaito Ardent.",
                win = "Ember se apaga... por hoy. Kaito sonríe: 'Sentí tu fuego. Sigue hasta Tidecrest, el agua apaga cualquier llama.'",
                lose = "El fuego de Ember te ha quemado. Refuerza tu defensa y regresa." },
            new Rival { teamId = "tidecrest", gym = "Instituto Tidecrest", level = 3, xp = 180, coins = 200, door = new Vector2Int(47, 11),
                intro = "Instituto Tidecrest: el equipo del Agua. Pases fluidos, defensa que se adapta. Su base, Nerea Marlow, casi nunca pierde el balón.",
                win = "Has roto la corriente. Nerea asiente: 'Ahora entiendes el ritmo. Gale Point te está esperando, sopla fuerte.'",
                lose = "Tidecrest te ha arrastrado. Prueba a robar más y pasar mejor." },
            new Rival { teamId = "gale_point", gym = "Gale Point", level = 5, xp = 240, coins = 250, door = new Vector2Int(9, 11),
                intro = "Gale Point: el equipo de Volt. Velocidad pura: contraataques que parecen tormentas. Su capitán es Aiko Storm.",
                win = "El viento se calma. Aiko sonríe: 'Solo queda la Arena Riatu... allí juegan los Kings, y los Kings dominan todos los elementos.'",
                lose = "Gale Point fue más rápido. Necesitas más velocidad y mejor plantilla." },
            new Rival { teamId = "riatu_kings", gym = "Arena Riatu Kings", level = 7, xp = 400, coins = 500, door = new Vector2Int(30, 11),
                intro = "Arena Riatu: los campeones vigentes. Los Kings combinan todos los elementos y su capitán, Damián Rey, no ha perdido en tres años.",
                win = "¡CAMPEONES! Aurora High gana la Copa Riatu. El consejo escolar retira el cierre del club... y Damián Rey te pide una revancha de gala.",
                lose = "Los Kings siguen siendo los reyes. Todavía puedes prepararte más." }
        };

        public static readonly string[] Epilogue =
        {
            "La ciudad entera celebra. La pancarta 'AURORA HIGH' cuelga de la fachada del pabellón.",
            "Las canchas antiguas brillan esa noche, una por cada elemento... y una luz nueva aparece en el centro de la ciudad: la de tu equipo.",
            "FIN de la historia principal. Puedes seguir jugando revanchas, fichando compañeros y subiendo de nivel."
        };

        public static string CoachLine(int step, bool champion)
        {
            if (champion) return "¡Campeones de Riatu! Nunca dudé de ustedes... bueno, un poquito. Pero eso ya no importa.";
            switch (step)
            {
                case 0: return "Ryu, el club cierra si no ganamos la Copa. Empieza por Bulwark Tech, al norte: defienden como un muro. Antes, habla con la gente del barrio: hay talento suelto por la ciudad.";
                case 1: return "Un muro menos. La Academia Ember está al este. Cuidado: sus jugadores de Blaze tienen ventaja sobre Frost.";
                case 2: return "Ahora Tidecrest, en el lago al sureste. Ojo con Tide: tiene ventaja sobre Volt, pero Gaia la supera.";
                case 3: return "Gale Point, en el suroeste. Son rápidos: no corras tras el balón, corta sus líneas de pase y aprovecha los duelos.";
                default: return "Solo queda la Arena Riatu, en el centro-sur. Ve al máximo, capitán.";
            }
        }
    }
}
