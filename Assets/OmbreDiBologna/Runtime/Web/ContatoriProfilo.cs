using System;
using System.Collections.Generic;
using System.Globalization;

namespace OmbreDiBologna
{
    /// <summary>I contatori che il profilo dell'8.1 legge a ogni fotogramma.</summary>
    public enum ContatoreProfilo
    {
        DrawCalls,
        SetPass,
        Batch,
        Triangoli,
        Vertici,
        Ombre,
        GcAllocato,
        Memoria,
        MemoriaRiservata,
        Texture,
        Mesh,
        Audio,
        Animazioni,
    }

    /// <summary>
    /// Come si chiama e come si scrive un <see cref="ContatoreProfilo"/>: la chiave della riga <c>[Misura]</c> e del TSV
    /// della prova, il nome del contatore di Unity, la scala e i decimali, e se nella riga vuole anche il massimo della
    /// finestra.
    /// </summary>
    public readonly struct DefinizioneContatore
    {
        public DefinizioneContatore(ContatoreProfilo tipo, string chiave, string nomeUnity, double scala, int decimali,
            bool massimo)
        {
            Tipo = tipo;
            Chiave = chiave;
            NomeUnity = nomeUnity;
            Scala = scala;
            Decimali = decimali;
            Massimo = massimo;
        }

        public ContatoreProfilo Tipo { get; }
        public string Chiave { get; }
        public string NomeUnity { get; }
        public double Scala { get; }
        public int Decimali { get; }
        public bool Massimo { get; }
    }

    /// <summary>
    /// I contatori del profilo (rendering, memoria, audio, animazioni) e la loro formattazione: i triangoli e i vertici in
    /// migliaia, la memoria in MB, <c>nd</c> quando Unity non dà quel contatore. Con <see cref="Definizioni"/> e
    /// <see cref="Nomi"/> nell'ordine dell'enum.
    /// </summary>
    public static class ContatoriProfilo
    {
        public const string NonDisponibile = "nd";
        const double BytePerKB = 1024.0;
        const double BytePerMB = 1024.0 * 1024.0;

        static readonly DefinizioneContatore[] definizioni =
        {
            new(ContatoreProfilo.DrawCalls, "dc", "Draw Calls Count", 1.0, 0, true),
            new(ContatoreProfilo.SetPass, "setpass", "SetPass Calls Count", 1.0, 0, false),
            new(ContatoreProfilo.Batch, "batch", "Batches Count", 1.0, 0, false),
            new(ContatoreProfilo.Triangoli, "triK", "Triangles Count", 1000.0, 1, true),
            new(ContatoreProfilo.Vertici, "vertK", "Vertices Count", 1000.0, 1, false),
            new(ContatoreProfilo.Ombre, "ombre", "Shadow Casters Count", 1.0, 0, true),
            new(ContatoreProfilo.GcAllocato, "gcKB", "GC Allocated In Frame", BytePerKB, 1, true),
            new(ContatoreProfilo.Memoria, "memMB", "Total Used Memory", BytePerMB, 1, true),
            new(ContatoreProfilo.MemoriaRiservata, "memRisMB", "Total Reserved Memory", BytePerMB, 1, false),
            new(ContatoreProfilo.Texture, "texMB", "Texture Memory", BytePerMB, 1, false),
            new(ContatoreProfilo.Mesh, "meshMB", "Mesh Memory", BytePerMB, 1, false),
            new(ContatoreProfilo.Audio, "audioMB", "Audio Used Memory", BytePerMB, 1, false),
            new(ContatoreProfilo.Animazioni, "animMB", "AnimationClip Memory", BytePerMB, 1, false),
        };

        /// <summary>I nomi dei contatori di Unity, nell'ordine di <see cref="ContatoreProfilo"/>.</summary>
        public static readonly string[] Nomi = NomiDi(definizioni);

        public static IReadOnlyList<DefinizioneContatore> Definizioni => definizioni;

        static string[] NomiDi(DefinizioneContatore[] elenco)
        {
            var nomi = new string[elenco.Length];
            for (var i = 0; i < elenco.Length; i++) nomi[i] = elenco[i].NomeUnity;
            return nomi;
        }

        public static DefinizioneContatore Definizione(ContatoreProfilo contatore) => definizioni[(int)contatore];

        /// <summary>Le chiavi della riga, nell'ordine dell'enum.</summary>
        public static IEnumerable<string> Chiavi()
        {
            foreach (var definizione in definizioni) yield return definizione.Chiave;
        }

        /// <summary>Il valore già scalato e arrotondato; <c>nd</c> se Unity non lo dà.</summary>
        public static string Valore(ContatoreProfilo contatore, double valore) => Testo(Definizione(contatore), valore);

