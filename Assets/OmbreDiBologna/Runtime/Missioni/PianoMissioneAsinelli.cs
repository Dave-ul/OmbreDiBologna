using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>I posti della missione 4 in metri di scena (x, y, z), con la cima dell'Asinelli in quota.</summary>
    public sealed class PostiMissioneAsinelli
    {
        public Vector3 PartenzaLucio;
        public Vector3 Michelangelo;
        public Vector3 Nerina;
        public Vector3 BaseAsinelli;
        /// <summary>Il lato dell'Asinelli in pianta, dai dati (8,15 m).</summary>
        public float Lato;
        public Vector3 Rocchetta;
        /// <summary>La porta della rocchetta, dove si entra nella salita a tratti.</summary>
        public Vector3 PortaRocchetta;
        /// <summary>I tre pianerottoli esterni della salita a tratti: rocchetta, metà torre, ultimo tratto.</summary>
        public Vector3[] Pianerottoli = Array.Empty<Vector3>();
        /// <summary>I gradini della scala interna, dal piano terra alla cima, dentro il lato della torre.</summary>
        public Vector3[] ScalaInterna = Array.Empty<Vector3>();
        public Vector3 CimaGherardo;
        /// <summary>I colmi delle case vicine, da prendere con il rampino, dal più vicino.</summary>
        public Vector3[] TettiVicini = Array.Empty<Vector3>();
        public Vector3 PuntoDiFuga;
    }

    /// <summary>
    /// Dove mettere la missione 4 sulla pianta vera: il cortile dietro San Petronio, Nerina e la rocchetta dal lato
    /// lontano dalla Garisenda, la scala interna e la cima a 97,2 m, i tetti vicini per il rampino. Le basi vengono dai
    /// dati dei luoghi, gli ingressi dalla pianta; nessun posto è inventato.
    /// </summary>
    public static class PianoMissioneAsinelli
    {
        /// <summary>La bottega di Michelangelo sta subito dietro la chiesa, non dentro.</summary>
        public const float DistanzaBottega = 3f;
        public const float ScostamentoMichelangelo = 1.5f;
        public const float ScostamentoPartenza = 2.5f;

        /// <summary>Nerina aspetta oltre la rocchetta, dal lato lontano dalla Garisenda.</summary>
        public const float DistanzaNerinaDallaRocchetta = 24f;
        public const float DistanzaFugaDaNerina = 2f;

        /// <summary>I tetti vicini da prendere con il rampino: entro questa distanza in pianta e sotto questa quota.</summary>
        public const float DistanzaMassimaTetti = 25f;
        public const float AltezzaMinimaTetto = 8f;
        public const float AltezzaMassimaTetto = 30f;

        const int NumeroTetti = 3;
        const float SpessoreMuro = 0.8f;
        const float RaggioMinimoScala = 0.5f;
        const int PassiScala = 96;
        const int GiriScala = 12;
        const float MargineCima = 0.5f;

        public static PostiMissioneAsinelli Calcola(ImprontaLuogo sanPetronio, ImprontaLuogo? asinelli,
            float altezzaAsinelli, ImprontaLuogo? garisenda, CittaStorica citta, ConfigLuoghi luoghi,
            ConfigCitta configCitta)
        {
            if (asinelli == null) throw new ArgumentNullException(nameof(asinelli));
            if (luoghi == null) throw new ArgumentNullException(nameof(luoghi));
            if (configCitta == null) throw new ArgumentNullException(nameof(configCitta));
            if (altezzaAsinelli <= 0f)
                throw new ArgumentOutOfRangeException(nameof(altezzaAsinelli), "la cima dell'Asinelli vuole una quota");
            var torre = asinelli.Value;
            var lato = Mathf.Min(torre.Larghezza, torre.Profondita);
            if (lato <= 0f) throw new ArgumentException("l'Asinelli non ha un lato in pianta", nameof(asinelli));
            var centro = torre.Centro;
            var lontano = LontanoDallaGarisenda(torre, garisenda);

            var cortile = sanPetronio.Centro - sanPetronio.Avanti *
                (sanPetronio.Profondita * 0.5f + DistanzaBottega);
            var nerina = centro + lontano *
                (lato * 0.5f + luoghi.ProfonditaRocchetta + DistanzaNerinaDallaRocchetta);
            var cima = centro + lontano * (lato * 0.5f - MargineCima);
            var faccia = centro + lontano * (lato * 0.5f);
            var fuori = faccia + lontano * 1.8f;
            var rocchetta = A3(centro + lontano * (lato * 0.5f + luoghi.ProfonditaRocchetta * 0.5f));
            var portaRocchetta = A3(centro + lontano * (lato * 0.5f + luoghi.ProfonditaRocchetta + 0.2f));
            var piano = new PostiMissioneAsinelli
            {
                PartenzaLucio = A3(cortile - sanPetronio.Destra * ScostamentoPartenza),
                Michelangelo = A3(cortile + sanPetronio.Destra * ScostamentoMichelangelo),
                Nerina = A3(nerina),
                BaseAsinelli = A3(centro),
                Lato = lato,
                Rocchetta = rocchetta,
                PortaRocchetta = portaRocchetta,
                Pianerottoli = Pianerottoli(fuori, altezzaAsinelli),
                ScalaInterna = Scala(centro, lontano, lato, altezzaAsinelli),
                CimaGherardo = A3(cima, altezzaAsinelli),
                TettiVicini = Tetti(citta, centro, altezzaAsinelli, configCitta),
                PuntoDiFuga = A3(nerina + lontano * DistanzaFugaDaNerina),
            };
            return piano;
        }

        /// <summary>Il lato della torre lontano dalla Garisenda: la rocchetta gira sugli altri tre lati.</summary>
        static Vector2 LontanoDallaGarisenda(ImprontaLuogo asinelli, ImprontaLuogo? garisenda)
        {
            var verso = garisenda.HasValue ? garisenda.Value.Centro - asinelli.Centro : Vector2.zero;
            if (verso.sqrMagnitude < 1e-4f) verso = -asinelli.Avanti;
            return -verso.normalized;
        }

        /// <summary>Tre pianerottoli fuori dal muro, a un quarto, metà e tre quarti dell'altezza: la salita a tratti.</summary>
        static Vector3[] Pianerottoli(Vector2 fuori, float altezza)
        {
            var pianerottoli = new Vector3[3];
            for (var i = 0; i < pianerottoli.Length; i++)
                pianerottoli[i] = new Vector3(fuori.x, altezza * (i + 1) / (pianerottoli.Length + 1), fuori.y);
            return pianerottoli;
        }

        /// <summary>
        /// La scala interna: un giro stretto dentro il lato della torre, dal piano terra alla cima. Ogni gradino resta
        /// dentro il muro e sale senza mai scendere.
        /// </summary>
        static Vector3[] Scala(Vector2 centro, Vector2 lontano, float lato, float altezza)
        {
            var raggio = Mathf.Max(RaggioMinimoScala, lato * 0.5f - SpessoreMuro);
            var passi = Mathf.Max(2, PassiScala);
            var scala = new Vector3[passi];
            for (var i = 0; i < passi; i++)
            {
                var t = i / (float)(passi - 1);
                var angolo = t * GiriScala * 360f;
                scala[i] = A3(centro + Ruota(lontano, angolo) * raggio, altezza * t);
            }
            return scala;
        }

        /// <summary>
        /// I colmi delle case più vicine all'Asinelli, entro la distanza del rampino e a un'altezza che si può
        /// prendere: dal più vicino, al massimo <see cref="NumeroTetti"/>.
        /// </summary>
        static Vector3[] Tetti(CittaStorica citta, Vector2 centro, float altezzaCima, ConfigCitta configCitta)
        {
            var tetti = new List<(Vector3 Punto, float Distanza)>();
            if (citta != null && citta.Isolati != null)
                foreach (var isolato in citta.Isolati)
                {
                    if (isolato == null || isolato.Case == null) continue;
                    foreach (var casa in isolato.Case)
                    {
                        if (casa == null) continue;
                        var colmo = PianoMissioneBologna.Colmo(casa, configCitta);
                        if (colmo.y < AltezzaMinimaTetto || colmo.y >= Mathf.Min(AltezzaMassimaTetto, altezzaCima))
                            continue;
                        var distanza = Vector2.Distance(new Vector2(colmo.x, colmo.z), centro);
                        if (distanza > DistanzaMassimaTetti) continue;
                        tetti.Add((colmo, distanza));
                    }
                }
            if (tetti.Count == 0)
                throw new InvalidOperationException(
                    "Bologna 1506: attorno all'Asinelli non c'è nessun tetto da prendere con il rampino.");
            tetti.Sort((a, b) => a.Distanza.CompareTo(b.Distanza));
            var scelti = Mathf.Min(NumeroTetti, tetti.Count);
            var punti = new Vector3[scelti];
            for (var i = 0; i < scelti; i++) punti[i] = tetti[i].Punto;
            return punti;
        }

        static Vector2 Ruota(Vector2 direzione, float gradi)
        {
            var radianti = gradi * Mathf.Deg2Rad;
            var coseno = Mathf.Cos(radianti);
            var seno = Mathf.Sin(radianti);
            return new Vector2(direzione.x * coseno - direzione.y * seno,
                direzione.x * seno + direzione.y * coseno);
        }

        static Vector3 A3(Vector2 punto, float quota = 0f) => new(punto.x, quota, punto.y);
    }
}
