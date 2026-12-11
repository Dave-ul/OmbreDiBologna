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
    /// Mette in scena il banco di Torrani: Bice davanti a San Petronio, il mercato vivo attorno al banco con le lettere e il
    /// nascondiglio dietro il piano, Guarnaschi che prende nota, le ronde delle guardie e Nerina sul tetto. La via rumorosa
    /// resta lecita: Bice riceve le lettere solo con le guardie seminate.
    /// </summary>
    public static class MissioneTorrani
    {
        const string CartellaNavMesh = AssetGenerati.Radice + "/NavMesh";
        const string PercorsoNavMesh = CartellaNavMesh + "/Bologna1506_Torrani.asset";
        const string CartellaDialoghi = "Assets/OmbreDiBologna/Dati/Dialoghi";
        const string NomeRadice = "Missione: Il banco di Torrani";
        const string NomePostoFolla = "Posto di folla del mercato";
        const float SpessoreAreaNavMesh = 1f;
        const float RaggioAgente = 0.3f;
        const float AltezzaAgente = 1.7f;
        const float LarghezzaLettere = 0.3f;
        const float AltezzaLettere = 0.02f;
        const float ProfonditaLettere = 0.22f;
        const float LatoTaccuino = 0.16f;
        const float SpessoreTaccuino = 0.02f;
        const float RialzoTaccuino = 1.05f;
        const float AvantiTaccuino = 0.22f;
        const float LatoTaccuinoDalCorpo = 0.2f;

        public static string Costruisci(Transform radice, PostiMissioneTorrani posti, Missione missione, ControlloreLucio lucio,
            HudLucio hud, NotorietaLucio notorieta, ConfigMissioni config, ConfigNotorieta configNotorieta, ConfigAttrezzi attrezzi,
            ConfigGuardie guardie, ConfigCombattimento combattimento, ConfigFolla folla, ConfigDistrazioni distrazioni,
            ConfigTorrani torrani, ConfigLuoghi luoghi, MaterialiCitta materiali, int livelloGuardie, int livelloFolla,
            LayerMask ostacoli, ArchivioMeshUnite archivio, out Transform radiceMissione)
        {
            if (posti == null) throw new ArgumentNullException(nameof(posti));
            if (missione == null) throw new ArgumentNullException(nameof(missione));
            if (torrani == null) throw new ArgumentNullException(nameof(torrani));
            if (luoghi == null) throw new ArgumentNullException(nameof(luoghi));
            var errori = missione.Valida();
            if (errori.Count > 0) throw new InvalidOperationException("Missione 6: " + string.Join(" ", errori));

            var materialiFigure = new FigureMissione.Materiali();
            var materialiPopolani = new CostruttorePopolano.Materiali();
            radiceMissione = Gruppo(NomeRadice, radice);

            var caccia = new GameObject("Caccia comune");
            caccia.transform.SetParent(radiceMissione, false);
            caccia.AddComponent<GestoreCaccia>().Imposta(configNotorieta, notorieta);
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
            CreaDistrazioni(lucio, distrazioni, ostacoli);

            CreaLuoghi(radiceMissione, posti, missione);
            CreaBice(radiceMissione, posti, missione, gestore, regista, materialiPopolani, torrani, livelloFolla);
            CreaPiazzaDelCanto(radiceMissione, posti, missione);
            var pivotBanco = CreaBanco(radiceMissione, posti, gestore, torrani, luoghi, materiali, materialiFigure);
            CreaTorrani(radiceMissione, pivotBanco, posti.VersoLaVia, materialiFigure, livelloFolla);
            var guarnaschi = CreaGuarnaschi(radiceMissione, posti, missione, materialiFigure, guardie, combattimento, attrezzi,
                lucio, ostacoli, livelloGuardie);
            var popolani = CreaFolla(radiceMissione, posti, folla, torrani, materialiPopolani, livelloFolla, archivio);
            CreaGuardie(radiceMissione, posti, pivotBanco, guardie, combattimento, attrezzi, lucio, ostacoli, livelloGuardie, torrani);
            // Senza i turni del combattimento le guardie in caccia restano a DistanzaAttesa e non attaccano mai.
            Gruppo("Combattimento", radiceMissione).gameObject.AddComponent<GestoreCombattimento>().Imposta(combattimento);
            CreaNerina(radiceMissione, posti, missione, materialiFigure, livelloFolla, gestore, regista, torrani);
            var vertici = CreaNavMesh(radiceMissione, posti, torrani);

            return $"missione 6: Bice ({posti.Bice.x:0.#}, {posti.Bice.z:0.#}), banco ({posti.Banco.x:0.#}, {posti.Banco.z:0.#}), " +
                   $"Guarnaschi ({posti.Guarnaschi.x:0.#}, {posti.Guarnaschi.z:0.#}), Nerina a {posti.Nerina.y:0.#} m, " +
                   $"{popolani.Mobili} popolani mobili, {popolani.Fermi} figure ferme in {popolani.DrawCall} mesh, " +
                   $"{torrani.NumeroGuardie} guardie, NavMesh {vertici} vertici, Guarnaschi {(guarnaschi != null ? "in scena" : "assente")}";
        }

        static void CreaLuoghi(Transform genitore, PostiMissioneTorrani posti, Missione missione)
        {
            Luogo(genitore, "Mercato di Mezzo", posti.Folla, MissioniDelGioco.MercatoDiMezzo,
                Raggio(missione, MissioniDelGioco.MercatoDiMezzo));
        }

        static void CreaDistrazioni(ControlloreLucio lucio, ConfigDistrazioni distrazioni, LayerMask ostacoli)
        {
            if (lucio == null || distrazioni == null || lucio.TryGetComponent<DistrazioniLucio>(out _)) return;
            var distrazioniLucio = lucio.gameObject.AddComponent<DistrazioniLucio>();
            distrazioniLucio.Imposta(distrazioni, lucio.GetComponent<ComandiGiocatore>(), ostacoli,
                MaterialiPalestra.TintaUnita("Torrani_Sasso", MaterialiPalestra.BloccoScuro),
                MaterialiPalestra.TintaUnita("Torrani_Monete", MaterialiPalestra.Ocra));
        }

        /// <summary>Bice aspetta in piazza, davanti alla facciata: il primo obiettivo si chiude parlandole.</summary>
        static void CreaBice(Transform genitore, PostiMissioneTorrani posti, Missione missione, GestoreMissione gestore,
            RegistaDialoghi regista, CostruttorePopolano.Materiali materiali, ConfigTorrani torrani, int livello)
        {
            var go = new GameObject("Bice");
            go.transform.SetParent(genitore, false);
            var verso = posti.Canto - posti.Bice;
            verso.y = 0f;
            go.transform.SetPositionAndRotation(posti.Bice,
                verso.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(verso.normalized, Vector3.up) : Quaternion.identity);
            CostruttorePopolano.CreaFigura(go.transform, new CostruttorePopolano.Aspetto(1.62f, true, 4, 0, 0.35f), materiali);
            go.AddComponent<LuogoMissione>().Imposta(MissioniDelGioco.Bice, Raggio(missione, MissioniDelGioco.Bice));
            go.AddComponent<ParlaCon>().Imposta(MissioniDelGioco.Bice, MissioniDelGioco.DialogoBiceLettere,
                torrani.RaggioParla, gestore, regista);
            LivelliFisici.ImpostaRicorsivo(go, livello);
        }

        /// <summary>Il posto del canto: un gradino di pietra su cui Bice sale a cantare alla piazza.</summary>
        static void CreaPiazzaDelCanto(Transform genitore, PostiMissioneTorrani posti, Missione missione)
        {
            var canto = Gruppo("Piazza del canto", genitore);
            canto.position = posti.Canto;
            var materia = MaterialiPalestra.TintaUnita("Citta_Pietra", MaterialiPalestra.BloccoChiaro);
            Appoggiato("Gradino del canto", canto, Vector3.zero, new Vector3(1.6f, 0.2f, 1.6f), materia);
            Luogo(genitore, "Bice in canto", posti.Canto + Vector3.up * 0.2f, MissioniDelGioco.CantoDiBice,
                Raggio(missione, MissioniDelGioco.CantoDiBice));
        }

        /// <summary>
        /// Il banco di Torrani, con la tenda e lo spazio dietro il piano chiuso dai teli dove Lucio si nasconde. Il banco del
        /// mercato che il builder della città posa lì è contro la casa e non ha posto dietro: si toglie e il nostro sta un metro
        /// più avanti, nella strada, con il retro libero.
        /// </summary>
        static Vector3 CreaBanco(Transform genitore, PostiMissioneTorrani posti, GestoreMissione gestore, ConfigTorrani torrani,
            ConfigLuoghi luoghi, MaterialiCitta materiali, FigureMissione.Materiali figure)
        {
            var verso = new Vector3(posti.VersoLaVia.x, 0f, posti.VersoLaVia.z).normalized;
            var rotazione = Quaternion.Euler(0f, Imbardata(verso), 0f);
            var profondita = luoghi.ProfonditaBanco + torrani.ProfonditaRetro;
            var mezza = profondita * 0.5f;
            var pivot = posti.Banco + verso * mezza;
            TogliStalloDellaCitta(posti.Banco, torrani.RaggioStalloDaTogliere);

            var banco = Gruppo("Banco di Torrani", genitore);
            banco.SetPositionAndRotation(pivot, rotazione);
            var tela = MaterialiPalestra.TintaUnita("Torrani_Tela", luoghi.TelaRossa);
            Blocco("Piano", banco, pivot + rotazione * new Vector3(0f, luoghi.AltezzaBanco * 0.5f,
                    mezza - luoghi.ProfonditaBanco * 0.5f),
                new Vector3(luoghi.LarghezzaBanco, luoghi.AltezzaBanco, luoghi.ProfonditaBanco), materiali.Legno);
            var pali = new Vector3(luoghi.LarghezzaBanco - torrani.LatoPalo, 0f, profondita - torrani.LatoPalo) * 0.5f;
            foreach (var lato in new[] { -1f, 1f })
            foreach (var davanti in new[] { -1f, 1f })
                Decoro("Palo", banco, pivot + rotazione * new Vector3(lato * pali.x, luoghi.AltezzaTenda * 0.5f, davanti * pali.z),
                    new Vector3(torrani.LatoPalo, luoghi.AltezzaTenda, torrani.LatoPalo), materiali.Legno);
            Decoro("Tenda", banco, pivot + rotazione * new Vector3(0f, luoghi.AltezzaTenda + torrani.SpessoreTenda * 0.5f, 0f),
                new Vector3(luoghi.LarghezzaBanco + 2f * torrani.SporgenzaTenda, torrani.SpessoreTenda,
                    profondita + 2f * torrani.SporgenzaTenda), tela);
            CreaTeli(banco, pivot, rotazione, torrani, luoghi, tela);

            var retro = Gruppo("Dietro il banco", banco);
            retro.localPosition = new Vector3(0f, torrani.AltezzaNascondiglio * 0.5f, -mezza + torrani.ProfonditaRetro * 0.5f);
            retro.localScale = new Vector3(luoghi.LarghezzaBanco - 2f * torrani.RientroNascondiglio,
                torrani.AltezzaNascondiglio, torrani.ProfonditaRetro - torrani.RientroNascondiglio);
            retro.gameObject.AddComponent<Nascondiglio>().Imposta(TipoNascondiglio.Tenda);

            var lettere = Gruppo("Lettere di Torrani", banco);
            lettere.localPosition = new Vector3(0f, luoghi.AltezzaBanco + torrani.RialzoLettere + AltezzaLettere * 0.5f,
                mezza - luoghi.ProfonditaBanco * 0.25f);
            lettere.localRotation = Quaternion.identity;
            var aspetto = Decoro("Fogli", lettere, lettere.position,
                new Vector3(LarghezzaLettere, AltezzaLettere, ProfonditaLettere), figure.Carta);
            Decoro("Sigillo", lettere, lettere.position + Vector3.up * (AltezzaLettere * 1.2f) +
                    lettere.forward * (ProfonditaLettere * 0.3f),
                new Vector3(0.05f, 0.012f, 0.05f), figure.Inchiostro);
            lettere.gameObject.AddComponent<InterazioneFurto>().Imposta(MissioniDelGioco.LettereTorrani, gestore, aspetto.gameObject);
            return pivot;
        }

        static void CreaTeli(Transform banco, Vector3 pivot, Quaternion rotazione, ConfigTorrani torrani, ConfigLuoghi luoghi,
            Material tela)
        {
            var altezza = luoghi.AltezzaTenda - torrani.TeloDaTerra;
            var quota = torrani.TeloDaTerra + altezza * 0.5f;
            var mezza = (luoghi.ProfonditaBanco + torrani.ProfonditaRetro) * 0.5f;
            Decoro("Telo dietro", banco, pivot + rotazione * new Vector3(0f, quota, -mezza + torrani.SpessoreTelo * 0.5f),
                new Vector3(luoghi.LarghezzaBanco, altezza, torrani.SpessoreTelo), tela);
            foreach (var lato in new[] { -1f, 1f })
                Decoro("Telo di fianco", banco, pivot + rotazione * new Vector3(
                        lato * (luoghi.LarghezzaBanco - torrani.SpessoreTelo) * 0.5f, quota,
                        -mezza + torrani.ProfonditaRetro * 0.5f),
                    new Vector3(torrani.SpessoreTelo, altezza, torrani.ProfonditaRetro), tela);
        }

        /// <summary>Toglie il banco del mercato che la città posa dove va quello di Torrani: è contro la casa e non ha il retro.</summary>
        static void TogliStalloDellaCitta(Vector3 punto, float raggio)
        {
            var stalli = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.name.StartsWith("Banco del mercato", StringComparison.Ordinal) &&
                            InPianta(t.position, punto) <= raggio)
                .ToArray();
            foreach (var stallo in stalli) UnityEngine.Object.DestroyImmediate(stallo.gameObject);
        }

        /// <summary>Messer Ludovico Torrani dietro il suo banco, verso la strada.</summary>
        static void CreaTorrani(Transform genitore, Vector3 pivot, Vector3 versoLaVia, FigureMissione.Materiali materiali, int livello)
        {
            var verso = new Vector3(versoLaVia.x, 0f, versoLaVia.z).normalized;
            var go = new GameObject("Messer Ludovico Torrani");
            go.transform.SetParent(genitore, false);
            go.transform.SetPositionAndRotation(pivot - verso * 0.35f, Quaternion.LookRotation(verso, Vector3.up));
            FigureMissione.Gentiluomo(go.transform, materiali);
            LivelliFisici.ImpostaRicorsivo(go, livello);
        }

        /// <summary>Guarnaschi prende nota al banco due posti più in là: una guardia vera, che si può abbattere.</summary>
        static Guardia CreaGuarnaschi(Transform genitore, PostiMissioneTorrani posti, Missione missione,
            FigureMissione.Materiali materialiFigure, ConfigGuardie guardie, ConfigCombattimento combattimento,
            ConfigAttrezzi attrezzi, ControlloreLucio lucio, LayerMask ostacoli, int livello)
        {
            var gruppo = Gruppo("Ser Anselmo Guarnaschi", genitore);
            var verso = new Vector3(posti.VersoLaVia.x, 0f, posti.VersoLaVia.z).normalized;
            // Il piano del banco è contro la casa: Guarnaschi sta nella strada, davanti al suo banco.
            var posto = posti.Guarnaschi + verso * 1.4f;
            var tappe = new[]
            {
                new TappaRonda
                {
                    Posizione = posto, Sosta = 4f, Orienta = true,
                    // Guarda la strada, non il banco: sta prendendo nota di chi passa.
                    Imbardata = Imbardata(posti.VersoLaVia),
                },
            };
            var materiali = new CostruttoreGuardia.Materiali(guardie);
            var guardia = CostruttoreGuardia.Crea("Guardia di Guarnaschi", gruppo, tappe, guardie, combattimento, materiali, lucio,
                ostacoli, livello, 1511, attrezzi);
            guardia.gameObject.AddComponent<BersaglioGuardia>().Imposta(MissioniDelGioco.SerAnselmo, guardia);
            var avanti = verso;
            var destra = new Vector3(avanti.z, 0f, -avanti.x);
            Decoro("Taccuino", guardia.transform,
                guardia.transform.position + destra * LatoTaccuinoDalCorpo + Vector3.up * RialzoTaccuino + avanti * AvantiTaccuino,
                new Vector3(LatoTaccuino, SpessoreTaccuino, LatoTaccuino * 1.4f), materialiFigure.Carta);
            return guardia;
        }

        /// <summary>
        /// Il mercato vivo: gruppi che camminano lungo la via e figure ferme ai lati, tutte in una mesh sola come nelle missioni
        /// 3 e 5. Le ferme restano <see cref="Popolano"/> perché è contando quei componenti che Lucio si confonde nella folla.
        /// </summary>
        readonly struct FollaMissione
        {
            public readonly int Mobili;
            public readonly int Fermi;
            public readonly int DrawCall;

            public FollaMissione(int mobili, int fermi, int drawCall)
            {
                Mobili = mobili;
                Fermi = fermi;
                DrawCall = drawCall;
            }
        }

        static FollaMissione CreaFolla(Transform genitore, PostiMissioneTorrani posti, ConfigFolla folla, ConfigTorrani torrani,
            CostruttorePopolano.Materiali materiali, int livello, ArchivioMeshUnite archivio)
        {
            var follaRadice = Gruppo("Folla del mercato", genitore);
            var caso = new System.Random(torrani.SemeFolla);
            var fermi = Gruppo("Folla ferma", follaRadice);
            var figure = FigureFerme(fermi, posti, torrani, folla, materiali, livello, caso);
            figure += FigureDelCanto(fermi, posti, torrani, folla, materiali, livello, caso);
            var unita = UnioneIsolato.Unisci(fermi, "TorraniFolla", archivio);
            // L'"Aspetto" nasce su Default: le guardie devono ignorarlo come le persone.
            LivelliFisici.ImpostaRicorsivo(fermi.gameObject, livello);
            var aspetto = fermi.Find(UnioneIsolato.NomeAspetto).GetComponent<MeshRenderer>();
            var mobili = GruppiCheVannoEVengono(follaRadice, posti, folla, torrani, materiali, livello, caso);
            return new FollaMissione(mobili, figure, aspetto.sharedMaterials.Length);
        }

        static int FigureFerme(Transform genitore, PostiMissioneTorrani posti, ConfigTorrani torrani, ConfigFolla folla,
            CostruttorePopolano.Materiali materiali, int livello, System.Random caso)
        {
            var lunghezza = Lunghezza(posti.Via);
            var bordo = Mathf.Max(0f, posti.LarghezzaVia * 0.5f - torrani.ScostamentoFigure);
            var figure = 0;
            for (var distanza = torrani.PassoFigure * 0.5f; distanza < lunghezza && figure < torrani.FigureFerme;
                 distanza += torrani.PassoFigure)
                for (var lato = -1; lato <= 1; lato += 2)
                {
                    if (figure >= torrani.FigureFerme) break;
                    var punto = PuntoA(posti.Via, distanza, out var avanti);
                    var destra = new Vector3(avanti.z, 0f, -avanti.x);
                    var piedi = punto + destra * (lato * (bordo - (float)caso.NextDouble() * 0.4f)) +
                                new Vector3(avanti.x, 0f, avanti.z) * ((float)(caso.NextDouble() - 0.5) * torrani.VariazioneFigure);
                    var imbardata = Imbardata(punto - piedi) + (float)(caso.NextDouble() - 0.5) * 30f;
                    Spettatore(genitore, piedi, imbardata, Aspetto(caso), folla, materiali, livello);
                    figure++;
                }
            return figure;
        }

        /// <summary>Un cerchio di figure ferme attorno al gradino: Bice canta davanti a qualcuno, non al vuoto.</summary>
        static int FigureDelCanto(Transform genitore, PostiMissioneTorrani posti, ConfigTorrani torrani, ConfigFolla folla,
            CostruttorePopolano.Materiali materiali, int livello, System.Random caso)
        {
            if (torrani.FigureDelCanto <= 0) return 0;
            // Girate verso il gradino e a distanza piena dal muro della chiesa.
            for (var i = 0; i < torrani.FigureDelCanto; i++)
            {
                var angolo = Mathf.PI * 2f * i / torrani.FigureDelCanto + (float)caso.NextDouble() * 0.25f;
                var raggio = torrani.RaggioFigureCanto * (0.85f + 0.3f * (float)caso.NextDouble());
                var piedi = posti.Canto + new Vector3(Mathf.Cos(angolo) * raggio, 0f, Mathf.Sin(angolo) * raggio);
                Spettatore(genitore, piedi, Imbardata(piedi - posti.Canto), Aspetto(caso), folla, materiali, livello);
            }
            return torrani.FigureDelCanto;
        }

        /// <summary>I gruppi che percorrono la via del mercato avanti e indietro, le tappe sulla via.</summary>
        static int GruppiCheVannoEVengono(Transform folla, PostiMissioneTorrani posti, ConfigFolla config, ConfigTorrani torrani,
            CostruttorePopolano.Materiali materiali, int livello, System.Random caso)
        {
            var lunghezza = Lunghezza(posti.Via);
            var popolani = 0;
            for (var i = 0; i < torrani.Gruppi; i++)
            {
                var frazione = (i + 0.5f) / torrani.Gruppi;
                var verso = i % 2 == 0 ? -1f : 1f;
                var centro = PuntoA(posti.Via, frazione * lunghezza, out var avanti);
                var destra = new Vector3(avanti.z, 0f, -avanti.x);
                var lato = (i % 2 == 0 ? 1f : -1f) * torrani.ScostamentoGruppi;
                var prima = centro + destra * lato + new Vector3(avanti.x, 0f, avanti.z) * (verso * torrani.PassoTappe);
                var dopo = centro + destra * lato + new Vector3(avanti.x, 0f, avanti.z) * (-verso * torrani.PassoTappe);
                var imbardata = Imbardata(dopo - prima);
                var membri = torrani.PopolaniPerGruppo +
                             caso.Next(torrani.PopolaniMassimiPerGruppo - torrani.PopolaniPerGruppo + 1);
                var gruppo = Gruppo($"Gruppo del mercato {i}", folla);
                gruppo.SetPositionAndRotation(prima, Quaternion.Euler(0f, imbardata, 0f));
                var persone = new Popolano[membri];
                for (var m = 0; m < membri; m++)
                {
                    var posto = FormazioneGruppo.InMondo(prima, imbardata, FormazioneGruppo.Posto(m, membri, config));
                    persone[m] = CostruttorePopolano.Crea($"Popolano {m + 1}", gruppo, posto, imbardata, Aspetto(caso), config,
                        materiali, livello);
                }
                var tappe = new[]
                {
                    TappaDi(prima, imbardata, torrani.SostaTappe),
                    TappaDi(dopo, Imbardata(prima - dopo), torrani.SostaTappe),
                };
                gruppo.gameObject.AddComponent<GruppoFolla>().Imposta(config, tappe, persone, config.VelocitaGruppi);
                popolani += membri;
            }
            return popolani;
        }

        /// <summary>
        /// Quattro guardie: una tiene d'occhio il banco di Torrani, le altre girano attorno al mercato lungo la via.
        /// </summary>
        static void CreaGuardie(Transform genitore, PostiMissioneTorrani posti, Vector3 pivotBanco, ConfigGuardie guardie,
            ConfigCombattimento combattimento, ConfigAttrezzi attrezzi, ControlloreLucio lucio, LayerMask ostacoli, int livello,
            ConfigTorrani torrani)
        {
            var materiali = new CostruttoreGuardia.Materiali(guardie);
            var gruppo = Gruppo("Guardie del mercato", genitore);
            var verso = new Vector3(posti.VersoLaVia.x, 0f, posti.VersoLaVia.z).normalized;
            var diLato = new Vector3(verso.z, 0f, -verso.x);
            var alBanco = pivotBanco + verso * torrani.DistanzaGuardiaDalBanco +
                          diLato * torrani.ScostamentoGuardiaDalBanco;
            var tappeBanco = new[]
            {
                new TappaRonda
                {
                    Posizione = alBanco, Sosta = 0f, Orienta = true, Imbardata = Imbardata(posti.Banco - alBanco),
                },
            };
            CostruttoreGuardia.Crea("Guardia del banco", gruppo, tappeBanco, guardie, combattimento, materiali, lucio, ostacoli,
                livello, torrani.SemeGuardie, attrezzi);

            var lunghezza = Lunghezza(posti.Via);
            for (var i = 0; i < torrani.NumeroGuardie - 1; i++)
            {
                var frazione = 0.25f + 0.25f * i;
                var centro = PuntoA(posti.Via, frazione * lunghezza, out var avanti);
                var traverso = new Vector3(avanti.z, 0f, -avanti.x) * (posti.LarghezzaVia * 0.25f);
                var a = centro - traverso;
                var b = centro + traverso;
                var tappe = new[]
                {
                    TappaDi(a, Imbardata(b - a), torrani.SostaGuardia),
                    TappaDi(b, Imbardata(a - b), torrani.SostaGuardia),
                };
                CostruttoreGuardia.Crea($"Guardia del mercato {i}", gruppo, tappe, guardie, combattimento, materiali, lucio,
                    ostacoli, livello, torrani.SemeGuardie + i + 1, attrezzi);
            }
        }

        static void CreaNerina(Transform genitore, PostiMissioneTorrani posti, Missione missione,
            FigureMissione.Materiali materiali, int livello, GestoreMissione gestore, RegistaDialoghi regista,
            ConfigTorrani torrani)
        {
            var go = new GameObject("Nerina sul tetto");
            go.transform.SetParent(genitore, false);
            go.transform.position = posti.Nerina;
            var verso = posti.Canto - posti.Nerina;
            verso.y = 0f;
            go.transform.rotation = verso.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(verso.normalized, Vector3.up) : Quaternion.identity;
            FigureMissione.Nerina(go.transform, materiali);
            go.AddComponent<LuogoMissione>().Imposta(MissioniDelGioco.Nerina, Raggio(missione, MissioniDelGioco.Nerina));
            go.AddComponent<ParlaCon>().Imposta(MissioniDelGioco.Nerina, MissioniDelGioco.DialogoNerinaTorrani,
                torrani.RaggioParla, gestore, regista);
            LivelliFisici.ImpostaRicorsivo(go, livello);
        }

        /// <summary>
        /// La NavMesh della missione: aree invisibili lungo la via del mercato (stretta per non passare dentro i banchi) e una
        /// grande area sulla piazza, da Bice fino al punto di partenza.
        /// </summary>
        static int CreaNavMesh(Transform genitore, PostiMissioneTorrani posti, ConfigTorrani torrani)
        {
            var gruppo = Gruppo("NavMesh della missione", genitore);
            var lunghezza = Lunghezza(posti.Via);
            var larghezza = Mathf.Max(1.5f, posti.LarghezzaVia - torrani.MargineNavMeshVia);
            for (var distanza = 0f; distanza <= lunghezza; distanza += torrani.LunghezzaAreaNavMesh * 0.5f)
            {
                var punto = PuntoA(posti.Via, distanza, out var avanti);
                Area(gruppo, $"Area del mercato {distanza:0}", punto, avanti, larghezza, torrani.LunghezzaAreaNavMesh);
            }
            var areaPiazza = Piazza(posti, torrani.MargineNavMeshPiazza);
            Area(gruppo, "Area della piazza", areaPiazza.Centro, Vector3.forward, areaPiazza.Larghezza, areaPiazza.Profondita);
            var superficie = gruppo.gameObject.AddComponent<NavMeshSurface>();
            superficie.collectObjects = CollectObjects.Children;
            superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            superficie.layerMask = Physics.DefaultRaycastLayers;
            superficie.BuildNavMesh();
            var dati = superficie.navMeshData ?? throw new InvalidOperationException("NavMesh della missione 6 non costruita: l'area è vuota.");
            AssetGenerati.AssicuraCartella(CartellaNavMesh);
            AssetDatabase.DeleteAsset(PercorsoNavMesh);
            AssetDatabase.CreateAsset(dati, PercorsoNavMesh);
            superficie.navMeshData = dati;
            return NavMesh.CalculateTriangulation().vertices.Length;
        }

        readonly struct AreaPiazza
        {
            public readonly Vector3 Centro;
            public readonly float Larghezza;
            public readonly float Profondita;

            public AreaPiazza(Vector3 centro, float larghezza, float profondita)
            {
                Centro = centro;
                Larghezza = larghezza;
                Profondita = profondita;
            }
        }

        /// <summary>Un rettangolo in pianta che copre partenza, Bice, il canto e il centro della piazza.</summary>
        static AreaPiazza Piazza(PostiMissioneTorrani posti, float margine)
        {
            var punti = new[] { posti.PartenzaLucio, posti.Bice, posti.Canto, posti.CentroPiazza, posti.Folla };
            var minX = punti.Min(p => p.x) - margine;
            var maxX = punti.Max(p => p.x) + margine;
            var minZ = punti.Min(p => p.z) - margine;
            var maxZ = punti.Max(p => p.z) + margine;
            return new AreaPiazza(new Vector3((minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f), maxX - minX, maxZ - minZ);
        }

        static void Area(Transform genitore, string nome, Vector3 centro, Vector3 avanti, float larghezza, float lunghezza)
        {
            var area = Gruppo(nome, genitore);
            area.position = new Vector3(centro.x, -SpessoreAreaNavMesh * 0.5f, centro.z);
            area.rotation = Quaternion.LookRotation(new Vector3(avanti.x, 0f, avanti.z), Vector3.up);
            area.gameObject.AddComponent<BoxCollider>().size = new Vector3(larghezza, SpessoreAreaNavMesh, lunghezza);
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
                .Select(percorso => AssetDatabase.LoadAssetAtPath<TextAsset>(percorso))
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

        static TappaRonda TappaDi(Vector3 posizione, float imbardata, float sosta) => new()
        {
            Posizione = posizione, Sosta = sosta, Orienta = true, Imbardata = imbardata,
        };

        static float Imbardata(Vector3 direzione) =>
            direzione.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(direzione, Vector3.up).eulerAngles.y : 0f;

        static float Imbardata(Vector3 da, Vector3 a) => Imbardata(a - da);

        static float InPianta(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        static CostruttorePopolano.Aspetto Aspetto(System.Random caso) => new(
            1.6f + 0.1f * (float)(caso.NextDouble() * 2.0 - 1.0), caso.NextDouble() < 0.5,
            caso.Next(MaterialiPalestra.VestiPopolani.Length), caso.Next(MaterialiPalestra.BerrettePopolani.Length),
            (float)caso.NextDouble());

        static float Lunghezza(Vector3[] via)
        {
            var lunghezza = 0f;
            for (var i = 1; i < via.Length; i++) lunghezza += Vector3.Distance(via[i - 1], via[i]);
            return lunghezza;
        }

        /// <summary>Il punto a una distanza lungo la via, con la direzione del tratto.</summary>
        static Vector3 PuntoA(Vector3[] via, float distanza, out Vector3 avanti)
        {
            avanti = Vector3.forward;
            if (via == null || via.Length < 2) return via != null && via.Length == 1 ? via[0] : Vector3.zero;
            var restante = Mathf.Max(0f, distanza);
            for (var i = 1; i < via.Length; i++)
            {
                var tratto = Vector3.Distance(via[i - 1], via[i]);
                if (tratto < 1e-5f) continue;
                avanti = (via[i] - via[i - 1]) / tratto;
                if (restante <= tratto) return via[i - 1] + avanti * restante;
                restante -= tratto;
            }
            avanti = (via[^1] - via[^2]).normalized;
            return via[^1];
        }
    }
}
