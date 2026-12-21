using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>Prove sulla geometria dei dettagli delle case: triangoli, normali, sporgenza, appigli, tetto.</summary>
    public class DettagliTestGeometria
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
        public void StessoSeme_StessiPezzi()
        {
            var casa = DettagliDiProva.Casa(citta, 8f, 4, true, "Via Prova", 2, 1, 4);
            DettagliDiProva.DecoraTetto(casa, 7);
            var stile = SceltaStileCasa.Scegli(casa, "Via Prova", 88, config);
            var primo = DettagliCasa.Crea(casa, stile, citta, config);
            var dopo = DettagliCasa.Crea(casa, stile, citta, config);
            Assert.AreEqual(primo.Count, dopo.Count);
            for (var i = 0; i < primo.Count; i++)
            {
                Assert.AreEqual(primo[i].Nome, dopo[i].Nome);
                Assert.AreEqual(primo[i].Ruolo, dopo[i].Ruolo);
                Assert.AreEqual(primo[i].Riquadro, dopo[i].Riquadro);
                CollectionAssert.AreEqual(primo[i].Dati.Vertici, dopo[i].Dati.Vertici, primo[i].Nome);
                CollectionAssert.AreEqual(primo[i].Dati.Normali, dopo[i].Dati.Normali, primo[i].Nome);
                CollectionAssert.AreEqual(primo[i].Dati.Triangoli, dopo[i].Dati.Triangoli, primo[i].Nome);
            }
        }

        [Test]
        public void CampioneDiCinquecentoCase_GeometriaOnestaEBilancio()
        {
            var caso = new System.Random(98765);
            var triangoli = new List<int>();
            var pezziFatti = 0;
            for (var i = 0; i < 500; i++)
            {
                var larghezza = 5f + (float)caso.NextDouble() * 7f;
                var piani = 2 + caso.Next(4);
                var portico = caso.NextDouble() < 0.5;
                var via = i % 7 == 0 ? "Strada Maggiore" : "Via Prova " + (i % 23);
                var casa = DettagliDiProva.Casa(citta, larghezza, piani, portico, via, i % 19, i % 4, i, (ZonaAltezza)(i % 4 + 1));
                DettagliDiProva.DecoraTetto(casa, i);
                var stile = SceltaStileCasa.Scegli(casa, via, 7000 + i, config);
                var pezzi = DettagliCasa.Crea(casa, stile, citta, config);
                Assert.IsNotEmpty(pezzi, "casa " + i + " senza dettagli");
                DettagliDiProva.ControllaGeometria(casa, stile, pezzi, citta, config, "casa " + i);
                var quanti = pezzi.Sum(p => p.Triangoli);
                triangoli.Add(quanti);
                pezziFatti += pezzi.Count;
            }
            var media = triangoli.Average();
            var massimo = triangoli.Max();
            Debug.Log($"Dettagli casa: triangoli medi {media:0.0}, massimo {massimo} su {triangoli.Count} case");
            Assert.LessOrEqual(media, config.TriangoliDettagli, $"media {media:0.0} triangoli su 500 case");
            Assert.LessOrEqual(massimo, config.TriangoliDettagliMassimo, $"massimo {massimo} triangoli");
            Assert.Greater(pezziFatti, 0);
        }

        [Test]
        public void ComignoloEAbbaino_NonSiToccanoConLAltana()
        {
            for (var i = 0; i < 100; i++)
            {
                var casa = DettagliDiProva.Casa(citta, 9f, 3, true, "Via Prova", i % 13, i % 4, i);
                if (i % 3 == 0) casa.HaAltana = true;
                else if (i % 3 == 1) { casa.HaComignolo = true; casa.Comignolo = new Vector2(1f, -4f); }
                var stile = SceltaStileCasa.Scegli(casa, "Via Prova", 4000 + i, config);
                var pezzi = DettagliCasa.Crea(casa, stile, citta, config);
                var comignolo = pezzi.Where(p => p.Nome.StartsWith("Comignolo")).ToList();
                var abbaino = pezzi.Where(p => p.Nome.StartsWith("Abbaino")).ToList();
                if (casa.HaAltana)
                {
                    Assert.IsEmpty(comignolo, "comignolo con altana");
                    Assert.IsEmpty(abbaino, "abbaino con altana");
                    var altana = DettagliDiProva.ScatolaAltana(casa, citta);
                    foreach (var pezzo in pezzi.Where(p => p.SulTetto))
                        Assert.IsFalse(ScatolaDi(pezzo).Intersects(altana), pezzo.Nome + " tocca l'altana, casa " + i);
                }
                if (casa.HaComignolo)
                {
                    Assert.IsNotEmpty(comignolo, "manca il comignolo");
                    Assert.IsEmpty(abbaino, "abbaino con comignolo");
                }
                if (abbaino.Count > 0) Assert.IsEmpty(comignolo, "comignolo e abbaino insieme");
            }
        }

        [Test]
        public void CorpoAngolo_HaFinestrePortaEGronda_SenzaEntrareNelMuro()
        {
            for (var i = 0; i < 20; i++)
            {
                var corpo = DettagliDiProva.Corpo(i);
                var stile = SceltaStileCasa.ScegliPerCorpo(corpo, "Via Prova", 100 + i, config);
                var pezzi = DettagliCorpo.Crea(corpo, stile, citta, config);
                Assert.IsNotEmpty(pezzi);
                var centro = Geometria2D.Baricentro(corpo.Contorno);
                var materiali = ConfigMateriali.Predefinita();
                try
                {
                    foreach (var pezzo in pezzi)
                    {
                        Assert.IsNotEmpty(pezzo.Dati.Vertici, pezzo.Nome);
                        foreach (var v in pezzo.Dati.Vertici)
                        {
                            AssertFinita(v, pezzo.Nome);
                            var punto = new Vector2(v.x, v.z) + centro;
                            Assert.IsFalse(Geometria2D.Contiene(corpo.Contorno, centro + (punto - centro) * 1.002f),
                                pezzo.Nome + " entra nel corpo");
                        }
                        foreach (var n in pezzo.Dati.Normali)
                        {
                            AssertFinita(n, pezzo.Nome);
                            Assert.AreEqual(1f, n.magnitude, 1e-3f, pezzo.Nome + ": normale non unitaria");
                        }
                        if (pezzo.Ruolo == RuoloMateriale.Atlante)
                            Assert.IsTrue(materiali.Riquadri.Any(r => r.Nome == pezzo.Riquadro), pezzo.Riquadro);
                    }
                    Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Finestra")), "nessuna finestra");
                    Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Porta")), "nessuna porta");
                    Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Gronda")), "nessuna gronda");
                    Assert.LessOrEqual(pezzi.Select(p => p.Ruolo).Distinct().Count(), 5, "troppi ruoli");
                }
                finally
                {
                    Object.DestroyImmediate(materiali);
                }
            }
        }

        [Test]
        public void SostegnoDelPortico_StaDentroIlPilastroEArrivaAllImposta()
        {
            const float lato = 0.6f;
            const float imposta = 2.4f;
            foreach (TipoSostegno tipo in Enum.GetValues(typeof(TipoSostegno)))
            {
                var pezzi = SostegnoPortico.Crea(tipo, lato, imposta, config);
                Assert.IsNotEmpty(pezzi, tipo.ToString());
                var massimoY = float.MinValue;
                var triangoli = 0;
                foreach (var pezzo in pezzi)
                {
                    triangoli += pezzo.Triangoli;
                    foreach (var v in pezzo.Dati.Vertici)
                    {
                        AssertFinita(v, tipo + " " + pezzo.Nome);
                        Assert.LessOrEqual(Mathf.Abs(v.x), lato * 0.5f + 1e-3f, tipo + " " + pezzo.Nome + ": x=" + v.x);
                        Assert.LessOrEqual(Mathf.Abs(v.z), lato * 0.5f + 1e-3f, tipo + " " + pezzo.Nome + ": z=" + v.z);
                        Assert.GreaterOrEqual(v.y, -1e-4f, tipo + " " + pezzo.Nome);
                        Assert.LessOrEqual(v.y, imposta + 1e-3f, tipo + " " + pezzo.Nome);
                        massimoY = Mathf.Max(massimoY, v.y);
                    }
                    foreach (var n in pezzo.Dati.Normali)
                    {
                        AssertFinita(n, tipo + " " + pezzo.Nome);
                        Assert.AreEqual(1f, n.magnitude, 1e-3f, tipo + " " + pezzo.Nome + ": normale");
                    }
                }
                Assert.AreEqual(imposta, massimoY, 1e-3f, tipo + ": il capitello chiude alla quota d'imposta");
                Assert.Greater(triangoli, 0);
                Assert.Less(triangoli, 80, tipo + ": un sostegno troppo pesante");
                if (tipo == TipoSostegno.Legno)
                {
                    Assert.IsTrue(pezzi.Any(p => p.Ruolo == RuoloMateriale.Legno), "manca il legno");
                    Assert.IsTrue(pezzi.Any(p => p.Ruolo == RuoloMateriale.Pietra), "manca la base di selenite");
                }
            }
        }

        static void AssertFinita(Vector3 v, string dove)
        {
            Assert.IsFalse(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z), dove + ": NaN");
            Assert.IsFalse(float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z), dove + ": infinito");
        }

        static Bounds ScatolaDi(DettaglioMesh pezzo)
        {
            var b = new Bounds(pezzo.Dati.Vertici[0], Vector3.zero);
            foreach (var v in pezzo.Dati.Vertici) b.Encapsulate(v);
            return b;
        }
    }

    /// <summary>Case e corpi finti per le prove, con i controlli comuni sulla geometria.</summary>
    static class DettagliDiProva
    {
        public static ConfigDettagli Predefinita() => ConfigDettagli.Predefinita();

        public static Casa Casa(ConfigCitta citta, float larghezza, int piani, bool portico, string via, int isolato, int fronte,
            int indice, ZonaAltezza zona = ZonaAltezza.Centro)
        {
            return new Casa
            {
                Isolato = isolato, Fronte = fronte, Indice = indice, Larghezza = larghezza, Profondita = citta.ProfonditaCase,
                Piani = piani, Portico = portico, Zona = zona,
                AltezzaFacciata = Piani.AltezzaFacciata(piani, citta.AltezzaPortico, citta.AltezzaPiano, citta.AltezzaSottotetto),
                Avanti = Vector3.forward, Origine = Vector3.zero,
            };
        }

        /// <summary>Come DisposizioneCitta.DecoraTetto, con un caso fisso.</summary>
        public static void DecoraTetto(Casa casa, int seme)
        {
            var caso = new System.Random(seme * 31 + 7);
            var c = 0.6f;
            var altanaPossibile = casa.Larghezza >= 3f + 0.5f * 2f;
            casa.HaAltana = altanaPossibile && caso.NextDouble() < 0.15;
            casa.HaComignolo = !casa.HaAltana && caso.NextDouble() < 0.6;
            if (!casa.HaComignolo) return;
            var mezzoX = (casa.Larghezza - c) * 0.5f;
            var colmo = -casa.Profondita * 0.5f;
            var davanti = caso.NextDouble() < 0.5;
            var (daZ, aZ) = davanti ? (colmo + c, -c) : (-casa.Profondita + c, colmo - c);
            casa.Comignolo = new Vector2(Tra(-mezzoX, mezzoX, caso), Tra(daZ, aZ, caso));
        }

        static float Tra(float da, float a, System.Random caso) => da + (a - da) * (float)caso.NextDouble();

        public static CorpoAngolo Corpo(int seme)
        {
            var lato = 12f;
            var contorno = new List<Vector2> { new(-lato / 2, -lato / 2), new(lato / 2, -lato / 2), new(lato / 2, lato / 2), new(-lato / 2, lato / 2) };
            var piani = 2 + seme % 3;
            var altezza = Piani.AltezzaFacciata(piani, 4.2f, 3.2f, 0f);
            return new CorpoAngolo
            {
                Contorno = contorno, Piani = piani, AltezzaFacciata = altezza, Tinta = seme % 6, Zona = ZonaAltezza.Centro,
                SullaStrada =
                {
                    new TrattoFacciata(new Vector2(-lato / 2, -lato / 2), new Vector2(lato / 2, -lato / 2), "Via Prova"),
                    new TrattoFacciata(new Vector2(lato / 2, -lato / 2), new Vector2(lato / 2, lato / 2), "Via Prova"),
                },
            };
        }

        public static Bounds ScatolaAltana(Casa casa, ConfigCitta citta)
        {
            var lato = citta.LatoAltana;
            var centro = -casa.Profondita * 0.5f;
            var colmo = casa.AltezzaFacciata + Tetto.AltezzaColmo(casa.Profondita, citta.Gronda, citta.PendenzaFalde);
            var pavimento = colmo + citta.AltezzaPavimentoAltana;
            var tetto = pavimento + citta.AltezzaAltana + citta.SpessoreTavolato;
            var mezzo = lato * 0.5f + citta.SporgenzaCornice;
            var centroBox = new Vector3(0f, (pavimento + tetto) * 0.5f, centro);
            return new Bounds(centroBox, new Vector3(mezzo * 2f, tetto - pavimento, mezzo * 2f));
        }

        public static void ControllaGeometria(Casa casa, StileCasa stile, List<DettaglioMesh> pezzi, ConfigCitta citta, ConfigDettagli config, string dove)
        {
            var bordi = BordiAppigli(casa, citta);
            var baseTerra = casa.Portico ? -citta.ProfonditaPortico : 0f;
            foreach (var pezzo in pezzi)
            {
                Assert.IsNotEmpty(pezzo.Dati.Vertici, dove + " " + pezzo.Nome);
                Assert.AreEqual(pezzo.Dati.Vertici.Count, pezzo.Dati.Normali.Count, dove + " " + pezzo.Nome);
                foreach (var n in pezzo.Dati.Normali)
                {
                    Assert.IsFalse(float.IsNaN(n.x) || float.IsNaN(n.y) || float.IsNaN(n.z), dove + " " + pezzo.Nome + ": normale NaN");
                    Assert.AreEqual(1f, n.magnitude, 1e-3f, dove + " " + pezzo.Nome + ": normale non unitaria");
                }
                foreach (var v in pezzo.Dati.Vertici)
                {
                    Assert.IsFalse(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z), dove + " " + pezzo.Nome + ": vertice NaN");
                    Assert.IsFalse(float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z), dove + " " + pezzo.Nome + ": vertice infinito");
                    if (pezzo.SulTetto || pezzo.SulCortile) continue;
                    Assert.GreaterOrEqual(v.z, -1e-4f - (casa.Portico ? citta.ProfonditaPortico : 0f), dove + " " + pezzo.Nome + ": dentro il muro");
                    Assert.LessOrEqual(v.z, config.SporgenzaMassima + 1e-3f, dove + " " + pezzo.Nome + ": sporge troppo sulla strada");
                    if (v.y < 2.2f - 1e-3f)
                        Assert.LessOrEqual(v.z, baseTerra + config.ProfonditaBanco + 1e-3f, dove + " " + pezzo.Nome + ": ostruisce il passaggio");
                }
                if (pezzo.SulTetto || pezzo.SulCortile) continue;
                foreach (var punto in PuntiDiControllo(pezzo))
                foreach (var bordo in bordi)
                    Assert.IsFalse(InForbidden(bordo, punto, citta), $"{dove} {pezzo.Nome}: copre il bordo dell'appiglio ({bordo.X:0.00}, {bordo.Y:0.00}) con {{x={punto.x:0.00}; y={punto.y:0.00}; z={punto.z:0.00}}}");
            }
        }

        readonly struct Bordo
        {
            public readonly float X, Y, Half;
            public Bordo(float x, float y, float half) { X = x; Y = y; Half = half; }
        }

        static bool InForbidden(Bordo b, Vector3 p, ConfigCitta citta) =>
            Mathf.Abs(p.x - b.X) <= b.Half + 1e-3f && p.y > b.Y + 1e-3f && p.y < b.Y + 0.15f - 1e-3f &&
            p.z >= citta.SporgenzaCornice - 1e-3f;

        static IEnumerable<Vector3> PuntiDiControllo(DettaglioMesh pezzo)
        {
            foreach (var v in pezzo.Dati.Vertici) yield return v;
            var t = pezzo.Dati.Triangoli;
            for (var i = 0; i + 2 < t.Count; i += 3)
                yield return (pezzo.Dati.Vertici[t[i]] + pezzo.Dati.Vertici[t[i + 1]] + pezzo.Dati.Vertici[t[i + 2]]) / 3f;
        }

        /// <summary>I bordi degli appigli che CostruttoreCasa mette sulla facciata.</summary>
        static List<Bordo> BordiAppigli(Casa casa, ConfigCitta citta)
        {
            var bordi = new List<Bordo>();
            var sporgenza = citta.SporgenzaCornice;
            if (casa.Portico)
            {
                var pilastri = Portico.Pilastri(casa.Larghezza, citta.PassoArchi, citta.LatoPilastro, casa.PrimaDelFronte, casa.UltimaDelFronte);
                var archi = pilastri.Length - 1;
                var imposte = new float[archi];
                for (var i = 0; i < archi; i++)
                    imposte[i] = Portico.Imposta(pilastri[i + 1] - pilastri[i] - citta.LatoPilastro, citta.AltezzaPortico, citta.FasciaSopraArchi);
                var propri = casa.UltimaDelFronte ? pilastri.Length : archi;
                for (var i = 0; i < propri; i++)
                    bordi.Add(new Bordo(pilastri[i], imposte[Mathf.Min(i, archi - 1)], citta.LatoPilastro * 0.5f));
            }
            else
            {
                var larghezzaPortone = Mathf.Min(citta.LarghezzaPorta + citta.SpazioTraCornici * 2f, casa.Larghezza - citta.SpazioTraCornici);
                bordi.Add(new Bordo(0f, citta.AltezzaPorta + citta.SpessoreCornice, larghezzaPortone * 0.5f));
            }
            var finestre = Ripartizione.Centri(casa.Larghezza, Ripartizione.Numero(casa.Larghezza, citta.PassoFinestre));
            var metaMarcapiano = (casa.Larghezza - citta.SpazioTraCornici) * 0.5f;
            var metaDavanzale = (citta.LarghezzaFinestra + citta.SpazioTraCornici) * 0.5f;
            for (var piano = 1; piano < casa.Piani; piano++)
            {
                var pavimento = citta.AltezzaPortico + (piano - 1) * citta.AltezzaPiano;
                bordi.Add(new Bordo(0f, pavimento, metaMarcapiano));
                var davanzale = pavimento + citta.AltezzaDavanzale;
                var architrave = davanzale + citta.AltezzaFinestra + citta.SpessoreCornice;
                foreach (var x in finestre)
                {
                    bordi.Add(new Bordo(x, davanzale, metaDavanzale));
                    bordi.Add(new Bordo(x, architrave, metaDavanzale));
                }
            }
            if (citta.AltezzaSottotetto > 0f)
                bordi.Add(new Bordo(0f, citta.AltezzaPortico + (casa.Piani - 1) * citta.AltezzaPiano, metaMarcapiano));
            bordi.Add(new Bordo(0f, casa.AltezzaFacciata, metaMarcapiano));
            return bordi;
        }

        public static ConfigCitta Citta()
        {
            var c = ScriptableObject.CreateInstance<ConfigCitta>();
            return c;
        }

        public static ConfigDettagli Config() => ConfigDettagli.Predefinita();
    }
}
