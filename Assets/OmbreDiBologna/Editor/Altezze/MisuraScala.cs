using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Misura nella scena Bologna 1506 il rapporto tra altezza delle facciate e larghezza della strada. Apre la scena
    /// comune e i quartieri, campiona le vie della pianta ogni <see cref="Passo"/> metri, lancia raggi orizzontali a
    /// <see cref="AltezzaOcchio"/> per la larghezza (facciata e, se c'è il portico, muro di fondo) e raggi orizzontali
    /// sopra il portico per la gronda. Per Piazza Maggiore scrive larghezza e lunghezza e le altezze dei palazzi.
    /// In batchmode: -executeMethod OmbreDiBologna.Editor.MisuraScala.DaRigaDiComando -uscita &lt;file.tsv&gt;
    /// </summary>
    public static class MisuraScala
    {
        const string ArgomentoUscita = "-uscita";
        const string NomePiazza = "Piazza Maggiore";
        /// <summary>Altezza degli occhi e dei raggi orizzontali, in metri di gioco (1,5 m reali).</summary>
        const float AltezzaOcchio = 1.5f;
        /// <summary>Passo dei campioni lungo l'asse della strada, in metri di gioco.</summary>
        const float Passo = 5f;
        /// <summary>Quota dei raggi per la facciata sopra il portico, in metri di gioco.</summary>
        const float AltezzaSopraPortico = 5.5f;
        /// <summary>Oltre questa distanza la facciata non è più quella della strada: il campione si scarta.</summary>
        const float DistanzaMassimaFacciata = 15f;
        /// <summary>Quanto il raggio orizzontale può scostarsi dal filo della facciata, in metri di gioco.</summary>
        const float TolleranzaFacciata = 1.2f;
        /// <summary>Quota massima cercata per la gronda, in metri reali.</summary>
        const float QuotaMassimaFacciata = 60f;
        const float PassoAltezza = 0.25f;
        /// <summary>Sotto questa cima un collider è un banco, una tenda o una persona, non un edificio.</summary>
        const float AltezzaMinimaMuro = 4f;
        /// <summary>Scarto ammesso tra la facciata e il muro di fondo di un portico (m di gioco).</summary>
        const float TolleranzaPortico = 1f;
        /// <summary>Distanze laterali dei raggi paralleli: uno passa sempre accanto a un pilastro del portico.</summary>
        static readonly float[] Scarti = { 0f, 0.6f, -0.6f, 1.2f, -1.2f, 1.8f, -1.8f, 2.4f, -2.4f, 3f, -3f };
        /// <summary>Quanto una facciata può scostarsi dalla mezza larghezza nominale della via (parti di essa).</summary>
        const float ScartoMinimoNominale = 0.4f;
        const float ScartoMassimoNominale = 2.2f;
        static readonly string[] PalazziPiazza = { "San Petronio", "Palazzo comunale", "Palazzo del Podestà" };

        /// <summary>Nome storico e nome della via in OpenStreetMap di oggi.</summary>
        readonly struct Via
        {
            public readonly string Nome;
            public readonly string Osm;

            public Via(string nome, string osm)
            {
                Nome = nome;
                Osm = osm;
            }
        }

        /// <summary>
        /// Strada San Donato oggi è Via Zamboni (la Via San Donato di OSM è fuori da Porta San Donato); il Mercato di Mezzo
        /// è Via Francesco Rizzoli, stretto a 6 m dalle correzioni del 1506. Il vicolo stretto è Via Clavature: la scena lo
        /// costruisce con case da entrambi i lati e la sua larghezza vera (6,2 m) è quella dichiarata dalla pianta.
        /// </summary>
        static readonly Via[] Vie =
        {
            new("Strada Maggiore", "Strada Maggiore"), new("Strada San Donato", "Via Zamboni"),
            new("Mercato di Mezzo", "Via Francesco Rizzoli"), new("Vicolo stretto (Via Clavature)", "Via Clavature"),
        };

        sealed class MisuraLato
        {
            public bool Trovato;
            public float Distanza;
            public float DistanzaMuro;
            public float Altezza;
            public Vector3 Punto;
        }

        sealed class RigaCampione
        {
            public string Strada;
            public float Ascissa;
            public Vector2 Punto;
            public Vector2 Direzione;
            public float Larghezza;
            public float LarghezzaMuri;
            public float AltezzaSinistra;
            public float AltezzaDestra;
            public float Rapporto;
        }

        public static void DaRigaDiComando()
        {
            try
            {
                var argomenti = Environment.GetCommandLineArgs();
                var uscita = Valore(argomenti, ArgomentoUscita) ?? throw new ArgumentException($"manca {ArgomentoUscita} <file.tsv>");
                Debug.Log(Misura(uscita));
                EditorApplication.Exit(0);
            }
            catch (Exception errore)
            {
                Debug.LogException(errore);
                EditorApplication.Exit(1);
            }
        }

        static string Valore(string[] argomenti, string nome)
        {
            var i = Array.IndexOf(argomenti, nome);
            return i >= 0 && i + 1 < argomenti.Length ? argomenti[i + 1] : null;
        }

        public static string Misura(string percorsoUscita)
        {
            EditorSceneManager.OpenScene(CostruttoreBologna.PercorsoScena, OpenSceneMode.Single);
            foreach (var quartiere in Quartieri.Tutti)
                EditorSceneManager.OpenScene(CostruttoreBologna.PercorsoQuartiere(quartiere), OpenSceneMode.Additive);
            Physics.SyncTransforms();

            var configPianta = StrumentiPianta.Config();
            var citta = AssetGenerati.Configurazione<ConfigCitta>("ConfigCitta");
            var pianta = StrumentiPianta.Costruisci(configPianta);
            var righe = new List<RigaCampione>();
            var riepiloghi = new List<string>();
            foreach (var via in Vie)
            {
                var campioniVia = MisuraVia(via, pianta, citta);
                righe.AddRange(campioniVia);
                riepiloghi.Add(Riepilogo(via.Nome, campioniVia));
                Debug.Log($"Misura {via.Nome} ({via.Osm}): {campioniVia.Count} campioni validi su {pianta.Strade.Count(s => s.Nome == via.Osm)} tratti.");
            }

            var piazza = Piazza(pianta);
            File.WriteAllText(percorsoUscita, Testo(righe, riepiloghi, piazza), new UTF8Encoding(false));
            return $"Misura scritta in {percorsoUscita}: {righe.Count} campioni, " +
                   $"{piazza.Luoghi.Count} altezze in {NomePiazza}. " + string.Join(" ", riepiloghi.Select(r => r.Split('\t').Last()));
        }

        static List<RigaCampione> MisuraVia(Via via, PiantaStorica pianta, ConfigCitta citta)
        {
            var righe = new List<RigaCampione>();
            foreach (var tratto in pianta.Strade.Where(s => s.Nome == via.Osm))
            {
                var attesa = Mathf.Max(0.5f, tratto.Larghezza * 0.5f);
                foreach (var campione in Campionamento.Lungo(tratto.Punti, Passo))
                {
                    var origine = new Vector3(campione.Punto.x, AltezzaOcchio, campione.Punto.y);
                    var avanti = new Vector3(campione.Direzione.x, 0f, campione.Direzione.y);
                    var sinistra = MisuratoreLato.Lato(origine, avanti, Campionamento.Sinistra(campione.Direzione), citta);
                    var destra = MisuratoreLato.Lato(origine, avanti, Campionamento.Destra(campione.Direzione), citta);
                    if (!FacciataDiStrada(sinistra, attesa) || !FacciataDiStrada(destra, attesa)) continue;
                    var larghezza = sinistra.Distanza + destra.Distanza;
                    if (larghezza <= 0f) continue;
                    var altezzaMedia = (sinistra.Altezza + destra.Altezza) * 0.5f;
                    righe.Add(new RigaCampione
                    {
                        Strada = via.Nome, Ascissa = campione.Ascissa, Punto = campione.Punto,
                        Direzione = campione.Direzione, Larghezza = larghezza,
                        LarghezzaMuri = sinistra.DistanzaMuro + destra.DistanzaMuro,
                        AltezzaSinistra = sinistra.Altezza, AltezzaDestra = destra.Altezza,
                        Rapporto = altezzaMedia > 0f ? altezzaMedia / larghezza : 0f,
                    });
                }
            }
            return righe;
        }

        /// <summary>
        /// Una facciata della via: trovata e alla distanza plausibile dalla mezza larghezza nominale. Così si scartano gli
        /// incroci, le piazze e le torri viste di traverso, dove non c'è una strada tra due muri.
        /// </summary>
        static bool FacciataDiStrada(MisuraLato lato, float attesa) =>
            lato.Trovato && lato.Distanza >= attesa * ScartoMinimoNominale && lato.Distanza <= attesa * ScartoMassimoNominale;

        /// <summary>Un lato della strada: prima facciata, muro di fondo del portico e altezza della gronda.</summary>
        static class MisuratoreLato
        {
            public static MisuraLato Lato(Vector3 origine, Vector3 avanti, Vector2 perpendicolare, ConfigCitta citta)
            {
                var verso = new Vector3(perpendicolare.x, 0f, perpendicolare.y).normalized;
                var primo = float.MaxValue;
                var punto = Vector3.zero;
                var scartoPrimo = 0f;
                var distanze = new List<float>();
                foreach (var scarto in Scarti)
                {
                    var partenza = origine + avanti * scarto;
                    foreach (var colpo in Physics.RaycastAll(partenza, verso, DistanzaMassimaFacciata, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (!Edificio(colpo.collider)) continue;
                        distanze.Add(colpo.distance);
                        if (colpo.distance < primo)
                        {
                            primo = colpo.distance;
                            punto = colpo.point;
                            scartoPrimo = scarto;
                        }
                    }
                }
                if (distanze.Count == 0) return new MisuraLato();
                var facciata = Mathf.Min(primo, DistanzaAlta(origine, avanti, verso, scartoPrimo, primo));
                var muro = MuroPortico(distanze, facciata, ConfigPortico(citta));
                var quota = QuotaFacciata(origine + avanti * scartoPrimo, verso, facciata);
                return new MisuraLato
                {
                    Trovato = quota > AltezzaMinimaMuro, Distanza = facciata, DistanzaMuro = muro,
                    Altezza = quota, Punto = punto,
                };
            }

            /// <summary>La facciata dei piani alti, sopra il portico: è il filo che dà la larghezza della strada.</summary>
            static float DistanzaAlta(Vector3 origine, Vector3 avanti, Vector3 verso, float scarto, float ripiego)
            {
                var partenza = new Vector3(origine.x, AltezzaSopraPortico, origine.z) + avanti * scarto;
                var distanza = float.MaxValue;
                foreach (var colpo in Physics.RaycastAll(partenza, verso, DistanzaMassimaFacciata, ~0, QueryTriggerInteraction.Ignore))
                    if (Edificio(colpo.collider)) distanza = Mathf.Min(distanza, colpo.distance);
                return distanza == float.MaxValue ? ripiego : distanza;
            }

            static float MuroPortico(List<float> distanze, float facciata, float profondita)
            {
                var fronte = facciata + profondita - TolleranzaPortico;
                var fondo = facciata + profondita + TolleranzaPortico;
                var muro = facciata;
                var migliore = float.MaxValue;
                foreach (var distanza in distanze)
                    if (distanza >= fronte && distanza <= fondo && distanza < migliore)
                    {
                        migliore = distanza;
                        muro = distanza;
                    }
                return muro;
            }

            /// <summary>
            /// La quota della gronda: l'ultima a cui un raggio orizzontale trova il muro al filo della facciata. Il tetto
            /// spiovente e le torri arretrate non contano.
            /// </summary>
            static float QuotaFacciata(Vector3 origine, Vector3 verso, float facciata)
            {
                var quota = 0f;
                var massima = facciata + TolleranzaFacciata;
                var minima = Mathf.Max(0f, facciata - TolleranzaFacciata);
                for (var altezza = AltezzaMinimaMuro; altezza <= QuotaMassimaFacciata; altezza += PassoAltezza)
                {
                    var partenza = new Vector3(origine.x, altezza, origine.z);
                    foreach (var colpo in Physics.RaycastAll(partenza, verso, massima, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (!Edificio(colpo.collider)) continue;
                        if (colpo.distance >= minima && colpo.distance <= massima) quota = altezza;
                    }
                }
                return quota;
            }
        }

        static float ConfigPortico(ConfigCitta citta) => citta != null ? citta.ProfonditaPortico : 3.5f;

        static bool Edificio(Collider collider) =>
            collider != null && !collider.isTrigger && collider.bounds.max.y >= AltezzaMinimaMuro;

        static string Riepilogo(string via, List<RigaCampione> righe)
        {
            var larghezze = righe.Select(r => r.Larghezza).ToList();
            var altezze = righe.Select(r => (r.AltezzaSinistra + r.AltezzaDestra) * 0.5f).ToList();
            var rapporti = righe.Select(r => r.Rapporto).Where(r => r > 0f).ToList();
            return string.Join('\t', "SINTESI", via, righe.Count, N(Statistica.Mediana(larghezze)),
                N(Statistica.Quartile(larghezze, 0.25f)), N(Statistica.Quartile(larghezze, 0.75f)),
                N(Statistica.Mediana(altezze)), N(Statistica.Mediana(rapporti)),
                N(Statistica.Quartile(rapporti, 0.25f)), N(Statistica.Quartile(rapporti, 0.75f)));
        }

        readonly struct AltezzaLuogo
        {
            public readonly float Altezza;

            public AltezzaLuogo(float altezza)
            {
                Altezza = altezza;
            }
        }

        sealed class DatiPiazza
        {
            public Estensioni Estensioni;
            public readonly List<(string Nome, AltezzaLuogo Altezza)> Luoghi = new();
        }

        static DatiPiazza Piazza(PiantaStorica pianta)
        {
            var piazza = pianta.Piazze.Where(p => p.Nome == NomePiazza)
                .OrderByDescending(p => Estensioni.Di(p.Punti).Larghezza * Estensioni.Di(p.Punti).Lunghezza).FirstOrDefault();
            var dati = new DatiPiazza();
            dati.Estensioni = piazza != null ? Estensioni.Di(piazza.Punti) : Estensioni.Di(new List<Vector2>());
            if (piazza == null) Debug.LogWarning($"Piazza: {NomePiazza} non trovata nella pianta.");
            foreach (var nome in PalazziPiazza)
            {
                var oggetto = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .FirstOrDefault(t => t.name == nome);
                if (oggetto == null)
                {
                    Debug.LogWarning($"Piazza: {nome} non trovato nella scena.");
                    dati.Luoghi.Add((nome, new AltezzaLuogo(0f)));
                    continue;
                }
                var renderer = oggetto.GetComponentsInChildren<Renderer>();
                if (renderer.Length == 0)
                {
                    Debug.LogWarning($"Piazza: {nome} non ha renderer.");
                    dati.Luoghi.Add((nome, new AltezzaLuogo(0f)));
                    continue;
                }
                var vertici = Vertici(oggetto);
                dati.Luoghi.Add((nome, new AltezzaLuogo(Cima(vertici))));
            }
            return dati;
        }

        /// <summary>I vertici delle mesh del luogo nello spazio locale del luogo (la torre accanto è un altro oggetto).</summary>
        static List<Vector3> Vertici(Transform oggetto)
        {
            var vertici = new List<Vector3>();
            foreach (var filtro in oggetto.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filtro.sharedMesh;
                if (mesh == null) continue;
                foreach (var vertice in VerticiDi(mesh))
                    vertici.Add(oggetto.InverseTransformPoint(filtro.transform.TransformPoint(vertice)));
            }
            return vertici;
        }

        /// <summary>
        /// I vertici della mesh; se è solo visiva (non leggibile: le mesh unite non si leggono più dalla CPU, prompt 8.2)
        /// si usano gli otto spigoli del suo rettangolo. La cima resta esatta, la larghezza no: le torri e i campanili
        /// non sono ruotati, quindi la misura che conta tiene.
        /// </summary>
        static IEnumerable<Vector3> VerticiDi(Mesh mesh)
        {
            if (mesh.isReadable) return mesh.vertices;
            var limiti = mesh.bounds;
            var spigoli = new List<Vector3>();
            foreach (var x in new[] { limiti.min.x, limiti.max.x })
                foreach (var y in new[] { limiti.min.y, limiti.max.y })
                    foreach (var z in new[] { limiti.min.z, limiti.max.z })
                        spigoli.Add(new Vector3(x, y, z));
            return spigoli;
        }

        static float Cima(List<Vector3> vertici) => vertici.Count == 0 ? 0f : vertici.Max(v => v.y);

        static string Testo(List<RigaCampione> righe, List<string> riepiloghi, DatiPiazza piazza)
        {
            var testo = new StringBuilder();
            testo.AppendLine("# Misura altezza facciate / larghezza strada, scena Bologna 1506 (pianta in scala 0,5, altezze reali).");
            testo.AppendLine("# Campioni: strada, ascissa (m di gioco), punto x e z (m di gioco), direzione, larghezza tra facciate");
            testo.AppendLine("# (m di gioco), larghezza tra i muri di fondo dei portici, altezza gronda a sinistra e a destra (m reali),");
            testo.AppendLine("# rapporto altezza media / larghezza.");
            testo.AppendLine(string.Join('\t', "strada", "ascissa", "x", "z", "direzione_x", "direzione_z", "larghezza",
                "larghezza_muri", "altezza_sx", "altezza_dx", "rapporto"));
            foreach (var riga in righe)
                testo.AppendLine(string.Join('\t', riga.Strada, N(riga.Ascissa), N(riga.Punto.x), N(riga.Punto.y),
                    N(riga.Direzione.x), N(riga.Direzione.y), N(riga.Larghezza), N(riga.LarghezzaMuri),
                    N(riga.AltezzaSinistra), N(riga.AltezzaDestra), N(riga.Rapporto)));
            testo.AppendLine("# Sintesi: strada, campioni, larghezza mediana e quartili (m di gioco), altezza mediana (m reali), rapporto mediano e quartili.");
            foreach (var riepilogo in riepiloghi) testo.AppendLine(riepilogo);
            testo.AppendLine("# Piazza: voce, valore in metri di gioco (larghezza est-ovest, lunghezza nord-sud) o reali (altezze).");
            testo.AppendLine(string.Join('\t', "PIAZZA", NomePiazza, "larghezza", N(piazza.Estensioni.Larghezza)));
            testo.AppendLine(string.Join('\t', "PIAZZA", NomePiazza, "lunghezza", N(piazza.Estensioni.Lunghezza)));
            foreach (var (nome, altezza) in piazza.Luoghi)
                testo.AppendLine(string.Join('\t', "LUOGO", nome, "altezza", N(altezza.Altezza)));
            return testo.ToString();
        }

        static string N(float valore) => valore.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
