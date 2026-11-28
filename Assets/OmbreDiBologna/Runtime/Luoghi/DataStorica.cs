using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Giorno del calendario (giuliano, come allora; i giorni dei mesi sono gli stessi). Anno 0 vuol dire "nessuna data".</summary>
    [Serializable]
    public struct DataStorica : IComparable<DataStorica>, IEquatable<DataStorica>
    {
        public static readonly DataStorica Nessuna = default;

        [Min(0)] public int Anno;
        [Range(1, 12)] public int Mese;
        [Range(1, 31)] public int Giorno;

        public DataStorica(int anno, int mese, int giorno)
        {
            Anno = anno;
            Mese = mese;
            Giorno = giorno;
        }

        public bool Vuota => Anno == 0;

        /// <summary>AAAA, AAAA-MM o AAAA-MM-GG; con solo anno o mese vale il primo giorno o, se <paramref name="fine"/>, l'ultimo.</summary>
        public static DataStorica Leggi(string testo, bool fine)
        {
            var parti = testo.Trim().Split('-');
            if (parti.Length is < 1 or > 3 || !Array.TrueForAll(parti, p => int.TryParse(p, out _)))
                throw new FormatException($"\"{testo}\" non è una data AAAA, AAAA-MM o AAAA-MM-GG");
            var anno = int.Parse(parti[0]);
            var mese = parti.Length > 1 ? int.Parse(parti[1]) : fine ? MesiInUnAnno : 1;
            if (anno < 1 || mese < 1 || mese > MesiInUnAnno) throw new FormatException($"\"{testo}\": anno o mese fuori misura");
            var giorniDelMese = DateTime.DaysInMonth(anno, mese);
            var giorno = parti.Length > 2 ? int.Parse(parti[2]) : fine ? giorniDelMese : 1;
            if (giorno < 1 || giorno > giorniDelMese) throw new FormatException($"\"{testo}\": il mese ha {giorniDelMese} giorni");
            return new DataStorica(anno, mese, giorno);
        }

        const int MesiInUnAnno = 12;

        public int CompareTo(DataStorica altra)
        {
            if (Anno != altra.Anno) return Anno.CompareTo(altra.Anno);
            return Mese != altra.Mese ? Mese.CompareTo(altra.Mese) : Giorno.CompareTo(altra.Giorno);
        }
        public bool Equals(DataStorica altra) => Anno == altra.Anno && Mese == altra.Mese && Giorno == altra.Giorno;
        public override bool Equals(object obj) => obj is DataStorica d && Equals(d);
        public override int GetHashCode() => HashCode.Combine(Anno, Mese, Giorno);
        public override string ToString() => $"{Anno:0000}-{Mese:00}-{Giorno:00}";

        public static bool operator ==(DataStorica a, DataStorica b) => a.Equals(b);
        public static bool operator !=(DataStorica a, DataStorica b) => !a.Equals(b);
        public static bool operator <(DataStorica a, DataStorica b) => a.CompareTo(b) < 0;
        public static bool operator >(DataStorica a, DataStorica b) => a.CompareTo(b) > 0;
        public static bool operator <=(DataStorica a, DataStorica b) => a.CompareTo(b) <= 0;
        public static bool operator >=(DataStorica a, DataStorica b) => a.CompareTo(b) >= 0;
    }

    /// <summary>Dal giorno <see cref="Dal"/> al giorno <see cref="Al"/>, compresi; un estremo vuoto non pone limiti.</summary>
    [Serializable]
    public struct Periodo
    {
        public DataStorica Dal;
        public DataStorica Al;

        public Periodo(DataStorica dal, DataStorica al)
        {
            if (!dal.Vuota && !al.Vuota && al < dal) throw new ArgumentException($"Periodo dal {dal} al {al}: la fine viene prima dell'inizio.");
            Dal = dal;
            Al = al;
        }

        public bool Comprende(DataStorica data) => (Dal.Vuota || data >= Dal) && (Al.Vuota || data <= Al);

        public override string ToString() => $"{(Dal.Vuota ? "sempre" : Dal.ToString())} - {(Al.Vuota ? "sempre" : Al.ToString())}";
    }
}
