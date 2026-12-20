using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti dell'importazione degli asset esterni (prompt 9.2): limiti delle texture per tipo, clip di animazione
    /// ammesse e nomi dei materiali vestiti. Le regolazioni fatte a mano restano; l'asset si crea se manca.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config esterni", fileName = "ConfigEsterni")]
    public sealed class ConfigEsterni : ScriptableObject
    {
        [Header("Texture")]
        [Tooltip("Lato massimo delle texture comuni (oggetti, dettagli, texture condivise).")]
        [Min(64)] public int LatoTextureComuni = 512;
        [Tooltip("Lato massimo delle particelle e del fumo.")]
        [Min(64)] public int LatoParticelle = 256;
        [Tooltip("Lato massimo dei cieli HDRI.")]
        [Min(64)] public int LatoCieli = 1024;
        [Tooltip("Lato massimo del cubemap dei cieli nella build Web: 256 in DXT1 dà 0,25 MB per cielo, 0,75 MB in tutto.")]
        [Min(64)] public int LatoCieliWeb = 256;
        [Tooltip("Tetto in MB dei tre cieli HDRI insieme nella build Web (sotto il tetto delle texture).")]
        [Min(0.1f)] public float MegabyteCieliMassimi = 3f;
        [Tooltip("Lato massimo delle texture delle superfici del 9.1 (candidati CC0), come in ConfigMateriali.")]
        [Min(64)] public int LatoTextureSuperfici = 256;
        [Tooltip("Lato massimo del candidato CC0 del selciato: 512 in ConfigMateriali, come il selciato generato.")]
        [Min(64)] public int LatoSelciato = 512;

        [Header("Materiali")]
        public string ShaderMateriale = "Universal Render Pipeline/Simple Lit";
        public string ShaderCielo = "Skybox/Panoramic";
        [Tooltip("Shader del cielo quando l'HDRI è un Cubemap (Skybox/Panoramic vuole una texture 2D).")]
        public string ShaderCieloCubo = "Skybox/Cubemap";
        public string ShaderParticella = "Universal Render Pipeline/Particles/Unlit";

        [Header("Colori dei materiali senza texture (palette di ConfigMateriali)")]
        public Color ColorePelle = new Color(217f / 255f, 168f / 255f, 92f / 255f, 1f);
        public Color ColoreStoffa = new Color(122f / 255f, 98f / 255f, 72f / 255f, 1f);
        public Color ColoreCuoio = new Color(107f / 255f, 71f / 255f, 41f / 255f, 1f);
        public Color ColoreCapelli = new Color(107f / 255f, 71f / 255f, 41f / 255f, 1f);
        public Color ColoreCavallo = new Color(180f / 255f, 101f / 255f, 63f / 255f, 1f);
        public Color ColoreCriniera = new Color(107f / 255f, 71f / 255f, 41f / 255f, 1f);

        [Header("Bilancio")]
        [Tooltip("Tetto dei triangoli di un oggetto comune (LOD0).")]
        [Min(1)] public int TriangoliOggetto = 1500;
        [Tooltip("Tetto dei triangoli di un dettaglio (porta, finestra, comignolo).")]
        [Min(1)] public int TriangoliDettaglio = 800;

        [Header("Vetrina")]
        [Min(64)] public int LarghezzaFoto = 1280;
        [Min(64)] public int AltezzaFoto = 720;
        [Range(10f, 120f)] public float CampoVisivo = 40f;
        [Min(10f)] public float LontanoTelecamera = 5000f;
        [Range(0f, 1f)] public float FrazionePosa = 0.5f;
        [Range(0f, 23.99f)] public float OraVetrina = 10f;
        [Range(0f, 23.99f)] public float OraAlba = 6f;
        [Range(0f, 23.99f)] public float OraNotte = 22f;
        [Min(1f)] public float MargineInquadratura = 1.25f;
        [Min(0f)] public float SpaziaturaPersonaggi = 1.4f;
        [Range(-180f, 180f)] public float RotazionePersonaggi = 180f;
        [Min(0f)] public float FattoreSpaziaturaOggetti = 1.05f;
        [Min(0f)] public float IntensitaLuceRiempi = 1.2f;
        public Color ColoreLuceRiempi = new Color(1f, 0.96f, 0.9f, 1f);
        [Min(0.5f)] public float DistanzaLodVicino = 3f;
        [Min(0.5f)] public float DistanzaLodMedio = 15f;
        [Min(0.5f)] public float DistanzaLodLontano = 40f;
        [Min(0.1f)] public float AltezzaOcchi = 1.7f;
        [Min(0.1f)] public float AltezzaOcchiLod = 1f;
        [Min(1f)] public float AltezzaMuroDettagli = 5f;
        [Min(0.05f)] public float SpessoreMuroDettagli = 0.4f;
        [Min(0f)] public float SpazioDettagli = 0.35f;
        [Min(0f)] public float MargineMuroDettagli = 0.8f;
        [Min(0f)] public float AltezzaFinestreDettagli = 1.4f;
        [Min(0f)] public float AltezzaBalconeDettagli = 2.6f;
        [Min(0.1f)] public float LatoParticella = 1f;
        [Min(0f)] public float SpaziaturaParticelle = 1.25f;
        [Min(1f)] public float LarghezzaCasaCielo = 6f;
        [Min(1f)] public float AltezzaCasaCielo = 4f;
        [Min(1f)] public float DistanzaCasaCielo = 14f;
        [Range(0f, 45f)] public float InclinazioneCielo = 5f;

        [Header("Animazioni")]
        public string[] ClipAnimazioni = ClipPredefinite();

        public static readonly string[] TipiTexture = { LettoreEsterni.TipoParticella, LettoreEsterni.TipoCielo };

        /// <summary>Il lato massimo della texture secondo il tipo della riga (il più largo ammesso per il tipo).</summary>
        public int Limite(string tipo) => tipo switch
        {
            LettoreEsterni.TipoParticella => LatoParticelle,
            LettoreEsterni.TipoCielo => LatoCieli,
            LettoreEsterni.TipoTexture => Math.Max(LatoTextureSuperfici, LatoSelciato),
            _ => LatoTextureComuni,
        };

        /// <summary>
        /// Il lato massimo di una texture precisa: i candidati CC0 delle superfici del 9.1 stanno a 256 (il selciato a 512),
        /// le texture comuni (Quaternius) a <see cref="LatoTextureComuni"/>.
        /// </summary>
        public int Limite(string tipo, string destinazione)
        {
            if (tipo == LettoreEsterni.TipoTexture)
            {
                var nome = System.IO.Path.GetFileNameWithoutExtension(destinazione ?? string.Empty);
                if (nome.Equals(ConfigMateriali.FileCc0(TipoSuperficie.Selciato), StringComparison.OrdinalIgnoreCase))
                    return LatoSelciato;
                foreach (var superficie in SuperficiCc0)
                    if (nome.Equals(ConfigMateriali.FileCc0(superficie), StringComparison.OrdinalIgnoreCase))
                        return LatoTextureSuperfici;
                return LatoTextureComuni;
            }
            return Limite(tipo);
        }

        static readonly TipoSuperficie[] SuperficiCc0 =
        {
            TipoSuperficie.Mattone, TipoSuperficie.Intonaco, TipoSuperficie.Coppi, TipoSuperficie.Legno,
            TipoSuperficie.Macigno, TipoSuperficie.Selciato,
        };

        /// <summary>Il colore pieno di un materiale senza texture: pelle, stoffa, cuoio, capelli o cavallo baiò.</summary>
        public Color ColoreMateriale(string nomeMateriale, bool haTexture)
        {
            if (haTexture) return Color.white;
            var nome = nomeMateriale ?? string.Empty;
            if (nome.Contains("Superhero", StringComparison.Ordinal)) return ColorePelle;
            if (nome.Contains("Hair", StringComparison.Ordinal)) return ColoreCapelli;
            if (nome == "Material.006") return ColoreCriniera;
            if (nome == "Material.003") return ColoreCavallo;
            if (nome.Contains("Peasant", StringComparison.Ordinal) || nome.Contains("Ranger", StringComparison.Ordinal) ||
                nome.Contains("Cloth", StringComparison.Ordinal) || nome.Contains("Page", StringComparison.Ordinal) ||
                nome.Contains("Banner", StringComparison.Ordinal)) return ColoreStoffa;
            if (nome.Contains("Trim", StringComparison.Ordinal) || nome.Contains("Wood", StringComparison.Ordinal) ||
                nome.Contains("Belt", StringComparison.Ordinal) || nome.Contains("Boot", StringComparison.Ordinal))
                return ColoreCuoio;
            return ColoreStoffa;
        }

        public static ConfigEsterni Predefinita()
        {
            var config = CreateInstance<ConfigEsterni>();
            config.name = "ConfigEsterni";
            config.ClipAnimazioni = ClipPredefinite();
            return config;
        }

        /// <summary>Le animazioni che servono al 9.5, con il nome uguale a quello della clip di Quaternius.</summary>
        public static string[] ClipPredefinite() => new[]
        {
            "Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop", "Crouch_Idle_Loop", "Crouch_Fwd_Loop",
            "Jump_Start", "Jump_Loop", "Jump_Land", "Roll", "Swim_Fwd_Loop", "Swim_Idle_Loop", "ClimbUp_1m",
            "NinjaJump_Start", "NinjaJump_Idle_Loop", "NinjaJump_Land", "Slide_Start", "Slide_Loop", "Slide_Exit",
            "Sword_Idle", "Sword_Attack", "Sword_Block", "Sword_Regular_A", "Sword_Regular_B", "Sword_Regular_C",
            "Sword_Dash", "Hit_Chest", "Hit_Head", "Hit_Knockback", "Death01", "LayToIdle", "Punch_Jab",
            "Punch_Cross", "OverhandThrow", "Interact", "PickUp_Table", "Idle_Talking_Loop", "Sitting_Idle_Loop",
            "Walk_Formal_Loop", "Idle_Lantern_Loop", "Idle_Torch_Loop", "Idle_FoldArms_Loop", "Walk_Carry_Loop",
            "Yes", "Idle_No_Loop", "Fixing_Kneeling", "Farm_Harvest", "Chest_Open",
        };
    }
}
