using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Da dove viene la texture di una superficie: dal generatore con un seme o da un file CC0 già scaricato.</summary>
    public enum FonteSuperficie
    {
        Generata,
        Cc0,
    }

    /// <summary>Come vestire una superficie: fonte, ripetizione in metri, lato della texture e seme del generatore.</summary>
    [Serializable]
    public struct VoceSuperficie
    {
        public TipoSuperficie Tipo;
        public FonteSuperficie Fonte;
        [Tooltip("Nome del file CC0 senza percorso, vuoto per le texture generate.")]
        public string FileCc0;
        [Tooltip("Quanti metri copre una ripetizione della texture.")]
        public float MetriPerRipetizione;
        [Tooltip("Lato in pixel: potenza di 2 fra 64 e 1024.")]
        public int Lato;
        public int Seme;
        [Tooltip("La texture ha un canale alfa: si comprime in DXT5 invece che in DXT1.")]
        public bool ConAlfa;

        public VoceSuperficie(TipoSuperficie tipo, FonteSuperficie fonte, string fileCc0, float metriPerRipetizione,
            int lato, int seme, bool conAlfa)
        {
            Tipo = tipo;
            Fonte = fonte;
            FileCc0 = fileCc0;
            MetriPerRipetizione = metriPerRipetizione;
            Lato = lato;
            Seme = seme;
            ConAlfa = conAlfa;
        }
    }

    /// <summary>
    /// La guida di stile in dati: palette, come vestire ogni superficie, le fasce del trim sheet, i riquadri
    /// dell'atlante e il bilancio di triangoli, materiali e texture per categoria.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config materiali", fileName = "ConfigMateriali")]
    public sealed class ConfigMateriali : ScriptableObject
    {
        [Header("Palette")]
        public PaletteStile Palette = PaletteStile.Bologna;

        [Header("Superfici")]
        public VoceSuperficie[] Superfici = Array.Empty<VoceSuperficie>();

        [Header("Trim sheet")]
        public FasciaTrim[] Fasce = Array.Empty<FasciaTrim>();

        [Header("Atlante")]
        public RiquadroAtlante[] Riquadri = Array.Empty<RiquadroAtlante>();

        [Header("Bilancio")]
        [Tooltip("Misura di oggi 246 triangoli per casa: il tetto è il doppio, per i dettagli del 9.3 nel LOD vicino.")]
        [Min(1)] public int TriangoliPerCasa = 490;
        [Tooltip("Il più grande misurato è la Rocca di Galliera con 5.736 triangoli: il tetto è più metà.")]
        [Min(1)] public int TriangoliPerLuogo = 8700;
        [Tooltip("Figura piena, a distanza ravvicinata (9.4).")]
        [Min(1)] public int TriangoliPerFiguraVicina = 3000;
        [Tooltip("Figura semplice, a media distanza (9.4).")]
        [Min(1)] public int TriangoliPerFiguraMedia = 800;
        [Tooltip("Sagoma lontana, pronta per le istanze (9.4).")]
        [Min(1)] public int TriangoliPerFiguraSagoma = 150;
        [Min(1)] public int MaterialiPerCasa = 6;
        [Min(1)] public int MaterialiPerLuogo = 12;
        [Min(1)] public int MaterialiPerFigura = 3;
        [Min(0.1f)] public float MegabyteTextureMassimi = 8f;

        /// <summary>La voce della superficie; se manca, un intonaco di ripiego (le superfici nuove si aggiungono qui).</summary>
        public VoceSuperficie Voce(TipoSuperficie tipo)
        {
            var trovate = Superfici;
            if (trovate != null)
                foreach (var voce in trovate)
                    if (voce.Tipo == tipo) return voce;
            return new VoceSuperficie(TipoSuperficie.Intonaco, FonteSuperficie.Generata, string.Empty, 4f, 256, 0, false);
        }

        /// <summary>Quanti metri copre una ripetizione della superficie: la proiezione a scatola divide per questo.</summary>
        public float MetriDi(TipoSuperficie tipo) => Voce(tipo).MetriPerRipetizione;

        /// <summary>La configurazione della guida di stile, per i test e per il builder quando l'asset manca.</summary>
        public static ConfigMateriali Predefinita()
        {
            var config = CreateInstance<ConfigMateriali>();
            config.name = "ConfigMateriali";
            config.Palette = PaletteStile.Bologna;
            config.Superfici = SuperficiPredefinite();
            config.Fasce = FascePredefinite();
            config.Riquadri = RiquadriPredefiniti();
            return config;
        }

        /// <summary>Le superfici con le fonti CC0 scelte nella guida di stile; le altre restano generate.</summary>
        public static ConfigMateriali PredefinitaCc0()
        {
            var config = Predefinita();
            config.Superfici = ConCc0(config.Superfici);
            return config;
        }

        /// <summary>I candidati CC0 della guida di stile: mattone, intonaco, coppi, legno, macigno e selciato.</summary>
        public static string FileCc0(TipoSuperficie tipo) => tipo switch
        {
            TipoSuperficie.Mattone => "red_brick_03",
            TipoSuperficie.Intonaco => "Plaster001",
            TipoSuperficie.Coppi => "RoofingTiles013A",
            TipoSuperficie.Legno => "wood_planks",
            TipoSuperficie.Macigno => "sandstone_blocks_05",
            TipoSuperficie.Selciato => "cobblestone_floor_04",
            _ => string.Empty,
        };

        static VoceSuperficie[] ConCc0(VoceSuperficie[] voci)
        {
            var copia = new VoceSuperficie[voci.Length];
            for (var i = 0; i < voci.Length; i++)
            {
                var file = FileCc0(voci[i].Tipo);
                copia[i] = string.IsNullOrEmpty(file) ? voci[i] : new VoceSuperficie(voci[i].Tipo, FonteSuperficie.Cc0, file,
                    voci[i].MetriPerRipetizione, voci[i].Lato, voci[i].Seme, voci[i].ConAlfa);
            }
            return copia;
        }

        /// <summary>
        /// Le fonti scelte guardando le foto di confronto: tutto generato tranne il macigno, che viene dalla texture CC0
        /// sandstone_blocks_05 (la pietra dipinta a mano non reggeva il confronto). Il selciato copre 1,5 m per ripetizione,
        /// così i ciottoli da 9 celle fanno 12-18 cm.
        /// </summary>
        static VoceSuperficie[] SuperficiPredefinite() => new[]
        {
            Generata(TipoSuperficie.Mattone, GeneratoreTexture.RipetizioneMattone, 512, 1506),
            Generata(TipoSuperficie.Intonaco, 4f, 256, 1507),
            Generata(TipoSuperficie.Cotto, GeneratoreTexture.RipetizioneCotto, 256, 1508),
            Generata(TipoSuperficie.Coppi, 1.2f, 256, 1509),
            Generata(TipoSuperficie.Legno, 1f, 256, 1510),
            DaCc0(TipoSuperficie.Macigno, 3f, 256, 1511),
            Generata(TipoSuperficie.Selciato, 1.5f, 512, 1512),
            Generata(TipoSuperficie.TerraBattuta, 6f, 256, 1513),
            Generata(TipoSuperficie.Acqua, 8f, 256, 1514),
            Generata(TipoSuperficie.IntonacoScrostato, 4f, 256, 1515),
            Generata(TipoSuperficie.CoppiNeve, 1.2f, 256, 1516),
            Generata(TipoSuperficie.Orto, 6f, 256, 1517),
        };

        static VoceSuperficie DaCc0(TipoSuperficie tipo, float metri, int lato, int seme) =>
            new(tipo, FonteSuperficie.Cc0, FileCc0(tipo), metri, lato, seme, false);

        static VoceSuperficie Generata(TipoSuperficie tipo, float metri, int lato, int seme) =>
            new(tipo, FonteSuperficie.Generata, string.Empty, metri, lato, seme, false);

        /// <summary>Cinque fasce da 0,2: cotto, macigno, legno, selciato e intonaco, in quest'ordine dall'alto.</summary>
        static FasciaTrim[] FascePredefinite() => new[]
        {
            new FasciaTrim("Cotto", 0f, 0.2f),
            new FasciaTrim("Macigno", 0.2f, 0.4f),
            new FasciaTrim("Legno", 0.4f, 0.6f),
            new FasciaTrim("Selciato", 0.6f, 0.8f),
            new FasciaTrim("Intonaco", 0.8f, 1f),
        };

        /// <summary>Quattro colonne per due righe, nello stesso ordine dei riquadri di <see cref="GeneratoreTexture"/>.</summary>
        static RiquadroAtlante[] RiquadriPredefiniti()
        {
            var nomi = new[]
            {
                AtlanteEdifici.FinestraArcoAcuto, AtlanteEdifici.FinestraArcoRibassato, AtlanteEdifici.Bifora,
                AtlanteEdifici.Inferriata, AtlanteEdifici.Scuri, AtlanteEdifici.Portone, AtlanteEdifici.PortaBottega,
                AtlanteEdifici.Macigno,
            };
            var riquadri = new RiquadroAtlante[nomi.Length];
            for (var i = 0; i < nomi.Length; i++)
                riquadri[i] = new RiquadroAtlante(nomi[i], GeneratoreTexture.RiquadroAtlanteGenerato(i));
            return riquadri;
        }
    }

    /// <summary>
    /// Stima del peso delle texture nello ZIP: DXT1 un byte ogni due pixel, DXT5 un byte, più un terzo per le
    /// mipmap. È una stima: la build comprime ancora, ma il confronto col tetto resta onesto.
    /// </summary>
    public static class BilancioTexture
    {
        public const float BytePerPixelDxt1 = 0.5f;
        public const float BytePerPixelDxt5 = 1f;
        public const float FattoreMipmap = 4f / 3f;
        const float BytePerMegabyte = 1024f * 1024f;

        public static float Megabyte(System.Collections.Generic.IReadOnlyList<VoceSuperficie> voci)
        {
            if (voci == null) throw new ArgumentException("Servono le voci delle superfici.", nameof(voci));
            var somma = 0f;
            foreach (var voce in voci)
                somma += Megabyte(voce.Lato, voce.ConAlfa);
            return somma;
        }

        /// <summary>Stima in MB di una texture quadrata del lato dato, con o senza alfa.</summary>
        public static float Megabyte(int lato, bool conAlfa)
        {
            if (lato <= 0) throw new ArgumentException($"Lato non positivo: {lato}.", nameof(lato));
            return lato * (float)lato * (conAlfa ? BytePerPixelDxt5 : BytePerPixelDxt1) * FattoreMipmap / BytePerMegabyte;
        }
    }
}
