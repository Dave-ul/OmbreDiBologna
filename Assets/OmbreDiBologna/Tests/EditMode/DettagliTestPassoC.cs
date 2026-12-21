using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using OmbreDiBologna.Editor;

namespace OmbreDiBologna.Tests
{
    /// <summary>Prove del passo C: coppi in file, pezzi comuni, palazzi, torri e San Petronio, senza cambliare collider e appigli.</summary>
    public class DettagliTestPassoC
    {
        ConfigDettagli config;

        [SetUp]
        public void Prepara() => config = ConfigDettagli.Predefinita();

        [TearDown]
        public void Pulisci() => UnityEngine.Object.DestroyImmediate(config);

        static void ControllaMesh(DatiMesh dati, string dove)
        {
            Assert.IsNotEmpty(dati.Vertici, dove + ": mesh vuota");
            Assert.AreEqual(dati.Vertici.Count, dati.Normali.Count, dove + ": normali");
            Assert.AreEqual(dati.Vertici.Count, dati.Uv.Count, dove + ": UV");
            Assert.AreEqual(0, dati.Triangoli.Count % 3, dove + ": triangoli");
            foreach (var v in dati.Vertici)
                Assert.IsFalse(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z),
                    dove + ": vertice non finito");
            foreach (var n in dati.Normali)
            {
                Assert.IsFalse(float.IsNaN(n.x) || float.IsNaN(n.y) || float.IsNaN(n.z), dove + ": normale NaN");
                Assert.AreEqual(1f, n.magnitude, 1e-3f, dove + ": normale non unitaria");
            }
        }

        static Bounds Scatola(DettaglioMesh pezzo)
        {
            var b = new Bounds(pezzo.Dati.Vertici[0], Vector3.zero);
            foreach (var v in pezzo.Dati.Vertici) b.Encapsulate(v);
            return b;
        }

        [Test]
        public void Coppi_FileVerticaliCurveESfalsate()
        {
            const int lato = 256;
            var pixel = GeneratoreTexture.Genera(TipoSuperficie.Coppi, lato, 1506, PaletteStile.Bologna);
            Color32 At(int x, int y) => pixel[((y % lato + lato) % lato) * lato + ((x % lato + lato) % lato)];
            float Lum(int x, int y) { var p = At(x, y); return (p.r + p.g + p.b) / 3f; }
            // Ogni colonna dei coppi ha una schiena chiara e due canali scuri: almeno sei schiene su otto file.
            var colonne = new float[lato];
            for (var y = 0; y < lato; y++)
            for (var x = 0; x < lato; x++) colonne[x] += Lum(x, y);
            var massimi = 0;
            for (var x = 0; x < lato; x++)
            {
                var prima = colonne[(x - 1 + lato) % lato];
                var dopo = colonne[(x + 1) % lato];
                if (colonne[x] > prima && colonne[x] >= dopo && colonne[x] > colonne.Average() + 5f) massimi++;
            }
            Assert.GreaterOrEqual(massimi, 6, "le file verticali non si leggono: " + massimi + " schiene");
            // I canali sono scuri e larghi: la colonna più scura è ben sotto la più chiara.
            Assert.Greater(colonne.Max() - colonne.Min(), 18f, "i canali dei coppi troppo deboli");
            // Bordo curvo: dentro una fila la posizione del canale scuro si sposta con la quota.
            var scarti = 0;
            for (var x = 0; x < lato; x += 7)
            for (var y = 20; y < 40; y += 5)
            {
                var a = Lum(x, y);
                if (a > 110f) continue;
                var b = Lum(x, y + 10);
                if (Mathf.Abs(a - b) > 8f) scarti++;
            }
            Assert.Greater(scarti, 0, "i bordi dei coppi non sono curvi");
            // File sfalsate: il profilo di due file vicine è diverso.
            var file = 8;
            var passo = lato / file;
            var differenza = 0f;
            for (var x = 0; x < lato; x++)
            {
                var a = 0f;
                var b = 0f;
                for (var k = 1; k < passo - 2; k++)
                {
                    a += Lum(x, passo / 2 + k);
                    b += Lum(x, passo + passo / 2 + k);
                }
                differenza += Mathf.Abs(a - b) / (passo - 3);
            }
            Assert.Greater(differenza / lato, 2f, "le file di coppi non sono sfalsate");
            // Tinte diverse per coppo: i centri di coppi vicini non hanno lo stesso colore.
            var tinte = new HashSet<int>();
            for (var i = 0; i < 4; i++)
            for (var j = 0; j < 4; j++)
            {
                var p = At(i * passo + passo / 2, j * passo + passo / 2);
                tinte.Add(p.r * 65536 + p.g * 256 + p.b);
            }
            Assert.GreaterOrEqual(tinte.Count, 5, "le tinte non cambiano da coppo a coppo");
            // La linea di sovrapposizione è meno scura: il punto più scuro della riga resta sopra il 78% della schiena.
            var media = colonne.Average() / lato;
            var scuro = Enumerable.Range(0, lato).Min(y =>
            {
                var s = 0f;
                for (var x = 0; x < lato; x++) s += Lum(x, y);
                return s / lato;
            });
            Assert.Greater(scuro / media, 0.78f, $"la linea di sovrapposizione è troppo scura: {scuro / media:0.00}");
        }

