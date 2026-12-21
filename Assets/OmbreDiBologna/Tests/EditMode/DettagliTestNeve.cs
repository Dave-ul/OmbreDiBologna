using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>Prove del passo D prima parte: file della neve, neve secondo la data e varianti storiche del 1507-1511.</summary>
    public class DettagliTestNeve
    {
        static string Dati(string file) => Path.Combine(Application.dataPath, "OmbreDiBologna", "Dati", file);

        static bool CeNeve(DataStorica data) => PeriodoNeve.CeNeve(data, LettoreNeve.Leggi(File.ReadAllText(Dati("neve-1506.tsv"))));

        /// <summary>
        /// La neve non arrivava mai nella build Web: i periodi si leggevano da Application.dataPath, che lì è un indirizzo.
        /// </summary>
        [Test]
        public void Runtime_NonLeggeMaiLaCartellaDelProgetto()
        {
            var cartella = Path.Combine(Application.dataPath, "OmbreDiBologna", "Runtime");
            var colpevoli = Directory.GetFiles(cartella, "*.cs", SearchOption.AllDirectories)
                .Where(f => File.ReadAllText(f).Contains("Application.dataPath")).Select(Path.GetFileName).ToList();
            Assert.IsEmpty(colpevoli, "nella build Application.dataPath non contiene i file dei dati");
        }

        [Test]
        public void NeveCitta_UsaIPeriodiSalvatiNelComponente()
        {
            var oggetto = new GameObject("Neve");
            var materiale = new Material(Shader.Find("Hidden/InternalErrorShader"));
            try
            {
                var neve = oggetto.AddComponent<NeveCitta>();
                neve.Imposta(materiale, materiale);
                neve.ImpostaPeriodi(File.ReadAllText(Dati("neve-1506.tsv")));
                var copia = Object.Instantiate(oggetto).GetComponent<NeveCitta>();
                copia.Applica(new DataStorica(1507, 1, 7));
                var conNeve = copia.Attiva;
                copia.Applica(new DataStorica(1507, 6, 1));
                var senzaNeve = copia.Attiva;
                Object.DestroyImmediate(copia.gameObject);
                Assert.IsTrue(conNeve, "7 gennaio 1507");
                Assert.IsFalse(senzaNeve, "1 giugno 1507");
                Assert.Throws<FormatException>(() => neve.ImpostaPeriodi(string.Empty));
            }
            finally
            {
                Object.DestroyImmediate(oggetto);
                Object.DestroyImmediate(materiale);
            }
        }

        [Test]
        public void FileNeve_DuePeriodiConLeFontiGiuste()
        {
            var intervalli = LettoreNeve.Leggi(File.ReadAllText(Dati("neve-1506.tsv")));
            Assert.AreEqual(2, intervalli.Count);
            Assert.AreEqual(new DataStorica(1507, 1, 1), intervalli[0].Dal);
            Assert.AreEqual(new DataStorica(1507, 1, 20), intervalli[0].Al);
            Assert.AreEqual("scelta del gioco", intervalli[0].Fonte);
            Assert.AreEqual(new DataStorica(1511, 12, 20), intervalli[1].Dal);
            Assert.AreEqual(new DataStorica(1512, 1, 15), intervalli[1].Al);
            Assert.AreEqual("scelta del gioco", intervalli[1].Fonte);
        }

        [Test]
        public void CeNeve_DateDelGioco()
        {
            Assert.IsTrue(CeNeve(new DataStorica(1507, 1, 7)));
            Assert.IsFalse(CeNeve(new DataStorica(1507, 6, 1)));
            Assert.IsTrue(CeNeve(new DataStorica(1511, 12, 30)));
            Assert.IsFalse(CeNeve(new DataStorica(1512, 1, 16)));
            Assert.IsFalse(CeNeve(new DataStorica(1508, 1, 10)));
            Assert.IsFalse(CeNeve(DataStorica.Nessuna));
        }

        [Test]
        public void LettoreNeve_FileRottoDaoErrore()
        {
            Assert.Throws<FormatException>(() => LettoreNeve.Leggi(""));
            Assert.Throws<FormatException>(() => LettoreNeve.Leggi("dal\tal\tfonte\n1507-01-01\t1507-01-20\tx\n"));
            Assert.Throws<FormatException>(() => LettoreNeve.Leggi(
                LettoreNeve.Intestazione + "\n1507-01-20\t1507-01-01\tx\ty\n"));
            Assert.Throws<FormatException>(() => LettoreNeve.Leggi(
                LettoreNeve.Intestazione + "\n1507-01-01\t1507-01-20\t\tnota\n"));
            Assert.Throws<FormatException>(() => LettoreNeve.Leggi(
                LettoreNeve.Intestazione + "\n1507-01-01\t1507-01-20\tx\ta\n1507-01-20\t1507-01-25\ty\tb\n"));
        }

        [Test]
        public void VariantiStoriche_NeveGuastoStatua()
        {
            var varianti = LettoreLuoghi.Varianti(File.ReadAllText(Dati("varianti-1506.tsv")));
            bool Attiva(string luogo, string variante, DataStorica data) =>
                varianti.Where(v => v.Luogo == luogo && v.Variante == variante).Any(v => v.Periodo.Comprende(data));

            var neve1507 = new DataStorica(1507, 1, 7);
            Assert.IsTrue(CeNeve(neve1507), "il 7 gennaio 1507 deve nevicare");
            Assert.IsTrue(Attiva("Palazzo Bentivoglio", "Palazzo", neve1507), "il 7 gennaio 1507 il palazzo è intero");
            Assert.IsFalse(Attiva("Palazzo Bentivoglio", "Guasto", neve1507));

            var giugno = new DataStorica(1507, 6, 1);
            Assert.IsFalse(CeNeve(giugno), "il 1 giugno 1507 non nevica");
            Assert.IsTrue(Attiva("Palazzo Bentivoglio", "Guasto", giugno), "il 1 giugno 1507 ci sono le macerie");
            Assert.IsFalse(Attiva("Palazzo Bentivoglio", "Palazzo", giugno));

            Assert.IsTrue(Attiva("San Petronio", "Statua di Giulio II", new DataStorica(1509, 1, 1)), "il 1 gennaio 1509 c'è la statua");

            var neve1511 = new DataStorica(1511, 12, 30);
            Assert.IsTrue(CeNeve(neve1511), "il 30 dicembre 1511 deve nevicare");
            Assert.IsFalse(Attiva("San Petronio", "Statua di Giulio II", neve1511), "il 30 dicembre 1511 la statua non c'è più");
        }
    }
}
