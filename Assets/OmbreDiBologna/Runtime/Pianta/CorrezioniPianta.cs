using System.Collections.Generic;
using System.Linq;

namespace OmbreDiBologna
{
    public sealed class EsitoCorrezioni
    {
        public List<ElementoPianta> Elementi = new();
        /// <summary>Correzioni che non hanno trovato nessun elemento: di solito un nome scritto male.</summary>
        public List<Correzione> Inutili = new();
    }

    /// <summary>Applica le correzioni del 1506 a una copia degli elementi OSM.</summary>
    public static class CorrezioniPianta
    {
        public static EsitoCorrezioni Applica(IReadOnlyList<ElementoPianta> elementi, IReadOnlyList<Correzione> correzioni)
        {
            var esito = new EsitoCorrezioni { Elementi = elementi.Select(e => e.Copia()).ToList() };
            foreach (var correzione in correzioni)
                if (!Applica(esito.Elementi, correzione))
                    esito.Inutili.Add(correzione);
            return esito;
        }

        static bool Applica(List<ElementoPianta> elementi, Correzione correzione)
        {
            switch (correzione.Azione)
            {
                case AzioneCorrezione.Togli:
                    return elementi.RemoveAll(correzione.Riguarda) > 0;
                case AzioneCorrezione.AggiungiCanale:
                    elementi.Add(Canale(correzione));
                    return true;
                default:
                    return Cambia(elementi, correzione);
            }
        }

        static bool Cambia(List<ElementoPianta> elementi, Correzione correzione)
        {
            var bersagli = elementi.Where(e => correzione.Riguarda(e) && Adatto(e, correzione.Azione)).ToList();
            foreach (var e in bersagli)
            {
                switch (correzione.Azione)
                {
                    case AzioneCorrezione.Stringi: e.Larghezza = correzione.Larghezza; break;
                    case AzioneCorrezione.Scopri: e.Coperto = false; break;
                    case AzioneCorrezione.Mura: e.Tipo = TipoElemento.Mura; break;
                }
                e.Fonti.AddRange(correzione.SigleFonti);
            }
            return bersagli.Count > 0;
        }

        static bool Adatto(ElementoPianta e, AzioneCorrezione azione) => azione switch
        {
            AzioneCorrezione.Scopri => e.Tipo == TipoElemento.Canale,
            _ => e.Tipo is TipoElemento.Strada or TipoElemento.Piazza,
        };

        static ElementoPianta Canale(Correzione correzione) => new()
        {
            Osm = "correzione/" + correzione.Riga,
            Tipo = TipoElemento.Canale,
            Nome = correzione.Nome,
            Classe = "canal",
            Tratti = { correzione.Punti.ToList() },
            Fonti = correzione.SigleFonti.ToList(),
        };
    }
}