        [Test]
        public void CoppiNeve_StessaFormaDeiCoppi()
        {
            const int lato = 256;
            var coppi = GeneratoreTexture.Genera(TipoSuperficie.Coppi, lato, 1506, PaletteStile.Bologna);
            var neve = GeneratoreTexture.Genera(TipoSuperficie.CoppiNeve, lato, 1506, PaletteStile.Bologna);
            var uguali = 0;
            var copppVisibili = 0;
            for (var i = 0; i < coppi.Length; i++)
            {
                if (neve[i].Equals(coppi[i])) uguali++;
                if (neve[i].r > neve[i].b + 40 && neve[i].r < 230) copppVisibili++;
            }
            Assert.Greater(uguali / (float)coppi.Length, 0.05f, "i coppi non affiorano dalla neve");
            Assert.Greater(copppVisibili / (float)coppi.Length, 0.05f, "i coppi con la neve non si vedono");
            for (var i = 0; i < lato; i += 7)
            {
                Assert.AreEqual(GeneratoreTexture.Colore(TipoSuperficie.CoppiNeve, i, 0, lato, 1506, PaletteStile.Bologna),
                    GeneratoreTexture.Colore(TipoSuperficie.CoppiNeve, i, lato, lato, 1506, PaletteStile.Bologna), "cucitura verticale con la neve");
                Assert.AreEqual(GeneratoreTexture.Colore(TipoSuperficie.CoppiNeve, 0, i, lato, 1506, PaletteStile.Bologna),
                    GeneratoreTexture.Colore(TipoSuperficie.CoppiNeve, lato, i, lato, 1506, PaletteStile.Bologna), "cucitura orizzontale con la neve");
            }
        }

        [Test]
        public void Beccatelli_FilaConArchettiSottoLaMerlatura()
        {
            var posizioni = PezziComuni.PosizioniBeccatelli(8f, config);
            Assert.GreaterOrEqual(posizioni.Length, 4);
            for (var i = 1; i < posizioni.Length; i++)
                Assert.Greater(posizioni[i], posizioni[i - 1], "beccatelli non in fila");
            var lista = PezziComuni.Beccatelli(8f, 10f, config);
            Assert.IsNotEmpty(lista);
            var mesh = lista[0].Dati;
            ControllaMesh(mesh, "Beccatelli");
            var maxZ = mesh.Vertici.Max(v => v.z);
            Assert.LessOrEqual(maxZ, config.SporgenzaBeccatello + 1e-3f);
            Assert.Greater(maxZ, config.SporgenzaBeccatello * 0.5f);
            Assert.Greater(mesh.Vertici.Max(v => v.y), 10f);
            Assert.Less(mesh.Vertici.Min(v => v.y), 10f, "mancano gli archetti sotto i beccatelli");
        }

