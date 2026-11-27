using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    public enum TipoPorta
    {
        /// <summary>Cassero con il varco, rivellino e ponte levatoio sul fossato.</summary>
        Porta,
        /// <summary>Cassero senza varco: la porta è stata serrata.</summary>
        Murata,
        /// <summary>Torre con il varco a cavallo di una strada, sulla cerchia del Mille.</summary>
        Torresotto,
        /// <summary>Varco d'acqua con la grata, dove un canale passa sotto le mura.</summary>
        Grada,
    }

    /// <summary>Riga di Dati/porte-1506.tsv.</summary>
    public sealed class PortaDati
    {
        public TipoPorta Tipo;
        public string Nome = "";
        /// <summary>"via:", "canale:", "osm:" o "incrocio:" seguito dai nomi.</summary>
        public string Posizione = "";
        public string Fonte = "";
    }

    /// <summary>
    /// Le linee della cerchia in metri di gioco, tutte in senso antiorario: la faccia interna delle mura sul confine, quella
    /// esterna, i due bordi del fossato e la barriera oltre cui non si va.
    /// </summary>
    public sealed class AnelloMura
    {
        public List<Vector2> Interno = new();
        public List<Vector2> Esterno = new();
        public List<Vector2> FossatoDentro = new();
        public List<Vector2> FossatoFuori = new();
        public List<Vector2> Barriera = new();
        /// <summary>Larghezza del fossato in metri di gioco.</summary>
        public float LarghezzaFossato;
    }

    /// <summary>Pezzo dritto di mura lungo la faccia interna, da A a B: la città sta a sinistra, il fossato a destra.</summary>
    public sealed class TrattoMura
    {
        public Vector2 A;
        public Vector2 B;
    }

    /// <summary>Le mura tra due porte: tratti in fila e ascisse dei due capi lungo la faccia interna.</summary>
    public sealed class CortinaMura
    {
        public List<TrattoMura> Tratti = new();
        public float Da;
        public float A;
    }

    /// <summary>
    /// Porta posata sulla pianta. Sulle mura il centro sta sulla faccia interna e <see cref="Avanti"/> punta fuori; un
    /// torresotto ha il centro nella sua sagoma e <see cref="Avanti"/> lungo la strada che lo attraversa.
    /// </summary>
    public sealed class PortaPosata
    {
        public string Nome = "";
        public TipoPorta Tipo;
        public string Fonte = "";
        public Vector2 Centro;
        public Vector2 Avanti;
        /// <summary>Lungo la faccia interna delle mura (non per i torresotti).</summary>
        public float Ascissa;
        /// <summary>Lungo le mura, o di traverso alla strada per un torresotto.</summary>
        public float Larghezza;
        /// <summary>Per un torresotto, lungo la strada.</summary>
        public float Profondita;
        /// <summary>Dove non possono stare case.</summary>
        public List<Vector2> Impronta = new();
    }

    /// <summary>Canale scoperto in fila di punti, con la larghezza in metri di gioco; Fuori se sta oltre le mura.</summary>
    public sealed class PezzoCanale
    {
        public string Nome = "";
        public List<Vector2> Punti = new();
        public float Larghezza;
        public bool Fuori;
    }

    /// <summary>Tratto dritto d'acqua tra due punti: sezione larga <see cref="Larghezza"/>, sponde ai due lati.</summary>
    public sealed class TrattoCanale
    {
        public string Nome = "";
        public Vector2 A;
        public Vector2 B;
        public float Larghezza;
    }

    /// <summary>Dove una strada passa sopra il canale: la volta riempie la sezione e sopra resta il selciato.</summary>
    public sealed class VoltaCanale
    {
        public string Strada = "";
        public string Canale = "";
        public Vector2 Centro;
        /// <summary>Lungo il canale.</summary>
        public Vector2 Lungo;
        public float Lunghezza;
        /// <summary>Di traverso al canale, sponde comprese.</summary>
        public float Larghezza;
        public List<Vector2> Impronta = new();
    }

    /// <summary>Capo di un canale: chiuso da una testata, o sotto le mura se sta sul confine.</summary>
    public sealed class CapoCanale
    {
        public string Nome = "";
        public Vector2 Punto;
        /// <summary>Dal canale verso fuori, lungo l'asse.</summary>
        public Vector2 Verso;
        public float Larghezza;
        public bool SulleMura;
    }

    public sealed class ReteCanali
    {
        public List<PezzoCanale> Pezzi = new();
        public List<TrattoCanale> Tratti = new();
        public List<VoltaCanale> Volte = new();
        /// <summary>Capi che non continuano in un altro canale: lì va una testata.</summary>
        public List<CapoCanale> Capi = new();
        /// <summary>Dove i canali passano sotto le mura.</summary>
        public List<CapoCanale> Varchi = new();
    }

    /// <summary>Mulino a cavallo del canale, con la ruota a valle.</summary>
    public sealed class Mulino
    {
        public string Canale = "";
        public Vector2 Centro;
        public Vector2 Lungo;
        public float Lunghezza;
        /// <summary>Di traverso al canale, sbalzi compresi.</summary>
        public float Larghezza;
        public float LarghezzaCanale;
        public List<Vector2> Impronta = new();
    }

    /// <summary>Cortile dei tintori sulla sponda: due vasche verso il canale e un casotto dietro, dal cui tetto ci si tuffa.</summary>
    public sealed class Tintoria
    {
        public Vector2 Centro;
        public Vector2 Lungo;
        /// <summary>Dal canale verso il cortile.</summary>
        public Vector2 Lato;
        public List<Vector2> Impronta = new();
        public List<List<Vector2>> Vasche = new();
        public List<Vector2> Casotto = new();
    }

    public sealed class Opifici
    {
        public List<Mulino> Mulini = new();
        public List<Tintoria> Tintorie = new();
    }
}
