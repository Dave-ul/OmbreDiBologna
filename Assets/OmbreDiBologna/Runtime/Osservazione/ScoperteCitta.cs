using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Le torri di osservazione già usate e i punti d'interesse già scoperti, per nome.</summary>
    public sealed class ScoperteCitta
    {
        readonly HashSet<string> torri = new();
        readonly HashSet<string> punti = new();

        public IReadOnlyCollection<string> Torri => torri;
        public IReadOnlyCollection<string> Punti => punti;

        public bool TorreScoperta(string nome) => torri.Contains(nome);

        public bool PuntoScoperto(string nome) => punti.Contains(nome);

        /// <summary>Segna la torre e torna i punti nel suo raggio che non erano ancora scoperti.</summary>
        public List<PuntoInteresse> Osserva(CimaTorre torre, IEnumerable<PuntoInteresse> tutti)
        {
            torri.Add(torre.Nome);
            var nuovi = new List<PuntoInteresse>();
            foreach (var punto in tutti)
                if (torre.Vede(punto.Posizione) && punti.Add(punto.Nome))
                    nuovi.Add(punto);
            return nuovi;
        }

        /// <summary>
        /// Segna i punti entro il raggio da una posizione in pianta (arrivandoci a piedi) e torna quelli nuovi: un punto già
        /// scoperto da una torre o arrivando non torna due volte.
        /// </summary>
        public List<PuntoInteresse> Arrivo(Vector2 posizione, IEnumerable<PuntoInteresse> tutti, float raggio)
        {
            var nuovi = new List<PuntoInteresse>();
            foreach (var punto in tutti)
                if ((punto.Posizione - posizione).sqrMagnitude <= raggio * raggio && punti.Add(punto.Nome))
                    nuovi.Add(punto);
            return nuovi;
        }

        /// <summary>I nomi in ordine alfabetico: lo stesso stato dà sempre lo stesso salvataggio.</summary>
        public DatiSalvataggio Esporta() => new()
        {
            TorriScoperte = torri.OrderBy(n => n, StringComparer.Ordinal).ToList(),
            PuntiScoperti = punti.OrderBy(n => n, StringComparer.Ordinal).ToList(),
        };

        /// <summary>Sostituisce lo stato con quello salvato; un salvataggio di una versione più nuova del gioco non si legge.</summary>
        public void Carica(DatiSalvataggio dati)
        {
            if (dati == null) throw new ArgumentNullException(nameof(dati));
            if (dati.Versione > DatiSalvataggio.VersioneAttuale)
                throw new InvalidOperationException($"Salvataggio di versione {dati.Versione}, questo gioco legge fino alla {DatiSalvataggio.VersioneAttuale}.");
            torri.Clear();
            punti.Clear();
            torri.UnionWith(dati.TorriScoperte ?? Enumerable.Empty<string>());
            punti.UnionWith(dati.PuntiScoperti ?? Enumerable.Empty<string>());
        }
    }
}
