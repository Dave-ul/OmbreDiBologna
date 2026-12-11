using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace OmbreDiBologna
{
    /// <summary>I gruppi della schermata dei comandi, nell'ordine in cui si leggono.</summary>
    public enum GruppoComandi
    {
        Movimento,
        Furtivita,
        Combattimento,
        AttrezziEDistrazioni,
        Interfaccia,
    }

    /// <summary>Una riga della schermata dei comandi: che cosa si fa, in che gruppo e con quali tasti.</summary>
    public sealed class RigaComando
    {
        public RigaComando(GruppoComandi gruppo, string azione, string etichetta, string tasti)
        {
            Gruppo = gruppo;
            Azione = azione;
            Etichetta = etichetta;
            Tasti = tasti;
        }

        public GruppoComandi Gruppo { get; }
        /// <summary>Il nome dell'azione di <see cref="MappaGiocatore"/>.</summary>
        public string Azione { get; }
        /// <summary>Che cosa fa, in italiano.</summary>
        public string Etichetta { get; }
        /// <summary>I tasti leggibili ("W A S D", "Maiusc", "Clic sinistro / F"): zero se l'azione non ne ha.</summary>
        public string Tasti { get; }
    }

    /// <summary>
    /// L'elenco dei comandi letto dalla mappa vera dell'Input System, così la schermata dei tasti e i suggerimenti non
    /// possono dire un tasto diverso da quello che il gioco ascolta. Tastiera e mouse vengono prima; la levetta solo per le
    /// azioni che non hanno altro.
    /// </summary>
    public static class ElencoComandi
    {
        sealed class Voce
        {
            public GruppoComandi Gruppo;
            public string Etichetta;
            public int Ordine;
        }

        /// <summary>Le etichette italiane: un'azione senza voce è un errore, non una riga vuota.</summary>
        static readonly Dictionary<string, Voce> Voci = new(StringComparer.Ordinal)
        {
            [MappaGiocatore.Movimento] = new() { Gruppo = GruppoComandi.Movimento, Etichetta = "Muoversi", Ordine = 0 },
            [MappaGiocatore.SguardoMouse] = new() { Gruppo = GruppoComandi.Movimento, Etichetta = "Guardarsi col mouse", Ordine = 1 },
            [MappaGiocatore.SguardoStick] = new() { Gruppo = GruppoComandi.Movimento, Etichetta = "Guardarsi con la levetta", Ordine = 2 },
            [MappaGiocatore.CorsaLibera] = new() { Gruppo = GruppoComandi.Movimento, Etichetta = "Correre e saltare tra i tetti", Ordine = 3 },
            [MappaGiocatore.Salto] = new() { Gruppo = GruppoComandi.Movimento, Etichetta = "Saltare", Ordine = 4 },
            [MappaGiocatore.Accovacciata] = new() { Gruppo = GruppoComandi.Furtivita, Etichetta = "Accovacciarsi e nascondersi", Ordine = 0 },
            [MappaGiocatore.Interagisci] = new() { Gruppo = GruppoComandi.Furtivita, Etichetta = "Parlare, afferrare, usare", Ordine = 1 },
            [MappaGiocatore.Attacco] = new() { Gruppo = GruppoComandi.Combattimento, Etichetta = "Attaccare", Ordine = 0 },
            [MappaGiocatore.Parata] = new() { Gruppo = GruppoComandi.Combattimento, Etichetta = "Parare e contrattaccare", Ordine = 1 },
            [MappaGiocatore.Schivata] = new() { Gruppo = GruppoComandi.Combattimento, Etichetta = "Schivare", Ordine = 2 },
            [MappaGiocatore.CambiaArma] = new() { Gruppo = GruppoComandi.Combattimento, Etichetta = "Cambiare arma", Ordine = 3 },
            [MappaGiocatore.Attrezzo1] = new() { Gruppo = GruppoComandi.AttrezziEDistrazioni, Etichetta = "Scegliere i coltelli", Ordine = 0 },
            [MappaGiocatore.Attrezzo2] = new() { Gruppo = GruppoComandi.AttrezziEDistrazioni, Etichetta = "Scegliere il fumo", Ordine = 1 },
            [MappaGiocatore.Attrezzo3] = new() { Gruppo = GruppoComandi.AttrezziEDistrazioni, Etichetta = "Scegliere il rampino", Ordine = 2 },
            [MappaGiocatore.UsaAttrezzo] = new() { Gruppo = GruppoComandi.AttrezziEDistrazioni, Etichetta = "Usare l'attrezzo", Ordine = 3 },
            [MappaGiocatore.ScorreAttrezzi] = new() { Gruppo = GruppoComandi.AttrezziEDistrazioni, Etichetta = "Girare la ruota degli attrezzi", Ordine = 4 },
            [MappaGiocatore.LanciaSasso] = new() { Gruppo = GruppoComandi.AttrezziEDistrazioni, Etichetta = "Lanciare un sasso", Ordine = 5 },
            [MappaGiocatore.GettaMonete] = new() { Gruppo = GruppoComandi.AttrezziEDistrazioni, Etichetta = "Gettare le monete", Ordine = 6 },
            [MappaGiocatore.Mappa] = new() { Gruppo = GruppoComandi.Interfaccia, Etichetta = "Aprire la mappa", Ordine = 0 },
            [MappaGiocatore.LiberaCursore] = new() { Gruppo = GruppoComandi.Interfaccia, Etichetta = "Pausa", Ordine = 1 },
            [MappaGiocatore.CatturaCursore] = new() { Gruppo = GruppoComandi.Interfaccia, Etichetta = "Riprendere il gioco", Ordine = 2 },
        };

        static readonly string[] OrdineParti = { "up", "left", "down", "right" };

        /// <summary>Le righe della mappa, dai movimenti all'interfaccia. Lancia se un'azione non ha un'etichetta.</summary>
        public static List<RigaComando> Da(InputActionMap mappa)
        {
            if (mappa == null) throw new ArgumentNullException(nameof(mappa));
            var righe = new List<RigaComando>();
            foreach (var azione in mappa.actions)
            {
                if (!Voci.TryGetValue(azione.name, out var voce))
                    throw new InvalidOperationException($"L'azione \"{azione.name}\" non ha un'etichetta nei comandi.");
                righe.Add(new RigaComando(voce.Gruppo, azione.name, voce.Etichetta, LeggiTasti(azione)));
            }
            righe.Sort((prima, seconda) =>
            {
                var gruppo = prima.Gruppo.CompareTo(seconda.Gruppo);
                if (gruppo != 0) return gruppo;
                return Voci[prima.Azione].Ordine.CompareTo(Voci[seconda.Azione].Ordine);
            });
            return righe;
        }

        /// <summary>Le righe della mappa del gioco, senza lasciare la mappa aperta.</summary>
        public static List<RigaComando> DellaMappa()
        {
            var mappa = MappaGiocatore.Crea();
            try
            {
                return Da(mappa);
            }
            finally
            {
                mappa.Dispose();
            }
        }

        /// <summary>I tasti di un'azione dell'elenco; stringa vuota se non c'è.</summary>
        public static string TastiDi(IReadOnlyList<RigaComando> righe, string azione)
        {
            if (righe == null) return "";
            foreach (var riga in righe)
                if (riga.Azione == azione)
                    return riga.Tasti;
            return "";
        }

        static string LeggiTasti(InputAction azione)
        {
            var mouse = new List<string>();
            var tastiera = new List<string>();
            var levetta = new List<string>();
            var partiComposte = new List<InputBinding>();
            foreach (var binding in azione.bindings)
            {
                if (binding.isComposite) continue;
                if (binding.isPartOfComposite)
                {
                    partiComposte.Add(binding);
                    continue;
                }
                Aggiungi(binding.path, mouse, tastiera, levetta);
            }
            // Un comando composto (W A S D) si legge come una sequenza, non come tasti alternativi.
            var composto = "";
            if (partiComposte.Count > 0)
            {
                partiComposte.Sort(ConfrontaParti);
                var nomi = new List<string>();
                foreach (var parte in partiComposte) nomi.Add(Nome(parte.path));
                composto = string.Join(" ", nomi);
            }
            var tasti = new List<string>(mouse);
            if (composto.Length > 0) tasti.Add(composto);
            else tasti.AddRange(tastiera);
            if (tasti.Count == 0) tasti.AddRange(levetta);
            return string.Join(" / ", tasti);
        }

        static int ConfrontaParti(InputBinding prima, InputBinding seconda) =>
            Posizione(prima.name).CompareTo(Posizione(seconda.name));

        static int Posizione(string parte)
        {
            for (var i = 0; i < OrdineParti.Length; i++)
                if (string.Equals(parte, OrdineParti[i], StringComparison.OrdinalIgnoreCase))
                    return i;
            return OrdineParti.Length;
        }

        static void Aggiungi(string percorso, List<string> mouse, List<string> tastiera, List<string> levetta)
        {
            var nome = Nome(percorso);
            if (nome.Length == 0) return;
            if ((percorso ?? "").StartsWith("<Mouse>", StringComparison.Ordinal)) mouse.Add(nome);
            else if ((percorso ?? "").StartsWith("<Keyboard>", StringComparison.Ordinal)) tastiera.Add(nome);
            else levetta.Add(nome);
        }

        static string Nome(string percorso)
        {
            if (string.IsNullOrWhiteSpace(percorso)) return "";
            var parti = percorso.Split('/');
            if (parti.Length < 2) return percorso;
            var dispositivo = parti[0].Trim('<', '>');
            var controllo = parti[1];
            return dispositivo switch
            {
                "Keyboard" => Tastiera(controllo),
                "Mouse" => Mouse(controllo),
                "Gamepad" => Levetta(controllo),
                _ => Maiuscola(controllo),
            };
        }

        static string Tastiera(string controllo) => controllo switch
        {
            "leftShift" or "rightShift" => "Maiusc",
            "space" => "Spazio",
            "escape" => "Esc",
            _ => Maiuscola(controllo),
        };

        static string Mouse(string controllo) => controllo switch
        {
            "leftButton" => "Clic sinistro",
            "rightButton" => "Clic destro",
            "middleButton" => "Clic centrale",
            "delta" => "Mouse",
            "scroll" => "Rotella",
            _ => Maiuscola(controllo),
        };

        static string Levetta(string controllo) => controllo switch
        {
            "buttonSouth" => "A",
            "buttonEast" => "B",
            "buttonNorth" => "Y",
            "buttonWest" => "X",
            "leftStick" => "Levetta sinistra",
            "rightStick" => "Levetta destra",
            "leftStickPress" => "Premi levetta sinistra",
            "rightStickPress" => "Premi levetta destra",
            "leftTrigger" => "Grilletto sinistro",
            "rightTrigger" => "Grilletto destro",
            "leftShoulder" => "Spalla sinistra",
            "rightShoulder" => "Spalla destra",
            "start" => "Start",
            "dpad/up" => "D-pad su",
            "dpad/down" => "D-pad giù",
            "dpad/left" => "D-pad sinistra",
            "dpad/right" => "D-pad destra",
            _ => Maiuscola(controllo),
        };

        static string Maiuscola(string controllo) =>
            string.IsNullOrEmpty(controllo) ? "" : char.ToUpperInvariant(controllo[0]) + controllo[1..];
    }
}
