using System.Text;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Che cosa mostra l'indicatore di una guardia: niente, sospetto, ricerca o allarme.</summary>
    public enum CategoriaIndicatore { Nessuno, Sospetto, Ricerca, Allarme }

    /// <summary>I testi e le categorie dell'HUD, senza MonoBehaviour né UI Toolkit.</summary>
    public static class TestoHud
    {
        const char StellaPiena = '\u2605';
        const char StellaVuota = '\u2606';

        /// <summary>La salute come frazione 0..1 della massima; senza massimo vale zero.</summary>
        public static float FrazioneSalute(float salute, float massima) =>
            massima <= 0f ? 0f : Mathf.Clamp01(salute / massima);

        /// <summary>Le stelle della notorietà: piene per il livello, vuote fino al massimo.</summary>
        public static string Notorieta(int livello, int massimo)
        {
            var piene = Mathf.Clamp(livello, 0, Mathf.Max(0, massimo));
            var stelle = new StringBuilder(Mathf.Max(0, massimo));
            for (var i = 0; i < massimo; i++) stelle.Append(i < piene ? StellaPiena : StellaVuota);
            return stelle.ToString();
        }

        public static string NomeAttrezzo(TipoAttrezzo tipo) => tipo switch
        {
            TipoAttrezzo.Fumo => "Fumo",
            TipoAttrezzo.Rampino => "Rampino",
            _ => "Coltelli",
        };

        /// <summary>Il nome di un punto accorciato per la bussola: oltre i caratteri dati taglia e mette i puntini.</summary>
        public static string NomeCorto(string nome, int caratteri)
        {
            if (string.IsNullOrEmpty(nome) || caratteri <= 0) return "";
            if (nome.Length <= caratteri) return nome;
            return caratteri == 1 ? "\u2026" : nome[..(caratteri - 1)] + "\u2026";
        }

        /// <summary>La scorta come "quanti/massimi".</summary>
        public static string Scorta(int quanti, int massimi) => $"{Mathf.Max(0, quanti)}/{Mathf.Max(0, massimi)}";

        /// <summary>Il segno dell'obiettivo sulla striscia: "Obiettivo · 42 m".</summary>
        public static string Obiettivo(float distanza) =>
            $"Obiettivo \u00b7 {Mathf.Max(0, Mathf.RoundToInt(distanza))} m";

        /// <summary>
        /// La categoria dell'indicatore: in caccia è allarme, in ricerca ricerca, con sospetto almeno al minimo sospetto;
        /// tranquilla e sotto il minimo niente.
        /// </summary>
        public static CategoriaIndicatore Categoria(float sospetto, StatoGuardia stato, float sospettoMinimo) => stato switch
        {
            StatoGuardia.InCaccia => CategoriaIndicatore.Allarme,
            StatoGuardia.Ricerca => CategoriaIndicatore.Ricerca,
            _ => sospetto >= sospettoMinimo ? CategoriaIndicatore.Sospetto : CategoriaIndicatore.Nessuno,
        };
    }
}
