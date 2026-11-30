using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La nebbia della mappa: una griglia di copertura da 0 (scoperto) a 1 (nebbia). Le torri di osservazione la aprono con
    /// <see cref="Rivela"/> e il bordo resta sfumato; si ricostruisce dalle scoperte salvate, così la mappa di una partita
    /// ripresa è la stessa.
    /// </summary>
    public sealed class NebbiaMappa
    {
        public const float Coperta = 1f;
        public const float Scoperta = 0f;

        readonly float[] copertura;

        public NebbiaMappa(ProiezioneMappa proiezione, int lato, float sfumatura)
        {
            if (lato < 1) throw new ArgumentOutOfRangeException(nameof(lato), lato, "la griglia vuole almeno una cella");
            if (sfumatura < 0f)
                throw new ArgumentOutOfRangeException(nameof(sfumatura), sfumatura, "la sfumatura non può essere negativa");
            Proiezione = proiezione;
            Lato = lato;
            Sfumatura = sfumatura;
            copertura = new float[lato * lato];
            Reset();
        }

        public ProiezioneMappa Proiezione { get; }
        public int Lato { get; }
        /// <summary>Larghezza in metri del bordo sfumato attorno a ciò che si scopre.</summary>
        public float Sfumatura { get; }

        public void Reset()
        {
            for (var i = 0; i < copertura.Length; i++) copertura[i] = Coperta;
        }

        public float Copertura(int x, int y)
        {
            if (x < 0 || x >= Lato) throw new ArgumentOutOfRangeException(nameof(x), x, $"la griglia è larga {Lato}");
            if (y < 0 || y >= Lato) throw new ArgumentOutOfRangeException(nameof(y), y, $"la griglia è alta {Lato}");
            return copertura[y * Lato + x];
        }

        /// <summary>La copertura della cella che contiene l'uv; fuori dalla tela vale la cella del bordo.</summary>
        public float Copertura(Vector2 uv) => Copertura(
            Mathf.Clamp(Mathf.FloorToInt(uv.x * Lato), 0, Lato - 1),
            Mathf.Clamp(Mathf.FloorToInt(uv.y * Lato), 0, Lato - 1));

        /// <summary>Apre un cerchio di città attorno al punto, sfumando l'ultimo tratto del raggio.</summary>
        public void Rivela(Vector2 centroMondo, float raggio)
        {
            if (raggio <= 0f) return;
            var interno = Proiezione.Interno;
            var cellaX = interno.width / Lato;
            var cellaY = interno.height / Lato;
            var centro = Proiezione.InUv(centroMondo) * Lato;
            var daX = Mathf.Max(0, Mathf.FloorToInt(centro.x - raggio / cellaX - 1f));
            var aX = Mathf.Min(Lato - 1, Mathf.CeilToInt(centro.x + raggio / cellaX + 1f));
            var daY = Mathf.Max(0, Mathf.FloorToInt(centro.y - raggio / cellaY - 1f));
            var aY = Mathf.Min(Lato - 1, Mathf.CeilToInt(centro.y + raggio / cellaY + 1f));
            for (var y = daY; y <= aY; y++)
                for (var x = daX; x <= aX; x++)
                {
                    var punto = Proiezione.InMondo(new Vector2((x + 0.5f) / Lato, (y + 0.5f) / Lato));
                    var valore = CoperturaDi(Vector2.Distance(punto, centroMondo), raggio);
                    var indice = y * Lato + x;
                    if (valore < copertura[indice]) copertura[indice] = valore;
                }
        }

        /// <summary>
        /// La nebbia di una partita: per ogni torre già osservata apre il suo raggio, cercando la torre tra i punti
        /// d'interesse per nome (le torri marcate sono luoghi, torri gentilizie o campanili).
        /// </summary>
        public static NebbiaMappa DaScoperte(ProiezioneMappa proiezione, int lato, float sfumatura, ScoperteCitta scoperte,
            IEnumerable<PuntoInteresse> punti, IReadOnlyDictionary<string, float> raggiDelleTorri)
        {
            var nebbia = new NebbiaMappa(proiezione, lato, sfumatura);
            if (scoperte == null || raggiDelleTorri == null) return nebbia;
            var posizioni = new Dictionary<string, Vector2>();
            foreach (var punto in punti ?? Enumerable.Empty<PuntoInteresse>())
                if (!string.IsNullOrEmpty(punto.Nome)) posizioni[punto.Nome] = punto.Posizione;
            foreach (var nome in scoperte.Torri)
                if (posizioni.TryGetValue(nome, out var posizione) && raggiDelleTorri.TryGetValue(nome, out var raggio))
                    nebbia.Rivela(posizione, raggio);
            return nebbia;
        }

        float CoperturaDi(float distanza, float raggio)
        {
            if (distanza <= raggio - Sfumatura) return Scoperta;
            if (distanza >= raggio) return Coperta;
            return (distanza - (raggio - Sfumatura)) / Sfumatura;
        }
    }
}
