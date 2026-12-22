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
    /// Mette in scena la missione 2 attorno al palazzo Bentivoglio: il cortile con lo studio e il registro dei debiti,
    /// Ermes alle scuderie, due guardie di ronda nel cortile e tre uomini dell'Ordine che entrano quando si ruba il registro.
    /// Al Canale delle Moline usa l'acqua, i tuffi e le vasche dei tintori già costruiti, con Nerina sulla riva.
    /// </summary>
    public static class MissioneFuga
    {
        const string CartellaNavMesh = AssetGenerati.Radice + "/NavMesh";
        const string PercorsoNavMesh = CartellaNavMesh + "/Bologna1506_Fuga.asset";
        const string CartellaDialoghi = "Assets/OmbreDiBologna/Dati/Dialoghi";
        const string NomeRadice = "Missione: La notte della fuga";
        const int SemeGuardie = 2306;
        const int IndiceRuba = 2;

        const float LatoAreaNavMesh = 130f;
        const float SpessoreAreaNavMesh = 1f;
        const float RaggioAgente = 0.3f;
        const float AltezzaAgente = 1.7f;
        const float RaggioParlaErmes = 3f;
        const float RaggioParlaNerina = 2.5f;
        const float AltezzaMuroCortile = 3f;
        const float SpessoreMuroCortile = 0.6f;
        const float AltezzaStudio = 3.5f;
        const float SpessoreMuroStudio = 0.4f;
        const float LarghezzaPortaStudio = 2f;
        const float AltezzaTavolo = 0.85f;
        const float LarghezzaTavolo = 1.6f;
        const float ProfonditaTavolo = 0.8f;
        const float LatoAreaStudio = 4f;
        const float LatoPaloLanterna = 0.16f;

        public static string Costruisci(Transform radice, PostiMissioneFuga posti, ImprontaLuogo palazzo, Missione missione,
            ControlloreLucio lucio, HudLucio hud, NotorietaLucio notorieta, ConfigMissioni config, ConfigNotorieta configNotorieta,
            ConfigAttrezzi attrezzi, ConfigGuardie guardie, ConfigCombattimento combattimento, ConfigAtmosfera atmosfera,
            MaterialiCitta materiali, int livelloGuardie, int livelloFolla, LayerMask ostacoli, out Transform radiceMissione)
        {
            if (posti == null) throw new ArgumentNullException(nameof(posti));
            if (missione == null) throw new ArgumentNullException(nameof(missione));
            if (atmosfera == null) throw new ArgumentNullException(nameof(atmosfera));
            var errori = missione.Valida();
            if (errori.Count > 0) throw new InvalidOperationException("Missione 2: " + string.Join(" ", errori));
            if (posti.Vasche == Vector3.zero) throw new InvalidOperationException("Missione 2: non c'è una tintoria con le vasche.");
            // Le ronde del cortile devono restare fuori dalla vista di Ermes: se no il primo passo della missione è impossibile.
            var daErmes = PianoMissioneFuga.DistanzaMinimaRondeDaErmes(posti);
            if (daErmes < PianoMissioneFuga.DistanzaMinimaDaErmes)
                throw new InvalidOperationException(
                    $"Missione 2: una ronda del cortile passa a {daErmes:0.#} m da Ermes (servono {PianoMissioneFuga.DistanzaMinimaDaErmes:0.#} m).");

            var materialiFigure = new FigureMissione.Materiali();
            radiceMissione = Gruppo(NomeRadice, radice);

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
            if (lucio != null && !lucio.TryGetComponent<InterazioniLucio>(out var interazioni))
            {
                interazioni = lucio.gameObject.AddComponent<InterazioniLucio>();
                interazioni.Imposta(lucio.GetComponent<ComandiGiocatore>());
            }
            var regista = CreaRegista(radiceMissione, lucio, hud);
            gestore.ImpostaRegista(regista);

            CreaCortile(radiceMissione, posti, palazzo, missione, materiali, gestore);
            CreaTuffo(radiceMissione, posti);
            CreaErmes(radiceMissione, posti, missione, config, materialiFigure, livelloFolla, ostacoli, gestore, regista);
            CreaNerina(radiceMissione, posti, missione, materialiFigure, livelloFolla, gestore, regista);
            CreaLanterne(radiceMissione, posti, palazzo, atmosfera, materiali);
            CreaLuoghi(radiceMissione, posti, missione);
            var ordine = CreaGuardie(radiceMissione, posti, missione, materiali, guardie, combattimento, attrezzi, lucio, ostacoli,
                livelloGuardie, gestore);
            var vertici = CreaNavMesh(radiceMissione, posti.Cortile);

            return $"missione 2: cortile ({posti.Cortile.x:0.#}, {posti.Cortile.z:0.#}), Ermes ({posti.Ermes.x:0.#}, " +
                   $"{posti.Ermes.z:0.#}), registro ({posti.Registro.x:0.#}, {posti.Registro.z:0.#}), canale " +
                   $"({posti.Canale.x:0.#}, {posti.Canale.z:0.#}), vasche ({posti.Vasche.x:0.#}, {posti.Vasche.z:0.#}), " +
                   $"{ordine} guardie (3 dell'Ordine spente fino al furto, ronde del cortile a {daErmes:0.#} m da Ermes), " +
                   $"NavMesh {vertici} vertici";
        }

        static void CreaCortile(Transform genitore, PostiMissioneFuga posti, ImprontaLuogo palazzo, Missione missione,
            MaterialiCitta materiali, GestoreMissione gestore)
        {
            var avanti = Verso(palazzo.Avanti);
            var destra = Verso(palazzo.Destra);
            var centro = posti.Cortile;
            var mezzo = PianoMissioneFuga.LatoCortile * 0.5f;
            var gruppo = Gruppo("Cortile Bentivoglio", genitore);

            Muro(gruppo, "Muro nord", centro - avanti * mezzo, destra, PianoMissioneFuga.LatoCortile, SpessoreMuroCortile,
                AltezzaMuroCortile, materiali.Pietra);
            foreach (var lato in new[] { -1f, 1f })
                Muro(gruppo, "Muro laterale", centro + destra * (lato * mezzo), avanti, PianoMissioneFuga.LatoCortile,
                    SpessoreMuroCortile, AltezzaMuroCortile, materiali.Pietra);
            // Il lato verso la strada ha il varco in mezzo: da lì entrano Lucio e gli uomini dell'Ordine.
            var tratto = (PianoMissioneFuga.LatoCortile - LarghezzaPortaStudio * 2f) * 0.5f;
            foreach (var lato in new[] { -1f, 1f })
                Muro(gruppo, "Muro verso la strada", centro + avanti * mezzo + destra * (lato * (tratto * 0.5f + LarghezzaPortaStudio * 0.5f)),
                    destra, tratto, SpessoreMuroCortile, AltezzaMuroCortile, materiali.Pietra);
            // Il cortile resta aperto dentro: un piano di pietra lo distingue dal selciato della strada.
            Pavimento(gruppo, "Lastrico del cortile", centro, destra, avanti, PianoMissioneFuga.LatoCortile, PianoMissioneFuga.LatoCortile,
                0.02f, materiali.Lastricato);

            var studio = Gruppo("Studio Bentivoglio", genitore);
            var s = posti.Studio;
            var semilargo = PianoMissioneFuga.LarghezzaStudio * 0.5f;
            var semiprofondo = PianoMissioneFuga.ProfonditaStudio * 0.5f;
            Muro(studio, "Muro di fondo", s - avanti * semiprofondo, destra, PianoMissioneFuga.LarghezzaStudio, SpessoreMuroStudio,
                AltezzaStudio, materiali.Pietra);
            foreach (var lato in new[] { -1f, 1f })
                Muro(studio, "Fianco", s + destra * (lato * semilargo), avanti, PianoMissioneFuga.ProfonditaStudio, SpessoreMuroStudio,
                    AltezzaStudio, materiali.Pietra);
            var spalla = (PianoMissioneFuga.LarghezzaStudio - LarghezzaPortaStudio) * 0.5f;
            foreach (var lato in new[] { -1f, 1f })
                Muro(studio, "Facciata con la porta", s + avanti * semiprofondo + destra * (lato * (spalla * 0.5f + LarghezzaPortaStudio * 0.5f)),
                    destra, spalla, SpessoreMuroStudio, AltezzaStudio, materiali.Pietra);
            Pavimento(studio, "Pavimento dello studio", s, destra, avanti, PianoMissioneFuga.LarghezzaStudio,
                PianoMissioneFuga.ProfonditaStudio, 0.03f, materiali.Legno);
            Scatola(studio, "Tetto dello studio", s + Vector3.up * AltezzaStudio, new Vector3(PianoMissioneFuga.LarghezzaStudio, 0.3f,
                PianoMissioneFuga.ProfonditaStudio), materiali.Coppi, destra, avanti);

            var tavolo = Scatola(studio, "Tavolo del registro", posti.Registro + Vector3.up * (AltezzaTavolo * 0.5f),
                new Vector3(LarghezzaTavolo, AltezzaTavolo, ProfonditaTavolo), materiali.Legno, destra, avanti);
            var foglio = Primitiva("Registro dei debiti", studio, materiali.Lastricato,
                new Vector3(0.34f, 0.03f, 0.25f), posti.Registro + Vector3.up * (AltezzaTavolo + 0.02f), false);
            var interazione = foglio.gameObject.AddComponent<InterazioneFurto>();
            interazione.Imposta(MissioniDelGioco.RegistroDebiti, gestore, foglio.gameObject);
            foglio.gameObject.AddComponent<LuogoMissione>().Imposta(MissioniDelGioco.RegistroDebiti, 2f);
        }

        /// <summary>Il punto di tuffo sulla riva del Canale delle Moline, verso l'acqua davanti alla tintoria.</summary>
        static void CreaTuffo(Transform genitore, PostiMissioneFuga posti)
        {
            var avanti = new Vector2(posti.BersaglioTuffo.x - posti.Canale.x, posti.BersaglioTuffo.z - posti.Canale.z);
            if (avanti.sqrMagnitude < 1e-4f) return;
            var gruppo = Gruppo("Punto di tuffo sul Canale delle Moline", genitore);
            PezziOrientati.Tuffo("Tuffo nel Canale delle Moline", gruppo, posti.Canale, avanti.normalized, posti.BersaglioTuffo);
        }

        static void CreaErmes(Transform genitore, PostiMissioneFuga posti, Missione missione, ConfigMissioni config,
            FigureMissione.Materiali materiali, int livello, LayerMask ostacoli, GestoreMissione gestore, RegistaDialoghi regista)
        {
            var go = new GameObject("Ermes Bentivoglio");
            go.transform.SetParent(genitore, false);
            go.transform.position = posti.Ermes;
            var verso = posti.Cortile - posti.Ermes;
            verso.y = 0f;
            go.transform.rotation = verso.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(verso.normalized, Vector3.up) : Quaternion.identity;
            FigureMissione.Animato(FigureMissione.Gentiluomo(go.transform, materiali), "ermes", null);
            var tappa = new GameObject("Tappa di Ermes");
            tappa.transform.SetParent(genitore, false);
            tappa.transform.position = posti.Ermes;
            var agente = go.AddComponent<NavMeshAgent>();
            agente.radius = RaggioAgente;
            agente.height = AltezzaAgente;
            agente.speed = config.Passo;
            agente.updateRotation = false;
            agente.autoBraking = true;
            agente.enabled = false;
            var personaggio = go.AddComponent<PersonaggioMissione>();
            personaggio.Imposta(MissioniDelGioco.Ermes, config, new[] { tappa.transform });
            personaggio.ImpostaOstacoli(ostacoli);
            var parla = go.AddComponent<ParlaCon>();
            parla.Imposta(MissioniDelGioco.Ermes, MissioniDelGioco.DialogoCongedo, RaggioParlaErmes, gestore, regista);
            LivelliFisici.ImpostaRicorsivo(go, livello);
        }

        static void CreaNerina(Transform genitore, PostiMissioneFuga posti, Missione missione, FigureMissione.Materiali materiali,
            int livello, GestoreMissione gestore, RegistaDialoghi regista)
        {
            var go = new GameObject("Nerina alle vasche");
            go.transform.SetParent(genitore, false);
            go.transform.position = posti.Nerina;
            var verso = posti.Vasche - posti.Nerina;
            verso.y = 0f;
            go.transform.rotation = verso.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(verso.normalized, Vector3.up) : Quaternion.identity;
            FigureMissione.Animato(FigureMissione.Nerina(go.transform, materiali), "nerina", regista);
            go.AddComponent<LuogoMissione>().Imposta(MissioniDelGioco.Nerina, RaggioParlaNerina);
            var parla = go.AddComponent<ParlaCon>();
            parla.Imposta(MissioniDelGioco.Nerina, MissioniDelGioco.DialogoTuffo, RaggioParlaNerina, gestore, regista);
            LivelliFisici.ImpostaRicorsivo(go, livello);
        }

        /// <summary>Cinque lanterne calde: studio, due nel cortile, scuderie e riva delle vasche. Il resto resta buio.</summary>
        static void CreaLanterne(Transform genitore, PostiMissioneFuga posti, ImprontaLuogo palazzo, ConfigAtmosfera atmosfera,
            MaterialiCitta materiali)
        {
            var gruppo = Gruppo("Lanterne della notte", genitore);
            var avanti = Verso(palazzo.Avanti);
            var destra = Verso(palazzo.Destra);
            var fiamma = MaterialiPalestra.Emissivo("Atmosfera_Fiamma", atmosfera.ColoreFiamma, atmosfera.EmissioneFiamma);
            CostruttoreAtmosfera.Lanterna("Lanterna dello studio", gruppo,
                posti.Registro + destra * (LarghezzaTavolo * 0.5f - 0.25f) + Vector3.up * (AltezzaTavolo + 0.02f),
                atmosfera, materiali.Legno, fiamma);
            var dentro = PianoMissioneFuga.LatoCortile * 0.5f - 1.2f;
            LanternaSuPalo(gruppo, "Lanterna del cortile 0", posti.Cortile + avanti * dentro + destra * dentro,
                atmosfera, materiali.Legno, fiamma);
            LanternaSuPalo(gruppo, "Lanterna del cortile 1", posti.Cortile - avanti * dentro - destra * dentro,
                atmosfera, materiali.Legno, fiamma);
            LanternaSuPalo(gruppo, "Lanterna delle scuderie", posti.Ermes + destra * 1.4f, atmosfera, materiali.Legno, fiamma);
            var lungo = posti.BersaglioTuffo - posti.Canale;
            lungo.y = 0f;
            if (lungo.sqrMagnitude < 1e-4f) lungo = destra;
            LanternaSuPalo(gruppo, "Lanterna della riva", posti.Nerina + lungo.normalized * 1.4f, atmosfera, materiali.Legno, fiamma);
        }

        static void LanternaSuPalo(Transform genitore, string nome, Vector3 piede, ConfigAtmosfera atmosfera,
            Material legno, Material fiamma)
        {
            Scatola(genitore, nome + " (palo)", piede + Vector3.up * (atmosfera.AltezzaLanterna * 0.5f),
                new Vector3(LatoPaloLanterna, atmosfera.AltezzaLanterna, LatoPaloLanterna), legno);
            CostruttoreAtmosfera.Lanterna(nome, genitore, piede + Vector3.up * atmosfera.AltezzaLanterna, atmosfera, legno, fiamma);
        }

        static void CreaLuoghi(Transform genitore, PostiMissioneFuga posti, Missione missione)
        {
            Luogo(genitore, "Cortile", posti.Cortile, MissioniDelGioco.CortileBentivoglio,
                Raggio(missione, MissioniDelGioco.CortileBentivoglio));
            Luogo(genitore, "Studio", posti.Studio, MissioniDelGioco.StudioBentivoglio,
                Raggio(missione, MissioniDelGioco.StudioBentivoglio));
            Luogo(genitore, "Canale delle Moline", posti.Canale, MissioniDelGioco.CanaleMoline,
                Raggio(missione, MissioniDelGioco.CanaleMoline));
            Luogo(genitore, "Vasche dei tintori", posti.Vasche, MissioniDelGioco.VascheTintori,
                Raggio(missione, MissioniDelGioco.VascheTintori));
        }

        static int CreaGuardie(Transform genitore, PostiMissioneFuga posti, Missione missione, MaterialiCitta materiali,
            ConfigGuardie guardie, ConfigCombattimento combattimento, ConfigAttrezzi attrezzi, ControlloreLucio lucio,
            LayerMask ostacoli, int livello, GestoreMissione gestore)
        {
            var materialiGuardia = new CostruttoreGuardia.Materiali(guardie);
            var ronde = Gruppo("Ronde del cortile", genitore);
            for (var i = 0; i < posti.RondeCortile.Length; i++)
                CostruttoreGuardia.Crea($"Guardia del cortile {i}", ronde, posti.RondeCortile[i], guardie, combattimento,
                    materialiGuardia, lucio, ostacoli, livello, SemeGuardie + i, attrezzi);
            var ordine = Gruppo("Uomini dell'Ordine", genitore);
            for (var i = 0; i < posti.PercorsoOrdine.Length; i++)
                CostruttoreGuardia.Crea($"Uomo dell'Ordine {i}", ordine, posti.PercorsoOrdine[i], guardie, combattimento,
                    materialiGuardia, lucio, ostacoli, livello, SemeGuardie + 10 + i, attrezzi, RuoloFigura.UomoPagato);
            ordine.gameObject.SetActive(false);
            var comparsa = genitore.gameObject.AddComponent<ComparsaAllObiettivo>();
            comparsa.Imposta(gestore, ordine.gameObject, IndiceRuba);
            return posti.RondeCortile.Length + posti.PercorsoOrdine.Length;
        }

        static int CreaNavMesh(Transform genitore, Vector3 centro)
        {
            var gruppo = Gruppo("NavMesh della missione", genitore);
            var area = Gruppo("Area", gruppo);
            area.position = new Vector3(centro.x, -SpessoreAreaNavMesh * 0.5f, centro.z);
            area.gameObject.AddComponent<BoxCollider>().size = new Vector3(LatoAreaNavMesh, SpessoreAreaNavMesh, LatoAreaNavMesh);
            var superficie = gruppo.gameObject.AddComponent<NavMeshSurface>();
            superficie.collectObjects = CollectObjects.Children;
            superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            superficie.layerMask = Physics.DefaultRaycastLayers;
            superficie.BuildNavMesh();
            var dati = superficie.navMeshData ?? throw new InvalidOperationException("NavMesh della missione 2 non costruita: l'area è vuota.");
            AssetGenerati.AssicuraCartella(CartellaNavMesh);
            AssetDatabase.DeleteAsset(PercorsoNavMesh);
            AssetDatabase.CreateAsset(dati, PercorsoNavMesh);
            superficie.navMeshData = dati;
            return NavMesh.CalculateTriangulation().vertices.Length;
        }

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

        static float Raggio(Missione missione, string id)
        {
            foreach (var obiettivo in missione.Obiettivi)
                if (obiettivo != null && obiettivo.IdBersaglio == id && obiettivo.UsaRaggio && obiettivo.Raggio > 0f)
                    return obiettivo.Raggio;
            return 3f;
        }

        static LuogoMissione Luogo(Transform genitore, string nome, Vector3 posizione, string id, float raggio)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(genitore, false);
            go.transform.position = posizione;
            var luogo = go.AddComponent<LuogoMissione>();
            luogo.Imposta(id, raggio);
            return luogo;
        }

        static Vector3 Verso(Vector2 direzione) => new(direzione.x, 0f, direzione.y);

        static void Muro(Transform genitore, string nome, Vector3 centro, Vector3 lungo, float lunghezza, float spessore,
            float altezza, Material materiale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            go.transform.SetParent(genitore, false);
            go.transform.position = centro + Vector3.up * (altezza * 0.5f);
            // La lunghezza sta sull'asse X locale: X = lungo, Z di traverso.
            go.transform.rotation = Quaternion.LookRotation(Vector3.Cross(lungo, Vector3.up), Vector3.up);
            go.transform.localScale = new Vector3(lunghezza, altezza, spessore);
        }

        static void Pavimento(Transform genitore, string nome, Vector3 centro, Vector3 lungo, Vector3 avanti, float larghezza,
            float profondita, float quota, Material materiale) =>
            Scatola(genitore, nome, centro + Vector3.up * (quota * 0.5f), new Vector3(larghezza, quota, profondita), materiale, lungo, avanti);

        static Transform Scatola(Transform genitore, string nome, Vector3 centro, Vector3 dimensioni, Material materiale,
            Vector3 lungo, Vector3 avanti)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            go.transform.SetParent(genitore, false);
            go.transform.position = centro;
            go.transform.rotation = Quaternion.LookRotation(avanti, Vector3.up);
            go.transform.localScale = dimensioni;
            return go.transform;
        }

        static Transform Scatola(Transform genitore, string nome, Vector3 centro, Vector3 dimensioni, Material materiale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            go.transform.SetParent(genitore, false);
            go.transform.position = centro;
            go.transform.localScale = dimensioni;
            return go.transform;
        }

        static Transform Primitiva(string nome, Transform genitore, Material materiale, Vector3 dimensioni, Vector3 posizione,
            bool conCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            if (!conCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            go.transform.SetParent(genitore, false);
            go.transform.localPosition = posizione;
            go.transform.localScale = dimensioni;
            return go.transform;
        }
    }
}
