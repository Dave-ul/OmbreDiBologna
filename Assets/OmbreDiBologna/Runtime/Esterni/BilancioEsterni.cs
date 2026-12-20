using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace OmbreDiBologna
{
    /// <summary>
    /// I tetti del bilancio degli asset esterni: figure da <see cref="ConfigMateriali"/>, oggetti e dettagli da
    /// <see cref="ConfigEsterni"/>, texture totali dal tetto delle texture della guida di stile.
    /// </summary>
    public readonly struct TettiEsterni
    {
        public readonly float FiguraVicina;
        public readonly float FiguraMedia;
        public readonly float FiguraSagoma;
        public readonly float Oggetto;
        public readonly float Dettaglio;
        public readonly float TextureMegabyte;

        public TettiEsterni(float figuraVicina, float figuraMedia, float figuraSagoma, float oggetto, float dettaglio,
            float textureMegabyte)
        {
            FiguraVicina = figuraVicina;
            FiguraMedia = figuraMedia;
            FiguraSagoma = figuraSagoma;
            Oggetto = oggetto;
            Dettaglio = dettaglio;
            TextureMegabyte = textureMegabyte;
        }

        public static TettiEsterni Da(ConfigMateriali materiali, ConfigEsterni esterni)
        {
            if (materiali == null) throw new ArgumentNullException(nameof(materiali));
            if (esterni == null) throw new ArgumentNullException(nameof(esterni));
            return new TettiEsterni(materiali.TriangoliPerFiguraVicina, materiali.TriangoliPerFiguraMedia,
                materiali.TriangoliPerFiguraSagoma, esterni.TriangoliOggetto, esterni.TriangoliDettaglio,
                materiali.MegabyteTextureMassimi);
        }
    }

    /// <summary>La misura di un asset per il bilancio esterni: nome, tipo, triangoli per ogni LOD (LOD0 in testa) e byte di texture.</summary>
    public sealed class RigaMisuraEsterno
    {
        public string Asset;
        public string Tipo;
        public int[] TriangoliLod = Array.Empty<int>();
        public long ByteTexture;
        /// <summary>Il singolo pezzo resta nel TSV solo come informazione: non entra nel bilancio con i tetti.</summary>
        public bool SoloInformazione;
    }

    /// <summary>Il confronto di un asset coi tetti della sua categoria, più i LOD che mancano.</summary>
    public sealed class ConfrontoEsterno
    {
        public readonly RigaMisuraEsterno Riga;
        public readonly IReadOnlyList<VoceBilancio> Voci;
        public readonly IReadOnlyList<string> LodiMancanti;

        public ConfrontoEsterno(RigaMisuraEsterno riga, List<VoceBilancio> voci, List<string> lodiMancanti)
        {
            Riga = riga;
            Voci = voci;
            LodiMancanti = lodiMancanti;
        }

        /// <summary>Fuori se una voce supera il tetto o se manca un LOD atteso.</summary>
        public bool Fuori => LodiMancanti.Count > 0 || Voci.Any(v => v.Fuori);
    }

    /// <summary>L'esito completo: righe del TSV (i fuori in fondo), confronti, totale delle texture e LOD mancanti.</summary>
    public sealed class EsitoBilancioEsterni
    {
        public readonly IReadOnlyList<RigaMisuraEsterno> Righe;
        public readonly IReadOnlyList<ConfrontoEsterno> Confronti;
        public readonly VoceBilancio TextureTotali;
        public readonly IReadOnlyList<VoceBilancio> Voci;
        public readonly IReadOnlyList<VoceBilancio> Fuori;
        public readonly IReadOnlyList<string> LodiMancanti;
        public readonly IReadOnlyList<string> RigheAsset;
        public readonly IReadOnlyList<string> RigheOrdinate;
        public readonly string Testo;

        internal EsitoBilancioEsterni(IReadOnlyList<RigaMisuraEsterno> righe, IReadOnlyList<ConfrontoEsterno> confronti,
            VoceBilancio textureTotali, IReadOnlyList<VoceBilancio> voci, IReadOnlyList<string> lodiMancanti,
            IReadOnlyList<string> righeAsset, IReadOnlyList<string> righeOrdinate, string testo)
        {
            Righe = righe;
            Confronti = confronti;
            TextureTotali = textureTotali;
            Voci = voci;
            Fuori = BilancioGrafico.Fuori(voci);
            LodiMancanti = lodiMancanti;
            RigheAsset = righeAsset;
            RigheOrdinate = righeOrdinate;
            Testo = testo;
        }
    }

    /// <summary>
    /// Il bilancio puro degli asset esterni: da una riga per asset (nome, tipo, triangoli per ogni LOD, byte di texture)
    /// confronta i numeri coi tetti di <see cref="BilancioGrafico"/> per categoria e scrive il TSV. Personaggi: LOD0
    /// contro la figura vicina, il primo LOD dopo il LOD0 contro la figura a media distanza, l'ultimo LOD contro la
    /// sagoma lontana; oggetti e dettagli contro i loro tetti; texture totali contro il tetto delle texture. Non tocca Unity.
    /// </summary>
    public static class BilancioEsterni
    {
        public const string VoceLod0 = "LOD0";
        public const string VoceLodMedio = "LOD medio";
        public const string VoceLodUltimo = "LOD ultimo";
        public const string VoceTriangoli = "triangoli";
        public const string VoceTextureTotali = "texture totali";
        public const string AssetTotale = "TOTALE";
        public const string EsitoMancante = "mancante";
        public const string IntestazioneAsset = "# asset\ttipo\ttriangoli_lod\tbyte_texture";
        public const string Intestazione =
            "# asset\ttipo\ttriangoli_lod\tbyte_texture\tvoce\tmisurato\ttetto\tesito";

        /// <summary>Valuta tutte le righe, scrive il TSV e mette in fondo le righe fuori bilancio (e i LOD mancanti).</summary>
        public static EsitoBilancioEsterni Calcola(IEnumerable<RigaMisuraEsterno> righe, TettiEsterni tetti)
        {
            if (righe == null) throw new ArgumentNullException(nameof(righe));
            var misure = new List<RigaMisuraEsterno>();
            var confronti = new List<ConfrontoEsterno>();
            var voci = new List<VoceBilancio>();
            var mancanti = new List<string>();
            var righeAsset = new List<string>();
            var byteTotali = 0L;
            var numero = 0;
            foreach (var grezza in righe)
            {
                var riga = Valida(grezza, numero++);
                misure.Add(riga);
                righeAsset.Add($"{riga.Asset}\t{riga.Tipo}\t{Lodi(riga.TriangoliLod)}\t{riga.ByteTexture}");
                var confronto = Confronta(riga, tetti);
                confronti.Add(confronto);
                voci.AddRange(confronto.Voci);
                foreach (var lod in confronto.LodiMancanti) mancanti.Add($"{riga.Asset}: {lod}");
                byteTotali += riga.ByteTexture;
            }
            var textureTotali = new VoceBilancio(VoceTextureTotali, ByteInMegabyte(byteTotali), tetti.TextureMegabyte);
            voci.Add(textureTotali);
            var righeOrdinate = Ordina(confronti, textureTotali, byteTotali, tetti);
            var testo = ComponiTesto(righeAsset, righeOrdinate, voci, mancanti);
            return new EsitoBilancioEsterni(misure, confronti, textureTotali, voci, mancanti, righeAsset,
                righeOrdinate, testo);
        }

        /// <summary>Il confronto di un solo asset coi tetti della sua categoria.</summary>
        public static ConfrontoEsterno Confronta(RigaMisuraEsterno riga, TettiEsterni tetti)
        {
            Valida(riga, 0);
            if (riga.SoloInformazione) return new ConfrontoEsterno(riga, new List<VoceBilancio>(), new List<string>());
            var lods = riga.TriangoliLod ?? Array.Empty<int>();
            var voci = new List<VoceBilancio>();
            var mancanti = new List<string>();
            switch (riga.Tipo)
            {
                case LettoreEsterni.TipoPersonaggio:
                    if (lods.Length == 0)
                    {
                        mancanti.Add(VoceLod0);
                        mancanti.Add(VoceLodMedio);
                        mancanti.Add(VoceLodUltimo);
                        break;
                    }
                    voci.Add(new VoceBilancio(VoceLod0, lods[0], tetti.FiguraVicina));
                    if (lods.Length >= 2)
                    {
                        voci.Add(new VoceBilancio(VoceLodMedio, lods[1], tetti.FiguraMedia));
                        voci.Add(new VoceBilancio(VoceLodUltimo, lods[lods.Length - 1], tetti.FiguraSagoma));
                    }
                    else
                    {
                        mancanti.Add(VoceLodMedio);
                        mancanti.Add(VoceLodUltimo);
                    }
                    break;
                case LettoreEsterni.TipoOggetto:
                    voci.Add(new VoceBilancio(VoceTriangoli, Lod(lods, 0), tetti.Oggetto));
                    break;
                case LettoreEsterni.TipoDettaglio:
                    voci.Add(new VoceBilancio(VoceTriangoli, Lod(lods, 0), tetti.Dettaglio));
                    break;
            }
            return new ConfrontoEsterno(riga, voci, mancanti);
        }

        static RigaMisuraEsterno Valida(RigaMisuraEsterno riga, int indice)
        {
            if (riga == null) throw new FormatException($"Riga {indice + 1}: manca la misura dell'asset.");
            if (string.IsNullOrWhiteSpace(riga.Asset)) throw new FormatException($"Riga {indice + 1}: manca il nome dell'asset.");
            if (string.IsNullOrWhiteSpace(riga.Tipo) || Array.IndexOf(LettoreEsterni.TipiAmmessi, riga.Tipo) < 0)
                throw new FormatException($"Riga {indice + 1}: tipo non ammesso '{riga.Tipo}'.");
            if (riga.ByteTexture < 0) throw new FormatException($"Riga {indice + 1}: byte di texture negativi.");
            if (riga.TriangoliLod != null)
                foreach (var triangoli in riga.TriangoliLod)
                    if (triangoli < 0) throw new FormatException($"Riga {indice + 1}: triangoli negativi.");
            return riga;
        }

        static float Lod(int[] lods, int indice) => lods.Length > indice ? lods[indice] : 0f;

        static float ByteInMegabyte(long byteTotali) => byteTotali / (1024f * 1024f);

        /// <summary>Le righe del TSV: prima quelle dentro, poi i fuori e i LOD mancanti; l'ordine d'arrivo resta dentro ognuno.</summary>
        static List<string> Ordina(IReadOnlyList<ConfrontoEsterno> confronti, VoceBilancio textureTotali,
            long byteTotali, TettiEsterni tetti)
        {
            var dentro = new List<string>();
            var fuori = new List<string>();
            foreach (var confronto in confronti)
            {
                var riga = confronto.Riga;
                var prefisso = $"{riga.Asset}\t{riga.Tipo}\t{Lodi(riga.TriangoliLod)}\t{riga.ByteTexture}";
                if (confronto.Voci.Count == 0 && confronto.LodiMancanti.Count == 0) continue;
                var destinazione = confronto.Fuori ? fuori : dentro;
                foreach (var voce in confronto.Voci)
                    destinazione.Add($"{prefisso}\t{BilancioGrafico.Riga(voce)}");
                foreach (var mancante in confronto.LodiMancanti)
                    destinazione.Add($"{prefisso}\t{mancante}\t-\t{Numero(TettoMancante(mancante, tetti))}\t{EsitoMancante}");
            }
            var totale = $"{AssetTotale}\t\t\t{byteTotali}\t{BilancioGrafico.Riga(textureTotali)}";
            (textureTotali.Fuori ? fuori : dentro).Add(totale);
            var ordinate = new List<string>(dentro.Count + fuori.Count);
            ordinate.AddRange(dentro);
            ordinate.AddRange(fuori);
            return ordinate;
        }

        static float TettoMancante(string voce, TettiEsterni tetti) => voce switch
        {
            VoceLod0 => tetti.FiguraVicina,
            VoceLodMedio => tetti.FiguraMedia,
            VoceLodUltimo => tetti.FiguraSagoma,
            _ => 0f,
        };

        static string Lodi(int[] lods) => lods == null || lods.Length == 0
            ? string.Empty
            : string.Join("/", lods.Select(t => t.ToString(CultureInfo.InvariantCulture)));

        static string Numero(float valore) => valore.ToString("0.##", CultureInfo.InvariantCulture);

        static string ComponiTesto(IReadOnlyList<string> righeAsset, IReadOnlyList<string> righeOrdinate,
            IReadOnlyList<VoceBilancio> voci, IReadOnlyList<string> mancanti)
        {
            var testo = new StringBuilder();
            testo.AppendLine(IntestazioneAsset);
            foreach (var riga in righeAsset) testo.AppendLine(riga);
            testo.AppendLine();
            testo.AppendLine(Intestazione);
            foreach (var riga in righeOrdinate) testo.AppendLine(riga);
            testo.AppendLine();
            testo.AppendLine("# fuori bilancio");
            foreach (var voce in BilancioGrafico.Fuori(voci)) testo.AppendLine(BilancioGrafico.Riga(voce));
            foreach (var lod in mancanti) testo.AppendLine($"{lod}\t{EsitoMancante}");
            return testo.ToString();
        }
    }
}