        /// <summary>Il valore già scalato e arrotondato; <c>nd</c> se Unity non lo dà.</summary>
        public static string Testo(in DefinizioneContatore definizione, double valore)
        {
            if (!Numero.Valido(valore)) return NonDisponibile;
            var scalato = valore / definizione.Scala;
            return scalato.ToString("F" + definizione.Decimali, CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Un numero della misura: valido se né NaN né infinito.</summary>
    public static class Numero
    {
        public static bool Valido(double valore) => !double.IsNaN(valore) && !double.IsInfinity(valore);

        /// <summary>Il numero con i decimali chiesti e sempre il punto; <c>nd</c> se non è un numero.</summary>
        public static string Testo(double valore, int decimali = 1) =>
            Valido(valore) ? valore.ToString("F" + decimali, CultureInfo.InvariantCulture) : ContatoriProfilo.NonDisponibile;
    }

    /// <summary>
    /// La media e il massimo di ogni contatore su una finestra di fotogrammi (cinque secondi nella misura): i campioni che
    /// Unity non dà (NaN) non entrano nella media, e una finestra senza campioni dà NaN, cioè <c>nd</c>.
    /// </summary>
    public sealed class FinestraContatori
    {
        readonly double[] somme = new double[ContatoriProfilo.Definizioni.Count];
        readonly double[] massimi = Vuoti(ContatoriProfilo.Definizioni.Count);
        readonly int[] campioni = new int[ContatoriProfilo.Definizioni.Count];

        public int Campioni { get; private set; }

        public void Aggiungi(IReadOnlyList<double> valori)
        {
            if (valori == null) return;
            Campioni++;
            for (var i = 0; i < somme.Length; i++)
            {
                var valore = i < valori.Count ? valori[i] : double.NaN;
                if (!Numero.Valido(valore)) continue;
                somme[i] += valore;
                campioni[i]++;
                if (campioni[i] == 1 || valore > massimi[i]) massimi[i] = valore;
            }
        }

        /// <summary>La media dei campioni validi; NaN se non ce ne sono.</summary>
        public double Media(ContatoreProfilo contatore) => Media((int)contatore);

        public double Media(int indice)
        {
            if (indice < 0 || indice >= somme.Length || campioni[indice] == 0) return double.NaN;
            return somme[indice] / campioni[indice];
        }

        /// <summary>Il campione più alto; NaN se non ce ne sono.</summary>
        public double Massimo(ContatoreProfilo contatore) => Massimo((int)contatore);

        public double Massimo(int indice)
        {
            if (indice < 0 || indice >= massimi.Length || campioni[indice] == 0) return double.NaN;
            return massimi[indice];
        }

        public void Svuota()
        {
            Array.Clear(somme, 0, somme.Length);
            Array.Clear(massimi, 0, massimi.Length);
            Array.Clear(campioni, 0, campioni.Length);
            Campioni = 0;
        }

        static double[] Vuoti(int quanti)
        {
            var valori = new double[quanti];
            Array.Fill(valori, double.NaN);
            return valori;
        }
    }

    /// <summary>
    /// Le righe dei contatori: <c>dc=120 triK=250.0 …</c> per il log della misura, con le chiavi <c>…Max</c> della
    /// finestra dove serve, e le colonne del TSV della prova profilo.
    /// </summary>
    public static class RigaContatori
    {
        public const char SeparatoreTsv = '\t';

        /// <summary>La riga di una finestra: media di ogni contatore, e massimo dove la definizione lo chiede.</summary>
        public static string Riga(FinestraContatori finestra, bool massimi = false) =>
            string.Join(" ", Campi(finestra, massimi));

        /// <summary>Le colonne del TSV per una finestra, senza massimi.</summary>
        public static string Tsv(FinestraContatori finestra) => string.Join(SeparatoreTsv, Campi(finestra, false));

        /// <summary>La riga di un solo campione.</summary>
        public static string Istantanea(IReadOnlyList<double> valori) => string.Join(" ", CampiIstantanei(valori));

        /// <summary>Le colonne del TSV per un solo campione.</summary>
        public static string Tsv(IReadOnlyList<double> valori) => string.Join(SeparatoreTsv, CampiIstantanei(valori));

        public static string IntestazioneTsv() => string.Join(SeparatoreTsv, ContatoriProfilo.Chiavi());

        static IEnumerable<string> Campi(FinestraContatori finestra, bool massimi)
        {
            var campi = new List<string>();
            for (var i = 0; i < ContatoriProfilo.Definizioni.Count; i++)
            {
                var definizione = ContatoriProfilo.Definizioni[i];
                campi.Add(definizione.Chiave + "=" + ContatoriProfilo.Testo(definizione, finestra.Media(i)));
                if (massimi && definizione.Massimo)
                    campi.Add(definizione.Chiave + "Max=" + ContatoriProfilo.Testo(definizione, finestra.Massimo(i)));
            }
            return campi;
        }

        static IEnumerable<string> CampiIstantanei(IReadOnlyList<double> valori)
        {
            var campi = new List<string>();
            for (var i = 0; i < ContatoriProfilo.Definizioni.Count; i++)
            {
                var definizione = ContatoriProfilo.Definizioni[i];
                var valore = valori != null && i < valori.Count ? valori[i] : double.NaN;
                campi.Add(definizione.Chiave + "=" + ContatoriProfilo.Testo(definizione, valore));
            }
            return campi;
        }
    }
}
