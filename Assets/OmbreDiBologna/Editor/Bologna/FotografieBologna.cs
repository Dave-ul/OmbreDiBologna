using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Fotografa Bologna 1506 senza aprire l'Editor: apre la scena comune con i quartieri, punta una telecamera su alcune opere
    /// cercate per nome e salva un PNG per ognuna. In batchmode:
    /// -executeMethod OmbreDiBologna.Editor.FotografieBologna.DaRigaDiComando -uscita &lt;cartella&gt; [-soggetti "A|B"] [-dallalto]
    /// [-data AAAA-MM-GG] (le varianti dei luoghi di quel giorno; senza, quelle della prima missione)
    /// [-da &lt;gradi&gt;] (azimut da cui si guarda ogni opera, 0 nord e 90 est; senza, da sud-ovest)
    /// [-vicino] (ogni opera da 12 m davanti, ad altezza d'occhi: per lumi e fiaccole)
    /// [-ora &lt;ore&gt;] (ora solare del ciclo giorno-notte, per esempio 6.5 o 22; senza, quella iniziale della ConfigAtmosfera)
    /// [-inquadrature &lt;file.tsv&gt;] (invece delle opere: una foto per riga, con punto geografico, sguardo e campo, così le
    /// stesse inquadrature restano valide dopo un cambio di scala della pianta).
    /// </summary>
    public static class FotografieBologna
    {
        const string ArgomentoUscita = "-uscita";
        const string ArgomentoInquadrature = "-inquadrature";
        const string ArgomentoSoggetti = "-soggetti";
        const string ArgomentoDallAlto = "-dallalto";
        const string ArgomentoData = "-data";
        const string ArgomentoDa = "-da";
        const string ArgomentoOra = "-ora";
        const string ArgomentoVicino = "-vicino";
        const float DistanzaVicino = 12f;
        const float AltezzaOcchi = 1.7f;
        /// <summary>Quota della facciata verso cui guarda la foto da vicino, sopra gli occhi.</summary>
        const float AltezzaSguardo = 6f;
        const int Larghezza = 1600;
        const int Altezza = 900;
        const int Profondita = 24;
        const float CampoVisivo = 50f;
        const float LontanoMassimo = 5000f;
        /// <summary>Quota della veduta dall'alto, in parti della diagonale della città.</summary>
        const float QuotaVeduta = 0.9f;
        /// <summary>Distanza dalla quale si guarda un'opera, in parti del suo ingombro, e minimo in metri.</summary>
        const float DistanzaOpera = 1.6f;
        const float DistanzaMinima = 30f;
        const float AltezzaOpera = 1.6f;
        /// <summary>Azimut predefinito da cui si guarda un'opera: sud-ovest.</summary>
        const float AzimutPredefinito = 225f;
        /// <summary>Distanza da cui si fotografa un oggetto dell'arredo, ad altezza d'occhi e dal lato libero.</summary>
        const float DistanzaArredo = 5f;
        const float RaggioCameraArredo = 0.25f;
        const float PassoGradiArredo = 45f;
        const int DirezioniArredo = 8;
        /// <summary>Il muro non deve stare più vicino di così, se no la telecamera guarda dentro un muro.</summary>
        const float MargineVistaArredo = 0.5f;
        /// <summary>Campo visivo per gli oggetti bassi (botti, casse, secchi) e per quelli alti (pozzo, panni, edicola).</summary>
        const float CampoArredoPiccolo = 24f;
        const float CampoArredoGrande = 50f;
        /// <summary>Da qui in giù si cerca il selciato: più su si troverebbe la gronda della casa.</summary>
        const float QuotaRicercaSuoloArredo = 5f;
        /// <summary>Da dove si cerca il terreno sotto l'occhio: sopra ogni opera, compresa la cima dell'Asinelli.</summary>
        const float QuotaMassimaSuolo = 300f;
        const float LunghezzaRaggioSuolo = QuotaMassimaSuolo * 2f;

        static readonly string[] Predefiniti =
        {
            "Porta Maggiore", "Porta Galliera", "Porta Peradelli", "Grada", "Mulino 0", "Tintoria 0", "Torresotto di San Vitale",
            "Serraglio del Poggiale",
        };

        public static void DaRigaDiComando()
        {
            try
            {
                var argomenti = Environment.GetCommandLineArgs();
                var uscita = Valore(argomenti, ArgomentoUscita) ?? throw new ArgumentException($"manca {ArgomentoUscita} <cartella>");
                var data = Valore(argomenti, ArgomentoData) is { } testo ? DataStorica.Leggi(testo, false) : Missioni.Di(1).Data;
                float? ora = Valore(argomenti, ArgomentoOra) is { } ore ? float.Parse(ore, System.Globalization.CultureInfo.InvariantCulture) : null;
                if (Valore(argomenti, ArgomentoInquadrature) is { } file)
                {
                    Debug.Log(Inquadra(uscita, LettoreInquadrature.Leggi(File.ReadAllText(Percorso(file))), data, ora));
                    EditorApplication.Exit(0);
                    return;
                }
                var soggetti = Valore(argomenti, ArgomentoSoggetti)?.Split('|') ?? Predefiniti;
                var azimut = Valore(argomenti, ArgomentoDa) is { } gradi ? float.Parse(gradi, System.Globalization.CultureInfo.InvariantCulture) : AzimutPredefinito;
                vicino = Array.IndexOf(argomenti, ArgomentoVicino) >= 0;
                Debug.Log(Fotografa(uscita, soggetti, Array.IndexOf(argomenti, ArgomentoDallAlto) >= 0, data, azimut, ora));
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

        /// <summary>I percorsi passati in batchmode sono relativi alla cartella del progetto, che non è sempre quella corrente.</summary>
        static string Percorso(string percorso) =>
            Path.IsPathRooted(percorso) || File.Exists(percorso)
                ? percorso
                : Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", percorso);

        public static string Fotografa(string cartella, IEnumerable<string> soggetti, bool dallAlto, DataStorica data,
            float azimut = AzimutPredefinito, float? ora = null)
        {
            var camera = Prepara(cartella, data, ora);
            var fatte = new List<string> { Veduta(camera, cartella) };
            foreach (var soggetto in soggetti)
            {
                if (PostiArredo.ProvaNome(soggetto, out var tipo, out var indice))
                {
                    fatte.Add(Arredo(camera, soggetto, tipo, indice, cartella));
                    continue;
                }
                var opera = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == soggetto);
                if (opera == null)
                {
                    fatte.Add($"{soggetto}: non trovato");
                    continue;
                }
                fatte.Add(Opera(camera, opera, cartella, dallAlto, azimut));
            }
            Object.DestroyImmediate(camera.gameObject);
            return "Fotografie: " + string.Join("; ", fatte);
        }

        /// <summary>
        /// Apre la scena con i quartieri, applica le varianti e l'ora, poi scatta un PNG per ogni inquadratura. Il punto geografico
        /// passa dalla stessa proiezione e dalla stessa ConfigPianta delle case, quindi cambiare <c>ConfigPianta.Scala</c> non cambia
        /// dove si guarda (le distanze sì); la quota dell'occhio si misura dal terreno con un raggio verso il basso, salvo le
        /// inquadrature assolute.
        /// </summary>
        public static string Inquadra(string cartella, IEnumerable<Inquadratura> inquadrature, DataStorica data, float? ora = null)
        {
            var camera = Prepara(cartella, data, ora);
            var pianta = AssetGenerati.Configurazione<ConfigPianta>("ConfigPianta");
            var proiezione = new ProiezioneLocale(pianta.Origine, pianta.Scala);
            var fatte = new List<string>();
            foreach (var inquadratura in inquadrature)
            {
                camera.fieldOfView = inquadratura.Campo;
                camera.transform.SetPositionAndRotation(inquadratura.Posizione(proiezione, Suolo(inquadratura, proiezione)), inquadratura.Rotazione);
                fatte.Add(Scatta(camera, Path.Combine(cartella, inquadratura.Nome + ".png")));
            }
            Object.DestroyImmediate(camera.gameObject);
            return "Inquadrature: " + string.Join("; ", fatte);
        }

        static Camera Prepara(string cartella, DataStorica data, float? ora)
        {
            Directory.CreateDirectory(cartella);
            EditorSceneManager.OpenScene(CostruttoreBologna.PercorsoScena, OpenSceneMode.Single);
            foreach (var quartiere in Quartieri.Tutti)
                EditorSceneManager.OpenScene(CostruttoreBologna.PercorsoQuartiere(quartiere), OpenSceneMode.Additive);
            foreach (var luogo in Object.FindObjectsByType<VariantiLuogo>(FindObjectsInactive.Include, FindObjectsSortMode.None)) luogo.Applica(data);
            foreach (var neve in Object.FindObjectsByType<NeveCitta>(FindObjectsInactive.Include, FindObjectsSortMode.None)) neve.Applica(data);
            var ciclo = Object.FindFirstObjectByType<CicloGiornoNotte>();
            if (ciclo != null) ciclo.PortaAl(data, ora ?? AssetGenerati.Configurazione<ConfigAtmosfera>("ConfigAtmosfera").OraIniziale, true);
            suffisso = ora is { } h ? $"_ore_{h:0.#}".Replace(',', '.') : "";
            var camera = new GameObject("Fotografo").AddComponent<Camera>();
            camera.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            camera.fieldOfView = CampoVisivo;
            camera.farClipPlane = LontanoMassimo;
            return camera;
        }

        /// <summary>Quota del terreno sotto l'occhio, con un raggio verso il basso dall'alto.</summary>
        static float Suolo(Inquadratura inquadratura, ProiezioneLocale proiezione)
        {
            if (inquadratura.Assoluta) return 0f;
            var sopra = inquadratura.Posizione(proiezione, 0f) + Vector3.up * QuotaMassimaSuolo;
            if (Physics.Raycast(sopra, Vector3.down, out var urto, LunghezzaRaggioSuolo, ~0, QueryTriggerInteraction.Ignore))
                return urto.point.y;
            Debug.LogWarning($"Inquadratura {inquadratura.Nome}: nessun terreno sotto il punto, l'occhio va a quota {inquadratura.QuotaOcchio}");
            return 0f;
        }

        /// <summary>Aggiunto al nome dei file quando si sceglie l'ora.</summary>
        static string suffisso = "";
        static bool vicino;

        static string Veduta(Camera camera, string cartella)
        {
            var confini = Ingombro(Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Select(r => r.bounds).ToList());
            var diagonale = confini.size.magnitude;
            camera.transform.SetPositionAndRotation(confini.center + Vector3.up * (diagonale * QuotaVeduta), Quaternion.Euler(90f, 0f, 0f));
            return Scatta(camera, Path.Combine(cartella, $"veduta{suffisso}.png"));
        }

        /// <summary>Dall'azimut dato e dall'alto, sopra i tetti, a una distanza che lo fa stare tutto nell'inquadratura.</summary>
        static string Opera(Camera camera, Transform opera, string cartella, bool dallAlto, float azimut)
        {
            if (vicino) return DaVicino(camera, opera, cartella);
            var renderer = opera.GetComponentsInChildren<Renderer>();
            var collider = opera.GetComponentsInChildren<Collider>();
            var confini = renderer.Length > 0 ? Ingombro(renderer.Select(r => r.bounds).ToList())
                : collider.Length > 0 ? Ingombro(collider.Select(c => c.bounds).ToList())
                : new Bounds(opera.position, Vector3.one * DistanzaMinima);
            var distanza = Mathf.Max(DistanzaMinima, confini.size.magnitude * DistanzaOpera);
            var direzione = dallAlto ? new Vector3(0f, 1f, -0.05f).normalized : Sguardo(azimut);
            camera.transform.position = confini.center + direzione * distanza;
            camera.transform.LookAt(confini.center);
            var nome = opera.name.Replace(' ', '_') + (dallAlto ? "_dall_alto" : Mathf.Approximately(azimut, AzimutPredefinito) ? "" : $"_da_{azimut:0}");
            return Scatta(camera, Path.Combine(cartella, nome + suffisso + ".png"));
        }

        /// <summary>
        /// Davanti all'opera (lungo il suo asse Z) a <see cref="DistanzaVicino"/>, ad altezza d'occhi sul selciato. Il centro
        /// è quello dei renderer, non la posizione del gruppo: porte e luoghi sono gruppi all'origine e la posizione li
        /// farebbe fotografare tutti dallo stesso punto.
        /// </summary>
        static string DaVicino(Camera camera, Transform opera, string cartella)
        {
            var renderer = opera.GetComponentsInChildren<Renderer>();
            var collider = opera.GetComponentsInChildren<Collider>();
            var confini = renderer.Length > 0 ? Ingombro(renderer.Select(r => r.bounds).ToList())
                : collider.Length > 0 ? Ingombro(collider.Select(c => c.bounds).ToList())
                : new Bounds(opera.position, Vector3.one * DistanzaMinima);
            var avanti = Vector3.ProjectOnPlane(opera.forward, Vector3.up).normalized;
            if (avanti.sqrMagnitude < 0.5f) avanti = Vector3.forward;
            var centro = confini.center;
            // Dodici metri dalla faccia, non dal centro: un palazzo profondo 20 m avrebbe la telecamera dentro il muro.
            var estensione = Mathf.Abs(avanti.x) * confini.extents.x + Mathf.Abs(avanti.z) * confini.extents.z;
            var piede = centro + avanti * (estensione + DistanzaVicino);
            var quota = Physics.Raycast(new Vector3(piede.x, centro.y + QuotaMassimaSuolo, piede.z), Vector3.down,
                out var urto, LunghezzaRaggioSuolo, ~0, QueryTriggerInteraction.Ignore)
                ? urto.point.y
                : 0f;
            camera.transform.position = new Vector3(piede.x, quota + AltezzaOcchi, piede.z);
            camera.transform.LookAt(new Vector3(centro.x, quota + Mathf.Min(AltezzaSguardo, confini.max.y - quota), centro.z));
            return Scatta(camera, Path.Combine(cartella, opera.name.Replace(' ', '_') + "_vicino" + suffisso + ".png"));
        }

        /// <summary>
        /// L'oggetto n-esimo di un tipo dell'arredo, letto dal TSV del builder: cinque metri, ad altezza d'occhi, dal
        /// primo lato dove il muro non copre la vista (non da dentro il muro).
        /// </summary>
        static string Arredo(Camera camera, string soggetto, TipoArredo tipo, int indice, string cartella)
        {
            var percorso = Percorso(ArredoBologna.FilePosti);
            if (!File.Exists(percorso)) return $"{soggetto}: non trovato (manca {ArredoBologna.FilePosti})";
            var posto = PostiArredo.Trova(PostiArredo.Leggi(File.ReadAllText(percorso)), tipo, indice);
            if (posto == null) return $"{soggetto}: non trovato";
            camera.fieldOfView = CampoArredo(tipo);
            var bersaglio = new Vector3(posto.Posizione.x, 0f, posto.Posizione.y);
            var occhio = new Vector3(posto.Posizione.x, 0f, posto.Posizione.y);
            // Gli stenditoi si guardano di fianco: da davanti si vedrebbe solo il primo palo.
            // Gli altri oggetti si guardano di tre quarti (circa 35 gradi di lato), non di fronte.
            var inizio = tipo == TipoArredo.Stenditoi ? PassoGradiArredo : 35f;
            var meta = Mathf.Max(posto.Misura.x, posto.Misura.y) * 0.5f;
            for (var i = 0; i < DirezioniArredo; i++)
            {
                var gradi = posto.Imbardata + inizio + i * PassoGradiArredo;
                var radianti = gradi * Mathf.Deg2Rad;
                var direzione = new Vector3(Mathf.Sin(radianti), 0f, Mathf.Cos(radianti));
                var piede = occhio + direzione * DistanzaArredo;
                // Il selciato si misura dove sta la telecamera: sull'oggetto il raggio trova il gradino del portone.
                var suolo = SuoloArredo(new Vector2(piede.x, piede.z));
                piede.y = suolo + AltezzaOcchi;
                bersaglio = new Vector3(posto.Posizione.x, suolo + posto.Centro, posto.Posizione.y);
                if (Physics.CheckSphere(piede, RaggioCameraArredo, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.Raycast(piede, (bersaglio - piede).normalized, out var urto, DistanzaArredo,
                        ~0, QueryTriggerInteraction.Ignore) && urto.distance < DistanzaArredo - meta - MargineVistaArredo) continue;
                camera.transform.position = piede;
                camera.transform.LookAt(bersaglio);
                return Scatta(camera, Path.Combine(cartella, $"Arredo_{tipo}_{indice}{suffisso}.png"));
            }
            Debug.LogWarning($"{soggetto}: nessun lato libero a {DistanzaArredo} m, la foto salta");
            return $"{soggetto}: nessun lato libero";
        }

        static float CampoArredo(TipoArredo tipo) => tipo is TipoArredo.Botte or TipoArredo.Cassa or TipoArredo.Secchio
            or TipoArredo.Panca or TipoArredo.CatastaLegna or TipoArredo.SaccoCesta or TipoArredo.Carro
            ? CampoArredoPiccolo
            : CampoArredoGrande;

        /// <summary>
        /// Il selciato sotto l'oggetto: il raggio parte basso, se no contro la facciata trova la gronda del tetto e
        /// la telecamera finisce sui coppi invece che in strada.
        /// </summary>
        static float SuoloArredo(Vector2 punto)
        {
            var sopra = new Vector3(punto.x, QuotaRicercaSuoloArredo, punto.y);
            return Physics.Raycast(sopra, Vector3.down, out var urto, QuotaRicercaSuoloArredo * 2f, ~0, QueryTriggerInteraction.Ignore)
                ? urto.point.y
                : 0f;
        }

        /// <summary>Verso la telecamera: un passo diagonale in pianta (lungo l'azimut) e <see cref="AltezzaOpera"/> in su.</summary>
        static Vector3 Sguardo(float azimut)
        {
            var radianti = azimut * Mathf.Deg2Rad;
            var piano = new Vector3(Mathf.Sin(radianti), 0f, Mathf.Cos(radianti)) * Mathf.Sqrt(2f);
            return (piano + Vector3.up * AltezzaOpera).normalized;
        }

        static Bounds Ingombro(IReadOnlyList<Bounds> tutti)
        {
            var confini = tutti[0];
            foreach (var b in tutti) confini.Encapsulate(b);
            return confini;
        }

        public static string Scatta(Camera camera, string percorso)
        {
            var bersaglio = new RenderTexture(Larghezza, Altezza, Profondita);
            camera.targetTexture = bersaglio;
            camera.Render();
            RenderTexture.active = bersaglio;
            var immagine = new Texture2D(Larghezza, Altezza, TextureFormat.RGB24, false);
            immagine.ReadPixels(new Rect(0, 0, Larghezza, Altezza), 0, 0);
            immagine.Apply();
            File.WriteAllBytes(percorso, immagine.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(bersaglio);
            Object.DestroyImmediate(immagine);
            return Path.GetFileName(percorso);
        }
    }
}
