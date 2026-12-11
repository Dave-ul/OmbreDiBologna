using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace OmbreDiBologna
{
    /// <summary>Che riga è nei titoli di coda: serve all'aspetto (taglia e colore) più che al testo.</summary>
    public enum TipoRigaTitoli
    {
        Titolo,
        Sottotitolo,
        Voce,
    }

    /// <summary>Una riga dei titoli di coda, già senza sintassi markdown.</summary>
    public readonly struct RigaTitoli
    {
        public RigaTitoli(string testo, TipoRigaTitoli tipo)
        {
            Testo = testo;
            Tipo = tipo;
        }

        public string Testo { get; }

        public TipoRigaTitoli Tipo { get; }
    }

    /// <summary>Le fasi dei titoli di coda: prima il testo finale da solo, poi i crediti che salgono, poi la fine.</summary>
    public enum FaseTitoli
    {
        TestoFinale,
        Crediti,
        Fine,
    }

    /// <summary>
    /// I tempi dei titoli di coda: il testo finale resta da solo per <see cref="SecondiTesto"/>, con la dissolvenza in entrata e
    /// in uscita, poi partono i crediti che scorrono fino alla fine. Saltare il testo (Esc o E) porta subito ai crediti.
    /// </summary>
    public sealed class FasiTitoli
    {
        public const float SecondiTestoPredefiniti = 4f;
        public const float DissolvenzaPredefinita = 0.6f;

        public FasiTitoli(float secondiTesto = SecondiTestoPredefiniti, float dissolvenza = DissolvenzaPredefinita)
        {
            SecondiTesto = secondiTesto > 0f ? secondiTesto : SecondiTestoPredefiniti;
            // Una dissolvenza più lunga di metà del testo non lascerebbe mai il testo pieno.
            Dissolvenza = Math.Clamp(dissolvenza, 0f, SecondiTesto / 2f);
        }

        /// <summary>Secondi in cui il testo finale resta da solo prima che i crediti comincino a salire.</summary>
        public float SecondiTesto { get; }

        /// <summary>Secondi della dissolvenza in entrata e in uscita del testo finale.</summary>
        public float Dissolvenza { get; }

        /// <summary>La fase a quei secondi dall'apertura. I crediti finiscono quando lo dice lo scorrimento.</summary>
        public FaseTitoli Fase(float secondi, bool creditiFiniti)
        {
            if (secondi < SecondiTesto) return FaseTitoli.TestoFinale;
            return creditiFiniti ? FaseTitoli.Fine : FaseTitoli.Crediti;
        }

        /// <summary>Quanto è opaco il testo finale (0..1): sale all'inizio, resta pieno, scende alla fine.</summary>
        public float OpacitaTesto(float secondi)
        {
            if (secondi <= 0f) return Dissolvenza <= 0f ? 1f : 0f;
            if (secondi < Dissolvenza) return secondi / Dissolvenza;
            var uscita = SecondiTesto - secondi;
            if (uscita >= Dissolvenza) return 1f;
            return Math.Clamp(uscita / Dissolvenza, 0f, 1f);
        }

        /// <summary>I secondi passati dall'inizio dei crediti.</summary>
        public float SecondiCrediti(float secondi) => Math.Max(0f, secondi - SecondiTesto);

        /// <summary>I secondi che il testo finale deve durare perché partano i crediti.</summary>
        public float InizioCrediti => SecondiTesto;
    }

    /// <summary>
    /// I titoli di coda dai crediti in markdown: i titoli e le voci si leggono come testo (niente #, ** o backtick) e i link
    /// restano il loro testo, mentre gli indirizzi fra parentesi angolari si leggono per esteso.
    /// </summary>
    public static class TitoliDiCoda
    {
        static readonly Regex Link = new(@"\[([^\]]*)\]\(([^)]*)\)", RegexOptions.Compiled);
        static readonly Regex Angolari = new(@"<([^>]*)>", RegexOptions.Compiled);
        static readonly Regex Spazi = new(@"\s+", RegexOptions.Compiled);

        public static IReadOnlyList<RigaTitoli> Righe(string markdown)
        {
            var righe = new List<RigaTitoli>();
            if (string.IsNullOrWhiteSpace(markdown)) return righe;
            var testo = markdown.Replace("\r\n", "\n").Replace('\r', '\n');
            foreach (var grezza in testo.Split('\n'))
            {
                var riga = grezza.Trim();
                if (riga.Length == 0 || riga.StartsWith("```", StringComparison.Ordinal)) continue;

                var tipo = TipoRigaTitoli.Voce;
                if (riga.StartsWith("#", StringComparison.Ordinal))
                {
                    var livelli = 0;
                    while (livelli < riga.Length && riga[livelli] == '#') livelli++;
                    riga = riga[livelli..].Trim();
                    tipo = livelli == 1 ? TipoRigaTitoli.Titolo : TipoRigaTitoli.Sottotitolo;
                }
                else if (riga.StartsWith("- ", StringComparison.Ordinal) || riga.StartsWith("* ", StringComparison.Ordinal))
                {
                    riga = riga[2..].Trim();
                }

                var pulita = Pulisci(riga);
                if (pulita.Length > 0) righe.Add(new RigaTitoli(pulita, tipo));
            }
            return righe;
        }

        static string Pulisci(string riga)
        {
            var testo = riga.Replace("\\", "");
            testo = Link.Replace(testo, "$1");
            testo = Angolari.Replace(testo, "$1");
            testo = testo.Replace("**", "").Replace("*", "").Replace("`", "");
            return Spazi.Replace(testo, " ").Trim();
        }
    }

    /// <summary>
    /// Lo scorrimento dei titoli di coda: la posizione è la velocità per il tempo, e i titoli sono finiti quando l'ultima riga
    /// è uscita dal bordo in alto (cioè quando si è scorsa tutta l'altezza del testo).
    /// </summary>
    public sealed class Scorrimento
    {
        public const float VelocitaPredefinita = 40f;
        public const float AltezzaTitolo = 44f;
        public const float AltezzaSottotitolo = 34f;
        public const float AltezzaVoce = 24f;

        public Scorrimento(IReadOnlyList<RigaTitoli> righe, float velocita = VelocitaPredefinita)
        {
            Righe = righe ?? Array.Empty<RigaTitoli>();
            Velocita = velocita > 0f ? velocita : VelocitaPredefinita;
            var altezza = 0f;
            foreach (var riga in Righe) altezza += Altezza(riga.Tipo);
            AltezzaTotale = altezza;
        }

        public IReadOnlyList<RigaTitoli> Righe { get; }

        public float Velocita { get; }

        public float AltezzaTotale { get; }

        /// <summary>Secondi che il testo impiega a uscire tutto.</summary>
        public float Durata => AltezzaTotale / Velocita;

        /// <summary>Quanto testo è già scorso dopo quei secondi (minimo zero).</summary>
        public float Posizione(float secondi) => Math.Max(0f, secondi) * Velocita;

        /// <summary>Vero quando l'ultima riga è uscita dal bordo in alto.</summary>
        public bool Finito(float secondi) => Posizione(secondi) >= AltezzaTotale;

        /// <summary>
        /// Come <see cref="Finito(float)"/>, ma con il testo che parte dal fondo di una finestra alta <paramref name="altezzaIniziale"/>:
        /// l'ultima riga esce dal bordo alto dopo l'altezza del testo più quella della finestra.
        /// </summary>
        public bool Finito(float secondi, float altezzaIniziale) =>
            Posizione(secondi) >= AltezzaTotale + Math.Max(0f, altezzaIniziale);

        public static float Altezza(TipoRigaTitoli tipo) => tipo switch
        {
            TipoRigaTitoli.Titolo => AltezzaTitolo,
            TipoRigaTitoli.Sottotitolo => AltezzaSottotitolo,
            _ => AltezzaVoce,
        };
    }
}
