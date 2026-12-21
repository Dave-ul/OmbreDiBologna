using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    public enum TipoIsolato
    {
        /// <summary>Case a schiera tutto attorno.</summary>
        Case,
        /// <summary>Poche case lungo i fronti, il resto muro di cinta con l'orto dentro.</summary>
        Orto,
        /// <summary>Muro di cinta, orto e, se c'era, un chiostro.</summary>
        Convento,
        /// <summary>Isolato troppo stretto per l'anello: un blocco unico con la terrazza.</summary>
        Massa,
    }

    /// <summary>Torre gentilizia o campanile già sulla pianta: punto in metri di gioco, altezza da altezze-1506.tsv, lato in metri reali.</summary>
    public sealed class TorreSullaPianta
    {
        public string Nome = "";
        public Vector2 Punto;
        public float Altezza;
        public float Lato;
    }

    public sealed class ConventoSullaPianta
    {
        public string Nome = "";
        public Vector2 Punto;
        public bool Chiostro;
    }

    /// <summary>Pezzo d'angolo o di riempimento con la sua altezza: prisma sul contorno con il tetto a padiglione.</summary>
    public sealed class CorpoAngolo
    {
        public List<Vector2> Contorno = new();
        public List<TrattoFacciata> SullaStrada = new();
        public int Piani;
        public float AltezzaFacciata;
        public int Tinta;
        /// <summary>Zona di altezze-1506.tsv da cui vengono i piani.</summary>
        public ZonaAltezza Zona;
        /// <summary>Nome della via del primo tratto di facciata.</summary>
        public string Via = string.Empty;
    }

    /// <summary>Muro di cinta con la faccia esterna da A a B: lo spessore sta a sinistra, dentro l'isolato.</summary>
    public sealed class MuroCinta
    {
        public Vector2 A;
        public Vector2 B;
    }

    /// <summary>Torre posata nell'isolato: imbardata allineata alla via più vicina, misure in metri di gioco.</summary>
    public sealed class TorrePosata
    {
        public string Nome = "";
        public Vector2 Centro;
        public float Imbardata;
        public float Lato;
        public float Altezza;
        public List<Vector2> Impronta = new();
    }

    public sealed class IsolatoCostruito
    {
        public int Indice;
        public TipoIsolato Tipo;
        public string Convento = "";
        /// <summary>Punto sicuramente dentro l'isolato: decide il quartiere.</summary>
        public Vector2 Centro;
        public List<Vector2> Facciata = new();
        public float Profondita;
        public List<Casa> Case = new();
        public List<CorpoAngolo> Angoli = new();
        public List<MuroCinta> Muri = new();
        /// <summary>Quello che resta dentro l'anello: cortili, o l'orto per orti e conventi.</summary>
        public List<Vector2> Cortile = new();
        public List<TorrePosata> Torri = new();
    }

    /// <summary>Gli isolati di Bologna nel 1506 pronti per il builder, più quelli che non si sono potuti costruire.</summary>
    public sealed class CittaStorica
    {
        public List<IsolatoCostruito> Isolati = new();
        public List<int> Scartati = new();
        public List<string> TorriFuori = new();
    }
}
