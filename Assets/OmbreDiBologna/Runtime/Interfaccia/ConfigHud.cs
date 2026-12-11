using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti dell'HUD: quanto largo è il pezzo di città nella striscia della bussola, quanti punti mostra e dove si
    /// agganciano gli indicatori delle guardie fuori schermo.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config HUD", fileName = "ConfigHud")]
    public sealed class ConfigHud : ScriptableObject
    {
        [Header("Bussola")]
        [Tooltip("Gradi di città nella striscia, centrati sull'imbardata della telecamera.")]
        [Range(10f, 360f)] public float AmpiezzaBussola = 120f;
        [Tooltip("Oltre questa distanza in pianta un punto non entra nella bussola (m).")]
        [Min(1f)] public float DistanzaMassimaPunti = 600f;
        [Tooltip("Quanti punti al massimo sulla striscia: si tengono i più vicini.")]
        [Min(1)] public int NumeroMassimoPunti = 6;

        [Header("Indicatori")]
        [Tooltip("Distanza dal bordo dello schermo degli indicatori fuori schermo (px).")]
        [Min(0f)] public float MargineIndicatori = 40f;
        [Tooltip("Sotto questo sospetto (0-1) l'indicatore della guardia non si mostra.")]
        [Range(0f, 1f)] public float SospettoMinimo = 0.05f;
        [Tooltip("Lato del segno della guardia sullo schermo (px).")]
        [Min(4f)] public float LatoIndicatore = 28f;
        [Tooltip("Colore del segno di una guardia sospettosa (ocra).")]
        public Color ColoreSospetto = new(0.79f, 0.54f, 0.12f);
        [Tooltip("Colore del segno di una guardia in ricerca.")]
        public Color ColoreRicerca = new(0.71f, 0.4f, 0.11f);
        [Tooltip("Colore del segno di una guardia in caccia (rosso rubrica).")]
        public Color ColoreAllarme = new(0.55f, 0.12f, 0.12f);

        [Header("Punti d'interesse")]
        [Tooltip("Caratteri del nome di un punto sulla bussola: oltre si taglia con i puntini.")]
        [Min(3)] public int CaratteriNomePunto = 16;
        [Tooltip("Distanza minima tra due segni sulla striscia, in frazione della larghezza: più vicini si accavallano.")]
        [Range(0f, 1f)] public float SeparazionePunti = 0.17f;
        [Tooltip("Colore del segno dell'obiettivo attivo sulla bussola e sulla mappa (rosso rubrica).")]
        public Color ColoreObiettivo = new(0.545f, 0.118f, 0.118f);

        [Header("Suggerimenti dei tasti")]
        [Tooltip("Secondi minimi tra un suggerimento dei tasti e il successivo, perché non escano a raffica.")]
        [Min(0f)] public float IntervalloTraSuggerimenti = 6f;
        [Tooltip("Secondi che resta a schermo un suggerimento dei tasti.")]
        [Min(0.5f)] public float DurataSuggerimento = 5f;
    }
}
