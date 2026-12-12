using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// L'ultima scena giocabile: Nerina alle vasche dei tintori della missione 2, la Compagnia del Portico sulla riva (una mesh
    /// sola, accesa solo con conto alto), i fratelli con i cavalli alla porta verso Ferrara (due cavalli o uno secondo il
    /// conto), le lanterne se è sera e il bersaglio "destino" che <see cref="DestinoEpilogo"/> sposta alla porta o sui tetti.
    /// Niente guardie e niente agente: la scena non ha NavMesh.
    /// </summary>
    public static class MissioneEpilogo
    {
        const string NomeRadice = "Missione: L'epilogo";
        const string CartellaDialoghi = "Assets/OmbreDiBologna/Dati/Dialoghi";
        const float RaggioParla = 3f;
        const float RaggioNerina = 3f;
        const float AltezzaCavallo = 1.4f;
        const float LatoPalo = 0.12f;
        const float AltezzaPalo = 3.2f;
        const float LarghezzaStendardo = 0.9f;
        const float AltezzaStendardo = 1.4f;
        const int SemeCompagnia = 1512;

        public static string Costruisci(Transform radice, PostiMissioneEpilogo posti, Missione missione, ControlloreLucio lucio,
            HudLucio hud, NotorietaLucio notorieta, ConfigMissioni config, ConfigAttrezzi attrezzi, ConfigConto configConto,
            ConfigEpilogo configEpilogo, ConfigFolla configFolla, ConfigAtmosfera atmosfera, MaterialiCitta materiali,
            int livelloFolla, ArchivioMeshUnite archivio, out Transform radiceMissione)
        {
            if (posti == null) throw new ArgumentNullException(nameof(posti));
            if (missione == null) throw new ArgumentNullException(nameof(missione));
            if (configEpilogo == null) throw new ArgumentNullException(nameof(configEpilogo));
            var errori = PianoMissioneEpilogo.Verifica(missione, posti);
            if (errori.Count > 0) throw new InvalidOperationException("Epilogo: " + string.Join(" ", errori));

            var materialiFigure = new FigureMissione.Materiali();
            var materialiPopolani = new CostruttorePopolano.Materiali();
            radiceMissione = Gruppo(NomeRadice, radice);

            var gestore = radiceMissione.gameObject.AddComponent<GestoreMissione>();
            gestore.Imposta(missione, config, lucio, notorieta, null, hud);
            gestore.UsaConfigAttrezzi(attrezzi);
            CostruttoreMissioni.PreparaConto(gestore);
            var regista = CreaRegista(radiceMissione, lucio, hud);
            gestore.ImpostaRegista(regista);

            CreaNerina(radiceMissione, posti, missione, materialiFigure, livelloFolla, gestore, regista);
            var compagnia = CreaCompagnia(radiceMissione, posti, configFolla, materialiPopolani, livelloFolla, archivio);
            var cavalli = CreaFratelli(radiceMissione, posti, materialiFigure, livelloFolla);
            CreaStendardi(radiceMissione, posti, materialiFigure, materiali, livelloFolla);
            if (missione.OraDelGiorno >= configEpilogo.OraSera)
                CreaLanterne(radiceMissione, posti, atmosfera, materiali);
            var destino = CreaDestino(radiceMissione, posti, missione, configEpilogo);
            var conto = radiceMissione.gameObject.AddComponent<CompagniaEpilogo>();
            conto.Imposta(compagnia != null ? compagnia.gameObject : null, cavalli, configConto, attrezzi);
            ControllaNessunAgente(radiceMissione);

            return $"epilogo: Nerina ({posti.Nerina.x:0.#}, {posti.Nerina.z:0.#}), Compagnia {posti.Compagnia.Length} figure, " +
                   $"fratelli alla {posti.NomePorta} ({posti.Fratelli.x:0.#}, {posti.Fratelli.z:0.#}), " +
                   $"destino alla porta ({posti.DestinoAllaPorta.x:0.#}, {posti.DestinoAllaPorta.z:0.#}) o sui tetti " +
                   $"({posti.DestinoSuiTetti.x:0.#}, {posti.DestinoSuiTetti.z:0.#}, {posti.DestinoSuiTetti.y:0.#} m), " +
                   $"{cavalli.Length} cavalli, lanterne {(missione.OraDelGiorno >= configEpilogo.OraSera ? "accese" : "spente")}";
        }

        /// <summary>
        /// La scena non ha NavMesh: nessuna figura che si accende qui deve portare un <c>NavMeshAgent</c>, se no all'accensione
        /// l'agente nativo non nasce e il log si riempie di "Failed to create agent" (le 36 figure della Compagnia). Il
        /// controllo guarda anche gli oggetti spenti, che <see cref="CompagniaEpilogo"/> accende in partita.
        /// </summary>
        static void ControllaNessunAgente(Transform radiceMissione)
        {
            var agenti = radiceMissione.GetComponentsInChildren<NavMeshAgent>(true)
                .Where(agente => agente != null)
                .Select(agente => new AgenteDaControllare(agente.name, agente.transform.position, agente.height))
                .ToArray();
            var rimasti = ControlloNavMesh.AgentiSenzaNavMesh(agenti);
            if (rimasti.Count > 0)
                throw new InvalidOperationException("Epilogo senza NavMesh, ma restano degli agenti:\n" +
                                                    string.Join("\n", rimasti));
        }

        static void CreaNerina(Transform genitore, PostiMissioneEpilogo posti, Missione missione,
            FigureMissione.Materiali materiali, int livello, GestoreMissione gestore, RegistaDialoghi regista)
        {
            var go = new GameObject("Nerina alle vasche");
            go.transform.SetParent(genitore, false);
            go.transform.position = posti.Nerina;
            var verso = posti.Vasche - posti.Nerina;
            verso.y = 0f;
            go.transform.rotation = verso.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(verso.normalized, Vector3.up) : Quaternion.identity;
            FigureMissione.Nerina(go.transform, materiali);
            go.AddComponent<LuogoMissione>().Imposta(MissioniDelGioco.Nerina, RaggioNerina);
            // Il dialogo è quello dell'obiettivo attivo: l'epilogo lo sceglie dal giudizio del conto.
            go.AddComponent<ParlaCon>().Imposta(MissioniDelGioco.Nerina, RegoleEpilogo.DialogoAlto, RaggioParla, gestore, regista,
                dalObiettivo: true);
            LivelliFisici.ImpostaRicorsivo(go, livello);
        }

        /// <summary>
        /// La Compagnia del Portico in una mesh sola: figure ferme, che restano Popolano per la regola della folla ma senza
        /// NavMeshAgent, perché l'epilogo non ha NavMesh.
        /// </summary>
        static Transform CreaCompagnia(Transform genitore, PostiMissioneEpilogo posti, ConfigFolla configFolla,
            CostruttorePopolano.Materiali materiali, int livello, ArchivioMeshUnite archivio)
        {
            if (posti.Compagnia.Length == 0) return null;
            var gruppo = Gruppo("Compagnia del Portico", genitore);
            var caso = new System.Random(SemeCompagnia);
            foreach (var piedi in posti.Compagnia)
                MissioniRitorno.Spettatore(gruppo, piedi, MissioniRitorno.Imbardata(posti.Vasche - piedi),
                    MissioniRitorno.Aspetto(caso), configFolla, materiali, livello);
            UnioneIsolato.Unisci(gruppo, "EpilogoCompagnia", archivio);
            LivelliFisici.ImpostaRicorsivo(gruppo.gameObject, livello);
            // Spenta: la accende CompagniaEpilogo se il conto è alto.
            gruppo.gameObject.SetActive(false);
            return gruppo;
        }

        /// <summary>I fratelli alla porta e due cavalli semplici; il secondo lo spegne il conto basso.</summary>
        static GameObject[] CreaFratelli(Transform genitore, PostiMissioneEpilogo posti, FigureMissione.Materiali materiali, int livello)
        {
            var gruppo = Gruppo("I fratelli alla porta", genitore);
            var avanti = posti.DestinoAllaPorta - posti.Fratelli;
            avanti.y = 0f;
            var direzione = avanti.sqrMagnitude > 1e-4f ? avanti.normalized : Vector3.forward;
            var destra = Vector3.Cross(Vector3.up, direzione);
            for (var i = 0; i < 2; i++)
            {
                var go = new GameObject(i == 0 ? "Annibale Bentivoglio" : "Ermes Bentivoglio");
                go.transform.SetParent(gruppo, false);
                go.transform.SetPositionAndRotation(posti.Fratelli + destra * ((i == 0 ? -1f : 1f) * 0.6f),
                    Quaternion.LookRotation(direzione, Vector3.up));
                FigureMissione.Gentiluomo(go.transform, materiali);
                LivelliFisici.ImpostaRicorsivo(go, livello);
            }
            var cavalli = new GameObject[posti.Cavalli.Length];
            for (var i = 0; i < cavalli.Length; i++)
            {
                cavalli[i] = Cavallo(gruppo, $"Cavallo {i}", posti.Cavalli[i], direzione, materiali);
                cavalli[i].SetActive(false);
                LivelliFisici.ImpostaRicorsivo(cavalli[i], livello);
            }
            return cavalli;
        }

        static GameObject Cavallo(Transform genitore, string nome, Vector3 piedi, Vector3 avanti, FigureMissione.Materiali materiali)
        {
            var cavallo = new GameObject(nome);
            cavallo.transform.SetParent(genitore, false);
            cavallo.transform.SetPositionAndRotation(piedi, Quaternion.LookRotation(avanti, Vector3.up));
            Pezzo(PrimitiveType.Cube, "Corpo", cavallo.transform, materiali.Legno, new Vector3(0.55f, 0.65f, 1.5f),
                Vector3.up * (AltezzaCavallo * 0.8f));
            Pezzo(PrimitiveType.Cube, "Collo", cavallo.transform, materiali.Legno, new Vector3(0.3f, 0.6f, 0.35f),
                new Vector3(0f, AltezzaCavallo * 1.3f, 0.62f));
            Pezzo(PrimitiveType.Cube, "Testa", cavallo.transform, materiali.Legno, new Vector3(0.28f, 0.32f, 0.55f),
                new Vector3(0f, AltezzaCavallo * 1.55f, 0.9f));
            for (var i = 0; i < 4; i++)
                Pezzo(PrimitiveType.Cube, $"Gamba {i}", cavallo.transform, materiali.Legno, new Vector3(0.13f, 0.9f, 0.13f),
                    new Vector3(i % 2 == 0 ? -0.2f : 0.2f, 0.45f, i < 2 ? 0.5f : -0.5f));
            return cavallo;
        }

        /// <summary>Le insegne del duca di Urbino alla partenza: due stendardi, non collider.</summary>
        static void CreaStendardi(Transform genitore, PostiMissioneEpilogo posti, FigureMissione.Materiali figure, MaterialiCitta materiali,
            int livello)
        {
            var gruppo = Gruppo("Insegne del duca di Urbino", genitore);
            for (var i = 0; i < 2; i++)
            {
                var lato = i == 0 ? -1f : 1f;
                var piede = posti.PartenzaLucio + new Vector3(lato * 1.4f, 0f, lato * 0.4f);
                Pezzo(PrimitiveType.Cube, $"Asta {i}", gruppo, materiali.Legno,
                    new Vector3(LatoPalo, AltezzaPalo, LatoPalo), piede + Vector3.up * (AltezzaPalo * 0.5f));
                Pezzo(PrimitiveType.Cube, $"Stendardo {i}", gruppo, i == 0 ? figure.Robbia : figure.Carta,
                    new Vector3(LarghezzaStendardo, AltezzaStendardo, 0.03f),
                    piede + Vector3.up * (AltezzaPalo - AltezzaStendardo * 0.5f) + Vector3.forward * 0.05f);
            }
            LivelliFisici.ImpostaRicorsivo(gruppo.gameObject, livello);
        }

        static void CreaLanterne(Transform genitore, PostiMissioneEpilogo posti, ConfigAtmosfera atmosfera, MaterialiCitta materiali)
        {
            var gruppo = Gruppo("Lanterne della sera", genitore);
            var fiamma = MaterialiPalestra.Emissivo("Atmosfera_Fiamma", atmosfera.ColoreFiamma, atmosfera.EmissioneFiamma);
            LanternaSuPalo(gruppo, "Lanterna dei fratelli", posti.Lanterna, atmosfera, materiali.Legno, fiamma);
            var riva = posti.Nerina + (posti.Vasche - posti.Nerina).normalized * 1.4f;
            LanternaSuPalo(gruppo, "Lanterna delle vasche", riva, atmosfera, materiali.Legno, fiamma);
        }

        static void LanternaSuPalo(Transform genitore, string nome, Vector3 piede, ConfigAtmosfera atmosfera,
            Material legno, Material fiamma)
        {
            Pezzo(PrimitiveType.Cube, nome + " (palo)", genitore, legno,
                new Vector3(LatoPalo, atmosfera.AltezzaLanterna, LatoPalo), piede + Vector3.up * (atmosfera.AltezzaLanterna * 0.5f));
            CostruttoreAtmosfera.Lanterna(nome, genitore, piede + Vector3.up * atmosfera.AltezzaLanterna, atmosfera, legno, fiamma);
        }

        static LuogoMissione CreaDestino(Transform genitore, PostiMissioneEpilogo posti, Missione missione,
            ConfigEpilogo configEpilogo)
        {
            var go = new GameObject("Destino dell'epilogo");
            go.transform.SetParent(genitore, false);
            go.transform.position = posti.DestinoSuiTetti;
            var raggio = Raggio(missione, MissioniDelGioco.Destino, configEpilogo.RaggioDestino);
            var luogo = go.AddComponent<LuogoMissione>();
            luogo.Imposta(MissioniDelGioco.Destino, raggio);
            go.AddComponent<DestinoEpilogo>().Imposta(luogo, posti.DestinoAllaPorta, posti.DestinoSuiTetti);
            return luogo;
        }

        static RegistaDialoghi CreaRegista(Transform genitore, ControlloreLucio lucio, HudLucio hud)
        {
            var regista = Gruppo("Dialoghi", genitore).gameObject.AddComponent<RegistaDialoghi>();
            regista.Imposta(Dialoghi(), hud, lucio, lucio != null ? lucio.GetComponent<ComandiGiocatore>() : null);
            return regista;
        }

        static TextAsset[] Dialoghi() =>
            AssetDatabase.FindAssets("t:TextAsset", new[] { CartellaDialoghi })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(percorso => percorso.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                .OrderBy(percorso => percorso, StringComparer.Ordinal)
                .Select(percorso => AssetDatabase.LoadAssetAtPath<TextAsset>(percorso))
                .Where(dialogo => dialogo != null)
                .ToArray();

        static float Raggio(Missione missione, string id, float predefinito)
        {
            foreach (var obiettivo in missione.Obiettivi)
                if (obiettivo != null && obiettivo.IdBersaglio == id && obiettivo.UsaRaggio && obiettivo.Raggio > 0f)
                    return obiettivo.Raggio;
            return predefinito;
        }

        static Transform Pezzo(PrimitiveType tipo, string nome, Transform genitore, Material materiale, Vector3 dimensioni,
            Vector3 posizione)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nome;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            go.transform.SetParent(genitore, false);
            go.transform.localScale = dimensioni;
            go.transform.localPosition = posizione;
            return go.transform;
        }
    }
}
