using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace OmbreDiBologna.Editor
{
    /// <summary>Legge un file dagli ZIP originali (anche ZIP annidati) o da una cartella della sorgente.</summary>
    public static class SorgenteEsterni
    {
        /// <summary>La cartella degli asset scaricati, fuori dal repo (libera, non finisce nella build).</summary>
        public const string CartellaPredefinita =
            "/home/davider/Unity/Progetti/Ombre di Bologna/Asset scaricati";

        public static byte[] Leggi(string radice, RigaEsterno riga)
        {
            var zip = Path.Combine(radice, riga.Zip.Replace('\\', '/'));
            if (File.Exists(zip) && zip.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                return DaZip(zip, riga.Percorso);
            if (Directory.Exists(zip))
            {
                var file = Path.Combine(zip, riga.Percorso.Replace('\\', '/'));
                if (File.Exists(file)) return File.ReadAllBytes(file);
            }
            if (File.Exists(zip) && Path.GetFileName(zip).Equals(riga.Percorso, StringComparison.OrdinalIgnoreCase))
                return File.ReadAllBytes(zip);
            throw new FileNotFoundException($"Manca {riga.Zip}/{riga.Percorso} in {radice}.");
        }

        static byte[] DaZip(string percorsoZip, string voceCercata)
        {
            using var archivio = ZipFile.OpenRead(percorsoZip);
            var voce = TrovaVoce(archivio, voceCercata);
            if (voce != null)
            {
                using var flusso = voce.Open();
                using var memoria = new MemoryStream();
                flusso.CopyTo(memoria);
                return memoria.ToArray();
            }
            foreach (var annidata in archivio.Entries.Where(e => e.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)))
            {
                using var flusso = annidata.Open();
                using var memoria = new MemoryStream();
                flusso.CopyTo(memoria);
                memoria.Position = 0;
                using var interno = new ZipArchive(memoria, ZipArchiveMode.Read);
                var trovata = TrovaVoce(interno, voceCercata);
                if (trovata == null) continue;
                using var letto = trovata.Open();
                using var risultato = new MemoryStream();
                letto.CopyTo(risultato);
                return risultato.ToArray();
            }
            throw new FileNotFoundException($"Nello ZIP {percorsoZip} non c'è {voceCercata}.");
        }

        static ZipArchiveEntry TrovaVoce(ZipArchive archivio, string percorso)
        {
            var cercata = percorso.Replace('\\', '/').TrimStart('/');
            return archivio.Entries.FirstOrDefault(e => e.FullName.Replace('\\', '/').Equals(cercata, StringComparison.OrdinalIgnoreCase))
                   ?? archivio.Entries.FirstOrDefault(e => e.FullName.Replace('\\', '/').EndsWith("/" + cercata, StringComparison.OrdinalIgnoreCase));
        }
    }
}
