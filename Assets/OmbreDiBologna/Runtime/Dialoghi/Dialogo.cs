using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>
    /// Un dialogo letto da JSON: l'id, chi parla (id del personaggio e nome mostrato), il nodo da cui si comincia e i nodi con
    /// le loro uscite. Il primo nodo è <see cref="Iniziale"/>; un nodo senza <see cref="BattutaDialogo.Prossimo"/> e senza scelte
    /// è la fine del dialogo.
    /// </summary>
    [Serializable]
    public sealed class Dialogo
    {
        public string Id;
        /// <summary>Gli id dei personaggi e il nome che si legge nei sottotitoli.</summary>
        public Dictionary<string, string> Personaggi = new();
        public string Iniziale;
        public List<BattutaDialogo> Nodi = new();

        /// <summary>Il nodo con quell'id; null se non c'è.</summary>
        public BattutaDialogo Nodo(string id)
        {
            if (Nodi == null || string.IsNullOrWhiteSpace(id)) return null;
            foreach (var nodo in Nodi)
                if (nodo != null && string.Equals(nodo.Id, id, StringComparison.Ordinal))
                    return nodo;
            return null;
        }
    }

    /// <summary>Una battuta: chi la dice, il testo, i secondi se scorre da sola, l'uscita e le scelte di chi ascolta.</summary>
    [Serializable]
    public sealed class BattutaDialogo
    {
        public string Id;
        public string Chi;
        public string Testo;
        /// <summary>Secondi che la battuta resta se non ha scelte; con le scelte si aspetta solo la scelta.</summary>
        public float Secondi;
        /// <summary>Il nodo dopo; vuoto se è la fine del dialogo.</summary>
        public string Prossimo;
        public List<SceltaDialogo> Scelte = new();
    }

    /// <summary>Una scelta da leggere a schermo e il nodo a cui porta.</summary>
    [Serializable]
    public sealed class SceltaDialogo
    {
        public string Testo;
        public string Prossimo;
    }
}
