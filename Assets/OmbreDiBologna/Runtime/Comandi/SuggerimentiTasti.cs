using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le abilità che meritano un suggerimento la prima volta che servono. Sono bit della maschera salvata in
    /// <see cref="DatiSalvataggio.SuggerimentiVisti"/>: <see cref="Nessuna"/> vale zero, così una maschera vuota non nasconde niente.
    /// L'ordine dei valori è l'ordine di priorità (prima il movimento, poi il resto).
    /// </summary>
    [Flags]
    public enum Abilita
    {
        Nessuna = 0,
        Muoversi = 1 << 0,
        Guardarsi = 1 << 1,
        CorsaLibera = 1 << 2,
        Salto = 1 << 3,
        Accovacciata = 1 << 4,
        Interagisci = 1 << 5,
        Mappa = 1 << 6,
        Nascondersi = 1 << 7,
        Distrazioni = 1 << 8,
        Attacco = 1 << 9,
        Parata = 1 << 10,
        Schivata = 1 << 11,
        Nuoto = 1 << 12,
        Attrezzi = 1 << 13,
    }

    /// <summary>
    /// I suggerimenti dei tasti: ognuno si mostra la prima volta che serve e mai più, con i tasti presi da
    /// <see cref="ElencoComandi"/> e non scritti a mano. Non escono a raffica: le richieste si mettono in coda, si serve prima
    /// la più importante e tra due suggerimenti passa almeno l'intervallo della config.
    /// </summary>
    public sealed class SuggerimentiTasti
    {
        static readonly Abilita[] Priorita =
        {
            Abilita.Muoversi, Abilita.Guardarsi, Abilita.CorsaLibera, Abilita.Salto, Abilita.Accovacciata,
            Abilita.Interagisci, Abilita.Mappa, Abilita.Nascondersi, Abilita.Distrazioni, Abilita.Attacco,
            Abilita.Parata, Abilita.Schivata, Abilita.Nuoto, Abilita.Attrezzi,
        };

        static readonly int Tutte = CalcolaTutte();

        readonly Dictionary<string, string> tasti;
        readonly float intervallo;
        readonly List<Abilita> coda = new();
        int visti;
        float ultimo = float.NegativeInfinity;

        /// <param name="comandi">Le righe di <see cref="ElencoComandi"/>: da lì vengono i tasti dei testi.</param>
        /// <param name="intervalloSecondi">Secondi minimi tra un suggerimento e il successivo (da <see cref="ConfigHud"/>).</param>
        public SuggerimentiTasti(IReadOnlyList<RigaComando> comandi, float intervalloSecondi)
        {
            tasti = new Dictionary<string, string>(StringComparer.Ordinal);
            if (comandi != null)
                foreach (var riga in comandi)
                    if (riga != null) tasti[riga.Azione] = riga.Tasti;
            intervallo = Math.Max(0f, intervalloSecondi);
        }

        public float Intervallo => intervallo;

        /// <summary>I suggerimenti già mostrati, per il salvataggio: zero vuol dire nessuno.</summary>
        public int Maschera => visti;

        /// <summary>Le abilità che aspettano il loro turno, dalla più importante.</summary>
        public IReadOnlyList<Abilita> InCoda => coda;

        /// <summary>Rilegge la maschera salvata; una maschera negativa (file rovinato) non nasconde niente.</summary>
        public void Imposta(int maschera)
        {
            if (maschera <= 0) return;
            visti = maschera & Tutte;
        }

        public bool Visto(Abilita abilita) => abilita != Abilita.Nessuna && (visti & (int)abilita) != 0;

        /// <summary>
        /// Chiede il suggerimento per un'abilità: entra in coda e, se è il suo momento, torna il testo; altrimenti stringa
        /// vuota (già visto, oppure in attesa dell'intervallo).
        /// </summary>
        public string Chiedi(Abilita abilita, float adesso)
        {
            if (abilita == Abilita.Nessuna || Visto(abilita)) return "";
            Accoda(abilita);
            return Aggiorna(adesso);
        }

        /// <summary>Il suggerimento in coda da mostrare ora: vuoto se la coda è vuota o l'intervallo non è passato.</summary>
        public string Aggiorna(float adesso)
        {
            coda.RemoveAll(Visto);
            if (coda.Count == 0 || adesso - ultimo < intervallo) return "";
            var abilita = coda[0];
            coda.RemoveAt(0);
            ultimo = adesso;
            visti |= (int)abilita;
            return Testo(abilita);
        }

        /// <summary>Il testo italiano di un'abilità, coi tasti della mappa; vuoto per <see cref="Abilita.Nessuna"/>.</summary>
        public string Testo(Abilita abilita) => abilita switch
        {
            Abilita.Muoversi => $"Muoviti con {Tasto(MappaGiocatore.Movimento)}.",
            Abilita.Guardarsi => $"{Tasto(MappaGiocatore.SguardoMouse)} gira la telecamera.",
            Abilita.CorsaLibera =>
                $"Tieni {Tasto(MappaGiocatore.CorsaLibera)} mentre corri: scavalchi gli ostacoli e salti tra i tetti.",
            Abilita.Salto => $"{Tasto(MappaGiocatore.Salto)} salta.",
            Abilita.Accovacciata =>
                $"{Tasto(MappaGiocatore.Accovacciata)} ti accovaccia: sei più silenzioso e dietro i banchi non ti vedono.",
            Abilita.Interagisci => $"{Tasto(MappaGiocatore.Interagisci)} parla, afferra e usa.",
            Abilita.Mappa => $"{Tasto(MappaGiocatore.Mappa)} apre la mappa della città.",
            Abilita.Nascondersi =>
                $"Nella folla o dietro una tenda accovacciati con {Tasto(MappaGiocatore.Accovacciata)}: nessuno ti vede.",
            Abilita.Distrazioni =>
                $"{Tasto(MappaGiocatore.LanciaSasso)} lancia un sasso, {Tasto(MappaGiocatore.GettaMonete)} getta le monete: " +
                "le guardie vanno a vedere.",
            Abilita.Attacco => $"{Tasto(MappaGiocatore.Attacco)} attacca.",
            Abilita.Parata => $"{Tasto(MappaGiocatore.Parata)} para; dopo la parata attacca per il contrattacco.",
            Abilita.Schivata => $"{Tasto(MappaGiocatore.Schivata)} schiva: per un attimo i colpi non ti prendono.",
            Abilita.Nuoto => $"In acqua nuoti con {Tasto(MappaGiocatore.Movimento)}; aggrappati alla sponda per uscire.",
            Abilita.Attrezzi =>
                $"{Tasto(MappaGiocatore.Attrezzo1)}, {Tasto(MappaGiocatore.Attrezzo2)} e {Tasto(MappaGiocatore.Attrezzo3)} " +
                $"scelgono l'attrezzo, {Tasto(MappaGiocatore.UsaAttrezzo)} lo usa.",
            _ => "",
        };

        void Accoda(Abilita abilita)
        {
            if (coda.Contains(abilita)) return;
            var posizione = 0;
            while (posizione < coda.Count && PrioritaDi(coda[posizione]) <= PrioritaDi(abilita)) posizione++;
            coda.Insert(posizione, abilita);
        }

        static int PrioritaDi(Abilita abilita)
        {
            var indice = Array.IndexOf(Priorita, abilita);
            return indice >= 0 ? indice : Priorita.Length;
        }

        string Tasto(string azione) => tasti.TryGetValue(azione, out var valore) ? valore : "";

        static int CalcolaTutte()
        {
            var maschera = 0;
            foreach (Abilita abilita in Enum.GetValues(typeof(Abilita))) maschera |= (int)abilita;
            return maschera;
        }
    }
}
