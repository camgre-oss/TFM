using System.Collections.Generic;
using OurLiberty.Core;
using OurLiberty.Dialogue;
using UnityEngine;

namespace OurLiberty.Editor
{
    // Written content of the slice. The GDD defines no names or lines, so everything here is a first draft for
    // the team to review. Dialogue assets are created once: edit them in the inspector afterwards.
    internal static class Story
    {
        private const string Folder = Kit.Root + "/ScriptableObjects/Dialogues/";

        private static readonly Color SombraColor = new Color(0.17f, 0.22f, 0.36f);
        private static readonly Color TomasColor = new Color(0.56f, 0.23f, 0.2f);
        private static readonly Color InesColor = new Color(0.18f, 0.36f, 0.24f);

        private static readonly LocalizedText Sombra = new LocalizedText("Sombra", "Sombra");
        private static readonly LocalizedText Tomas = new LocalizedText("Tomás, prisoner", "Tomás, preso");
        private static readonly LocalizedText Ines = new LocalizedText("Doña Inés", "Doña Inés");

        public static readonly (LocalizedText title, LocalizedText body) TransferOrder = (
            new LocalizedText("Transfer order", "Orden de traslado"),
            new LocalizedText(
                "By order of the Royal Audiencia: the prisoner known as \"Sombra\" is to be taken at dawn to the main square and hanged, as a warning to all who shelter rebels.",
                "Por orden de la Real Audiencia: el reo conocido como \"Sombra\" será conducido al alba a la plaza mayor y ahorcado, para escarmiento de cuantos amparan a rebeldes."));

        public static readonly (LocalizedText title, LocalizedText body) WatchRoster = (
            new LocalizedText("Night watch roster", "Relevo de la guardia nocturna"),
            new LocalizedText(
                "One man walks the west corridor, end to end. One keeps the rotunda post, where the block keys hang; he looks toward the corridor and seldom turns. Nobody watches the gallery behind the shelves.",
                "Un hombre recorre el corredor oeste, de punta a punta. Otro guarda el puesto de la rotonda, donde cuelgan las llaves del bloque; mira hacia el corredor y rara vez se vuelve. Nadie vigila la galería detrás de los estantes."));

        public static readonly (LocalizedText title, LocalizedText body) Broadsheet = (
            new LocalizedText("Seized broadsheet", "Pasquín incautado"),
            new LocalizedText(
                "\"LONG LIVE THE JUNTA OF QUITO\". Printed in August 1809. Seized from the press of T. Ayala. Whoever keeps this paper shares his cell.",
                "\"VIVA LA JUNTA DE QUITO\". Impreso en agosto de 1809. Incautado en la imprenta de T. Ayala. Quien guarde este papel compartirá su celda."));

        public static readonly (LocalizedText title, LocalizedText body) UnsentLetter = (
            new LocalizedText("Unsent letter", "Carta sin enviar"),
            new LocalizedText(
                "Rosa: they say the patriots will come down from the north before the rains. Keep the children away from the square. If I do not return, tell them their father did not kneel.",
                "Rosa: dicen que los patriotas bajarán del norte antes de las lluvias. Aleja a los niños de la plaza. Si no vuelvo, diles que su padre no se arrodilló."));

        public static DialogueData Load(string name) => Kit.Load<DialogueData>(Folder + name + ".asset");

