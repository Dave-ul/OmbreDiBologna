using System.Collections.Generic;
using System.Linq;

namespace OmbreDiBologna
{
    public enum AzioneCorrezione { Togli, Stringi, Scopri, Mura, AggiungiCanale }

    /// <summary>Una riga di Dati/correzioni-1506.tsv: cosa cambiare nella pianta OSM per tornare al 1506, e perché.</summary>
    public sealed class Correzione
    {
        public AzioneCorrezione Azione;
        /// <summary>Uno o più nomi separati da "|".</summary>
        public string Nome = "";
        public float Larghezza;
        public List<PuntoGeo> Punti = new();
        public string Fonte = "";
        public string Nota = "";
        public int Riga;

        public IEnumerable<string> Nomi => Nome.Split('|').Select(n => n.Trim()).Where(n => n.Length > 0);

        public bool Riguarda(ElementoPianta elemento) => Nomi.Contains(elemento.Nome);

        public IEnumerable<string> SigleFonti => Fonte.Split(';').Select(f => f.Trim()).Where(f => f.Length > 0);

        public override string ToString() => $"riga {Riga}: {Azione} {Nome}";
    }
}