        [Test]
        public void FinestreCrociataBiforaMonofora_GEometriaOnesta()
        {
            var crociata = PezziComuni.FinestraCrociata(0f, 5f, config.LarghezzaCrociata, config.AltezzaCrociata, config);
            Assert.IsTrue(crociata.Any(p => p.Ruolo == RuoloMateriale.Atlante), "manca il pannello scuro della crociata");
            Assert.IsTrue(crociata.Any(p => p.Ruolo == RuoloMateriale.Pietra), "manca la croce in pietra");
            Assert.IsTrue(crociata.Any(p => p.Ruolo == RuoloMateriale.Cornice), "manca la cornice della crociata");
            foreach (var p in crociata) ControllaMesh(p.Dati, "Crociata " + p.Nome);
            var pannello = crociata.First(p => p.Ruolo == RuoloMateriale.Atlante);
            var pietra = crociata.Where(p => p.Ruolo == RuoloMateriale.Pietra).ToList();
            Assert.Greater(pietra.Max(p => p.Dati.Vertici.Max(v => v.z)), pannello.Dati.Vertici.Max(v => v.z), "la croce non è in rilievo");
            var croce = pietra.FirstOrDefault(p => p.Nome.Contains("Croce"));
            Assert.IsNotNull(croce, "manca il pezzo della croce");
            Assert.Greater(Scatola(croce).size.x, config.SpessoreCroce * 1.5f);
            Assert.Greater(Scatola(croce).size.y, config.SpessoreCroce * 3f);
            var bifora = PezziComuni.Bifora(0f, 5f, config.LarghezzaBifora, config.AltezzaBifora, config);
            Assert.IsTrue(bifora.Any(p => p.Riquadro == AtlanteEdifici.Bifora), "la bifora non usa il riquadro dell'atlante");
            Assert.IsTrue(bifora.Any(p => p.Ruolo == RuoloMateriale.Cornice), "la bifora non ha la cornice");
            foreach (var p in bifora) ControllaMesh(p.Dati, "Bifora " + p.Nome);
            var monofora = PezziComuni.Monofora(0f, 5f, config.LarghezzaMonofora, config.AltezzaMonofora, config, false);
            foreach (var p in monofora) ControllaMesh(p.Dati, "Monofora " + p.Nome);
            Assert.LessOrEqual(monofora.Max(p => Scatola(p).size.x), config.LarghezzaMonofora + config.LarghezzaCorniceFinestra * 2f + 1e-3f);
            var feritoia = PezziComuni.Monofora(0f, 5f, config.LarghezzaFeritoia, config.AltezzaFeritoia, config, true);
            foreach (var p in feritoia) ControllaMesh(p.Dati, "Feritoia " + p.Nome);
            Assert.Less(Scatola(feritoia[0]).size.x, Scatola(monofora[0]).size.x, "la feritoia non è più stretta della monofora");
            var archi = PezziComuni.GhieraArco(0f, 3f, 2f, config);
            ControllaMesh(archi.Dati, "Ghiera");
            Assert.Greater(archi.Dati.Vertici.Max(v => v.y), 3f + 1f, "la ghiera non arriva sopra l'imposta");
            Assert.LessOrEqual(archi.Dati.Vertici.Max(v => v.z), config.SporgenzaGhiera + 1e-3f);
            var cieco = PezziComuni.ArcoCieco(0f, 1f, 2f, 3f, config);
            ControllaMesh(cieco.Dati, "Arco cieco");
            Assert.Greater(cieco.Dati.Vertici.Max(v => v.y), 3.5f);
        }

