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
    /// Mette in scena la missione 3 lungo Strada Maggiore: il papa con il corteo che entra da Porta Maggiore, messer
    /// Sassoferri che lo accoglie alla porta e poi cammina davanti a tutti, la folla dei popolani ai lati della strada con le
    /// ombre dei portici dove nascondersi, cinque guardie del papa e Nerina in fondo al vicolo della fuga.
    /// </summary>
    public static class MissioneIngresso
    {
        const string CartellaNavMesh = AssetGenerati.Radice + "/NavMesh";
        const string PercorsoNavMesh = CartellaNavMesh + "/Bologna1506_Ingresso.asset";
        const string CartellaDialoghi = "Assets/OmbreDiBologna/Dati/Dialoghi";
        const string NomeRadice = "Missione: L'ingresso del papa";
        const int SemeGuardie = 1106;
        const int NumeroCorteo = 8;
        const int NumeroGuardie = 5;
        const int MembriPerGruppo = 6;

        /// <summary>Sassoferri si ferma a casa sua, a metà strada: il corteo intanto è rimasto indietro.</summary>
        const float FrazioneSassoferri = 0.55f;
        const float PassoPapa = 0.9f;
        const float PassoDavanti = 1.2f;
        const float PassoDietro = 0.75f;
        const float ScostamentoCorteo = 1.4f;
        const float ScostamentoFolla = 5f;
        const float ScostamentoNascondigli = 4.2f;
        const float LarghezzaStrada = 16f;
        const float LunghezzaBoxNavMesh = 30f;
        const float PassoBoxNavMesh = 20f;
        const float SpessoreAreaNavMesh = 1f;
        const float RaggioAgente = 0.3f;
        const float AltezzaAgente = 1.7f;
        const float RaggioParlaNerina = 2.5f;
        const float SostaGuardia = 2f;
        const float SostaFolla = 3f;
        const float LatoNascondiglio = 1.6f;
        /// <summary>Un'ombra ogni dodici metri: pedinando il corteo si passa dall'una all'altra restando nascosti.</summary>
        const float PassoNascondigli = 12f;
        const float AltezzaNascondiglio = 2f;

        static readonly float[] GuardieSullaVia = { 0.12f, 0.28f, 0.45f, 0.62f, 0.78f };

        // La folla ferma: gruppetti di spettatori fuori dalla carreggiata del corteo (che passa a 1,4 m dall'asse).
        /// <summary>La prima fila sta 2,2 m fuori dalla carreggiata del corteo (che passa a 1,4 m dall'asse): la strada qui è stretta.</summary>
        const float ScostamentoPrimaFila = 3.6f;
        const float ScostamentoTraFile = 1.3f;
        /// <summary>
        /// Un gruppetto di tre ogni undici metri per lato: stretti in un metro e mezzo, così Lucio ci si può nascondere dentro
        /// (servono tre <see cref="Popolano"/> entro 2,5 m).
        /// </summary>
        const float PassoStazioneFolla = 11f;
        const int FigurePerStazione = 3;
        /// <summary>Davanti a Porta Maggiore un lato della via è la cinta con gli orti: lì la folla sta solo dal lato strada.</summary>
        const float TrattoSenzaPortico = 60f;
        const int PopolaniAllaPorta = 30;

        public static string Costruisci(Transform radice, PostiMissioneIngresso posti, Missione missione, ControlloreLucio lucio,
            HudLucio hud, NotorietaLucio notorieta, ConfigMissioni config, ConfigNotorieta configNotorieta, ConfigAttrezzi attrezzi,
            ConfigGuardie guardie, ConfigCombattimento combattimento, ConfigFolla folla, int livelloGuardie, int livelloFolla,
            LayerMask ostacoli, ArchivioMeshUnite archivio, out Transform radiceMissione)
        {
            if (posti == null) throw new ArgumentNullException(nameof(posti));
            if (missione == null) throw new ArgumentNullException(nameof(missione));
            if (folla == null) throw new ArgumentNullException(nameof(folla));
            var errori = missione.Valida();
            if (errori.Count > 0) throw new InvalidOperationException("Missione 3: " + string.Join(" ", errori));
            if (posti.PercorsoCorteo.Length < 3) throw new InvalidOperationException("Missione 3: il corteo non ha un percorso.");

            var materialiFigure = new FigureMissione.Materiali();
            var materialiPopolani = new CostruttorePopolano.Materiali();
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

            CreaLuoghi(radiceMissione, posti, missione);
            var papa = CreaPapa(radiceMissione, posti, config, materialiFigure, ostacoli);
            gestore.ImpostaPapa(papa.transform);
            var sassoferri = CreaSassoferri(radiceMissione, posti, config, materialiFigure, livelloFolla, ostacoli);
            CreaCorteo(radiceMissione, posti, missione, config, materialiPopolani, livelloFolla, ostacoli, gestore);
            var popolani = CreaFolla(radiceMissione, posti, folla, materialiPopolani, livelloFolla, archivio);
            CreaNascondigli(radiceMissione, posti);
            CreaNerina(radiceMissione, posti, missione, materialiFigure, livelloFolla, gestore, regista);
            var ordine = CreaGuardie(radiceMissione, posti, materialiFigure, guardie, combattimento, attrezzi, lucio, ostacoli,
                livelloGuardie);
            sassoferri.AspettaIlSegui(gestore, IndiceSegui(missione));
            var vertici = CreaNavMesh(radiceMissione, posti);

            return $"missione 3: folla ({posti.FollaAllaPorta.x:0.#}, {posti.FollaAllaPorta.z:0.#}), accoglienza " +
                   $"({posti.Accoglienza.x:0.#}, {posti.Accoglienza.z:0.#}), corteo {posti.PercorsoCorteo.Length} tappe, " +
                   $"vicolo ({posti.Vicolo.x:0.#}, {posti.Vicolo.z:0.#}), Nerina ({posti.Nerina.x:0.#}, {posti.Nerina.z:0.#}), " +
                   $"{popolani.Mobili} popolani mobili, folla ferma {popolani.Fermi} figure in {popolani.DrawCall} mesh " +
                   $"({popolani.Vertici} vertici), {ordine} guardie del papa, NavMesh {vertici} vertici";
        }

        static void CreaLuoghi(Transform genitore, PostiMissioneIngresso posti, Missione missione)
        {
            Luogo(genitore, "Folla di Porta Maggiore", posti.FollaAllaPorta, MissioniDelGioco.FollaAllaPorta,
                Raggio(missione, MissioniDelGioco.FollaAllaPorta));
            Luogo(genitore, "Vicolo della fuga", posti.Vicolo, MissioniDelGioco.VicoloDellaFuga,
                Raggio(missione, MissioniDelGioco.VicoloDellaFuga));
        }

        /// <summary>Il papa in mezzo al corteo: una mula bianca e il cavaliere, senza collider né armi. Cammina piano.</summary>
        static PersonaggioMissione CreaPapa(Transform genitore, PostiMissioneIngresso posti, ConfigMissioni config,
            FigureMissione.Materiali materiali, LayerMask ostacoli)
        {
            var go = new GameObject("Papa Giulio II");
            go.transform.SetParent(genitore, false);
            go.transform.position = posti.PercorsoCorteo[0];
            CavalloEPapa(go.transform, materiali);
            var personaggio = CreaPersonaggio(go, MissioniDelGioco.Papa, posti.PercorsoCorteo, config, ostacoli);
            personaggio.ImpostaPasso(PassoPapa);
            return personaggio;
        }

        /// <summary>Messer Raimondo aspetta alla porta e poi cammina davanti a tutti, fino a casa sua a metà strada.</summary>
        static PersonaggioMissione CreaSassoferri(Transform genitore, PostiMissioneIngresso posti, ConfigMissioni config,
            FigureMissione.Materiali materiali, int livello, LayerMask ostacoli)
        {
            var go = new GameObject("Messer Raimondo Sassoferri");
            go.transform.SetParent(genitore, false);
            var verso = posti.PercorsoCorteo[0] - posti.Accoglienza;
            verso.y = 0f;
            go.transform.SetPositionAndRotation(posti.Accoglienza,
                verso.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(verso.normalized, Vector3.up) : Quaternion.identity);
            FigureMissione.Gentiluomo(go.transform, materiali);
            var tappeTroncate = Troncato(DaPunto(posti.PercorsoSassoferri, posti.Accoglienza), FrazioneSassoferri);
            var tappe = Tappe(genitore, tappeTroncate, posti.Accoglienza);
            var personaggio = CreaPersonaggio(go, MissioniDelGioco.Sassoferri, null, config, ostacoli, tappe);
            LivelliFisici.ImpostaRicorsivo(go, livello);
            return personaggio;
        }

        /// <summary>Quattro figure avanti al papa e quattro dietro, che aspettano la fine dell'accoglienza come lui.</summary>
        static void CreaCorteo(Transform genitore, PostiMissioneIngresso posti, Missione missione, ConfigMissioni config,
            CostruttorePopolano.Materiali materiali, int livello, LayerMask ostacoli, GestoreMissione gestore)
        {
            var gruppo = Gruppo("Corteo del papa", genitore);
            var caso = new System.Random(SemeGuardie);
            var indiceSegui = IndiceSegui(missione);
            for (var i = 0; i < NumeroCorteo; i++)
            {
                var davanti = i < NumeroCorteo / 2;
                var lato = davanti ? 1f : -1f;
                var percorso = Spostato(posti.PercorsoCorteo, Destra(posti.PercorsoCorteo) * (lato * ScostamentoCorteo));
                var go = new GameObject($"Figura del corteo {i}");
                go.transform.SetParent(gruppo, false);
                go.transform.position = percorso[0];
                CostruttorePopolano.CreaFigura(go.transform, Aspetto(caso), materiali);
                var personaggio = CreaPersonaggio(go, $"corteo-{i}", percorso, config, ostacoli);
                personaggio.ImpostaPasso(davanti ? PassoDavanti : PassoDietro);
                if (indiceSegui >= 0) personaggio.AspettaIlSegui(gestore, indiceSegui);
                LivelliFisici.ImpostaRicorsivo(go, livello);
            }
        }

        static PersonaggioMissione CreaPersonaggio(GameObject go, string id, Vector3[] percorso, ConfigMissioni config,
            LayerMask ostacoli, Transform[] tappe = null)
        {
            tappe ??= Tappe(go.transform.parent, percorso);
            var agente = go.AddComponent<NavMeshAgent>();
            agente.radius = RaggioAgente;
            agente.height = AltezzaAgente;
            agente.speed = config.Passo;
            agente.updateRotation = false;
            agente.autoBraking = true;
            agente.enabled = false;
            var personaggio = go.AddComponent<PersonaggioMissione>();
            personaggio.Imposta(id, config, tappe);
            personaggio.ImpostaOstacoli(ostacoli);
            return personaggio;
        }

        static Transform[] Tappe(Transform genitore, Vector3[] percorso, Vector3? partenza = null)
        {
            var tappe = new List<Transform>();
            if (partenza.HasValue) tappe.Add(Tappa(genitore, "Accoglienza", partenza.Value));
            for (var i = 0; i < percorso.Length; i++) tappe.Add(Tappa(genitore, $"Tappa del corteo {i}", percorso[i]));
            return tappe.ToArray();
        }

        static Transform Tappa(Transform genitore, string nome, Vector3 posizione)
        {
            var tappa = new GameObject(nome);
            tappa.transform.SetParent(genitore, false);
            tappa.transform.position = posizione;
            return tappa.transform;
        }

        /// <summary>Il conto della folla per il resoconto del builder.</summary>
        readonly struct FollaMissione
        {
            public readonly int Mobili;
            public readonly int Fermi;
            public readonly int DrawCall;
            public readonly int Vertici;

            public FollaMissione(int mobili, int fermi, int drawCall, int vertici)
            {
                Mobili = mobili;
                Fermi = fermi;
                DrawCall = drawCall;
                Vertici = vertici;
            }
        }

        /// <summary>
        /// La folla di Strada Maggiore. Le file ferme guardano la strada per tutto il percorso, fuori dalla carreggiata
        /// del corteo, e sono fitte alla porta: la loro grafica è una mesh sola, senza collider né NavMeshAgent, ma restano
        /// <see cref="Popolano"/> perché è contando quei componenti che il gioco fa nascondere Lucio nella folla.
        /// Attorno restano i gruppi che vanno e vengono.
        /// </summary>
        static FollaMissione CreaFolla(Transform genitore, PostiMissioneIngresso posti, ConfigFolla config,
            CostruttorePopolano.Materiali materiali, int livello, ArchivioMeshUnite archivio)
        {
            var folla = Gruppo("Folla di Strada Maggiore", genitore);
            var caso = new System.Random(SemeGuardie + 1);
            var lunghezza = Lunghezza(posti.PercorsoCorteo);
            var fermi = Gruppo("Folla ferma", folla);
            var figure = 0;
            for (var lato = -1; lato <= 1; lato += 2)
                for (var distanza = PassoStazioneFolla * 0.5f; distanza < lunghezza; distanza += PassoStazioneFolla)
                    for (var membro = 0; membro < FigurePerStazione; membro++)
                    {
                        if (lato < 0f && distanza < TrattoSenzaPortico) continue;
                        var punto = PuntoA(posti.PercorsoCorteo, distanza + (float)(caso.NextDouble() - 0.5) * 1.2f, out var avanti);
                        var destra = new Vector3(avanti.z, 0f, -avanti.x);
                        var verso = new Vector3(avanti.x, 0f, avanti.z);
                        var scostamento = ScostamentoPrimaFila + (membro == FigurePerStazione - 1 ? ScostamentoTraFile : 0f) +
                                          (float)(caso.NextDouble() - 0.5) * 0.4f;
                        var piedi = punto + destra * (lato * scostamento) + verso * ((membro - 1) * 0.9f);
                        var imbardata = Imbardata(piedi, punto) + (float)(caso.NextDouble() - 0.5) * 30f;
                        Spettatore(fermi, piedi, imbardata, Aspetto(caso), config, materiali, livello);
                        figure++;
                    }
            figure += FollaAllaPorta(fermi, posti, config, materiali, livello, caso);
            var unita = UnioneIsolato.Unisci(fermi, "Missione3Folla", archivio);
            // L'"Aspetto" nasce su Default: le guardie devono ignorarlo come le persone.
            LivelliFisici.ImpostaRicorsivo(fermi.gameObject, livello);
            var aspetto = fermi.Find(UnioneIsolato.NomeAspetto).GetComponent<MeshRenderer>();
            var mobili = GruppiCheVannoEVengono(folla, posti, config, materiali, livello, caso);
            return new FollaMissione(mobili, figure, aspetto.sharedMaterials.Length, unita.Vertici);
        }

        /// <summary>Chi si accalca davanti alla porta, fuori dalla carreggiata: il primo posto della missione.</summary>
        static int FollaAllaPorta(Transform genitore, PostiMissioneIngresso posti, ConfigFolla config,
            CostruttorePopolano.Materiali materiali, int livello, System.Random caso)
        {
            var punto = PuntoA(posti.PercorsoCorteo, PianoMissioneIngresso.DistanzaFolla, out var avanti);
            var destra = new Vector3(avanti.z, 0f, -avanti.x);
            var verso = new Vector3(avanti.x, 0f, avanti.z);
            for (var stazione = 0; stazione < PopolaniAllaPorta / FigurePerStazione; stazione++)
            {
                // Tutti dal lato strada (quello di Sassoferri): dall'altra parte c'è il muro della cinta.
                var centro = punto + destra * (ScostamentoPrimaFila + stazione % 2 * ScostamentoTraFile) +
                             verso * (-(stazione / 2) * 2.6f);
                for (var membro = 0; membro < FigurePerStazione; membro++)
                {
                    var piedi = centro + destra * ((membro - 1) * 0.85f) + verso * ((float)(caso.NextDouble() - 0.5) * 0.5f);
                    Spettatore(genitore, piedi, Imbardata(piedi, punto) + (float)(caso.NextDouble() - 0.5) * 25f, Aspetto(caso),
                        config, materiali, livello);
                }
            }
            return PopolaniAllaPorta;
        }

        /// <summary>Una figura ferma che guarda la strada: niente collider (Lucio le passa in mezzo) e niente agente.</summary>
        static void Spettatore(Transform genitore, Vector3 piedi, float imbardata, in CostruttorePopolano.Aspetto aspetto,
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

        /// <summary>I sei gruppi che percorrono il portico avanti e indietro: la città non sta mai ferma del tutto.</summary>
        static int GruppiCheVannoEVengono(Transform folla, PostiMissioneIngresso posti, ConfigFolla config,
            CostruttorePopolano.Materiali materiali, int livello, System.Random caso)
        {
            var lunghezza = Lunghezza(posti.PercorsoCorteo);
            var gruppi = new (string Nome, float Frazione, float Lato, int Membri)[]
            {
                ("Folla di Porta Maggiore", 0.02f, -1f, MembriPerGruppo + 1),
                ("Folla dell'accoglienza", 0.05f, 1f, MembriPerGruppo + 1),
                ("Folla del portico di mezzo", 0.24f, 1f, MembriPerGruppo),
                ("Folla del portico nord", 0.4f, -1f, MembriPerGruppo),
                ("Folla davanti al palazzo di Sassoferri", 0.55f, 1f, MembriPerGruppo - 1),
                ("Folla verso la piazza", 0.85f, -1f, MembriPerGruppo - 1),
            };
            var popolani = 0;
            foreach (var (nome, frazione, lato, membri) in gruppi)
            {
                var centro = PuntoA(posti.PercorsoCorteo, frazione * lunghezza, out var avanti);
                centro += new Vector3(avanti.z, 0f, -avanti.x) * (lato * ScostamentoFolla);
                var prima = centro - avanti * 8f;
                var dopo = centro + avanti * 8f;
                var imbardata = Imbardata(prima, dopo);
                var gruppo = Gruppo(nome, folla);
                gruppo.SetPositionAndRotation(prima, Quaternion.Euler(0f, imbardata, 0f));
                var persone = new Popolano[membri];
                for (var i = 0; i < membri; i++)
                {
                    var posto = FormazioneGruppo.InMondo(prima, imbardata, FormazioneGruppo.Posto(i, membri, config));
                    persone[i] = CostruttorePopolano.Crea($"Popolano {i + 1}", gruppo, posto, imbardata, Aspetto(caso), config,
                        materiali, livello);
                }
                var tappe = new[]
                {
                    TappaRondaDi(prima, imbardata), TappaRondaDi(dopo, Imbardata(dopo, prima)),
                };
                gruppo.gameObject.AddComponent<GruppoFolla>().Imposta(config, tappe, persone, config.VelocitaGruppi * 0.7f);
                popolani += membri;
            }
            return popolani;
        }

        /// <summary>Le ombre dei portici dove Lucio si nasconde: sono i <see cref="Nascondiglio"/> che il gioco ha già.</summary>
        static void CreaNascondigli(Transform genitore, PostiMissioneIngresso posti)
        {
            var gruppo = Gruppo("Ombre dei portici", genitore);
            var lunghezza = Lunghezza(posti.PercorsoCorteo);
            for (var i = 0; (i + 0.5f) * PassoNascondigli < lunghezza; i++)
            {
                var lato = i % 2 == 0 ? -1f : 1f;
                var punto = PuntoA(posti.PercorsoCorteo, (i + 0.5f) * PassoNascondigli, out var avanti);
                punto += new Vector3(avanti.z, 0f, -avanti.x) * (lato * ScostamentoNascondigli);
                var ombra = Gruppo($"Ombra del portico {i}", gruppo);
                ombra.position = punto + Vector3.up * (AltezzaNascondiglio * 0.5f);
                ombra.rotation = Quaternion.Euler(0f, Imbardata(Vector3.zero, avanti), 0f);
                ombra.localScale = new Vector3(LatoNascondiglio, AltezzaNascondiglio, LatoNascondiglio);
                ombra.gameObject.AddComponent<Nascondiglio>().Imposta(TipoNascondiglio.PozzoDiLuce);
            }
        }

        static void CreaNerina(Transform genitore, PostiMissioneIngresso posti, Missione missione,
            FigureMissione.Materiali materiali, int livello, GestoreMissione gestore, RegistaDialoghi regista)
        {
            var go = new GameObject("Nerina al vicolo");
            go.transform.SetParent(genitore, false);
            go.transform.position = posti.Nerina;
            var verso = posti.Vicolo - posti.Nerina;
            verso.y = 0f;
            go.transform.rotation = verso.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(verso.normalized, Vector3.up) : Quaternion.identity;
            FigureMissione.Nerina(go.transform, materiali);
            go.AddComponent<LuogoMissione>().Imposta(MissioniDelGioco.Nerina, Raggio(missione, MissioniDelGioco.Nerina));
            var parla = go.AddComponent<ParlaCon>();
            parla.Imposta(MissioniDelGioco.Nerina, MissioniDelGioco.DialogoNerinaPapa, RaggioParlaNerina, gestore, regista);
            LivelliFisici.ImpostaRicorsivo(go, livello);
        }

        /// <summary>Le guardie del papa, una ogni tratto di strada: attraversano la via davanti al corteo.</summary>
        static int CreaGuardie(Transform genitore, PostiMissioneIngresso posti, FigureMissione.Materiali materiali,
            ConfigGuardie guardie, ConfigCombattimento combattimento, ConfigAttrezzi attrezzi, ControlloreLucio lucio,
            LayerMask ostacoli, int livello)
        {
            var materialiGuardia = new CostruttoreGuardia.Materiali(guardie);
            var gruppo = Gruppo("Guardie del papa", genitore);
            var lunghezza = Lunghezza(posti.PercorsoCorteo);
            for (var i = 0; i < NumeroGuardie; i++)
            {
                var frazione = GuardieSullaVia[i % GuardieSullaVia.Length];
                var punto = PuntoA(posti.PercorsoCorteo, frazione * lunghezza, out var avanti);
                var traverso = new Vector3(avanti.z, 0f, -avanti.x) * (LarghezzaStrada * 0.25f);
                var a = punto - traverso;
                var b = punto + traverso;
                var tappe = new[]
                {
                    new TappaRonda { Posizione = a, Sosta = SostaGuardia, Orienta = true, Imbardata = Imbardata(a, b) },
                    new TappaRonda { Posizione = b, Sosta = SostaGuardia, Orienta = true, Imbardata = Imbardata(b, a) },
                };
                CostruttoreGuardia.Crea($"Guardia del papa {i}", gruppo, tappe, guardie, combattimento, materialiGuardia, lucio,
                    ostacoli, livello, SemeGuardie + i, attrezzi);
            }
            return NumeroGuardie;
        }

        /// <summary>
        /// La NavMesh della missione: una fila di aree invisibili lungo Strada Maggiore, dalla porta alla piazza, e una nel
        /// vicolo. Così gli agenti camminano sulla strada e non dentro le case.
        /// </summary>
        static int CreaNavMesh(Transform genitore, PostiMissioneIngresso posti)
        {
            var gruppo = Gruppo("NavMesh della missione", genitore);
            var lunghezza = Lunghezza(posti.PercorsoCorteo);
            for (var distanza = 0f; distanza <= lunghezza; distanza += PassoBoxNavMesh)
            {
                var punto = PuntoA(posti.PercorsoCorteo, distanza, out var avanti);
                Area(gruppo, $"Area di strada {distanza:0}", punto, avanti, LarghezzaStrada, LunghezzaBoxNavMesh);
            }
            var vicolo = posti.Nerina - posti.Vicolo;
            vicolo.y = 0f;
            if (vicolo.sqrMagnitude > 1e-4f)
                Area(gruppo, "Area del vicolo", (posti.Vicolo + posti.Nerina) * 0.5f, vicolo.normalized,
                    LarghezzaStrada * 0.6f, vicolo.magnitude + LunghezzaBoxNavMesh * 0.5f);
            var superficie = gruppo.gameObject.AddComponent<NavMeshSurface>();
            superficie.collectObjects = CollectObjects.Children;
            superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            superficie.layerMask = Physics.DefaultRaycastLayers;
            superficie.BuildNavMesh();
            var dati = superficie.navMeshData ?? throw new InvalidOperationException("NavMesh della missione 3 non costruita: l'area è vuota.");
            AssetGenerati.AssicuraCartella(CartellaNavMesh);
            AssetDatabase.DeleteAsset(PercorsoNavMesh);
            AssetDatabase.CreateAsset(dati, PercorsoNavMesh);
            superficie.navMeshData = dati;
            return NavMesh.CalculateTriangulation().vertices.Length;
        }

        static void Area(Transform genitore, string nome, Vector3 centro, Vector3 avanti, float larghezza, float lunghezza)
        {
            var area = Gruppo(nome, genitore);
            area.position = new Vector3(centro.x, -SpessoreAreaNavMesh * 0.5f, centro.z);
            area.rotation = Quaternion.LookRotation(new Vector3(avanti.x, 0f, avanti.z), Vector3.up);
            area.gameObject.AddComponent<BoxCollider>().size = new Vector3(larghezza, SpessoreAreaNavMesh, lunghezza);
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

        /// <summary>L'indice del primo obiettivo Segui: prima di quello il corteo e Sassoferri non si muovono.</summary>
        static int IndiceSegui(Missione missione)
        {
            if (missione?.Obiettivi == null) return -1;
            for (var i = 0; i < missione.Obiettivi.Count; i++)
                if (missione.Obiettivi[i] != null && missione.Obiettivi[i].Tipo == TipoObiettivo.Segui) return i;
            return -1;
        }

        static CostruttorePopolano.Aspetto Aspetto(System.Random caso) => new(
            1.6f + 0.1f * (float)(caso.NextDouble() * 2.0 - 1.0), caso.NextDouble() < 0.5,
            caso.Next(MaterialiPalestra.VestiPopolani.Length), caso.Next(MaterialiPalestra.BerrettePopolani.Length),
            (float)caso.NextDouble());

        /// <summary>Il cavaliere sulla mula: pochi pezzi, ma si distingue da lontano in mezzo al corteo.</summary>
        static void CavalloEPapa(Transform genitore, FigureMissione.Materiali materiali)
        {
            var mula = new GameObject("Mula bianca");
            mula.transform.SetParent(genitore, false);
            Pezzo(PrimitiveType.Cube, "Corpo della mula", mula.transform, materiali.Carta, new Vector3(0.6f, 0.7f, 1.7f), Vector3.up * 1.1f);
            Pezzo(PrimitiveType.Cube, "Testa della mula", mula.transform, materiali.Carta, new Vector3(0.35f, 0.5f, 0.5f),
                new Vector3(0f, 1.5f, 0.95f));
            for (var i = 0; i < 4; i++)
                Pezzo(PrimitiveType.Cube, $"Gamba della mula {i}", mula.transform, materiali.Carta, new Vector3(0.14f, 0.9f, 0.14f),
                    new Vector3(i % 2 == 0 ? -0.22f : 0.22f, 0.45f, i < 2 ? 0.55f : -0.55f));
            var cavaliere = new GameObject("Cavaliere").transform;
            cavaliere.SetParent(mula.transform, false);
            cavaliere.localPosition = Vector3.up * 1.45f;
            FigureMissione.Capsula("Veste del papa", cavaliere, materiali.Carta, 0.55f, 1.1f, 0.55f);
            FigureMissione.Sfera("Testa del papa", cavaliere, materiali.Pelle, 0.24f, 1.25f);
            FigureMissione.Cubo("Berretta del papa", cavaliere, materiali.Robbia, new Vector3(0.3f, 0.12f, 0.3f), 1.38f);
        }

        static void Pezzo(PrimitiveType tipo, string nome, Transform genitore, Material materiale, Vector3 dimensioni, Vector3 posizione)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nome;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            go.transform.SetParent(genitore, false);
            go.transform.localScale = dimensioni;
            go.transform.localPosition = posizione;
        }

        static TappaRonda TappaRondaDi(Vector3 posizione, float imbardata) => new()
        {
            Posizione = posizione, Sosta = SostaFolla, Orienta = true, Imbardata = imbardata,
        };

        static Vector3[] Troncato(Vector3[] percorso, float frazione)
        {
            var quanti = Mathf.Clamp(Mathf.RoundToInt(percorso.Length * frazione), 2, percorso.Length);
            var troncato = new Vector3[quanti];
            Array.Copy(percorso, troncato, quanti);
            return troncato;
        }

        static Vector3[] Spostato(Vector3[] percorso, Vector3 scostamento)
        {
            var spostato = new Vector3[percorso.Length];
            for (var i = 0; i < percorso.Length; i++) spostato[i] = percorso[i] + scostamento;
            return spostato;
        }

        static Vector3 Destra(Vector3[] percorso)
        {
            var avanti = percorso[^1] - percorso[0];
            avanti.y = 0f;
            if (avanti.sqrMagnitude < 1e-4f) return Vector3.right;
            return new Vector3(avanti.normalized.z, 0f, -avanti.normalized.x);
        }

        static float Lunghezza(Vector3[] percorso)
        {
            var lunghezza = 0f;
            for (var i = 0; i + 1 < percorso.Length; i++) lunghezza += Vector3.Distance(percorso[i], percorso[i + 1]);
            return lunghezza;
        }

        /// <summary>Il punto del percorso a quella distanza dall'inizio, con la direzione del tratto.</summary>
        static Vector3 PuntoA(Vector3[] percorso, float distanza, out Vector3 avanti)
        {
            var restante = Mathf.Max(0f, distanza);
            for (var i = 0; i + 1 < percorso.Length; i++)
            {
                var tratto = Vector3.Distance(percorso[i], percorso[i + 1]);
                avanti = percorso[i + 1] - percorso[i];
                avanti.y = 0f;
                if (avanti.sqrMagnitude < 1e-4f) avanti = Vector3.forward;
                else avanti.Normalize();
                if (restante <= tratto) return Vector3.Lerp(percorso[i], percorso[i + 1], restante / Mathf.Max(tratto, 1e-4f));
                restante -= tratto;
            }
            avanti = percorso[^1] - percorso[^2];
            avanti.y = 0f;
            avanti = avanti.sqrMagnitude < 1e-4f ? Vector3.forward : avanti.normalized;
            return percorso[^1];
        }

        /// <summary>Il percorso dal punto più vicino a <paramref name="punto"/> in poi (Sassoferri parte dall'accoglienza).</summary>
        static Vector3[] DaPunto(Vector3[] percorso, Vector3 punto)
        {
            var migliore = 0;
            var minima = float.MaxValue;
            for (var i = 0; i < percorso.Length; i++)
            {
                var distanza = (percorso[i] - punto).sqrMagnitude;
                if (distanza >= minima) continue;
                minima = distanza;
                migliore = i;
            }
            var resto = new Vector3[percorso.Length - migliore];
            Array.Copy(percorso, migliore, resto, 0, resto.Length);
            return resto;
        }

        static float Imbardata(Vector3 da, Vector3 a) => Mathf.Atan2(a.x - da.x, a.z - da.z) * Mathf.Rad2Deg;
    }
}
