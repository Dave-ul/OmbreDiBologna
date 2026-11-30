using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Prove in Play mode della missione 1 in Bologna 1506, come <see cref="ProvaBologna"/> e <see cref="ProvaGuardie"/>: l'Editor
    /// in batchmode apre la scena, entra in Play e il banco muove Lucio a teletrasporti (<see cref="ControlloreLucio.PortaA"/>),
    /// non con la tastiera, e scrive una riga ogni 0,25 s. Prove: missione-bando (ai bandi, ascolto, pedinamento di ser Anselmo
    /// restando fuori dalla vista delle guardie, tetti dei tintori, Nerina: deve riuscire, con la foto dell'HUD durante il Segui),
    /// missione-avvistato (si mette davanti a una guardia durante il Segui: fallisce, foto del messaggio, poi Riprova dal Segui),
    /// missione-perso (resta ai bandi: BersaglioPerso), missione-fuga (riprende dal Fuggi: le guardie passano in caccia e si
    /// completa salendo sui tetti) e missione-salvataggio (dopo l'Ascolta il salvataggio.json ha id e indice, e rientrando in
    /// Play la missione riparte da lì). Si lancia con:
    /// Unity -batchmode -projectPath . -executeMethod OmbreDiBologna.Editor.ProvaMissione.DaRigaDiComando
    /// -prova &lt;nome&gt; -uscita &lt;file&gt; [-cartella-dati &lt;cartella&gt;] [-foto &lt;cartella&gt;].
    /// </summary>
    [InitializeOnLoad]
    public static class ProvaMissione
    {
        const string ChiaveProva = "OmbreDiBologna.ProvaMissione";
        const string ChiaveUscita = "OmbreDiBologna.ProvaMissione.Uscita";
        const string ChiaveFine = "OmbreDiBologna.ProvaMissione.Fine";
        const string ChiaveFase = "OmbreDiBologna.ProvaMissione.Fase";
        const string ChiaveRiavviato = "OmbreDiBologna.ProvaMissione.Riavviato";
        const string ChiaveSalvataggioOk = "OmbreDiBologna.ProvaMissione.SalvataggioOk";
        const string ChiaveSalvataggioLetto = "OmbreDiBologna.ProvaMissione.SalvataggioLetto";
        const string ChiaveEsito = "OmbreDiBologna.ProvaMissione.Esito";

        const string Bando = "missione-bando";
        const string Avvistato = "missione-avvistato";
        const string Perso = "missione-perso";
        const string Fuga = "missione-fuga";
        const string Salvataggio = "missione-salvataggio";

        const float Passo = 0.25f;
        const float PassoFotogramma = 1f / 60f;
        /// <summary>Sotto la soglia dei testimoni di ConfigMissioni (0,25): un posto così non fa scattare l'Avvistato.</summary>
        const float VisibilitaSicura = 0.2f;
        const float DistanzaPedinamento = 19.5f;
        const float TempoAiBandi = 0.5f;
        const float TempoPrimaDellaFoto = 2f;
        const float TempoPrimaDellaRiprova = 1.5f;
        const float TempoDellaVerifica = 1.5f;
        const float RaggioAscolto = 3.5f;
        const float RaggioSegui = 20f;
        const int IndiceAscolta = 1;
        const int IndiceSegui = 2;
        const int IndiceFuggi = 3;
        const int IndiceNerina = 4;
        const int IndiceParlaNerina = 5;
        const string IdMissione = "il-bando";
        const string SottotitoliSpenti = "dialogo-sottotitoli-spenti";
        /// <summary>Secondi tra una battuta saltata con E e la successiva: il testo resta leggibile e la prova non si ferma.</summary>
        const float PassoTraBattute = 0.6f;
        /// <summary>Secondi da aspettare prima di fotografare una battuta o le scelte: l'HUD si disegna a fine fotogramma.</summary>
        const float PassoFotografia = 0.3f;

        sealed class Prova
        {
            public float Durata;
            public string Descrizione;
            public bool FotoHud;
        }

        static readonly Dictionary<string, Prova> Programmi = new()
        {
            [Bando] = new Prova
            {
                Durata = 120f, FotoHud = true,
                Descrizione = "ai bandi, ascolto, pedinamento nascosto di ser Anselmo, tetti dei tintori e Nerina: deve riuscire",
            },
            [Avvistato] = new Prova
            {
                Durata = 60f, FotoHud = true,
                Descrizione = "durante il Segui si mette davanti a una guardia, fallisce, poi Riprova dal Segui",
            },
            [Perso] = new Prova
            {
                Durata = 60f,
                Descrizione = "resta ai bandi mentre ser Anselmo se ne va: BersaglioPerso",
            },
            [Fuga] = new Prova
            {
                Durata = 60f,
                Descrizione = "riprende dal Fuggi: le guardie vanno in caccia e Lucio completa sui tetti",
            },
            [Salvataggio] = new Prova
            {
                Durata = 40f,
                Descrizione = "dopo l'Ascolta il salvataggio ha id e indice, e rientrando in Play si riparte da lì",
            },
        [SottotitoliSpenti] = new Prova
        {
            Durata = 120f, FotoHud = true,
            Descrizione = "sottotitoli spenti: il bando avanza senza mostrarsi, scelte di Nerina visibili, missione riuscita",
        },
        };

        sealed class Sessione
        {
            public bool AiBandi;
            public bool AiTetti;
            public bool DaNerina;
            public bool FotoFatta;
            public bool SottotitoliSpentiImpostati;
            public bool BandoMostrato;
            public bool ScelteMostrate;
            public bool Ripreso;
            public bool Riprovato;
            public bool FaseDue;
            public bool Chiusa;
            public bool ScrittoSalvataggio;
            public float ProssimoRiparo;
            public float InizioSegui = -1f;
            public float TempoFallimento = -1f;
            public float TempoRiprova = -1f;
            public int Indice;
            public int IndiceRiprova = -1;
            public StatoMissione StatoRiprova = StatoMissione.InCorso;
            public string TestoRiprova = "";
            public CondizioneFallimento Motivo = CondizioneFallimento.Nessuna;
            public int InCacciaAllInizio;
            public bool AllarmeAllInizio;
            public bool CompletatoAlLuogo;
            public bool SalvataggioLetto;
            public bool SalvataggioOk;
            public bool FotoBando;
            public bool FotoScelte;
            public float InizioDialogoBando = -1f;
            public float InizioScelte = -1f;
            public float ProssimoSalto;
            public string Salvataggio = "";
            public int IndiceRipreso = -1;
            public StatoMissione StatoRipreso = StatoMissione.InCorso;
            public string TestoRipreso = "";
        }

        static readonly List<string> righe = new();
        static Sessione s;
        static float inizio = -1f;
        static float prossimaRiga;
        static LuogoMissione bandi;
        static LuogoMissione tetti;
        static LuogoMissione nerina;
        static PersonaggioMissione anselmo;
        static RegistaDialoghi regista;
        static Keyboard tastiera;
        static bool premiE;
        static bool premiUno;
        static bool fotoDialoghi;

        static ProvaMissione()
        {
            if (SessionState.GetBool(ChiaveFine, false))
            {
                var codice = SessionState.GetInt(ChiaveEsito, 0);
                EditorApplication.delayCall += () => EditorApplication.Exit(codice);
                return;
            }
            if (string.IsNullOrEmpty(SessionState.GetString(ChiaveProva, ""))) return;
            EditorApplication.update += Aggiorna;
        }

        public static void DaRigaDiComando()
        {
            try
            {
                var argomenti = Environment.GetCommandLineArgs();
                var prova = Valore(argomenti, "-prova") ?? throw new ArgumentException("manca -prova <nome>");
                var uscita = Valore(argomenti, "-uscita") ?? throw new ArgumentException("manca -uscita <file>");
                if (!Programmi.TryGetValue(prova, out var programma))
                    throw new ArgumentException($"prova \"{prova}\" sconosciuta: {string.Join(", ", Programmi.Keys)}");
                if (prova == Salvataggio && !argomenti.Contains(PercorsiDati.ArgomentoCartella))
                    throw new ArgumentException($"{Salvataggio} vuole {PercorsiDati.ArgomentoCartella} <cartella temporanea>");
                // Mai la cartella dei dati vera: una partita lasciata lì farebbe ripartire la missione da metà prova.
                if (!argomenti.Contains(PercorsiDati.ArgomentoCartella))
                    PercorsiDati.Cartella = Path.Combine(Path.GetTempPath(), "ombre-prove-missioni", prova);
                Directory.CreateDirectory(PercorsiDati.Cartella);
                if (prova == Salvataggio) EliminaSalvataggio();
                ProvaGuardie.ImpostaCartellaFoto(Valore(argomenti, "-foto"));
                EditorSceneManager.OpenScene(CostruttoreBologna.PercorsoScena, OpenSceneMode.Single);
                var lucio = Object.FindAnyObjectByType<ControlloreLucio>() ?? throw new InvalidOperationException("Lucio non c'è nella scena");
                File.WriteAllText(uscita, $"prova {prova}: {programma.Descrizione}; partenza {F(lucio.transform.position)}, " +
                                          $"dati {PercorsiDati.Cartella}\n");
                SessionState.SetInt(ChiaveFase, 1);
                SessionState.SetBool(ChiaveRiavviato, false);
                SessionState.SetString(ChiaveProva, prova);
                SessionState.SetString(ChiaveUscita, uscita);
                EditorApplication.isPlaying = true;
            }
            catch (Exception errore)
            {
                Debug.LogException(errore);
                EditorApplication.Exit(1);
            }
        }

        static void EliminaSalvataggio()
        {
            foreach (var suffisso in new[] { "", FileJson.SuffissoRotto, FileJson.SuffissoVecchio })
            {
                var file = PercorsiDati.Salvataggio + suffisso;
                if (File.Exists(file)) File.Delete(file);
            }
        }

        static string Valore(string[] argomenti, string nome)
        {
            var i = Array.IndexOf(argomenti, nome);
            return i >= 0 && i + 1 < argomenti.Length ? argomenti[i + 1] : null;
        }

        static void Aggiorna()
        {
            var prova = SessionState.GetString(ChiaveProva, "");
            if (string.IsNullOrEmpty(prova)) return;
            if (!EditorApplication.isPlaying)
            {
                RiavviaSeServe(prova);
                return;
            }
            var lucio = Object.FindAnyObjectByType<ControlloreLucio>();
            var gestore = Object.FindAnyObjectByType<GestoreMissione>();
            if (lucio == null || gestore == null || gestore.Avanzamento == null) return;
            if (inizio < 0f) Inizia(prova, gestore);
            var t = Time.time - inizio;
            EditorApplication.QueuePlayerLoopUpdate();
            Esegui(prova, t, lucio, gestore);
            Registra(t, lucio, gestore);
            if (prova == Salvataggio && SessionState.GetInt(ChiaveFase, 0) == 1 && s.ScrittoSalvataggio && !s.Chiusa)
            {
                s.Chiusa = true;
                ConcludiFase($"salvataggio {s.Salvataggio}", s.SalvataggioOk);
                return;
            }
            if (!Fine(prova, t, gestore, out var ok, out var messaggio)) return;
            Concludi(ok, messaggio);
        }

        /// <summary>Dopo l'Ascolta la prova del salvataggio esce dal Play e ci rientra: la missione deve riprendere dal file.</summary>
        static void RiavviaSeServe(string prova)
        {
            if (prova != Salvataggio || SessionState.GetInt(ChiaveFase, 0) != 2 || SessionState.GetBool(ChiaveRiavviato, false)) return;
            SessionState.SetBool(ChiaveRiavviato, true);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        static void Inizia(string prova, GestoreMissione gestore)
        {
            Time.captureDeltaTime = PassoFotogramma;
            inizio = Time.time;
            prossimaRiga = 0f;
            s = new Sessione { FaseDue = SessionState.GetInt(ChiaveFase, 0) == 2 };
            bandi = Luogo(MissioniDelGioco.BandiPiazzaMaggiore);
            tetti = Luogo(MissioniDelGioco.TettiTintori);
            nerina = Luogo(MissioniDelGioco.Nerina);
            anselmo = Personaggio(MissioniDelGioco.SerAnselmo);
            // Ogni prova comincia dalla prima riga della missione: nessuna riprende da un salvataggio dimenticato.
            // Solo la prova del salvataggio legge il file, e la sua seconda fase deve riprenderlo davvero.
            if (prova != Salvataggio) gestore.UsaSalvataggio(new SalvataggioVuoto());
            if (prova != Salvataggio || !s.FaseDue) gestore.Avvia();
            righe.Add(string.Format(CultureInfo.InvariantCulture, "--- {0}: {1}; dati {2}", prova, Programmi[prova].Descrizione,
                PercorsiDati.Cartella));
            regista = Object.FindAnyObjectByType<RegistaDialoghi>();
            // Imposta sottotitoli spenti per la prova dialogo-sottotitoli-spenti
            if (prova == SottotitoliSpenti)
            {
                var hud = Object.FindAnyObjectByType<HudLucio>();
                if (hud != null) hud.SottotitoliAttivi = false;
            }
            fotoDialoghi = prova == Bando && Programmi[prova].FotoHud;
            premiE = false;
            premiUno = false;
            PreparaTastiera();
            if (Programmi[prova].FotoHud) ProvaGuardie.PreparaHudProva();
        }

        static void Esegui(string prova, float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (prova == Bando) EseguiBando(t, lucio, gestore);
            else if (prova == Avvistato) EseguiAvvistato(t, lucio, gestore);
            else if (prova == Perso) EseguiPerso(t, lucio, gestore);
            else if (prova == Fuga) EseguiFuga(t, lucio, gestore);
            else if (prova == Salvataggio) EseguiSalvataggio(t, lucio, gestore);
            else if (prova == SottotitoliSpenti) EseguiSottotitoliSpenti(t, lucio, gestore);
        }

        /// <summary>
        /// Il primo tratto comune: si aspetta sul tetto che le guardie girino altrove, si va al posto nascosto più vicino ai bandi,
        /// poi si resta nascosti lì finché l'Ascolta non è finito. Se non c'è un posto nascosto si aspetta: l'Allarme fallirebbe la tappa.
        /// </summary>
        static bool AiBandiEAscolto(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            GuidaDialogo(t, gestore);
            if (bandi == null) return false;
            if (!s.AiBandi)
            {
                if (t < TempoAiBandi) return false;
                var posto = PostoNasco(bandi.Posizione, 4.5f, lucio, out var visibilita, bandi.transform.forward);
                if (visibilita >= VisibilitaSicura) return false;   // aspetta sul tetto che le guardie guardino altrove
                s.AiBandi = true;
                Porta(lucio, posto, Imbardata(posto, bandi.Posizione));
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} ai bandi, il posto nascosto vede {1:0.00}", t, visibilita));
            }
            if (gestore.IndiceObiettivo != IndiceAscolta) return gestore.IndiceObiettivo > IndiceAscolta;
            // Resta nascosto: appena una guardia lo vede si sposta sul posto nascosto più vicino, senza aspettare il giro dopo.
            if (VistoOra(lucio) < VisibilitaSicura) return false;
            var rifugio = PostoNasco(bandi.Posizione, RaggioAscolto, lucio, out var visto, bandi.transform.forward);
            if (visto >= VisibilitaSicura) return false;
            Porta(lucio, rifugio, Imbardata(rifugio, bandi.Posizione));
            return false;
        }

        static void EseguiBando(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (!AiBandiEAscolto(t, lucio, gestore)) return;
            if (gestore.IndiceObiettivo == IndiceSegui)
            {
                Pedina(lucio);
                if (!s.FotoFatta && s.InizioSegui >= 0f && t - s.InizioSegui >= TempoPrimaDellaFoto)
                {
                    s.FotoFatta = true;
                    righe.Add(ProvaGuardie.FotografiaHudProva(Bando, 1));
                }
                return;
            }
            if (gestore.IndiceObiettivo == IndiceFuggi) VaiAiTetti(lucio);
            else if (gestore.IndiceObiettivo >= IndiceNerina) VaiDaNerina(lucio);
        }

        static void EseguiAvvistato(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (gestore.Stato == StatoMissione.Fallita)
            {
                if (s.TempoFallimento < 0f)
                {
                    s.TempoFallimento = t;
                    s.Motivo = gestore.Motivo;
                    righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} FALLITA motivo {1} messaggio HUD \"{2}\"",
                        t, gestore.Motivo, MessaggioHud()));
                    s.FotoFatta = true;
                    righe.Add(ProvaGuardie.FotografiaHudProva(Avvistato, 1));
                }
                if (!s.Riprovato && t - s.TempoFallimento >= TempoPrimaDellaRiprova) Riprova(lucio, gestore, t);
                return;
            }
            if (!AiBandiEAscolto(t, lucio, gestore)) return;
            if (gestore.IndiceObiettivo != IndiceSegui || s.TempoFallimento >= 0f) return;
            var guardia = Guardia.Attive.OrderBy(g => InPianta(g.transform.position, lucio.transform.position)).FirstOrDefault();
            // Una guardia vale solo se, andandole davanti, Lucio resta dentro il raggio del Segui: le ronde stanno lontane dal
            // cammino di ser Anselmo (servono all'ascolto), quindi spesso nessuna ci arriva.
            if (guardia != null && InPianta(guardia.transform.position, anselmo.Posizione) <= RaggioSegui - 4f)
            {
                var davanti = guardia.transform.position + guardia.transform.forward * 3f;
                davanti.y = 0f;
                Porta(lucio, davanti, Imbardata(davanti, guardia.transform.position));
                return;
            }
            // Altrimenti lo vede ser Anselmo stesso: per la regola basta che qualcuno lo veda (Avvistato).
            if (anselmo == null) return;
            var incontro = anselmo.transform.position + anselmo.transform.forward * 3f;
            incontro.y = 0f;
            Porta(lucio, incontro, Imbardata(incontro, anselmo.transform.position));
        }

        static void Riprova(ControlloreLucio lucio, GestoreMissione gestore, float t)
        {
            if (bandi != null) Porta(lucio, PostoNasco(bandi.Posizione, 12f, lucio, out _));
            s.Riprovato = true;
            s.TempoRiprova = t;
            var riuscito = gestore.Riprova();
            s.IndiceRiprova = gestore.IndiceObiettivo;
            s.StatoRiprova = gestore.Stato;
            s.TestoRiprova = gestore.TestoObiettivo;
            righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} Riprova {1}: indice {2} stato {3} obiettivo \"{4}\"",
                t, riuscito, s.IndiceRiprova, s.StatoRiprova, s.TestoRiprova));
        }

        static void EseguiPerso(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (!AiBandiEAscolto(t, lucio, gestore)) return;
            if (gestore.IndiceObiettivo != IndiceSegui || bandi == null || t < s.ProssimoRiparo) return;
            s.ProssimoRiparo = t + 0.5f;
            var posto = PostoNasco(bandi.Posizione, RaggioAscolto, lucio, out _);
            Porta(lucio, posto, Imbardata(posto, bandi.Posizione));
        }

        static void EseguiFuga(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            // Dopo l'arrivo da Nerina c'è il Parla (5.4): E e la prima scelta come nella prova del bando.
            GuidaDialogo(t, gestore);
            if (!s.Ripreso)
            {
                s.Ripreso = true;
                var riuscito = gestore.Riprendi(IndiceFuggi);
                s.InCacciaAllInizio = Guardia.Attive.Count(g => g.Stato == StatoGuardia.InCaccia);
                s.AllarmeAllInizio = CacciaInCorso();
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.00} ripresa dal Fuggi {1}: guardie in caccia {2}, allarme {3}, distanza dai tetti {4:0.0} m",
                    t, riuscito, s.InCacciaAllInizio, s.AllarmeAllInizio,
                    tetti == null ? -1f : InPianta(lucio.transform.position, tetti.Posizione)));
            }
            // La caccia comune si apre in LateUpdate, dopo le guardie: al primo fotogramma non è ancora in corso.
            if (!s.AllarmeAllInizio && t <= TempoDellaVerifica && t >= 0.1f && CacciaInCorso())
            {
                s.AllarmeAllInizio = true;
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} caccia comune in corso (allarme True)", t));
            }
            if (t >= 1.5f) VaiAiTetti(lucio);
            if (gestore.IndiceObiettivo >= IndiceNerina) VaiDaNerina(lucio);
        }

        static void EseguiSalvataggio(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (SessionState.GetInt(ChiaveFase, 0) == 2)
            {
                if (s.FaseDue) return;
                s.FaseDue = true;
                s.IndiceRipreso = gestore.IndiceObiettivo;
                s.StatoRipreso = gestore.Stato;
                s.TestoRipreso = gestore.TestoObiettivo;
                s.SalvataggioOk = SessionState.GetBool(ChiaveSalvataggioOk, false);
                s.SalvataggioLetto = s.SalvataggioOk;
                s.Salvataggio = SessionState.GetString(ChiaveSalvataggioLetto, "");
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} dopo il rientro in Play: indice {1} stato {2} obiettivo \"{3}\"",
                    t, s.IndiceRipreso, s.StatoRipreso, s.TestoRipreso));
                return;
            }
            if (!AiBandiEAscolto(t, lucio, gestore) || s.ScrittoSalvataggio) return;
            s.ScrittoSalvataggio = true;
            var file = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi"));
            var letto = file.Carica(out var dati);
            s.SalvataggioLetto = true;
            s.SalvataggioOk = letto && dati != null && dati.MissioneId == IdMissione && dati.IndiceObiettivo == IndiceSegui;
            s.Salvataggio = letto
                ? $"id {dati.MissioneId} indice {dati.IndiceObiettivo} (atteso {IdMissione}, {IndiceSegui}) in {file.Percorso}"
                : $"assente o illeggibile in {file.Percorso}";
            SessionState.SetBool(ChiaveSalvataggioOk, s.SalvataggioOk);
            SessionState.SetString(ChiaveSalvataggioLetto, s.Salvataggio);
            SessionState.SetInt(ChiaveFase, 2);
            righe.Add($"t {t:0.00} salvataggio: {s.Salvataggio}");
        }


        static void EseguiSottotitoliSpenti(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            // Imposta i sottotitoli spenti per questa prova
            var hud = Object.FindAnyObjectByType<HudLucio>();
            if (hud != null && !s.SottotitoliSpentiImpostati)
            {
                s.SottotitoliSpentiImpostati = true;
                hud.SottotitoliAttivi = false;
                righe.Add($"t {t:0.00} sottotitoli spenti attivati");
            }
            // Il bando non deve mai comparire; le scelte di Nerina sì.
            if (hud != null && hud.BattutaVisibile && regista != null && regista.InCorso && regista.Corrente.HasValue)
            {
                if (gestore.IndiceObiettivo == IndiceAscolta) s.BandoMostrato = true;
                if (regista.Corrente.Value.Scelte.Count > 0) s.ScelteMostrate = true;
            }
            // Usa la logica del bando per il resto
            if (!AiBandiEAscolto(t, lucio, gestore)) return;
            if (gestore.IndiceObiettivo == IndiceSegui)
            {
                Pedina(lucio);
                if (!s.FotoFatta && s.InizioSegui >= 0f && t - s.InizioSegui >= TempoPrimaDellaFoto)
                {
                    s.FotoFatta = true;
                    righe.Add(ProvaGuardie.FotografiaHudProva("dialogo-bando", 1));
                }
                return;
            }
            if (gestore.IndiceObiettivo == IndiceFuggi) VaiAiTetti(lucio);
            else if (gestore.IndiceObiettivo >= IndiceNerina) VaiDaNerina(lucio);
        }

        static void Pedina(ControlloreLucio lucio)
        {
            if (anselmo == null)
            {
                anselmo = Personaggio(MissioniDelGioco.SerAnselmo);
                if (anselmo == null) return;
            }
            var posto = Pedinamento(lucio, anselmo);
            Porta(lucio, posto, Imbardata(posto, anselmo.Posizione));
        }

        static void VaiAiTetti(ControlloreLucio lucio)
        {
            if (tetti == null || s.AiTetti) return;
            s.AiTetti = true;
            Porta(lucio, tetti.Posizione);
            righe.Add($"t {Time.time - inizio:0.00} ai tetti dei tintori {F(tetti.Posizione)}");
        }

        static void VaiDaNerina(ControlloreLucio lucio)
        {
            if (nerina == null || s.DaNerina) return;
            s.DaNerina = true;
            Porta(lucio, nerina.Posizione);
        }

        /// <summary>
        /// Il punto meno visto attorno a <paramref name="centro"/>, entro il raggio dato: cono, distanza e raggi verso il corpo,
        /// quindi anche una colonna del portico vale come nascondiglio. <paramref name="visibilita"/> è quella che resta.
        /// </summary>
        static Vector3 PostoNasco(Vector3 centro, float raggio, ControlloreLucio lucio, out float visibilita, Vector3 verso = default)
        {
            var migliore = centro;
            var minima = float.MaxValue;
            for (var anello = 0; anello < 3; anello++)
            {
                var distanza = raggio * anello / 2f;
                for (var i = 0; i < 16; i++)
                {
                    var punto = centro + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * distanza;
                    punto.y = 0f;
                    // Solo davanti al cartello (il portico scoperto): di dietro ci sono i muri del palazzo, non un nascondiglio.
                    if (verso != Vector3.zero && Vector3.Dot(punto - centro, verso) < 0f) continue;
                    if (!Libero(punto)) continue;
                    var vista = Nascondiglio.Cerca(punto) != TipoNascondiglio.Nessuno ? 0f : VisibilitaPrevista(punto, lucio);
                    if (vista >= minima) continue;
                    minima = vista;
                    migliore = punto;
                }
            }
            visibilita = minima == float.MaxValue ? 1f : minima;
            return migliore;
        }

        /// <summary>Dietro ser Anselmo, a 10-18 m, nel punto che le guardie vedrebbero meno: il pedinamento della prova.</summary>
        static Vector3 Pedinamento(ControlloreLucio lucio, PersonaggioMissione bersaglio)
        {
            var centro = bersaglio.Posizione;
            var avanti = bersaglio.transform.forward;
            var migliore = lucio.transform.position;
            var minima = float.MaxValue;
            foreach (var raggio in new[] { 10f, 14f, 18f })
                for (var i = -3; i <= 3; i++)
                {
                    var direzione = Quaternion.Euler(0f, 180f + i * 20f, 0f) * avanti;
                    var punto = centro + new Vector3(direzione.x, 0f, direzione.z) * raggio;
                    punto.y = 0f;
                    if (InPianta(punto, centro) > DistanzaPedinamento || !Libero(punto)) continue;
                    var visibilita = VisibilitaPrevista(punto, lucio);
                    if (visibilita >= minima) continue;
                    minima = visibilita;
                    migliore = punto;
                }
            return migliore;
        }

        /// <summary>Quanto lo vedono adesso: la previsione dei coni e l'ultima visibilità vera delle guardie.</summary>
        static float VistoOra(ControlloreLucio lucio)
        {
            if (lucio.Nascosto) return 0f;
            var visto = VisibilitaPrevista(lucio.transform.position, lucio);
            foreach (var guardia in Guardia.Attive)
                if (guardia != null) visto = Mathf.Max(visto, guardia.UltimaVisibilita);
            return visto;
        }

        /// <summary>La visibilità che le guardie avrebbero di Lucio lì, con i raggi verso il corpo: la stessa regola di Guardia.</summary>
        static float VisibilitaPrevista(Vector3 piedi, ControlloreLucio lucio)
        {
            var massima = 0f;
            foreach (var guardia in Guardia.Attive)
            {
                if (guardia == null || guardia.Config == null || guardia.Accecata) continue;
                var config = guardia.Config;
                var occhi = guardia.transform.position + Vector3.up * config.AltezzaOcchi;
                var busto = piedi + Vector3.up * (lucio.AltezzaCorpo * 0.5f);
                var attenta = guardia.Stato >= StatoGuardia.InAllerta;
                if (CampoVisivo.Visibilita(occhi, guardia.transform.forward, busto, 1f, false, attenta, config) <= 0f) continue;
                var visibilita = CampoVisivo.Visibilita(occhi, guardia.transform.forward, busto,
                    ParteScoperta(occhi, piedi, lucio.AltezzaCorpo, config), false, attenta, config);
                if (visibilita > massima) massima = visibilita;
            }
            return massima;
        }

        /// <summary>La frazione dei punti del corpo di Lucio che nessun muro copre, con la maschera delle guardie.</summary>
        static float ParteScoperta(Vector3 occhi, Vector3 piedi, float altezza, ConfigGuardie config)
        {
            var punti = config.PuntiDelCorpo;
            if (punti == null || punti.Length == 0) return 1f;
            var maschera = Physics.DefaultRaycastLayers & ~LayerMask.GetMask(LivelliGioco.Giocatore, LivelliGioco.Guardie, LivelliGioco.Folla);
            var scoperti = 0;
            foreach (var frazione in punti)
                if (!Physics.Linecast(occhi, piedi + Vector3.up * (altezza * frazione), maschera, QueryTriggerInteraction.Ignore)) scoperti++;
            return (float)scoperti / punti.Length;
        }

        static bool Libero(Vector3 piedi) => !Physics.CheckSphere(piedi + Vector3.up * 0.9f, 0.45f, ~0, QueryTriggerInteraction.Ignore);

        static void Registra(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (gestore.IndiceObiettivo != s.Indice)
            {
                s.Indice = gestore.IndiceObiettivo;
                if (s.Indice == IndiceSegui) s.InizioSegui = t;
                if (s.Indice >= IndiceNerina && tetti != null)
                    s.CompletatoAlLuogo = InPianta(lucio.transform.position, tetti.Posizione) <= RaggioFuggi(gestore);
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} ora l'obiettivo {1}: \"{2}\" (stato {3})",
                    t, s.Indice, gestore.TestoObiettivo, gestore.Stato));
            }
            if (t < prossimaRiga) return;
            prossimaRiga = t + Passo;
            righe.Add(Riga(t, lucio, gestore));
        }

        static string Riga(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            var caccia = Object.FindAnyObjectByType<GestoreCaccia>();
            var interazioni = lucio.TryGetComponent<InterazioniLucio>(out var fatte) ? fatte.Fatte : -1;
            var visibilita = Guardia.Attive.Count == 0 ? 0f : Guardia.Attive.Max(g => g.UltimaVisibilita);
            var inCaccia = Guardia.Attive.Count(g => g.Stato == StatoGuardia.InCaccia);
            return string.Format(CultureInfo.InvariantCulture,
                "t {0:0.00} {1} indice {2} motivo {3} | lucio {4} nascosto {5} copertura {6} visto {7:0.00} in caccia {8} allarme {9}" +
                " sconfitte {19} salute {20:0} terra {21} interazioni {22}" +
                " | anselmo {10} tappa {11} arrivato {12} distanza {13:0.0} | tetti {14:0.0} | hud \"{15}\" \"{16}\" msg \"{17}\"" +
                " | guardie {18}",
                t, gestore.Stato, gestore.IndiceObiettivo, gestore.Motivo, F(lucio.transform.position), lucio.Nascosto, lucio.Copertura,
                visibilita, inCaccia, caccia != null && caccia.Caccia != null && caccia.Caccia.InCorso,
                anselmo == null ? "-" : F(anselmo.Posizione), anselmo?.IndiceTappa ?? -1, anselmo?.Arrivato ?? false,
                anselmo == null ? -1f : InPianta(lucio.transform.position, anselmo.Posizione),
                tetti == null ? -1f : InPianta(lucio.transform.position, tetti.Posizione),
                TestoHud("missione-titolo", ""), TestoHud("missione-obiettivo", ""), MessaggioHud(),
                string.Join("; ", Guardia.Attive.OrderBy(g => g.name, StringComparer.Ordinal).Select(g => string.Format(
                    CultureInfo.InvariantCulture, "{0} {1} sospetto {2:0.00} vede {3:0.00} a {4:0.0}", g.name, g.Stato, g.Sospetto,
                    g.UltimaVisibilita, InPianta(lucio.transform.position, g.transform.position)))), lucio.Sconfitte, lucio.SaluteAttuale,
                lucio.ATerra, interazioni);
        }

        static bool Fine(string prova, float t, GestoreMissione gestore, out bool ok, out string messaggio)
        {
            ok = false;
            messaggio = "";
            var durata = Programmi[prova].Durata;
            if (prova == Bando)
            {
                ok = gestore.Stato == StatoMissione.Riuscita;
                messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}, ultimo obiettivo \"{gestore.TestoObiettivo}\"";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == Avvistato)
            {
                ok = s.Riprovato && s.IndiceRiprova == IndiceSegui && s.StatoRiprova == StatoMissione.InCorso &&
                     s.Motivo is CondizioneFallimento.Avvistato or CondizioneFallimento.Allarme;
                messaggio = $"fallita per {s.Motivo} a t {s.TempoFallimento:0.00}, Riprova a indice {s.IndiceRiprova} " +
                            $"({s.StatoRiprova}), ora {gestore.Stato}/{gestore.Motivo}";
                return s.Riprovato && t - s.TempoRiprova >= TempoDellaVerifica || t >= durata;
            }
            if (prova == Perso)
            {
                ok = gestore.Stato == StatoMissione.Fallita && gestore.Motivo == CondizioneFallimento.BersaglioPerso;
                messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}, ser Anselmo arrivato {anselmo?.Arrivato ?? false}";
                return gestore.Stato == StatoMissione.Fallita || t >= durata;
            }
            if (prova == Fuga)
            {
                ok = gestore.Stato == StatoMissione.Riuscita && s.InCacciaAllInizio > 0 && s.AllarmeAllInizio && s.CompletatoAlLuogo;
                messaggio = $"missione {gestore.Stato}, guardie in caccia all'inizio {s.InCacciaAllInizio}, allarme {s.AllarmeAllInizio}, " +
                            $"completato ai tetti {s.CompletatoAlLuogo}, ultimo obiettivo \"{gestore.TestoObiettivo}\"";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == SottotitoliSpenti)
            {
                ok = gestore.Stato == StatoMissione.Riuscita && !s.BandoMostrato && s.ScelteMostrate;
                messaggio = $"missione {gestore.Stato}, bando mostrato {s.BandoMostrato}, scelte mostrate {s.ScelteMostrate}";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            ok = s.SalvataggioOk && s.SalvataggioLetto && s.IndiceRipreso == IndiceSegui && s.StatoRipreso == StatoMissione.InCorso;
            messaggio = $"salvataggio {s.Salvataggio}; dopo il rientro indice {s.IndiceRipreso} stato {s.StatoRipreso} " +
                        $"obiettivo \"{s.TestoRipreso}\"";
            return s.FaseDue && t >= 1f || t >= durata;
        }

        static string MessaggioHud() => TestoHud("missione-messaggio", "-");

        static string TestoHud(string nome, string predefinito)
        {
            var hud = Object.FindAnyObjectByType<HudLucio>();
            var radice = hud != null ? hud.GetComponent<UIDocument>()?.rootVisualElement : null;
            var etichetta = radice != null ? radice.Q<Label>(nome) : null;
            return etichetta != null ? etichetta.text : predefinito;
        }

        static bool CacciaInCorso()
        {
            var caccia = Object.FindAnyObjectByType<GestoreCaccia>();
            return caccia != null && caccia.Caccia != null && caccia.Caccia.InCorso;
        }

        /// <summary>Il raggio del luogo di fuga, dai dati della missione (non un numero copiato qui).</summary>
        static float RaggioFuggi(GestoreMissione gestore)
        {
            var obiettivi = gestore.Avanzamento.Missione.Obiettivi;
            return obiettivi != null && IndiceFuggi < obiettivi.Count ? obiettivi[IndiceFuggi].Raggio : 0f;
        }

        static LuogoMissione Luogo(string id) =>
            Object.FindObjectsByType<LuogoMissione>(FindObjectsSortMode.None).FirstOrDefault(l => l.Id == id);

        static PersonaggioMissione Personaggio(string id) =>
            Object.FindObjectsByType<PersonaggioMissione>(FindObjectsSortMode.None).FirstOrDefault(p => p.Id == id);

        static float InPianta(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        static void Porta(ControlloreLucio lucio, Vector3 piedi, float imbardata = 0f) =>
            lucio.PortaA(new Vector3(piedi.x, piedi.y, piedi.z), imbardata);

        static float Imbardata(Vector3 da, Vector3 a) => Mathf.Atan2(a.x - da.x, a.z - da.z) * Mathf.Rad2Deg;

        static void ConcludiFase(string messaggio, bool ok)
        {
            righe.Add($"fase 1 finita {(ok ? "ok" : "no")}: {messaggio}; ora esco dal Play e ci rientro");
            File.AppendAllLines(SessionState.GetString(ChiaveUscita, ""), righe);
            righe.Clear();
            EditorApplication.update -= Aggiorna;
            EditorApplication.isPlaying = false;
        }

        static void Concludi(bool ok, string messaggio)
        {
            InputSystem.onBeforeUpdate -= PremiTasti;
            righe.Add($"ESITO {(ok ? "ok" : "no")}: {messaggio}");
            File.AppendAllLines(SessionState.GetString(ChiaveUscita, ""), righe);
            righe.Clear();
            ProvaGuardie.ChiudiHudProva();
            EditorApplication.update -= Aggiorna;
            SessionState.EraseString(ChiaveProva);
            SessionState.EraseInt(ChiaveFase);
            SessionState.EraseBool(ChiaveRiavviato);
            SessionState.EraseBool(ChiaveSalvataggioOk);
            SessionState.EraseString(ChiaveSalvataggioLetto);
            SessionState.SetBool(ChiaveFine, true);
            SessionState.SetInt(ChiaveEsito, ok ? 0 : 1);
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>
        /// Manda avanti i dialoghi come farebbe un giocatore: E salta le battute senza scelte (una ogni <see cref="PassoTraBattute"/>
        /// secondi, così restano leggibili) e 1 sceglie. All'obiettivo Parla preme E sulla figura finché il dialogo non parte.
        /// </summary>
        static void GuidaDialogo(float t, GestoreMissione gestore)
        {
            if (regista == null) return;
            if (!regista.InCorso)
            {
                if (gestore.IndiceObiettivo == IndiceParlaNerina && t >= s.ProssimoSalto)
                {
                    s.ProssimoSalto = t + PassoTraBattute;
                    premiE = true;
                }
                return;
            }
            var corrente = regista.Corrente;
            if (!corrente.HasValue) return;
            var ascolta = gestore.IndiceObiettivo == IndiceAscolta;
            if (fotoDialoghi)
            {
                if (ascolta && s.InizioDialogoBando < 0f) s.InizioDialogoBando = t;
                if (ascolta && !s.FotoBando && t - s.InizioDialogoBando >= PassoFotografia)
                {
                    s.FotoBando = true;
                    righe.Add(ProvaGuardie.FotografiaHudProva("dialogo-bando", 1));
                }
                var scelte = corrente.Value.Scelte.Count > 0;
                if (scelte && s.InizioScelte < 0f) s.InizioScelte = t;
                if (scelte && !s.FotoScelte && t - s.InizioScelte >= PassoFotografia)
                {
                    s.FotoScelte = true;
                    righe.Add(ProvaGuardie.FotografiaHudProva("dialogo-nerina-scelte", 1));
                }
            }
            if (corrente.Value.Scelte.Count > 0) premiUno = true;
            else if (t >= s.ProssimoSalto)
            {
                s.ProssimoSalto = t + PassoTraBattute;
                premiE = true;
            }
        }

        /// <summary>
        /// I tasti entrano nell'aggiornamento dell'Input System del gioco: quelli accodati dall'aggiornamento dell'Editor
        /// finiscono nei buffer dell'Editor e il gioco non li vede (la stessa trappola di ProvaBologna).
        /// </summary>
        static void PreparaTastiera()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            tastiera = InputSystem.AddDevice<Keyboard>("Tastiera di prova");
            InputSystem.onBeforeUpdate += PremiTasti;
        }

        static void PremiTasti()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic || tastiera == null) return;
            var tasti = new List<Key>();
            if (premiE)
            {
                tasti.Add(Key.E);
                premiE = false;
            }
            if (premiUno)
            {
                tasti.Add(Key.Digit1);
                premiUno = false;
            }
            InputSystem.QueueStateEvent(tastiera, new KeyboardState(tasti.ToArray()));
        }

        static string F(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:0.00}, {1:0.00}, {2:0.00})", v.x, v.y, v.z);
    }
}
