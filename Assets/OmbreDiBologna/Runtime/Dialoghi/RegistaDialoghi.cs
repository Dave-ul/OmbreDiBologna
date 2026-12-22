using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Porta una <see cref="Conversazione"/> in scena: avvia un dialogo per id dal registro, mostra le battute all'HUD (nome,
    /// testo, scelte numerate), con E salta le battute senza scelte, con 1/2/3 sceglie (e quei tasti non cambiano attrezzo),
    /// con le scelte ferma Lucio e alla fine lo libera. Gira prima degli altri comandi (<c>-20</c>), così è lui a consumare E e
    /// i numeri mentre parla. Un dialogo che non si legge non parte: l'errore va nel log e il gioco continua.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    [DisallowMultipleComponent]
    public sealed class RegistaDialoghi : MonoBehaviour
    {
        [SerializeField] TextAsset[] dialoghi = new TextAsset[0];
        [SerializeField] HudLucio hud;
        [SerializeField] ControlloreLucio lucio;
        [SerializeField] ComandiGiocatore comandi;

        readonly Conversazione conversazione = new();
        readonly RaccoltaDialoghi conclusi = new();
        readonly List<string> testiScelte = new();

        RegistroDialoghi registro;
        string idInCorso = "";
        bool inCorso;
        // Vero solo se è il regista ad aver fermato Lucio: non libera chi è fermo per altro (torre di osservazione).
        bool lucioFermatoQui;

        /// <summary>Il regista della scena, per chi anima le figure senza un riferimento salvato (Lucio).</summary>
        public static RegistaDialoghi Attivo { get; private set; }

        public bool InCorso => inCorso;
        /// <summary>L'id del dialogo che sta andando, vuoto se nessuno.</summary>
        public string IdInCorso => idInCorso;
        public BattutaCorrente? Corrente => inCorso ? conversazione.Corrente : null;
        /// <summary>I dialoghi arrivati alla fine in questo fotogramma; si leggono una volta sola.</summary>
        public IReadOnlyCollection<string> PrendiConclusi() => conclusi.Prendi();

        /// <summary>
        /// Vero se in questo fotogramma parla il personaggio con quell'id: è chi firma la battuta corrente. Chi ascolta
        /// resta in Idle (vedi <see cref="SceltaAnimazionePersonaggio"/>).
        /// </summary>
        public bool Parla(string id)
        {
            if (!inCorso || string.IsNullOrEmpty(id)) return false;
            var nodo = conversazione.NodoCorrente;
            return nodo != null && string.Equals(nodo.Chi, id, StringComparison.Ordinal);
        }

        public event Action<string> Concluso;

        /// <summary>
        /// Il nodo appena messo a schermo, con l'id del dialogo: lo ascoltano i fatti della missione per il conto di Nerina e
        /// il destino dell'epilogo. Arriva anche il primo nodo e ogni nodo raggiunto con una scelta o da solo.
        /// </summary>
        public event Action<string, string> NodoRaggiunto;

        public void Imposta(TextAsset[] dialoghi, HudLucio hud, ControlloreLucio lucio, ComandiGiocatore comandi)
        {
            this.dialoghi = dialoghi ?? new TextAsset[0];
            this.hud = hud;
            this.lucio = lucio;
            this.comandi = comandi;
            registro = new RegistroDialoghi(this.dialoghi);
        }

        void Awake()
        {
            if (lucio == null) lucio = FindAnyObjectByType<ControlloreLucio>();
            if (hud == null) hud = FindAnyObjectByType<HudLucio>();
            if (comandi == null && lucio != null) comandi = lucio.GetComponent<ComandiGiocatore>();
            registro ??= new RegistroDialoghi(dialoghi);
            conversazione.BattutaCambiata += SuBattuta;
            conversazione.Conclusa += SuConversazioneConclusa;
        }

        void SuBattuta(BattutaCorrente _)
        {
            AggiornaHud();
            var nodo = conversazione.NodoCorrente;
            if (inCorso && nodo != null && !string.IsNullOrWhiteSpace(nodo.Id) && !string.IsNullOrWhiteSpace(idInCorso))
                NodoRaggiunto?.Invoke(idInCorso, nodo.Id);
        }

        void OnEnable() => Attivo = this;

        void OnDisable()
        {
            if (Attivo == this) Attivo = null;
            if (inCorso) Interrompi();
        }

        /// <summary>
        /// Avvia il dialogo con quell'id; falso (con un errore nel log) se il file manca o non si legge. Lo stesso dialogo già
        /// in corso non ricomincia.
        /// </summary>
        public bool Avvia(string id)
        {
            if (inCorso && string.Equals(idInCorso, id, StringComparison.Ordinal)) return true;
            if (registro == null) registro = new RegistroDialoghi(dialoghi);
            if (!registro.Leggi(id, out var dialogo))
            {
                Debug.LogError($"Dialogo non avviato: {registro.UltimoErrore}");
                return false;
            }
            if (inCorso) Interrompi();
            idInCorso = id;
            inCorso = true;
            try
            {
                conversazione.Inizia(dialogo);
            }
            catch (ArgumentException errore)
            {
                inCorso = false;
                idInCorso = "";
                Debug.LogError($"Dialogo \"{id}\" non avviato: {errore.Message}");
                return false;
            }
            return true;
        }

        /// <summary>Ferma il dialogo dov'è, senza contarlo come concluso (uscita dal raggio, Riprova, missione chiusa).</summary>
        public void Interrompi()
        {
            if (!inCorso) return;
            inCorso = false;
            idInCorso = "";
            conversazione.Pulisci();
            Libera();
            hud?.NascondiBattuta();
        }

        void Update()
        {
            if (!inCorso) return;
            var corrente = conversazione.Corrente;
            if (!corrente.HasValue) return;
            var scelte = corrente.Value.Scelte.Count > 0;
            if (lucio != null && scelte != lucioFermatoQui)
            {
                lucio.Ferma(scelte);
                lucioFermatoQui = scelte;
            }

            if (scelte)
            {
                var indice = comandi != null ? comandi.ConsumaSceltaAttrezzo() : -1;
                if (indice >= 0) conversazione.Scegli(indice);
            }
            else if (comandi != null && comandi.ConsumaInterazione())
            {
                conversazione.Salta();
                return;
            }
            if (inCorso) conversazione.Aggiorna(Time.deltaTime);
        }

        void AggiornaHud()
        {
            if (hud == null) return;
            var corrente = conversazione.Corrente;
            if (!inCorso || !corrente.HasValue ||
                !RegoleDialoghi.SiMostra(conversazione.Dialogo, conversazione.NodoCorrente, hud.SottotitoliAttivi))
            {
                hud.NascondiBattuta();
                return;
            }
            testiScelte.Clear();
            foreach (var scelta in corrente.Value.Scelte) testiScelte.Add(scelta.Testo);
            hud.MostraBattuta(corrente.Value.NomePersonaggio, corrente.Value.Testo, testiScelte);
        }

        void SuConversazioneConclusa()
        {
            var id = idInCorso;
            inCorso = false;
            idInCorso = "";
            Libera();
            hud?.NascondiBattuta();
            if (!string.IsNullOrWhiteSpace(id)) conclusi.Aggiungi(id);
            Concluso?.Invoke(id);
        }

        void Libera()
        {
            if (lucio != null && lucioFermatoQui) lucio.Ferma(false);
            lucioFermatoQui = false;
        }
    }
}
