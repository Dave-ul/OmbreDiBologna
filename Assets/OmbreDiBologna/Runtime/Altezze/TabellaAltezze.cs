using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>Che cosa descrive una riga di Dati/altezze-1506.tsv.</summary>
    public enum TipoAltezza
    {
        Luogo,
        Torre,
        Campanile,
        Porta,
        Torresotto,
        Mura,
        Categoria,
    }

    /// <summary>Zona della città di una riga: per le case decide piani e altezza.</summary>
    public enum ZonaAltezza
    {
        Nessuna,
        Centro,
        StradeMaggiori,
        Mura,
        Canali,
    }

    /// <summary>Quanto è sicuro un numero: rilievo o quota pubblicata, fonte storica, stima con la ragione nella nota.</summary>
    public enum CertezzaAltezza
    {
        Misurata,
        Storica,
        Stimata,
    }

    /// <summary>Una riga di Dati/altezze-1506.tsv: altezze in metri veri.</summary>
    public sealed class RigaAltezza
    {
        public string Nome = "";
        public TipoAltezza Tipo;
        public ZonaAltezza Zona;
        public float Altezza1506;
        /// <summary>Vuota (o zero nel file) se l'edificio del 1506 oggi non c'è più o è stato rifatto.</summary>
        public float? AltezzaOggi;
        public int? Piani;
        public List<string> Fonti = new();
        public CertezzaAltezza Certezza;
        public string Nota = "";
        /// <summary>Numero della riga nel file, per i messaggi.</summary>
        public int Riga;

        public override string ToString() => $"{Nome} ({Altezza1506:0.##} m, {Certezza.ToString().ToLowerInvariant()})";
    }

    /// <summary>Le righe di altezze-1506.tsv per nome.</summary>
    public sealed class TabellaAltezze
    {
        readonly List<RigaAltezza> righe;
        readonly Dictionary<string, RigaAltezza> perNome = new();

        public TabellaAltezze(List<RigaAltezza> righe)
        {
            this.righe = righe;
            foreach (var riga in righe) perNome[riga.Nome] = riga;
        }

        public IReadOnlyList<RigaAltezza> Righe => righe;

        public bool Prova(string nome, out RigaAltezza riga) => perNome.TryGetValue(nome, out riga);

        public RigaAltezza Di(string nome) =>
            perNome.TryGetValue(nome, out var riga)
                ? riga
                : throw new KeyNotFoundException($"altezze-1506.tsv: manca la riga \"{nome}\"");

        public float Altezza(string nome) => Di(nome).Altezza1506;
    }

    /// <summary>I nomi delle righe "categoria" che i builder leggono.</summary>
    public static class CategorieAltezze
    {
        public const string CasaCentro = "casa centro";
        public const string CasaStradeMaggiori = "casa strade maggiori";
        public const string CasaMura = "casa vicino alle mura";
        public const string CasaCanali = "casa lungo i canali";
        public const string Portico = "portico";
        public const string PianoTerra = "piano terra";
        public const string PianoAlto = "piano alto";
        public const string Sottotetto = "sottotetto";
        public const string Mura = "mura";
        public const string Cassero = "cassero di porta";
        public const string Torresotto = "torresotto";
        public const string Convento = "convento";
        public const string Chiostro = "chiostro";
        public const string Mulino = "mulino";
        public const string Tintoria = "tintoria";

        public static readonly string[] Tutte =
        {
            CasaCentro, CasaStradeMaggiori, CasaMura, CasaCanali, Portico, PianoTerra, PianoAlto, Sottotetto, Mura, Cassero,
            Torresotto, Convento, Chiostro, Mulino, Tintoria,
        };

        /// <summary>La riga delle case di una zona; senza zona vale il centro.</summary>
        public static string Casa(ZonaAltezza zona) => zona switch
        {
            ZonaAltezza.StradeMaggiori => CasaStradeMaggiori,
            ZonaAltezza.Mura => CasaMura,
            ZonaAltezza.Canali => CasaCanali,
            _ => CasaCentro,
        };

        public static readonly ZonaAltezza[] ZoneDelleCase = { ZonaAltezza.Centro, ZonaAltezza.StradeMaggiori, ZonaAltezza.Mura, ZonaAltezza.Canali };
    }
}
