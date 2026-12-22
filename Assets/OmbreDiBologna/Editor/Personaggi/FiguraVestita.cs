using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Unisce il corpo e i capi cuciti da <see cref="SartoriaFigura"/> nei tre livelli di dettaglio. Si semplifica solo il corpo (viso, collo e mani del primo livello): i panni nascono
    /// già con meno colonne, perché le facce doppie rovinerebbero la riduzione. Il livello medio usa <see cref="TestaMedia"/>, l'ultimo è <see cref="SagomaLontana"/>.
    /// </summary>
    public static class FiguraVestita
    {
        const float MargineScollo = 0.01f;
        const float MargineBordo = 0.012f;
        const int CorpoMinimo = 200;
        const int Scarto = 4;

        public static float QuotaOcchi(DatiMeshFigura dati, IReadOnlyList<ZonaFigura> zone)
        {
            var quote = new List<float>();
            for (var i = 0; i < dati.Posizioni.Count && i < zone.Count; i++)
                if (zone[i] == ZonaFigura.Occhi) quote.Add(dati.Posizioni[i].y);
            return quote.Count == 0 ? dati.Ingombro().max.y - 0.13f : quote.Average();
        }

        public static DatiMeshFigura[] Livelli(DescrizioneFigura descrizione, DatiMeshFigura corpo, float yOcchi,
            Dictionary<string, Transform> ossa, IReadOnlyList<string> nomiOssa, Dictionary<string, int> indiceOsso, ConfigFigure config)
        {
            var parti = corpo.Pesi.Select(p => SagomaCorpo.ParteDi(nomiOssa[Dominante(p)])).ToArray();
            var sagoma = new SagomaCorpo(corpo.Posizioni.Select((p, i) => (p, parti[i])));
            var misure = Misura(corpo, parti, yOcchi, ossa);
            var fini = SartoriaFigura.Cuci(descrizione, misure, sagoma, true, out var veste);
            var radi = SartoriaFigura.Cuci(descrizione, misure, sagoma, false, out _);
            var lontani = SagomaLontana.Genera(descrizione, misure, sagoma, veste);

            var bordo = CopricapiFigura.Bordo(descrizione, misure);
            var nudo = TogliCoperti(corpo, parti, bordo, sagoma, misure);
            var vicino = Riduci(nudo, config.TriangoliLod0 - fini.Triangoli.Count / 3, config);
            return new[]
            {
                Unisci(vicino, fini, descrizione, indiceOsso), Unisci(new DatiMeshFigura(), radi, descrizione, indiceOsso),
                Unisci(new DatiMeshFigura(), lontani, descrizione, indiceOsso),
            };
        }

        static DatiMeshFigura Riduci(DatiMeshFigura dati, int triangoli, ConfigFigure config) =>
            SemplificaMesh.Riduci(dati, Mathf.Max(CorpoMinimo, triangoli - Scarto), config.PenalitaColore, config.PenalitaBordo);

        static int Dominante(BoneWeight p)
        {
            var (indice, peso) = (p.boneIndex0, p.weight0);
            if (p.weight1 > peso) (indice, peso) = (p.boneIndex1, p.weight1);
            if (p.weight2 > peso) (indice, peso) = (p.boneIndex2, p.weight2);
            return p.weight3 > peso ? p.boneIndex3 : indice;
        }

        static MisureFigura Misura(DatiMeshFigura corpo, ParteCorpo[] parti, float yOcchi, Dictionary<string, Transform> ossa)
        {
            var cima = float.MinValue;
            for (var i = 0; i < parti.Length; i++)
                if (parti[i] == ParteCorpo.Testa) cima = Mathf.Max(cima, corpo.Posizioni[i].y);
            var coscia = ossa["thigh_l"].position;
            return new MisureFigura
            {
                TestaCentro = ossa["Head"].position,
                AltezzaTesta = cima,
                YOcchi = yOcchi,
                YGomito = ossa["lowerarm_l"].position.y,
                YPolso = ossa["hand_l"].position.y,
                YCollo = ossa["neck_01"].position.y,
                YSpalle = ossa["upperarm_l"].position.y,
                YPetto = ossa["spine_02"].position.y,
                YBacino = ossa["pelvis"].position.y,
                YGinocchio = ossa["calf_l"].position.y,
                YCaviglia = ossa["foot_l"].position.y,
                LarghezzaBacino = Mathf.Abs(coscia.x) * 3.1f,
                SegnoSinistra = coscia.x >= 0f ? 1f : -1f,
            };
        }

        /// <summary>Tiene viso, collo e mani e toglie quello che i panni o il copricapo nascondono: non si vedrebbero e potrebbero bucare la stoffa.</summary>
        static DatiMeshFigura TogliCoperti(DatiMeshFigura corpo, ParteCorpo[] parti, System.Func<float, float> bordo,
            SagomaCorpo sagoma, MisureFigura m)
        {
            var centroTesta = sagoma.Centro(ParteCorpo.Testa, m.YOcchi + 0.02f, m.AltezzaTesta + 0.1f);
            bool Coperto(int i)
            {
                var p = corpo.Posizioni[i];
                if (parti[i] == ParteCorpo.Testa)
                    return bordo != null && p.y > bordo(Mathf.Atan2(p.x - centroTesta.x, p.z - centroTesta.y)) + MargineBordo;
                return parti[i] switch
                {
                    ParteCorpo.Avambraccio => p.y > ArtiFigura.YMano(m),
                    ParteCorpo.Collo => p.y < m.YCollo - MargineScollo,
                    _ => true,
                };
            }
            var coperti = new bool[corpo.Posizioni.Count];
            for (var i = 0; i < coperti.Length; i++) coperti[i] = Coperto(i);
            var risultato = corpo.Clona();
            risultato.Triangoli.Clear();
            for (var t = 0; t + 2 < corpo.Triangoli.Count; t += 3)
            {
                var (a, b, c) = (corpo.Triangoli[t], corpo.Triangoli[t + 1], corpo.Triangoli[t + 2]);
                if (coperti[a] && coperti[b] && coperti[c]) continue;
                risultato.Triangoli.Add(a);
                risultato.Triangoli.Add(b);
                risultato.Triangoli.Add(c);
            }
            return risultato;
        }

        public static DatiMeshFigura Unisci(DatiMeshFigura corpo, DatiCapo capi, DescrizioneFigura descrizione, Dictionary<string, int> indiceOsso)
        {
            var dati = corpo.Clona();
            var primo = dati.Posizioni.Count;
            var bianco = AtlanteFigura.Centro(RegioneAtlante.Bianco);
            foreach (var v in capi.Vertici)
            {
                dati.Posizioni.Add(v.Posizione);
                dati.Normali.Add(v.Normale);
                dati.Colori.Add(Scurisci(descrizione.Colore(v.Zona), v.Tono));
                dati.Uv.Add(bianco);
                dati.Pesi.Add(Pesi(v.Pesi, indiceOsso));
            }
            foreach (var t in capi.Triangoli) dati.Triangoli.Add(primo + t);
            return dati;
        }

        static Color32 Scurisci(Color32 c, float tono) => new Color32((byte)Mathf.Clamp(c.r * tono, 0f, 255f),
            (byte)Mathf.Clamp(c.g * tono, 0f, 255f), (byte)Mathf.Clamp(c.b * tono, 0f, 255f), 255);

        static BoneWeight Pesi(PesoOsso[] pesi, Dictionary<string, int> indiceOsso)
        {
            var ordinati = pesi.OrderByDescending(p => p.Peso).Take(4).ToArray();
            var somma = ordinati.Sum(p => p.Peso);
            var bw = new BoneWeight { boneIndex0 = indiceOsso[ordinati[0].Osso], weight0 = ordinati[0].Peso / somma };
            if (ordinati.Length > 1) (bw.boneIndex1, bw.weight1) = (indiceOsso[ordinati[1].Osso], ordinati[1].Peso / somma);
            if (ordinati.Length > 2) (bw.boneIndex2, bw.weight2) = (indiceOsso[ordinati[2].Osso], ordinati[2].Peso / somma);
            if (ordinati.Length > 3) (bw.boneIndex3, bw.weight3) = (indiceOsso[ordinati[3].Osso], ordinati[3].Peso / somma);
            return bw;
        }
    }
}
