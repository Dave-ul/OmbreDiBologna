using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Le parti del corpo su cui si misurano i capi.</summary>
    [Flags]
    public enum ParteCorpo
    {
        Testa = 1, Collo = 2, Tronco = 4, Clavicole = 8, BraccioAlto = 16, Avambraccio = 32, Gambe = 64,
        Busto = Tronco | Clavicole | Collo,
    }

    /// <summary>
    /// Il corpo vestito in posa di riposo come nuvola di punti: per ogni quota dà l'involucro convesso attorno a un centro.
    /// L'involucro convesso è come cade un panno: passa sopra gli incavi e sta sempre fuori dal corpo.
    /// Angoli: 0 davanti (+Z), un quarto di giro verso +X.
    /// </summary>
    public sealed class SagomaCorpo
    {
        public const int Direzioni = 48;
        const float DuePi = Mathf.PI * 2f;
        const int LarghezzaRicerca = 11;

        readonly List<(Vector3 Punto, ParteCorpo Parte)> punti;
        readonly Dictionary<(int, int, int, int, int, int), float[]> memoria = new Dictionary<(int, int, int, int, int, int), float[]>();

        public SagomaCorpo(IEnumerable<(Vector3, ParteCorpo)> punti)
        {
            this.punti = new List<(Vector3, ParteCorpo)>(punti);
        }

        /// <summary>L'osso dominante di un vertice dà la sua parte.</summary>
        public static ParteCorpo ParteDi(string osso)
        {
            if (osso == "Head") return ParteCorpo.Testa;
            if (Inizia(osso, "neck")) return ParteCorpo.Collo;
            if (Inizia(osso, "clavicle")) return ParteCorpo.Clavicole;
            if (Inizia(osso, "upperarm")) return ParteCorpo.BraccioAlto;
            if (Inizia(osso, "thigh") || Inizia(osso, "calf") || Inizia(osso, "foot") || Inizia(osso, "ball")) return ParteCorpo.Gambe;
            if (Inizia(osso, "spine") || osso == "pelvis" || osso == "root") return ParteCorpo.Tronco;
            return ParteCorpo.Avambraccio;
        }

        static bool Inizia(string osso, string prefisso) => osso.StartsWith(prefisso, StringComparison.Ordinal);

        /// <summary>Il baricentro in pianta dei punti di una parte fra due quote; con un lato diverso da zero solo quelli da quella parte (segno di x).</summary>
        public Vector2 Centro(ParteCorpo parte, float yMin, float yMax, int lato = 0)
        {
            var somma = Vector2.zero;
            var quanti = 0;
            foreach (var (p, di) in punti)
            {
                if ((di & parte) == 0 || p.y < yMin || p.y > yMax || lato != 0 && p.x * lato <= 0f) continue;
                somma += new Vector2(p.x, p.z);
                quanti++;
            }
            return quanti == 0 ? Vector2.zero : somma / quanti;
        }

        /// <summary>Raggio dell'involucro convesso della parte in una fascia di quote; zero se nella fascia non c'è niente.</summary>
        public float Raggio(ParteCorpo parte, Vector2 centro, float y, float semifascia, float angolo, int lato = 0)
        {
            var tabella = Tabella(parte, centro, y, semifascia, lato);
            var a = Mathf.Repeat(angolo / DuePi, 1f) * Direzioni;
            var i = Mathf.FloorToInt(a) % Direzioni;
            return Mathf.Lerp(tabella[i], tabella[(i + 1) % Direzioni], a - Mathf.Floor(a));
        }

        float[] Tabella(ParteCorpo parte, Vector2 centro, float y, float semifascia, int lato)
        {
            var chiave = ((int)parte, Mathf.RoundToInt(centro.x * 1000f), Mathf.RoundToInt(centro.y * 1000f),
                Mathf.RoundToInt(y * 1000f), Mathf.RoundToInt(semifascia * 1000f), lato);
            if (memoria.TryGetValue(chiave, out var pronta)) return pronta;
            var appoggio = new float[Direzioni];
            foreach (var (p, di) in punti)
            {
                if ((di & parte) == 0 || Mathf.Abs(p.y - y) > semifascia || lato != 0 && p.x * lato <= 0f) continue;
                for (var i = 0; i < Direzioni; i++)
                {
                    var a = i * DuePi / Direzioni;
                    appoggio[i] = Mathf.Max(appoggio[i], (p.x - centro.x) * Mathf.Sin(a) + (p.z - centro.y) * Mathf.Cos(a));
                }
            }
            var raggi = new float[Direzioni];
            for (var i = 0; i < Direzioni; i++)
            {
                raggi[i] = appoggio[i];
                for (var d = -LarghezzaRicerca; d <= LarghezzaRicerca; d++)
                {
                    var h = appoggio[(i + d + Direzioni) % Direzioni];
                    raggi[i] = Mathf.Min(raggi[i], h / Mathf.Cos(d * DuePi / Direzioni));
                }
            }
            return memoria[chiave] = raggi;
        }
    }

    /// <summary>Una superficie chiusa attorno al corpo (la veste principale o la testa): raggi per quota e direzione, su cui si posano gli accessori.</summary>
    public sealed class SuperficieFigura
    {
        public readonly Vector2 Centro;
        readonly List<float> quote = new List<float>();
        readonly List<float[]> raggi = new List<float[]>();

        public SuperficieFigura(Vector2 centro) => Centro = centro;

        public float Alto => quote[0];
        public float Basso => quote[quote.Count - 1];
        public int Anelli => quote.Count;
        public float Quota(int anello) => quote[anello];

        /// <summary>Gli anelli si aggiungono dall'alto in basso.</summary>
        public void Aggiungi(float quota, Func<float, float> raggio)
        {
            var tabella = new float[SagomaCorpo.Direzioni];
            for (var i = 0; i < tabella.Length; i++) tabella[i] = raggio(i * Mathf.PI * 2f / tabella.Length);
            quote.Add(quota);
            raggi.Add(tabella);
        }

        public float Raggio(float y, float angolo)
        {
            var i = 0;
            while (i < quote.Count - 2 && y < quote[i + 1]) i++;
            var t = Mathf.InverseLerp(quote[i], quote[i + 1], y);
            return Mathf.Lerp(Di(i, angolo), Di(i + 1, angolo), t);
        }

        float Di(int anello, float angolo)
        {
            var a = Mathf.Repeat(angolo / (Mathf.PI * 2f), 1f) * SagomaCorpo.Direzioni;
            var i = Mathf.FloorToInt(a) % SagomaCorpo.Direzioni;
            return Mathf.Lerp(raggi[anello][i], raggi[anello][(i + 1) % SagomaCorpo.Direzioni], a - Mathf.Floor(a));
        }

        public Vector3 Punto(float y, float angolo, float fuori = 0f) => Punto(Centro, Raggio(y, angolo) + fuori, y, angolo);

        public static Vector3 Punto(Vector2 centro, float raggio, float y, float angolo) =>
            new Vector3(centro.x + Mathf.Sin(angolo) * raggio, y, centro.y + Mathf.Cos(angolo) * raggio);

        /// <summary>Vero se il punto sta sotto la superficie di almeno il margine.</summary>
        public bool Copre(Vector3 p, float margine)
        {
            if (p.y > Alto || p.y < Basso) return false;
            var x = p.x - Centro.x;
            var z = p.z - Centro.y;
            return Mathf.Sqrt(x * x + z * z) < Raggio(p.y, Mathf.Atan2(x, z)) - margine;
        }
    }
}
