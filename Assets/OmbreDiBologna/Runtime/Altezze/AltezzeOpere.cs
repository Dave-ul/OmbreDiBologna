using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>
    /// Mura, porte, torresotti, mulini e tintorie dalle righe di altezze-1506.tsv. Le porte e i torresotti sono tutti alti come
    /// la loro categoria (nessuna quota del 1506 li distingue): il confronto lo verifica riga per riga.
    /// </summary>
    public static class AltezzeOpere
    {
        /// <summary>Il varco d'acqua sotto le mura: la sua riga è l'altezza del varco, non di un cassero.</summary>
        public const string Grada = "La Grada";

        /// <summary>Porta le altezze nelle configurazioni usate dal builder (copie, non gli asset).</summary>
        public static void Applica(TabellaAltezze tabella, ConfigMura mura, ConfigCanali canali)
        {
            mura.AltezzaCassero = tabella.Altezza(CategorieAltezze.Cassero);
            mura.AltezzaTorresotto = tabella.Altezza(CategorieAltezze.Torresotto);
            canali.AltezzaMulino = tabella.Altezza(CategorieAltezze.Mulino);
            canali.AltezzaCasotto = tabella.Altezza(CategorieAltezze.Tintoria);
        }

        /// <summary>Le opere come il builder le fa, ognuna contro la sua riga.</summary>
        public static List<ScartoAltezza> Confronta(TabellaAltezze tabella, ConfigMura mura, ConfigCanali canali, ConfigAltezze config)
        {
            var scarti = new List<ScartoAltezza>
            {
                Una("mura (camminamento e merli)", tabella, CategorieAltezze.Mura, mura.AltezzaCammino + mura.AltezzaMerli, config),
                Una("cassero delle porte", tabella, CategorieAltezze.Cassero, mura.AltezzaCassero, config),
                Una("torresotti", tabella, CategorieAltezze.Torresotto, mura.AltezzaTorresotto, config),
                Una("mulini", tabella, CategorieAltezze.Mulino, canali.AltezzaMulino, config),
                Una("tintorie", tabella, CategorieAltezze.Tintoria, canali.AltezzaCasotto, config),
            };
            foreach (var riga in tabella.Righe)
            {
                if (riga.Nome == Grada) scarti.Add(Una(Grada, tabella, Grada, mura.AltezzaVarco, config));
                else if (riga.Tipo == TipoAltezza.Porta) scarti.Add(Una(riga.Nome, tabella, riga.Nome, mura.AltezzaCassero, config));
                else if (riga.Tipo == TipoAltezza.Torresotto) scarti.Add(Una(riga.Nome, tabella, riga.Nome, mura.AltezzaTorresotto, config));
            }
            return scarti;
        }

        static ScartoAltezza Una(string cosa, TabellaAltezze tabella, string nome, float generata, ConfigAltezze config)
        {
            var riga = tabella.Di(nome);
            return ConfrontoAltezze.Confronta(cosa, riga, generata, riga.Altezza1506, config);
        }
    }
}
