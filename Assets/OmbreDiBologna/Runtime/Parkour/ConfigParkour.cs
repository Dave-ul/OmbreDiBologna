using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Costanti della corsa libera: salti tra tetti, ostacoli bassi e bordi senza appiglio.</summary>
    [CreateAssetMenu(menuName = "Ombre/Config parkour", fileName = "ConfigParkour")]
    public sealed class ConfigParkour : ScriptableObject
    {
        [Header("Salto tra tetti")]
        [Tooltip("Altezza del salto in corsa libera (m).")]
        [Min(0f)] public float AltezzaSalto = 1.2f;
        [Tooltip("Velocità orizzontale più alta che la correzione può dare (m/s).")]
        [Min(0f)] public float VelocitaSaltoMassima = 8.5f;
        [Tooltip("Atterraggi più vicini di così, in avanti, non contano (m).")]
        [Min(0f)] public float DistanzaMinimaSalto = 1f;
        [Tooltip("Fin dove si cercano gli atterraggi, in avanti (m).")]
        [Min(0f)] public float DistanzaMassimaSalto = 6.5f;
        [Tooltip("Passo tra un raggio e l'altro nella ricerca degli atterraggi (m).")]
        [Min(0.05f)] public float PassoCampioniSalto = 0.5f;
        [Tooltip("Quanto può stare più in alto della partenza un atterraggio (m).")]
        [Min(0f)] public float SalitaMassima = 0.8f;
        [Tooltip("Quanto può stare più in basso della partenza un atterraggio: oltre è la strada (m).")]
        [Min(0f)] public float DiscesaMassima = 2.5f;
        [Tooltip("Di quanto Nerina atterra oltre il primo punto del tetto (m).")]
        [Min(0f)] public float MargineAtterraggio = 0.6f;
        [Tooltip("Pendenza massima di un atterraggio (gradi).")]
        [Range(0f, 90f)] public float PendenzaAtterraggioMassima = 50f;

        [Header("Salto automatico sul bordo")]
        [Tooltip("Sotto questa velocità orizzontale la corsa libera non salta da sola dai bordi (m/s).")]
        [Min(0f)] public float VelocitaSaltoAutomatico = 4f;
        [Tooltip("Quanto avanti, oltre il raggio del corpo, si guarda se il terreno finisce (m).")]
        [Min(0f)] public float AnticipoBordo = 0.4f;
        [Tooltip("Il salto automatico parte solo se oltre il bordo si cade di almeno tanto (m).")]
        [Min(0f)] public float CadutaMinimaSaltoAutomatico = 1.2f;

        [Header("Ostacoli bassi")]
        [Tooltip("Ostacoli fino a questa altezza si salgono camminando (m).")]
        [Min(0f)] public float AltezzaMinimaOstacolo = 0.4f;
        [Tooltip("Ostacoli più alti di così non si scavalcano (m).")]
        [Min(0f)] public float AltezzaMassimaOstacolo = 1.3f;
        [Tooltip("Distanza dal corpo entro cui un ostacolo fa scattare lo scavalco (m).")]
        [Min(0f)] public float PortataOstacolo = 0.5f;
        [Tooltip("Scarto massimo tra la direzione di corsa e la faccia dell'ostacolo (gradi).")]
        [Range(0f, 90f)] public float AngoloOstacolo = 45f;
        [Tooltip("Sotto questa velocità orizzontale gli ostacoli non si scavalcano (m/s).")]
        [Min(0f)] public float VelocitaMinimaOstacolo = 1.5f;
        [Tooltip("Ostacoli spessi fino a tanto si volteggiano, quelli più spessi si salgono (m).")]
        [Min(0f)] public float ProfonditaMassimaVolteggio = 1f;
        [Tooltip("Passo dei campioni che misurano lo spessore dell'ostacolo (m).")]
        [Min(0.05f)] public float PassoCampioniOstacolo = 0.2f;

        [Header("Volteggio")]
        [Tooltip("Di quanto Nerina atterra oltre il retro dell'ostacolo (m).")]
        [Min(0f)] public float MargineVolteggio = 0.5f;
        [Tooltip("Quanto i piedi passano sopra la cima (m).")]
        [Min(0f)] public float SollevamentoVolteggio = 0.25f;
        [Min(0.01f)] public float DurataVolteggio = 0.4f;

        [Header("Salita su un ostacolo")]
        [Tooltip("Gli ostacoli spessi più bassi di così non si salgono, così le scale restano scale (m).")]
        [Min(0f)] public float AltezzaMinimaSalita = 0.7f;
        [Tooltip("Quanto Nerina avanza sopra l'ostacolo oltre la faccia (m).")]
        [Min(0f)] public float ProfonditaSalita = 0.5f;
        [Tooltip("Quanto i piedi passano sopra la cima prima di posarsi (m).")]
        [Min(0f)] public float SollevamentoSalita = 0.3f;
        [Min(0.01f)] public float DurataSalita = 0.45f;
        [Tooltip("Frazione della velocità di corsa che resta dopo la salita.")]
        [Range(0f, 1f)] public float FattoreUscitaSalita = 0.6f;

        [Header("Bordi senza appiglio")]
        [Tooltip("Portata del raggio che cerca il muro davanti alle mani (m).")]
        [Min(0f)] public float PortataBordo = 0.7f;
        [Tooltip("Quanto sopra le mani può stare la cima per aggrapparsi (m).")]
        [Min(0f)] public float SopraMani = 0.5f;
        [Tooltip("Quanto dentro la cima si cerca il piano, oltre la faccia del muro (m).")]
        [Min(0f)] public float RientroCima = 0.15f;
        [Tooltip("Scarto massimo del muro dalla verticale (gradi).")]
        [Range(0f, 90f)] public float InclinazioneMassimaMuro = 20f;
        [Tooltip("Pendenza massima della cima su cui si sale (gradi).")]
        [Range(0f, 90f)] public float PendenzaMassimaCima = 30f;

        [Header("Sonde")]
        [Tooltip("Lunghezza del raggio che legge la pendenza sotto i piedi (m).")]
        [Min(0f)] public float SondaTerreno = 0.4f;
    }
}
