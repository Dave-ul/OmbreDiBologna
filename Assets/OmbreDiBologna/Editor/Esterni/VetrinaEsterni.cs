using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OmbreDiBologna.Editor
{
    /// <summary>Le configurazioni e le clip della vetrina, raccolte una volta sola.</summary>
    internal sealed class ContestoVetrina
    {
        public ConfigEsterni Config;
        public ConfigAtmosfera Atmosfera;
        public ConfigMateriali Stile;
        public ConfigPianta Pianta;
        public Dictionary<string, AnimationClip> Clip;
        public Light Sole;
        public float IntensitaSoleBase;
        public Light Riempi;
        public Camera Telecamera;
    }

    /// <summary>
    /// La vetrina fotografica degli asset esterni (prompt 9.2 B): crea in memoria una scena nuova con selciato e intonaco
    /// del gioco, sole e ambiente di Bologna dalla <see cref="ConfigAtmosfera"/> (come <see cref="CalcoloAtmosfera"/>), e
    /// scatta dieci PNG 1280x720. Non salva la scena e non la mette nella build. Scrive anche il bilancio degli asset in un
    /// TSV (triangoli per LOD e byte di texture, con <see cref="BilancioEsterni"/>). In batchmode:
    /// -executeMethod OmbreDiBologna.Editor.VetrinaEsterni.DaRigaDiComando -foto &lt;cartella&gt; -uscita &lt;file.tsv&gt;
    /// </summary>
    public static class VetrinaEsterni
    {
        public const string FileTsv = ImportaEsterni.FileTsv;
        public const string CartellaEsterni = ImportaEsterni.CartellaEsterni;
        const string ArgomentoFoto = "-foto";
        const string ArgomentoUscita = "-uscita";
        const string CieloGiorno = "PolyHaven/Cieli/kloofendal_48d_partly_cloudy_puresky.hdr";
        const string CieloAlba = "PolyHaven/Cieli/spruit_sunrise.hdr";
        const string CieloNotte = "PolyHaven/Cieli/satara_night_no_lamps.hdr";
        const string Cavallo = "OpenGameArt/Horse.fbx";
        const string ClipIdle = "Idle_Loop";

        static readonly string[] Abiti =
        {
            "Quaternius/Personaggi/Outfits/Male_Peasant.fbx",
            "Quaternius/Personaggi/Outfits/Female_Peasant.fbx",
            "Quaternius/Personaggi/Outfits/Male_Ranger.fbx",
            "Quaternius/Personaggi/Outfits/Female_Ranger.fbx",
        };

        static readonly string[] Acconciature =
        {
            "Quaternius/Personaggi/Acconciature/Hair_SimpleParted.fbx",
            "Quaternius/Personaggi/Acconciature/Hair_Long.fbx",
            "Quaternius/Personaggi/Acconciature/Hair_Buzzed.fbx",
            "Quaternius/Personaggi/Acconciature/Hair_Buns.fbx",
        };

        static readonly string[] Azioni = { "Sword_Attack", "Crouch_Idle_Loop", "Swim_Fwd_Loop", "ClimbUp_1m" };

        static readonly string[] CategorieDettaglio = { "Door", "Window", "Balcony", "Prop_Chimney" };

        public static void DaRigaDiComando()
        {
            try
            {
                var argomenti = Environment.GetCommandLineArgs();
                var foto = Valore(argomenti, ArgomentoFoto) ??
                           throw new ArgumentException($"manca {ArgomentoFoto} <cartella>");
                var uscita = Valore(argomenti, ArgomentoUscita) ??
                             throw new ArgumentException($"manca {ArgomentoUscita} <file.tsv>");
                Debug.Log(Vetrina(foto, uscita));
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

        public static string Vetrina(string cartellaFoto, string percorsoUscita)
        {
            var config = AssetGenerati.Configurazione<ConfigEsterni>("ConfigEsterni");
            var contesto = new ContestoVetrina
            {
                Config = config,
                Atmosfera = AssetGenerati.Configurazione<ConfigAtmosfera>("ConfigAtmosfera"),
                Stile = TextureMateriali.Configura(),
                Pianta = AssetGenerati.Configurazione<ConfigPianta>("ConfigPianta"),
                Clip = CaricaClip(),
            };
            Directory.CreateDirectory(cartellaFoto);
            var righe = LettoreEsterni.LeggiFile(FileTsv);
            var fallimenti = new List<string>();
            var azioni = new (string nome, Action esegui)[]
            {
                ("01-personaggi", () => FotoPersonaggi(contesto, cartellaFoto, false)),
                ("02-personaggi-azione", () => FotoPersonaggi(contesto, cartellaFoto, true)),
                ("03-cavallo", () => FotoCavallo(contesto, cartellaFoto)),
                ("04-oggetti-1", () => FotoOggetti(contesto, cartellaFoto, 0)),
                ("04-oggetti-2", () => FotoOggetti(contesto, cartellaFoto, 1)),
                ("05-dettagli", () => FotoDettagli(contesto, cartellaFoto)),
                ("06-particelle", () => FotoParticelle(contesto, cartellaFoto)),
                ("07-cieli-giorno", () => FotoCielo(contesto, cartellaFoto, "07-cieli-giorno", CieloGiorno, config.OraVetrina)),
                ("08-cieli-alba", () => FotoCielo(contesto, cartellaFoto, "08-cieli-alba", CieloAlba, config.OraAlba)),
                ("09-cieli-notte", () => FotoCielo(contesto, cartellaFoto, "09-cieli-notte", CieloNotte, config.OraNotte)),
                ("10-lod", () => FotoLod(contesto, cartellaFoto)),
            };
            foreach (var (nome, esegui) in azioni)
            {
                var percorso = Path.Combine(cartellaFoto, nome + ".png");
                try
                {
                    if (File.Exists(percorso)) File.Delete(percorso);
                    esegui();
                    if (!File.Exists(percorso) || new FileInfo(percorso).Length == 0)
                        fallimenti.Add($"{nome}: PNG non scritto");
                }
                catch (Exception errore)
                {
                    fallimenti.Add($"{nome}: {errore.Message}");
                    Debug.LogException(errore);
                }
            }
            // Dopo le scene nuove l'AssetDatabase può aver scaricato le configurazioni: si ricaricano prima del bilancio.
            contesto.Config = AssetGenerati.Configurazione<ConfigEsterni>("ConfigEsterni");
            contesto.Stile = TextureMateriali.Configura();
            var esito = BilancioEsterni.Calcola(Misura(contesto, righe), TettiEsterni.Da(contesto.Stile, contesto.Config));
            var finale = fallimenti.Count == 0 ? "ESITO ok" : "ESITO no: " + string.Join("; ", fallimenti);
            var testo = esito.Testo.TrimEnd() + "\n\n" + finale + "\n";
            var cartellaUscita = Path.GetDirectoryName(Path.GetFullPath(percorsoUscita));
            if (!string.IsNullOrEmpty(cartellaUscita)) Directory.CreateDirectory(cartellaUscita);
            File.WriteAllText(percorsoUscita, testo, new UTF8Encoding(false));
            return $"Vetrina: {azioni.Length - fallimenti.Count}/{azioni.Length} foto in {cartellaFoto}, " +
                   $"bilancio in {percorsoUscita} ({esito.Fuori.Count} voci fuori, {esito.LodiMancanti.Count} LOD mancanti); {finale}.";
        }

        static Dictionary<string, AnimationClip> CaricaClip()
        {
            var clip = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            foreach (var riga in LettoreEsterni.LeggiFile(FileTsv).Where(r => r.Tipo == LettoreEsterni.TipoAnimazione))
            {
                var percorso = $"{CartellaEsterni}/{riga.Destinazione}";
                foreach (var c in AssetDatabase.LoadAllAssetsAtPath(percorso).OfType<AnimationClip>())
                    if (!c.name.StartsWith("__preview__", StringComparison.Ordinal)) clip[c.name] = c;
            }
            return clip;
        }

        static float Aspetto(ConfigEsterni config) => config.LarghezzaFoto / (float)config.AltezzaFoto;

        /// <summary>Scena nuova in memoria, sole direzionale e telecamera; non si salva nulla.</summary>
        static void NuovaScena(ContestoVetrina contesto)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            contesto.Sole = new GameObject("Sole").AddComponent<Light>();
            contesto.Sole.type = LightType.Directional;
            contesto.Sole.shadows = LightShadows.Soft;
            RenderSettings.sun = contesto.Sole;
            contesto.Riempi = new GameObject("Riempi").AddComponent<Light>();
            contesto.Riempi.type = LightType.Directional;
            contesto.Riempi.shadows = LightShadows.None;
            contesto.Riempi.color = contesto.Config.ColoreLuceRiempi;
            // Luce di riempimento di tre quarti davanti alla figura, dalla parte della telecamera.
            contesto.Riempi.transform.rotation = Quaternion.Euler(22f, 28f, 0f);
            var oggetto = new GameObject("Telecamera");
            contesto.Telecamera = oggetto.AddComponent<Camera>();
            oggetto.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            contesto.Telecamera.fieldOfView = contesto.Config.CampoVisivo;
            contesto.Telecamera.farClipPlane = contesto.Config.LontanoTelecamera;
            contesto.Telecamera.clearFlags = CameraClearFlags.Skybox;
        }

        /// <summary>Come <see cref="CicloGiornoNotte.Applica"/> ma in Edit mode: sole, ambiente, nebbia dalla ConfigAtmosfera.</summary>
        static void ApplicaOra(ContestoVetrina contesto, float ora)
        {
            var config = contesto.Atmosfera;
            var data = Missioni.Di(1).Data;
            var sole = PosizioneSole.Calcola(CalendarioSolare.GiornoDellAnno(data), ora,
                (float)contesto.Pianta.OrigineLatitudine, config.ObliquitaEclittica);
            var stato = CalcoloAtmosfera.Calcola(sole, ora, CalendarioSolare.StagioneDi(data), config);
            contesto.Sole.transform.rotation = Quaternion.LookRotation(-sole.Direzione);
            contesto.Sole.intensity = stato.IntensitaSole;
            contesto.IntensitaSoleBase = stato.IntensitaSole;
            contesto.Sole.color = stato.ColoreSole;
            contesto.Sole.enabled = stato.IntensitaSole > 0f;
            var luce = contesto.Config.ColoreLuceRiempi;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(stato.AmbienteCielo, luce, 0.25f);
            RenderSettings.ambientEquatorColor = Color.Lerp(stato.AmbienteOrizzonte, luce, 0.25f);
            RenderSettings.ambientGroundColor = Color.Lerp(stato.AmbienteSuolo, luce, 0.15f);
            contesto.Riempi.intensity = contesto.Config.IntensitaLuceRiempi * Mathf.Clamp01(sole.Elevazione / 12f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = stato.DensitaNebbia;
            RenderSettings.fogColor = stato.ColoreNebbia;
            DynamicGI.UpdateEnvironment();
        }

        static void FotoPersonaggi(ContestoVetrina contesto, string cartella, bool azione)
        {
            NuovaScena(contesto);
            ApplicaOra(contesto, contesto.Config.OraVetrina);
            VetrinaScena.CreaSuolo(contesto, 24f);
            var oggetti = new List<GameObject>();
            for (var i = 0; i < Abiti.Length; i++)
            {
                var clip = azione ? Azioni[i] : ClipIdle;
                var x = (i - (Abiti.Length - 1) * 0.5f) * contesto.Config.SpaziaturaPersonaggi;
                var personaggio = VetrinaScena.CreaPersonaggio(contesto, Abiti[i], Acconciature[i], clip);
                personaggio.transform.SetPositionAndRotation(new Vector3(x, 0f, 0f),
                    Quaternion.Euler(0f, contesto.Config.RotazionePersonaggi, 0f));
                oggetti.Add(personaggio);
            }
            foreach (var oggetto in oggetti)
                Debug.Log($"[Vetrina] figura alta {VetrinaScena.Ingombro(new[] { oggetto }).size.y:0.00} m");
            VetrinaScena.Inquadra(contesto.Telecamera, VetrinaScena.Ingombro(oggetti),
                new Vector3(0f, 0.12f, -1f), contesto.Config, Aspetto(contesto.Config));
            VetrinaScena.Scatta(contesto.Telecamera,
                Path.Combine(cartella, (azione ? "02-personaggi-azione" : "01-personaggi") + ".png"), contesto.Config);
        }

        static void FotoCavallo(ContestoVetrina contesto, string cartella)
        {
            NuovaScena(contesto);
            ApplicaOra(contesto, contesto.Config.OraVetrina);
            VetrinaScena.CreaSuolo(contesto, 16f);
            var cavallo = VetrinaScena.Istanzia(Cavallo);
            VetrinaScena.Inquadra(contesto.Telecamera, VetrinaScena.Ingombro(new[] { cavallo }),
                new Vector3(0.45f, 0.22f, -1f), contesto.Config, Aspetto(contesto.Config));
            VetrinaScena.Scatta(contesto.Telecamera, Path.Combine(cartella, "03-cavallo.png"), contesto.Config);
        }

        static void FotoOggetti(ContestoVetrina contesto, string cartella, int parte)
        {
            NuovaScena(contesto);
            ApplicaOra(contesto, contesto.Config.OraVetrina);
            VetrinaScena.CreaSuolo(contesto, 30f);
            var tutte = LettoreEsterni.LeggiFile(FileTsv)
                .Where(r => r.Tipo == LettoreEsterni.TipoOggetto && r.Fonte == "Quaternius").ToList();
            var meta = (tutte.Count + 1) / 2;
            var righe = parte == 0 ? tutte.Take(meta).ToList() : tutte.Skip(meta).ToList();
            var oggetti = righe.Select(r => VetrinaScena.Istanzia(r.Destinazione)).ToList();
            var misure = oggetti.Select(g => VetrinaScena.Ingombro(new[] { g })).ToList();
            var passo = misure.Max(m => Mathf.Max(m.size.x, Mathf.Max(m.size.y, m.size.z))) *
                        contesto.Config.FattoreSpaziaturaOggetti;
            var colonne = Mathf.CeilToInt(Mathf.Sqrt(oggetti.Count));
            var numeroRighe = Mathf.CeilToInt(oggetti.Count / (float)colonne);
            var minimoZ = float.MaxValue;
            for (var i = 0; i < oggetti.Count; i++)
            {
                var b = misure[i];
                var x = (i % colonne - (colonne - 1) * 0.5f) * passo;
                var z = (i / colonne - (numeroRighe - 1) * 0.5f) * passo;
                oggetti[i].transform.position = new Vector3(x - b.center.x, -b.min.y, z - b.center.z);
                minimoZ = Mathf.Min(minimoZ, z + b.center.z - b.size.z);
            }
            var popolano = VetrinaScena.CreaPersonaggio(contesto, Abiti[0], Acconciature[0], ClipIdle);
            popolano.transform.SetPositionAndRotation(
                new Vector3(-colonne * 0.5f * passo - contesto.Config.SpaziaturaPersonaggi, 0f, minimoZ),
                Quaternion.Euler(0f, contesto.Config.RotazionePersonaggi, 0f));
            var altezza = VetrinaScena.Ingombro(new[] { popolano }).size.y;
            Debug.Log($"[Vetrina] oggetti {parte + 1}: figura di scala alta {altezza:0.00} m");
            var daInquadrare = new List<GameObject>(oggetti) { popolano };
            VetrinaScena.Inquadra(contesto.Telecamera, VetrinaScena.Ingombro(daInquadrare),
                new Vector3(0f, 0.45f, -1f), contesto.Config, Aspetto(contesto.Config));
            VetrinaScena.Scatta(contesto.Telecamera,
                Path.Combine(cartella, $"04-oggetti-{parte + 1}.png"), contesto.Config);
        }

        static bool DettaglioDaVetrina(string destinazione)
        {
            var nome = Path.GetFileNameWithoutExtension(destinazione);
            return CategorieDettaglio.Any(c => nome.StartsWith(c, StringComparison.Ordinal));
        }

        static int OrdineDettaglio(string destinazione)
        {
            var nome = Path.GetFileNameWithoutExtension(destinazione);
            for (var i = 0; i < CategorieDettaglio.Length; i++)
                if (nome.StartsWith(CategorieDettaglio[i], StringComparison.Ordinal)) return i;
            return CategorieDettaglio.Length;
        }

        static float AltezzaDettaglio(ContestoVetrina contesto, string destinazione, Bounds b)
        {
            var nome = Path.GetFileNameWithoutExtension(destinazione);
            var quota = nome.StartsWith("Window", StringComparison.Ordinal) ? contesto.Config.AltezzaFinestreDettagli
                : nome.StartsWith("Balcony", StringComparison.Ordinal) ? contesto.Config.AltezzaBalconeDettagli
                : nome.StartsWith("Prop_Chimney", StringComparison.Ordinal) ? contesto.Config.AltezzaMuroDettagli
                : 0f;
            return quota - b.min.y;
        }

        static void FotoDettagli(ContestoVetrina contesto, string cartella)
        {
            NuovaScena(contesto);
            ApplicaOra(contesto, contesto.Config.OraVetrina);
            VetrinaScena.CreaSuolo(contesto, 30f);
            var righe = LettoreEsterni.LeggiFile(FileTsv)
                .Where(r => r.Tipo == LettoreEsterni.TipoDettaglio && DettaglioDaVetrina(r.Destinazione))
                .OrderBy(r => OrdineDettaglio(r.Destinazione)).ToList();
            var oggetti = righe.Select(r => VetrinaScena.Istanzia(r.Destinazione)).ToList();
            var misure = oggetti.Select(g => VetrinaScena.Ingombro(new[] { g })).ToList();
            var larghezzaMuro = misure.Sum(m => Mathf.Max(0.1f, m.size.x)) +
                                contesto.Config.SpazioDettagli * Mathf.Max(0, oggetti.Count - 1) +
                                2f * contesto.Config.MargineMuroDettagli;
            var muro = VetrinaScena.MuroIntonacato(contesto, larghezzaMuro, contesto.Config.AltezzaMuroDettagli);
            var cursore = -larghezzaMuro * 0.5f + contesto.Config.MargineMuroDettagli;
            for (var i = 0; i < oggetti.Count; i++)
            {
                var b = misure[i];
                var larghezza = Mathf.Max(0.1f, b.size.x);
                var centroX = cursore + larghezza * 0.5f;
                var comignolo = Path.GetFileNameWithoutExtension(righe[i].Destinazione)
                    .StartsWith("Prop_Chimney", StringComparison.Ordinal);
                var z = comignolo
                    ? contesto.Config.SpessoreMuroDettagli * 0.5f - b.center.z
                    : -b.max.z;
                oggetti[i].transform.position = new Vector3(centroX - b.center.x,
                    AltezzaDettaglio(contesto, righe[i].Destinazione, b), z);
                cursore += larghezza + contesto.Config.SpazioDettagli;
            }
            var daInquadrare = new List<GameObject>(oggetti) { muro };
            VetrinaScena.Inquadra(contesto.Telecamera, VetrinaScena.Ingombro(daInquadrare),
                new Vector3(0f, 0.08f, -1f), contesto.Config, Aspetto(contesto.Config));
            VetrinaScena.Scatta(contesto.Telecamera, Path.Combine(cartella, "05-dettagli.png"), contesto.Config);
        }

        static void FotoParticelle(ContestoVetrina contesto, string cartella)
        {
            NuovaScena(contesto);
            ApplicaOra(contesto, contesto.Config.OraVetrina);
            RenderSettings.skybox = null;
            contesto.Telecamera.clearFlags = CameraClearFlags.SolidColor;
            contesto.Telecamera.backgroundColor = Color.black;
            var righe = LettoreEsterni.LeggiFile(FileTsv)
                .Where(r => r.Tipo == LettoreEsterni.TipoParticella).ToList();
            var lato = contesto.Config.LatoParticella;
            var passo = lato * Mathf.Max(1f, contesto.Config.SpaziaturaParticelle);
            var colonne = Mathf.CeilToInt(Mathf.Sqrt(righe.Count));
            var numeroRighe = Mathf.CeilToInt(righe.Count / (float)colonne);
            var altezza = numeroRighe * passo;
            var sfondo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sfondo.name = "Sfondo scuro";
            sfondo.transform.localScale = new Vector3(colonne * passo + lato, altezza + lato, lato * 0.2f);
            sfondo.transform.position = new Vector3(0f, altezza * 0.5f, lato * 0.6f);
            sfondo.GetComponent<Renderer>().sharedMaterial = VetrinaScena.MaterialeUnlit(new Color(0.08f, 0.09f, 0.12f));
            var oggetti = new List<GameObject>();
            for (var i = 0; i < righe.Count; i++)
            {
                var percorsoTexture = $"{CartellaEsterni}/{righe[i].Destinazione}";
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(percorsoTexture) ??
                              throw new InvalidOperationException($"Manca la texture {percorsoTexture}.");
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = Path.GetFileNameWithoutExtension(righe[i].Destinazione);
                quad.transform.localScale = new Vector3(lato, lato, 1f);
                var x = (i % colonne - (colonne - 1) * 0.5f) * passo;
                var y = altezza * 0.5f + ((numeroRighe - 1) * 0.5f - i / colonne) * passo;
                quad.transform.position = new Vector3(x, y, 0f);
                quad.GetComponent<Renderer>().sharedMaterial = VetrinaScena.MaterialeParticella(contesto.Config, texture);
                oggetti.Add(quad);
            }
            VetrinaScena.Inquadra(contesto.Telecamera, VetrinaScena.Ingombro(new[] { sfondo }),
                new Vector3(0f, 0.03f, -1f), contesto.Config, Aspetto(contesto.Config));
            VetrinaScena.Scatta(contesto.Telecamera, Path.Combine(cartella, "06-particelle.png"), contesto.Config);
        }

        static void FotoCielo(ContestoVetrina contesto, string cartella, string nome, string relativo, float ora)
        {
            NuovaScena(contesto);
            ApplicaOra(contesto, ora);
            RenderSettings.skybox = VetrinaScena.MaterialeCielo(contesto.Config, $"{CartellaEsterni}/{relativo}");
            VetrinaScena.CreaSuolo(contesto, 40f);
            var casa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            casa.name = "Casa";
            var larghezza = contesto.Config.LarghezzaCasaCielo;
            var altezza = contesto.Config.AltezzaCasaCielo;
            casa.transform.localScale = new Vector3(larghezza, altezza, larghezza);
            casa.transform.position = new Vector3(0f, altezza * 0.5f, contesto.Config.DistanzaCasaCielo);
            var metri = Mathf.Max(0.01f, contesto.Stile.MetriDi(TipoSuperficie.Intonaco));
            casa.GetComponent<Renderer>().sharedMaterial = VetrinaScena.MaterialeSuperficie(contesto,
                TipoSuperficie.Intonaco, Color.white, new Vector2(larghezza / metri, altezza / metri));
            contesto.Telecamera.transform.SetPositionAndRotation(
                new Vector3(0f, contesto.Config.AltezzaOcchi, 0f),
                Quaternion.Euler(-contesto.Config.InclinazioneCielo, 0f, 0f));
            VetrinaScena.Scatta(contesto.Telecamera, Path.Combine(cartella, nome + ".png"), contesto.Config);
        }

        static void FotoLod(ContestoVetrina contesto, string cartella)
        {
            NuovaScena(contesto);
            ApplicaOra(contesto, contesto.Config.OraVetrina);
            VetrinaScena.CreaSuolo(contesto, 120f);
            foreach (var distanza in new[]
                     {
                         contesto.Config.DistanzaLodVicino, contesto.Config.DistanzaLodMedio,
                         contesto.Config.DistanzaLodLontano,
                     })
            {
                var personaggio = VetrinaScena.CreaPersonaggio(contesto, Abiti[0], Acconciature[0], ClipIdle);
                personaggio.transform.SetPositionAndRotation(new Vector3(0f, 0f, distanza),
                    Quaternion.Euler(0f, contesto.Config.RotazionePersonaggi, 0f));
            }
            contesto.Telecamera.transform.SetPositionAndRotation(
                new Vector3(0f, contesto.Config.AltezzaOcchiLod, 0f), Quaternion.identity);
            VetrinaScena.Scatta(contesto.Telecamera, Path.Combine(cartella, "10-lod.png"), contesto.Config);
        }

        /// <summary>Una riga di misura per asset dell'elenco: triangoli per LOD dai modelli, byte stimati dalle texture.</summary>
        static List<RigaMisuraEsterno> Misura(ContestoVetrina contesto, IReadOnlyList<RigaEsterno> righe)
        {
            var misure = new List<RigaMisuraEsterno>();
            foreach (var riga in righe)
            {
                var percorso = $"{CartellaEsterni}/{riga.Destinazione}";
                var misura = new RigaMisuraEsterno { Asset = riga.Destinazione, Tipo = riga.Tipo };
                // Le parti singole e i corpi base dei personaggi restano nel TSV come informazione: il bilancio
                // misura il personaggio composto (somma dei pezzi allo stesso LOD).
                if (riga.Tipo == LettoreEsterni.TipoPersonaggio &&
                    !PersonaggiEsterni.FiguraDi(riga.Destinazione, out _, out _)) misura.SoloInformazione = true;
                if (riga.Tipo is LettoreEsterni.TipoTexture or LettoreEsterni.TipoParticella or LettoreEsterni.TipoCielo)
                {
                    var texture = AssetDatabase.LoadAssetAtPath<Texture>(percorso);
                    misura.ByteTexture = VetrinaScena.ByteTexture(texture, riga.Tipo);
                }
                else
                {
                    var percorsoMisura = AlleggeritiEsterni.Esiste(riga.Destinazione)
                        ? AlleggeritiEsterni.Percorso(riga.Destinazione)
                        : percorso;
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(percorsoMisura);
                    if (prefab != null) misura.TriangoliLod = VetrinaScena.TriangoliPerLod(prefab);
                }
                misure.Add(misura);
            }
            return misure;
        }
    }
}
