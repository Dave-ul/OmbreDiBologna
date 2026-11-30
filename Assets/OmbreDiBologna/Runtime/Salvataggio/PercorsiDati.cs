using System;
using System.IO;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Dove stanno i file del giocatore: il salvataggio e le opzioni. Di norma la cartella dei dati persistenti, ma
    /// l'argomento <c>-cartella-dati &lt;percorso&gt;</c> la sostituisce all'avvio: le prove in Play lavorano in una cartella
    /// temporanea e non toccano la partita vera.
    /// </summary>
    public static class PercorsiDati
    {
        public const string ArgomentoCartella = "-cartella-dati";

        static string cartella = CartellaDagliArgomenti() ?? Application.persistentDataPath;

        public static string Cartella
        {
            get => cartella;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("la cartella dei dati non può essere vuota", nameof(value));
                cartella = value;
            }
        }

        public static string Salvataggio => Path.Combine(cartella, FileSalvataggio.NomeFile);
        public static string Opzioni => Path.Combine(cartella, FileOpzioni.NomeFile);

        /// <summary>Torna alla cartella dei dati persistenti del gioco.</summary>
        public static void Ripristina() => cartella = Application.persistentDataPath;

        static string CartellaDagliArgomenti()
        {
            var argomenti = Environment.GetCommandLineArgs();
            for (var i = 0; i + 1 < argomenti.Length; i++)
                if (argomenti[i] == ArgomentoCartella && !string.IsNullOrWhiteSpace(argomenti[i + 1]))
                    return argomenti[i + 1];
            return null;
        }
    }
}
