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

    /// <summary>
    /// Lo stato della partita che si salva: le scoperte delle torri e dei luoghi del taccuino, i progressi, i capitoli e i
    /// suggerimenti visti.
    /// </summary>
    [Serializable]
    public sealed class DatiSalvataggio
    {
        public const int VersioneAttuale = 7;

        public int Versione = VersioneAttuale;
        public List<string> TorriScoperte = new();
        public List<string> PuntiScoperti = new();
        /// <summary>Gli id delle schede di <c>Dati/Luoghi</c> che Lucio ha scoperto.</summary>
        public List<string> LuoghiScoperti = new();
        /// <summary>L'id della missione in corso; vuoto se non ce n'è una.</summary>
        public string MissioneId = "";
        /// <summary>L'indice dell'obiettivo attivo; con la missione vuota non vuol dire niente e vale zero.</summary>
        public int IndiceObiettivo;
        /// <summary>Null quando chi salva dichiara solo le scoperte: al salvataggio restano quelli del file.</summary>
        public ProgressiPartita Progressi;
        /// <summary>
        /// I facoltativi compiuti, per id di missione e per id stabile di facoltativo (il conto di Nerina del 5.11). Chi non
        /// ne dichiara non azzera quelli del file.
        /// </summary>
        public Dictionary<string, List<string>> Facoltativi = new();
        /// <summary>
        /// Il conto di Nerina: missione → momento → valore. Rigiocare una missione ne sostituisce i valori; la migrazione dalla
        /// versione 4 lo ricava dai facoltativi già salvati.
        /// </summary>
        public Dictionary<string, Dictionary<string, int>> Conto = new();
        /// <summary>I capitoli che si possono scegliere dal menu, in aggiunta a quelli fino alla missione in corso.</summary>
        public List<string> MissioniSbloccate = new();
        /// <summary>La maschera dei suggerimenti dei tasti già mostrati (i bit di <see cref="Abilita"/>).</summary>
        public int SuggerimentiVisti;

        /// <summary>Copia profonda: le liste mancanti diventano vuote.</summary>
        public DatiSalvataggio Copia() => new()
        {
            Versione = Versione,
            TorriScoperte = new List<string>(TorriScoperte ?? new List<string>()),
            PuntiScoperti = new List<string>(PuntiScoperti ?? new List<string>()),
            LuoghiScoperti = new List<string>(LuoghiScoperti ?? new List<string>()),
            MissioneId = MissioneId ?? "",
            IndiceObiettivo = IndiceObiettivo,
            Progressi = Progressi?.Copia(),
            Facoltativi = CopiaFacoltativi(Facoltativi),
            Conto = CopiaConto(Conto),
            MissioniSbloccate = new List<string>(MissioniSbloccate ?? new List<string>()),
            SuggerimentiVisti = SuggerimentiVisti,
        };

        static Dictionary<string, List<string>> CopiaFacoltativi(Dictionary<string, List<string>> facoltativi)
        {
            var copia = new Dictionary<string, List<string>>();
            if (facoltativi == null) return copia;
            foreach (var coppia in facoltativi)
                copia[coppia.Key] = coppia.Value != null ? new List<string>(coppia.Value) : new List<string>();
            return copia;
        }

        static Dictionary<string, Dictionary<string, int>> CopiaConto(Dictionary<string, Dictionary<string, int>> conto)
        {
            var copia = new Dictionary<string, Dictionary<string, int>>();
            if (conto == null) return copia;
            foreach (var coppia in conto)
                copia[coppia.Key] = coppia.Value != null
                    ? new Dictionary<string, int>(coppia.Value)
                    : new Dictionary<string, int>();
            return copia;
        }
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
