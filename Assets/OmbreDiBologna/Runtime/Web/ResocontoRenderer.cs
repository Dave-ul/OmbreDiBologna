using System.Collections.Generic;
using System.Linq;

namespace OmbreDiBologna
{
    /// <summary>
    /// Un renderer letto nella scena per il resoconto dell'8.1: il percorso nella gerarchia, i triangoli della mesh, le
    /// sotto-mesh, se fa ombra e se la telecamera lo vede, e l'ingombro nel mondo (centro e dimensioni).
    /// </summary>
    public readonly struct DatoRenderer
    {
        public DatoRenderer(string percorso, long triangoli, int sottoMesh, int materiali, bool ombre, bool visibile,
            double centroX, double centroY, double centroZ, double larghezza, double altezza, double profondita)
        {
            Percorso = percorso;
            Triangoli = triangoli;
            SottoMesh = sottoMesh;
            Materiali = materiali;
            Ombre = ombre;
            Visibile = visibile;
            CentroX = centroX;
            CentroY = centroY;
            CentroZ = centroZ;
            Larghezza = larghezza;
            Altezza = altezza;
            Profondita = profondita;
        }

        public string Percorso { get; }
        public long Triangoli { get; }
        public int SottoMesh { get; }
        public int Materiali { get; }
        public bool Ombre { get; }
        public bool Visibile { get; }
        public double CentroX { get; }
        public double CentroY { get; }
        public double CentroZ { get; }
        public double Larghezza { get; }
        public double Altezza { get; }
        public double Profondita { get; }
    }

    /// <summary>Una luce accesa nella scena: nome, tipo di Unity, se proietta ombre, portata e intensità.</summary>
    public readonly struct DatoLuce
    {
        public DatoLuce(string nome, string tipo, bool ombre, double range, double intensita)
        {
            Nome = nome;
            Tipo = tipo;
            Ombre = ombre;
            Range = range;
            Intensita = intensita;
        }

        public string Nome { get; }
        public string Tipo { get; }
        public bool Ombre { get; }
        public double Range { get; }
        public double Intensita { get; }
    }

    /// <summary>La pipeline in uso: asset, distanza delle ombre, cascate, risoluzione della shadow map e livello di qualità.</summary>
    public readonly struct DatoPipeline
    {
        public DatoPipeline(string nome, double distanzaOmbre, int cascate, int risoluzioneShadowMap, string qualita)
        {
            Nome = nome;
            DistanzaOmbre = distanzaOmbre;
            Cascate = cascate;
            RisoluzioneShadowMap = risoluzioneShadowMap;
            Qualita = qualita;
        }

        public string Nome { get; }
        public double DistanzaOmbre { get; }
        public int Cascate { get; }
        public int RisoluzioneShadowMap { get; }
        public string Qualita { get; }
    }

    /// <summary>La somma di una famiglia di renderer: triangoli che si vedono, triangoli che fanno ombra, renderer e materiali.</summary>
    public readonly struct FamigliaRenderer
    {
        public FamigliaRenderer(string famiglia, long triangoliVisibili, long triangoliOmbre, int renderer, int materiali)
        {
            Famiglia = famiglia;
            TriangoliVisibili = triangoliVisibili;
            TriangoliOmbre = triangoliOmbre;
            Renderer = renderer;
            Materiali = materiali;
        }

        public string Famiglia { get; }
        public long TriangoliVisibili { get; }
        public long TriangoliOmbre { get; }
        public int Renderer { get; }
        public int Materiali { get; }
    }

    /// <summary>
    /// Il resoconto dei renderer della prova profilo (<c>-prova profilo</c>), scritto in <c>&lt;uscita&gt;.renderer.tsv</c> a
    /// metà misura: quali renderer pesano, raggruppati per famiglia della gerarchia (il primo livello, o i primi due quando
    /// la gerarchia scende), con i triangoli che si vedono e quelli che fanno ombra. In testa stanno le luci accese e la
    /// pipeline in uso con la sua qualità, perché triangoli e ombre si spiegano solo con quelle.
    /// </summary>
    public static class ResocontoRenderer
    {
        public const string SenzaNome = "(senza nome)";
        public const string IntestazioneFamiglie = "famiglia\ttriVisibili\ttriOmbre\trenderer\tmateriali";
        public const string IntestazioneRenderer =
            "percorso\ttriangoli\tsottomesh\tmateriali\tombre\tvisibile\tcentroX\tcentroY\tcentroZ\tlarghezza\taltezza\tprofondita";
        const char Separatore = '\t';

