using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I caratteri del preriscaldamento del font: devono coprire ogni lettera, cifra e segno dei testi veri, se no il
    /// primo testo che ne usa uno nuovo torna a fermare un fotogramma nella build Web.
    /// </summary>
    public class CaratteriHudTest
    {
        static string CartellaDialoghi => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", "Dialoghi");

        [Test]
        public void HaLettereCifreEAccenti()
        {
            foreach (var carattere in "abcxyzABCXYZ0123456789àèéìòùç")
                StringAssert.Contains(carattere.ToString(), CaratteriHud.Tutti, $"manca {carattere}");
        }

        [Test]
        public void CopreTuttiIDialoghi()
        {
            var mancanti = new SortedSet<char>();
            foreach (var percorso in Directory.GetFiles(CartellaDialoghi, "*.json", SearchOption.TopDirectoryOnly))
            {
                var dialogo = LettoreDialoghi.Leggi(File.ReadAllText(percorso));
                AggiungiMancanti(dialogo, mancanti);
            }
            CollectionAssert.IsEmpty(mancanti, "caratteri dei dialoghi fuori da CaratteriHud.Tutti");
        }

        [Test]
        public void CopreTutteLeMissioni()
        {
            var mancanti = new SortedSet<char>();
            foreach (var id in MissioniDelGioco.Ordine)
            {
                var missione = MissioniDelGioco.PerId(id);
                try
                {
                    AggiungiMancanti(missione.Titolo, mancanti);
                    foreach (var obiettivo in missione.Obiettivi)
                    {
                        if (obiettivo == null) continue;
                        AggiungiMancanti(obiettivo.Descrizione, mancanti);
                    }
                }
                finally
                {
                    Object.DestroyImmediate(missione);
                }
            }
            CollectionAssert.IsEmpty(mancanti, "caratteri delle missioni fuori da CaratteriHud.Tutti");
        }

        static void AggiungiMancanti(Dialogo dialogo, ISet<char> mancanti)
        {
            foreach (var nodo in dialogo.Nodi)
            {
                AggiungiMancanti(nodo.Testo, mancanti);
                foreach (var scelta in nodo.Scelte) AggiungiMancanti(scelta.Testo, mancanti);
            }
            foreach (var nome in dialogo.Personaggi.Values) AggiungiMancanti(nome, mancanti);
        }

        static void AggiungiMancanti(string testo, ISet<char> mancanti)
        {
            if (string.IsNullOrEmpty(testo)) return;
            foreach (var carattere in testo)
                if (!CaratteriHud.Tutti.Contains(carattere)) mancanti.Add(carattere);
        }
    }
}
