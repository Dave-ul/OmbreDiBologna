using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Come dare le coordinate di texture a un pezzo: proiezione a scatola, fascia del trim sheet o riquadro dell'atlante.</summary>
    public enum TipoProiezione
    {
        Scatola,
        Fascia,
        Atlante,
        /// <summary>UV già pronte (per esempio un riquadro di una texture di stemmi): non si toccano.</summary>
        Diretta,
    }

    /// <summary>
    /// Dalla tinta del materiale al tipo di proiezione e alla superficie della guida di stile. Le regole stanno qui,
    /// pure, così il builder che unisce gli isolati e i test leggono la stessa scelta.
    /// </summary>
    public static class SceltaUv
    {
        /// <summary>Le finestre semplici dei cubi della facciata passano all'atlante con il nome del materiale nuovo.</summary>
        public const string NomeAtlante = "Atlante";
        public const string NomeCornice = "Cornice";
        public const string NomeFinestre = "Finestre";
        public const string PrefissoTinta = "Tinta_";
        public const string NomeStemmi = "Stemmi";

        /// <summary>La fascia del trim sheet per cornici, marcapiani, davanzali e architravi: cotto, come nel 1506.</summary>
        public const string FasciaCornici = "Cotto";
        public const string FasciaLegno = "Legno";
        public const string FasciaMacigno = "Macigno";

        /// <summary>I prefissi dei materiali che la guida di stile veste con una texture: vogliono gli UV in metri.</summary>
        public static readonly string[] PrefissiStile = { "Citta_", "Mura_", "Canali_", "Luoghi_" };

        /// <summary>
        /// Vero se il materiale è uno di quelli della guida di stile: i pezzi delle missioni con questi materiali tengono
        /// gli UV 0-1 del cubo e vanno rifatti (<see cref="RegoleUvPezzi"/>).
        /// </summary>
        public static bool Conosciuto(string materiale)
        {
            if (string.IsNullOrEmpty(materiale)) return false;
            foreach (var prefisso in PrefissiStile)
                if (materiale.StartsWith(prefisso, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Quanti metri copre una ripetizione del trim sheet lungo il pezzo.</summary>
        public const float MetriTrimSheet = 2f;

        /// <summary>Fianchi e spalle delle finestre: macigno pieno, senza disegno.</summary>
        public const string RiquadroNeutro = AtlanteEdifici.Macigno;

        /// <summary>I disegni di finestra che l'atlante può dare, scelti dal seme della casa.</summary>
        public static readonly string[] RiquadriFinestra =
        {
            AtlanteEdifici.FinestraArcoAcuto, AtlanteEdifici.FinestraArcoRibassato,
            AtlanteEdifici.Bifora, AtlanteEdifici.Inferriata,
        };

        public static TipoProiezione Proiezione(string materiale)
        {
            if (string.IsNullOrEmpty(materiale)) return TipoProiezione.Scatola;
            if (materiale.Contains(NomeStemmi)) return TipoProiezione.Diretta;
            if (materiale.Contains(NomeCornice)) return TipoProiezione.Fascia;
            if (materiale.Contains(NomeAtlante) || materiale.Contains(NomeFinestre)) return TipoProiezione.Atlante;
            return TipoProiezione.Scatola;
        }

        /// <summary>La superficie della configurazione da cui il materiale prende la ripetizione, per la proiezione a scatola.</summary>
        public static TipoSuperficie Superficie(string materiale)
        {
            if (string.IsNullOrEmpty(materiale)) return TipoSuperficie.Intonaco;
            if (materiale.Contains("IntonacoScrostato")) return TipoSuperficie.IntonacoScrostato;
            if (materiale.Contains("Mattone")) return TipoSuperficie.Mattone;
            if (materiale.Contains("Neve")) return TipoSuperficie.CoppiNeve;
            if (materiale.Contains("Coppi")) return TipoSuperficie.Coppi;
            if (materiale.Contains("Cotto")) return TipoSuperficie.Cotto;
            if (materiale.Contains("Legno")) return TipoSuperficie.Legno;
            if (materiale.Contains("Pietra") || materiale.Contains("Macigno") || materiale.Contains("Marmo"))
                return TipoSuperficie.Macigno;
            if (materiale.Contains("Selciato") || materiale.Contains("Lastricato")) return TipoSuperficie.Selciato;
            if (materiale.Contains("Orto")) return TipoSuperficie.Orto;
            if (materiale.Contains("Terra")) return TipoSuperficie.TerraBattuta;
            if (materiale.Contains("Acqua")) return TipoSuperficie.Acqua;
            // Le tinture dei tintori sono acqua con il colore della vasca: stessa ripetizione dell'acqua.
            if (materiale.Contains("Robbia") || materiale.Contains("Guado")) return TipoSuperficie.Acqua;
            return TipoSuperficie.Intonaco;
        }

        public static string Fascia(string materiale) => FasciaCornici;

        /// <summary>Il disegno di finestra del seme dato: sempre lo stesso per la stessa casa.</summary>
        public static string RiquadroFinestra(int seme)
        {
            var indice = (int)((uint)SemePositivo(seme) % (uint)RiquadriFinestra.Length);
            return RiquadriFinestra[indice];
        }

        /// <summary>Vero se la mesh non porta coordinate utili: niente UV o tutte a zero (i cubi primitivi hanno zeri).</summary>
        public static bool UvDaRicalcolare(Vector2[] uv)
        {
            if (uv == null || uv.Length == 0) return true;
            foreach (var coordinata in uv)
                if (coordinata != Vector2.zero) return false;
            return true;
        }

        /// <summary>Numero intero di ripetizioni da aggiungere alle UV (0-7 per asse) perché ogni casa abbia la sua sfalsatura.</summary>
        public static Vector2 Sfalsamento(int seme)
        {
            var s = (uint)(seme == int.MinValue ? 0 : seme);
            return new Vector2(s & 7u, (s >> 3) & 7u);
        }

        /// <summary>Seme stabile da un nome: non usa GetHashCode, che cambia a ogni avvio del processo.</summary>
        public static int Seme(string nome)
        {
            if (string.IsNullOrEmpty(nome)) return 0;
            var seme = 17;
            foreach (var carattere in nome) seme = unchecked(seme * 31 + carattere);
            return seme;
        }

        static int SemePositivo(int seme) => seme == int.MinValue ? 0 : Math.Abs(seme);
    }
}