        /// <summary>
        /// La famiglia di un percorso nella gerarchia: il primo livello (<c>Citta</c>), oppure i primi due quando la
        /// gerarchia scende (<c>Citta/Aspetto/...</c> dà <c>Citta/Aspetto</c>).
        /// </summary>
        public static string FamigliaDi(string percorso)
        {
            if (string.IsNullOrWhiteSpace(percorso)) return SenzaNome;
            var pezzi = percorso.Replace('\\', '/').Split('/').Where(pezzo => pezzo.Length > 0).ToArray();
            if (pezzi.Length == 0) return SenzaNome;
            if (pezzi.Length <= 2) return pezzi[0];
            return pezzi[0] + "/" + pezzi[1];
        }

        /// <summary>
        /// Le famiglie con le loro somme, dalla più pesante di triangoli visibili; a pari peso l'ordine alfabetico, così il
        /// file è sempre lo stesso a parità di scena. I triangoli contano solo se la telecamera li vede, quelli che fanno
        /// ombra contano anche fuori vista (la shadow map li disegna lo stesso).
        /// </summary>
        public static IReadOnlyList<FamigliaRenderer> Raggruppa(IEnumerable<DatoRenderer> renderer)
        {
            var somme = new Dictionary<string, FamigliaRenderer>();
            if (renderer != null)
            {
                foreach (var dato in renderer)
                {
                    var famiglia = FamigliaDi(dato.Percorso);
                    somme.TryGetValue(famiglia, out var prima);
                    somme[famiglia] = new FamigliaRenderer(
                        famiglia,
                        prima.TriangoliVisibili + (dato.Visibile ? dato.Triangoli : 0L),
                        prima.TriangoliOmbre + (dato.Ombre ? dato.Triangoli : 0L),
                        prima.Renderer + 1,
                        prima.Materiali + dato.Materiali);
                }
            }
            return somme.Values
                .OrderByDescending(famiglia => famiglia.TriangoliVisibili)
                .ThenBy(famiglia => famiglia.Famiglia, System.StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>
        /// Il documento del resoconto: la riga di testa con il numero di luci, la qualità e la pipeline, una riga per luce,
        /// poi le famiglie dal più pesante e tutti i renderer dal più pesante.
        /// </summary>
        public static string Documento(DatoPipeline pipeline, IEnumerable<DatoLuce> luci, IEnumerable<DatoRenderer> renderer)
        {
            var elencoLuci = luci == null ? new List<DatoLuce>() : luci.ToList();
            var elencoRenderer = renderer == null ? new List<DatoRenderer>() : renderer.ToList();
            var righe = new List<string>
            {
                $"prova profilo, resoconto dei renderer; luci attive: {elencoLuci.Count}, luci con ombre: " +
                $"{elencoLuci.Count(luce => luce.Ombre)}",
                "# qualita" + Separatore + pipeline.Qualita,
                "# pipeline" + Separatore + pipeline.Nome + Separatore + "distanzaOmbre=" + Numero.Testo(pipeline.DistanzaOmbre) +
                Separatore + "cascate=" + pipeline.Cascate + Separatore + "shadowMap=" + pipeline.RisoluzioneShadowMap,
            };
            righe.AddRange(elencoLuci.Select(luce =>
                "# luce" + Separatore + luce.Nome + Separatore + luce.Tipo + Separatore + "ombre=" + (luce.Ombre ? "si" : "no") +
                Separatore + "range=" + Numero.Testo(luce.Range) + Separatore + "intensita=" + Numero.Testo(luce.Intensita, 2)));
            righe.Add(IntestazioneFamiglie);
            righe.AddRange(Raggruppa(elencoRenderer).Select(famiglia =>
                famiglia.Famiglia + Separatore + famiglia.TriangoliVisibili + Separatore + famiglia.TriangoliOmbre +
                Separatore + famiglia.Renderer + Separatore + famiglia.Materiali));
            righe.Add(IntestazioneRenderer);
            righe.AddRange(elencoRenderer
                .OrderByDescending(dato => dato.Visibile ? dato.Triangoli : 0L)
                .ThenBy(dato => dato.Percorso, System.StringComparer.Ordinal)
                .Select(dato => string.Join(Separatore, new[]
                {
                    dato.Percorso,
                    Intero(dato.Triangoli),
                    Intero(dato.SottoMesh),
                    Intero(dato.Materiali),
                    "ombre=" + (dato.Ombre ? "si" : "no"),
                    "visibile=" + (dato.Visibile ? "si" : "no"),
                    Numero.Testo(dato.CentroX, 2),
                    Numero.Testo(dato.CentroY, 2),
                    Numero.Testo(dato.CentroZ, 2),
                    Numero.Testo(dato.Larghezza, 2),
                    Numero.Testo(dato.Altezza, 2),
                    Numero.Testo(dato.Profondita, 2),
                })));
            return string.Join("\n", righe) + "\n";
        }

        /// <summary>Un intero con il punto e senza decimali; i negativi (non dovrebbero esserci) valgono zero.</summary>
        public static string Intero(long valore) => valore < 0 ? "0" : valore.ToString("0");
    }
}
