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
    /// Ricostruisce da zero la piazza di prova delle guardie: una piazza di 50 m chiusa da file di case con un vicolo per lato,
    /// una loggia, il pozzo, i banchi del mercato, casse e un carro per nascondersi, la NavMesh e quattro guardie dell'Ordine
    /// (ronda del perimetro, loggia, sentinella al vicolo est, mercato). Lucio parte fuori, nel vicolo sud.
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
        /// <summary>Metà del lato della piazza, fino alla faccia delle case.</summary>
        const float MezzaPiazza = 25f;
        const float ProfonditaCase = 4f;
        const float AltezzaCase = 9f;
        const float MezzoVicolo = 2f;
        public static readonly Vector3 PartenzaLucio = new(0f, 0f, -33f);

        static readonly float[] PilastriLoggia = { -21f, -17.5f, -14f, -10.5f, -7f };
        const float ZPilastri = 20.5f;
        const float LatoPilastro = 0.8f;
        const float AltezzaLoggia = 4.5f;
        const float SpessoreTettoLoggia = 0.5f;

        static readonly Vector3 DimensioniPozzo = new(2.4f, 1.1f, 2.4f);
        static readonly float[] BanchiX = { 6f, 12f, 18f };
        static readonly float[] BanchiZ = { -6f, -13f };
        static readonly Vector3 DimensioniBanco = new(3f, 1f, 1.4f);
        static readonly Vector3 DimensioniTenda = new(3.4f, 0.08f, 2f);
        const float QuotaTenda = 2.3f;
        static readonly Vector3[] Casse = { new(-18f, 0f, -10f), new(-19.3f, 0f, -10f), new(-18.6f, 0f, -8.7f), new(-18.6f, 1.2f, -10f) };
        const float LatoCassa = 1.2f;
        static readonly Vector3 CentroCarro = new(-10f, 0f, 10f);
        static readonly Vector3 DimensioniCarro = new(2f, 1.4f, 4f);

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
            var guardie = AssetGenerati.Configurazione<ConfigGuardie>("ConfigGuardie");
            var livelloGiocatore = LivelliFisici.Assicura(LivelliFisici.Giocatore);
            var livelloGuardie = LivelliFisici.Assicura(LivelliFisici.Guardie);
            var ostacoli = (LayerMask)(Physics.DefaultRaycastLayers & ~(1 << livelloGiocatore) & ~(1 << livelloGuardie));

            var scena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AmbienteScena.CreaCieloESole();
            var radice = new GameObject("Piazza delle guardie").transform;
            CreaPiazza(radice);
            var superficie = CreaNavMesh(radice, ostacoli);
            var lucio = CreaLucio(guardie);
            var materiali = new CostruttoreGuardia.Materiali(guardie);
            var gruppo = Gruppo("Guardie", null);
            for (var i = 0; i < Ronde.Length; i++)
                CostruttoreGuardia.Crea(Ronde[i].Nome, gruppo, Tappe(Ronde[i].Tappe), guardie, materiali, lucio, ostacoli, livelloGuardie, i + 1);

            if (!EditorSceneManager.SaveScene(scena, PercorsoScena))
                throw new InvalidOperationException($"Salvataggio di {PercorsoScena} non riuscito.");
            AmbienteScena.AggiungiAllaBuild(PercorsoScena, false);
            AssetDatabase.SaveAssets();
            var triangoli = NavMesh.CalculateTriangulation().indices.Length / 3;
            return $"Scena salvata in {PercorsoScena}: {Ronde.Length} guardie, NavMesh di {triangoli} triangoli ({superficie.navMeshData.name})";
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

        static ControlloreLucio CreaLucio(ConfigGuardie guardie)
        {
            var lucio = CostruttoreLucio.Crea(PartenzaLucio,
                AssetGenerati.Configurazione<ConfigMovimento>("ConfigMovimento"),
                AssetGenerati.Configurazione<ConfigArrampicata>("ConfigArrampicata"),
                AssetGenerati.Configurazione<ConfigParkour>("ConfigParkour"),
                AssetGenerati.Configurazione<ConfigTelecamera>("ConfigTelecamera"),
                AssetGenerati.Configurazione<ConfigAcqua>("ConfigAcqua"),
                AssetGenerati.Configurazione<ConfigSalute>("ConfigSalute"));
            lucio.gameObject.AddComponent<RumoriLucio>().Imposta(guardie);
            return lucio;
        }

        static void CreaPiazza(Transform radice)
        {
            var pavimento = MaterialiPalestra.Scacchiera("Palestra_Pavimento", LatoPavimento, LatoCasella);
            Blocco("Pavimento", radice, new Vector3(0f, -SpessorePavimento * 0.5f, 0f),
                new Vector3(LatoPavimento, SpessorePavimento, LatoPavimento), pavimento);
            var chiaro = MaterialiPalestra.TintaUnita("Palestra_Chiaro", MaterialiPalestra.BloccoChiaro);
            var medio = MaterialiPalestra.TintaUnita("Palestra_Medio", MaterialiPalestra.BloccoMedio);
            var scuro = MaterialiPalestra.TintaUnita("Palestra_Scuro", MaterialiPalestra.BloccoScuro);
            var legno = MaterialiPalestra.TintaUnita("Palestra_Legno", MaterialiPalestra.Legno);
            CreaCase(radice, medio);
            CreaLoggia(radice, chiaro);
            CreaOstacoli(radice, scuro, legno);
        }

        /// <summary>Quattro file di case attorno alla piazza, ognuna aperta al centro da un vicolo largo due volte <see cref="MezzoVicolo"/>.</summary>
        static void CreaCase(Transform radice, Material materiale)
        {
            var case_ = Gruppo("Case", radice);
            var centroFila = MezzaPiazza + ProfonditaCase * 0.5f;
            var esterno = MezzaPiazza + ProfonditaCase;
            var lungoX = MezzaPiazza - MezzoVicolo;
            var lungoZ = esterno - MezzoVicolo;
            foreach (var lato in new[] { -1f, 1f })
            foreach (var verso in new[] { -1f, 1f })
            {
                var nordSud = new Vector3(verso * (MezzoVicolo + lungoX * 0.5f), 0f, lato * centroFila);
                Appoggiato($"Case {(lato > 0 ? "nord" : "sud")} {(verso > 0 ? "est" : "ovest")}", case_, nordSud,
                    new Vector3(lungoX, AltezzaCase, ProfonditaCase), materiale);
                var estOvest = new Vector3(lato * centroFila, 0f, verso * (MezzoVicolo + lungoZ * 0.5f));
                Appoggiato($"Case {(lato > 0 ? "est" : "ovest")} {(verso > 0 ? "nord" : "sud")}", case_, estOvest,
                    new Vector3(ProfonditaCase, AltezzaCase, lungoZ), materiale);
            }
        }

        static void CreaLoggia(Transform radice, Material materiale)
        {
            var loggia = Gruppo("Loggia", radice);
            foreach (var x in PilastriLoggia)
                Appoggiato($"Pilastro {x}", loggia, new Vector3(x, 0f, ZPilastri), new Vector3(LatoPilastro, AltezzaLoggia, LatoPilastro), materiale);
            var primo = PilastriLoggia[0] - LatoPilastro;
            var ultimo = PilastriLoggia[^1] + LatoPilastro;
            var profondita = MezzaPiazza - ZPilastri + LatoPilastro * 0.5f;
            Blocco("Tetto della loggia", loggia, new Vector3((primo + ultimo) * 0.5f, AltezzaLoggia + SpessoreTettoLoggia * 0.5f,
                MezzaPiazza - profondita * 0.5f), new Vector3(ultimo - primo, SpessoreTettoLoggia, profondita), materiale);
        }

        static void CreaOstacoli(Transform radice, Material pietra, Material legno)
        {
            var ostacoli = Gruppo("Nascondigli", radice);
            Appoggiato("Pozzo", ostacoli, Vector3.zero, DimensioniPozzo, pietra);
            foreach (var z in BanchiZ)
            foreach (var x in BanchiX)
            {
                Appoggiato($"Banco {x}/{z}", ostacoli, new Vector3(x, 0f, z), DimensioniBanco, legno);
                Decoro($"Tenda {x}/{z}", ostacoli, new Vector3(x, QuotaTenda, z), DimensioniTenda, legno);
            }
            for (var i = 0; i < Casse.Length; i++)
                Appoggiato($"Cassa {i + 1}", ostacoli, Casse[i], Vector3.one * LatoCassa, legno);
            Appoggiato("Carro", ostacoli, CentroCarro, DimensioniCarro, legno);
        }

        /// <summary>NavMesh dei collider della piazza (Lucio e guardie esclusi), salvata come asset accanto alla scena.</summary>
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
