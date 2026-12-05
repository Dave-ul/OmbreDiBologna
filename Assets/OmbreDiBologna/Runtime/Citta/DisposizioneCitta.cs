using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le case di tutti gli isolati: lungo ogni fronte i lotti, i piani, le tinte, i comignoli e le altane.
    /// I fronti nord e sud coprono tutto il lato dell'isolato, quelli est e ovest stanno tra le loro case d'angolo.
    /// </summary>
    public static class DisposizioneCitta
    {
        const int MoltiplicatoreSeme = 7919;
        const float TolleranzaModulo = 1e-3f;

        public static List<Casa> Case(ConfigCitta config, PianoCitta pianta)
        {
            Valida(config);
            var case_ = new List<Casa>();
            for (var i = 0; i < pianta.Isolati.Count; i++)
                case_.AddRange(CaseDellIsolato(i, pianta.Isolati[i], config, new Random(unchecked(config.Seme * MoltiplicatoreSeme + i))));
            return case_;
        }

        /// <summary>Le case lungo i quattro fronti di un isolato, in senso orario da nord.</summary>
        public static List<Casa> CaseDellIsolato(int indice, Rettangolo isolato, ConfigCitta config, Random caso)
        {
            var case_ = new List<Casa>();
            var d = config.ProfonditaCase;
            AggiungiFronte(case_, indice, 0, new Vector3(isolato.MinX, 0f, isolato.MaxZ), Vector3.forward, isolato.LatoX, config, caso);
            AggiungiFronte(case_, indice, 1, new Vector3(isolato.MaxX, 0f, isolato.MaxZ - d), Vector3.right, isolato.LatoZ - 2f * d, config, caso);
            AggiungiFronte(case_, indice, 2, new Vector3(isolato.MaxX, 0f, isolato.MinZ), Vector3.back, isolato.LatoX, config, caso);
            AggiungiFronte(case_, indice, 3, new Vector3(isolato.MinX, 0f, isolato.MinZ + d), Vector3.left, isolato.LatoZ - 2f * d, config, caso);
            return case_;
        }

        static void AggiungiFronte(List<Casa> case_, int isolato, int fronte, Vector3 inizio, Vector3 avanti, float lunghezza,
            ConfigCitta config, Random caso)
        {
            var lotti = DivisioneLotti.Dividi(Moduli(lunghezza, config.Modulo), ModuliMinimi(config), ModuliMassimi(config), caso);
            var piani = Piani.Sequenza(lotti.Length, config.PianiMinimi, config.PianiMassimi, config.SaltoPianiMassimo, caso);
            var destra = Vector3.Cross(Vector3.up, avanti);
            var percorso = 0f;
            var tinta = -1;
            for (var i = 0; i < lotti.Length; i++)
            {
                var larghezza = lotti[i] * config.Modulo;
                tinta = TintaDiversa(tinta, config.Tinte.Length, caso);
                var casa = new Casa
                {
                    Isolato = isolato, Fronte = fronte, Indice = i,
                    PrimaDelFronte = i == 0, UltimaDelFronte = i == lotti.Length - 1,
                    Origine = inizio + destra * (percorso + larghezza * 0.5f), Avanti = avanti,
                    Larghezza = larghezza, Profondita = config.ProfonditaCase, Piani = piani[i],
                    AltezzaFacciata = Piani.AltezzaFacciata(piani[i], config.AltezzaPortico, config.AltezzaPiano, config.AltezzaSottotetto),
                    Tinta = tinta,
                };
                DecoraTetto(casa, config, caso);
                case_.Add(casa);
                percorso += larghezza;
            }
        }

        /// <summary>Tinta a caso tra tutte tranne quella della casa precedente.</summary>
        public static int TintaDiversa(int precedente, int tinte, Random caso)
        {
            if (precedente < 0) return caso.Next(tinte);
            var tinta = caso.Next(tinte - 1);
            return tinta >= precedente ? tinta + 1 : tinta;
        }

        /// <summary>Un'altana sulle case abbastanza larghe, altrimenti forse un comignolo a metà di una falda.</summary>
        public static void DecoraTetto(Casa casa, ConfigCitta config, Random caso)
        {
            var c = config.LatoComignolo;
            var altanaPossibile = casa.Larghezza >= config.LatoAltana + config.MargineAltana * 2f;
            casa.HaAltana = altanaPossibile && caso.NextDouble() < config.ProbabilitaAltana;
            casa.HaComignolo = !casa.HaAltana && caso.NextDouble() < config.ProbabilitaComignolo;
            if (!casa.HaComignolo) return;
            var mezzoX = (casa.Larghezza - c) * 0.5f;
            var colmo = -casa.Profondita * 0.5f;
            var suFaldaDavanti = caso.NextDouble() < 0.5;
            var (daZ, aZ) = suFaldaDavanti ? (colmo + c, -c) : (-casa.Profondita + c, colmo - c);
            casa.Comignolo = new Vector2(Tra(-mezzoX, mezzoX, caso), Tra(daZ, aZ, caso));
        }

        static float Tra(float da, float a, Random caso) => da + (a - da) * (float)caso.NextDouble();

        static int Moduli(float lunghezza, float modulo) => Mathf.RoundToInt(lunghezza / modulo);
        static int ModuliMinimi(ConfigCitta c) => Mathf.CeilToInt(c.LarghezzaLottoMinima / c.Modulo - TolleranzaModulo);
        static int ModuliMassimi(ConfigCitta c) => Mathf.FloorToInt(c.LarghezzaLottoMassima / c.Modulo + TolleranzaModulo);

        /// <summary>Controlla che i valori della configurazione stiano insieme; altrimenti ArgumentException.</summary>
        public static void Valida(ConfigCitta config)
        {
            if (config == null) throw new ArgumentException("Manca la configurazione della città.");
            Richiedi(config.Modulo > 0f, "il modulo dei lotti dev'essere positivo");
            Richiedi(ModuliMinimi(config) >= 1 && ModuliMinimi(config) <= ModuliMassimi(config),
                $"lotti tra {config.LarghezzaLottoMinima} e {config.LarghezzaLottoMassima} m con modulo {config.Modulo} m");
            Richiedi(config.PianiMinimi >= 1 && config.PianiMinimi <= config.PianiMassimi && config.SaltoPianiMassimo >= 0,
                $"piani tra {config.PianiMinimi} e {config.PianiMassimi} con salto {config.SaltoPianiMassimo}");
            Richiedi(config.ProfonditaPortico < config.ProfonditaCase, "il portico dev'essere meno profondo della casa");
            Richiedi(config.AltezzaPorta <= config.AltezzaPortico, "la porta dev'essere più bassa del portico");
            Richiedi(config.Tinte != null && config.Tinte.Length >= 2, "servono almeno due tinte perché le case vicine differiscano");
            ValidaLato(config.LatoIsolato, "lato degli isolati", config);
            ValidaLato(config.LatoPiazza, "lato della piazza", config);
            ValidaArchi(config);
        }

        static void ValidaLato(float lato, string nome, ConfigCitta config)
        {
            Richiedi(Mathf.Abs(Moduli(lato, config.Modulo) * config.Modulo - lato) < TolleranzaModulo,
                $"il {nome} ({lato} m) dev'essere un multiplo del modulo ({config.Modulo} m)");
            Richiedi(Divisibile(lato, config), $"il {nome} ({lato} m) non si divide in lotti");
            Richiedi(Divisibile(lato - config.ProfonditaCase * 2f, config),
                $"il {nome} ({lato} m) meno le case d'angolo non si divide in lotti");
        }

        static bool Divisibile(float lunghezza, ConfigCitta config)
        {
            var moduli = Moduli(lunghezza, config.Modulo);
            var massimo = ModuliMassimi(config);
            return moduli > 0 && (moduli + massimo - 1) / massimo <= moduli / ModuliMinimi(config);
        }

        /// <summary>L'arco più largo possibile, in qualunque lotto, deve stare sotto la fascia del portico.</summary>
        static void ValidaArchi(ConfigCitta config) => ValidaArchi(config, config.LarghezzaLottoMinima, config.LarghezzaLottoMassima);

        /// <summary>Come sopra per lotti tra le larghezze date: ArgumentException se un arco non sta nel portico.</summary>
        public static void ValidaArchi(ConfigCitta config, float larghezzaMinima, float larghezzaMassima)
        {
            var minimi = Mathf.Max(1, Mathf.CeilToInt(larghezzaMinima / config.Modulo - TolleranzaModulo));
            var massimi = Mathf.FloorToInt(larghezzaMassima / config.Modulo + TolleranzaModulo);
            for (var moduli = minimi; moduli <= massimi; moduli++)
            {
                var larghezza = moduli * config.Modulo;
                var luce = larghezza / Ripartizione.Numero(larghezza, config.PassoArchi) - config.LatoPilastro;
                Richiedi(luce > 0f, $"in un lotto di {larghezza} m i pilastri si toccano");
                Richiedi(config.AltezzaPortico - config.FasciaSopraArchi - luce * 0.5f > 0f,
                    $"in un lotto di {larghezza} m un arco di {luce:0.##} m non sta nel portico");
            }
        }

        static void Richiedi(bool condizione, string problema)
        {
            if (!condizione) throw new ArgumentException($"Configurazione della città non valida: {problema}.");
        }
    }
}
