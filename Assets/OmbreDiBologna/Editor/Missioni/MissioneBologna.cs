using System;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Mette la missione 1 in Bologna 1506: i bandi affissi davanti al Podestà, ser Anselmo che aspetta lì e poi attraversa la
    /// piazza fino a una casa dall'altra parte, i tetti della casa dei tintori con Nerina sopra, quattro guardie in piazza con una
    /// ronda breve, la caccia comune e il <see cref="GestoreMissione"/> con l'asset, l'HUD e il salvataggio. Cuoce una NavMesh
    /// solo per l'area della piazza, su un collider apposta, perché Bologna non ne aveva e le guardie non si muoverebbero.
    /// </summary>
    public static class MissioneBologna
    {
        const string CartellaNavMesh = AssetGenerati.Radice + "/NavMesh";
        /// <summary>I dialoghi della missione: l'id è il nome del file, senza estensione.</summary>
        const string CartellaDialoghi = "Assets/OmbreDiBologna/Dati/Dialoghi";
        const float RaggioParlaNerina = 3f;
        const string PercorsoNavMesh = CartellaNavMesh + "/Bologna1506_IlBando.asset";
        const string NomeRadice = "Missione: Il bando";
        const int SemeGuardie = 1506;

        const float SpessoreAreaNavMesh = 1f;
        const float RaggioAgente = 0.3f;
        const float AltezzaAgente = 1.7f;
        const float RaggioLuogoPredefinito = 3f;

        /// <summary>Costruisce la missione sotto <paramref name="radice"/> e torna il resoconto per il builder.</summary>
        public static string Costruisci(Transform radice, PostiMissioneBologna piano, ControlloreLucio lucio, HudLucio hud,
            NotorietaLucio notorieta, ConfigMissioni config, ConfigNotorieta configNotorieta, ConfigAttrezzi attrezzi,
            ConfigGuardie guardie, ConfigCombattimento combattimento, int livelloGuardie, int livelloFolla, LayerMask ostacoli,
            out Transform radiceMissione)
        {
            var missione = Missione();
            var errori = PianoMissioneBologna.Verifica(missione, piano);
            if (errori.Count > 0) throw new InvalidOperationException("Missione 1: " + string.Join(" ", errori));

            var materiali = new FigureMissione.Materiali();
            radiceMissione = Gruppo(NomeRadice, radice);
            CreaBandi(radiceMissione, piano, materiali);
            // Il luogo guarda la piazza, come il cartello: la prova dei nascondigli deve sapere da che parte è il portico scoperto.
            Luogo(radiceMissione, "Bandi affissi", piano.Bandi, MissioniDelGioco.BandiPiazzaMaggiore,
                Raggio(missione, MissioniDelGioco.BandiPiazzaMaggiore), VersoPiazza(piano));
            Luogo(radiceMissione, "Tetti dei tintori", piano.TettiTintori, MissioniDelGioco.TettiTintori, Raggio(missione, MissioniDelGioco.TettiTintori));
            var serAnselmo = CreaSerAnselmo(radiceMissione, piano, config, materiali, livelloFolla, ostacoli);

            var caccia = new GameObject("Caccia comune");
            caccia.transform.SetParent(radiceMissione, false);
            caccia.AddComponent<GestoreCaccia>().Imposta(configNotorieta, notorieta);
            // In Bologna le guardie combattono davvero: senza i turni restano a DistanzaAttesa e non attaccano mai.
            Gruppo("Combattimento", radiceMissione).gameObject.AddComponent<GestoreCombattimento>()
                .Imposta(combattimento);

            var gestore = radiceMissione.gameObject.AddComponent<GestoreMissione>();
            gestore.Imposta(missione, config, lucio, notorieta, caccia.GetComponent<GestoreCaccia>(), hud);
            gestore.UsaConfigAttrezzi(attrezzi);
            CostruttoreMissioni.PreparaConto(gestore);
            // Con E si parla: in Bologna l'InterazioniLucio non c'era (stava solo nella piazza di prova).
            if (lucio != null && !lucio.TryGetComponent<InterazioniLucio>(out var interazioni))
            {
                interazioni = lucio.gameObject.AddComponent<InterazioniLucio>();
                interazioni.Imposta(lucio.GetComponent<ComandiGiocatore>());
            }
            // Il regista dei dialoghi e la Nerina con cui si parla: la figura sa a quale obiettivo appartiene il suo dialogo.
            var regista = CreaRegista(radiceMissione, lucio, hud);
            gestore.ImpostaRegista(regista);
            CreaNerina(radiceMissione, piano, missione, materiali, livelloFolla, gestore, regista);

            var vertici = CreaNavMesh(radiceMissione, piano);
            CreaGuardie(radiceMissione, piano, materiali, guardie, combattimento, attrezzi, lucio, ostacoli, livelloGuardie);
            // Ser Anselmo aspetta ai bandi finché la missione non arriva al Segui, anche dopo un Riprova o una ripresa.
            serAnselmo.AspettaIlSegui(gestore, IndiceSegui(missione));

            return $"missione 1: dialoghi {Dialoghi().Length}, interazioni su Lucio {(lucio != null && lucio.GetComponent<InterazioniLucio>() != null)}, " +
                   $"bandi a ({piano.Bandi.x:0.#}, {piano.Bandi.z:0.#}), ser Anselmo fino a " +
                   $"({piano.ArrivoSerAnselmo.x:0.#}, {piano.ArrivoSerAnselmo.z:0.#}), tetti a ({piano.TettiTintori.x:0.#}, " +
                   $"{piano.TettiTintori.z:0.#}) a {piano.TettiTintori.y:0.#} m, {piano.Ronde.Length} guardie " +
                   $"(ronde a {PianoMissioneBologna.DistanzaMinimaRonde(piano):0.#} m da bandi e cammino), " +
                   $"NavMesh {vertici} vertici su {PianoMissioneBologna.AreaNavMesh(piano).Lato:0} m";
        }

        static Missione Missione()
        {
            // Gli asset li ha già rigenerati il builder di Bologna, prima di caricare le configurazioni.
            var missione = AssetDatabase.LoadAssetAtPath<Missione>(CostruttoreMissioni.PercorsoIlBando);
            if (missione == null) throw new InvalidOperationException($"Manca l'asset {CostruttoreMissioni.PercorsoIlBando}.");
            return missione;
        }

        static float Raggio(Missione missione, string id)
        {
            foreach (var obiettivo in missione.Obiettivi)
                if (obiettivo != null && obiettivo.IdBersaglio == id && obiettivo.UsaRaggio && obiettivo.Raggio > 0f)
                    return obiettivo.Raggio;
            return RaggioLuogoPredefinito;
        }

        static LuogoMissione Luogo(Transform genitore, string nome, Vector3 posizione, string id, float raggio,
            Quaternion? rotazione = null)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(genitore, false);
            go.transform.SetPositionAndRotation(posizione, rotazione ?? Quaternion.identity);
            var luogo = go.AddComponent<LuogoMissione>();
            luogo.Imposta(id, raggio);
            return luogo;
        }

        static Quaternion VersoPiazza(PostiMissioneBologna piano)
        {
            var verso = piano.CentroPiazza - piano.Bandi;
            verso.y = 0f;
            return verso.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(verso.normalized, Vector3.up) : Quaternion.identity;
        }

        /// <summary>Due pali, una traversa e tre fogli: i bandi che Lucio deve raggiungere, sotto il portico del Podestà.</summary>
        static void CreaBandi(Transform genitore, PostiMissioneBologna piano, FigureMissione.Materiali materiali)
        {
            var gruppo = Gruppo("Cartello dei bandi", genitore);
            gruppo.SetPositionAndRotation(piano.Bandi, VersoPiazza(piano));
            Cubo(gruppo, "Palo sinistro", materiali.Legno, new Vector3(0.08f, 2.1f, 0.08f), new Vector3(-0.6f, 1.05f, 0f));
            Cubo(gruppo, "Palo destro", materiali.Legno, new Vector3(0.08f, 2.1f, 0.08f), new Vector3(0.6f, 1.05f, 0f));
            Cubo(gruppo, "Traversa", materiali.Legno, new Vector3(1.3f, 0.08f, 0.08f), new Vector3(0f, 2.05f, 0f));
            for (var i = 0; i < 3; i++)
                Cubo(gruppo, $"Bando {i}", materiali.Carta, new Vector3(0.34f, 0.44f, 0.02f), new Vector3(-0.4f + i * 0.4f, 1.6f, 0.05f));
            // Lo spazio dietro il cartello, tra i pali e il muro: chi ci sta è nascosto e può ascoltare senza essere visto
            // dalle ronde (senza, i bandi sono in piena vista dal centro della piazza e l'ascolto è impossibile).
            var ombra = new GameObject("Ombra dietro i bandi");
            ombra.transform.SetParent(gruppo, false);
            ombra.transform.localPosition = new Vector3(0f, 1f, -0.85f);
            ombra.transform.localScale = new Vector3(1.8f, 2f, 1.2f);
            ombra.AddComponent<Nascondiglio>().Imposta(TipoNascondiglio.PozzoDiLuce);
        }

        static void Cubo(Transform genitore, string nome, Material materiale, Vector3 dimensioni, Vector3 posizione)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            go.transform.SetParent(genitore, false);
            go.transform.localScale = dimensioni;
            go.transform.localPosition = posizione;
        }

        /// <summary>L'indice del primo obiettivo Segui della missione: prima di quello ser Anselmo non si muove.</summary>
        static int IndiceSegui(Missione missione)
        {
            for (var i = 0; i < missione.Obiettivi.Count; i++)
                if (missione.Obiettivi[i] != null && missione.Obiettivi[i].Tipo == TipoObiettivo.Segui) return i;
            return 0;
        }

        static PersonaggioMissione CreaSerAnselmo(Transform genitore, PostiMissioneBologna piano, ConfigMissioni config,
            FigureMissione.Materiali materiali, int livello, LayerMask ostacoli)
        {
            var go = new GameObject("Ser Anselmo Guarnaschi");
            go.transform.SetParent(genitore, false);
            var verso = piano.CentroPiazza - piano.SerAnselmoPartenza;
            verso.y = 0f;
            go.transform.SetPositionAndRotation(piano.SerAnselmoPartenza,
                verso.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(verso.normalized, Vector3.up) : Quaternion.identity);
            var figuraAnselmo = FigureMissione.Notaio(go.transform, materiali);
            var tappe = new Transform[piano.TappeSerAnselmo.Length];
            for (var i = 0; i < tappe.Length; i++)
            {
                var tappa = new GameObject($"Tappa {i}");
                tappa.transform.SetParent(genitore, false);
                tappa.transform.position = piano.TappeSerAnselmo[i];
                tappe[i] = tappa.transform;
            }
            var agente = go.AddComponent<NavMeshAgent>();
            agente.radius = RaggioAgente;
            agente.height = AltezzaAgente;
            agente.speed = config.Passo;
            agente.updateRotation = false;
            agente.autoBraking = false;
            agente.stoppingDistance = 0f;
            agente.enabled = false;
            var personaggio = go.AddComponent<PersonaggioMissione>();
            personaggio.Imposta(MissioniDelGioco.SerAnselmo, config, tappe);
            personaggio.ImpostaOstacoli(ostacoli);
            FigureMissione.Animato(figuraAnselmo, "anselmo", null, personaggio);
            LivelliFisici.ImpostaRicorsivo(go, livello);
            return personaggio;
        }

        static void CreaNerina(Transform genitore, PostiMissioneBologna piano, Missione missione, FigureMissione.Materiali materiali,
            int livello, GestoreMissione gestore, RegistaDialoghi regista)
        {
            var go = new GameObject("Nerina");
            go.transform.SetParent(genitore, false);
            go.transform.position = piano.Nerina;
            FigureMissione.Animato(FigureMissione.Nerina(go.transform, materiali), "nerina", regista);
            go.AddComponent<LuogoMissione>().Imposta(MissioniDelGioco.Nerina, Raggio(missione, MissioniDelGioco.Nerina));
            // Con E si parla solo quando l'obiettivo attivo è il Parla con il dialogo di Nerina.
            var parla = go.AddComponent<ParlaCon>();
            parla.Imposta(MissioniDelGioco.Nerina, MissioniDelGioco.DialogoNerina, RaggioParlaNerina, gestore, regista);
            LivelliFisici.ImpostaRicorsivo(go, livello);
        }

        /// <summary>Il regista dei dialoghi, con i TextAsset di Dati/Dialoghi (l'id è il nome del file).</summary>
        static RegistaDialoghi CreaRegista(Transform genitore, ControlloreLucio lucio, HudLucio hud)
        {
            var go = Gruppo("Dialoghi", genitore);
            var regista = go.gameObject.AddComponent<RegistaDialoghi>();
            regista.Imposta(Dialoghi(), hud, lucio, lucio != null ? lucio.GetComponent<ComandiGiocatore>() : null);
            return regista;
        }

        static TextAsset[] Dialoghi() =>
            AssetDatabase.FindAssets("t:TextAsset", new[] { CartellaDialoghi })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(percorso => percorso.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                .OrderBy(percorso => percorso, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<TextAsset>)
                .Where(dialogo => dialogo != null)
                .ToArray();

        /// <summary>
        /// NavMesh della sola area della missione: un piano invisibile figlio della superficie, così la cottura non prende tutta
        /// la città. Le guardie e ser Anselmo stanno dentro il quadrato e i loro agenti la trovano sotto i piedi.
        /// </summary>
        static int CreaNavMesh(Transform genitore, PostiMissioneBologna piano)
        {
            var (centro, lato) = PianoMissioneBologna.AreaNavMesh(piano);
            var gruppo = Gruppo("NavMesh della missione", genitore);
            var area = Gruppo("Area", gruppo);
            area.position = new Vector3(centro.x, -SpessoreAreaNavMesh * 0.5f, centro.z);
            area.gameObject.AddComponent<BoxCollider>().size = new Vector3(lato, SpessoreAreaNavMesh, lato);
            var superficie = gruppo.gameObject.AddComponent<NavMeshSurface>();
            superficie.collectObjects = CollectObjects.Children;
            superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            superficie.layerMask = Physics.DefaultRaycastLayers;
            superficie.BuildNavMesh();
            var dati = superficie.navMeshData ?? throw new InvalidOperationException("NavMesh della missione non costruita: l'area è vuota.");
            AssetGenerati.AssicuraCartella(CartellaNavMesh);
            AssetDatabase.DeleteAsset(PercorsoNavMesh);
            AssetDatabase.CreateAsset(dati, PercorsoNavMesh);
            superficie.navMeshData = dati;
            return NavMesh.CalculateTriangulation().vertices.Length;
        }

        static void CreaGuardie(Transform genitore, PostiMissioneBologna piano, FigureMissione.Materiali materiali, ConfigGuardie guardie,
            ConfigCombattimento combattimento, ConfigAttrezzi attrezzi, ControlloreLucio lucio, LayerMask ostacoli, int livello)
        {
            var materialiGuardia = new CostruttoreGuardia.Materiali(guardie);
            var gruppo = Gruppo("Guardie della piazza", genitore);
            for (var i = 0; i < piano.Ronde.Length; i++)
                CostruttoreGuardia.Crea($"Guardia {i}", gruppo, piano.Ronde[i], guardie, combattimento, materialiGuardia, lucio, ostacoli,
                    livello, SemeGuardie + i, attrezzi);
        }
    }
}
