using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace OmbreDiBologna
{
    /// <summary>
    /// Legge una scheda del taccuino da JSON e la valida tutta prima della partita: id, testi e riferimenti mancanti,
    /// riga "oggi" troppo lunga, raggio non positivo, epoche senza testo o con date illeggibili o rovesciate e fatti
    /// senza testo o fonte si fermano qui con un <see cref="FormatException"/> che dice dov'è l'errore.
    /// </summary>
    public static class LettoreTaccuino
    {
        public const int MassimoOggiBreve = 140;

        public static SchedaLuogo Leggi(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new FormatException("la scheda è vuota");
            SchedaLuogo scheda;
            try
            {
                scheda = JsonConvert.DeserializeObject<SchedaLuogo>(json);
            }
            catch (JsonException errore)
            {
                throw new FormatException($"JSON non leggibile: {errore.Message}", errore);
            }
            if (scheda == null) throw new FormatException("la scheda è vuota");

            scheda.Id = Testo(scheda.Id, "manca l'id del luogo");
            var chi = scheda.Id;
            scheda.Nome = Testo(scheda.Nome, $"il luogo \"{chi}\" non ha il nome");
            ValidaRiferimenti(scheda);
            if (scheda.RaggioScoperta <= 0f)
                throw new FormatException($"il luogo \"{chi}\": il raggio di scoperta deve essere maggiore di zero");
            ValidaEpoche(scheda);
            ValidaFatti(scheda);
            scheda.Oggi = Testo(scheda.Oggi, $"il luogo \"{chi}\" non dice cosa se ne vede oggi");
            scheda.OggiBreve = Testo(scheda.OggiBreve, $"il luogo \"{chi}\" non ha la riga \"oggiBreve\" (\"Oggi puoi vedere ...\")");
            if (scheda.OggiBreve.Length > MassimoOggiBreve)
                throw new FormatException(
                    $"il luogo \"{chi}\": la riga \"oggiBreve\" ha {scheda.OggiBreve.Length} caratteri, al massimo {MassimoOggiBreve}");
            scheda.Inventato = Testo(scheda.Inventato, $"il luogo \"{chi}\" non dice cosa è inventato");
            scheda.PrincipaleDi ??= new List<string>();
            return scheda;
        }

        static string Testo(string testo, string errore)
        {
            if (string.IsNullOrWhiteSpace(testo)) throw new FormatException(errore);
            return testo.Trim();
        }

        static void ValidaRiferimenti(SchedaLuogo scheda)
        {
            if (scheda.Riferimenti == null || scheda.Riferimenti.Count == 0)
                throw new FormatException($"il luogo \"{scheda.Id}\" non ha riferimenti per trovarlo sulla pianta");
            var puliti = new List<string>();
            foreach (var riferimento in scheda.Riferimenti)
            {
                var pulito = riferimento?.Trim();
                if (string.IsNullOrEmpty(pulito))
                    throw new FormatException($"il luogo \"{scheda.Id}\" ha un riferimento vuoto");
                puliti.Add(pulito);
            }
            scheda.Riferimenti = puliti;
        }

        static void ValidaEpoche(SchedaLuogo scheda)
        {
            scheda.Epoche ??= new List<EpocaLuogo>();
            foreach (var epoca in scheda.Epoche)
            {
                if (epoca == null) throw new FormatException($"il luogo \"{scheda.Id}\": un'epoca è vuota");
                epoca.Testo = Testo(epoca.Testo, $"il luogo \"{scheda.Id}\": un'epoca senza testo");
                var dal = Data(epoca.Dal, scheda.Id, false);
                var al = Data(epoca.Al, scheda.Id, true);
                if (al < dal)
                    throw new FormatException(
                        $"il luogo \"{scheda.Id}\": l'epoca dal {dal} al {al} finisce prima di cominciare");
                epoca.Dal = dal.ToString();
                epoca.Al = al.ToString();
                epoca.Periodo = new Periodo(dal, al);
            }
        }

        static DataStorica Data(string testo, string chi, bool fine)
        {
            if (string.IsNullOrWhiteSpace(testo))
                throw new FormatException($"il luogo \"{chi}\": una data dell'epoca è vuota");
            try
            {
                return DataStorica.Leggi(testo, fine);
            }
            catch (FormatException errore)
            {
                throw new FormatException($"il luogo \"{chi}\": data illeggibile: {errore.Message}", errore);
            }
        }

        static void ValidaFatti(SchedaLuogo scheda)
        {
            scheda.Fatti ??= new List<FattoLuogo>();
            foreach (var fatto in scheda.Fatti)
            {
                if (fatto == null) throw new FormatException($"il luogo \"{scheda.Id}\": un fatto è vuoto");
                fatto.Testo = Testo(fatto.Testo, $"il luogo \"{scheda.Id}\": un fatto senza testo");
                fatto.Fonte = Testo(fatto.Fonte, $"il luogo \"{scheda.Id}\": un fatto senza fonte");
            }
        }

        /// <summary>
        /// Ogni sigla citata dai fatti deve comparire in <c>Docs/storia-1506.md</c>: un fatto senza la sua fonte non si
        /// mostra nel taccuino.
        /// </summary>
        public static void ControllaFonti(IEnumerable<SchedaLuogo> schede, string testoStoria)
        {
            if (schede == null) throw new ArgumentNullException(nameof(schede));
            if (testoStoria == null) throw new ArgumentNullException(nameof(testoStoria));
            foreach (var scheda in schede)
            {
                if (scheda == null) continue;
                foreach (var fatto in scheda.Fatti ?? new List<FattoLuogo>())
                {
                    var fonte = fatto?.Fonte?.Trim();
                    if (string.IsNullOrEmpty(fonte)) continue;
                    if (!Regex.IsMatch(testoStoria, $@"(?<![A-Za-z0-9-]){Regex.Escape(fonte)}(?![A-Za-z0-9-])"))
                        throw new FormatException(
                            $"il luogo \"{scheda.Id}\" cita la fonte sconosciuta \"{fonte}\", che non è in Docs/storia-1506.md");
                }
            }
        }
    }
}
