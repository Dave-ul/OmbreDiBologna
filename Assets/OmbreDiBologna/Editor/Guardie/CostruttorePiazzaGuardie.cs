using System;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Ricostruisce da zero la piazza di prova della furtività: una piazza di 50 m chiusa da case con un vicolo per lato, portici a sud
    /// e a ovest, un pozzo di luce a est, la loggia, il pozzo, i banchi del mercato con le tende, casse e un carro (<see cref="EdificiPiazza"/>,
    /// <see cref="BanchiPiazza"/>), i panni stesi nel vicolo nord (<see cref="PanniPiazza"/>), la NavMesh, quattro guardie dell'Ordine (ronda del perimetro, loggia, sentinella al vicolo est, mercato)
    /// e quattro gruppi di popolani (<see cref="FollaPiazza"/>), i bandi sui muri, il cantastorie e il gestore della caccia
    /// (<see cref="NotorietaPiazza"/>). Le guardie hanno la spada in mano, Lucio pugnale e spada (<see cref="ArmiCombattimento"/>),
    /// le pose del combattimento (<see cref="AspettoCombattimento"/>) e il gestore dei turni (<see cref="GestoreCombattimento"/>).
    /// Lucio parte fuori, nel vicolo sud, con sassi e monete da lanciare e qualche soldo.
    /// </summary>
    public static class CostruttorePiazzaGuardie
    {
        public const string PercorsoScena = AssetGenerati.CartellaScene + "/PiazzaGuardie.unity";
        const string CartellaNavMesh = AssetGenerati.Radice + "/NavMesh";
        const string PercorsoNavMesh = CartellaNavMesh + "/PiazzaGuardie.asset";
        const string Menu = "Ombre/Ricostruisci Piazza delle guardie";

        const float LatoPavimento = 90f;
        const float SpessorePavimento = 1f;
        const float LatoCasella = 2f;
        public static readonly Vector3 PartenzaLucio = new(0f, 0f, -33f);

        /// <summary>Le quattro ronde: nome della guardia e tappe (x, z, sosta, imbardata o NaN se non si gira).</summary>
        static readonly (string Nome, (float X, float Z, float Sosta, float Imbardata)[] Tappe)[] Ronde =
        {
            ("Guardia del perimetro", new[] { (-21.5f, -18f, 2f, float.NaN), (21.5f, -18f, 2f, float.NaN), (21.5f, 16f, 2f, float.NaN), (-21.5f, 16f, 2f, float.NaN) }),
            ("Guardia della loggia", new[] { (-20f, 22.8f, 3f, 180f), (-8f, 22.8f, 3f, 180f) }),
            ("Sentinella del vicolo est", new[] { (23.5f, 0f, 4f, 250f), (23.5f, 0f, 4f, 290f) }),
            ("Guardia del mercato", new[] { (3f, -9.5f, 1f, float.NaN), (21f, -9.5f, 1.5f, 0f), (21f, -2f, 1f, float.NaN), (3f, -2f, 1.5f, 180f) }),
        };

        [MenuItem(Menu)]
        public static void DaMenu() => Debug.Log(Costruisci());

        /// <summary>Punto d'ingresso per -executeMethod in batchmode: esce con 0 se la scena è salvata.</summary>
        public static void DaRigaDiComando()
        {
            try
            {
                Debug.Log(Costruisci());
                EditorApplication.Exit(0);
            }
            catch (Exception errore)
            {
                Debug.LogException(errore);
                EditorApplication.Exit(1);
            }
        }

        public static string Costruisci()
        {
            AssetGenerati.AssicuraCartella(AssetGenerati.CartellaScene);
            CostruttoreAudio.Prepara();
            var guardie = AssetGenerati.Configurazione<ConfigGuardie>("ConfigGuardie");
            var folla = AssetGenerati.Configurazione<ConfigFolla>("ConfigFolla");
            var distrazioni = AssetGenerati.Configurazione<ConfigDistrazioni>("ConfigDistrazioni");
            var notorieta = AssetGenerati.Configurazione<ConfigNotorieta>("ConfigNotorieta");
            var combattimento = AssetGenerati.Configurazione<ConfigCombattimento>("ConfigCombattimento");
            var attrezzi = AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi");
            var livelloGiocatore = LivelliFisici.Assicura(LivelliFisici.Giocatore);
            var livelloGuardie = LivelliFisici.Assicura(LivelliFisici.Guardie);
            var livelloFolla = LivelliFisici.Assicura(LivelliFisici.Folla);
            var ostacoli = (LayerMask)(Physics.DefaultRaycastLayers & ~(1 << livelloGiocatore) & ~(1 << livelloGuardie) & ~(1 << livelloFolla));

            var scena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AmbienteScena.CreaCieloESole();
            var radice = new GameObject("Piazza delle guardie").transform;
            CostruttoreEffetti.Monta(radice);
            var materiali = new CostruttoreGuardia.Materiali(guardie);
            // Lucio prima della piazza, perché bandi e caccia lo conoscano: non è figlio della piazza e non entra nella NavMesh.
            var lucio = CreaLucio(guardie, distrazioni, notorieta, combattimento, attrezzi, materiali, ostacoli);
            var notorietaLucio = lucio.GetComponent<NotorietaLucio>();
            var banchi = CreaPiazza(radice, distrazioni, out var legno, out var teli);
            var mercante = MercantePiazza.Crea(radice, attrezzi, legno, teli[0], livelloFolla);
            mercante.gameObject.AddComponent<SegnaleBussola>().Imposta("Mercante");
            CreaAppiglioDelTetto(radice);
            var bandi = NotorietaPiazza.CreaBandiECantastorie(radice, notorieta, notorietaLucio, new NotorietaPiazza.Materiali(
                MaterialiPalestra.TintaUnita("Palestra_Carta", MaterialiPalestra.Carta),
                MaterialiPalestra.TintaUnita("Palestra_Inchiostro", MaterialiPalestra.Inchiostro), legno, teli), livelloFolla);
            var superficie = CreaNavMesh(radice, ostacoli);
            NotorietaPiazza.CreaGestore(notorieta, notorietaLucio);
            CreaGestoreCombattimento(combattimento);
            var gruppo = Gruppo("Guardie", null);
            for (var i = 0; i < Ronde.Length; i++)
                CostruttoreGuardia.Crea(Ronde[i].Nome, gruppo, Tappe(Ronde[i].Tappe), guardie, combattimento, materiali, lucio, ostacoli,
                    livelloGuardie, i + 1, attrezzi);
            var popolani = FollaPiazza.Crea(null, folla, livelloFolla);
            CostruttoreTaccuino.Monta(lucio, null, out _);
            CostruttoreHud.Costruisci(lucio.gameObject);
            CostruttoreSchermate.Costruisci(lucio, false);
            // Nella piazza non c'è una torre: le campane stanno sopra le case a nord-est, fuori dalla vista.
            CostruttoreAudio.PerLucio(radice, lucio.gameObject, new Vector3(22f, 20f, 26f), System.Array.Empty<Vector3>());

            if (!EditorSceneManager.SaveScene(scena, PercorsoScena))
                throw new InvalidOperationException($"Salvataggio di {PercorsoScena} non riuscito.");
            AmbienteScena.AggiungiAllaBuild(PercorsoScena, false);
            AssetDatabase.SaveAssets();
            var triangoli = NavMesh.CalculateTriangulation().indices.Length / 3;
            return $"Scena salvata in {PercorsoScena}: {Ronde.Length} guardie, {popolani} popolani, {banchi} banchi, " +
                   $"{radice.GetComponentsInChildren<Nascondiglio>().Length} nascondigli, " +
                   $"{radice.GetComponentsInChildren<PanniStesi>().Length} corde di panni, {bandi} bandi, combattimento a turni, " +
                   $"{radice.GetComponentsInChildren<Cantastorie>().Length} cantastorie, un mercante che ricarica gli attrezzi, " +
                   $"NavMesh di {triangoli} triangoli ({superficie.navMeshData.name})";
        }

        /// <summary>Il bordo del tetto delle case nord per la prova del rampino, dove il vecchio bordo non arriverebbe.</summary>
        static void CreaAppiglioDelTetto(Transform radice)
        {
            var appiglio = Gruppo("Appiglio del tetto nord", radice);
            appiglio.SetPositionAndRotation(new Vector3(8f, 9f, 25f - 0.02f), Quaternion.Euler(0f, 180f, 0f));
            appiglio.gameObject.AddComponent<Appiglio>().Imposta(8f, true);
        }

        /// <summary>Il gestore dei turni d'attacco delle guardie, accanto al gestore della caccia.</summary>
        static GestoreCombattimento CreaGestoreCombattimento(ConfigCombattimento config)
        {
            var gestore = new GameObject("Combattimento").AddComponent<GestoreCombattimento>();
            gestore.Imposta(config);
            return gestore;
        }

        static TappaRonda[] Tappe((float X, float Z, float Sosta, float Imbardata)[] dati)
        {
            var tappe = new TappaRonda[dati.Length];
            for (var i = 0; i < dati.Length; i++)
            {
                var (x, z, sosta, imbardata) = dati[i];
                tappe[i] = new TappaRonda
                {
                    Posizione = new Vector3(x, 0f, z), Sosta = sosta, Orienta = !float.IsNaN(imbardata),
                    Imbardata = float.IsNaN(imbardata) ? 0f : imbardata,
                };
            }
            return tappe;
        }

        /// <summary>
        /// Lucio con i rumori dei passi, le distrazioni (sassi grigi, monete d'ocra), le interazioni con E, la notorietà con la borsa,
        /// il combattimento con pugnale e spada e un ostacolo della NavMesh, perché i popolani lo scansino invece di passargli addosso.
        /// </summary>
        static ControlloreLucio CreaLucio(ConfigGuardie guardie, ConfigDistrazioni distrazioni, ConfigNotorieta notorieta,
            ConfigCombattimento combattimento, ConfigAttrezzi attrezzi, CostruttoreGuardia.Materiali materiali, LayerMask ostacoli)
        {
            var movimento = AssetGenerati.Configurazione<ConfigMovimento>("ConfigMovimento");
            var occultamento = AssetGenerati.Configurazione<ConfigOccultamento>("ConfigOccultamento");
            var lucio = CostruttoreLucio.Crea(PartenzaLucio, movimento,
                AssetGenerati.Configurazione<ConfigArrampicata>("ConfigArrampicata"),
                AssetGenerati.Configurazione<ConfigParkour>("ConfigParkour"),
                AssetGenerati.Configurazione<ConfigTelecamera>("ConfigTelecamera"),
                AssetGenerati.Configurazione<ConfigAcqua>("ConfigAcqua"),
                AssetGenerati.Configurazione<ConfigSalute>("ConfigSalute"),
                occultamento);
            var combattente = lucio.gameObject.AddComponent<CombattimentoLucio>();
            combattente.Imposta(combattimento, lucio.GetComponent<ComandiGiocatore>());
            ArmiCombattimento.ArmaLucio(lucio, combattente, movimento, occultamento, materiali.Ferro, materiali.Elsa);
            lucio.gameObject.AddComponent<RumoriLucio>().Imposta(guardie);
            lucio.gameObject.AddComponent<NotorietaLucio>().Imposta(notorieta);
            lucio.gameObject.AddComponent<InterazioniLucio>().Imposta(lucio.GetComponent<ComandiGiocatore>());
            lucio.gameObject.AddComponent<DistrazioniLucio>().Imposta(distrazioni, lucio.GetComponent<ComandiGiocatore>(), ostacoli,
                MaterialiPalestra.TintaUnita("Palestra_Scuro", MaterialiPalestra.BloccoScuro), MaterialiPalestra.TintaUnita("Palestra_Ocra", MaterialiPalestra.Ocra));
            AttrezziScena.Monta(lucio, attrezzi, ostacoli);
            var ostacolo = lucio.gameObject.AddComponent<NavMeshObstacle>();
            ostacolo.shape = NavMeshObstacleShape.Capsule;
            ostacolo.radius = movimento.Raggio;
            ostacolo.height = movimento.AltezzaInPiedi;
            ostacolo.center = Vector3.up * (movimento.AltezzaInPiedi * 0.5f);
            ostacolo.carving = false;
            return lucio;
        }

        /// <summary>Pavimento, case, loggia e ostacoli, banchi e panni stesi; restituisce quanti banchi ci sono, il legno e i teli.</summary>
        static int CreaPiazza(Transform radice, ConfigDistrazioni distrazioni, out Material legno, out Material[] teli)
        {
            var pavimento = MaterialiPalestra.Scacchiera("Palestra_Pavimento", LatoPavimento, LatoCasella);
            Blocco("Pavimento", radice, new Vector3(0f, -SpessorePavimento * 0.5f, 0f),
                new Vector3(LatoPavimento, SpessorePavimento, LatoPavimento), pavimento);
            var chiaro = MaterialiPalestra.TintaUnita("Palestra_Chiaro", MaterialiPalestra.BloccoChiaro);
            var medio = MaterialiPalestra.TintaUnita("Palestra_Medio", MaterialiPalestra.BloccoMedio);
            var scuro = MaterialiPalestra.TintaUnita("Palestra_Scuro", MaterialiPalestra.BloccoScuro);
            legno = MaterialiPalestra.TintaUnita("Palestra_Legno", MaterialiPalestra.Legno);
            EdificiPiazza.Crea(radice, new EdificiPiazza.Materiali(chiaro, medio, scuro, legno));
            teli = new Material[MaterialiPalestra.Teli.Length];
            for (var i = 0; i < teli.Length; i++) teli[i] = MaterialiPalestra.TintaUnita($"Palestra_Telo_{i}", MaterialiPalestra.Teli[i]);
            PanniPiazza.Crea(radice, distrazioni, legno, teli);
            return BanchiPiazza.Crea(radice, legno, teli);
        }

        /// <summary>NavMesh dei collider della piazza (Lucio, guardie e popolani esclusi), salvata come asset accanto alla scena.</summary>
        static NavMeshSurface CreaNavMesh(Transform radice, LayerMask ostacoli)
        {
            var superficie = radice.gameObject.AddComponent<NavMeshSurface>();
            superficie.collectObjects = CollectObjects.Children;
            superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            superficie.layerMask = ostacoli;
            superficie.BuildNavMesh();
            var dati = superficie.navMeshData ?? throw new InvalidOperationException("NavMesh della piazza non costruita");
            AssetGenerati.AssicuraCartella(CartellaNavMesh);
            AssetDatabase.DeleteAsset(PercorsoNavMesh);
            AssetDatabase.CreateAsset(dati, PercorsoNavMesh);
            superficie.navMeshData = dati;
            return superficie;
        }
    }
}
