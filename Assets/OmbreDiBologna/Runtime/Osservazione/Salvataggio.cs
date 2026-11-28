using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>Lo stato della partita che si salva. Per ora solo le scoperte delle torri di osservazione.</summary>
    [Serializable]
    public sealed class DatiSalvataggio
    {
        public const int VersioneAttuale = 1;

        public int Versione = VersioneAttuale;
        public List<string> TorriScoperte = new();
        public List<string> PuntiScoperti = new();

        /// <summary>Copia profonda: le liste mancanti diventano vuote.</summary>
        public DatiSalvataggio Copia() => new()
        {
            Versione = Versione,
            TorriScoperte = new List<string>(TorriScoperte ?? new List<string>()),
            PuntiScoperti = new List<string>(PuntiScoperti ?? new List<string>()),
        };
    }

    /// <summary>Dove finisce il salvataggio: su disco, nel cloud o, per ora, da nessuna parte.</summary>
    public interface ISalvataggio
    {
        /// <summary>Falso se non c'è ancora un salvataggio.</summary>
        bool Carica(out DatiSalvataggio dati);

        void Salva(DatiSalvataggio dati);
    }

    /// <summary>Salvataggio vuoto: tiene una copia in memoria finché il gioco resta aperto, non scrive niente.</summary>
    public sealed class SalvataggioVuoto : ISalvataggio
    {
        DatiSalvataggio copia;

        public bool Carica(out DatiSalvataggio dati)
        {
            dati = copia?.Copia();
            return dati != null;
        }

        public void Salva(DatiSalvataggio dati) => copia = (dati ?? throw new ArgumentNullException(nameof(dati))).Copia();
    }
}
