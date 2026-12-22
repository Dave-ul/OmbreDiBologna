using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Taglio dei triangoli sul piano del confine fra zone (prompt 9.4, giro A5 punto 2): polso, caviglia, collo.
    /// I vertici sul taglio sono interpolati (posizione vestita, UV, pesi d'osso) e la zona è quella del lato, così
    /// il bordo fra camicia, pelle, calza, scarpa è una linea netta e non un dente di sega.
    /// </summary>
    public static class FiguraConfini
    {
        public sealed class Contesto
        {
            public DatiMeshFigura Corpo;
            public Vector3[] Spostati;
            public ZonaFigura[] Zone;
            public string[] Ossa;
            public float[] Ascisse;
            public DescrizioneFigura Descrizione;
            public ConfigFigure Config;
            public Vector2 CentroBianco;
        }

        sealed class Vertice
        {
            public Vector3 Spost;
            public Vector2 Uv;
            public BoneWeight Peso;
            public int Seme;
            public float S;
            public int Famiglia;
        }

        /// <summary>Aggiunge al vestito il triangolo (a,b,c) del corpo, tagliato sui confini della sua famiglia.</summary>
        public static void Aggiungi(DatiMeshFigura dest, Contesto c, int a, int b, int cIdx)
        {
            var va = VerticeDi(c, a);
            var vb = VerticeDi(c, b);
            var vc = VerticeDi(c, cIdx);
            if (c.Zone[a] is ZonaFigura.Capelli or ZonaFigura.Barba or ZonaFigura.Occhi)
            {
                // Capelli, barba e occhi sono mesh a parte: tengono il loro colore, non quello della pelle sotto.
                EmettiPoligono(dest, c, new List<Vertice> { va, vb, vc }, c.Zone[a]);
                return;
            }
            if (va.Famiglia >= 0 && va.Famiglia == vb.Famiglia && vb.Famiglia == vc.Famiglia)
            {
                var poligoni = new List<List<Vertice>> { new List<Vertice> { va, vb, vc } };
                foreach (var soglia in Soglie(va.Famiglia, c.Config))
                {
                    var nuovi = new List<List<Vertice>>();
                    foreach (var poligono in poligoni)
                        TagliaPoligono(poligono, soglia, nuovi);
                    poligoni = nuovi;
                }
                foreach (var poligono in poligoni)
                {
                    var media = 0f;
                    foreach (var v in poligono) media += v.S;
                    media /= poligono.Count;
                    var zona = ZonaDi(va.Famiglia, media, c.Config,
                        c.Descrizione.ManiTinte ? ZonaFigura.ManiTinte : ZonaFigura.Pelle);
                    EmettiPoligono(dest, c, poligono, zona);
                }
                return;
            }
            // Triangolo fra ossa diverse (o fuori dalle famiglie): zona a maggioranza, come prima.
            var zonaMaggioranza = Maggioranza(c.Zone[a], c.Zone[b], c.Zone[cIdx]);
            EmettiPoligono(dest, c, new List<Vertice> { va, vb, vc }, zonaMaggioranza, c.Zone[a], c.Zone[b], c.Zone[cIdx]);
        }

        // Famiglie: 0/1 caviglia sinistra/destra, 2/3 polso sinistra/destra, 4 collo.
        static int Famiglia(string osso, float ascissa, out float s)
        {
            s = 0f;
            var lato = osso.EndsWith("_l", StringComparison.Ordinal) ? 0 : osso.EndsWith("_r", StringComparison.Ordinal) ? 1 : 0;
            // Ogni famiglia comprende anche l'osso vicino dal lato della soglia: così i triangoli che condividono
            // uno spigolo con un osso di confine si tagliano allo stesso punto e non restano fessure a T.
            if (osso.StartsWith("thigh", StringComparison.Ordinal)) { s = 0f; return lato; }
            if (osso.StartsWith("calf", StringComparison.Ordinal)) { s = ascissa; return lato; }
            if (osso.StartsWith("foot", StringComparison.Ordinal) || osso.StartsWith("ball", StringComparison.Ordinal) ||
                osso.StartsWith("toe", StringComparison.Ordinal)) { s = 1.02f; return lato; }
            if (osso.StartsWith("upperarm", StringComparison.Ordinal)) { s = 0f; return 2 + lato; }
            if (osso.StartsWith("lowerarm", StringComparison.Ordinal)) { s = ascissa; return 2 + lato; }
            if (osso.StartsWith("hand", StringComparison.Ordinal) || Dito(osso)) { s = 1.02f; return 2 + lato; }
            if (osso == "neck_01") { s = ascissa; return 4; }
            if (osso == "Head") { s = 1.1f; return 4; }
            return -1;
        }

        static bool Dito(string osso) =>
            osso.StartsWith("thumb", StringComparison.Ordinal) || osso.StartsWith("index", StringComparison.Ordinal) ||
            osso.StartsWith("middle", StringComparison.Ordinal) || osso.StartsWith("ring", StringComparison.Ordinal) ||
            osso.StartsWith("pinky", StringComparison.Ordinal);

        static float[] Soglie(int famiglia, ConfigFigure config) => famiglia switch
        {
            0 or 1 => new[] { 1f - config.FasciaScarpa },
            2 or 3 => new[] { 1f - config.FasciaPolsino, 1f },
            4 => new[] { config.FasciaColletto },
            _ => Array.Empty<float>(),
        };

        static ZonaFigura ZonaDi(int famiglia, float s, ConfigFigure config, ZonaFigura mani)
        {
            switch (famiglia)
            {
                case 0:
                case 1:
                    return s < 1f - config.FasciaScarpa ? ZonaFigura.Calze : ZonaFigura.Scarpe;
                case 2:
                case 3:
                    if (s < 1f - config.FasciaPolsino) return ZonaFigura.Veste;
                    return s < 1f ? ZonaFigura.Bianco : mani;
                case 4:
                    return s < config.FasciaColletto ? ZonaFigura.Bianco : ZonaFigura.Pelle;
                default:
                    return ZonaFigura.Veste;
            }
        }

        static Vertice VerticeDi(Contesto c, int indice)
        {
            var osso = indice < c.Ossa.Length ? c.Ossa[indice] : "pelvis";
            var ascissa = indice < c.Ascisse.Length ? c.Ascisse[indice] : 0f;
            return new Vertice
            {
                Spost = c.Spostati[indice],
                Uv = indice < c.Corpo.Uv.Count ? c.Corpo.Uv[indice] : c.CentroBianco,
                Peso = indice < c.Corpo.Pesi.Count ? c.Corpo.Pesi[indice] : new BoneWeight { weight0 = 1f },
                Seme = indice,
                Famiglia = Famiglia(osso, ascissa, out var s),
                S = s,
            };
        }

        static void TagliaPoligono(List<Vertice> poligono, float soglia, List<List<Vertice>> nuovi)
        {
            var bassi = new List<Vertice>();
            var alti = new List<Vertice>();
            for (var i = 0; i < poligono.Count; i++)
            {
                var corrente = poligono[i];
                var seguente = poligono[(i + 1) % poligono.Count];
                var dentroC = corrente.S < soglia;
                var dentroS = seguente.S < soglia;
                if (dentroC) bassi.Add(corrente); else alti.Add(corrente);
                if (dentroC == dentroS) continue;
                var t = (soglia - corrente.S) / (seguente.S - corrente.S);
                var taglio = Taglia(corrente, seguente, t, soglia);
                bassi.Add(taglio);
                alti.Add(taglio);
            }
            if (bassi.Count >= 3) nuovi.Add(bassi);
            if (alti.Count >= 3) nuovi.Add(alti);
        }

        static Vertice Taglia(Vertice a, Vertice b, float t, float soglia) => new Vertice
        {
            Spost = Vector3.Lerp(a.Spost, b.Spost, t),
            Uv = Vector2.Lerp(a.Uv, b.Uv, t),
            Peso = MisuraPesi(a.Peso, b.Peso, t),
            Seme = Mathf.RoundToInt((Mathf.Abs(a.Spost.x) + Mathf.Abs(a.Spost.y) + Mathf.Abs(a.Spost.z)) * 997f),
            S = soglia,
            Famiglia = a.Famiglia,
        };

        static BoneWeight MisuraPesi(BoneWeight a, BoneWeight b, float t)
        {
            var pesi = new Dictionary<int, float>();
            void Aggiungi(int indice, float peso)
            {
                if (peso <= 1e-5f) return;
                pesi.TryGetValue(indice, out var vecchio);
                pesi[indice] = vecchio + peso;
            }
            Aggiungi(a.boneIndex0, a.weight0 * (1f - t));
            Aggiungi(a.boneIndex1, a.weight1 * (1f - t));
            Aggiungi(a.boneIndex2, a.weight2 * (1f - t));
            Aggiungi(a.boneIndex3, a.weight3 * (1f - t));
            Aggiungi(b.boneIndex0, b.weight0 * t);
            Aggiungi(b.boneIndex1, b.weight1 * t);
            Aggiungi(b.boneIndex2, b.weight2 * t);
            Aggiungi(b.boneIndex3, b.weight3 * t);
            var elenco = new List<KeyValuePair<int, float>>(pesi);
            elenco.Sort((x, y) => y.Value.CompareTo(x.Value));
            var somma = 0f;
            for (var i = 0; i < Mathf.Min(4, elenco.Count); i++) somma += elenco[i].Value;
            if (somma <= 1e-6f) return new BoneWeight { boneIndex0 = elenco.Count > 0 ? elenco[0].Key : 0, weight0 = 1f };
            var risultato = new BoneWeight { weight0 = 1f };
            for (var i = 0; i < Mathf.Min(4, elenco.Count); i++)
            {
                var peso = elenco[i].Value / somma;
                switch (i)
                {
                    case 0: risultato.boneIndex0 = elenco[i].Key; risultato.weight0 = peso; break;
                    case 1: risultato.boneIndex1 = elenco[i].Key; risultato.weight1 = peso; break;
                    case 2: risultato.boneIndex2 = elenco[i].Key; risultato.weight2 = peso; break;
                    case 3: risultato.boneIndex3 = elenco[i].Key; risultato.weight3 = peso; break;
                }
            }
            return risultato;
        }

        static void EmettiPoligono(DatiMeshFigura dest, Contesto c, List<Vertice> poligono, ZonaFigura zona,
            ZonaFigura? zonaA = null, ZonaFigura? zonaB = null, ZonaFigura? zonaC = null)
        {
            var indici = new int[poligono.Count];
            for (var i = 0; i < poligono.Count; i++)
            {
                var z = poligono.Count == 3 && zonaA.HasValue ? (i == 0 ? zonaA.Value : i == 1 ? zonaB.Value : zonaC.Value) : zona;
                indici[i] = Emetti(dest, c, poligono[i], z);
            }
            for (var i = 1; i + 1 < indici.Length; i++)
            {
                dest.Triangoli.Add(indici[0]);
                dest.Triangoli.Add(indici[i]);
                dest.Triangoli.Add(indici[i + 1]);
            }
        }

        static int Emetti(DatiMeshFigura dest, Contesto c, Vertice v, ZonaFigura zona)
        {
            var indice = dest.Posizioni.Count;
            dest.Posizioni.Add(v.Spost);
            dest.Normali.Add(Vector3.up);
            dest.Colori.Add(Colore(zona, c.Descrizione, v.Seme));
            var texturizzata = zona == ZonaFigura.Pelle || zona == ZonaFigura.ManiTinte ||
                               zona == ZonaFigura.Capelli || zona == ZonaFigura.Barba || zona == ZonaFigura.Occhi;
            dest.Uv.Add(texturizzata ? v.Uv : c.CentroBianco);
            dest.Pesi.Add(v.Peso);
            return indice;
        }

        static Color32 Colore(ZonaFigura zona, DescrizioneFigura descrizione, int seme)
        {
            var colore = descrizione.Colore(zona);
            var scuro = 0.80f + 0.20f * ((seme * 37) % 7) / 6f;
            return new Color32(
                (byte)Mathf.Clamp(colore.r * scuro, 0f, 255f),
                (byte)Mathf.Clamp(colore.g * scuro, 0f, 255f),
                (byte)Mathf.Clamp(colore.b * scuro, 0f, 255f), 255);
        }

        static ZonaFigura Maggioranza(ZonaFigura a, ZonaFigura b, ZonaFigura c)
        {
            if (a == b || a == c) return a;
            if (b == c) return b;
            return a;
        }
    }
}
