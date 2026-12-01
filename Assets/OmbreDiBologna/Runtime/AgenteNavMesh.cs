using UnityEngine;
using UnityEngine.AI;

namespace OmbreDiBologna
{
    /// <summary>
    /// Nella build l'agente nativo nasce quando il <c>NavMeshAgent</c> si accende, cioè prima che la <c>NavMeshSurface</c>
    /// dell'allestimento (un altro oggetto della scena, acceso in ordine imprevedibile) registri i suoi dati: l'errore
    /// "Failed to create agent because there is no valid NavMesh" e l'agente resta staccato. In editor non si vede perché i
    /// dati sono già caricati. Per questo <see cref="Prepara"/> spegne l'agente nell'<c>Awake</c> (prima del suo
    /// <c>OnEnable</c>, che creerebbe l'agente nativo) e <see cref="Riaggancia"/> lo riaccende nello <c>Start</c>, dopo tutti
    /// gli <c>OnEnable</c>: guardie, popolani e personaggi delle missioni camminano anche nella build Web.
    /// </summary>
    public static class AgenteNavMesh
    {
        /// <summary>Da chiamare nell'<c>Awake</c>: tiene spento l'agente nativo finché la NavMesh non c'è.</summary>
        public static void Prepara(NavMeshAgent agente)
        {
            if (agente != null) agente.enabled = false;
        }

        /// <summary>Da chiamare nello <c>Start</c>: riaccende l'agente e, se serve, lo aggancia alla NavMesh.</summary>
        public static void Riaggancia(NavMeshAgent agente)
        {
            if (agente == null) return;
            if (!agente.enabled) agente.enabled = true;
            if (!agente.isActiveAndEnabled || agente.isOnNavMesh) return;
            agente.enabled = false;
            agente.enabled = true;
            if (!agente.isOnNavMesh)
                Debug.LogWarning($"{agente.name}: ancora fuori dalla NavMesh dopo il riaggancio, non camminerà.", agente);
        }
    }
}
