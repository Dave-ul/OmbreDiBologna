using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>
    /// I progressi di partita che non sono scoperte: la borsa, le scorte degli attrezzi e i punti di notorietà. Sta a parte
    /// perché chi salva solo le scoperte (la mappa che si aggiorna) non deve dichiararli, e nel file non li tocca.
    /// </summary>
    [Serializable]
    public sealed class ProgressiPartita
    {
        public int Soldi;
        /// <summary>Quanti pezzi per ogni tipo di attrezzo; le chiavi sono i nomi di <see cref="TipoAttrezzo"/>.</summary>
        public Dictionary<TipoAttrezzo, int> Scorte = new();
        /// <summary>I punti di <see cref="Notorieta"/>, che non si salva da sé (tiene la config).</summary>
        public float PuntiNotorieta;

        public ProgressiPartita Copia() => new()
        {
            Soldi = Soldi,
            Scorte = new Dictionary<TipoAttrezzo, int>(Scorte ?? new Dictionary<TipoAttrezzo, int>()),
            PuntiNotorieta = PuntiNotorieta,
        };
    }

    /// <summary>Lo stato della partita che si salva: le scoperte delle torri e, quando ci sono, i progressi.</summary>
    [Serializable]
    public sealed class DatiSalvataggio
    {
        public const int VersioneAttuale = 2;

        public int Versione = VersioneAttuale;
        public List<string> TorriScoperte = new();
        public List<string> PuntiScoperti = new();
        /// <summary>Null quando chi salva dichiara solo le scoperte: al salvataggio restano quelli del file.</summary>
        public ProgressiPartita Progressi;

        /// <summary>Copia profonda: le liste mancanti diventano vuote.</summary>
        public DatiSalvataggio Copia() => new()
        {
            Versione = Versione,
            TorriScoperte = new List<string>(TorriScoperte ?? new List<string>()),
            PuntiScoperti = new List<string>(PuntiScoperti ?? new List<string>()),
            Progressi = Progressi?.Copia(),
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
