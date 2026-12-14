using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Materiali della città: una tinta per facciata (la texture dell'intonaco moltiplicata per il colore), pietra,
    /// coppi, legno, finestre, pavimenti, mattone a vista, cornici del trim sheet e l'atlante di finestre e porte.
    /// Con la guida di stile ogni materiale è URP Lit con la sua _BaseMap e ripetizione 1: gli UV portano i metri.
    /// </summary>
    public sealed class MaterialiCitta
    {
        const string Prefisso = "Citta_";

        public readonly Material[] Tinte;
        public readonly Material Pietra;
        public readonly Material Coppi;
        public readonly Material Legno;
        public readonly Material Finestre;
        public readonly Material Selciato;
        public readonly Material Lastricato;
        public readonly Material Mattone;
        public readonly Material Cornice;
        public readonly Material Atlante;

        public MaterialiCitta(ConfigCitta config) : this(config, null, FonteMateriali.Config)
        {
        }

        public MaterialiCitta(ConfigCitta config, ConfigMateriali stile, FonteMateriali fonte)
        {
            Tinte = new Material[config.Tinte.Length];
            if (stile == null)
            {
                for (var i = 0; i < Tinte.Length; i++) Tinte[i] = MaterialiPalestra.TintaUnita($"{Prefisso}Tinta_{i}", config.Tinte[i]);
                Pietra = MaterialiPalestra.TintaUnita(Prefisso + "Pietra", config.Pietra);
                Legno = MaterialiPalestra.TintaUnita(Prefisso + "Legno", config.Legno);
                Finestre = MaterialiPalestra.TintaUnita(Prefisso + "Finestre", config.Finestre);
                Selciato = MaterialiPalestra.TintaUnita(Prefisso + "Selciato", config.Selciato);
                Lastricato = MaterialiPalestra.TintaUnita(Prefisso + "Lastricato", config.Lastricato);
                Mattone = Pietra;
                Cornice = Pietra;
                Atlante = Finestre;
                Coppi = MaterialiPalestra.TintaUnita(Prefisso + "Coppi", config.Coppi);
                return;
            }
            var intonaco = TextureMateriali.TexturePannello(TextureMateriali.NomeIntonacoTinta);
            for (var i = 0; i < Tinte.Length; i++) Tinte[i] = Lit($"{Prefisso}Tinta_{i}", intonaco, config.Tinte[i]);
            Pietra = Lit(Prefisso + "Pietra", Texture(stile, TipoSuperficie.Macigno, fonte), Color.white);
            Legno = Lit(Prefisso + "Legno", Texture(stile, TipoSuperficie.Legno, fonte), Color.white);
            Coppi = Lit(Prefisso + "Coppi", Texture(stile, TipoSuperficie.Coppi, fonte), Color.white);
            Selciato = Lit(Prefisso + "Selciato", Texture(stile, TipoSuperficie.Selciato, fonte), Color.white);
            Lastricato = Lit(Prefisso + "Lastricato", Texture(stile, TipoSuperficie.Selciato, fonte), Color.white);
            Mattone = Lit(Prefisso + "Mattone", Texture(stile, TipoSuperficie.Mattone, fonte), Color.white);
            Cornice = Lit(Prefisso + "Cornice", TextureMateriali.TexturePannello(TextureMateriali.NomeTrimSheet), Color.white);
            Atlante = Lit(Prefisso + "Atlante", TextureMateriali.TexturePannello(TextureMateriali.NomeAtlante), Color.white);
            Finestre = Atlante;
        }

        /// <summary>La texture della superficie secondo la fonte richiesta (config, generata o CC0).</summary>
        public static Texture Texture(ConfigMateriali stile, TipoSuperficie tipo, FonteMateriali fonte) =>
            TextureMateriali.Texture(stile, tipo, fonte);

        /// <summary>Lit opaco con la texture ripetuta una volta: la scala la danno gli UV in metri divisi per la ripetizione.</summary>
        static Material Lit(string nome, Texture texture, Color colore) => MaterialiStile.Lit(nome, texture, colore);
    }
}
