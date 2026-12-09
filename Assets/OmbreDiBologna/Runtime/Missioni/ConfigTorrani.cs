using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti della missione 6: il mercato vivo attorno al banco di Torrani (gruppi che girano e figure ferme in una mesh
    /// sola), il nascondiglio dietro il piano, le ronde delle guardie e le aree della NavMesh.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config banco di Torrani", fileName = "ConfigTorrani")]
    public sealed class ConfigTorrani : ScriptableObject
    {
        [Header("Folla del mercato")]
        [Tooltip("Gruppi che camminano avanti e indietro lungo la via del mercato.")]
        [Min(1)] public int Gruppi = 4;
        [Min(2)] public int PopolaniPerGruppo = 4;
        [Min(2)] public int PopolaniMassimiPerGruppo = 6;
        [Tooltip("Distanza tra le tappe dei gruppi lungo la via (m).")]
        [Min(1f)] public float PassoTappe = 8f;
        [Min(0f)] public float SostaTappe = 2.5f;
        [Tooltip("Figure ferme in tutto il mercato: una mesh sola, senza collider né agenti.")]
        [Min(0)] public int FigureFerme = 120;
        [Min(0.5f)] public float PassoFigure = 2.2f;
        [Tooltip("Quanto una figura ferma sta dentro il bordo della via (m).")]
        [Min(0f)] public float ScostamentoFigure = 1.1f;
        [Min(0f)] public float ScostamentoGruppi = 0.9f;
        [Min(0f)] public float VariazioneFigure = 0.8f;
        public int SemeFolla = 1510;
        public int SemeGuardie = 1511;

        [Header("Banco di Torrani")]
        [Min(0.5f)] public float ProfonditaRetro = 1.1f;
        [Min(0f)] public float SporgenzaTenda = 0.2f;
        [Min(0.01f)] public float SpessoreTenda = 0.08f;
        [Min(0.01f)] public float SpessoreTelo = 0.04f;
        [Tooltip("I teli si fermano un poco sopra il selciato (m).")]
        [Min(0f)] public float TeloDaTerra = 0.3f;
        [Min(0.01f)] public float LatoPalo = 0.08f;
        [Tooltip("Distanza del banco della città da togliere per fare posto a quello di Torrani (m).")]
        [Min(0.5f)] public float RaggioStalloDaTogliere = 3f;
        [Min(1f)] public float AltezzaNascondiglio = 2.2f;
        [Tooltip("Il nascondiglio sta dentro le tende di tanto, perché non valga chi le sfiora da fuori (m).")]
        [Min(0f)] public float RientroNascondiglio = 0.1f;
        [Tooltip("Quanto le lettere stanno sopra il piano del banco (m).")]
        [Min(0f)] public float RialzoLettere = 0.02f;

        [Header("Canto di Bice")]
        [Tooltip("Figure ferme attorno al gradino del canto, perché Bice canti davanti a qualcuno.")]
        [Min(0)] public int FigureDelCanto = 8;
        [Min(1f)] public float RaggioFigureCanto = 2f;

        [Header("Guardie")]
        [Min(1)] public int NumeroGuardie = 4;
        [Tooltip("Quanto sta davanti al banco la guardia che lo tiene d'occhio (m).")]
        [Min(1f)] public float DistanzaGuardiaDalBanco = 2.5f;
        [Tooltip("Quanto sta di lato la guardia del banco: di faccia coprirebbe Torrani (m).")]
        [Min(0f)] public float ScostamentoGuardiaDalBanco = 2.2f;
        [Tooltip("Metri di via coperti dalle ronde attorno al mercato (m).")]
        [Min(1f)] public float PassoTappeGuardia = 7f;
        [Min(0f)] public float SostaGuardia = 2.5f;

        [Header("NavMesh")]
        [Tooltip("Quanto è più stretta della via l'area camminabile, per non passare dentro i banchi (m).")]
        [Min(0f)] public float MargineNavMeshVia = 3.2f;
        [Min(0.5f)] public float LunghezzaAreaNavMesh = 14f;
        [Tooltip("Margine attorno alla piazza e al mercato per l'area camminabile (m).")]
        [Min(0f)] public float MargineNavMeshPiazza = 8f;

        [Header("Interazioni")]
        [Min(0.5f)] public float RaggioParla = 3f;
    }
}
