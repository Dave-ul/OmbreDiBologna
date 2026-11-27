using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// I canali scoperti della pianta come rete: tratti d'acqua, volte sotto le strade che li attraversano, capi chiusi e
    /// varchi sotto le mura. Dentro le mura tutti i canali scoperti, fuori solo quelli in <see cref="ConfigCanali.OltreLeMura"/>,
    /// ritagliati sul limite del suolo giocabile.
    /// </summary>
    public static class CostruzioneCanali
    {
        const float Trascurabile = 1e-4f;
        /// <summary>Due volte con il centro più vicino di così sono la stessa (la strada spezzata in due tratti).</summary>
        const float VolteDoppie = 1f;

        public static ReteCanali Costruisci(PiantaStorica pianta, IReadOnlyList<Vector2> limite, ConfigCanali config, float scala)
        {
            var errori = config.Errori();
            if (errori.Count > 0) throw new ArgumentException("Configurazione dei canali non valida: " + string.Join("; ", errori) + ".");
            var rete = new ReteCanali();
            foreach (var canale in pianta.Canali.Where(c => !c.Coperto && c.Punti.Count >= 2))
                rete.Pezzi.Add(Pezzo(canale.Nome, canale.Punti, config, scala, false));
            foreach (var canale in pianta.CanaliFuori.Where(c => !c.Coperto && config.OltreLeMura.Contains(c.Nome)))
                foreach (var dentroIlLimite in Geometria2D.Ritaglia(canale.Punti, limite).Where(p => p.Count >= 2))
                    rete.Pezzi.Add(Pezzo(canale.Nome, dentroIlLimite, config, scala, true));
            foreach (var pezzo in rete.Pezzi)
                for (var i = 0; i + 1 < pezzo.Punti.Count; i++)
                    if (Vector2.Distance(pezzo.Punti[i], pezzo.Punti[i + 1]) > Trascurabile)
                        rete.Tratti.Add(new TrattoCanale { Nome = pezzo.Nome, A = pezzo.Punti[i], B = pezzo.Punti[i + 1], Larghezza = pezzo.Larghezza });
            Capi(rete, pianta.Confine, config);
            Volte(rete, pianta.Strade, config);
            return rete;
        }

        static PezzoCanale Pezzo(string nome, List<Vector2> punti, ConfigCanali config, float scala, bool fuori) =>
            new() { Nome = nome, Punti = punti.ToList(), Larghezza = config.LarghezzaDi(nome) * scala, Fuori = fuori };

        /// <summary>
        /// Un capo che tocca un altro pezzo continua; gli altri si chiudono. I capi dei pezzi dentro le mura che stanno sul
        /// confine sono varchi sotto le mura.
        /// </summary>
        static void Capi(ReteCanali rete, IReadOnlyList<Vector2> confine, ConfigCanali config)
        {
            var tolleranza = config.TolleranzaGiunzione;
            for (var p = 0; p < rete.Pezzi.Count; p++)
            {
                var pezzo = rete.Pezzi[p];
                foreach (var (capo, vicino) in new[] { (pezzo.Punti[0], pezzo.Punti[1]), (pezzo.Punti[^1], pezzo.Punti[^2]) })
                {
                    var sulConfine = Facciate.DistanzaDalBordo(confine, capo) < tolleranza;
                    var dati = new CapoCanale
                    {
                        Nome = pezzo.Nome, Punto = capo, Verso = (capo - vicino).normalized, Larghezza = pezzo.Larghezza, SulleMura = sulConfine,
                    };
                    if (sulConfine && !pezzo.Fuori) rete.Varchi.Add(dati);
                    if (!Continua(rete.Pezzi, p, capo, tolleranza)) rete.Capi.Add(dati);
                }
            }
        }

        static bool Continua(List<PezzoCanale> pezzi, int proprio, Vector2 capo, float tolleranza)
        {
            for (var q = 0; q < pezzi.Count; q++)
            {
                if (q == proprio) continue;
                var punti = pezzi[q].Punti;
                for (var i = 0; i + 1 < punti.Count; i++)
                {
                    Geometria2D.Proiezione(punti[i], punti[i + 1], capo, out var distanza);
                    if (distanza < tolleranza) return true;
                }
            }
            return false;
        }

        /// <summary>Dove l'asse di una strada taglia di traverso un tratto dentro le mura, una volta lunga quanto la strada.</summary>
        static void Volte(ReteCanali rete, List<TracciatoPianta> strade, ConfigCanali config)
        {
            var dentro = rete.Pezzi.Where(p => !p.Fuori).Select(p => p.Nome).ToHashSet();
            foreach (var tratto in rete.Tratti.Where(t => dentro.Contains(t.Nome)))
            {
                var lungo = (tratto.B - tratto.A).normalized;
                foreach (var strada in strade)
                    for (var i = 0; i + 1 < strada.Punti.Count; i++)
                    {
                        var a = strada.Punti[i];
                        var b = strada.Punti[i + 1];
                        if (!Geometria2D.Incrocio(tratto.A, tratto.B, a, b, out var t, out _)) continue;
                        var seno = Mathf.Abs(Geometria2D.Croce(lungo, (b - a).normalized));
                        if (seno < config.SenoMinimoVolta) continue;
                        var centro = Vector2.Lerp(tratto.A, tratto.B, t);
                        if (rete.Volte.Any(v => Vector2.Distance(v.Centro, centro) < VolteDoppie)) continue;
                        rete.Volte.Add(Volta(tratto, strada, centro, lungo, seno, config));
                    }
            }
        }

        static VoltaCanale Volta(TrattoCanale tratto, TracciatoPianta strada, Vector2 centro, Vector2 lungo, float seno, ConfigCanali config)
        {
            var lunghezza = Mathf.Min(config.VoltaMassima, strada.Larghezza / seno + 2f * config.MargineVolta);
            var larghezza = tratto.Larghezza + 2f * config.SpessoreSponda;
            return new VoltaCanale
            {
                Strada = strada.Nome, Canale = tratto.Nome, Centro = centro, Lungo = lungo, Lunghezza = lunghezza, Larghezza = larghezza,
                Impronta = PostiPorte.Rettangolo(centro, lungo, lunghezza, larghezza),
            };
        }

        /// <summary>
        /// Le mezzerie delle sponde ai due lati di ogni tratto, spesse <paramref name="spessore"/> e allungate di mezzo
        /// spessore per capo, senza i pezzi che cadono nell'acqua di un altro tratto (dove un canale si stacca da un altro o
        /// entra nel fossato). Si campiona a <paramref name="passo"/>.
        /// </summary>
        public static List<(Vector2 A, Vector2 B)> Sponde(IReadOnlyList<TrattoCanale> tratti, float spessore, float passo)
        {
            var sponde = new List<(Vector2, Vector2)>();
            for (var i = 0; i < tratti.Count; i++)
            {
                var tratto = tratti[i];
                var lungo = (tratto.B - tratto.A).normalized;
                var allungo = lungo * (spessore * 0.5f);
                foreach (var lato in new[] { 1f, -1f })
                {
                    var scosta = Facciate.Sinistra(lungo) * (lato * (tratto.Larghezza + spessore) * 0.5f);
                    Asciutti(tratto.A - allungo + scosta, tratto.B + allungo + scosta, tratti, i, passo, sponde);
                }
            }
            return sponde;
        }

        /// <summary>I pezzi del segmento ab che non stanno nell'acqua degli altri tratti.</summary>
        static void Asciutti(Vector2 a, Vector2 b, IReadOnlyList<TrattoCanale> tratti, int proprio, float passo, List<(Vector2, Vector2)> pezzi)
        {
            var vicini = Vicini(a, b, tratti, proprio);
            var campioni = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / passo));
            int? inizio = null;
            for (var k = 0; k <= campioni; k++)
            {
                var asciutto = !vicini.Any(t => NellAcqua(Vector2.Lerp(a, b, k / (float)campioni), t));
                if (asciutto && inizio == null) inizio = k;
                if (asciutto && k < campioni) continue;
                if (inizio is { } primo)
                {
                    var ultimo = asciutto ? k : k - 1;
                    if (ultimo > primo) pezzi.Add((Vector2.Lerp(a, b, primo / (float)campioni), Vector2.Lerp(a, b, ultimo / (float)campioni)));
                }
                inizio = null;
            }
        }

        static List<TrattoCanale> Vicini(Vector2 a, Vector2 b, IReadOnlyList<TrattoCanale> tratti, int proprio)
        {
            var vicini = new List<TrattoCanale>();
            for (var j = 0; j < tratti.Count; j++)
            {
                if (j == proprio) continue;
                var t = tratti[j];
                var margine = t.Larghezza * 0.5f;
                if (Mathf.Max(a.x, b.x) < Mathf.Min(t.A.x, t.B.x) - margine || Mathf.Min(a.x, b.x) > Mathf.Max(t.A.x, t.B.x) + margine) continue;
                if (Mathf.Max(a.y, b.y) < Mathf.Min(t.A.y, t.B.y) - margine || Mathf.Min(a.y, b.y) > Mathf.Max(t.A.y, t.B.y) + margine) continue;
                vicini.Add(t);
            }
            return vicini;
        }

        static bool NellAcqua(Vector2 punto, TrattoCanale tratto)
        {
            Geometria2D.Proiezione(tratto.A, tratto.B, punto, out var distanza);
            return distanza < tratto.Larghezza * 0.5f;
        }
    }
}
