using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti degli effetti del 9.5: il fumo della bomba, la corda del rampino, gli schizzi nell'acqua, le scintille
    /// della parata, la polvere delle cadute e la piscina di particelle condivisa (leggera per il Web). L'asset lo crea
    /// il builder in Generati/Config; qui ci sono solo i numeri, senza valori sparsi nel codice.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config effetti", fileName = "ConfigEffetti")]
    public sealed class ConfigEffetti : ScriptableObject
    {
        [Header("Fumo della bomba")]
        [Tooltip("Secondi in cui la nube si gonfia fino al raggio pieno (s).")]
        [Min(0.05f)] public float CrescitaNube = 0.5f;
        [Tooltip("Frazione finale della durata in cui la nube svanisce.")]
        [Range(0f, 0.9f)] public float DissolvenzaNube = 0.5f;
        [Tooltip("Sbuffi che compongono la nube: pochi, senza ombre.")]
        [Min(1)] public int ParticelleNube = 60;
        [Tooltip("Diametro di uno sbuffo rispetto al raggio della nube.")]
        [Min(0.1f)] public float DimensioneSbuffoNube = 1f;
        [Tooltip("Velocità con cui gli sbuffi si allargano dal centro (m/s).")]
        [Min(0f)] public float VelocitaSbuffoNube = 0.08f;
        [Tooltip("Quanto gli sbuffi nascono sparsi dentro il raggio (frazione del raggio).")]
        [Range(0f, 1f)] public float DispersioneNube = 0.65f;
        [Tooltip("Gravità degli sbuffi: nulla, così la nube resta dove acceca.")]
        public float GravitaFumoNube = 0f;

        [Header("Corda del rampino")]
        [Tooltip("Punti della corda: abbastanza per l'onda, pochi per il Web.")]
        [Min(3)] public int PuntiCorda = 12;
        [Tooltip("Pancia massima della corda senza tensione (m).")]
        [Min(0f)] public float PanciaCorda = 0.35f;
        [Tooltip("Ampiezza dell'onda all'inizio della salita (m).")]
        [Min(0f)] public float AmpiezzaOndaCorda = 0.22f;
        [Tooltip("Oscillazioni dell'onda al secondo (Hz).")]
        [Min(0f)] public float FrequenzaOndaCorda = 1.6f;
        [Tooltip("Quanto in fretta l'onda si smorza (1/s).")]
        [Min(0f)] public float SmorzamentoCorda = 1.4f;

        [Header("Schizzi e cerchi nell'acqua")]
        [Min(0)] public int ParticelleSchizzoMinimo = 8;
        [Min(0)] public int ParticelleSchizzoMassimo = 40;
        [Tooltip("Velocità d'ingresso in acqua a cui lo spruzzo è pieno (m/s).")]
        [Min(0.1f)] public float VelocitaSchizzoPiena = 12f;
        [Min(0.01f)] public float VitaSchizzo = 0.7f;
        [Min(0.01f)] public float DimensioneSchizzo = 0.32f;
        [Tooltip("Velocità iniziale delle gocce (m/s).")]
        [Min(0f)] public float VelocitaSchizzo = 4f;
        [Tooltip("Gravità delle gocce dello schizzo.")]
        public float GravitaSchizzo = 1.3f;
        [Tooltip("Raggio del cerchio sull'acqua all'ingresso (m).")]
        [Min(0.1f)] public float RaggioCerchioIngresso = 1.6f;
        [Tooltip("Raggio dei cerchi piccoli mentre si nuota (m).")]
        [Min(0.1f)] public float RaggioCerchioNuoto = 0.7f;
        [Min(0.01f)] public float VitaCerchio = 0.9f;
        [Min(1)] public int ParticelleCerchio = 2;
        [Tooltip("Secondi tra due cerchi mentre si nuota.")]
        [Min(0.05f)] public float IntervalloCerchiNuoto = 0.45f;

        [Header("Scintille della parata")]
        [Min(1)] public int ParticelleScintille = 20;
        [Min(0.05f)] public float VitaScintille = 0.35f;
        [Min(0f)] public float VelocitaScintille = 4.5f;
        [Min(0.005f)] public float DimensioneScintille = 0.2f;
        [Min(0f)] public float GravitaScintille = 1.4f;
        [Tooltip("Altezza delle lame sopra i piedi: le scintille nascono lì, fra le due armi (m).")]
        [Min(0f)] public float AltezzaLame = 1.2f;

        [Header("Polvere delle cadute")]
        [Tooltip("Sotto questa altezza la caduta non alza polvere (m).")]
        [Min(0f)] public float AltezzaMinimaPolvere = 2f;
        [Tooltip("Altezza a cui la polvere è al massimo (m).")]
        [Min(0.1f)] public float AltezzaPolverePiena = 8f;
        [Min(1)] public int ParticellePolvereCaduta = 24;
        [Min(1)] public int ParticellePolvereCorpo = 10;
        [Min(0.01f)] public float DimensionePolvere = 0.7f;
        [Min(0.01f)] public float VitaPolvere = 1f;
        [Min(0f)] public float VelocitaPolvere = 1.1f;
        [Min(0.05f)] public float RaggioPolvereCaduta = 1.2f;
        [Min(0.05f)] public float RaggioPolvereCorpo = 0.5f;
        [Tooltip("Gravità della polvere: ricade piano.")]
        public float GravitaPolvere = 0.35f;

        [Header("Piscina di particelle (Web)")]
        [Tooltip("Tetto delle particelle vive prenotate da tutti gli effetti insieme.")]
        [Min(1)] public int MassimoParticelleVive = 400;
        [Tooltip("Sistemi di particelle per ogni categoria: si riciclano, non si creano a ogni effetto.")]
        [Min(1)] public int SistemiPerCategoria = 3;
        [Tooltip("Massimo di particelle di un singolo sistema.")]
        [Min(1)] public int MassimoParticelleSistema = 80;
    }
}
