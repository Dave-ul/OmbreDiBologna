using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Sceglie lo stile di una casa in modo deterministico dal seme, dalla casa e dalla via. Usa un generatore
    /// pseudo-casuale proprio (xorshift) e un hash stabile delle stringhe: mai GetHashCode né UnityEngine.Random,
    /// così lo stesso seme dà sempre la stessa casa a ogni avvio.
    /// </summary>
    public static class SceltaStileCasa
    {
        public static StileCasa Scegli(Casa casa, string via, int seme, ConfigDettagli config) =>
            Scegli(casa, via, seme, config, null);

        public static StileCasa Scegli(Casa casa, string via, int seme, ConfigDettagli config, ConfigAltezze altezze) =>
            Scegli(casa.Piani, casa.Portico, casa.Zona, casa.HaAltana, casa.HaComignolo, casa.Isolato, casa.Fronte, casa.Indice,
                via, seme, config, altezze);

        /// <summary>Lo stile di un corpo d'angolo: lo stesso per tutti i suoi tratti di facciata.</summary>
        public static StileCasa ScegliPerCorpo(CorpoAngolo corpo, string via, int seme, ConfigDettagli config, ConfigAltezze altezze = null,
            int isolato = 0, int indiceCorpo = 0) =>
            Scegli(corpo.Piani, false, corpo.Zona, false, false, isolato, indiceCorpo, 0, via, seme, config, altezze);

        /// <summary>La finitura del muro di cinta, dal seme dell'isolato e del muro.</summary>
        public static TipoMuro MuroCinta(int seme, int isolato, int indice, ConfigDettagli config)
        {
            if (config == null) throw new ArgumentException("Manca la configurazione dei dettagli.");
            // La scelta vale per l'isolato intero, non per il singolo tratto di muro.
            var sorta = new Sorte(Hash(seme, isolato, 0, 0, "murocinta"));
            var dado = sorta.Uno();
            if (dado < 0.70f) return TipoMuro.MattoneAVista;
            if (dado < 0.90f) return TipoMuro.Intonaco;
            return TipoMuro.IntonacoScrostato;
        }

        static StileCasa Scegli(int piani, bool portico, ZonaAltezza zona, bool haAltana, bool haComignolo, int isolato, int fronte,
            int indice, string via, int seme, ConfigDettagli config, ConfigAltezze altezze)
        {
            if (config == null) throw new ArgumentException("Manca la configurazione dei dettagli.");
            var errore = config.Errori();
            if (errore.Count > 0) throw new ArgumentException("ConfigDettagli non valida: " + string.Join("; ", errore));
            var maggiore = zona == ZonaAltezza.StradeMaggiori || (altezze != null && !string.IsNullOrEmpty(via) && altezze.Maggiore(via));
            var mura = zona == ZonaAltezza.Mura;
            var sorta = new Sorte(Hash(seme, isolato, fronte, indice, via));
            var stile = new StileCasa
            {
                Muro = ScegliMuro(sorta, config, indice),
                Finestre = ScegliFinestre(sorta, piani, portico, config),
                Sostegno = ScegliSostegno(isolato, fronte, via, maggiore, mura, config),
            };
            ScegliPorta(sorta, stile, maggiore, zona, config);
            stile.Soffitto = stile.Sostegno == TipoSostegno.Legno || !sorta.Prova(config.ProbabilitaVolte)
                ? TipoSoffitto.Travi
                : TipoSoffitto.Volte;
            stile.Sporto = !portico && sorta.Prova(config.ProbabilitaSporto);
            stile.BuchePontaie = stile.Muro == TipoMuro.MattoneAVista && sorta.Prova(config.ProbabilitaBuchePontaie);
            stile.Gronda = sorta.Prova(config.ProbabilitaGrondaDentelli) ? TipoGronda.Dentelli : TipoGronda.Travetti;
            stile.Comignolo = ScegliComignolo(sorta, config);
            stile.Abbaino = !haAltana && !haComignolo && sorta.Prova(config.ProbabilitaAbbaino);
            stile.CoppiRialzati = sorta.Prova(config.ProbabilitaCoppiRialzati);
            return stile;
        }

        static TipoMuro ScegliMuro(Sorte sorta, ConfigDettagli config, int indice)
        {
            var dado = sorta.Uno();
            if (dado < config.ProbabilitaMattoneAVista) return TipoMuro.MattoneAVista;
            // Solo le case pari possono essere scrostate: una casa su otto e mai due vicine sulla stessa via.
            if (indice % 2 == 0 && dado < config.ProbabilitaMattoneAVista + config.ProbabilitaIntonacoScrostato)
                return TipoMuro.IntonacoScrostato;
            return TipoMuro.Intonaco;
        }

        static string[] ScegliFinestre(Sorte sorta, int piani, bool portico, ConfigDettagli config)
        {
            var finestre = new string[Mathf.Max(1, piani)];
            for (var piano = 0; piano < finestre.Length; piano++) finestre[piano] = string.Empty;
            if (!portico && finestre.Length > 0) finestre[0] = AtlanteEdifici.Inferriata;
            for (var piano = 1; piano < finestre.Length; piano++)
            {
                if (piano == piani - 1 && piano >= 2)
                    finestre[piano] = sorta.Prova(config.ProbabilitaScuriUltimoPiano) ? AtlanteEdifici.Scuri : AtlanteEdifici.FinestraArcoRibassato;
                else if (piano == 1)
                    finestre[piano] = sorta.Prova(config.ProbabilitaBifora) ? AtlanteEdifici.Bifora : AtlanteEdifici.FinestraArcoAcuto;
                else
                    finestre[piano] = sorta.Prova(config.ProbabilitaArcoRibassato) ? AtlanteEdifici.FinestraArcoRibassato : AtlanteEdifici.Scuri;
            }
            return finestre;
        }

        /// <summary>
        /// Il sostegno dipende solo da via, isolato e fronte: tutto il tratto di portico di un fronte ha lo stesso.
        /// La zona decide solo le probabilità (legno verso le mura e nelle vie minori, macigno e mattone nelle maggiori).
        /// </summary>
        static TipoSostegno ScegliSostegno(int isolato, int fronte, string via, bool maggiore, bool mura, ConfigDettagli config)
        {
            var pLegno = maggiore ? config.ProbabilitaLegnoMaggiori : mura ? config.ProbabilitaLegnoMura : config.ProbabilitaLegnoCentro;
            var pMacigno = maggiore ? config.ProbabilitaMacignoMaggiori : mura ? config.ProbabilitaMacignoMura : config.ProbabilitaMacignoCentro;
            var sorta = new Sorte(Hash(0, isolato, fronte, 0, via) ^ 0x9E3779B9u);
            if (sorta.Prova(pLegno)) return TipoSostegno.Legno;
            if (sorta.Prova(pMacigno)) return TipoSostegno.Macigno;
            return TipoSostegno.Mattone;
        }

        static void ScegliPorta(Sorte sorta, StileCasa stile, bool maggiore, ZonaAltezza zona, ConfigDettagli config)
        {
            var pBottega = config.ProbabilitaBottega;
            if (maggiore) pBottega = Mathf.Max(pBottega, config.ProbabilitaBottegaStradaMaggiore);
            else if (zona == ZonaAltezza.Centro) pBottega = Mathf.Max(pBottega, config.ProbabilitaBottegaCentro);
            stile.Porta = sorta.Prova(pBottega) ? TipoPortaCasa.Bottega : TipoPortaCasa.Portone;
            stile.BancoInMuratura = sorta.Prova(config.ProbabilitaBancoMuratura);
            stile.HaInsegna = stile.Porta == TipoPortaCasa.Bottega && sorta.Prova(config.ProbabilitaInsegna);
        }

        static FormaComignolo ScegliComignolo(Sorte sorta, ConfigDettagli config)
        {
            var dado = sorta.Uno();
            if (dado < config.ProbabilitaComignoloATorretta) return FormaComignolo.ATorretta;
            if (dado < config.ProbabilitaComignoloATorretta + config.ProbabilitaComignoloADado) return FormaComignolo.ADado;
            return FormaComignolo.Semplice;
        }

        /// <summary>Hash stabile di seme e identità della casa; la stringa della via entra con il suo hash stabile.</summary>
        static uint Hash(int seme, int isolato, int fronte, int indice, string via)
        {
            var h = 2166136261u;
            h = Mescola(h, (uint)seme);
            h = Mescola(h, (uint)isolato);
            h = Mescola(h, (uint)fronte);
            h = Mescola(h, (uint)indice);
            if (!string.IsNullOrEmpty(via))
                foreach (var c in via) h = Mescola(h, c);
            return h == 0u ? 1u : h;
        }

        static uint Mescola(uint h, uint valore)
        {
            h ^= valore & 0xFFu;
            h *= 16777619u;
            h ^= (valore >> 8) & 0xFFu;
            h *= 16777619u;
            h ^= (valore >> 16) & 0xFFu;
            h *= 16777619u;
            h ^= (valore >> 24) & 0xFFu;
            h *= 16777619u;
            return h;
        }

        /// <summary>Generatore pseudo-casuale deterministica (xorshift32): stesso stato, stessa sequenza.</summary>
        sealed class Sorte
        {
            uint stato;

            public Sorte(uint seme) => stato = seme == 0u ? 0x9E3779B9u : seme;

            public uint Prossimo()
            {
                stato ^= stato << 13;
                stato ^= stato >> 17;
                stato ^= stato << 5;
                return stato;
            }

            public float Uno() => (Prossimo() & 0xFFFFFFu) / (float)0x1000000u;

            public bool Prova(float probabilita) => Uno() < probabilita;
        }
    }
}
