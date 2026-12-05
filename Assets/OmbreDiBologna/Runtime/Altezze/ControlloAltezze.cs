using System.Collections.Generic;
using System.Linq;

namespace OmbreDiBologna
{
    /// <summary>Un edificio di un altro file di Dati/ (luoghi, torri, campanili, porte), con l'altezza che quel file gli dà se la dà.</summary>
    public readonly struct EdificioDaControllare
    {
        public readonly string Nome;
        public readonly TipoAltezza Tipo;
        public readonly float? Altezza;

        public EdificioDaControllare(string nome, TipoAltezza tipo, float? altezza)
        {
            Nome = nome;
            Tipo = tipo;
            Altezza = altezza;
        }
    }

    /// <summary>
    /// altezze-1506.tsv contro gli altri file di Dati/: ogni edificio ha la sua riga, del tipo giusto, e dove l'altro file ripete
    /// l'altezza è la stessa (la fonte è una sola: i builder leggono altezze-1506.tsv).
    /// </summary>
    public static class ControlloAltezze
    {
        const float Tolleranza = 0.01f;

        /// <summary>Gli edifici dei file dei luoghi, delle torri, dei campanili e delle porte (testi dei .tsv).</summary>
        public static List<EdificioDaControllare> EdificiDaFile(string luoghi, string torri, string campanili, string porte) =>
            LettoreLuoghi.Principali(luoghi).Select(l => new EdificioDaControllare(l.Nome, TipoAltezza.Luogo, l.Altezza))
                .Concat(LettoreLuoghi.Torri(torri).Select(t => new EdificioDaControllare(t.Nome, TipoAltezza.Torre, t.Altezza)))
                .Concat(LettoreLuoghi.Torri(campanili).Select(t => new EdificioDaControllare(t.Nome, TipoAltezza.Campanile, t.Altezza)))
                .Concat(LettoreLuoghi.Porte(porte).Select(p => new EdificioDaControllare(p.Nome,
                    p.Tipo == TipoPorta.Torresotto ? TipoAltezza.Torresotto : TipoAltezza.Porta, null)))
                .ToList();

        public static List<string> Errori(TabellaAltezze tabella, IEnumerable<EdificioDaControllare> edifici)
        {
            var errori = new List<string>();
            foreach (var edificio in edifici)
            {
                if (!tabella.Prova(edificio.Nome, out var riga))
                {
                    errori.Add($"\"{edificio.Nome}\" non ha una riga in altezze-1506.tsv");
                    continue;
                }
                if (riga.Tipo != edificio.Tipo)
                    errori.Add($"\"{edificio.Nome}\" (riga {riga.Riga}) è di tipo {LettoreAltezze.NomeDi(riga.Tipo)}, non {LettoreAltezze.NomeDi(edificio.Tipo)}");
                if (edificio.Altezza is { } altezza && System.Math.Abs(altezza - riga.Altezza1506) > Tolleranza)
                    errori.Add($"\"{edificio.Nome}\": {altezza:0.##} m nel suo file, {riga.Altezza1506:0.##} m in altezze-1506.tsv (riga {riga.Riga})");
            }
            return errori;
        }
    }
}
