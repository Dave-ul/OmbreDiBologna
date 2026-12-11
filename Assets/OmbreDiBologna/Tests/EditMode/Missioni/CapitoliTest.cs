using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// I capitoli: le missioni si sbloccano in ordine, senza salvataggio c'è solo la prima, "sblocca tutto" le dà tutte, e
    /// rigiocare un capitolo vecchio non ri-blocca quelli dopo.
    /// </summary>
    public class CapitoliTest
    {
        static DatiSalvataggio Salvataggio(string missione)
        {
            var dati = new DatiSalvataggio();
            if (missione != null) dati.MissioneId = missione;
            return dati;
        }

        static string[] Attese(int quante) => MissioniDelGioco.Ordine.Take(quante).ToArray();

        [Test]
        public void SenzaSalvataggio_SoloLaPrima()
        {
            var sbloccate = Capitoli.Sbloccate(null, false);

            CollectionAssert.AreEqual(new[] { MissioniDelGioco.IdIlBando }, sbloccate);
        }

        [Test]
        public void SalvataggioVuoto_SoloLaPrima()
        {
            var sbloccate = Capitoli.Sbloccate(new DatiSalvataggio(), false);

            CollectionAssert.AreEqual(new[] { MissioniDelGioco.IdIlBando }, sbloccate);
        }

        [Test]
        public void SbloccaTutto_LeDaTutteInOrdine()
        {
            var sbloccate = Capitoli.Sbloccate(new DatiSalvataggio(), true);

            CollectionAssert.AreEqual(MissioniDelGioco.Ordine, sbloccate);
        }

        [Test]
        public void ConLaMissioneInCorso_SbloccaFinoAQuella()
        {
            var sbloccate = Capitoli.Sbloccate(Salvataggio(MissioniDelGioco.IdIlGuasto), false);

            CollectionAssert.AreEqual(Attese(5), sbloccate);
        }

        [Test]
        public void IlCampoSalvato_AggiungeLeMissioniScelte()
        {
            var dati = Salvataggio(MissioniDelGioco.IdLaNotteDellaFuga);
            dati.MissioniSbloccate.Add(MissioniDelGioco.IdIlRitornoStatua);

            var sbloccate = Capitoli.Sbloccate(dati, false);

            CollectionAssert.AreEqual(
                new[]
                {
                    MissioniDelGioco.IdIlBando, MissioniDelGioco.IdLaNotteDellaFuga,
                    MissioniDelGioco.IdIlRitornoStatua,
                }, sbloccate, "restano nell'ordine di gioco, non in quello del file");
        }

        [Test]
        public void MissioneSconosciuta_NonSbloccaNiente()
        {
            var dati = Salvataggio("missione-inventata");

            var sbloccate = Capitoli.Sbloccate(dati, false);

            CollectionAssert.AreEqual(new[] { MissioniDelGioco.IdIlBando }, sbloccate);
        }

        [Test]
        public void Sblocca_AggiungeAncheLePrecedenti_SenzaDoppioni()
        {
            var dati = new DatiSalvataggio();

            Assert.IsTrue(Capitoli.Sblocca(dati, MissioniDelGioco.IdIlGuasto));
            Assert.IsFalse(Capitoli.Sblocca(dati, MissioniDelGioco.IdIlGuasto), "il secondo giro non aggiunge niente");
            CollectionAssert.AreEqual(Attese(5), dati.MissioniSbloccate);
        }

        [Test]
        public void RigiocareUnCapitoloVecchio_NonToglieINuovi()
        {
            var dati = new DatiSalvataggio();
            Capitoli.Sblocca(dati, MissioniDelGioco.IdIlRitornoRocca);

            Capitoli.Sblocca(dati, MissioniDelGioco.IdLaNotteDellaFuga);

            CollectionAssert.AreEqual(Attese(7), dati.MissioniSbloccate,
                "i capitoli sbloccati non si richiudono mai");
        }

        [Test]
        public void IdSconosciutoOVuoto_Ignorato()
        {
            var dati = new DatiSalvataggio();

            Assert.IsFalse(Capitoli.Sblocca(dati, "missione-inventata"));
            Assert.IsFalse(Capitoli.Sblocca(dati, ""));
            Assert.IsFalse(Capitoli.Sblocca(dati, null));
            Assert.IsFalse(Capitoli.Sblocca(null, MissioniDelGioco.IdIlBando));
            Assert.IsEmpty(dati.MissioniSbloccate);
        }

        [Test]
        public void IndiceDiPartenza_DalMenu_ParteDaZeroAncheAMeta()
        {
            var dati = Salvataggio(MissioniDelGioco.IdIlGuasto);
            dati.IndiceObiettivo = 3;

            Assert.AreEqual(0, Capitoli.IndiceDiPartenza(dati, MissioniDelGioco.IdIlGuasto, true),
                "il capitolo scelto dal menu riparte dal principio");
        }

        [Test]
        public void IndiceDiPartenza_SenzaDallInizio_RiprendeIlSalvatoDellaStessaMissione()
        {
            var dati = Salvataggio(MissioniDelGioco.IdIlGuasto);
            dati.IndiceObiettivo = 3;

            Assert.AreEqual(3, Capitoli.IndiceDiPartenza(dati, MissioniDelGioco.IdIlGuasto, false));
            Assert.AreEqual(0, Capitoli.IndiceDiPartenza(dati, MissioniDelGioco.IdEpilogo, false),
                "il salvataggio di un'altra missione non conta");
            Assert.AreEqual(0, Capitoli.IndiceDiPartenza(null, MissioniDelGioco.IdIlGuasto, false));
        }

        [Test]
        public void TitoloEData_VengonoDallaMissione()
        {
            Assert.AreEqual("Il bando", Capitoli.Titolo(MissioniDelGioco.IdIlBando));
            Assert.AreEqual("La notte della fuga", Capitoli.Titolo(MissioniDelGioco.IdLaNotteDellaFuga));
            Assert.AreEqual("1 novembre 1506", Capitoli.Data(MissioniDelGioco.IdLaNotteDellaFuga));
            Assert.IsNotEmpty(Capitoli.Titolo(MissioniDelGioco.IdIlRitornoStatua), "la 7 ha due parti, ognuna il suo titolo");
            Assert.AreEqual("", Capitoli.Titolo("missione-inventata"));
            Assert.AreEqual("", Capitoli.Data("missione-inventata"));
        }

        [Test]
        public void OgniCapitolo_HaTitoloEData()
        {
            foreach (var id in MissioniDelGioco.Ordine)
            {
                Assert.IsNotEmpty(Capitoli.Titolo(id), $"capitolo {id} senza titolo");
                Assert.IsNotEmpty(Capitoli.Data(id), $"capitolo {id} senza data");
            }
        }

        [Test]
        public void Sbloccata_DiceSeUnCapitoloSiPuoScegliere()
        {
            var dati = Salvataggio(MissioniDelGioco.IdLIngressoDelPapa);
            var sbloccate = new HashSet<string>(Capitoli.Sbloccate(dati, false));

            Assert.IsTrue(sbloccate.Contains(MissioniDelGioco.IdLIngressoDelPapa));
            Assert.IsFalse(sbloccate.Contains(MissioniDelGioco.IdIlGuasto));
            Assert.IsTrue(new HashSet<string>(Capitoli.Sbloccate(dati, true)).Contains(MissioniDelGioco.IdEpilogo));
        }
    }
}