        [Test]
        public void Lesena_BucheDentiEOcchio_RispettanoLeMisure()
        {
            var lesena = PezziComuni.Lesena(1f, 2f, 6f, config);
            ControllaMesh(lesena.Dati, "Lesena");
            var b = Scatola(lesena);
            Assert.LessOrEqual(b.max.z, config.SporgenzaLesena + 1e-3f);
            Assert.AreEqual(config.LarghezzaLesena, b.size.x, 1e-3f);
            Assert.AreEqual(4f, b.size.y, 1e-3f);
            Assert.AreEqual(1f, b.center.x, 1e-3f);
            var buche = PezziComuni.GrigliaBuche(-5f, 5f, 2f, 8f, config);
            Assert.Greater(buche.Count, 4);
            Assert.AreEqual(buche.Count, buche.Distinct().Count(), "buche sovrapposte");
            var meshBuche = PezziComuni.BuchePontaie(-5f, 5f, 2f, 8f, config);
            ControllaMesh(meshBuche.Dati, "Buche");
            Assert.LessOrEqual(meshBuche.Dati.Vertici.Max(v => v.z), config.SporgenzaBucaPontaiaLuogo + 1e-3f);
            var denti = PezziComuni.PosizioniDenti(-5f, 5f, 10f, 14f, config);
            Assert.Greater(denti.Count, 10);
            var meshDenti = PezziComuni.DentiAttesa(-5f, 5f, 10f, 14f, config);
            ControllaMesh(meshDenti.Dati, "Denti");
            Assert.LessOrEqual(meshDenti.Dati.Vertici.Max(v => v.z), config.SporgenzaDenteAttesa + 1e-3f);
            foreach (var chiuso in new[] { true, false })
            {
                var occhio = PezziComuni.OcchioTondo(0f, 6f, config.RaggioOcchioTondo, chiuso, config);
                Assert.IsNotEmpty(occhio);
                foreach (var p in occhio)
                {
                    ControllaMesh(p.Dati, "Occhio tondo");
                    var box = Scatola(p);
                    Assert.LessOrEqual(box.max.z, config.SporgenzaOcchio + 1e-3f);
                    Assert.AreEqual(config.RaggioOcchioTondo * 2f, box.size.x, config.RaggioOcchioTondo * 0.35f + config.LarghezzaAnelloOcchio * 2f);
                    Assert.AreEqual(config.RaggioOcchioTondo * 2f, box.size.y, config.RaggioOcchioTondo * 0.35f + config.LarghezzaAnelloOcchio * 2f);
                }
            }
        }

        [Test]
        public void CorniceAppiglio_InterrottaDalleFinestreConMargine()
        {
            var intera = CorniceAppiglio.Segmenti(0f, 10f, null, 0.1f);
            Assert.AreEqual(1, intera.Count);
            Assert.AreEqual(-5f, intera[0].da, 1e-4f);
            Assert.AreEqual(5f, intera[0].a, 1e-4f);
            var tagliata = CorniceAppiglio.Segmenti(0f, 10f, new[] { (-1f, 1f) }, 0.1f);
            Assert.AreEqual(2, tagliata.Count);
            Assert.AreEqual(-5f, tagliata[0].da, 1e-4f);
            Assert.AreEqual(-1.1f, tagliata[0].a, 1e-4f);
            Assert.AreEqual(1.1f, tagliata[1].da, 1e-4f);
            Assert.AreEqual(5f, tagliata[1].a, 1e-4f);
            var doppia = CorniceAppiglio.Segmenti(0f, 10f, new[] { (-1f, 1f), (0.5f, 2f) }, 0.1f);
            Assert.AreEqual(2, doppia.Count);
            Assert.AreEqual(2.1f, doppia[1].da, 1e-4f);
            var fuori = CorniceAppiglio.Segmenti(0f, 10f, new[] { (8f, 9f) }, 0.1f);
            Assert.AreEqual(1, fuori.Count);
            Assert.AreEqual(5f, fuori[0].a, 1e-4f);
        }

        [Test]
        public void FinestreInFila_Ripartite_MaiSopraPortoneOrologioPortaMagna()
        {
            var libere = FinestreInFila.Centri(20f, 4f, 1.5f, 0.2f);
            var attese = Ripartizione.Centri(20f, Ripartizione.Numero(20f, 4f));
            CollectionAssert.AreEqual(attese, libere, "senza ostacoli le finestre sono quelle di Ripartizione");
            var conPortone = FinestreInFila.Centri(20f, 4f, 1.5f, 0.2f, new[] { (-1.6f, 1.6f) });
            Assert.IsTrue(conPortone.Length < libere.Length);
            foreach (var x in conPortone)
                Assert.IsFalse(x + 0.75f > -1.6f - 0.2f && x - 0.75f < 1.6f + 0.2f, "finestra sopra il portone: " + x);
            var conOrologio = FinestreInFila.Centri(20f, 4f, 1.5f, 0.2f, new[] { (-2f, 2f) });
            foreach (var x in conOrologio)
                Assert.IsFalse(Mathf.Abs(x) < 2f + 0.75f + 0.2f - 1e-3f, "finestra sull'orologio");
            var conPortaMagna = FinestreInFila.Centri(51f, 5f, 2f, 0.2f, new[] { (-4f, 4f) });
            foreach (var x in conPortaMagna)
                Assert.IsFalse(Mathf.Abs(x) < 4f + 1f + 0.2f - 1e-3f, "finestra sulla Porta Magna");
        }

