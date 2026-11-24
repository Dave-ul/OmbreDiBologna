using System.Collections.Generic;
using System.Linq;

namespace OmbreDiBologna
{
    public enum TipoElemento { Strada, Piazza, Canale, Porta, Mura }

    /// <summary>Un elemento della pianta in gradi: una via OSM, una piazza, un canale, una porta o un tratto di mura.</summary>
    public sealed class ElementoPianta
    {
        public string Osm = "";
        public TipoElemento Tipo;
        public string Nome = "";
        public string Classe = "";
        public bool Coperto;
        public bool Poligono;
        /// <summary>Larghezza in metri reali decisa da una correzione; null per la larghezza della classe.</summary>
        public float? Larghezza;
        public List<List<PuntoGeo>> Tratti = new();
        /// <summary>Sigle delle fonti delle correzioni che l'hanno cambiato.</summary>
        public List<string> Fonti = new();

        public ElementoPianta Copia() => new()
        {
            Osm = Osm, Tipo = Tipo, Nome = Nome, Classe = Classe, Coperto = Coperto, Poligono = Poligono,
            Larghezza = Larghezza, Tratti = Tratti.Select(t => t.ToList()).ToList(), Fonti = Fonti.ToList(),
        };

        public override string ToString() => $"{Tipo} {Nome} ({Osm})";
    }
}
