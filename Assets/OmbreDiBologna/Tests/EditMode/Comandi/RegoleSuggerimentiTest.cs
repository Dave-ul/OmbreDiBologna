using System;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I suggerimenti in scena: si comincia dal movimento solo dopo qualche secondo, ogni condizione propone le sue abilità
    /// e le già viste non tornano; con un dialogo a scelte o la pausa aperta non esce niente.
    /// </summary>
    public class RegoleSuggerimentiTest
    {
        static readonly Func<Abilita, bool> NienteVisto = _ => false;

        static SituazioneSuggerimenti Situazione() => new();

        [Test]
        public void AppenaIniziato_NonDiceNiente()
        {
            Assert.AreEqual(Abilita.Nessuna, RegoleSuggerimenti.PrimaNonVista(Situazione(), NienteVisto));
        }

        [Test]
        public void DopoQualcheSecondo_InsegnaAMuoversiEPoiAGuardarsi()
        {
            var situazione = Situazione();
            situazione.SecondiDallInizio = RegoleSuggerimenti.AttesaIniziale;

            Assert.AreEqual(Abilita.Muoversi, RegoleSuggerimenti.PrimaNonVista(situazione, NienteVisto));
            Assert.AreEqual(Abilita.Guardarsi,
                RegoleSuggerimenti.PrimaNonVista(situazione, a => a == Abilita.Muoversi));
            Assert.AreEqual(Abilita.Nessuna,
                RegoleSuggerimenti.PrimaNonVista(situazione, a => a is Abilita.Muoversi or Abilita.Guardarsi));
        }

        [Test]
        public void SulTetto_ComunquePrimaMuoversiEGuardarsi()
        {
            var situazione = Situazione();
            situazione.SopraUnTetto = true;
            situazione.DavantiAOstacolo = true;

            Assert.AreEqual(Abilita.Nessuna, RegoleSuggerimenti.PrimaNonVista(situazione, NienteVisto),
                "nei primi secondi non esce niente, nemmeno la corsa libera");
            situazione.SecondiDallInizio = RegoleSuggerimenti.AttesaIniziale;
            Assert.AreEqual(Abilita.Muoversi, RegoleSuggerimenti.PrimaNonVista(situazione, NienteVisto));
            Assert.AreEqual(Abilita.Guardarsi,
                RegoleSuggerimenti.PrimaNonVista(situazione, a => a == Abilita.Muoversi));
            var visti = new System.Collections.Generic.HashSet<Abilita> { Abilita.Muoversi, Abilita.Guardarsi };
            Assert.AreEqual(Abilita.CorsaLibera, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains));
            visti.Add(Abilita.CorsaLibera);
            Assert.AreEqual(Abilita.Salto, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains));
        }

        [Test]
        public void ObiettivoAscoltaOSegui_DiceAccovacciata()
        {
            var situazione = Situazione();
            situazione.SecondiDallInizio = 30f;
            situazione.ObiettivoFurtivo = true;
            situazione.NascondiglioVicino = true;
            var visti = new System.Collections.Generic.HashSet<Abilita> { Abilita.Muoversi, Abilita.Guardarsi };

            Assert.AreEqual(Abilita.Accovacciata, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains),
                "prima che serva, non dopo che la guardia ha visto");
            visti.Add(Abilita.Accovacciata);
            Assert.AreEqual(Abilita.Nascondersi, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains));
        }

        [Test]
        public void SulTettoConNascondiglioVicino_PrimaCorsaLiberaESalto()
        {
            var situazione = Situazione();
            situazione.SecondiDallInizio = 14f;
            situazione.NascondiglioVicino = true;
            situazione.SopraUnTetto = true;
            var visti = new System.Collections.Generic.HashSet<Abilita> { Abilita.Muoversi, Abilita.Guardarsi };

            Assert.AreEqual(Abilita.CorsaLibera, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains));
            visti.Add(Abilita.CorsaLibera);
            Assert.AreEqual(Abilita.Salto, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains));
            visti.Add(Abilita.Salto);
            Assert.AreEqual(Abilita.Accovacciata, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains));
        }

        [Test]
        public void SulTettoConGuardiaSospettosa_PrimaAccovacciata()
        {
            var situazione = Situazione();
            situazione.SecondiDallInizio = 14f;
            situazione.GuardiaSospettosa = true;
            situazione.SopraUnTetto = true;
            var visti = new System.Collections.Generic.HashSet<Abilita> { Abilita.Muoversi, Abilita.Guardarsi };

            Assert.AreEqual(Abilita.Accovacciata, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains));
        }

        [Test]
        public void Attrezzi_SoloDallaQuartaMissioneOSottoCacciaConLaScorta()
        {
            var situazione = Situazione();
            situazione.SecondiDallInizio = 30f;
            situazione.ScortaNonVuota = true;
            var visti = new System.Collections.Generic.HashSet<Abilita> { Abilita.Muoversi, Abilita.Guardarsi };

            Assert.AreEqual(Abilita.Nessuna, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains),
                "nella missione 1 gli attrezzi non servono ancora");
            situazione.MissioneConAttrezzi = true;
            Assert.AreEqual(Abilita.Attrezzi, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains));
        }

        [Test]
        public void Attrezzi_ConUnaGuardiaInCaccia_ServonoAnchePrima()
        {
            var situazione = Situazione();
            situazione.SecondiDallInizio = 30f;
            situazione.ScortaNonVuota = true;
            situazione.GuardiaInCaccia = true;
            var visti = new System.Collections.Generic.HashSet<Abilita>
            {
                Abilita.Muoversi, Abilita.Guardarsi, Abilita.Attacco, Abilita.Parata, Abilita.Schivata,
            };

            Assert.AreEqual(Abilita.Attrezzi, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains));
        }

        [Test]
        public void SulTetto_DiceCorsaLiberaESalto()
        {
            var situazione = Situazione();
            situazione.SecondiDallInizio = 30f;
            situazione.SopraUnTetto = true;
            var visti = new System.Collections.Generic.HashSet<Abilita> { Abilita.Muoversi, Abilita.Guardarsi };

            Assert.AreEqual(Abilita.CorsaLibera, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains));
            visti.Add(Abilita.CorsaLibera);
            Assert.AreEqual(Abilita.Salto, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains));
        }

        [Test]
        public void GuardiaInCaccia_DiceAttaccoParataESchivata()
        {
            var situazione = Situazione();
            situazione.SecondiDallInizio = 30f;
            situazione.GuardiaInCaccia = true;
            var visti = new System.Collections.Generic.HashSet<Abilita> { Abilita.Muoversi, Abilita.Guardarsi };

            Assert.AreEqual(Abilita.Attacco, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains));
            visti.Add(Abilita.Attacco);
            Assert.AreEqual(Abilita.Parata, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains));
            visti.Add(Abilita.Parata);
            Assert.AreEqual(Abilita.Schivata, RegoleSuggerimenti.PrimaNonVista(situazione, visti.Contains));
        }

        [Test]
        public void Acqua_ChiedeIlNuotoPrimaDelResto()
        {
            var situazione = Situazione();
            situazione.SecondiDallInizio = 30f;
            situazione.InAcqua = true;
            situazione.SopraUnTetto = true;

            Assert.AreEqual(Abilita.Nuoto, RegoleSuggerimenti.PrimaNonVista(situazione,
                a => a is Abilita.Muoversi or Abilita.Guardarsi));
        }

        [Test]
        public void Mappa_DopoUnaTorreOSenzaTorriDopoUnMinuto()
        {
            var situazione = Situazione();
            situazione.SecondiDallInizio = 10f;
            situazione.TorreScoperta = true;
            Assert.AreEqual(Abilita.Mappa, RegoleSuggerimenti.PrimaNonVista(situazione,
                a => a is Abilita.Muoversi or Abilita.Guardarsi));

            situazione.TorreScoperta = false;
            situazione.SecondiDallInizio = RegoleSuggerimenti.AttesaMappa;
            Assert.AreEqual(Abilita.Mappa, RegoleSuggerimenti.PrimaNonVista(situazione,
                a => a is Abilita.Muoversi or Abilita.Guardarsi));
        }

        [Test]
        public void ConLaPausaOUnDialogoAFette_NonEsceNiente()
        {
            var situazione = Situazione();
            situazione.SecondiDallInizio = 30f;
            situazione.SopraUnTetto = true;
            situazione.Fermo = true;

            Assert.AreEqual(Abilita.Nessuna, RegoleSuggerimenti.PrimaNonVista(situazione, NienteVisto));
        }

        [Test]
        public void TuttoGiaVisto_NonProponeNiente()
        {
            var situazione = Situazione();
            situazione.SecondiDallInizio = 30f;
            situazione.SopraUnTetto = true;
            situazione.InterazioneAVicino = true;

            Assert.AreEqual(Abilita.Nessuna, RegoleSuggerimenti.PrimaNonVista(situazione, _ => true));
        }
    }
}
