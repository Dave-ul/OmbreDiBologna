using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// I suoni che i <see cref="AudioLucio"/>, <see cref="CampaneCitta"/>, <see cref="AmbientiCitta"/> e
    /// <see cref="MusicaGioco"/> usano, raccolti in un posto solo: i builder li caricano da Assets/OmbreDiBologna/Audio e
    /// li serializzano nei componenti. Un clip mancante resta null e quel suono semplicemente non si sente.
    /// </summary>
    [Serializable]
    public sealed class BancaAudio
    {
        [Header("Passi e cadute")]
        public AudioClip[] PassiPietra;
        public AudioClip[] PassiTerra;
        public AudioClip Atterraggio;
        public AudioClip Tuffo;
        public AudioClip CadutaCorpo;

        [Header("Combattimento")]
        public AudioClip[] Colpi;
        public AudioClip[] Spade;
        public AudioClip[] ColtelloEstratto;
        public AudioClip[] ColtelloColpo;
        public AudioClip FruscioMantello;

        [Header("Attrezzi e distrazioni")]
        public AudioClip Fumo;
        public AudioClip Rampino;
        public AudioClip[] Monete;

        [Header("Campane")]
        public AudioClip CampanaOra;
        public AudioClip CampanaLontana;

        [Header("Ambienti")]
        public AudioClip FollaMercato;
        public AudioClip AcquaFiume;
        public AudioClip MulinoRuota;
        public AudioClip GrilliNotte;

        [Header("Musica")]
        public AudioClip MusicaMenu;
        public AudioClip MusicaEsplorazione;
        public AudioClip MusicaNotte;
        public AudioClip MusicaCaccia;

        /// <summary>Il clip del brano, o null.</summary>
        public AudioClip MusicaDi(BranoMusica brano) => brano switch
        {
            BranoMusica.Menu => MusicaMenu,
            BranoMusica.EsplorazioneGiorno => MusicaEsplorazione,
            BranoMusica.EsplorazioneNotte => MusicaNotte,
            BranoMusica.Caccia => MusicaCaccia,
            _ => null,
        };
    }
}
