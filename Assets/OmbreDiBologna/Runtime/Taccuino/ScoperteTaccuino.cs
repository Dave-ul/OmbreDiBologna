using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Un luogo da scoprire: id e cerchio in pianta entro cui Lucio lo riconosce.</summary>
    public readonly struct LuogoDaScoprire
    {
        public readonly string Id;
        public readonly Vector2 Centro;
        public readonly float Raggio;

        public LuogoDaScoprire(string id, Vector2 centro, float raggio)
        {
            Id = id;
            Centro = centro;
            Raggio = raggio;
        }
    }

    /// <summary>
    /// I luoghi del taccuino già scoperti: si scoprono una volta sola, arrivandoci o vedendoli da una torre di
    /// osservazione, e restano nel salvataggio.
    /// </summary>
    public sealed class ScoperteTaccuino
    {
        readonly List<string> ordine = new();
        readonly HashSet<string> visti = new(StringComparer.Ordinal);

        /// <summary>Gli id nell'ordine in cui sono stati scoperti.</summary>
        public IReadOnlyList<string> Ordine => ordine;

        public bool Scoperto(string id) =>
            !string.IsNullOrWhiteSpace(id) && visti.Contains(id.Trim());

        /// <summary>Segna il luogo; vero solo la prima volta che lo si scopre.</summary>
        public bool Scopri(string id)
        {
            var pulito = id?.Trim();
            if (string.IsNullOrEmpty(pulito) || !visti.Add(pulito)) return false;
            ordine.Add(pulito);
            return true;
        }

        /// <summary>I luoghi nel cui raggio sta la posizione di Lucio, nell'ordine dei luoghi dati.</summary>
        public List<string> ScopriVicini(Vector2 posizione, IEnumerable<LuogoDaScoprire> luoghi)
        {
            var nuovi = new List<string>();
            foreach (var luogo in luoghi ?? Array.Empty<LuogoDaScoprire>())
                if (Dentro(posizione, luogo.Centro, luogo.Raggio) && Scopri(luogo.Id))
                    nuovi.Add(luogo.Id.Trim());
            return nuovi;
        }

        /// <summary>I luoghi che una torre osservata vede, nell'ordine dei luoghi dati (come <see cref="ScoperteCitta"/>).</summary>
        public List<string> ScopriDaTorre(Vector2 centroTorre, float raggioVista, IEnumerable<LuogoDaScoprire> luoghi)
        {
            var nuovi = new List<string>();
            foreach (var luogo in luoghi ?? Array.Empty<LuogoDaScoprire>())
                if (Dentro(centroTorre, luogo.Centro, raggioVista) && Scopri(luogo.Id))
                    nuovi.Add(luogo.Id.Trim());
            return nuovi;
        }

        static bool Dentro(Vector2 da, Vector2 a, float raggio) =>
            raggio > 0f && (da - a).sqrMagnitude <= raggio * raggio;

        /// <summary>Gli id in ordine alfabetico: lo stesso stato dà sempre lo stesso salvataggio.</summary>
        public List<string> Esporta()
        {
            var copia = new List<string>(ordine);
            copia.Sort(StringComparer.Ordinal);
            return copia;
        }

        /// <summary>Riprende le scoperte salvate, scartando id vuoti o doppi.</summary>
        public void Carica(IEnumerable<string> ids)
        {
            ordine.Clear();
            visti.Clear();
            foreach (var id in ids ?? Array.Empty<string>()) Scopri(id);
        }

        public void Carica(DatiSalvataggio dati)
        {
            if (dati == null) throw new ArgumentNullException(nameof(dati));
            Carica(dati.LuoghiScoperti);
        }
    }
}
