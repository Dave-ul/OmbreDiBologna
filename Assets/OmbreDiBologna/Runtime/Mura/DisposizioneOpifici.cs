using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Mulini e tintorie lungo il canale degli opifici: uno ogni <see cref="ConfigCanali.PassoOpifici"/>, alternati, solo
    /// dove il canale corre dritto e lontano da volte e capi. Le tintorie stanno una per sponda, a turno, e saltano il posto
    /// se il cortile finirebbe nell'acqua di un altro canale. Le posizioni seguono una regola: le fonti dicono che le Moline
    /// erano piene di mulini (WP-Canali), non dove stava ciascuno.
    /// </summary>
    public static class DisposizioneOpifici
    {
        public static Opifici Disponi(ReteCanali rete, ConfigCanali config)
        {
            var opifici = new Opifici();
            var posati = 0;
            var tintorie = 0;
            foreach (var pezzo in rete.Pezzi.Where(p => p.Nome == config.CanaleOpifici && !p.Fuori))
            {
                var lunghezza = Lunghezza(pezzo.Punti);
                var mezzoIngombro = Mathf.Max(config.LunghezzaMulino, config.LunghezzaTintoria) * 0.5f;
                for (var s = config.PassoOpifici * 0.5f; s < lunghezza; s += config.PassoOpifici)
                {
                    if (s < mezzoIngombro + config.DistanzaLibera || s > lunghezza - mezzoIngombro - config.DistanzaLibera) continue;
                    if (!Dritto(pezzo.Punti, s, mezzoIngombro + config.DistanzaLibera, out var centro, out var lungo)) continue;
                    if (VicinoAUnaVolta(rete, centro, mezzoIngombro + config.DistanzaLibera)) continue;
                    if (posati % 2 == 0)
                    {
                        opifici.Mulini.Add(Mulino(pezzo, centro, lungo, config));
                        posati++;
                        continue;
                    }
                    var lato = tintorie % 2 == 0 ? 1f : -1f;
                    var tintoria = Tintoria(pezzo, centro, lungo, lato, config);
                    tintorie++;
                    if (FinisceInAcqua(tintoria, rete, pezzo, config)) continue;
                    opifici.Tintorie.Add(tintoria);
                    posati++;
                }
            }
            return opifici;
        }

        static float Lunghezza(List<Vector2> punti)
        {
            var lunghezza = 0f;
            for (var i = 0; i + 1 < punti.Count; i++) lunghezza += Vector2.Distance(punti[i], punti[i + 1]);
            return lunghezza;
        }

        /// <summary>Vero se tutto il tratto da s - mezzo a s + mezzo sta su un lato solo della linea.</summary>
        static bool Dritto(List<Vector2> punti, float s, float mezzo, out Vector2 centro, out Vector2 lungo)
        {
            var percorso = 0f;
            for (var i = 0; i + 1 < punti.Count; i++)
            {
                var lato = Vector2.Distance(punti[i], punti[i + 1]);
                if (s <= percorso + lato)
                {
                    lungo = (punti[i + 1] - punti[i]).normalized;
                    centro = punti[i] + lungo * (s - percorso);
                    return s - mezzo >= percorso && s + mezzo <= percorso + lato;
                }
                percorso += lato;
            }
            centro = punti[^1];
            lungo = Vector2.zero;
            return false;
        }

        static bool VicinoAUnaVolta(ReteCanali rete, Vector2 centro, float distanza) =>
            rete.Volte.Any(v => Vector2.Distance(v.Centro, centro) < distanza + v.Lunghezza * 0.5f);

        static Mulino Mulino(PezzoCanale pezzo, Vector2 centro, Vector2 lungo, ConfigCanali config)
        {
            var larghezza = pezzo.Larghezza + 2f * (config.SpessoreSponda + config.SbalzoMulino);
            return new Mulino
            {
                Canale = pezzo.Nome, Centro = centro, Lungo = lungo, Lunghezza = config.LunghezzaMulino, Larghezza = larghezza,
                LarghezzaCanale = pezzo.Larghezza, Impronta = PostiPorte.Rettangolo(centro, lungo, config.LunghezzaMulino, larghezza),
            };
        }

        /// <summary>Cortile dal filo della sponda verso fuori: vasche affiancate sul davanti, casotto sul fondo.</summary>
        static Tintoria Tintoria(PezzoCanale pezzo, Vector2 asse, Vector2 lungo, float lato, ConfigCanali config)
        {
            var fuori = Facciate.Sinistra(lungo) * lato;
            var filo = pezzo.Larghezza * 0.5f + config.SpessoreSponda;
            var profondita = config.ProfonditaTintoria;
            var bordo = config.BordoVasche;
            var vasca = config.Vasca;
            Vector2 Punto(float lungoCanale, float dalFilo) => asse + lungo * lungoCanale + fuori * (filo + dalFilo);
            var vasche = new[] { -1f, 1f }
                .Select(verso => PostiPorte.Rettangolo(Punto(verso * (vasca.x + bordo) * 0.5f, bordo + vasca.y * 0.5f), lungo, vasca.x, vasca.y))
                .ToList();
            var inizioCasotto = bordo + vasca.y + bordo;
            var casotto = PostiPorte.Rettangolo(Punto(0f, (inizioCasotto + profondita) * 0.5f), lungo,
                config.LunghezzaTintoria - 2f * bordo, profondita - inizioCasotto);
            return new Tintoria
            {
                Centro = Punto(0f, profondita * 0.5f), Lungo = lungo, Lato = fuori,
                Impronta = PostiPorte.Rettangolo(Punto(0f, profondita * 0.5f), lungo, config.LunghezzaTintoria, profondita),
                Vasche = vasche, Casotto = casotto,
            };
        }

        static bool FinisceInAcqua(Tintoria tintoria, ReteCanali rete, PezzoCanale proprio, ConfigCanali config) =>
            rete.Tratti.Where(t => !(t.Nome == proprio.Nome && proprio.Punti.Contains(t.A)))
                .Any(t => Facciate.Distanza(tintoria.Impronta, t.A, t.B) < t.Larghezza * 0.5f + config.SpessoreSponda);
    }
}
