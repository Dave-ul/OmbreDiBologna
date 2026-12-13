using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il menu principale: la pianta antica velata come sfondo, "Ombre di Bologna" con il capolettera e le voci Continua
    /// (solo con un salvataggio che si legge), Nuova partita (che sopra un salvataggio chiede prima conferma e lo mette da
    /// parte come .vecchio), Capitoli (le missioni sbloccate, e l'interruttore che le apre tutte per la giuria), Comandi,
    /// Opzioni ed Esci. Gli stati sono in <see cref="StatoMenu"/>.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [DisallowMultipleComponent]
    public sealed class MenuPrincipale : MonoBehaviour
    {
        public const string NomeScenaGioco = "Bologna1506";

        [SerializeField] DatiMappa dati;
        [SerializeField] ConfigAttrezzi attrezzi;
        [SerializeField] PannelloOpzioni opzioni;
        [SerializeField] PannelloComandi comandi;

        readonly StatoMenu stato = new();

        VisualElement radice;
        VisualElement foglio;
        VisualElement conferma;
        // Il pannello dei capitoli: il pulsante che lo apre si chiama "apri-capitoli", se no Q("capitoli") prende il
        // pulsante e il velo resta sempre acceso sotto le altre schermate.
        VisualElement capitoli;
        ScrollView elencoCapitoli;
        Toggle sbloccaTutto;
        Button continua;
        FileSalvataggio salvataggio;
        bool aggiornandoSblocco;
        bool capitoliVisibili;

        /// <summary>La configurazione degli attrezzi, per chi legge lo stesso file di salvataggio (le prove).</summary>
        public ConfigAttrezzi Attrezzi => attrezzi;

        public void Imposta(DatiMappa dati, ConfigAttrezzi attrezzi, PannelloOpzioni opzioni)
        {
            this.dati = dati;
            this.attrezzi = attrezzi;
            this.opzioni = opzioni;
        }

        /// <summary>La schermata dei comandi, un documento a parte perché la usano anche pausa e gioco.</summary>
        public void ImpostaComandi(PannelloComandi pannello) => comandi = pannello;

        void Start()
        {
            if (opzioni == null) opzioni = FindAnyObjectByType<PannelloOpzioni>();
            var albero = GetComponent<UIDocument>().rootVisualElement;
            if (albero == null) return;
            radice = albero.Q("radice");
            foglio = albero.Q("foglio");
            conferma = albero.Q("conferma");
            continua = albero.Q<Button>("continua");
            capitoli = albero.Q("capitoli");
            elencoCapitoli = albero.Q<ScrollView>("elenco-capitoli");
            sbloccaTutto = albero.Q<Toggle>("sblocca-tutto");
            if (radice == null || conferma == null || continua == null || capitoli == null || elencoCapitoli == null ||
                sbloccaTutto == null) return;
            var pianta = albero.Q("pianta");
            if (pianta != null && dati != null && dati.Pianta != null) pianta.style.backgroundImage = dati.Pianta;
            albero.Q<Button>("nuova").clicked += NuovaPartita;
            continua.clicked += Continua;
            albero.Q<Button>("apri-capitoli").clicked += ApriCapitoli;
            albero.Q<Button>("apri-comandi").clicked += ApriComandi;
            albero.Q<Button>("indietro-capitoli").clicked += Indietro;
            sbloccaTutto.RegisterValueChangedCallback(SuSbloccaTutto);
            albero.Q<Button>("opzioni").clicked += SuOpzioni;
            var esci = albero.Q<Button>("esci");
            // Nel browser Application.Quit non fa nulla: la voce sparisce.
            if (Piattaforma.EsciDisponibile(Application.platform)) esci.clicked += Esci;
            else esci.style.display = DisplayStyle.None;
            albero.Q<Button>("conferma-si").clicked += Conferma;
            albero.Q<Button>("conferma-no").clicked += AnnullaConferma;
            conferma.style.display = DisplayStyle.None;
            capitoli.style.display = DisplayStyle.None;
            if (comandi != null) comandi.IndietroRichiesto += Indietro;
            if (MisuraRichiesta.InCorso)
            {
                // Misura delle prestazioni: si parte da soli dalla prima missione, senza conferma e senza toccare il
                // salvataggio (nessuna nuova partita, nessun .vecchio: la misura non deve rovinare la partita vera).
                MisuraPrestazioni.AvviaSeRichiesta();
                // Con missione=menu la misura è del menu: si resta qui, che senza Lucio non c'è nemmeno la telecamera da girare.
                if (MisuraRichiesta.Menu)
                {
                    Debug.Log($"{DatiMisura.Prefisso} menu: si misura il menu, nessuna missione avviata");
                    AggiornaContinua();
                    return;
                }
                AvvioMissione.Richiesta = MissioniDelGioco.IdIlBando;
                Comincia();
                return;
            }
            AggiornaContinua();
        }

        /// <summary>Rilegge il salvataggio e accende Continua solo se si legge (Ok o Migrato).</summary>
        public void AggiornaContinua()
        {
            if (attrezzi == null)
            {
                continua.SetEnabled(false);
                stato.Aggiorna(false);
                return;
            }
            salvataggio ??= new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, attrezzi);
            stato.Aggiorna(salvataggio.Carica(out _));
            continua.SetEnabled(stato.ContinuaAttiva);
        }

        void Continua()
        {
            if (!stato.ContinuaAttiva) return;
            // Continua riprende la missione del salvataggio, se è ancora nell'elenco; se no riparte dalla prima.
            var id = salvataggio != null && salvataggio.Carica(out var dati) && dati != null ? dati.MissioneId : null;
            AvvioMissione.Richiesta = SceltaMissione.Scegli(null, id, MissioniDelGioco.Ordine);
            Comincia();
        }

        void NuovaPartita()
        {
            AggiornaContinua();
            var presente = salvataggio != null && File.Exists(salvataggio.Percorso);
            if (stato.NuovaPartita(presente))
            {
                Comincia();
                return;
            }
            conferma.style.display = DisplayStyle.Flex;
        }

        void Conferma()
        {
            if (!stato.Conferma()) return;
            conferma.style.display = DisplayStyle.None;
            salvataggio?.MettiDaParteVecchio();
            AvvioMissione.Richiesta = MissioniDelGioco.IdIlBando;
            Comincia();
        }

        void AnnullaConferma()
        {
            stato.Annulla();
            conferma.style.display = DisplayStyle.None;
        }

        void Update()
        {
            // Esc chiude la schermata aperta, come il suo pulsante Indietro.
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && SchermataAperta) Indietro();
        }

        bool SchermataAperta => (comandi != null && comandi.Aperta) || capitoliVisibili;

        /// <summary>Apre l'elenco dei capitoli, con quelli sbloccati cliccabili e quelli chiusi in grigio.</summary>
        public void ApriCapitoli()
        {
            if (radice == null || capitoli == null) return;
            if (comandi != null) comandi.Nascondi();
            RiempiCapitoli();
            capitoliVisibili = true;
            NascondiFoglio(true);
            capitoli.style.display = DisplayStyle.Flex;
        }

        /// <summary>Apre la schermata dei comandi sopra il menu.</summary>
        public void ApriComandi()
        {
            if (comandi == null) return;
            capitoliVisibili = false;
            if (capitoli != null) capitoli.style.display = DisplayStyle.None;
            NascondiFoglio(true);
            comandi.Mostra();
        }

        /// <summary>Chiude la schermata aperta (comandi o capitoli) e torna alle voci del menu.</summary>
        public void Indietro()
        {
            if (comandi != null && comandi.Aperta)
            {
                comandi.Nascondi();
                NascondiFoglio(false);
                return;
            }
            capitoliVisibili = false;
            if (capitoli != null) capitoli.style.display = DisplayStyle.None;
            NascondiFoglio(false);
        }

        /// <summary>
        /// Capitoli e Comandi si aprono sopra il menu: il foglio del titolo sparisce, se no le due carte si sovrappongono.
        /// </summary>
        void NascondiFoglio(bool nascondi)
        {
            if (foglio != null) foglio.style.display = nascondi ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>
        /// Comincia il capitolo scelto dall'obiettivo zero, anche se il salvataggio ha la stessa missione a metà; non tocca
        /// il salvataggio (ci pensa il gioco, quando la missione avanza).
        /// </summary>
        public void ScegliCapitolo(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !Sbloccato(id)) return;
            AvvioMissione.Richiesta = id;
            AvvioMissione.DallInizio = true;
            Comincia();
        }

        void SuSbloccaTutto(ChangeEvent<bool> evento)
        {
            if (aggiornandoSblocco) return;
            if (opzioni != null && opzioni.Gestore != null) opzioni.Gestore.SbloccaTutto = evento.newValue;
            RiempiCapitoli();
        }

        /// <summary>L'elenco dei capitoli, rifatto ogni volta che si apre: il salvataggio può essere cambiato da fuori.</summary>
        void RiempiCapitoli()
        {
            if (elencoCapitoli == null) return;
            elencoCapitoli.Clear();
            var sbloccaTutto = opzioni != null && opzioni.Gestore != null && opzioni.Gestore.SbloccaTutto;
            aggiornandoSblocco = true;
            AggiornaInterruttore(sbloccaTutto);
            aggiornandoSblocco = false;
            var aperte = Sblocchi(sbloccaTutto);
            foreach (var id in MissioniDelGioco.Ordine)
            {
                var sbloccato = aperte.Contains(id);
                var voce = new Button { text = Voce(id, sbloccato), name = $"capitolo-{id}" };
                voce.AddToClassList("capitolo");
                voce.SetEnabled(sbloccato);
                if (sbloccato)
                {
                    var scelto = id;
                    voce.clicked += () => ScegliCapitolo(scelto);
                }
                elencoCapitoli.Add(voce);
            }
        }

        void AggiornaInterruttore(bool valore) => sbloccaTutto?.SetValueWithoutNotify(valore);

        HashSet<string> Sblocchi(bool sbloccaTutto)
        {
            DatiSalvataggio dati = null;
            if (attrezzi != null)
            {
                salvataggio ??= new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, attrezzi);
                if (salvataggio.Carica(out var letti)) dati = letti;
            }
            return new HashSet<string>(Capitoli.Sbloccate(dati, sbloccaTutto), StringComparer.Ordinal);
        }

        bool Sbloccato(string id) => Sblocchi(opzioni != null && opzioni.Gestore != null && opzioni.Gestore.SbloccaTutto)
            .Contains(id);

        static string Voce(string id, bool sbloccato)
        {
            var titolo = Capitoli.Titolo(id);
            var data = Capitoli.Data(id);
            return sbloccato ? $"{titolo} · {data}" : $"— {titolo}";
        }

        void SuOpzioni() => opzioni?.Mostra();

        static void Comincia()
        {
            Time.timeScale = 1f;
            SchermataCaricamento.Carica(NomeScenaGioco);
        }

        static void Esci()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
