using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Una pianta finta dentro mura quadrate di 400 m: un isolato vicino al centro, uno vicino alle mura, uno stretto
    /// e uno minuscolo. Le vie larghe 6 m tranne dove serve altro.
    /// </summary>
    public class DisposizioneBolognaTest
    {
        const float MetaCitta = 200f;
        const string Porticata = "Strada Maggiore";
        const string Qualunque = "Via Qualunque";

        ConfigCitta citta;
        ConfigIsolati config;
        ConfigAltezze configAltezze;
        AltezzeCase altezze;
        PiantaStorica pianta;
        readonly List<TorreSullaPianta> torri = new();
        readonly List<ConventoSullaPianta> conventi = new();

        static List<Vector2> Rettangolo(float x0, float y0, float x1, float y1) => new() { new(x0, y0), new(x1, y0), new(x1, y1), new(x0, y1) };

        static readonly List<Vector2> Centro = Rettangolo(20, 10, 100, 80);
        static readonly List<Vector2> VersoLeMura = Rettangolo(110, -40, 190, 30);
        static readonly List<Vector2> Stretto = Rettangolo(-100, -150, -74, -30);
        static readonly List<Vector2> Minuscolo = Rettangolo(-150, 100, -138, 112);

        [SetUp]
        public void Prepara()
        {
            citta = ScriptableObject.CreateInstance<ConfigCitta>();
            config = ScriptableObject.CreateInstance<ConfigIsolati>();
            config.SogliaOrti = 1f;
            configAltezze = AltezzeDiProva.Config();
            altezze = AltezzeDiProva.Case(configAltezze);
            altezze.Applica(citta);
            torri.Clear();
            conventi.Clear();
            pianta = new PiantaStorica { Confine = Rettangolo(-MetaCitta, -MetaCitta, MetaCitta, MetaCitta) };
            pianta.Strade.Add(new TracciatoPianta { Nome = Porticata, Larghezza = 6f, Punti = { new(0, 10), new(200, 10) } });
            pianta.Strade.Add(new TracciatoPianta { Nome = Qualunque, Larghezza = 6f, Punti = { new(0, 0), new(1, 1) } });
            Isolato(Centro, Porticata, Qualunque, Qualunque, Qualunque);
            Isolato(VersoLeMura, Qualunque, Qualunque, Qualunque, Qualunque);
            Isolato(Stretto, Qualunque, Qualunque, Qualunque, Qualunque);
            Isolato(Minuscolo, Qualunque, Qualunque, Qualunque, Qualunque);
        }

        [TearDown]
        public void Pulisci()
        {
            Object.DestroyImmediate(citta);
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(configAltezze);
        }

        void Isolato(List<Vector2> contorno, params string[] nomi) =>
            pianta.Isolati.Add(new IsolatoPianta { Contorno = contorno, NomiLati = nomi.ToList() });

        CittaStorica Disponi() => DisposizioneBologna.Disponi(pianta, citta, config, altezze, configAltezze, torri, conventi);

        static IsolatoCostruito Di(CittaStorica esito, List<Vector2> contorno) =>
            esito.Isolati.Single(i => Geometria2D.Contiene(contorno, i.Centro));

        static List<Vector2> Ristretto(List<Vector2> poligono)
        {
            var centro = Geometria2D.Baricentro(poligono);
            return poligono.Select(p => Vector2.Lerp(centro, p, 0.98f)).ToList();
        }

        static List<List<Vector2>> Pezzi(IsolatoCostruito isolato) =>
            isolato.Case.Select(c => c.ImprontaSullaPianta()).Concat(isolato.Angoli.Select(a => a.Contorno)).ToList();

        static void NessunaSovrapposizione(IsolatoCostruito isolato)
        {
            var pezzi = Pezzi(isolato).Select(Ristretto).ToList();
            for (var i = 0; i < pezzi.Count; i++)
            for (var j = i + 1; j < pezzi.Count; j++)
                Assert.IsFalse(Facciate.SiSovrappongono(pezzi[i], pezzi[j]), $"isolato {isolato.Indice}: pezzi {i} e {j} si sovrappongono");
        }

        [Test]
        public void LeCaseNonSiSovrappongonoEStannoDentroLIsolato()
        {
            var esito = Disponi();
            foreach (var contorno in new[] { Centro, VersoLeMura, Stretto })
            {
                var isolato = Di(esito, contorno);
                Assert.AreEqual(TipoIsolato.Case, isolato.Tipo);
                Assert.IsNotEmpty(isolato.Case);
                NessunaSovrapposizione(isolato);
                foreach (var pezzo in Pezzi(isolato))
                foreach (var p in pezzo)
                    Assert.IsTrue(Geometria2D.Contiene(contorno, Vector2.Lerp(Geometria2D.Baricentro(pezzo), p, 0.99f)));
            }
        }

        [Test]
        public void GliIngombri_TolgonoLeCaseCheToccano()
        {
            var ingombro = Rettangolo(40, 5, 60, 25);
            Assert.IsTrue(Pezzi(Di(Disponi(), Centro)).Any(p => Facciate.SiSovrappongono(p, ingombro)), "senza ingombro lì ci sono case");
            var esito = DisposizioneBologna.Disponi(pianta, citta, config, altezze, configAltezze, torri, conventi, new List<List<Vector2>> { ingombro });
            var isolato = Di(esito, Centro);
            Assert.IsFalse(Pezzi(isolato).Any(p => Facciate.SiSovrappongono(p, ingombro)));
            Assert.IsNotEmpty(isolato.Case, "le altre case restano");
        }

        [Test]
        public void LaFacciataStaAMezzaStradaDalContorno()
        {
            var isolato = Di(Disponi(), Centro);
            Assert.AreEqual(Rettangolo(23, 13, 97, 77), isolato.Facciata);
        }

        [Test]
        public void IPorticiSoloSulleStradeDellElenco()
        {
            var isolato = Di(Disponi(), Centro);
            var sullaPorticata = isolato.Case.Where(c => Mathf.Abs(c.Origine.z - 13f) < 0.01f).ToList();
            Assert.IsNotEmpty(sullaPorticata);
            Assert.IsTrue(sullaPorticata.All(c => c.Portico));
            Assert.IsTrue(isolato.Case.Except(sullaPorticata).All(c => !c.Portico));
        }

        [Test]
        public void LottiPiuLarghiEPianiPiuBassiVersoLeMura()
        {
            var esito = Disponi();
            var centro = Di(esito, Centro).Case;
            var mura = Di(esito, VersoLeMura).Case;
            Assert.Greater(mura.Average(c => c.Larghezza), centro.Average(c => c.Larghezza) + 1f);
            Assert.Less(mura.Average(c => c.Piani), centro.Average(c => c.Piani));
            Assert.That(centro.Select(c => c.Larghezza), Is.All.InRange(config.LottiCentro.x, config.LottiMura.y));
        }

        [Test]
        public void UnIsolatoStrettoHaCaseMenoProfonde()
        {
            var isolato = Di(Disponi(), Stretto);
            Assert.Less(isolato.Profondita, citta.ProfonditaCase);
            Assert.GreaterOrEqual(isolato.Profondita, config.ProfonditaMinima);
            Assert.That(isolato.Case.Select(c => c.Profondita), Is.All.EqualTo(isolato.Profondita));
        }

        [Test]
        public void UnIsolatoMinuscoloDiventaUnBloccoUnico()
        {
            var isolato = Di(Disponi(), Minuscolo);
            Assert.AreEqual(TipoIsolato.Massa, isolato.Tipo);
            Assert.IsEmpty(isolato.Case);
        }

        [Test]
        public void IlConventoHaMuroDiCintaEChiostro()
        {
            conventi.Add(new ConventoSullaPianta { Nome = "San Prova", Punto = new Vector2(150, 0), Chiostro = true });
            var isolato = Di(Disponi(), VersoLeMura);
            Assert.AreEqual(TipoIsolato.Convento, isolato.Tipo);
            Assert.AreEqual("San Prova", isolato.Convento);
            Assert.IsNotEmpty(isolato.Case, "il chiostro");
            Assert.IsTrue(isolato.Case.All(c => c.Portico && c.Piani == altezze.PianiChiostro));
            var muro = isolato.Muri.Sum(m => Vector2.Distance(m.A, m.B));
            Assert.Greater(muro, 0.8f * 4f * 64f, "il recinto gira attorno a quasi tutto l'isolato");
            NessunaSovrapposizione(isolato);
        }

        [Test]
        public void UnConventoSenzaChiostroHaSoloIlRecinto()
        {
            conventi.Add(new ConventoSullaPianta { Nome = "San Prova", Punto = new Vector2(150, 0), Chiostro = false });
            var isolato = Di(Disponi(), VersoLeMura);
            Assert.AreEqual(TipoIsolato.Convento, isolato.Tipo);
            Assert.IsEmpty(isolato.Case);
            Assert.IsNotEmpty(isolato.Muri);
        }

        [Test]
        public void GliOrtiTengonoPocheCaseEIlMuro()
        {
            config.SogliaOrti = 0.5f;
            config.ProbabilitaOrto = 1f;
            var esito = Disponi();
            var orto = Di(esito, VersoLeMura);
            Assert.AreEqual(TipoIsolato.Orto, orto.Tipo);
            Assert.AreEqual(TipoIsolato.Case, Di(esito, Centro).Tipo, "il centro resta costruito");
            Assert.IsNotEmpty(orto.Case);
            Assert.IsNotEmpty(orto.Muri);
            config.SogliaOrti = 1f;
            var pieno = Di(Disponi(), VersoLeMura);
            Assert.Less(orto.Case.Count, pieno.Case.Count * 0.6f);
        }

        [Test]
        public void LaTorrePrendeIlPostoDelleCaseEGuardaLaStrada()
        {
            torri.Add(new TorreSullaPianta { Nome = "Torre di Prova", Punto = new Vector2(60, 17), Altezza = 40f, Lato = 7f });
            var isolato = Di(Disponi(), Centro);
            var torre = isolato.Torri.Single();
            var resto = Mathf.Repeat(torre.Imbardata, 90f);
            Assert.Less(Mathf.Min(resto, 90f - resto), 1e-3f, "le facce seguono la via");
            Assert.AreEqual(40f, torre.Altezza, 1e-4f, "l'altezza della riga, a grandezza vera");
            foreach (var pezzo in Pezzi(isolato)) Assert.IsFalse(Facciate.SiSovrappongono(Ristretto(pezzo), torre.Impronta));
        }

        [Test]
        public void UnaTorreFuoriDagliIsolatiSiSegnala()
        {
            torri.Add(new TorreSullaPianta { Nome = "Torre nel vuoto", Punto = new Vector2(0, -190), Altezza = 20f, Lato = 7f });
            CollectionAssert.Contains(Disponi().TorriFuori, "Torre nel vuoto");
        }

        [Test]
        public void NienteCaseSullaPiazzaChiusaNellIsolato()
        {
            var buco = Rettangolo(50, 13, 64, 30);
            pianta.Isolati[0].Buchi.Add(buco);
            var isolato = Di(Disponi(), Centro);
            foreach (var pezzo in Pezzi(isolato)) Assert.IsFalse(Facciate.SiSovrappongono(Ristretto(pezzo), buco));
        }

        [Test]
        public void NienteCaseSulCanaleScoperto()
        {
            pianta.Canali.Add(new TracciatoPianta { Nome = "Canale", Punti = { new(60, -10), new(60, 100) } });
            pianta.Canali.Add(new TracciatoPianta { Nome = "Coperto", Coperto = true, Punti = { new(150, -60), new(150, 60) } });
            var esito = Disponi();
            foreach (var pezzo in Pezzi(Di(esito, Centro)))
                Assert.GreaterOrEqual(Facciate.Distanza(pezzo, new Vector2(60, -10), new Vector2(60, 100)), config.MargineCanale - 1e-3f);
            var coperto = Di(esito, VersoLeMura).Case;
            Assert.IsTrue(coperto.Any(c => Facciate.Distanza(c.ImprontaSullaPianta(), new Vector2(150, -60), new Vector2(150, 60)) < 1e-3f));
        }

        [Test]
        public void StessoSemeStessaCitta()
        {
            var prima = Disponi().Isolati.SelectMany(i => i.Case).Select(c => (c.Origine, c.Larghezza, c.Piani, c.Tinta)).ToList();
            var dopo = Disponi().Isolati.SelectMany(i => i.Case).Select(c => (c.Origine, c.Larghezza, c.Piani, c.Tinta)).ToList();
            CollectionAssert.AreEqual(prima, dopo);
        }

        [Test]
        public void GliAngoliHannoAltezzaETinta()
        {
            var isolato = Di(Disponi(), Centro);
            Assert.AreEqual(4, isolato.Angoli.Count);
            foreach (var angolo in isolato.Angoli)
            {
                var intervallo = altezze.Intervallo(angolo.Zona);
                Assert.That(angolo.Piani, Is.InRange(intervallo.x, intervallo.y), "i piani della zona in cui sta");
                Assert.AreEqual(altezze.Facciata(angolo.Piani), angolo.AltezzaFacciata, 1e-4f);
                Assert.That(angolo.Tinta, Is.InRange(0, citta.Tinte.Length - 1));
            }
        }

        [Test]
        public void LeCaseSullaStradaMaggiore_SonoDellaZonaDelleStradeMaggiori()
        {
            var isolato = Di(Disponi(), Centro);
            var sullaStrada = isolato.Case.Where(c => Mathf.Abs(c.Origine.z - 13f) < 0.01f).ToList();
            Assert.IsNotEmpty(sullaStrada);
            Assert.IsTrue(sullaStrada.All(c => c.Zona == ZonaAltezza.StradeMaggiori));
            Assert.IsTrue(isolato.Case.Except(sullaStrada).All(c => c.Zona == ZonaAltezza.Centro));
        }

        [Test]
        public void VicinoAlleMuraECanali_LeZoneCambianoIPiani()
        {
            pianta.Canali.Add(new TracciatoPianta { Nome = "Canale", Punti = { new(60, -10), new(60, 100) } });
            var esito = Disponi();
            var mura = Di(esito, VersoLeMura).Case.Where(c => c.Origine.x > 180f).ToList();
            Assert.IsNotEmpty(mura);
            Assert.IsTrue(mura.All(c => c.Zona == ZonaAltezza.Mura));
            Assert.IsTrue(mura.All(c => c.Piani == altezze.PianiMassimi(ZonaAltezza.Mura)), "vicino alle mura due piani");
            var canale = Di(esito, Centro).Case.Where(c => Mathf.Abs(c.Origine.x - 60f) < configAltezze.DistanzaCanale - 1f && c.Origine.z > 20f).ToList();
            Assert.IsNotEmpty(canale);
            Assert.IsTrue(canale.All(c => c.Zona == ZonaAltezza.Canali));
        }

        [Test]
        public void OgniCasaEAltaComeDiconoIPianiELaTabella()
        {
            var case_ = Disponi().Isolati.SelectMany(i => i.Case).ToList();
            Assert.IsNotEmpty(case_);
            foreach (var casa in case_)
            {
                var intervallo = altezze.Intervallo(casa.Zona);
                Assert.That(casa.Piani, Is.InRange(intervallo.x, intervallo.y));
                Assert.AreEqual(altezze.Facciata(casa.Piani), casa.AltezzaFacciata, 1e-4f);
            }
        }

        [Test]
        public void SenzaLeAltezzeNellaConfigurazioneDelleCase_NonDispone()
        {
            citta.AltezzaPortico = 4.2f;
            var errore = Assert.Throws<System.ArgumentException>(() => Disponi());
            StringAssert.Contains("AltezzeCase.Applica", errore.Message);
        }
    }
}
