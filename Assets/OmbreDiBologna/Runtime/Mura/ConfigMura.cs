using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Misure della terza cerchia, delle porte e dei torresotti. Le altezze e gli spessori sono a grandezza vera come le
    /// case; le distanze sulla pianta (fossato, barriera) sono in metri reali e si moltiplicano per la scala della pianta.
    /// Dove manca la fonte la misura è una stima, detta nel tooltip.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config mura", fileName = "ConfigMura")]
    public sealed class ConfigMura : ScriptableObject
    {
        [Header("Tracciato")]
        [Tooltip("Il confine lungo i viali si semplifica togliendo i punti che se ne scostano meno di così (metri reali).")]
        [Min(0.1f)] public float TolleranzaTracciato = 3f;
        [Tooltip("Le rientranze del confine verso la città meno profonde di così si riempiono e le mura passano fuori (metri " +
                 "reali). Il confine dai viali ha spuntoni dove mancano i viali, come davanti a Porta Saragozza (circa 80 m reali); " +
                 "la Circla era quasi convessa.")]
        [Min(0f)] public float RientranzaMassima = 100f;
        [Tooltip("Una strada indicata per una porta deve arrivare almeno così vicino alle mura (metri di gioco: 100 con la pianta a " +
                 "grandezza vera, era 50 con la scala 0,5; Via Saragozza arriva a 51 m).")]
        [Min(1f)] public float DistanzaMassimaPorta = 100f;

        [Header("Mura (UNIBO-Mura)")]
        [Tooltip("Muro a sacco, 99 cm.")]
        [Min(0.2f)] public float SpessoreMuro = 0.99f;
        [Tooltip("Archi delle cancella a ridosso del muro, verso la città: reggono il camminamento.")]
        [Min(0f)] public float SpessoreCancella = 1.4f;
        [Tooltip("Camminamento di ronda: circa 7,70 m vicino a Porta San Donato.")]
        [Min(2f)] public float AltezzaCammino = 7.7f;
        [Tooltip("Merli: 10 corsi di mattoni su Porta Mascarella, circa 0,75 m.")]
        [Min(0.2f)] public float AltezzaMerli = 0.75f;
        [Tooltip("Stima.")]
        [Min(0.2f)] public float LarghezzaMerlo = 0.9f;
        [Tooltip("Da un merlo al successivo (stima): tra due merli resta la feritoia da cui ci si tuffa.")]
        [Min(0.4f)] public float PassoMerli = 1.7f;
        [Tooltip("Stima: i merli stanno sul filo esterno del muro.")]
        [Min(0.1f)] public float SpessoreMerli = 0.5f;

        [Header("Fossato (UNIBO-Mura, metri reali sulla pianta)")]
        [Tooltip("Il fossato non toccava le mura: cominciava a 7,30 m.")]
        [Min(0f)] public float DistanzaFossato = 7.3f;
        [Tooltip("Sezione triangolare larga al massimo 11,6 m.")]
        [Min(1f)] public float LarghezzaFossato = 11.6f;
        [Tooltip("Profondità del fossato, a grandezza vera: 3,77 m.")]
        [Min(1f)] public float ProfonditaFossato = 3.77f;

        [Header("Confine giocabile")]
        [Tooltip("Oltre il fossato resta una striscia di campagna larga così (metri di gioco), poi la barriera invisibile.")]
        [Min(1f)] public float StrisciaFuori = 6f;
        [Tooltip("Abbastanza alta da non saltarla nemmeno dalla cima di un cassero.")]
        [Min(10f)] public float AltezzaBarriera = 60f;
        [Min(0.2f)] public float SpessoreBarriera = 1f;

        [Header("Porte: cassero (stime)")]
        [Tooltip("Lungo le mura.")]
        [Min(4f)] public float LarghezzaCassero = 9f;
        [Tooltip("Di quanto il cassero sporge dalla faccia interna delle mura verso la città.")]
        [Min(0f)] public float SporgenzaDentro = 2f;
        [Tooltip("Di quanto sporge oltre la faccia esterna delle mura.")]
        [Min(0f)] public float SporgenzaFuori = 2f;
        [Min(8f)] public float AltezzaCassero = 15f;
        [Min(1.5f)] public float LarghezzaVarco = 3.6f;
        [Min(2f)] public float AltezzaVarco = 5f;

        [Header("Porte: rivellino e ponte levatoio")]
        [Tooltip("Stima.")]
        [Min(0.3f)] public float SpessoreRivellino = 0.9f;
        [Tooltip("Stima: il rivellino sale verso l'ingresso esterno (UNIBO-Mura).")]
        [Min(1f)] public float AltezzaRivellino = 4.5f;
        [Min(0.05f)] public float SpessorePonte = 0.25f;
        [Tooltip("Il ponte poggia così oltre i due bordi del fossato.")]
        [Min(0f)] public float AppoggioPonte = 0.8f;
        [Min(0.02f)] public float SpessoreCatene = 0.08f;

        [Header("Torresotti (stime, dove manca la sagoma OSM)")]
        [Tooltip("Lungo la strada.")]
        [Min(3f)] public float ProfonditaTorresotto = 7f;
        [Tooltip("Di traverso alla strada.")]
        [Min(3f)] public float LarghezzaTorresotto = 8f;
        [Min(6f)] public float AltezzaTorresotto = 20f;
        [Min(1.5f)] public float LarghezzaVarcoTorresotto = 3.4f;
        [Min(2f)] public float AltezzaVarcoTorresotto = 5f;

        [Header("Salite e tuffi (metri di gioco lungo le mura)")]
        [Tooltip("Una scala a pioli sulla faccia interna ogni tanti metri: ai piani alti si saliva così (UNIBO-Mura).")]
        [Min(10f)] public float PassoScale = 120f;
        [Min(0.5f)] public float PassoPioli = 1.2f;
        [Min(0.5f)] public float PrimoPiolo = 2.4f;
        [Tooltip("Un punto di tuffo nel fossato ogni tanti metri, in una feritoia tra due merli.")]
        [Min(10f)] public float PassoTuffi = 90f;
        [Tooltip("Le scale e i tuffi stanno almeno così lontano dalle porte.")]
        [Min(0f)] public float DistanzaDallePorte = 15f;

        [Header("Colori")]
        public Color Mattone = new(0.62f, 0.33f, 0.22f);
        public Color Campagna = new(0.42f, 0.47f, 0.27f);
        public Color Ferro = new(0.18f, 0.18f, 0.2f);

        /// <summary>Spessore della cinta dalla faccia interna (sul confine) alla faccia esterna.</summary>
        public float SpessoreCinta => SpessoreMuro + SpessoreCancella;

        public List<string> Errori()
        {
            var errori = new List<string>();
            if (LarghezzaMerlo >= PassoMerli) errori.Add("i merli devono essere più stretti del loro passo");
            if (LarghezzaVarco >= LarghezzaCassero) errori.Add("il varco deve essere più stretto del cassero");
            if (AltezzaVarco >= AltezzaCammino) errori.Add("il varco deve stare sotto il camminamento");
            if (AltezzaCammino >= AltezzaCassero) errori.Add("il cassero deve superare il camminamento");
            if (LarghezzaVarcoTorresotto >= LarghezzaTorresotto) errori.Add("il varco del torresotto deve essere più stretto del torresotto");
            if (AltezzaVarcoTorresotto >= AltezzaTorresotto) errori.Add("il varco del torresotto deve stare sotto la sua cima");
            return errori;
        }
    }
}
