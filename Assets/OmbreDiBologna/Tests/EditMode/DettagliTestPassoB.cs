using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Prove delle correzioni del passo B: volta, abbaino, sporto, banco, gronda, cortile, UV del suolo, culling, semi.</summary>
    public class DettagliTestPassoB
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

        StileCasa Stile(bool portico = true)
        {
            return new StileCasa
            {
                Muro = TipoMuro.Intonaco,
                Porta = TipoPortaCasa.Portone,
                Finestre = new[] { portico ? string.Empty : AtlanteEdifici.Inferriata, AtlanteEdifici.FinestraArcoAcuto, AtlanteEdifici.Scuri },
                Sostegno = TipoSostegno.Mattone,
                Soffitto = TipoSoffitto.Volte,
                Gronda = TipoGronda.Dentelli,
                Comignolo = FormaComignolo.Semplice,
            };
        }

        [Test]
        public void Volta_CrocieraCentroAltoEBordiBassi_FacciaInGiu()
        {
            var casa = DettagliDiProva.Casa(citta, 8f, 3, true, "Via Prova", 1, 0, 1);
            var pezzi = DettagliCasa.Crea(casa, Stile(), citta, config);
            var volta = pezzi.Single(p => p.Nome == "Volta");
            Assert.AreEqual(8, volta.Triangoli, "la crociera semplificata ha 8 triangoli");
            var alto = citta.AltezzaPortico - config.QuotaChiaveVolta;
            var basso = citta.AltezzaPortico - config.AltezzaVolta;
            var alti = 0;
            var bassi = 0;
            foreach (var v in volta.Dati.Vertici)
            {
                if (Mathf.Abs(v.y - alto) < 1e-3f) alti++;
                else if (Mathf.Abs(v.y - basso) < 1e-3f) bassi++;
                else Assert.Fail("quota della volta inattesa: " + v.y);
            }
            Assert.Greater(alti, 0);
            Assert.Greater(bassi, 0);
            foreach (var n in volta.Dati.Normali) Assert.Less(n.y, -0.1f, "la faccia della volta deve guardare in giù");
        }

        [Test]
        public void Abbaino_FinestraLargaAlmenoSeiDieci_NonSuperaIlColmo()
        {
            var casa = DettagliDiProva.Casa(citta, 9f, 3, false, "Via Prova", 2, 0, 1);
            casa.HaAltana = false;
            casa.HaComignolo = false;
            var stile = Stile(false);
            stile.Sporto = false;
            stile.Abbaino = true;
            stile.CoppiRialzati = false;
            var pezzi = DettagliCasa.Crea(casa, stile, citta, config);
            var abbaino = pezzi.Where(p => p.Nome.StartsWith("Abbaino")).ToList();
            Assert.IsNotEmpty(abbaino);
            var colmo = casa.AltezzaFacciata + Tetto.AltezzaColmo(casa.Profondita, citta.Gronda, citta.PendenzaFalde);
            foreach (var p in abbaino)
                foreach (var v in p.Dati.Vertici)
                    Assert.LessOrEqual(v.y, colmo + 1e-3f, p.Nome + " supera il colmo");
            var finestra = pezzi.Single(p => p.Nome == "Abbaino finestra");
            var mini = finestra.Dati.Vertici.Min(v => v.x);
            var maxi = finestra.Dati.Vertici.Max(v => v.x);
            Assert.GreaterOrEqual(maxi - mini, 0.6f - 1e-3f, "finestra dell'abbaino troppo stretta");
            Assert.IsTrue(abbaino.Any(p => p.Nome == "Abbaino"));
            Assert.IsTrue(abbaino.Any(p => p.Nome == "Abbaino tetto"));
            Assert.IsTrue(abbaino.Any(p => p.Nome == "Abbaino fianchi"));
        }

        [Test]
        public void DavanzaleDoppioRimosso_ArchivoltoSopraLaCornice()
        {
            var casa = DettagliDiProva.Casa(citta, 8f, 3, true, "Via Prova", 3, 0, 1);
            var stile = Stile();
            var pezzi = DettagliCasa.Crea(casa, stile, citta, config);
            Assert.IsFalse(pezzi.Any(p => p.Nome.StartsWith("Davanzale")), "i davanzali sono doppioni delle cornici");
            var archivolto = pezzi.First(p => p.Nome.StartsWith("Archivolto"));
            var pavimento = citta.AltezzaPortico;
            var baseAttesa = pavimento + citta.AltezzaDavanzale + citta.AltezzaFinestra;
            Assert.GreaterOrEqual(archivolto.Dati.Vertici.Min(v => v.y), baseAttesa - 1e-3f, "l'archivolto galleggia sopra la finestra");
        }

        [Test]
        public void SportoNonOltreLaCornice_BancoAlMassimoTrentaCentimetri_UltimoPianoAltoComeGliAltri()
        {
            var casa = DettagliDiProva.Casa(citta, 8f, 3, false, "Via Prova", 4, 0, 1);
            var stile = Stile(false);
            stile.Sporto = true;
            stile.Porta = TipoPortaCasa.Bottega;
            stile.BancoInMuratura = false;
            stile.HaInsegna = false;
            var pezzi = DettagliCasa.Crea(casa, stile, citta, config);
            foreach (var p in pezzi.Where(p => p.Nome.StartsWith("Mensola sporto") || p.Nome == "Fascia sporto"))
                Assert.LessOrEqual(p.Dati.Vertici.Max(v => v.z), citta.SporgenzaCornice + 0.05f + 1e-3f, p.Nome + " sporge oltre il marcapiano");
            var banco = pezzi.Single(p => p.Nome == "Banco");
            Assert.LessOrEqual(banco.Dati.Vertici.Max(v => v.z), 0.3f + 1e-3f, "il banco sporge più di 0,3 m");
            var ultima = pezzi.First(p => p.Nome.StartsWith("Finestra 2-"));
            var altezza = ultima.Dati.Vertici.Max(v => v.y) - ultima.Dati.Vertici.Min(v => v.y);
            Assert.AreEqual(citta.AltezzaFinestra, altezza, 1e-3f, "l'ultimo piano deve avere la stessa altezza delle altre finestre");
            Assert.AreEqual(1f, config.FattoreAltezzaUltimoPiano, 1e-4f);
        }

        [Test]
        public void Gronda_StaSottoLaFalda()
        {
            var casa = DettagliDiProva.Casa(citta, 8f, 3, false, "Via Prova", 5, 0, 1);
            var pezzi = DettagliCasa.Crea(casa, Stile(false), citta, config);
            var gronda = pezzi.Single(p => p.Nome == "Gronda");
            foreach (var v in gronda.Dati.Vertici)
            {
                var quota = casa.AltezzaFacciata + Tetto.QuotaFalda(v.z, casa.Profondita, citta.Gronda, citta.PendenzaFalde);
                Assert.LessOrEqual(v.y, quota + 1e-3f, "la gronda buca la falda");
                Assert.LessOrEqual(v.z, citta.Gronda + 1e-3f);
            }
        }

        [Test]
        public void Cortile_FinestreSempliciSulRetroEBallatoioEntroNovantaCentimetri()
        {
            var trovatoBallatoio = false;
            for (var i = 0; i < 40; i++)
            {
                var casa = DettagliDiProva.Casa(citta, 8f, 3, true, "Via Prova", 6, 0, i);
                casa.HaAltana = false;
                casa.HaComignolo = false;
                var stile = Stile();
                stile.Abbaino = false;
                stile.CoppiRialzati = false;
                var pezzi = DettagliCasa.Crea(casa, stile, citta, config);
                var corte = pezzi.Where(p => p.Nome.StartsWith("Finestra cortile")).ToList();
                Assert.That(corte.Count, Is.InRange(2, 4), "una o due finestre per piano sopra il terra");
                foreach (var p in corte)
                {
                    Assert.AreEqual(-1f, p.Dati.Normali[0].z, 1e-3f, "la finestra del cortile guarda verso il cortile");
                    Assert.Less(p.Dati.Vertici[0].z, -casa.Profondita, "la finestra del cortile sta sul muro di dietro");
                    Assert.IsFalse(p.Dettaglio, "la finestra del cortile sta nella mesh di base");
                }
                var ballatoio = pezzi.FirstOrDefault(p => p.Nome == "Ballatoio");
                if (ballatoio == null) continue;
                trovatoBallatoio = true;
                Assert.GreaterOrEqual(ballatoio.Dati.Vertici.Min(v => v.z), -casa.Profondita - 0.9f - 1e-3f, "il ballatoio sporge più di 0,9 m");
            }
            Assert.IsTrue(trovatoBallatoio, "nessun ballatoio su 40 case");
        }

        [Test]
        public void UvSuolo_Float16SottoUnSessantaquattresimoSuUnRasterGrande()
        {
            var grande = new RettangoloSuolo(new Vector2(-1500f, -1500f), new Vector2(1500f, 1500f));
            var pezzi = UvSuolo.Spezza(grande, UvSuolo.LunghezzaMassima);
            Assert.Greater(pezzi.Count, 1);
            var massimo = 0f;
            foreach (var p in pezzi)
            {
                Assert.LessOrEqual(p.Massimo.x - p.Minimo.x, UvSuolo.LunghezzaMassima + 1e-3f);
                Assert.LessOrEqual(p.Massimo.y - p.Minimo.y, UvSuolo.LunghezzaMassima + 1e-3f);
                var uv = UvSuolo.UvQuadrato(p.Minimo, p.Massimo, 1.5f);
                foreach (var c in uv)
                {
                    massimo = Mathf.Max(massimo, Mathf.Abs(c.x - Float16(c.x)));
                    massimo = Mathf.Max(massimo, Mathf.Abs(c.y - Float16(c.y)));
                }
            }
            Assert.Less(massimo, 1f / 64f, "errore Float16 " + massimo);
            var area = pezzi.Sum(p => (p.Massimo.x - p.Minimo.x) * (p.Massimo.y - p.Minimo.y));
            Assert.AreEqual(3000f * 3000f, area, 1e-1f, "lo spezzamento perde o cambia area");
        }

        [Test]
        public void UvPoligoni_SpezzatiEOmbrettoIntero()
        {
            var poligono = new List<Vector2> { new(-80f, -80f), new(80f, -80f), new(80f, 80f), new(-80f, 80f) };
            var pezzi = UvSuolo.PoligoniSpezzati(poligono, 60f);
            Assert.Greater(pezzi.Count, 1);
            foreach (var p in pezzi)
            {
                var min = p.Aggregate(Vector2.positiveInfinity, Vector2.Min);
                var max = p.Aggregate(Vector2.negativeInfinity, Vector2.Max);
                Assert.LessOrEqual(max.x - min.x, 60f + 1e-3f);
                Assert.LessOrEqual(max.y - min.y, 60f + 1e-3f);
                var uv = UvSuolo.UvCentrate(p, 1.5f, out var spostamento);
                Assert.AreEqual(Mathf.Floor(spostamento.x), spostamento.x);
                Assert.AreEqual(Mathf.Floor(spostamento.y), spostamento.y);
                Assert.LessOrEqual(uv.Max(c => Mathf.Abs(c.x)), 20.1f, "UV ancora troppo grandi");
            }
        }

        [Test]
        public void CullingDettagli_MetteLaDistanzaELasciaGliAltriLivelli()
        {
            var esistenti = new float[32];
            esistenti[3] = 123f;
            var dopo = DistanzeCulling.ConLivello(esistenti, 11, 70f);
            Assert.AreEqual(32, dopo.Length);
            Assert.AreEqual(70f, dopo[11], 1e-4f);
            Assert.AreEqual(123f, dopo[3], 1e-4f);
            Assert.AreEqual(0f, dopo[0], 1e-4f);
            Assert.AreEqual(0f, esistenti[11], 1e-4f, "non deve toccare l'array passato");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => DistanzeCulling.ConLivello(esistenti, 32, 70f));
        }

        [Test]
        public void Corpo_SemeDiversoPerOgniCorpo_MuriPerIsolato()
        {
            var corpo = DettagliDiProva.Corpo(3);
            var stili = new HashSet<string>();
            var primo = SceltaStileCasa.MuroCinta(1506, 12, 0, config);
            for (var i = 0; i < 20; i++)
            {
                var stile = SceltaStileCasa.ScegliPerCorpo(corpo, "Via Prova", 1506, config, null, 12, i);
                stili.Add($"{stile.Muro}|{stile.Porta}|{stile.Gronda}|{stile.Sostegno}|{stile.Finestre[1]}");
                Assert.AreEqual(primo, SceltaStileCasa.MuroCinta(1506, 12, i, config), "il muro di cinta deve dipendere dall'isolato, non dal tratto");
            }
            Assert.Greater(stili.Count, 2, "i corpi dello stesso isolato hanno sempre lo stesso stile");
            int mattone = 0, intonaco = 0, scrostato = 0;
            for (var isolato = 0; isolato < 200; isolato++)
            {
                var tipo = SceltaStileCasa.MuroCinta(1506, isolato, 0, config);
                if (tipo == TipoMuro.MattoneAVista) mattone++;
                else if (tipo == TipoMuro.Intonaco) intonaco++;
                else if (tipo == TipoMuro.IntonacoScrostato) scrostato++;
                else Assert.Fail("tipo di muro di cinta sconosciuto");
            }
            Assert.Greater(mattone, intonaco, "i muri di cinta sono in prevalenza di mattoni");
            Assert.LessOrEqual(scrostato, intonaco, "lo scrostato è il più raro");
            Assert.Greater(scrostato, 0, "nessun muro scrostato");
        }

        [TestCase(0f)]
        [TestCase(30f)]
        [TestCase(45f)]
        [TestCase(90f)]
        [TestCase(135f)]
        [TestCase(200f)]
        public void ProiezioneAtlante_QuadVerticaleRuotato_RiquadroInteroDrittoNonSpecchiato(float gradi)
        {
            var materiali = ConfigMateriali.Predefinita();
            try
            {
                var atlante = new AtlanteEdifici(materiali.Riquadri, 1f / 512f);
                var mesh = new DatiMesh();
                GeometriaDettagli.PannelloAtlante(mesh, -0.5f, 0.5f, 1f, 2.4f, 0.02f);
                var rotazione = Quaternion.Euler(0f, gradi, 0f);
                var vertici = mesh.Vertici.Select(v => rotazione * v).ToArray();
                var normali = mesh.Normali.Select(n => rotazione * n).ToArray();
                var triangoli = mesh.Triangoli.ToArray();
                var uv = ProiezioneAtlante.Riquadri(vertici, normali, triangoli, atlante, AtlanteEdifici.PortaBottega);
                var area = materiali.Riquadri.Single(r => r.Nome == AtlanteEdifici.PortaBottega).Area;
                var x0 = area.xMin + atlante.Margine;
                var y0 = area.yMin + atlante.Margine;
                var x1 = area.xMax - atlante.Margine;
                var y1 = area.yMax - atlante.Margine;
                var normale = rotazione * Vector3.forward;
                var destra = Vector3.Cross(Vector3.up, normale).normalized;
                var us = vertici.Select(v => Vector3.Dot(v, destra)).ToArray();
                var umin = us.Min();
                var umax = us.Max();
                var ymin = vertici.Min(v => v.y);
                var ymax = vertici.Max(v => v.y);
                for (var i = 0; i < vertici.Length; i++)
                {
                    var atteso = new Vector2(
                        Mathf.Lerp(x0, x1, (us[i] - umin) / (umax - umin)),
                        Mathf.Lerp(y0, y1, (vertici[i].y - ymin) / (ymax - ymin)));
                    Assert.AreEqual(atteso.x, uv[i].x, 1e-4f, gradi + ": U");
                    Assert.AreEqual(atteso.y, uv[i].y, 1e-4f, gradi + ": V");
                }
                var angoli = uv.Select(c => new Vector2(Mathf.Round(c.x * 1000f) / 1000f, Mathf.Round(c.y * 1000f) / 1000f)).Distinct().ToList();
                foreach (var angolo in new[] { (x0, y0), (x1, y0), (x1, y1), (x0, y1) })
                    Assert.IsTrue(angoli.Any(c => Mathf.Abs(c.x - angolo.Item1) < 1e-3f && Mathf.Abs(c.y - angolo.Item2) < 1e-3f),
                        gradi + ": manca l'angolo " + angolo);
                var alto = vertici.Select((v, i) => (v, i)).OrderByDescending(p => p.v.y).First().i;
                var basso = vertici.Select((v, i) => (v, i)).OrderBy(p => p.v.y).First().i;
                Assert.Greater(uv[alto].y, uv[basso].y, gradi + ": V non cresce verso l'alto");
                var piuDestra = vertici.Select((v, i) => (v, i)).OrderByDescending(p => Vector3.Dot(p.v, destra)).First().i;
                var piuSinistra = vertici.Select((v, i) => (v, i)).OrderBy(p => Vector3.Dot(p.v, destra)).First().i;
                Assert.Greater(uv[piuDestra].x, uv[piuSinistra].x, gradi + ": U specchiata");
            }
            finally
            {
                Object.DestroyImmediate(materiali);
            }
        }

        [Test]
        public void VerticeUv32_TieneLeUvGrandiAFloat32()
        {
            Assert.AreEqual(24, System.Runtime.InteropServices.Marshal.SizeOf<VerticeUv32>());
            var uv = new Vector2(12345.678f, -9876.543f);
            var vertice = new VerticeUv32(new Vector3(1f, 2f, 3f), Vector3.up, uv);
            Assert.AreEqual(uv.x, vertice.Uv.x, 1e-3f);
            Assert.AreEqual(uv.y, vertice.Uv.y, 1e-3f);
        }

        static float Float16(float v)
        {
            if (Mathf.Abs(v) < 1e-6f) return 0f;
            var esponente = Mathf.FloorToInt(Mathf.Log(Mathf.Abs(v), 2f));
            var passo = Mathf.Pow(2f, esponente - 10);
            return Mathf.Round(v / passo) * passo;
        }
    }
}
