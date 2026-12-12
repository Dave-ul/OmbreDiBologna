using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// I pezzi comuni delle due parti del ritorno: la folla ferma in poche mesh (sempre <see cref="Popolano"/>, perché è
    /// contando quei componenti che Lucio si confonde), i gruppi che camminano, i dialoghi, i luoghi e la NavMesh della
    /// missione. Così <see cref="MissioneRitornoRocca"/> e <see cref="MissioneRitornoStatua"/> restano corti.
    /// </summary>
    public static class MissioniRitorno
    {
        public const string CartellaDialoghi = "Assets/OmbreDiBologna/Dati/Dialoghi";
        public const string CartellaNavMesh = AssetGenerati.Radice + "/NavMesh";
        public const float SpessoreAreaNavMesh = 1f;
        public const float RaggioAgente = 0.3f;
        public const float AltezzaAgente = 1.7f;
        const float SpazioTraFile = 1.05f;

        /// <summary>Quante figure ferme e in quante mesh: una per materiale.</summary>
        public readonly struct Folla
        {
            public readonly int Figure;
            public readonly int DrawCall;

            public Folla(int figure, int drawCall)
            {
                Figure = figure;
                DrawCall = drawCall;
            }
        }

        public static RegistaDialoghi Regista(Transform genitore, ControlloreLucio lucio, HudLucio hud)
        {
            var regista = Gruppo("Dialoghi", genitore).gameObject.AddComponent<RegistaDialoghi>();
            regista.Imposta(Dialoghi(), hud, lucio, lucio != null ? lucio.GetComponent<ComandiGiocatore>() : null);
            return regista;
        }

        public static TextAsset[] Dialoghi() =>
            AssetDatabase.FindAssets("t:TextAsset", new[] { CartellaDialoghi })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(percorso => percorso.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                .OrderBy(percorso => percorso, StringComparer.Ordinal)
                .Select(percorso => AssetDatabase.LoadAssetAtPath<TextAsset>(percorso))
                .Where(dialogo => dialogo != null)
                .ToArray();

        /// <summary>
        /// La folla ferma davanti a un luogo, in file che si allontanano lungo <paramref name="avanti"/> e guardano indietro
        /// (<paramref name="verso"/>): figure senza collider né agente, unite in una mesh sola.
        /// </summary>
        public static Folla FollaFerma(Transform genitore, string nome, Vector3 centro, Vector3 avanti, Vector3 destra,
            Vector3 verso, int figure, ConfigRitorno config, ConfigFolla configPopolani, CostruttorePopolano.Materiali materiali,
            int livello, ArchivioMeshUnite archivio, string nomeMesh, Vector3? vietato = null, float raggioVietato = 0f)
        {
            var folla = Gruppo(nome, genitore);
            var fermi = Gruppo("Folla ferma", folla);
            var caso = new System.Random(config.SemeFolla);
            var file = Mathf.Max(1, config.FileFigure);
            var colonne = Mathf.Max(1, Mathf.CeilToInt(figure / (float)file));
            var messe = 0;
            for (var fila = 0; fila < file && messe < figure; fila++)
                for (var colonna = 0; colonna < colonne && messe < figure; colonna++)
                {
                    var scostamento = (colonna - (colonne - 1) * 0.5f) * config.PassoFigure +
                                      (float)(caso.NextDouble() - 0.5) * 0.35f;
                    var fondo = config.DistanzaPrimaFila + fila * config.PassoFigure * SpazioTraFile +
                               (float)(caso.NextDouble() - 0.5) * 0.3f;
                    var piedi = centro + avanti * fondo + destra * scostamento;
                    if (vietato.HasValue && InPianta(piedi, vietato.Value) < raggioVietato) continue;
                    Spettatore(fermi, piedi, Imbardata(piedi, verso), Aspetto(caso), configPopolani, materiali, livello);
                    messe++;
                }
            var unita = UnioneIsolato.Unisci(fermi, nomeMesh, archivio);
            // L'"Aspetto" nasce su Default: le guardie devono ignorarlo come le persone.
            LivelliFisici.ImpostaRicorsivo(fermi.gameObject, livello);
            var aspetto = fermi.Find(UnioneIsolato.NomeAspetto).GetComponent<MeshRenderer>();
            return new Folla(messe, Mathf.Max(1, aspetto != null ? aspetto.sharedMaterials.Length : 0));
        }

        /// <summary>I gruppi che vanno e vengono davanti al luogo, con le tappe parallele al fronte.</summary>
        public static int Gruppi(Transform genitore, string nome, Vector3 centro, Vector3 avanti, Vector3 destra,
            ConfigRitorno ritorno, ConfigFolla folla, CostruttorePopolano.Materiali materiali, int livello, System.Random caso)
        {
            var gruppoRadice = Gruppo(nome, genitore);
            var popolani = 0;
            for (var i = 0; i < ritorno.GruppiMobili; i++)
            {
                var lato = (i % 2 == 0 ? 1f : -1f) * ritorno.ScostamentoGruppi;
                var lunghezza = 6f + i * 2f;
                var prima = centro + avanti * (ritorno.DistanzaPrimaFila + 1.5f) + destra * (lato * lunghezza);
                var dopo = centro + avanti * (ritorno.DistanzaPrimaFila + 1.5f) - destra * (lato * lunghezza);
                var imbardata = Imbardata(dopo, prima);
                var membri = ritorno.PopolaniPerGruppo + caso.Next(3);
                var gruppo = Gruppo($"Gruppo {i}", gruppoRadice);
                gruppo.SetPositionAndRotation(prima, Quaternion.Euler(0f, imbardata, 0f));
                var persone = new Popolano[membri];
                for (var m = 0; m < membri; m++)
                {
                    var posto = FormazioneGruppo.InMondo(prima, imbardata, FormazioneGruppo.Posto(m, membri, folla));
                    persone[m] = CostruttorePopolano.Crea($"Popolano {m + 1}", gruppo, posto, imbardata, Aspetto(caso), folla,
                        materiali, livello);
                }
                var tappe = new[]
                {
                    new TappaRonda { Posizione = prima, Sosta = 2.5f, Orienta = true, Imbardata = imbardata },
                    new TappaRonda { Posizione = dopo, Sosta = 2.5f, Orienta = true, Imbardata = Imbardata(prima, dopo) },
                };
                gruppo.gameObject.AddComponent<GruppoFolla>().Imposta(folla, tappe, persone, folla.VelocitaGruppi);
                popolani += membri;
            }
            return popolani;
        }

        /// <summary>
        /// Una figura ferma che non si muove: niente collider (Lucio le passa in mezzo) e niente NavMeshAgent, che senza
        /// NavMesh non nascerebbe (vedi <c>Popolano</c>).
        /// </summary>
        public static void Spettatore(Transform genitore, Vector3 piedi, float imbardata, in CostruttorePopolano.Aspetto aspetto,
            ConfigFolla config, CostruttorePopolano.Materiali materiali, int livello)
        {
            var go = new GameObject("Spettatore");
            go.transform.SetParent(genitore, false);
            go.transform.SetPositionAndRotation(piedi, Quaternion.Euler(0f, imbardata, 0f));
            var perni = CostruttorePopolano.CreaFigura(go.transform, aspetto, materiali);
            var popolano = go.AddComponent<Popolano>();
            popolano.Imposta(config, perni.Figura, perni.SpallaSinistra, perni.SpallaDestra, perni.AncaSinistra, perni.AncaDestra,
                aspetto.Fase);
            LivelliFisici.ImpostaRicorsivo(go, livello);
        }

        /// <summary>
        /// La NavMesh della missione: un'area invisibile che copre tutti i posti, con il margine dato, salvata in
        /// <paramref name="percorso"/>. Torna i vertici per il resoconto.
        /// </summary>
        public static int NavMesh(Transform genitore, IEnumerable<Vector3> punti, float margine, string percorso,
            IEnumerable<(Vector3 Centro, float Lato)> areeAlte = null)
        {
            var elenco = punti.ToArray();
            var minX = elenco.Min(p => p.x) - margine;
            var maxX = elenco.Max(p => p.x) + margine;
            var minZ = elenco.Min(p => p.z) - margine;
            var maxZ = elenco.Max(p => p.z) + margine;
            var gruppo = Gruppo("NavMesh della missione", genitore);
            var area = Gruppo("Area", gruppo);
            area.position = new Vector3((minX + maxX) * 0.5f, -SpessoreAreaNavMesh * 0.5f, (minZ + maxZ) * 0.5f);
            area.gameObject.AddComponent<BoxCollider>().size = new Vector3(maxX - minX, SpessoreAreaNavMesh, maxZ - minZ);
            if (areeAlte != null)
            {
                var i = 0;
                foreach (var alta in areeAlte)
                    Area(gruppo, $"Area in quota {i++}", alta.Centro, alta.Lato);
            }
            var superficie = gruppo.gameObject.AddComponent<NavMeshSurface>();
            superficie.collectObjects = CollectObjects.Children;
            superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            superficie.layerMask = Physics.DefaultRaycastLayers;
            superficie.BuildNavMesh();
            var dati = superficie.navMeshData ?? throw new InvalidOperationException("NavMesh della missione 7 non costruita.");
            AssetGenerati.AssicuraCartella(CartellaNavMesh);
            AssetDatabase.DeleteAsset(percorso);
            AssetDatabase.CreateAsset(dati, percorso);
            superficie.navMeshData = dati;
            return UnityEngine.AI.NavMesh.CalculateTriangulation().vertices.Length;
        }

        /// <summary>Un'area invisibile alla quota data, per le guardie che stanno in alto (i ponteggi).</summary>
        public static void Area(Transform genitore, string nome, Vector3 centro, float lato)
        {
            var area = Gruppo(nome, genitore);
            area.position = centro + Vector3.down * (SpessoreAreaNavMesh * 0.5f);
            area.gameObject.AddComponent<BoxCollider>().size = new Vector3(lato, SpessoreAreaNavMesh, lato);
        }

        public static LuogoMissione Luogo(Transform genitore, string nome, Vector3 posizione, string id, float raggio)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(genitore, false);
            go.transform.position = posizione;
            var luogo = go.AddComponent<LuogoMissione>();
            luogo.Imposta(id, raggio);
            return luogo;
        }

        public static float Raggio(Missione missione, string id)
        {
            foreach (var obiettivo in missione.Obiettivi)
                if (obiettivo != null && obiettivo.IdBersaglio == id && obiettivo.UsaRaggio && obiettivo.Raggio > 0f)
                    return obiettivo.Raggio;
            return 3f;
        }

        public static CostruttorePopolano.Aspetto Aspetto(System.Random caso) => new(
            1.6f + 0.1f * (float)(caso.NextDouble() * 2.0 - 1.0), caso.NextDouble() < 0.5,
            caso.Next(MaterialiPalestra.VestiPopolani.Length), caso.Next(MaterialiPalestra.BerrettePopolani.Length),
            (float)caso.NextDouble());

        public static float Imbardata(Vector3 da, Vector3 a) => Mathf.Atan2(a.x - da.x, a.z - da.z) * Mathf.Rad2Deg;

        public static float Imbardata(Vector3 direzione) => Imbardata(Vector3.zero, direzione);

        public static float InPianta(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        public static Vector3 Verso(Vector2 direzione) => new(direzione.x, 0f, direzione.y);

        public static Vector3 Piatto(Vector3 direzione)
        {
            direzione.y = 0f;
            return direzione.sqrMagnitude > 1e-6f ? direzione.normalized : Vector3.forward;
        }
    }
}
