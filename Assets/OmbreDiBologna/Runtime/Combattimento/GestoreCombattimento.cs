using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// I turni delle guardie in scena: raccoglie le guardie in combattimento con il loro stato, fa avanzare i
    /// <see cref="TurniAttacco"/> e tiene quella di turno. Ordine di esecuzione prima di Lucio e delle guardie, che nello
    /// stesso fotogramma leggono chi ce l'ha.
    /// </summary>
    [DefaultExecutionOrder(OrdineEsecuzione)]
    public sealed class GestoreCombattimento : MonoBehaviour
    {
        /// <summary>Prima di Lucio (-10) e delle guardie.</summary>
        public const int OrdineEsecuzione = -50;

        [SerializeField] ConfigCombattimento config;

        readonly List<CandidatoTurno> candidati = new();
        Guardia diTurno;

        /// <summary>Il gestore in scena, per il combattimento delle guardie: null se non c'è.</summary>
        public static GestoreCombattimento Attivo { get; private set; }
        public TurniAttacco Turni { get; private set; }
        /// <summary>La guardia che ha il turno, o null.</summary>
        public Guardia DiTurno => diTurno;

        public void Imposta(ConfigCombattimento config) => this.config = config;

        void Awake() => Turni = new TurniAttacco(config);

        void OnEnable() => Attivo = this;

        void OnDisable()
        {
            if (Attivo == this) Attivo = null;
        }

        void Update()
        {
            candidati.Clear();
            var attive = Guardia.Attive;
            for (var i = 0; i < attive.Count; i++)
            {
                var guardia = attive[i];
                if (!guardia.InCombattimento || guardia.Combattente == null) continue;
                candidati.Add(new CandidatoTurno
                {
                    Id = guardia.Id,
                    Distanza = guardia.DistanzaDaLucio,
                    Pronta = guardia.Combattente.Pronta,
                    Attacca = guardia.Combattente.Attacca,
                });
            }
            diTurno = Trova(Turni.Aggiorna(candidati, Time.deltaTime));
        }

        Guardia Trova(int id)
        {
            if (id == TurniAttacco.Nessuno) return null;
            var attive = Guardia.Attive;
            for (var i = 0; i < attive.Count; i++)
                if (attive[i].Id == id) return attive[i];
            return null;
        }

        public bool HaIlTurno(Guardia guardia) => guardia != null && diTurno == guardia;

        /// <summary>
        /// L'attacco della guardia è finito: lascia subito il turno. Se aspettasse il fotogramma dopo, la guardia, tornata pronta
        /// e ancora col turno, ricomincerebbe a caricare e il gestore non la vedrebbe mai libera.
        /// </summary>
        public void Fine(Guardia guardia)
        {
            if (!HaIlTurno(guardia)) return;
            Turni.Fine(guardia.Id);
            diTurno = null;
        }
    }
}
