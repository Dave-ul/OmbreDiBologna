using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>La battuta che si sta leggendo: chi parla, il testo e le scelte eventuali (vuote se scorre da sola).</summary>
    public readonly struct BattutaCorrente
    {
        public BattutaCorrente(string nomePersonaggio, string testo, IReadOnlyList<SceltaDialogo> scelte)
        {
            NomePersonaggio = nomePersonaggio ?? "";
            Testo = testo ?? "";
            Scelte = scelte ?? Array.Empty<SceltaDialogo>();
        }

        public string NomePersonaggio { get; }
        public string Testo { get; }
        public IReadOnlyList<SceltaDialogo> Scelte { get; }
    }

    /// <summary>
    /// Un dialogo che scorre, senza scena né HUD: un nodo alla volta, i nodi senza scelte avanzano da soli allo scadere dei
    /// secondi, quelli con scelte aspettano solo una scelta (mai il tempo), <see cref="Salta"/> passa subito e alla fine arrivano
    /// <see cref="Conclusa"/> una volta sola.
    /// </summary>
    public sealed class Conversazione
    {
        BattutaDialogo nodo;

        public Dialogo Dialogo { get; private set; }

        /// <summary>Null a dialogo finito o non ancora cominciato.</summary>
        public BattutaCorrente? Corrente { get; private set; }

        /// <summary>Il nodo che si sta leggendo, per le regole dei sottotitoli; null a dialogo finito.</summary>
        public BattutaDialogo NodoCorrente => nodo;

        public bool Finita { get; private set; }

        /// <summary>Secondi che restano alla battuta senza scelte.</summary>
        public float Resta { get; private set; }

        public event Action<BattutaCorrente> BattutaCambiata;
        public event Action Conclusa;

        /// <summary>Comincia dal nodo <see cref="Dialogo.Iniziale"/>; il dialogo deve essere già validato.</summary>
        public void Inizia(Dialogo dialogo)
        {
            this.Dialogo = dialogo ?? throw new ArgumentNullException(nameof(dialogo));
            var primo = dialogo.Nodo(dialogo.Iniziale) ??
                        throw new ArgumentException($"il nodo iniziale \"{dialogo.Iniziale}\" non esiste", nameof(dialogo));
            Finita = false;
            Mostra(primo);
        }

        public void Aggiorna(float dt)
        {
            if (Finita || nodo == null || dt <= 0f) return;
            if (nodo.Scelte != null && nodo.Scelte.Count > 0) return;
            Resta = Mathf.Max(0f, Resta - dt);
            if (Resta > 0f) return;
            Avanza(nodo.Prossimo);
        }

        /// <summary>Ferma il dialogo senza concluderlo: niente evento <see cref="Conclusa"/>.</summary>
        public void Pulisci()
        {
            nodo = null;
            Corrente = null;
            Resta = 0f;
            Finita = true;
        }

        /// <summary>Passa alla battuta dopo senza aspettare i secondi; su un nodo con scelte non fa niente.</summary>
        public void Salta()
        {
            if (Finita || nodo == null) return;
            if (nodo.Scelte != null && nodo.Scelte.Count > 0) return;
            Avanza(nodo.Prossimo);
        }

        /// <summary>Sceglie la scelta all'indice dato, che deve esistere nel nodo corrente.</summary>
        public void Scegli(int indice)
        {
            var scelte = Finita ? null : nodo?.Scelte;
            if (scelte == null || indice < 0 || indice >= scelte.Count)
                throw new ArgumentOutOfRangeException(nameof(indice), indice,
                    $"il nodo corrente non ha una scelta all'indice {indice}");
            Avanza(scelte[indice].Prossimo);
        }

        void Avanza(string prossimo)
        {
            var successivo = string.IsNullOrWhiteSpace(prossimo) ? null : Dialogo.Nodo(prossimo);
            if (successivo == null)
            {
                Concludi();
                return;
            }
            Mostra(successivo);
        }

        void Mostra(BattutaDialogo battuta)
        {
            nodo = battuta;
            Resta = battuta.Secondi;
            Corrente = new BattutaCorrente(NomeDi(battuta.Chi), battuta.Testo, battuta.Scelte);
            BattutaCambiata?.Invoke(Corrente.Value);
        }

        string NomeDi(string chi) =>
            Dialogo.Personaggi != null && Dialogo.Personaggi.TryGetValue(chi ?? "", out var nome) ? nome : chi;

        void Concludi()
        {
            Finita = true;
            nodo = null;
            Corrente = null;
            Resta = 0f;
            Conclusa?.Invoke();
        }
    }
}