        public static void BuildDialogues()
        {
            // 0-3 lead to the choice; 4-5 free them; 6-7 leave them; 8 and 9 are questions that return to the choice.
            Create("Dialogue_PrisonerDecision",
                Line(Tomas, TomasColor, "Sombra? They said you would hang at first light, in front of the whole city.",
                    "¿Sombra? Decían que te colgarían con la primera luz, delante de toda la ciudad."),
                Line(Sombra, SombraColor, "They will have to find me first. I have the keys to the block.",
                    "Primero tendrán que encontrarme. Tengo las llaves del bloque."),
                Line(Tomas, TomasColor,
                    "Then listen. There are twenty of us in here. Open these cells and the guard will not know where to look... but every lock you turn is time you do not have.",
                    "Entonces escucha. Somos veinte aquí dentro. Abre estas celdas y la guardia no sabrá a dónde mirar... pero cada cerradura que abras es tiempo que no tienes."),
                Choice(Tomas, TomasColor, "What will you do?", "¿Qué vas a hacer?",
                    Option(DialogueDirection.Up, "Free everyone.", "Liberar a todos.", 4, Flags.PrisonersFreed),
                    Option(DialogueDirection.Down, "I can't. I go on alone.", "No puedo. Sigo solo.", 6, Flags.PrisonersAbandoned),
                    Option(DialogueDirection.Left, "Who are you?", "¿Quién eres?", 8),
                    Option(DialogueDirection.Right, "What lies ahead?", "¿Qué hay más adelante?", 9)),
                Line(Tomas, TomasColor, "God bless you! We will fill the courtyard with noise; they will all come running for us.",
                    "¡Dios te bendiga! Llenaremos el patio de ruido; vendrán todos corriendo por nosotros."),
                Last(Tomas, TomasColor, "Take the east gallery of the courtyard while they chase us. It will be clear.",
                    "Toma la galería este del patio mientras nos persiguen. Estará despejada."),
                Line(Tomas, TomasColor, "I understand. Not all of us get out tonight.", "Lo entiendo. No todos salimos esta noche."),
                Last(Tomas, TomasColor, "The courtyard is full of guards. May God walk with you, because we cannot.",
                    "El patio está lleno de guardias. Que Dios te acompañe, porque nosotros no podemos."),
                Jump(3, Tomas, TomasColor,
                    "Tomás Ayala, printer. I set the type for the broadsheets of the Tenth of August. That ink cost me three years.",
                    "Tomás Ayala, impresor. Compuse los pasquines del Diez de Agosto. Esa tinta me costó tres años."),
                Jump(3, Tomas, TomasColor,
                    "Your blade is with the confiscated goods, past this block. Then the service corridor, the courtyard and the outer gate. The warden never leaves that gate.",
                    "Tu arma está con los objetos confiscados, pasando este bloque. Después, el corredor de servicio, el patio y la puerta exterior. El responsable de la salida nunca se aparta de esa puerta."));

            Create("Dialogue_PrisonerAbandoned",
                Last(Tomas, TomasColor, "Go. Remember our names when Quito is free.", "Vete. Recuerda nuestros nombres cuando Quito sea libre."));

            Create("Dialogue_ContactFreed", Contact(
                "They say half the prison walked out behind you. The royalists are chasing shadows down every street.",
                "Dicen que medio penal salió detrás de ti. Los realistas persiguen sombras por todas las calles."));
            Create("Dialogue_ContactAbandoned", Contact(
                "They say one man got out, alone. The others will pay for it unless we move fast.",
                "Dicen que salió un solo hombre. Los demás lo pagarán si no nos movemos rápido."));
        }

        private static DialogueLine[] Contact(string rumourEn, string rumourEs)
        {
            DialogueLine first = Line(Ines, InesColor, "Shut the door behind you. All of Quito woke to the prison bells.",
                "Cierra la puerta. Todo Quito amaneció con las campanas del penal.");
            first.raiseFlag = Flags.ContactReached;
            DialogueLine last = Last(Ines, InesColor, "You will have both. The patriots of Quito have been waiting for you.",
                "Tendrás las dos cosas. Los patriotas de Quito te estaban esperando.");
            last.raiseFlag = Flags.DemoComplete;
            return new[]
            {
                first,
                Line(Ines, InesColor, rumourEn, rumourEs),
                Line(Sombra, SombraColor, "I need a roof, and news from the north.", "Necesito un techo, y noticias del norte."),
                last
            };
        }

        private static void Create(string name, params DialogueLine[] lines)
        {
            Kit.CreateOnce<DialogueData>(Folder + name + ".asset", dialogue => Kit.Wire(dialogue, ("lines", lines)));
        }

        private static DialogueLine Line(LocalizedText speaker, Color color, string en, string es) => new DialogueLine
        {
            speaker = speaker,
            speakerColor = color,
            text = new LocalizedText(en, es)
        };

        private static DialogueLine Last(LocalizedText speaker, Color color, string en, string es)
        {
            DialogueLine line = Line(speaker, color, en, es);
            line.isLast = true;
            return line;
        }

        private static DialogueLine Jump(int nextLine, LocalizedText speaker, Color color, string en, string es)
        {
            DialogueLine line = Line(speaker, color, en, es);
            line.nextLine = nextLine;
            return line;
        }

        private static DialogueLine Choice(LocalizedText speaker, Color color, string en, string es, params DialogueOption[] options)
        {
            DialogueLine line = Line(speaker, color, en, es);
            line.options = new List<DialogueOption>(options);
            return line;
        }

        private static DialogueOption Option(DialogueDirection direction, string en, string es, int nextLine, string raiseFlag = "") => new DialogueOption
        {
            direction = direction,
            text = new LocalizedText(en, es),
            nextLine = nextLine,
            raiseFlag = raiseFlag
        };
    }
}
