using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OmbreDiBologna
{
    /// <summary>
    /// Legge le inquadrature delle foto da un file TSV con colonne fisse e una parola "assoluta" facoltativa in fondo:
    /// nome, lat, lon, quota dell'occhio, azimut, beccheggio e campo. Righe vuote e righe con # si saltano.
    /// </summary>
    public static class LettoreInquadrature
    {
        public const string Intestazione = "nome\tlat\tlon\tquota_occhio_m\tazimut_gradi\tbeccheggio_gradi\tcampo_gradi";
        const string Assoluta = "assoluta";
        const char Commento = '#';
        const int Campi = 7;
        const int CampiConAssoluta = Campi + 1;
        const double LatitudineMassima = 90.0;
        const double LongitudineMassima = 180.0;
        static readonly char[] SeparatoriNome = { '/', '\\' };

        public static List<Inquadratura> Leggi(string testo)
        {
            var righe = testo.Replace("\r", "").Split('\n');
            if (righe[0].Trim() != Intestazione)
                throw new FormatException($"inquadrature, riga 1: l'intestazione deve essere \"{Intestazione}\"");
            var esito = new List<Inquadratura>();
            var nomi = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 1; i < righe.Length; i++)
            {
                if (righe[i].Trim().Length == 0 || righe[i].TrimStart()[0] == Commento) continue;
                var inquadratura = Riga(righe[i].Split('\t').Select(c => c.Trim()).ToArray(), i + 1);
                if (!nomi.Add(inquadratura.Nome))
                    throw new FormatException($"inquadrature, riga {i + 1}: il nome \"{inquadratura.Nome}\" è già usato");
                esito.Add(inquadratura);
            }
            return esito.Count > 0 ? esito : throw new FormatException("inquadrature: nessuna riga da fotografare");
        }

        static Inquadratura Riga(string[] campi, int riga)
        {
            if (campi.Length < Campi || campi.Length > CampiConAssoluta || (campi.Length == CampiConAssoluta && campi[Campi] != Assoluta))
                throw new FormatException($"inquadrature, riga {riga}: servono {Campi} campi separati da tabulazioni, più \"{Assoluta}\" facoltativo");
            var nome = Testo(campi, 0, riga);
            if (nome.IndexOfAny(SeparatoriNome) >= 0)
                throw new FormatException($"inquadrature, riga {riga}: il nome \"{nome}\" non può contenere separatori di percorso");
            var lat = Numero(campi, 1, riga);
            var lon = Numero(campi, 2, riga);
            if (Math.Abs(lat) > LatitudineMassima || Math.Abs(lon) > LongitudineMassima)
                throw new FormatException($"inquadrature, riga {riga}: {lat}, {lon} non è un punto del globo");
            var quota = Numero(campi, 3, riga);
            if (quota <= 0.0) throw new FormatException($"inquadrature, riga {riga}: la quota dell'occhio dev'essere positiva");
            var beccheggio = Numero(campi, 5, riga);
            if (Math.Abs(beccheggio) > Inquadratura.BeccheggioMassimo)
                throw new FormatException($"inquadrature, riga {riga}: il beccheggio sta tra -{Inquadratura.BeccheggioMassimo} e {Inquadratura.BeccheggioMassimo} gradi");
            var campo = Numero(campi, 6, riga);
            if (campo <= 0.0 || campo >= Inquadratura.CampoMassimo)
                throw new FormatException($"inquadrature, riga {riga}: il campo dev'essere tra 0 e {Inquadratura.CampoMassimo} gradi");
            return new Inquadratura
            {
                Nome = nome,
                Punto = new PuntoGeo(lat, lon),
                QuotaOcchio = (float)quota,
                Azimut = (float)Numero(campi, 4, riga),
                Beccheggio = (float)beccheggio,
                Campo = (float)campo,
                Assoluta = campi.Length == CampiConAssoluta,
            };
        }

        static string Testo(string[] campi, int indice, int riga) =>
            campi[indice].Length > 0 ? campi[indice] : throw new FormatException($"inquadrature, riga {riga}: il campo {indice + 1} è vuoto");

        static double Numero(string[] campi, int indice, int riga) =>
            double.TryParse(campi[indice].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var valore)
            && !double.IsNaN(valore) && !double.IsInfinity(valore)
                ? valore
                : throw new FormatException($"inquadrature, riga {riga}: \"{campi[indice]}\" non è un numero");
    }
}
