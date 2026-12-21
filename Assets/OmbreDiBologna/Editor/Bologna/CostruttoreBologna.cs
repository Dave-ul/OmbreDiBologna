using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Ricostruisce da zero Bologna nel 1506 sulla pianta storica. La scena comune "Bologna1506" tiene cielo, sole, il suolo
    /// scavato dove passa l'acqua, piazze, orti, mura, porte, torresotti, canali, mulini, tintorie, i luoghi principali (prefab
    /// con le varianti degli anni, vedi <see cref="CostruttoreLuoghi"/>), le torri di osservazione con la mappa dei punti d'interesse
    /// (<see cref="CostruttoreOsservazione"/>), luce e atmosfera con il ciclo del giorno (<see cref="CostruttoreAtmosfera"/>) e
    /// Lucio in Piazza Maggiore; torri gentilizie e campanili stanno negli isolati; gli isolati, ognuno con la sua mesh unita, i collider sui pezzi e un gruppo di appigli, stanno nella scena del loro
    /// quartiere, aperta in modo additivo da <see cref="CaricatoreQuartieri"/>.
    /// </summary>
    public static class CostruttoreBologna
    {
        public const string PercorsoScena = AssetGenerati.CartellaScene + "/Bologna1506.unity";

        /// <summary>La fonte delle texture dei materiali per questa costruzione (config, generate o CC0).</summary>
        public static FonteMateriali Fonte = FonteMateriali.Config;
        public const string CartellaQuartieri = AssetGenerati.CartellaScene + "/Bologna1506";
        const string Menu = "Ombre/Ricostruisci Bologna 1506";
        const string CartellaDati = "Assets/OmbreDiBologna/Dati";
        const string PrefissoMesh = "Bologna_";
        const float QuotaPiazze = 0.02f;
        const float QuotaOrti = 0.03f;
        const float ByteInMegabyte = 1024f * 1024f;
        /// <summary>Il tetto delle case accanto al palazzo, dove aspetta Nerina, è più basso delle ali del palazzo.</summary>
        const float RapportoAltezzaTetti = 2f / 3f;

        [MenuItem(Menu)]
        public static void DaMenu() => Debug.Log(Costruisci());

        /// <summary>Punto d'ingresso per -executeMethod in batchmode: esce con 0 se le scene sono salvate.</summary>
        public static void DaRigaDiComando()
        {
            try
            {
                Fonte = FonteDaArgomenti(Environment.GetCommandLineArgs());
                Debug.Log($"Materiali da {Fonte}: " + Costruisci());
                EditorApplication.Exit(0);
            }
            catch (Exception errore)
            {
                Debug.LogException(errore);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>La fonte dei materiali dalla riga di comando; senza l'argomento vale la configurazione.</summary>
        static FonteMateriali FonteDaArgomenti(string[] argomenti)
        {
            var indice = Array.IndexOf(argomenti, "-fonte-materiali");
            if (indice < 0 || indice + 1 >= argomenti.Length) return FonteMateriali.Config;
            var valore = argomenti[indice + 1];
            if (Enum.TryParse<FonteMateriali>(valore, true, out var fonte)) return fonte;
            throw new ArgumentException($"-fonte-materiali {valore}: serve generate, cc0 o config.");
        }

        public static string PercorsoQuartiere(Quartiere quartiere) => $"{CartellaQuartieri}/{Quartieri.NomeScena(quartiere)}.unity";

        public static string Costruisci()
        {
            var orologio = System.Diagnostics.Stopwatch.StartNew();
            AssetGenerati.AssicuraCartella(CartellaQuartieri);
            // Le impostazioni di import dei suoni si riapplicano prima di leggere le configurazioni.
            CostruttoreAudio.Prepara();
            // Prima di caricare le configurazioni: la generazione fa un Refresh che ricarica gli asset.
            CostruttoreMissioni.Genera();
            // I crediti dei titoli di coda si copiano in Generati prima di montare la scena.
            var creditiTitoli = CostruttoreTitoli.Prepara();
            var stile = TextureMateriali.Configura();
            TextureMateriali.Prepara(stile, Fonte);
            var dettagliAsset = AssetGenerati.Configurazione<ConfigDettagli>("ConfigDettagli");
            var dettagli = ScriptableObject.CreateInstance<ConfigDettagli>();
            EditorUtility.CopySerialized(dettagliAsset, dettagli);
            dettagli.hideFlags = HideFlags.HideAndDontSave;
            LivelliFisici.Assicura(LivelliFisici.Dettagli);
            var configPianta = StrumentiPianta.Config();
            // Le altezze si leggono e si controllano prima di tutto: un errore nel file ferma il builder.
            var altezze = AltezzeBologna.Carica();
            var citta = altezze.Citta();
            var isolati = AssetGenerati.Configurazione<ConfigIsolati>("ConfigIsolati");
            var confini = AssetGenerati.Configurazione<ConfigQuartieri>("ConfigQuartieri");
            var errori = confini.Errori();
            if (errori.Count > 0) throw new InvalidOperationException("ConfigQuartieri: " + string.Join(" ", errori));
            var pianta = StrumentiPianta.Costruisci(configPianta);
            var (torri, conventi, campanili) = Luoghi(configPianta, altezze);
            var (configMura, configCanali) = altezze.Opere();
            var configAcqua = AssetGenerati.Configurazione<ConfigAcqua>("ConfigAcqua");
            var opere = OpereBologna.Calcola(pianta, configPianta, configMura, configCanali);
            var luoghi = CostruttoreLuoghi.Calcola(configPianta, AssetGenerati.Configurazione<ConfigLuoghi>("ConfigLuoghi"),
                altezze.Tabella);
            var disposta = DisposizioneBologna.Disponi(pianta, citta, isolati, altezze.Case, altezze.Config, torri, conventi,
                opere.Ingombri().Concat(luoghi.Ingombri()).ToList());
            var resocontoAltezze = altezze.Confronta(disposta, configMura, configCanali);
            var podesta = luoghi.Luoghi.FirstOrDefault(l => l.Dati.Nome == PianoMissioneBologna.NomePodesta)
                          ?? throw new InvalidOperationException("Bologna 1506: manca il Palazzo del Podestà fra i luoghi.");
            var guardie = AssetGenerati.Configurazione<ConfigGuardie>("ConfigGuardie");
            var pianoMissione = PianoMissioneBologna.Calcola(podesta.Impronta, pianta.Piazze, disposta, opere.Opifici, citta,
                guardie.DistanzaVista);
            var distanzaRonde = PianoMissioneBologna.DistanzaMinimaRonde(pianoMissione);
            var distanzaNecessaria = guardie.DistanzaVista + PianoMissioneBologna.MargineRonde;
            if (distanzaRonde < distanzaNecessaria)
                throw new InvalidOperationException(
                    $"Missione 1: le ronde passano a {distanzaRonde:0.0} m dai bandi o dal cammino di ser Anselmo, ne servono {distanzaNecessaria:0.0}.");
            var configAttrezzi = AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi");

            var comune = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sole = AmbienteScena.CreaCieloESole();
            var materiali = new MaterialiCitta(citta, TextureMateriali.Configura(), Fonte);
            var orto = MaterialiStile.Superficie("Citta_Orto", TextureMateriali.Configura(), TipoSuperficie.Orto, Fonte, Color.white);
            var muro = MaterialiPalestra.TintaUnita("Citta_Muro", isolati.Muro);
            var archivio = new ArchivioMeshUnite();
            var radiceComune = Gruppo("Bologna 1506", null);
            CreaSuolo(radiceComune, pianta, disposta, materiali, orto, archivio, TextureMateriali.Configura(), opere, configCanali, citta, dettagli);
            var resocontoOpere = opere.Costruisci(radiceComune, citta, materiali, archivio, TextureMateriali.Configura(), Fonte);
            var resocontoLuoghi = luoghi.Costruisci(radiceComune, pianta, citta, materiali, archivio, TextureMateriali.Configura(), Fonte, dettagli);
            CreaCaricatore();
            var lucio = CreaLucio(pianoMissione.PartenzaLucio, configAttrezzi);
            CostruttoreTaccuino.Monta(lucio,
                PostiTaccuino(pianta, luoghi, opere, torri, AssetGenerati.Configurazione<ConfigLuoghi>("ConfigLuoghi")),
                out var resocontoTaccuino);
            var resocontoOsservazione = CostruttoreOsservazione.Costruisci(radiceComune, new CostruttoreOsservazione.Ingressi
                {
                    Luoghi = luoghi.Luoghi, Disposta = disposta, Porte = opere.Porte, Conventi = conventi, Campanili = campanili,
                }, AssetGenerati.Configurazione<ConfigOsservazione>("ConfigOsservazione"), materiali.Legno,
                lucio.gameObject.AddComponent<OsservatoreLucio>());
            var resocontoAtmosfera = CostruttoreAtmosfera.Costruisci(radiceComune, new CostruttoreAtmosfera.Ingressi
                {
                    Sole = sole, Latitudine = (float)configPianta.OrigineLatitudine, Case = disposta.Isolati.SelectMany(i => i.Case),
                    ProfonditaPortico = citta.ProfonditaPortico, Porte = opere.Porte, Mura = configMura,
                    Luoghi = luoghi.Luoghi, Legno = materiali.Legno,
                }, AssetGenerati.Configurazione<ConfigAtmosfera>("ConfigAtmosfera"));
            var hud = CostruttoreHud.Costruisci(lucio.gameObject);
            CostruttoreTitoli.Costruisci(radiceComune, creditiTitoli);
            var resocontoMappa = CostruttoreMappa.Costruisci(lucio);
            CostruttoreSchermate.Costruisci(lucio, true);
            CostruttoreSchermate.CreaCaricamento();
            var petronio = luoghi.Luoghi.FirstOrDefault(l => l.Dati.Nome == "San Petronio");
            CostruttoreAudio.PerLucio(radiceComune, lucio.gameObject,
                petronio != null
                    ? new Vector3(petronio.Impronta.Centro.x, petronio.Dati.Altezza, petronio.Impronta.Centro.y)
                    : new Vector3(0f, 60f, 0f), CentriMulini(opere.Opifici));

            var radici = Quartieri.Tutti.ToDictionary(q => q, q => Gruppo(Quartieri.Nome(q), null));
            var conteggio = new Conteggio();
            var catalogo = new CatalogoMesh(citta);
            var costruttore = new CostruttoreCasa(citta, materiali, catalogo, dettagli);
            var osservate = new HashSet<string>(File.ReadAllLines(Path.Combine(CartellaDati, "osservazione-1506.tsv"))
                .Where(r => r.Length > 0 && !r.StartsWith("#") && !r.StartsWith("nome\t")).Select(r => r.Split('\t')[0]));
            var corpi = new CostruttoreCorpi(citta, isolati, materiali, muro, dettagli, campanili, osservate);
            foreach (var isolato in disposta.Isolati)
            {
                var quartiere = Quartieri.Di(new Vector3(isolato.Centro.x, 0f, isolato.Centro.y), Vector3.zero, confini);
                CreaIsolato(isolato, Gruppo($"Isolato {isolato.Indice}", radici[quartiere]), costruttore, corpi, archivio, conteggio,
                    TextureMateriali.Configura(), dettagli);
            }
            var livelloGiocatore = LivelliFisici.Assicura(LivelliFisici.Giocatore);
            var ostacoliGuardie = (LayerMask)(Physics.DefaultRaycastLayers & ~(1 << livelloGiocatore) & ~LivelliGioco.Persone);
            var configMissioni = AssetGenerati.Configurazione<ConfigMissioni>("ConfigMissioni");
            var configNotorieta = AssetGenerati.Configurazione<ConfigNotorieta>("ConfigNotorieta");
            var configCombattimento = AssetGenerati.Configurazione<ConfigCombattimento>("ConfigCombattimento");
            var livelloGuardie = LivelliFisici.Assicura(LivelliFisici.Guardie);
            var livelloFolla = LivelliFisici.Assicura(LivelliFisici.Folla);
            var resocontoMissione = MissioneBologna.Costruisci(radiceComune, pianoMissione, lucio, hud, lucio.GetComponent<NotorietaLucio>(),
                configMissioni, configNotorieta, configAttrezzi, guardie, configCombattimento, livelloGuardie, livelloFolla, ostacoliGuardie,
                out var radiceIlBando);

            var palazzo = luoghi.Luoghi.FirstOrDefault(l => l.Dati.Nome == "Palazzo Bentivoglio")
                          ?? throw new InvalidOperationException("Bologna 1506: manca il Palazzo Bentivoglio fra i luoghi.");
            var scuderie = luoghi.Luoghi.FirstOrDefault(l => l.Dati.Nome == "Scuderie dei Bentivoglio")
                           ?? throw new InvalidOperationException("Bologna 1506: mancano le scuderie dei Bentivoglio.");
            // La NavMesh della missione 1 fa operazioni sugli asset che ricaricano le configurazioni: si rileggono qui.
            citta = altezze.Citta();
            configMissioni = AssetGenerati.Configurazione<ConfigMissioni>("ConfigMissioni");
            configNotorieta = AssetGenerati.Configurazione<ConfigNotorieta>("ConfigNotorieta");
            configCombattimento = AssetGenerati.Configurazione<ConfigCombattimento>("ConfigCombattimento");
            configAttrezzi = AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi");
            guardie = AssetGenerati.Configurazione<ConfigGuardie>("ConfigGuardie");
            (_, configCanali) = altezze.Opere();
            configAcqua = AssetGenerati.Configurazione<ConfigAcqua>("ConfigAcqua");
            var configAtmosfera = AssetGenerati.Configurazione<ConfigAtmosfera>("ConfigAtmosfera");
            materiali = new MaterialiCitta(citta, TextureMateriali.Configura(), Fonte);
            var tintoriaFuga = TintoriaVicina(opere.Opifici, palazzo.Impronta.Centro);
            var postiFuga = PianoMissioneFuga.Calcola(palazzo.Impronta, scuderie.Impronta, tintoriaFuga,
                configCanali, configAcqua, configPianta.Scala);
            var missioneFuga = AssetDatabase.LoadAssetAtPath<Missione>(CostruttoreMissioni.PercorsoLaNotteDellaFuga)
                               ?? throw new InvalidOperationException($"Manca l'asset {CostruttoreMissioni.PercorsoLaNotteDellaFuga}.");
            var resocontoFuga = MissioneFuga.Costruisci(radiceComune, postiFuga, palazzo.Impronta, missioneFuga, lucio, hud,
                lucio.GetComponent<NotorietaLucio>(), configMissioni, configNotorieta, configAttrezzi, guardie, configCombattimento,
                configAtmosfera, materiali, livelloGuardie, livelloFolla, ostacoliGuardie, out var radiceFuga);
            radiceFuga.gameObject.SetActive(false);

            // La NavMesh della fuga ricarica gli asset: si rileggono prima di montare l'ingresso del papa.
            configMissioni = AssetGenerati.Configurazione<ConfigMissioni>("ConfigMissioni");
            configNotorieta = AssetGenerati.Configurazione<ConfigNotorieta>("ConfigNotorieta");
            configAttrezzi = AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi");
            guardie = AssetGenerati.Configurazione<ConfigGuardie>("ConfigGuardie");
            configCombattimento = AssetGenerati.Configurazione<ConfigCombattimento>("ConfigCombattimento");
            var configFolla = AssetGenerati.Configurazione<ConfigFolla>("ConfigFolla");
            var postiIngresso = PianoMissioneIngresso.Calcola(pianta);
            var missioneIngresso = AssetDatabase.LoadAssetAtPath<Missione>(CostruttoreMissioni.PercorsoLIngressoDelPapa)
                                   ?? throw new InvalidOperationException($"Manca l'asset {CostruttoreMissioni.PercorsoLIngressoDelPapa}.");
            var resocontoIngresso = MissioneIngresso.Costruisci(radiceComune, postiIngresso, missioneIngresso, lucio, hud,
                lucio.GetComponent<NotorietaLucio>(), configMissioni, configNotorieta, configAttrezzi, guardie, configCombattimento,
                configFolla, livelloGuardie, livelloFolla, ostacoliGuardie, archivio, out var radiceIngresso);
            radiceIngresso.gameObject.SetActive(false);
            var imbardataIngresso = ImbardataVerso(postiIngresso.PartenzaLucio, postiIngresso.PercorsoCorteo[0]);

            // La NavMesh dell'ingresso ricarica gli asset: si rileggono anche per la missione 4.
            citta = altezze.Citta();
            configMissioni = AssetGenerati.Configurazione<ConfigMissioni>("ConfigMissioni");
            configNotorieta = AssetGenerati.Configurazione<ConfigNotorieta>("ConfigNotorieta");
            configAttrezzi = AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi");
            guardie = AssetGenerati.Configurazione<ConfigGuardie>("ConfigGuardie");
            configCombattimento = AssetGenerati.Configurazione<ConfigCombattimento>("ConfigCombattimento");
            configAtmosfera = AssetGenerati.Configurazione<ConfigAtmosfera>("ConfigAtmosfera");
            materiali = new MaterialiCitta(citta, TextureMateriali.Configura(), Fonte);
            var sanPetronio = luoghi.Luoghi.FirstOrDefault(l => l.Dati.Nome == "San Petronio")
                              ?? throw new InvalidOperationException("Bologna 1506: manca San Petronio fra i luoghi.");
            var asinelli = luoghi.Luoghi.FirstOrDefault(l => l.Dati.Nome == "Torre degli Asinelli")
                           ?? throw new InvalidOperationException("Bologna 1506: manca la Torre degli Asinelli.");
            var garisenda = luoghi.Luoghi.FirstOrDefault(l => l.Dati.Nome == "Torre Garisenda")
                            ?? throw new InvalidOperationException("Bologna 1506: manca la Torre Garisenda.");
            var configLuoghi = AssetGenerati.Configurazione<ConfigLuoghi>("ConfigLuoghi");
            var postiAsinelli = PianoMissioneAsinelli.Calcola(sanPetronio.Impronta, asinelli.Impronta, asinelli.Dati.Altezza,
                garisenda.Impronta, disposta, configLuoghi, citta);
            var missioneAsinelli = AssetDatabase.LoadAssetAtPath<Missione>(CostruttoreMissioni.PercorsoIlLumeDellAsinelli)
                                   ?? throw new InvalidOperationException(
                                       $"Manca l'asset {CostruttoreMissioni.PercorsoIlLumeDellAsinelli}.");
            var configLanterne = AssetGenerati.Configurazione<ConfigLanterne>("ConfigLanterne");
            var resocontoAsinelli = MissioneAsinelli.Costruisci(radiceComune, postiAsinelli, missioneAsinelli, lucio, hud,
                lucio.GetComponent<NotorietaLucio>(), configMissioni, configNotorieta, configAttrezzi, guardie, configCombattimento,
                configAtmosfera, configLanterne, materiali, livelloGuardie, livelloFolla, ostacoliGuardie, out var radiceAsinelli);
            radiceAsinelli.gameObject.SetActive(false);
            var imbardataAsinelli = ImbardataVerso(postiAsinelli.PartenzaLucio, postiAsinelli.BaseAsinelli);

            // La NavMesh delle Due Torri ricarica gli asset: si rileggono anche per il Guasto.
            configMissioni = AssetGenerati.Configurazione<ConfigMissioni>("ConfigMissioni");
            configNotorieta = AssetGenerati.Configurazione<ConfigNotorieta>("ConfigNotorieta");
            configAttrezzi = AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi");
            guardie = AssetGenerati.Configurazione<ConfigGuardie>("ConfigGuardie");
            configCombattimento = AssetGenerati.Configurazione<ConfigCombattimento>("ConfigCombattimento");
            configAtmosfera = AssetGenerati.Configurazione<ConfigAtmosfera>("ConfigAtmosfera");
            // configFolla è già quella letta per l'ingresso del papa, più su.
            var configGuasto = AssetGenerati.Configurazione<ConfigGuasto>("ConfigGuasto");
            materiali = new MaterialiCitta(citta, TextureMateriali.Configura(), Fonte);
            var postiGuasto = PianoMissioneGuasto.Calcola(palazzo.Impronta, palazzo.Dati.Altezza,
                palazzo.Dati.Altezza * RapportoAltezzaTetti);
            var missioneGuasto = AssetDatabase.LoadAssetAtPath<Missione>(CostruttoreMissioni.PercorsoIlGuasto)
                                 ?? throw new InvalidOperationException(
                                     $"Manca l'asset {CostruttoreMissioni.PercorsoIlGuasto}.");
            var resocontoGuasto = MissioneGuasto.Costruisci(radiceComune, postiGuasto, palazzo.Impronta, palazzo.Dati.Altezza,
                missioneGuasto, lucio, hud, lucio.GetComponent<NotorietaLucio>(), configMissioni, configNotorieta, configAttrezzi,
                guardie, configCombattimento, configAtmosfera, configFolla, configGuasto, materiali, livelloGuardie, livelloFolla,
                ostacoliGuardie, archivio, out var radiceGuasto);
            radiceGuasto.gameObject.SetActive(false);
            var imbardataGuasto = ImbardataVerso(postiGuasto.PartenzaLucio, postiGuasto.Folla);

            // La NavMesh del Guasto ricarica gli asset: si rileggono anche per il banco di Torrani.
            configMissioni = AssetGenerati.Configurazione<ConfigMissioni>("ConfigMissioni");
            configNotorieta = AssetGenerati.Configurazione<ConfigNotorieta>("ConfigNotorieta");
            configAttrezzi = AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi");
            guardie = AssetGenerati.Configurazione<ConfigGuardie>("ConfigGuardie");
            configCombattimento = AssetGenerati.Configurazione<ConfigCombattimento>("ConfigCombattimento");
            configFolla = AssetGenerati.Configurazione<ConfigFolla>("ConfigFolla");
            var configDistrazioni = AssetGenerati.Configurazione<ConfigDistrazioni>("ConfigDistrazioni");
            var configTorrani = AssetGenerati.Configurazione<ConfigTorrani>("ConfigTorrani");
            var configLuoghiTorrani = AssetGenerati.Configurazione<ConfigLuoghi>("ConfigLuoghi");
            var postiTorrani = PianoMissioneTorrani.Calcola(pianta, sanPetronio.Impronta, disposta, citta, configLuoghiTorrani);
            var missioneTorrani = AssetDatabase.LoadAssetAtPath<Missione>(CostruttoreMissioni.PercorsoIlBancoDiTorrani)
                                  ?? throw new InvalidOperationException(
                                      $"Manca l'asset {CostruttoreMissioni.PercorsoIlBancoDiTorrani}.");
            var resocontoTorrani = MissioneTorrani.Costruisci(radiceComune, postiTorrani, missioneTorrani, lucio, hud,
                lucio.GetComponent<NotorietaLucio>(), configMissioni, configNotorieta, configAttrezzi, guardie, configCombattimento,
                configFolla, configDistrazioni, configTorrani, configLuoghiTorrani, materiali, livelloGuardie, livelloFolla,
                ostacoliGuardie, archivio, out var radiceTorrani);
            radiceTorrani.gameObject.SetActive(false);
            var imbardataTorrani = ImbardataVerso(postiTorrani.PartenzaLucio, postiTorrani.Banco);

            // Le due parti del ritorno (missione 7): la NavMesh del banco ricarica gli asset, si rileggono qui.
            citta = altezze.Citta();
            configMissioni = AssetGenerati.Configurazione<ConfigMissioni>("ConfigMissioni");
            configNotorieta = AssetGenerati.Configurazione<ConfigNotorieta>("ConfigNotorieta");
            configAttrezzi = AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi");
            guardie = AssetGenerati.Configurazione<ConfigGuardie>("ConfigGuardie");
            configCombattimento = AssetGenerati.Configurazione<ConfigCombattimento>("ConfigCombattimento");
            configFolla = AssetGenerati.Configurazione<ConfigFolla>("ConfigFolla");
            configLuoghi = AssetGenerati.Configurazione<ConfigLuoghi>("ConfigLuoghi");
            var configRitorno = AssetGenerati.Configurazione<ConfigRitorno>("ConfigRitorno");
            materiali = new MaterialiCitta(citta, TextureMateriali.Configura(), Fonte);
            var rocca = luoghi.Luoghi.FirstOrDefault(l => l.Dati.Nome == "Rocca di Galliera")
                        ?? throw new InvalidOperationException("Bologna 1506: manca la Rocca di Galliera fra i luoghi.");
            var postiRocca = PianoMissioneRitorno.CalcolaRocca(rocca.Impronta, disposta, citta, configRitorno);
            var missioneRocca = AssetDatabase.LoadAssetAtPath<Missione>(CostruttoreMissioni.PercorsoIlRitornoRocca)
                                ?? throw new InvalidOperationException(
                                    $"Manca l'asset {CostruttoreMissioni.PercorsoIlRitornoRocca}.");
            var resocontoRocca = MissioneRitornoRocca.Costruisci(radiceComune, postiRocca, rocca.Impronta, missioneRocca, lucio, hud,
                lucio.GetComponent<NotorietaLucio>(), configMissioni, configNotorieta, configAttrezzi, guardie, configCombattimento,
                configFolla, configRitorno, materiali, livelloGuardie, livelloFolla, ostacoliGuardie, archivio, out var radiceRocca);
            radiceRocca.gameObject.SetActive(false);
            var imbardataRocca = ImbardataVerso(postiRocca.PartenzaLucio, postiRocca.Folla);

            // La NavMesh della rocca ricarica gli asset: si rileggono per la statua.
            citta = altezze.Citta();
            configMissioni = AssetGenerati.Configurazione<ConfigMissioni>("ConfigMissioni");
            configNotorieta = AssetGenerati.Configurazione<ConfigNotorieta>("ConfigNotorieta");
            configAttrezzi = AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi");
            guardie = AssetGenerati.Configurazione<ConfigGuardie>("ConfigGuardie");
            configCombattimento = AssetGenerati.Configurazione<ConfigCombattimento>("ConfigCombattimento");
            configFolla = AssetGenerati.Configurazione<ConfigFolla>("ConfigFolla");
            configLuoghi = AssetGenerati.Configurazione<ConfigLuoghi>("ConfigLuoghi");
            configRitorno = AssetGenerati.Configurazione<ConfigRitorno>("ConfigRitorno");
            materiali = new MaterialiCitta(citta, TextureMateriali.Configura(), Fonte);
            var postiStatua = PianoMissioneRitorno.CalcolaStatua(sanPetronio.Impronta, pianta, disposta, citta, configRitorno,
                configLuoghi.QuotaStatua, configLuoghi.AltezzaStatua);
            var missioneStatua = AssetDatabase.LoadAssetAtPath<Missione>(CostruttoreMissioni.PercorsoIlRitornoStatua)
                                 ?? throw new InvalidOperationException(
                                     $"Manca l'asset {CostruttoreMissioni.PercorsoIlRitornoStatua}.");
            var resocontoStatua = MissioneRitornoStatua.Costruisci(radiceComune, postiStatua, sanPetronio.Impronta, missioneStatua,
                lucio, hud, lucio.GetComponent<NotorietaLucio>(), configMissioni, configNotorieta, configAttrezzi, guardie,
                configCombattimento, configFolla, configRitorno, configLuoghi, materiali, livelloGuardie, livelloFolla,
                ostacoliGuardie, archivio, out var radiceStatua);
            radiceStatua.gameObject.SetActive(false);
            var imbardataStatua = ImbardataVerso(postiStatua.PartenzaLucio, postiStatua.PiazzaPiena);

            // L'epilogo (missione 8): nessuna guardia e nessuna NavMesh, quindi niente operazioni sugli asset.
            configMissioni = AssetGenerati.Configurazione<ConfigMissioni>("ConfigMissioni");
            configAttrezzi = AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi");
            configFolla = AssetGenerati.Configurazione<ConfigFolla>("ConfigFolla");
            configAtmosfera = AssetGenerati.Configurazione<ConfigAtmosfera>("ConfigAtmosfera");
            var configConto = AssetGenerati.Configurazione<ConfigConto>("ConfigConto");
            var configEpilogo = AssetGenerati.Configurazione<ConfigEpilogo>("ConfigEpilogo");
            materiali = new MaterialiCitta(citta, TextureMateriali.Configura(), Fonte);
            var postiEpilogo = PianoMissioneEpilogo.Calcola(pianta, postiFuga, tintoriaFuga, opere.Porte, disposta, configEpilogo,
                configCanali.AltezzaCasotto);
            var missioneEpilogo = AssetDatabase.LoadAssetAtPath<Missione>(CostruttoreMissioni.PercorsoEpilogo)
                                  ?? throw new InvalidOperationException($"Manca l'asset {CostruttoreMissioni.PercorsoEpilogo}.");
            var resocontoEpilogo = MissioneEpilogo.Costruisci(radiceComune, postiEpilogo, missioneEpilogo, lucio, hud,
                lucio.GetComponent<NotorietaLucio>(), configMissioni, configAttrezzi, configConto, configEpilogo, configFolla,
                configAtmosfera, materiali, livelloFolla, archivio, out var radiceEpilogo);
            radiceEpilogo.gameObject.SetActive(false);
            var imbardataEpilogo = ImbardataVerso(postiEpilogo.PartenzaLucio, postiEpilogo.Nerina);

            // I pezzi delle missioni nascono dalle primitive di Unity e tengono gli UV 0-1 del cubo: senza i metri veri il
            // lastrico del cortile ha ciottoli da un metro e mezzo. Una passata per radice, dopo che i pezzi sono posati.
            var resocontoUv = 0;
            var pezziCondivisi = new Dictionary<ChiavePezzoUv, Mesh>();
            foreach (var radiceMissione in new[]
                     {
                         radiceIlBando, radiceFuga, radiceIngresso, radiceAsinelli, radiceGuasto, radiceTorrani, radiceRocca,
                         radiceStatua, radiceEpilogo,
                     })
                resocontoUv += UvPezziSciolti.Applica(radiceMissione, TextureMateriali.Configura(), archivio, pezziCondivisi);

            var allestimenti = new List<AllestimentoMissione>
            {
                // La missione 1 parte sul colmo di una casa vicino alla piazza: l'imbardata guarda i bandi e la piazza
                // insieme, se no la linea diretta per i bandi passa dietro la casa d'angolo e si apre su un muro.
                Allestimento(CostruttoreMissioni.PercorsoIlBando, radiceComune.Find("Missione: Il bando"),
                    pianoMissione.PartenzaLucio, PianoMissioneBologna.ImbardataDiPartenza(pianoMissione)),
                Allestimento(CostruttoreMissioni.PercorsoLaNotteDellaFuga, radiceComune.Find("Missione: La notte della fuga"),
                    postiFuga.PartenzaLucio, 0f),
                Allestimento(CostruttoreMissioni.PercorsoLIngressoDelPapa, radiceComune.Find("Missione: L'ingresso del papa"),
                    postiIngresso.PartenzaLucio, imbardataIngresso),
                Allestimento(CostruttoreMissioni.PercorsoIlLumeDellAsinelli, radiceComune.Find("Missione: Il lume dell'Asinelli"),
                    postiAsinelli.PartenzaLucio, imbardataAsinelli),
                Allestimento(CostruttoreMissioni.PercorsoIlGuasto, radiceComune.Find("Missione: Il Guasto"),
                    postiGuasto.PartenzaLucio, imbardataGuasto),
                Allestimento(CostruttoreMissioni.PercorsoIlBancoDiTorrani, radiceComune.Find("Missione: Il banco di Torrani"),
                    postiTorrani.PartenzaLucio, imbardataTorrani),
                Allestimento(CostruttoreMissioni.PercorsoIlRitornoRocca, radiceComune.Find("Missione: Il ritorno, la rocca"),
                    postiRocca.PartenzaLucio, imbardataRocca),
                Allestimento(CostruttoreMissioni.PercorsoIlRitornoStatua, radiceComune.Find("Missione: Il ritorno, la statua"),
                    postiStatua.PartenzaLucio, imbardataStatua),
                Allestimento(CostruttoreMissioni.PercorsoEpilogo, radiceComune.Find("Missione: L'epilogo"),
                    postiEpilogo.PartenzaLucio, imbardataEpilogo),
            };
            var resocontoArredo = ArredoBologna.Costruisci(radiceComune, pianta, disposta, opere, luoghi, citta, materiali,
                TextureMateriali.Configura(), Fonte, archivio, AssetGenerati.Configurazione<ConfigArredo>("ConfigArredo"), dettagli);
            CreaAvvioMissione(radiceComune, lucio, allestimenti, configMissioni, pianoMissione.PartenzaLucio);
            var tolte = catalogo.RimuoviNonUsate() + archivio.RimuoviNonUsate();

            // Una scena additiva nuova si crea solo con le altre già salvate su disco.
            Salva(comune, PercorsoScena);
            var pesi = SalvaQuartieri(radici);
            SceneManager.SetActiveScene(comune);
            Salva(comune, PercorsoScena);
            AggiornaBuild();
            AssetDatabase.SaveAssets();
            return Resoconto(disposta, conteggio, pesi, tolte, archivio.Byte(), orologio.Elapsed.TotalSeconds) + " Altezze: " + resocontoAltezze + ". Opere: " + resocontoOpere + ". Luoghi: " + resocontoLuoghi +
                   ". Taccuino: " + resocontoTaccuino +
                   ". Osservazione: " + resocontoOsservazione + ". Atmosfera: " + resocontoAtmosfera + ". Mappa: " +
                   resocontoMappa + ". Missione: " + resocontoMissione + ". Fuga: " + resocontoFuga + ". Ingresso: " + resocontoIngresso +
                   ". Asinelli: " + resocontoAsinelli + ". Guasto: " + resocontoGuasto + ". Torrani: " + resocontoTorrani +
                   ". Ritorno A: " + resocontoRocca + ". Ritorno B: " + resocontoStatua + ". Epilogo: " + resocontoEpilogo +
                   ". UV dei pezzi sciolti: " + resocontoUv + ". Arredo: " + resocontoArredo + ".";
        }

        /// <summary>
        /// I nomi che le schede del taccuino citano, con il punto in pianta che li individua: luoghi principali, torri e
        /// campanili, porte e torresotti, piazze, strade e canali. Per i tracciati si tiene il pezzo più lungo, così una via
        /// spezzata non dà un punto sul bordo della città; "Mercato di Mezzo" è la via dei banchi, oggi via Rizzoli.
        /// </summary>
        static Dictionary<string, Vector2> PostiTaccuino(PiantaStorica pianta, CostruttoreLuoghi luoghi, OpereBologna opere,
            List<TorreSullaPianta> torri, ConfigLuoghi configLuoghi)
        {
            var posti = new Dictionary<string, Vector2>(StringComparer.Ordinal);
            void Metti(string nome, Vector2 punto)
            {
                if (string.IsNullOrWhiteSpace(nome)) return;
                posti.TryAdd(nome.Trim(), punto);
            }
            foreach (var luogo in luoghi.Luoghi) Metti(luogo.Dati.Nome, luogo.Impronta.Centro);
            foreach (var torre in torri) Metti(torre.Nome, torre.Punto);
            foreach (var porta in opere.Porte) Metti(porta.Nome, porta.Centro);
            MettiTracciati(posti, pianta.Piazze);
            MettiTracciati(posti, pianta.Strade);
            MettiTracciati(posti, pianta.Canali.Concat(pianta.CanaliFuori));
            if (posti.TryGetValue(configLuoghi.ViaMercato, out var mercato)) Metti("Mercato di Mezzo", mercato);
            return posti;
        }

        /// <summary>Un punto per nome: il baricentro del pezzo più lungo con quel nome.</summary>
        static void MettiTracciati(Dictionary<string, Vector2> posti, IEnumerable<TracciatoPianta> tracciati)
        {
            var migliori = new Dictionary<string, TracciatoPianta>(StringComparer.Ordinal);
            foreach (var tracciato in tracciati)
            {
                if (tracciato == null || string.IsNullOrWhiteSpace(tracciato.Nome) ||
                    tracciato.Punti == null || tracciato.Punti.Count == 0) continue;
                var nome = tracciato.Nome.Trim();
                if (!migliori.TryGetValue(nome, out var migliore) || tracciato.Punti.Count > migliore.Punti.Count)
                    migliori[nome] = tracciato;
            }
            foreach (var coppia in migliori) posti.TryAdd(coppia.Key, Geometria2D.Baricentro(coppia.Value.Punti));
        }

        /// <summary>I centri delle ruote dei mulini, per la voce dell'acqua degli <see cref="AmbientiCitta"/>.</summary>
        static Vector3[] CentriMulini(Opifici opifici) => opifici.Mulini.Where(m => m.Impronta.Count > 0)
            .Select(m => new Vector3(m.Impronta.Average(p => p.x), 0f, m.Impronta.Average(p => p.y)))
            .ToArray();

        sealed class Conteggio
        {
            public int Case, Corpi, Muri, Torri, Vertici, Appigli, Collider, OggettiTolti;
        }

        /// <summary>Torri gentilizie e campanili (posati allo stesso modo, altezza da altezze-1506.tsv), conventi e i nomi dei campanili.</summary>
        static (List<TorreSullaPianta>, List<ConventoSullaPianta>, HashSet<string>) Luoghi(ConfigPianta config, AltezzeBologna altezze)
        {
            var proiezione = new ProiezioneLocale(config.Origine, config.Scala);
            var campanili = LettoreLuoghi.Torri(File.ReadAllText(Path.Combine(CartellaDati, "campanili-1506.tsv")));
            var torri = LettoreLuoghi.Torri(File.ReadAllText(Path.Combine(CartellaDati, "torri-1506.tsv"))).Concat(campanili)
                .Select(t => new TorreSullaPianta { Nome = t.Nome, Punto = proiezione.InMetri(t.Punto), Altezza = altezze.Altezza(t.Nome), Lato = t.Lato ?? 0f })
                .ToList();
            var conventi = LettoreLuoghi.Conventi(File.ReadAllText(Path.Combine(CartellaDati, "conventi-1506.tsv")))
                .Select(c => new ConventoSullaPianta { Nome = c.Nome, Punto = proiezione.InMetri(c.Punto), Chiostro = c.Chiostro })
                .ToList();
            return (torri, conventi, campanili.Select(c => c.Nome).ToHashSet());
        }

        /// <summary>Case, corpi, muri e torri dell'isolato; poi mesh unita, collider sui pezzi e un gruppo di appigli.</summary>
        static void CreaIsolato(IsolatoCostruito isolato, Transform radice, CostruttoreCasa costruttore, CostruttoreCorpi corpi,
            ArchivioMeshUnite archivio, Conteggio conteggio, ConfigMateriali stile, ConfigDettagli dettagli)
        {
            radice.gameObject.isStatic = true;
            foreach (var casa in isolato.Case) costruttore.Crea(casa, radice);
            var terrazza = isolato.Tipo == TipoIsolato.Massa;
            for (var i = 0; i < isolato.Angoli.Count; i++)
                corpi.Corpo(isolato.Angoli[i], radice, terrazza, $"{(terrazza ? "Blocco" : "Angolo")} {i}", isolato.Indice, i);
            for (var i = 0; i < isolato.Muri.Count; i++) corpi.Muro(isolato.Muri[i], radice, $"Muro {i}", isolato.Indice, i);
            foreach (var torre in isolato.Torri) corpi.Torre(torre, radice);
            var nome = $"{PrefissoMesh}{isolato.Indice}";
            var unita = UnioneIsolato.Unisci(radice, nome, archivio, stile, dettagli);
            costruttore.TogliProvvisorie();
            corpi.TogliProvvisorie();
            archivio.SalvaCollisioni(corpi.Collisioni, nome + "_Collisioni");
            corpi.Collisioni.Clear();
            var compatto = CompattaIsolato.Compatta(radice);
            conteggio.Case += isolato.Case.Count;
            conteggio.Corpi += isolato.Angoli.Count;
            conteggio.Muri += isolato.Muri.Count;
            conteggio.Torri += isolato.Torri.Count;
            conteggio.Vertici += unita.Vertici;
            conteggio.Appigli += compatto.Appigli;
            conteggio.Collider += compatto.Collider;
            conteggio.OggettiTolti += unita.OggettiTolti + compatto.OggettiTolti;
        }

        /// <summary>Piazze e orti come mesh piatte appena sopra il suolo, che fanno le opere.</summary>
        static void CreaSuolo(Transform radice, PiantaStorica pianta, CittaStorica disposta, MaterialiCitta materiali, Material orto,
            ArchivioMeshUnite archivio, ConfigMateriali stile, OpereBologna opere, ConfigCanali configCanali, ConfigCitta citta,
            ConfigDettagli dettagli)
        {
            var scavo = SuoloBologna.Scava(opere.Anello, opere.Rete, opere.Fossato, opere.Opifici, configCanali);
            var piazze = pianta.FaccePiazza.Concat(pianta.Isolati.SelectMany(i => i.Buchi));
            PianoRitagliato("Piazze", radice, piazze, QuotaPiazze, materiali.Lastricato, archivio, stile, scavo);
            var orti = disposta.Isolati.Where(i => i.Tipo is TipoIsolato.Orto or TipoIsolato.Convento).Select(i => i.Cortile);
            PianoRitagliato("Orti", radice, orti, QuotaOrti, orto, archivio, stile, scavo);
            DettagliBologna.CreaTerra(radice, disposta, opere.Anello, citta, materiali, archivio, stile, scavo, dettagli);
            DettagliBologna.AggiungiNeve(radice, materiali, orto);
        }

        /// <summary>Piano di orti o piazze fatto dei rettangoli del raster, così non copre canali, fossato e vasche.</summary>
        static void PianoRitagliato(string nome, Transform radice, IEnumerable<List<Vector2>> poligoni, float quota, Material materiale,
            ArchivioMeshUnite archivio, ConfigMateriali stile, RasterSuolo scavo)
        {
            var maschera = SuoloBologna.Maschera(scavo, poligoni, RasterSuolo.Citta);
            var unione = new UnioneMesh();
            var metri = stile != null ? stile.MetriDi(SceltaUv.Superficie(materiale.name)) : 1f;
            foreach (var r in maschera.Rettangoli(RasterSuolo.Citta))
            {
                var vertici = new[]
                {
                    new Vector3(r.Minimo.x, quota, r.Minimo.y), new Vector3(r.Minimo.x, quota, r.Massimo.y),
                    new Vector3(r.Massimo.x, quota, r.Massimo.y), new Vector3(r.Massimo.x, quota, r.Minimo.y),
                };
                var normali = Enumerable.Repeat(Vector3.up, vertici.Length).ToArray();
                var uv = UvSuolo.UvQuadrato(r.Minimo, r.Massimo, metri);
                unione.Aggiungi(0, vertici, normali, uv, new[] { 0, 1, 2, 0, 2, 3 }, Matrix4x4.identity);
            }
            if (unione.Vertici.Count == 0) return;
            var go = new GameObject(nome) { isStatic = true };
            go.transform.SetParent(radice, false);
            go.AddComponent<MeshFilter>().sharedMesh = archivio.Salva(unione, PrefissoMesh + nome, false, true);
            go.AddComponent<MeshRenderer>().sharedMaterial = materiale;
        }

        static void Piano(string nome, Transform radice, IEnumerable<List<Vector2>> poligoni, float quota, Material materiale,
            ArchivioMeshUnite archivio, ConfigMateriali stile)
        {
            var unione = new UnioneMesh();
            var metri = stile != null ? stile.MetriDi(SceltaUv.Superficie(materiale.name)) : 1f;
            foreach (var poligono in poligoni.Where(p => p.Count >= 3))
            {
                var piano = MeshCorpo.Terrazza(poligono, quota);
                if (piano.Vertici.Count == 0) continue;
                var punti = piano.Vertici.Select(v => new Vector2(v.x, v.z)).ToList();
                var uv = UvSuolo.UvCentrate(punti, metri, out _);
                unione.Aggiungi(0, piano.Vertici, piano.Normali, uv, piano.Triangoli, Matrix4x4.identity);
            }
            if (unione.Vertici.Count == 0) return;
            var go = new GameObject(nome) { isStatic = true };
            go.transform.SetParent(radice, false);
            go.AddComponent<MeshFilter>().sharedMesh = archivio.Salva(unione, PrefissoMesh + nome, false, true);
            go.AddComponent<MeshRenderer>().sharedMaterial = materiale;
        }

        static List<Vector2> DividiUv(IReadOnlyList<Vector2> uv, float metri) =>
            uv.Select(c => c / metri).ToList();

        static void CreaCaricatore()
        {
            var nomi = Quartieri.Tutti.Select(Quartieri.NomeScena).ToArray();
            new GameObject("Quartieri").AddComponent<CaricatoreQuartieri>().Imposta(nomi);
        }

        /// <summary>Sposta ogni radice in una scena nuova del suo quartiere e la salva; torna i byte di ciascuna.</summary>
        static Dictionary<Quartiere, long> SalvaQuartieri(Dictionary<Quartiere, Transform> radici)
        {
            var pesi = new Dictionary<Quartiere, long>();
            foreach (var (quartiere, radice) in radici)
            {
                var scena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.MoveGameObjectToScene(radice.gameObject, scena);
                var percorso = PercorsoQuartiere(quartiere);
                Salva(scena, percorso);
                pesi[quartiere] = new FileInfo(percorso).Length;
            }
            return pesi;
        }

        /// <summary>Bologna 1506 al posto della città di prova, che non c'è più: nella build restano le scene che esistono.</summary>
        static void AggiornaBuild()
        {
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => File.Exists(s.path)).ToArray();
            AmbienteScena.AggiungiAllaBuild(PercorsoScena, false);
            foreach (var quartiere in Quartieri.Tutti) AmbienteScena.AggiungiAllaBuild(PercorsoQuartiere(quartiere), false);
        }

        static void Salva(Scene scena, string percorso)
        {
            if (!EditorSceneManager.SaveScene(scena, percorso))
                throw new InvalidOperationException($"Salvataggio di {percorso} non riuscito.");
        }

        static string Resoconto(CittaStorica disposta, Conteggio c, Dictionary<Quartiere, long> pesi, int tolte, long byteMesh, double secondi)
        {
            var scene = string.Join(", ", pesi.Select(p => $"{Quartieri.Nome(p.Key)} {Mega(p.Value)}"));
            var tipi = string.Join(", ", disposta.Isolati.GroupBy(i => i.Tipo).Select(g => $"{g.Key} {g.Count()}"));
            var fuori = disposta.TorriFuori.Count == 0 ? "" : $" Torri fuori dagli isolati: {string.Join(", ", disposta.TorriFuori)}.";
            return $"Scene salvate in {PercorsoScena} ({Mega(new FileInfo(PercorsoScena).Length)}) e {CartellaQuartieri}: {scene}. " +
                   $"{disposta.Isolati.Count} isolati ({tipi}), {disposta.Scartati.Count} scartati; {c.Case} case, {c.Corpi} corpi, " +
                   $"{c.Muri} muri, {c.Torri} torri; {c.Vertici} vertici uniti ({Mega(byteMesh)} di mesh unite), {c.Appigli} appigli in gruppi, " +
                   $"{c.Collider} collider spostati, {c.OggettiTolti} oggetti tolti, {tolte} mesh vecchie tolte; {secondi:0} s.{fuori}";
        }

        static string Mega(long byteSuDisco) => $"{byteSuDisco / ByteInMegabyte:0.00} MB";

        /// <summary>La tintoria più vicina al palazzo: il canale e le vasche della missione 2 sono le sue.</summary>
        static Tintoria TintoriaVicina(Opifici opifici, Vector2 centro)
        {
            Tintoria migliore = null;
            var minima = float.PositiveInfinity;
            if (opifici == null) return null;
            foreach (var tintoria in opifici.Tintorie)
            {
                if (tintoria == null) continue;
                var distanza = (tintoria.Centro - centro).sqrMagnitude;
                if (distanza >= minima) continue;
                minima = distanza;
                migliore = tintoria;
            }
            return migliore;
        }

        static void CreaAvvioMissione(Transform radice, ControlloreLucio lucio, List<AllestimentoMissione> allestimenti,
            ConfigMissioni config, Vector3 partenzaBando)
        {
            var go = new GameObject("Avvio missione");
            go.transform.SetParent(radice, false);
            var avvio = go.AddComponent<AvvioMissione>();
            avvio.Imposta(allestimenti, config);
            if (lucio != null) avvio.transform.position = partenzaBando;
        }

        /// <summary>Un allestimento: l'asset della missione, la sua radice in scena, dove parte Lucio e con che imbardata.</summary>
        static AllestimentoMissione Allestimento(string percorso, Transform radice, Vector3 partenza, float imbardata) =>
            new()
            {
                Missione = AssetDatabase.LoadAssetAtPath<Missione>(percorso) ??
                           throw new InvalidOperationException($"Manca l'asset {percorso}."),
                Radice = radice,
                Partenza = partenza,
                Imbardata = imbardata,
            };

        /// <summary>L'imbardata in gradi (0 = +z) da un punto verso un altro, in pianta.</summary>
        static float ImbardataVerso(Vector3 da, Vector3 a) => Mathf.Atan2(a.x - da.x, a.z - da.z) * Mathf.Rad2Deg;

        static ControlloreLucio CreaLucio(Vector3 partenza, ConfigAttrezzi attrezzi)
        {
            var controllore = CostruttoreLucio.Crea(partenza,
                AssetGenerati.Configurazione<ConfigMovimento>("ConfigMovimento"),
                AssetGenerati.Configurazione<ConfigArrampicata>("ConfigArrampicata"),
                AssetGenerati.Configurazione<ConfigParkour>("ConfigParkour"),
                AssetGenerati.Configurazione<ConfigTelecamera>("ConfigTelecamera"),
                AssetGenerati.Configurazione<ConfigAcqua>("ConfigAcqua"),
                AssetGenerati.Configurazione<ConfigSalute>("ConfigSalute"),
                AssetGenerati.Configurazione<ConfigOccultamento>("ConfigOccultamento"));
            var livelloGiocatore = LivelliFisici.Assicura(LivelliFisici.Giocatore);
            var ostacoli = (LayerMask)(Physics.DefaultRaycastLayers & ~(1 << livelloGiocatore) & ~LivelliGioco.Persone);
            // Anche in città Lucio combatte: la missione dell'Asinelli si chiude con un attacco silenzioso vero, o con un coltello.
            var combattimento = AssetGenerati.Configurazione<ConfigCombattimento>("ConfigCombattimento");
            var combattente = controllore.gameObject.AddComponent<CombattimentoLucio>();
            combattente.Imposta(combattimento, controllore.GetComponent<ComandiGiocatore>());
            ArmiCombattimento.ArmaLucio(controllore, combattente,
                AssetGenerati.Configurazione<ConfigMovimento>("ConfigMovimento"),
                AssetGenerati.Configurazione<ConfigOccultamento>("ConfigOccultamento"),
                MaterialiPalestra.TintaUnita("Arma_Ferro", MaterialiPalestra.Ferro),
                MaterialiPalestra.TintaUnita("Arma_Elsa", MaterialiPalestra.Legno));
            AttrezziScena.Monta(controllore, attrezzi, ostacoli);
            // Soldi e notorietà servono anche in città: sono quelli che il salvataggio riporta fra una partita e l'altra.
            controllore.gameObject.AddComponent<NotorietaLucio>()
                .Imposta(AssetGenerati.Configurazione<ConfigNotorieta>("ConfigNotorieta"));
            return controllore;
        }
    }
}
