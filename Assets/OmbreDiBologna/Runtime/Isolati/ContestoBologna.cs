using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Quello che serve a ogni isolato della pianta: le mezze larghezze delle vie, i canali scoperti, la posizione tra il
    /// centro (Piazza Maggiore, l'origine) e le mura, da cui dipendono i lotti, e la zona di altezze-1506.tsv, da cui
    /// dipendono i piani.
    /// </summary>
    public sealed class ContestoBologna
    {
        public readonly PiantaStorica Pianta;
        public readonly ConfigCitta Citta;
        public readonly ConfigIsolati Config;
        public readonly AltezzeCase Altezze;
        public readonly ConfigAltezze ConfigAltezze;
        readonly Dictionary<string, float> mezzeStrade = new();
        readonly List<(Vector2 A, Vector2 B)> canali = new();

        public ContestoBologna(PiantaStorica pianta, ConfigCitta citta, ConfigIsolati config, AltezzeCase altezze, ConfigAltezze configAltezze)
        {
            Pianta = pianta;
            Citta = citta;
            Config = config;
            Altezze = altezze;
            ConfigAltezze = configAltezze;
            foreach (var strada in pianta.Strade)
                mezzeStrade[strada.Nome] = Mathf.Max(mezzeStrade.GetValueOrDefault(strada.Nome), strada.Larghezza * 0.5f);
            foreach (var canale in pianta.Canali.Where(c => !c.Coperto))
                for (var i = 0; i + 1 < canale.Punti.Count; i++)
                    canali.Add((canale.Punti[i], canale.Punti[i + 1]));
        }

        /// <summary>Di quanto la facciata sta dentro il contorno dell'isolato lungo una via con questo nome.</summary>
        public float MezzaStrada(string nome)
        {
            if (nome == PiantaStorica.NomeMura) return Config.DistanzaDalleMura;
            if (mezzeStrade.TryGetValue(nome, out var mezza)) return mezza;
            return Pianta.Piazze.Any(p => p.Nome == nome) ? Config.MarginePiazza : Config.MezzaStradaPredefinita;
        }

        /// <summary>0 in Piazza Maggiore, 1 sulle mura, lungo la retta dal centro.</summary>
        public float VersoLeMura(Vector2 punto)
        {
            var dalCentro = punto.magnitude;
            var dalleMura = Facciate.DistanzaDalBordo(Pianta.Confine, punto);
            return dalCentro + dalleMura > 0f ? Mathf.Clamp01(dalCentro / (dalCentro + dalleMura)) : 0f;
        }

        /// <summary>Lotti più stretti al centro e più larghi verso le mura, in moduli (minimo, massimo).</summary>
        public Vector2Int ModuliLotto(Vector2 punto)
        {
            var t = VersoLeMura(punto);
            var minimo = Mathf.Lerp(Config.LottiCentro.x, Config.LottiMura.x, t);
            var massimo = Mathf.Lerp(Config.LottiCentro.y, Config.LottiMura.y, t);
            var moduloMinimo = Mathf.Max(1, Mathf.CeilToInt(minimo / Citta.Modulo - 1e-3f));
            return new Vector2Int(moduloMinimo, Mathf.Max(moduloMinimo, Mathf.FloorToInt(massimo / Citta.Modulo + 1e-3f)));
        }

        /// <summary>
        /// La zona di una casa: lungo un canale scoperto, su una strada maggiore, vicino alle mura o, se no, al centro.
        /// <paramref name="strada"/> è la via su cui guarda la facciata, se c'è.
        /// </summary>
        public ZonaAltezza ZonaDi(Vector2 punto, string strada)
        {
            if (VicinoAUnCanale(punto, ConfigAltezze.DistanzaCanale)) return ZonaAltezza.Canali;
            if (strada != null && ConfigAltezze.Maggiore(strada)) return ZonaAltezza.StradeMaggiori;
            return VersoLeMura(punto) >= ConfigAltezze.SogliaMura ? ZonaAltezza.Mura : ZonaAltezza.Centro;
        }

        /// <summary>Piani (minimo, massimo) delle case della zona.</summary>
        public Vector2Int PianiIn(ZonaAltezza zona) => Altezze.Intervallo(zona);

        bool VicinoAUnCanale(Vector2 punto, float distanza)
        {
            foreach (var (a, b) in canali)
            {
                Geometria2D.Proiezione(a, b, punto, out var d);
                if (d < distanza) return true;
            }
            return false;
        }

        public Vector2Int ModuliLottoCentro => new(
            Mathf.CeilToInt(Config.LottiCentro.x / Citta.Modulo - 1e-3f), Mathf.FloorToInt(Config.LottiCentro.y / Citta.Modulo + 1e-3f));

        /// <summary>Vero se il poligono passa più vicino del margine a un canale scoperto.</summary>
        public bool SulCanale(IReadOnlyList<Vector2> poligono)
        {
            var margine = Config.MargineCanale;
            var (min, max) = Limiti(poligono);
            foreach (var (a, b) in canali)
            {
                if (Mathf.Max(a.x, b.x) < min.x - margine || Mathf.Min(a.x, b.x) > max.x + margine) continue;
                if (Mathf.Max(a.y, b.y) < min.y - margine || Mathf.Min(a.y, b.y) > max.y + margine) continue;
                if (Facciate.Distanza(poligono, a, b) < margine) return true;
            }
            return false;
        }

        static (Vector2, Vector2) Limiti(IReadOnlyList<Vector2> poligono)
        {
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var p in poligono)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            return (min, max);
        }
    }
}
