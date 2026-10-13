namespace HoopQuest.Core
{
    /// <summary>
    /// Todo el texto y los nombres del prólogo en casa de Ryu (mismo estilo que Story.cs).
    /// Los nombres de los padres y del amigo son PROVISIONALES: cámbialos aquí, en un único sitio.
    /// </summary>
    public static class PrologueStory
    {
        // ---------------------------------------------------------------- Nombres provisionales
        public const string MotherName = "Marta";     // madre, española
        public const string FatherName = "Kenji";     // padre, japonés
        public const string FriendName = "Dani";      // amigo de la infancia (aún no aparece)

        // Etiquetas que se ven sobre la caja de diálogo
        public const string Ryu = "Ryu";
        public const string Mother = "Mamá";
        public const string Father = "Papá";
        public const string Voices = "???";            // Ryu aún no distingue quién habla desde fuera del salón

        // ---------------------------------------------------------------- Banderas (RpgState.Flags)
        public const string FlagBall = "prologue_item_ball";
        public const string FlagBag = "prologue_item_bag";
        public const string FlagShoes = "prologue_item_shoes";
        public const string FlagAskedParents = "prologue_asked_parents";   // eligió "¿De qué hablabais?"
        public const string FlagHuggedDad = "prologue_hug_dad";            // se despidió de su padre con un abrazo
        public const string FlagSeenPrefix = "prologue_seen_";             // + id del objeto opcional

        // ---------------------------------------------------------------- Escena 1: despertar
        public static readonly string[][] WakeUp =
        {
            new[] { Mother, "Ryu. Arriba. Ya son casi las diez." },
            new[] { Ryu, "...Cinco minutos." },
            new[] { Mother, "Esos ya me los pediste hace veinte. Venga, que se te enfría el desayuno." },
            new[] { Ryu, "¿Hay tostadas?" },
            new[] { Mother, "Hay tostadas. Y un hijo que no se levanta. Te espero abajo." }
        };
        public static readonly string[][] AfterWakeUp =
        {
            new[] { Ryu, "¿Casi las diez? Pues dormía de maravilla..." }
        };

        // ---------------------------------------------------------------- Objetos de la habitación
        public class Thing
        {
            public string id, name, line, lineLater;   // lineLater: texto cuando toca cogerlo (null = igual)
            public Thing(string id, string name, string line, string lineLater = null) { this.id = id; this.name = name; this.line = line; this.lineLater = lineLater; }
        }

        public static readonly Thing Bed = new Thing("bed", "Cama", "Todavía está calentita. Mirarla mucho es peligroso.");
        public static readonly Thing Desk = new Thing("desk", "Escritorio", "Deberes a medias y un cuaderno lleno de jugadas dibujadas con flechas. El cuaderno está mucho mejor cuidado que los deberes.");
        public static readonly Thing Ball = new Thing("ball", "Balón", "Mi balón. Cada rayajo es un partido. Duerme conmigo casi tanto como yo.", "Balón, listo. Hoy te toca trabajar.");
        public static readonly Thing Bag = new Thing("bag", "Mochila", "La mochila. Ahora mismo pesa lo justo. Ya veremos qué le meto.", "Mochila a la espalda. Falta poco.");
        public static readonly Thing Shoes = new Thing("shoes", "Zapatillas", "Mis zapatillas de jugar. Bueno... deberían estar por aquí.", "Aquí estaban, claro. Debajo de la cama. Mamá siempre tiene razón.");
        public static readonly Thing Photo = new Thing("photo", "Foto familiar", "Mamá, papá y yo, de pequeño, delante de un templo con farolillos. Papá sale serio. Es su cara de sonreír.");
        public static readonly Thing Window = new Thing("window", "Ventana", "Se oyen botar balones en el parque, a lo lejos. Alguien tiene más ganas que yo de madrugar. Poco más.");

        public const string AllCollected = "Balón, mochila, zapatillas. Todo listo.";

        // ---------------------------------------------------------------- Escena 2: voces y salón
        public static readonly string[][] Overheard =
        {
            new[] { Voices, "...todavía no se lo hemos dicho." },
            new[] { Voices, "Lo sé. Pero tendremos que hacerlo pronto." },
            new[] { Voices, "...Japón..." },
            new[] { Voices, "Baja la voz, " + FatherName + "." },
            new[] { Ryu, "¿Japón?" }
        };
        public static readonly string[][] EnterLiving =
        {
            new[] { Mother, "¡Mira quién se ha levantado! Siéntate, que hay tostadas." },
            new[] { Father, "Buenos días, Ryu." }
        };
        public static readonly string[] EnterChoices = { "¿De qué hablabais?", "Qué silencio tan sospechoso." };
        public static readonly string[][] EnterAnswerAsk =
        {
            new[] { Mother, "De nada. Cosas de mayores." },
            new[] { Father, "Papeleo del trabajo." },
            new[] { Ryu, "Qué emocionante." },
            new[] { Mother, "Come, anda." }
        };
        public static readonly string[][] EnterAnswerJoke =
        {
            new[] { Father, "Estábamos hablando de lo caro que está todo." },
            new[] { Mother, "(riendo un poco tarde) Eso, eso. Del precio del pan." },
            new[] { Ryu, "El pan. Claro." }
        };

        // ---------------------------------------------------------------- Escena 3: papá se va
        public static readonly string[][] FatherGoes =
        {
            new[] { Father, "(mira el reloj) Vaya. Se me ha hecho tarde. Tengo que irme al trabajo." },
            new[] { Father, "Ryu, hoy hay partido con " + FriendName + ", ¿no? Mete alguno por mí." },
            new[] { Ryu, "Los que meta van de parte de los dos." }
        };
        public static readonly string[] FarewellChoices = { "Chocar la mano", "Abrazarle" };
        public static readonly string[][] FarewellHighFive =
        {
            new[] { Father, "(sonríe de lado y le revuelve el pelo) Así me gusta." }
        };
        public static readonly string[][] FarewellHug =
        {
            new[] { Father, "...Eh. (se ríe, algo sorprendido) Que me arrugas la camisa." },
            new[] { "", "Tarda un poco en soltarle." }
        };
        public static readonly string[][] FatherBye =
        {
            new[] { Father, "Hasta la noche. " + MotherName + ", luego te llamo." },
            new[] { Mother, "Ve con cuidado." }
        };

        // ---------------------------------------------------------------- Escena 4: mamá y Ryu
        public static readonly string[][] MotherTalk =
        {
            new[] { Mother, "(mira la puerta un instante, luego se vuelve con una sonrisa) Ryu, ¿qué hora es?" },
            new[] { Ryu, "¿Las diez menos veinte?" },
            new[] { Mother, "Y " + FriendName + " te espera en la cancha a las diez." },
            new[] { Ryu, "¡" + FriendName + "! Se me había..." },
            new[] { Mother, "Ya, ya. Anda, sube y coge tus cosas: el balón, la mochila y las zapatillas. Seguro que están debajo de la cama." },
            new[] { Ryu, "Mamá... (pausa) probablemente estén debajo de la cama." },
            new[] { Mother, "¿Ves? Te conozco. Y vuelve a cenar a casa, ¿vale? Hoy cenamos los tres." },
            new[] { Ryu, "Vale... ¿Pasa algo?" },
            new[] { Mother, "Nada. Vete ya, o " + FriendName + " se queda con la cancha sin ti." }
        };

        // ---------------------------------------------------------------- Puerta de entrada
        public const string MotherCollectHint = "¿Ya tienes tus cosas? Están arriba, en tu cuarto.";
        public const string MotherReadyHint = "¡Anda, que llegas tarde!";
        public const string DoorTooSoon = "Todavía me faltan mis cosas.";
        public static readonly string[][] DoorReady =
        {
            new[] { Ryu, "¡Mamá, me voy!" },
            new[] { Mother, "¡Pásalo bien, Ryu!" }
        };
        public const string EndTitle = "Fin del prólogo (por ahora)";
        public const string EndText = "Hasta aquí llega la casa de Ryu. La siguiente zona todavía no está hecha.";
        public static readonly string[] EndChoices = { "Quedarme en casa", "Volver al menú", "(Prueba) Mapa de Riatu" };
    }
}