        [Test]
        public void PalazzoMerlato_HaBeccatelliBiforeMonoforeECrociateSeComunale()
        {
            var im = new ImprontaLuogo(Vector2.zero, 100f, 84.5f, 36.5f);
            var comune = DettagliPiazza.PalazzoMerlato(im, 22f, config, true);
            var enzo = DettagliPiazza.PalazzoMerlato(im, 24f, config, false);
            foreach (var p in comune.Concat(enzo)) ControllaMesh(p.Dati, p.Nome);
            Assert.IsTrue(comune.Any(p => p.Nome.StartsWith("Beccatello")), "mancano i beccatelli al Comune");
            Assert.IsTrue(comune.Any(p => p.Nome.StartsWith("Bifora")), "mancano le bifore al Comune");
            Assert.IsTrue(comune.Any(p => p.Nome.StartsWith("Monofora")), "mancano le monofore al Comune");
            Assert.IsTrue(comune.Any(p => p.Nome.StartsWith("Ghiera portone")), "manca la ghiera del portone");
            Assert.IsTrue(comune.Any(p => p.Nome.StartsWith("Crociata")), "mancano le crociate al Comune");
            Assert.IsFalse(enzo.Any(p => p.Nome.StartsWith("Crociata")), "il Re Enzo non ha crociate");
            Assert.IsTrue(enzo.Any(p => p.Nome.StartsWith("Bifora")), "mancano le bifore al Re Enzo");
            var crociate = comune.Count(p => p.Nome.StartsWith("Crociata"));
            var bifore = comune.Count(p => p.Nome.StartsWith("Bifora"));
            Assert.GreaterOrEqual(crociate, 2);
            Assert.LessOrEqual(crociate, bifore + 1, "le crociate stanno su metà della facciata");
            foreach (var p in comune.Where(p => p.Nome.StartsWith("Monofora") || p.Nome.StartsWith("Bifora") || p.Nome.StartsWith("Crociata")))
            {
                var b = Scatola(p);
                var fronte = b.min.z >= im.Profondita * 0.5f - 0.01f && b.max.z <= im.Profondita * 0.5f + config.SporgenzaMassima + 1e-3f;
                var retro = b.max.z <= -im.Profondita * 0.5f + 0.01f && b.min.z >= -im.Profondita * 0.5f - config.SporgenzaMassima - 1e-3f;
                var destra = b.min.x >= im.Larghezza * 0.5f - 0.01f && b.max.x <= im.Larghezza * 0.5f + config.SporgenzaMassima + 1e-3f;
                var sinistra = b.max.x <= -im.Larghezza * 0.5f + 0.01f && b.min.x >= -im.Larghezza * 0.5f - config.SporgenzaMassima - 1e-3f;
                Assert.IsTrue(fronte || retro || destra || sinistra, p.Nome + " fuori o dentro il muro");
            }
        }

