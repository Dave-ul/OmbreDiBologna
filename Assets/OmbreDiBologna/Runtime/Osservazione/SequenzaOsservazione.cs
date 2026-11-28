using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    public enum EventoOsservazione
    {
        Nessuno,
        Iniziata,
        Finita,
    }

    /// <summary>
    /// Fermo a terra sulla cima di una torre non ancora scoperta, dopo una breve attesa Lucio si ferma: si scoprono i punti vicini
    /// e per la durata del giro l'osservazione è in corso; poi torna libero. Una torre già scoperta non riparte.
    /// </summary>
    public sealed class SequenzaOsservazione
    {
        readonly ConfigOsservazione config;
        readonly ScoperteCitta scoperte;
        readonly IReadOnlyList<PuntoInteresse> punti;
        string candidata;
        float attesa;
        float tempo;

        public SequenzaOsservazione(ConfigOsservazione config, ScoperteCitta scoperte, IReadOnlyList<PuntoInteresse> punti)
        {
            this.config = config;
            this.scoperte = scoperte;
            this.punti = punti;
        }

        public bool InCorso { get; private set; }
        public CimaTorre Torre { get; private set; }
        /// <summary>I punti scoperti dall'ultima torre.</summary>
        public IReadOnlyList<PuntoInteresse> Nuovi { get; private set; } = Array.Empty<PuntoInteresse>();

        /// <param name="cima">La cima sotto i piedi di Lucio, null se non è in cima a una torre.</param>
        /// <param name="aTerra">Vero se Lucio poggia i piedi: né appeso, né in salto, né in acqua.</param>
        public EventoOsservazione Aggiorna(CimaTorre? cima, bool aTerra, float dt)
        {
            if (InCorso) return AvanzaGiro(dt);
            if (cima is not { } torre || !aTerra || scoperte.TorreScoperta(torre.Nome))
            {
                candidata = null;
                attesa = 0f;
                return EventoOsservazione.Nessuno;
            }
            if (candidata != torre.Nome)
            {
                candidata = torre.Nome;
                attesa = 0f;
            }
            attesa += dt;
            return attesa < config.AttesaInCima ? EventoOsservazione.Nessuno : Inizia(torre);
        }

        EventoOsservazione Inizia(CimaTorre torre)
        {
            InCorso = true;
            Torre = torre;
            tempo = 0f;
            candidata = null;
            attesa = 0f;
            Nuovi = scoperte.Osserva(torre, punti);
            return EventoOsservazione.Iniziata;
        }

        EventoOsservazione AvanzaGiro(float dt)
        {
            tempo += dt;
            if (tempo < config.DurataGiro) return EventoOsservazione.Nessuno;
            InCorso = false;
            return EventoOsservazione.Finita;
        }
    }
}
