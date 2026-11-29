using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Che tipo di attacco silenzioso si può fare su una vittima ignara.</summary>
    public enum TipoAttaccoFurtivo { Nessuno, DaDietro, DaNascondiglio, DallAlto }

    /// <summary>Dove sta Lucio quando cerca un attacco silenzioso.</summary>
    public struct LucioFurtivo
    {
        public Vector3 Piedi;
        public bool ATerra;
        /// <summary>In aria e scende: può piombare su chi ha sotto.</summary>
        public bool InVolo;
        public bool Nascosto;
    }

    /// <summary>La possibile vittima: dove sta, dove guarda e se si è accorta di qualcosa.</summary>
    public struct VittimaFurtiva
    {
        public Vector3 Piedi;
        /// <summary>Gradi, 0 = +Z.</summary>
        public float Imbardata;
        /// <summary>Non in caccia e non abbattuta.</summary>
        public bool Ignara;
    }

    /// <summary>
    /// Quale attacco silenzioso vale su una vittima ignara: dall'alto chi scende sopra di lei, poi chi la coglie da un
    /// nascondiglio, poi chi le sta alle spalle. A parità di tipo si prende la vittima più vicina in pianta.
    /// </summary>
    public static class SceltaAttaccoFurtivo
    {
        /// <summary>Nessuna vittima scelta.</summary>
        public const int Nessuna = -1;

        /// <summary>L'attacco che si può fare e su chi; <see cref="TipoAttaccoFurtivo.Nessuno"/> e <see cref="Nessuna"/> se su nessuno.</summary>
        public static TipoAttaccoFurtivo Scegli(in LucioFurtivo lucio, IReadOnlyList<VittimaFurtiva> vittime,
            ConfigCombattimento config, out int indice)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            indice = Nessuna;
            if (vittime == null) return TipoAttaccoFurtivo.Nessuno;
            var scelto = TipoAttaccoFurtivo.Nessuno;
            var distanzaScelta = float.MaxValue;
            for (var i = 0; i < vittime.Count; i++)
            {
                var vittima = vittime[i];
                if (!vittima.Ignara) continue;
                var tipo = TipoPer(lucio, vittima, config);
                if (tipo == TipoAttaccoFurtivo.Nessuno) continue;
                var distanza = Colpo.DistanzaInPianta(lucio.Piedi, vittima.Piedi);
                var migliore = scelto == TipoAttaccoFurtivo.Nessuno
                    || Ordine(tipo) < Ordine(scelto)
                    || (tipo == scelto && distanza < distanzaScelta);
                if (!migliore) continue;
                scelto = tipo;
                indice = i;
                distanzaScelta = distanza;
            }
            return scelto;
        }

        /// <summary>I piedi di Lucio per l'animazione: dietro la vittima, alla sua quota.</summary>
        public static Vector3 PostoDiLucio(in VittimaFurtiva vittima, ConfigCombattimento config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            var avanti = Quaternion.Euler(0f, vittima.Imbardata, 0f) * Vector3.forward;
            return vittima.Piedi - avanti * config.DistanzaDallaVittima;
        }

        /// <summary>Vero se <paramref name="punto"/> è nell'arco dietro la vittima, in pianta.</summary>
        public static bool AlleSpalle(in VittimaFurtiva vittima, Vector3 punto, float angoloAlleSpalle) =>
            Colpo.DiFronte(vittima.Piedi, vittima.Imbardata + 180f, punto, angoloAlleSpalle);

        /// <summary>Il tipo di attacco che vale su questa vittima, dal più forte al più debole.</summary>
        static TipoAttaccoFurtivo TipoPer(in LucioFurtivo lucio, in VittimaFurtiva vittima, ConfigCombattimento config)
        {
            var distanza = Colpo.DistanzaInPianta(lucio.Piedi, vittima.Piedi);
            var dislivello = lucio.Piedi.y - vittima.Piedi.y;
            if (lucio.InVolo && distanza <= config.RaggioDallAlto
                && dislivello >= config.AltezzaMinimaDallAlto && dislivello <= config.AltezzaMassimaDallAlto)
                return TipoAttaccoFurtivo.DallAlto;
            if (!lucio.ATerra) return TipoAttaccoFurtivo.Nessuno;
            if (lucio.Nascosto && distanza <= config.RaggioDaNascondiglio
                && Mathf.Abs(dislivello) <= config.DislivelloMassimo)
                return TipoAttaccoFurtivo.DaNascondiglio;
            if (distanza <= config.PortataFurtiva && Mathf.Abs(dislivello) <= config.DislivelloMassimo
                && AlleSpalle(vittima, lucio.Piedi, config.AngoloAlleSpalle))
                return TipoAttaccoFurtivo.DaDietro;
            return TipoAttaccoFurtivo.Nessuno;
        }

        /// <summary>Più basso è il numero, più forte è l'attacco.</summary>
        static int Ordine(TipoAttaccoFurtivo tipo) => tipo switch
        {
            TipoAttaccoFurtivo.DallAlto => 0,
            TipoAttaccoFurtivo.DaNascondiglio => 1,
            TipoAttaccoFurtivo.DaDietro => 2,
            _ => 3,
        };
    }
}