        [Test]
        public void Podesta_ArchiTraIPilastriFinestreAdArcoELesene_SenzaTraforiNeCornicione()
        {
            var im = new ImprontaLuogo(Vector2.zero, 192f, 64.5f, 18.4f);
            var pezzi = DettagliPiazza.Podesta(im, 22f, 7f, 4f, 0.8f, config);
            foreach (var p in pezzi) ControllaMesh(p.Dati, p.Nome);
            Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Arco")), "mancano gli archi del portico");
            Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Finestra")), "mancano le finestre del Podestà");
            Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Lesena")), "mancano le lesene");
            Assert.IsFalse(pezzi.Any(p => p.Nome.Contains("Bifora") || p.Nome.Contains("Traforo") || p.Nome.Contains("Cornicione") || p.Nome.Contains("Dentell")),
                "il Podestà non ha trafori, cornicione o dentelli (SB-Podesta)");
            var finestre = pezzi.Where(p => p.Nome.StartsWith("Finestra")).ToList();
            Assert.IsTrue(finestre.All(p => p.Riquadro == AtlanteEdifici.FinestraArcoRibassato), "finestre ad arco");
            Assert.IsTrue(finestre.All(p => p.Dettaglio == false), "i pannelli delle finestre stanno nella base");
            var archi = Ripartizione.Numero(im.Larghezza, 4f);
            Assert.AreEqual(archi, pezzi.Count(p => p.Nome.StartsWith("Arco")), "un arco per campata del portico");
        }

        [Test]
        public void Torri_MonoforeOrologioConLancetteECellaCampanaria()
        {
            var imOrologio = new ImprontaLuogo(Vector2.zero, 104f, 10.7f, 7.8f);
            var orologio = DettagliPiazza.TorreOrologio(imOrologio, 46.2f, 3.2f, 6f, config);
            foreach (var p in orologio) ControllaMesh(p.Dati, p.Nome);
            Assert.IsTrue(orologio.Any(p => p.Nome.StartsWith("Monofora")), "mancano le monofore dell'Orologio");
            Assert.IsTrue(orologio.Any(p => p.Nome.StartsWith("Tacca")), "mancano le tacche del quadrante");
            Assert.IsTrue(orologio.Any(p => p.Nome.StartsWith("Lancetta")), "mancano le lancette del quadrante");
            Assert.AreEqual(12, orologio.Count(p => p.Nome.StartsWith("Tacca")), "dodici tacche");
            Assert.Greater(orologio.Where(p => p.Nome.StartsWith("Lancetta")).Max(p => p.Dati.Vertici.Max(v => v.z)), imOrologio.Profondita * 0.5f + 0.2f,
                "le lancette non sono in rilievo davanti al quadrante");
            var mezzaQuota = 46.2f - 6f;
            foreach (var p in orologio.Where(p => p.Nome.StartsWith("Monofora")))
            {
                var b = Scatola(p);
                var davanti = b.min.z > imOrologio.Profondita * 0.5f - 0.05f;
                if (!davanti) continue;
                Assert.IsFalse(b.min.x > -1.6f - 0.1f && b.max.x < 1.6f + 0.1f && b.min.y > mezzaQuota - 1.6f - 0.1f && b.max.y < mezzaQuota + 1.6f + 0.1f,
                    "finestra sopra il quadrante dell'orologio");
            }
            var imArengo = new ImprontaLuogo(Vector2.zero, 193f, 8.9f, 7.7f);
            var arengo = DettagliPiazza.Arengo(imArengo, 47f, 9f, config);
            foreach (var p in arengo) ControllaMesh(p.Dati, p.Nome);
            Assert.AreEqual(4, arengo.Count(p => p.Nome.StartsWith("Apertura campanaria")), "quattro aperture ad arco per l'Arengo");
            Assert.IsTrue(arengo.Any(p => p.Nome.StartsWith("Monofora")), "mancano le monofore dell'Arengo");
            foreach (var p in arengo.Where(p => p.Nome.StartsWith("Apertura campanaria")))
                Assert.IsTrue(p.Riquadro == AtlanteEdifici.FinestraArcoAcuto || p.Riquadro == AtlanteEdifici.FinestraArcoRibassato,
                    "le aperture sono pannelli ad arco dell'atlante");
        }

