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
    /// Mette in scena la missione 4: Michelangelo e la statua abbozzata dietro San Petronio, Nerina alle Due Torri,
    /// le guardie della rocchetta e della scala interna, mastro Gherardo in cima con le lanterne dei segnali e le
    /// lanterne di ronda spegnibili. La torre vera ha già i suoi appigli; i tetti vicini vengono dal piano.
    /// </summary>
    public static class MissioneAsinelli
    {
        const string CartellaNavMesh = AssetGenerati.Radice + "/NavMesh";
        const string PercorsoNavMesh = CartellaNavMesh + "/Bologna1506_Asinelli.asset";
        const string CartellaDialoghi = "Assets/OmbreDiBologna/Dati/Dialoghi";
        const string NomeRadice = "Missione: Il lume dell'Asinelli";
        const int SemeGuardie = 4306;
        const int NumeroGuardieRocchetta = 3;
        const int NumeroGuardieScala = 4;
        const float LatoAreaBase = 44f;
        const float LatoAreaCortile = 24f;
        const float LatoAreaRocchetta = 18f;
        const float LatoAreaCima = 12f;
        const float LatoAreaPianerottolo = 5f;
        const float SpessoreAreaNavMesh = 1f;
        const float RaggioAgente = 0.3f;
        const float AltezzaAgente = 1.7f;
        const float SostaGuardia = 2f;
        const float RaggioParlaNerina = 3f;
        const float AltezzaStatua = 2.2f;
        const float LatoBottega = 2.6f;

        public static string Costruisci(Transform radice, PostiMissioneAsinelli posti, Missione missione, ControlloreLucio lucio,
            HudLucio hud, NotorietaLucio notorieta, ConfigMissioni config, ConfigNotorieta configNotorieta, ConfigAttrezzi attrezzi,
            ConfigGuardie guardie, ConfigCombattimento combattimento, ConfigAtmosfera atmosfera, ConfigLanterne lanterne,
            MaterialiCitta materiali, int livelloGuardie, int livelloFolla, LayerMask ostacoli, out Transform radiceMissione)
        {
            if (posti == null) throw new ArgumentNullException(nameof(posti));
            if (missione == null) throw new ArgumentNullException(nameof(missione));
            if (atmosfera == null) throw new ArgumentNullException(nameof(atmosfera));
            if (lanterne == null) throw new ArgumentNullException(nameof(lanterne));
            var errori = missione.Valida();
            if (errori.Count > 0) throw new InvalidOperationException("Missione 4: " + string.Join(" ", errori));

            var materialiFigure = new FigureMissione.Materiali();
            radiceMissione = Gruppo(NomeRadice, radice);

            var caccia = new GameObject("Caccia comune");
            caccia.transform.SetParent(radiceMissione, false);
            caccia.AddComponent<GestoreCaccia>().Imposta(configNotorieta, notorieta);
            var gestoreCombattimento = new GameObject("Combattimento della missione");
            gestoreCombattimento.transform.SetParent(radiceMissione, false);
            gestoreCombattimento.AddComponent<GestoreCombattimento>().Imposta(combattimento);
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

            CreaCortile(radiceMissione, posti, materiali, materialiFigure, livelloFolla);
            CreaNerina(radiceMissione, posti, missione, materialiFigure, livelloFolla, gestore, regista);
            CreaLuoghiTorre(radiceMissione, posti, missione);
            CreaScala(radiceMissione, posti, materiali);
            CreaGherardo(radiceMissione, posti, guardie, combattimento, attrezzi, lucio, ostacoli, livelloGuardie);
            var ordine = CreaGuardie(radiceMissione, posti, materiali, guardie, combattimento, attrezzi, lucio, ostacoli,
                livelloGuardie);
            var lanterneAccese = CreaLanterne(radiceMissione, posti, atmosfera, lanterne, materiali);
            CreaSuggerimenti(radiceMissione, posti, gestore, lucio, hud, lanterne);
            var vertici = CreaNavMesh(radiceMissione, posti);

            return $"missione 4: cortile ({posti.PartenzaLucio.x:0.#}, {posti.PartenzaLucio.z:0.#}), Nerina " +
                   $"({posti.Nerina.x:0.#}, {posti.Nerina.z:0.#}), cima {posti.CimaGherardo.y:0.#} m, " +
                   $"{ordine} guardie, {lanterneAccese} lanterne di ronda, Gherardo in cima, NavMesh {vertici} vertici";
        }

        /// <summary>Michelangelo al lavoro con la statua del papa appena abbozzata: si vede e si ascolta, non si tocca.</summary>
        static void CreaCortile(Transform genitore, PostiMissioneAsinelli posti, MaterialiCitta materiali,
            FigureMissione.Materiali figure, int livello)
        {
            var cortile = Gruppo("Cortile dietro San Petronio", genitore);
            var go = new GameObject("Michelangelo");
            go.transform.SetParent(cortile, false);
            go.transform.position = posti.Michelangelo;
            var verso = posti.PartenzaLucio - posti.Michelangelo;
            verso.y = 0f;
            go.transform.rotation = verso.sqrMagnitude > 1e-4f
                ? Quaternion.LookRotation(verso.normalized, Vector3.up)
                : Quaternion.identity;
            FigureMissione.Gentiluomo(go.transform, figure);
            go.AddComponent<LuogoMissione>().Imposta(MissioniDelGioco.Michelangelo, Raggio(MissioniDelGioco.Michelangelo));
            Luogo(cortile, "Cortile di San Petronio", posti.PartenzaLucio, MissioniDelGioco.CortileSanPetronio,
                Raggio(MissioniDelGioco.CortileSanPetronio));

            var bottega = Gruppo("Bottega della statua", cortile);
            var cera = MaterialiPalestra.TintaUnita("Missione_Cera", new Color(0.78f, 0.68f, 0.5f));
            var statua = bottega.transform;
            statua.position = posti.Michelangelo + go.transform.right * (LatoBottega * 0.5f);
            Scatola(statua, "Banco della bottega", Vector3.up * 0.45f, new Vector3(2.4f, 0.9f, 1.4f), materiali.Legno);
            Scatola(statua, "Piedistallo della statua", Vector3.up * 1.1f, new Vector3(1.1f, 0.6f, 1.1f), materiali.Pietra);
            Scatola(statua, "Statua del papa abbozzata", Vector3.up * (1.4f + AltezzaStatua * 0.5f),
                new Vector3(0.8f, AltezzaStatua, 0.65f), cera);
            Scatola(statua, "Testa della statua", Vector3.up * (1.5f + AltezzaStatua + 0.22f),
                new Vector3(0.4f, 0.42f, 0.4f), cera);
            LivelliFisici.ImpostaRicorsivo(cortile.gameObject, livello);
        }

        static void CreaNerina(Transform genitore, PostiMissioneAsinelli posti, Missione missione,
            FigureMissione.Materiali materiali, int livello, GestoreMissione gestore, RegistaDialoghi regista)
        {
            var go = new GameObject("Nerina alle Due Torri");
            go.transform.SetParent(genitore, false);
            go.transform.position = posti.Nerina;
            var verso = posti.BaseAsinelli - posti.Nerina;
            verso.y = 0f;
            go.transform.rotation = verso.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(verso.normalized, Vector3.up) : Quaternion.identity;
            FigureMissione.Nerina(go.transform, materiali);
            go.AddComponent<LuogoMissione>().Imposta(MissioniDelGioco.Nerina, Raggio(MissioniDelGioco.Nerina));
            var lezione = go.AddComponent<ParlaCon>();
            lezione.Imposta(MissioniDelGioco.Nerina, MissioniDelGioco.DialogoAttrezzi, RaggioParlaNerina, gestore, regista);
            var chiusa = go.AddComponent<ParlaCon>();
            chiusa.Imposta(MissioniDelGioco.Nerina, MissioniDelGioco.DialogoAsinelli, RaggioParlaNerina, gestore, regista);
            LivelliFisici.ImpostaRicorsivo(go, livello);
        }

        static void CreaLuoghiTorre(Transform genitore, PostiMissioneAsinelli posti, Missione missione)
        {
            Luogo(genitore, "Base dell'Asinelli", posti.BaseAsinelli, MissioniDelGioco.BaseAsinelli, 6f);
            Luogo(genitore, "Rocchetta dell'Asinelli", posti.Rocchetta, MissioniDelGioco.RocchettaAsinelli, 8f);
            Luogo(genitore, "Cima dell'Asinelli", posti.CimaGherardo, MissioniDelGioco.CimaAsinelli,
                Raggio(missione, MissioniDelGioco.CimaAsinelli));
            Luogo(genitore, "Punto di fuga delle Due Torri", posti.PuntoDiFuga, MissioniDelGioco.PuntoDiFugaAsinelli,
                Raggio(missione, MissioniDelGioco.PuntoDiFugaAsinelli));
            var meta = posti.ScalaInterna.Length > 1 ? posti.ScalaInterna[posti.ScalaInterna.Length / 2] : posti.BaseAsinelli;
            Luogo(genitore, "Scala interna dell'Asinelli", meta, MissioniDelGioco.ScalaAsinelli, 4f);
        }

        /// <summary>
        /// La salita a tratti: la porta della rocchetta, tre pianerottoli fuori dal muro e la cima. Ogni tratto si apre
        /// con E solo dopo aver superato le guardie di quel tratto: non è una scala continua, ma una scala giocabile
        /// dentro la torre vera (che è un blocco pieno, senza vano scala).
        /// </summary>
        static void CreaScala(Transform genitore, PostiMissioneAsinelli posti, MaterialiCitta materiali)
        {
            var scala = Gruppo("Salita a tratti dell'Asinelli", genitore);
            var fuori = posti.PortaRocchetta - posti.BaseAsinelli;
            fuori.y = 0f;
            if (fuori.sqrMagnitude < 1e-4f) fuori = Vector3.forward;
            fuori.Normalize();
            var porta = Blocco("Porta della rocchetta", scala, posti.PortaRocchetta + Vector3.up * 1.2f,
                new Vector3(1.4f, 2.4f, 0.18f), materiali.Legno);
            porta.rotation = Quaternion.Euler(0f, Mathf.Atan2(fuori.x, fuori.z) * Mathf.Rad2Deg, 0f);
            for (var i = 0; i < posti.Pianerottoli.Length; i++)
            {
                var punto = posti.Pianerottoli[i];
                Blocco($"Pianerottolo {i + 1}", scala, punto + Vector3.down * 0.3f,
                    new Vector3(4.2f, 0.6f, 4.2f), materiali.Pietra);
                Blocco($"Parapetto esterno {i + 1}", scala, punto + Vector3.down * 0.3f + fuori * 2f + Vector3.up * 0.7f,
                    new Vector3(4.2f, 0.5f, 0.18f), materiali.Pietra);
            }
            CreaInterazioneScala(scala, posti.PortaRocchetta, posti.Pianerottoli[0],
                new[] { "Guardia della rocchetta 0", "Guardia della rocchetta 1", "Guardia della rocchetta 2" });
            CreaInterazioneScala(scala, posti.Pianerottoli[0], posti.Pianerottoli[1],
                new[] { "Guardia della scala 0", "Guardia della scala 1" });
            CreaInterazioneScala(scala, posti.Pianerottoli[1], posti.Pianerottoli[2],
                new[] { "Guardia della scala 2", "Guardia della scala 3" });
            CreaInterazioneScala(scala, posti.Pianerottoli[2], posti.CimaGherardo, null);
        }

        static void CreaInterazioneScala(Transform genitore, Vector3 punto, Vector3 destinazione, string[] guardie)
        {
            var go = new GameObject("Salita all'Asinelli");
            go.transform.SetParent(genitore, false);
            go.transform.position = punto;
            go.AddComponent<InterazioneScala>().Imposta(destinazione,
                Mathf.Atan2(destinazione.x - punto.x, destinazione.z - punto.z) * Mathf.Rad2Deg, guardie);
        }

        /// <summary>
        /// Gherardo è una guardia sulla cima, con la faccia verso fuori le mura: si può eliminare con l'attacco silenzioso
        /// o con un coltello, e la missione lo vede cadere tramite <see cref="BersaglioGuardia"/>.
        /// </summary>
        static void CreaGherardo(Transform genitore, PostiMissioneAsinelli posti, ConfigGuardie guardie,
            ConfigCombattimento combattimento, ConfigAttrezzi attrezzi, ControlloreLucio lucio, LayerMask ostacoli, int livello)
        {
            var materiali = new CostruttoreGuardia.Materiali(guardie);
            var fuori = new Vector3(posti.CimaGherardo.x - posti.BaseAsinelli.x, 0f, posti.CimaGherardo.z - posti.BaseAsinelli.z);
            if (fuori.sqrMagnitude < 1e-4f) fuori = Vector3.forward;
            var tappe = new[]
            {
                new TappaRonda
                {
                    Posizione = posti.CimaGherardo, Sosta = 0f, Orienta = true,
                    Imbardata = Mathf.Atan2(fuori.x, fuori.z) * Mathf.Rad2Deg,
                },
            };
            var guardia = CostruttoreGuardia.Crea("Mastro Gherardo", genitore, tappe, guardie, combattimento, materiali, lucio,
                ostacoli, livello, SemeGuardie + 50, attrezzi);
            var bersaglio = guardia.gameObject.AddComponent<BersaglioGuardia>();
            bersaglio.Imposta(MissioniDelGioco.Gherardo, guardia);
        }

        static int CreaGuardie(Transform genitore, PostiMissioneAsinelli posti, MaterialiCitta materiali, ConfigGuardie guardie,
            ConfigCombattimento combattimento, ConfigAttrezzi attrezzi, ControlloreLucio lucio, LayerMask ostacoli, int livello)
        {
            var materialiGuardia = new CostruttoreGuardia.Materiali(guardie);
            var gruppo = Gruppo("Guardie delle Due Torri", genitore);
            var base_ = posti.BaseAsinelli;
            var lato = posti.Lato;
            for (var i = 0; i < NumeroGuardieRocchetta; i++)
            {
                var angolo = i * 120f;
                var direzione = Quaternion.Euler(0f, angolo, 0f) * Vector3.forward;
                var centro = base_ + direzione * (lato * 0.5f + 2.2f);
                var traverso = new Vector3(direzione.z, 0f, -direzione.x) * 2.2f;
                CreaGuardia($"Guardia della rocchetta {i}", gruppo, centro - traverso, centro + traverso, guardie, combattimento,
                    materialiGuardia, lucio, ostacoli, livello, SemeGuardie + i, attrezzi);
            }
            for (var i = 0; i < NumeroGuardieScala; i++)
            {
                var punto = posti.Pianerottoli[Mathf.Clamp(i / 2, 0, posti.Pianerottoli.Length - 1)];
                var avanti = new Vector3(punto.x - base_.x, 0f, punto.z - base_.z);
                if (avanti.sqrMagnitude < 1e-4f) avanti = Vector3.forward;
                avanti.Normalize();
                var traverso = new Vector3(avanti.z, 0f, -avanti.x) * 1.1f;
                CreaGuardia($"Guardia della scala {i}", gruppo, punto - traverso, punto + traverso, guardie, combattimento,
                    materialiGuardia, lucio, ostacoli, livello, SemeGuardie + 10 + i, attrezzi);
            }
            var cima = posti.CimaGherardo;
            CreaGuardia("Guardia della cima", gruppo, cima + new Vector3(2.2f, 0f, 0f), cima + new Vector3(-1.2f, 0f, 1.2f),
                guardie, combattimento, materialiGuardia, lucio, ostacoli, livello, SemeGuardie + 30, attrezzi);
            return NumeroGuardieRocchetta + NumeroGuardieScala + 1;
        }

        static void CreaGuardia(string nome, Transform genitore, Vector3 a, Vector3 b, ConfigGuardie config,
            ConfigCombattimento combattimento, CostruttoreGuardia.Materiali materiali, ControlloreLucio lucio, LayerMask ostacoli,
            int livello, int seme, ConfigAttrezzi attrezzi)
        {
            var tappe = new[]
            {
                new TappaRonda { Posizione = a, Sosta = SostaGuardia, Orienta = true, Imbardata = Imbardata(a, b) },
                new TappaRonda { Posizione = b, Sosta = SostaGuardia, Orienta = true, Imbardata = Imbardata(b, a) },
            };
            CostruttoreGuardia.Crea(nome, genitore, tappe, config, combattimento, materiali, lucio, ostacoli, livello, seme, attrezzi);
        }

        static int CreaLanterne(Transform genitore, PostiMissioneAsinelli posti, ConfigAtmosfera atmosfera,
            ConfigLanterne lanterne, MaterialiCitta materiali)
        {
            var gruppo = Gruppo("Lanterne della missione", genitore);
            var fiamma = MaterialiPalestra.Emissivo("Atmosfera_Fiamma", atmosfera.ColoreFiamma, atmosfera.EmissioneFiamma);
            var accese = 0;
            foreach (var punto in posti.Pianerottoli)
            {
                LanternaDiRonda(gruppo, $"Lanterna di ronda della scala {accese}", punto + Vector3.up * 1.8f, atmosfera,
                    lanterne, materiali.Legno, fiamma);
                accese++;
            }
            CostruttoreAtmosfera.Lanterna("Lanterna della rocchetta", gruppo,
                posti.PortaRocchetta + Vector3.up * 2.4f, atmosfera, materiali.Legno, fiamma);
            CostruttoreAtmosfera.Lanterna("Lanterna di Nerina", gruppo,
                posti.Nerina + new Vector3(1.3f, 0f, 1.1f), atmosfera, materiali.Legno, fiamma);
            CostruttoreAtmosfera.Lanterna("Lanterna davanti a Nerina", gruppo,
                posti.Nerina + new Vector3(-1.1f, 0f, -1f), atmosfera, materiali.Legno, fiamma);
            CostruttoreAtmosfera.Lanterna("Braciere della bottega", gruppo,
                posti.Michelangelo + new Vector3(-1.4f, 0f, 1.2f), atmosfera, materiali.Legno, fiamma);
            accese += 2;
            var tetto = posti.TettiVicini.Length > 0 ? posti.TettiVicini[0] : posti.Rocchetta;
            LanternaDiRonda(gruppo, "Lanterna di ronda dei tetti", tetto + Vector3.up * 1.2f, atmosfera, lanterne,
                materiali.Legno, fiamma);
            accese++;
            // I segnali di Gherardo: grosse lanterne verso l'esterno, non spegnibili con la ronda.
            var fuori = new Vector3(posti.CimaGherardo.x - posti.BaseAsinelli.x, 0f, posti.CimaGherardo.z - posti.BaseAsinelli.z);
            if (fuori.sqrMagnitude < 1e-4f) fuori = Vector3.forward;
            fuori.Normalize();
            for (var i = 0; i < 2; i++)
            {
                var posizione = posti.CimaGherardo + fuori * (1.2f + i * 0.8f) + Vector3.up * 0.2f;
                var go = CostruttoreAtmosfera.Lanterna($"Lanterna del segnale {i}", gruppo, posizione, atmosfera, materiali.Legno,
                    fiamma);
                var luce = go.GetComponentInChildren<Light>(true);
                if (luce != null)
                {
                    luce.range = 28f;
                    luce.intensity = 5f;
                }
            }
            return accese;
        }

        static void LanternaDiRonda(Transform genitore, string nome, Vector3 posizione, ConfigAtmosfera atmosfera,
            ConfigLanterne config, Material legno, Material fiamma)
        {
            var go = CostruttoreAtmosfera.Lanterna(nome, genitore, posizione, atmosfera, legno, fiamma);
            var notturna = go.GetComponent<LuceNotturna>();
            var lanterna = go.AddComponent<LanternaRonda>();
            lanterna.Imposta(config, notturna);
            go.AddComponent<SpegniLanterna>().Imposta(lanterna, config);
        }

        static void CreaSuggerimenti(Transform genitore, PostiMissioneAsinelli posti, GestoreMissione gestore,
            ControlloreLucio lucio, HudLucio hud, ConfigLanterne lanterne)
        {
            if (lucio == null || hud == null) return;
            var go = Gruppo("Suggerimenti dei tasti", genitore);
            var suggerimenti = go.gameObject.AddComponent<SuggerimentiLucio>();
            suggerimenti.Imposta(hud, lucio.GetComponent<AttrezziLucio>(), gestore, lanterne, posti.BaseAsinelli);
        }

        static int CreaNavMesh(Transform genitore, PostiMissioneAsinelli posti)
        {
            var gruppo = Gruppo("NavMesh della missione", genitore);
            Area(gruppo, "Area della base", posti.BaseAsinelli, LatoAreaBase);
            Area(gruppo, "Area del cortile", posti.PartenzaLucio, LatoAreaCortile);
            Area(gruppo, "Area della rocchetta", posti.Rocchetta, LatoAreaRocchetta);
            Area(gruppo, "Area della cima", posti.CimaGherardo, LatoAreaCima);
            for (var i = 0; i < posti.Pianerottoli.Length; i++)
                Area(gruppo, $"Area del pianerottolo {i}", posti.Pianerottoli[i], LatoAreaPianerottolo);
            var superficie = gruppo.gameObject.AddComponent<NavMeshSurface>();
            superficie.collectObjects = CollectObjects.Children;
            superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            superficie.layerMask = Physics.DefaultRaycastLayers;
            superficie.BuildNavMesh();
            var dati = superficie.navMeshData ??
                       throw new InvalidOperationException("NavMesh della missione 4 non costruita: l'area è vuota.");
            AssetGenerati.AssicuraCartella(CartellaNavMesh);
            AssetDatabase.DeleteAsset(PercorsoNavMesh);
            AssetDatabase.CreateAsset(dati, PercorsoNavMesh);
            superficie.navMeshData = dati;
            return NavMesh.CalculateTriangulation().vertices.Length;
        }

        /// <summary>Un'area invisibile a una certa quota: la NavMesh della missione sta dove stanno le guardie.</summary>
        static void Area(Transform genitore, string nome, Vector3 centro, float lato)
        {
            var area = Gruppo(nome, genitore);
            area.position = centro + Vector3.down * (SpessoreAreaNavMesh * 0.5f);
            area.gameObject.AddComponent<BoxCollider>().size = new Vector3(lato, SpessoreAreaNavMesh, lato);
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

        static float Raggio(string id) => id switch
        {
            MissioniDelGioco.CortileSanPetronio => 5f,
            MissioniDelGioco.Michelangelo => 6f,
            MissioniDelGioco.Nerina => 4f,
            _ => 3f,
        };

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

        static Transform Scatola(Transform genitore, string nome, Vector3 posizione, Vector3 dimensioni, Material materiale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            go.transform.SetParent(genitore, false);
            go.transform.localPosition = posizione;
            go.transform.localScale = dimensioni;
            return go.transform;
        }

        static float Imbardata(Vector3 da, Vector3 a) => Mathf.Atan2(a.x - da.x, a.z - da.z) * Mathf.Rad2Deg;
    }
}
