using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Prove sulla scelta dello stile delle case: determinismo, varietà, sostegni del tratto e configurazione.</summary>
    public class DettagliTestStile
    {
        ConfigCitta citta;
        ConfigDettagli config;

        [SetUp]
        public void Prepara()
        {
            citta = ScriptableObject.CreateInstance<ConfigCitta>();
            config = ConfigDettagli.Predefinita();
        }

        [TearDown]
        public void Pulisci()
        {
            Object.DestroyImmediate(citta);
            Object.DestroyImmediate(config);
        }

        [Test]
        public void ConfigPredefinita_NonHaErrori()
        {
            Assert.IsEmpty(config.Errori());
            Assert.AreEqual(70f, config.DistanzaDettagli, 1e-4f);
            Assert.AreEqual(60f, config.LatoCella, 1e-4f);
            Assert.AreEqual(490, config.TriangoliPerCasa);
            Assert.AreEqual(240, config.TriangoliDettagli);
            Assert.AreEqual(400, config.TriangoliDettagliMassimo);
            Assert.AreEqual(0.6f, config.SporgenzaMassima, 1e-4f);
        }

        [Test]
        public void ConfigErrata_VieneRifiutata()
        {
            var casi = new List<System.Action<ConfigDettagli>>
            {
                c => c.ProbabilitaMattoneAVista = -0.1f,
                c => c.ProbabilitaBottega = 1.5f,
                c => c.DistanzaDettagli = 0f,
                c => c.LatoCella = -1f,
                c => c.TriangoliDettagli = 0,
                c => c.TriangoliDettagliMassimo = 100,
                c => c.SegmentiArchivolto = 2,
                c => c.ProfonditaBanco = 0.8f,
                c => c.SporgenzaInsegna = 0.9f,
                c => c.AltezzaInsegnaMinima = 1.9f,
                c => c.SporgenzaSporto = 1f,
            };
            foreach (var rompi in casi)
            {
                var copia = ConfigDettagli.Predefinita();
                try
                {
                    rompi(copia);
                    Assert.IsNotEmpty(copia.Errori(), "config accettata nonostante il valore errato");
                }
                finally
                {
                    Object.DestroyImmediate(copia);
                }
            }
        }

        [Test]
        public void StessoSeme_StessoStile()
        {
            var casa = DettagliDiProva.Casa(citta, 8f, 4, true, "Via Prova", 3, 0, 2);
            var primo = SceltaStileCasa.Scegli(casa, "Via Prova", 77, config);
            var dopo = SceltaStileCasa.Scegli(casa, "Via Prova", 77, config);
            AssertStessoStile(primo, dopo);
        }

        [Test]
        public void SemiDiversi_TuttiITipiEsconoSuCinquecentoCase()
        {
            var muri = new HashSet<TipoMuro>();
            var porte = new HashSet<TipoPortaCasa>();
            var sostegni = new HashSet<TipoSostegno>();
            var soffitti = new HashSet<TipoSoffitto>();
            var gronda = new HashSet<TipoGronda>();
            var comignoli = new HashSet<FormaComignolo>();
            var finestre = new HashSet<string>();
            var banchi = new HashSet<bool>();
            var insegne = new HashSet<bool>();
            var sporti = new HashSet<bool>();
            var buche = new HashSet<bool>();
            var abbaini = new HashSet<bool>();
            var rialzati = new HashSet<bool>();
            for (var i = 0; i < 500; i++)
            {
                var portico = i % 3 != 0;
                var piani = 2 + i % 4;
                var larghezza = 5f + i % 8;
                var zona = (ZonaAltezza)(i % 4 + 1);
                var via = i % 5 == 0 ? "Strada Maggiore" : "Via Prova " + (i % 17);
                var casa = DettagliDiProva.Casa(citta, larghezza, piani, portico, via, i % 13, i % 4, i, zona);
                casa.Tinta = i % 6;
                DettagliDiProva.DecoraTetto(casa, i);
                var stile = SceltaStileCasa.Scegli(casa, via, 1000 + i, config);
                muri.Add(stile.Muro);
                porte.Add(stile.Porta);
                sostegni.Add(stile.Sostegno);
                soffitti.Add(stile.Soffitto);
                gronda.Add(stile.Gronda);
                if (casa.HaComignolo) comignoli.Add(stile.Comignolo);
                foreach (var riquadro in stile.Finestre) if (!string.IsNullOrEmpty(riquadro)) finestre.Add(riquadro);
                if (stile.Porta == TipoPortaCasa.Bottega)
                {
                    banchi.Add(stile.BancoInMuratura);
                    insegne.Add(stile.HaInsegna);
                }
                if (!portico) sporti.Add(stile.Sporto);
                if (stile.Muro == TipoMuro.MattoneAVista) buche.Add(stile.BuchePontaie);
                abbaini.Add(stile.Abbaino);
                rialzati.Add(stile.CoppiRialzati);
            }
            Assert.AreEqual(3, muri.Count, "intonaco, mattone a vista, intonaco scrostato");
            Assert.AreEqual(2, porte.Count, "portone e bottega");
            Assert.AreEqual(3, sostegni.Count, "legno, mattone, macigno");
            Assert.AreEqual(2, soffitti.Count, "travi e volte");
            Assert.AreEqual(2, gronda.Count, "dentelli e travetti");
            Assert.AreEqual(3, comignoli.Count, "tre forme di comignolo");
            Assert.IsTrue(finestre.IsSupersetOf(new[]
            {
                AtlanteEdifici.Bifora, AtlanteEdifici.FinestraArcoAcuto, AtlanteEdifici.FinestraArcoRibassato,
                AtlanteEdifici.Scuri, AtlanteEdifici.Inferriata,
            }));
            Assert.AreEqual(2, banchi.Count, "banco in muratura e di legno");
            Assert.AreEqual(2, insegne.Count, "con e senza insegna");
            Assert.AreEqual(2, sporti.Count, "sporto sì e no");
            Assert.AreEqual(2, buche.Count, "buche pontaie sì e no");
            Assert.AreEqual(2, abbaini.Count, "abbaino sì e no");
            Assert.AreEqual(2, rialzati.Count, "coppi rialzati sì e no");
        }

        [Test]
        public void LeFinestreDelloStessoPianoSonoUguali()
        {
            for (var i = 0; i < 50; i++)
            {
                var casa = DettagliDiProva.Casa(citta, 9f, 4, true, "Via Prova", i, 0, i);
                var stile = SceltaStileCasa.Scegli(casa, "Via Prova", i, config);
                var pezzi = DettagliCasa.Crea(casa, stile, citta, config);
                var perPiano = pezzi.Where(p => p.Nome.StartsWith("Finestra ") && !p.Nome.StartsWith("Finestra cortile")).GroupBy(p => p.Nome.Split(' ')[1].Split('-')[0]);
                foreach (var piano in perPiano)
                    Assert.AreEqual(1, piano.Select(p => p.Riquadro).Distinct().Count(), "piano " + piano.Key);
            }
        }

        [Test]
        public void IlSostegnoDelPortico_EUgualeInTuttoIlTratto()
        {
            var primo = SceltaStileCasa.Scegli(DettagliDiProva.Casa(citta, 7f, 3, true, "Via Prova", 5, 2, 0), "Via Prova", 42, config);
            for (var i = 1; i < 20; i++)
            {
                var stile = SceltaStileCasa.Scegli(DettagliDiProva.Casa(citta, 7f, 3, true, "Via Prova", 5, 2, i), "Via Prova", 999 + i, config);
                Assert.AreEqual(primo.Sostegno, stile.Sostegno, "casa " + i + " dello stesso tratto");
            }
        }

        [Test]
        public void IlLegno_GuidaILSoffittoATravi()
        {
            for (var i = 0; i < 100 && i < 500; i++)
            {
                var casa = DettagliDiProva.Casa(citta, 8f, 3, true, "Via Prova", i % 7, i % 4, i);
                var stile = SceltaStileCasa.Scegli(casa, "Via Prova", 500 + i, config);
                if (stile.Sostegno == TipoSostegno.Legno)
                    Assert.AreEqual(TipoSoffitto.Travi, stile.Soffitto, "col legno il soffitto è a travi");
            }
        }

        [Test]
        public void Abbaino_MaiConAltanaOComignolo()
        {
            for (var i = 0; i < 200; i++)
            {
                var casa = DettagliDiProva.Casa(citta, 8f, 3, true, "Via Prova", i % 11, i % 4, i);
                if (i % 3 == 0) casa.HaAltana = true;
                else if (i % 3 == 1) { casa.HaComignolo = true; casa.Comignolo = new Vector2(0f, -5f); }
                var stile = SceltaStileCasa.Scegli(casa, "Via Prova", 3000 + i, config);
                if (casa.HaAltana || casa.HaComignolo)
                    Assert.IsFalse(stile.Abbaino, "abbaino con altana o comignolo, casa " + i);
            }
        }

        [Test]
        public void LeFinestreDelPianoTerra_SoloInferriateSenzoPortico()
        {
            var senza = DettagliDiProva.Casa(citta, 9f, 3, false, "Via Prova", 1, 0, 1);
            var stile = SceltaStileCasa.Scegli(senza, "Via Prova", 11, config);
            Assert.AreEqual(AtlanteEdifici.Inferriata, stile.Finestre[0], "piano terra senza portico");
            Assert.AreEqual(senza.Piani, stile.Finestre.Length);
            var con = DettagliDiProva.Casa(citta, 9f, 3, true, "Via Prova", 1, 0, 1);
            var conStile = SceltaStileCasa.Scegli(con, "Via Prova", 11, config);
            Assert.IsTrue(string.IsNullOrEmpty(conStile.Finestre[0]), "col portico il piano terra sta dietro gli archi");
        }

        [Test]
        public void LeCaseVicine_PossonoDifferire()
        {
            var stili = new HashSet<string>();
            for (var i = 0; i < 30; i++)
            {
                var casa = DettagliDiProva.Casa(citta, 8f, 4, true, "Via Prova", 4, 1, i);
                var stile = SceltaStileCasa.Scegli(casa, "Via Prova", 1234, config);
                stili.Add(Chiave(stile));
            }
            Assert.Greater(stili.Count, 5, "case vicine tutte uguali");
        }

        [Test]
        public void OgniRiquadroUsato_EsisteNellAtlante()
        {
            var materiali = ConfigMateriali.Predefinita();
            try
            {
                for (var i = 0; i < 60; i++)
                {
                    var casa = DettagliDiProva.Casa(citta, 8f, 4, i % 2 == 0, "Via Prova", i % 9, i % 4, i);
                    var stile = SceltaStileCasa.Scegli(casa, "Via Prova", i, config);
                    foreach (var riquadro in stile.Finestre)
                        if (!string.IsNullOrEmpty(riquadro)) AssertRiquadro(materiali, riquadro);
                    var pezzi = DettagliCasa.Crea(casa, stile, citta, config);
                    foreach (var pezzo in pezzi)
                    {
                        if (pezzo.Ruolo != RuoloMateriale.Atlante)
                        {
                            Assert.IsTrue(string.IsNullOrEmpty(pezzo.Riquadro), pezzo.Nome + ": riquadro fuori dall'atlante");
                            continue;
                        }
                        Assert.IsFalse(string.IsNullOrEmpty(pezzo.Riquadro), pezzo.Nome + ": manca il riquadro");
                        AssertRiquadro(materiali, pezzo.Riquadro);
                    }
                    Assert.LessOrEqual(pezzi.Select(p => p.Ruolo).Distinct().Count(), 6, "troppi ruoli di materiale in una casa");
                }
            }
            finally
            {
                Object.DestroyImmediate(materiali);
            }
        }

        static void AssertRiquadro(ConfigMateriali materiali, string nome)
        {
            Assert.IsTrue(materiali.Riquadri.Any(r => r.Nome == nome), "riquadro sconosciuto: " + nome);
        }


        [Test]
        public void IntonacoScrostato_UnaCasaSuOtto_MaiDueVicine()
        {
            var scrostati = new List<int>();
            for (var i = 0; i < 200; i++)
            {
                var casa = DettagliDiProva.Casa(citta, 8f, 3 + i % 2, false, "Via Prova", i % 7, i % 4, i);
                var stile = SceltaStileCasa.Scegli(casa, "Via Prova", 2000 + i, config);
                if (stile.Muro == TipoMuro.IntonacoScrostato) scrostati.Add(i);
            }
            Assert.That(scrostati.Count / 200f, Is.InRange(0.08f, 0.16f), "scrostato " + scrostati.Count + " su 200");
            for (var i = 1; i < scrostati.Count; i++)
                Assert.Greater(scrostati[i] - scrostati[i - 1], 1, "due case vicine scrostate: " + scrostati[i - 1] + ", " + scrostati[i]);
        }

        [Test]
        public void TinteFacciata_LuminanzaLineareAlmenoDiciottoEQuintaChiara()
        {
            var tinte = PaletteStile.TinteFacciata;
            Assert.GreaterOrEqual(tinte.Length, 4);
            foreach (var colore in tinte)
            {
                var r = Mathf.GammaToLinearSpace(colore.r);
                var g = Mathf.GammaToLinearSpace(colore.g);
                var b = Mathf.GammaToLinearSpace(colore.b);
                var luminanza = 0.2126f * r + 0.7152f * g + 0.0722f * b;
                Assert.GreaterOrEqual(luminanza, 0.18f, "tinta troppo scura: " + colore);
            }
            var asset = AssetDatabase.LoadAssetAtPath<ConfigCitta>("Assets/OmbreDiBologna/Generati/Config/ConfigCitta.asset");
            Assert.IsNotNull(asset, "manca ConfigCitta.asset");
            Assert.AreEqual(tinte.Length, asset.Tinte.Length, "l'asset ConfigCitta non ha le tinte nuove");
            for (var i = 0; i < tinte.Length; i++)
                Assert.AreEqual(tinte[i].r, asset.Tinte[i].r, 1e-3f, "tinta " + i);
        }

        static void AssertStessoStile(StileCasa a, StileCasa b)
        {
            Assert.AreEqual(a.Muro, b.Muro);
            Assert.AreEqual(a.Porta, b.Porta);
            Assert.AreEqual(a.BancoInMuratura, b.BancoInMuratura);
            Assert.AreEqual(a.HaInsegna, b.HaInsegna);
            Assert.AreEqual(a.Sostegno, b.Sostegno);
            Assert.AreEqual(a.Soffitto, b.Soffitto);
            Assert.AreEqual(a.Sporto, b.Sporto);
            Assert.AreEqual(a.BuchePontaie, b.BuchePontaie);
            Assert.AreEqual(a.Gronda, b.Gronda);
            Assert.AreEqual(a.Comignolo, b.Comignolo);
            Assert.AreEqual(a.Abbaino, b.Abbaino);
            Assert.AreEqual(a.CoppiRialzati, b.CoppiRialzati);
            CollectionAssert.AreEqual(a.Finestre, b.Finestre);
        }

        static string Chiave(StileCasa s) =>
            $"{s.Muro}|{s.Porta}|{s.Sostegno}|{s.Soffitto}|{s.Sporto}|{s.Gronda}|{s.Comignolo}|{s.Abbaino}|{string.Join(",", s.Finestre)}";
    }
}