        [Test]
        public void SanPetronio_FacciataIncompiutaECantiere_LontanoDalleMissioni()
        {
            var im = new ImprontaLuogo(Vector2.zero, 12f, 51f, 93.5f);
            var parametri = new ParametriSanPetronio
            {
                Larghezza = 51f, Profondita = 93.5f, Muri = 61.6f, AltezzaBasamento = 7f, LarghezzaPortaMagna = 5f,
                AltezzaPortaMagna = 9.5f, SpessoreBasamento = 0.6f, QuotaNavata = 0.34f, AltezzaNavatelle = 0.62f,
                AltezzaCappelle = 0.4f, CampataReale = 18.7f, CampateFinite = 5,
            };
            var pezzi = DettagliSanPetronio.Crea(im, parametri, config);
            foreach (var p in pezzi) ControllaMesh(p.Dati, p.Nome);
            Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Buca pontaia")), "mancano le buche pontaie");
            Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Dente d'attesa")), "mancano i denti d'attesa");
            Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Occhio tondo")), "mancano gli occhi tondi");
            Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Lesena")), "mancano le lesene del basamento");
            Assert.IsTrue(pezzi.Any(p => p.Nome.Contains("Specchiatura")), "mancano le specchiature del basamento");
            Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Finestra alta")), "mancano le finestre alte sui fianchi");
            Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Contrafforte")), "mancano i contrafforti");
            Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Ponteggio")), "mancano i ponteggi");
            Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Argano")), "manca l'argano");
            Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Catasta")), "mancano le cataste");
            Assert.IsTrue(pezzi.Any(p => p.Nome.StartsWith("Capra")), "manca la capra");
            var fronte = parametri.Profondita * 0.5f;
            var dietroMissions = new Vector2(0f, -fronte - 3f);
            foreach (var p in pezzi)
            {
                foreach (var v in p.Dati.Vertici)
                {
                    if (p.Nome.Contains("Contrafforte"))
                        Assert.LessOrEqual(Mathf.Abs(v.x), im.Larghezza * 0.5f + config.SporgenzaContrafforte + 10f, "contrafforte troppo sporgente");
                    if (!p.Nome.Contains("Ponteggio") && !p.Nome.Contains("Argano") && !p.Nome.Contains("Catasta") && !p.Nome.Contains("Capra")) continue;
                    Assert.Less(v.z, fronte - 1f, p.Nome + " davanti alla facciata di San Petronio");
                    var distanza = Vector2.Distance(new Vector2(v.x, v.z), dietroMissions);
                    Assert.GreaterOrEqual(distanza, 24.99f, p.Nome + " dietro la chiesa vicino alla missione 4: " + distanza);
                }
            }
            var contrafforti = pezzi.Where(p => p.Nome.StartsWith("Contrafforte")).ToList();
            Assert.LessOrEqual(config.SporgenzaContrafforte, 0.3f + 1e-4f);
            Assert.LessOrEqual(config.ProfonditaPonteggi, 1.2f + 1e-4f);
            var ponteggi = pezzi.Where(p => p.Nome.StartsWith("Ponteggio")).ToList();
            Assert.IsNotEmpty(ponteggi);
            Assert.IsTrue(ponteggi.All(p => p.Dati.Vertici.Max(v => v.x) - p.Dati.Vertici.Min(v => v.x) <= config.ProfonditaPonteggi + 0.5f
                                             || p.Dati.Vertici.Max(v => v.z) - p.Dati.Vertici.Min(v => v.z) <= 20f));
        }

        static string FirmaRicetta(Action<Transform, ImprontaLuogo, LuogoDati, PezziLuoghi> ricetta, ImprontaLuogo im, LuogoDati dati, PezziLuoghi p)
        {
            var radice = new GameObject(dati.Nome).transform;
            ricetta(radice, im, dati, p);
            var firma = new StringBuilder();
            var collider = new List<string>();
            foreach (var c in radice.GetComponentsInChildren<BoxCollider>(true).Concat<Collider>(radice.GetComponentsInChildren<MeshCollider>(true)))
            {
                var t = c.transform;
                var centro = t.TransformPoint(c is BoxCollider b ? b.center : Vector3.zero);
                var dim = c is BoxCollider bb ? Vector3.Scale(bb.size, t.lossyScale) : Vector3.zero;
                collider.Add($"{t.name}|{centro.x:0.00},{centro.y:0.00},{centro.z:0.00}|{dim.x:0.00},{dim.y:0.00},{dim.z:0.00}");
            }
            collider.Sort(StringComparer.Ordinal);
            var appigli = new List<string>();
            foreach (var a in radice.GetComponentsInChildren<Appiglio>(true))
                appigli.Add($"{a.transform.name}|{a.transform.position.x:0.00},{a.transform.position.y:0.00},{a.transform.position.z:0.00}|{a.Larghezza:0.00}|{a.Sommita}|{a.transform.eulerAngles.y:0.0}");
            appigli.Sort(StringComparer.Ordinal);
            foreach (var s in collider) firma.AppendLine("C " + s);
            foreach (var s in appigli) firma.AppendLine("A " + s);
            var triangoli = 0;
            foreach (var mf in radice.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                for (var s = 0; s < mesh.subMeshCount; s++) triangoli += (int)(mesh.GetIndexCount(s) / 3);
            }
            UnityEngine.Object.DestroyImmediate(radice.gameObject);
            return firma.ToString().TrimEnd('\n') + "#" + triangoli;
        }

        static ulong Fnv(string testo)
        {
            var h = 14695981039346656037UL;
            foreach (var b in Encoding.UTF8.GetBytes(testo))
            {
                h ^= b;
                h *= 1099511628211UL;
            }
            return h;
        }

        [Test]
        public void Ricette_ColliderEAppigliComePrima_EHannoDettagli()
        {
            var configLuoghi = ScriptableObject.CreateInstance<ConfigLuoghi>();
            var citta = ScriptableObject.CreateInstance<ConfigCitta>();
            try
            {
                var p = new PezziLuoghi(configLuoghi, citta, default, config);
                var casi = new (string nome, Action<Transform, ImprontaLuogo, LuogoDati, PezziLuoghi> ricetta, ImprontaLuogo im, LuogoDati d, ulong atteso)[]
                {
                    ("Palazzo comunale", RicettePiazza.PalazzoComunale, new ImprontaLuogo(Vector2.zero, 100f, 84.5f, 36.5f), new LuogoDati { Nome = "Palazzo comunale", Altezza = 22f }, 7336472259458294677UL),
                    ("Palazzo Re Enzo", RicettePiazza.ReEnzo, new ImprontaLuogo(Vector2.zero, 284f, 30f, 52.8f), new LuogoDati { Nome = "Palazzo Re Enzo", Altezza = 24f }, 11066812776617619271UL),
                    ("Palazzo del Podestà", RicettePiazza.Podesta, new ImprontaLuogo(Vector2.zero, 192f, 64.5f, 18.4f), new LuogoDati { Nome = "Palazzo del Podestà", Altezza = 22f }, 17203165436574358904UL),
                    ("Torre dell'Orologio", RicettePiazza.TorreOrologio, new ImprontaLuogo(Vector2.zero, 104f, 10.7f, 7.8f), new LuogoDati { Nome = "Torre dell'Orologio", Altezza = 46.2f }, 15840264244868243384UL),
                    ("Torre dell'Arengo", RicettePiazza.Arengo, new ImprontaLuogo(Vector2.zero, 193f, 8.9f, 7.7f), new LuogoDati { Nome = "Torre dell'Arengo", Altezza = 47f }, 6779867618736743103UL),
                    ("San Petronio", RicettePiazza.SanPetronio, new ImprontaLuogo(Vector2.zero, 12f, 51f, 93.5f), new LuogoDati { Nome = "San Petronio", Altezza = 65.9f }, 6535420284482445116UL),
                };
                foreach (var caso in casi)
                {
                    var impronta = caso.nome == "San Petronio"
                        ? caso.im.Accorciata(Mathf.Min(caso.im.Profondita, configLuoghi.CampateCostruite * configLuoghi.CampataReale))
                        : caso.im;
                    var firma = FirmaRicetta(caso.ricetta, impronta, caso.d, p);
                    var parti = firma.Split('#');
                    Assert.AreEqual(caso.atteso, Fnv(parti[0]), caso.nome + ": collider o appigli cambiati\n" + parti[0]);
                    var triangoli = int.Parse(parti[1]);
                    Assert.LessOrEqual(triangoli, 8700, caso.nome + ": " + triangoli + " triangoli, tetto 8700");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(configLuoghi);
                UnityEngine.Object.DestroyImmediate(citta);
            }
        }
    }
}
